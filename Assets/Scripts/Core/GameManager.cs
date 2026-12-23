using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Runs the match: picks a scenario, shows an intro, plays the round, awards the point,
/// then moves on to a different scenario until someone reaches RoundsToWin.
/// Created automatically when you press Play (see Bootstrap below) — no scene setup needed.
///
/// Modes (chosen on the start menu):
///   Local  — both players on one keyboard.
///   Host   — this machine runs the game as Player 1; waits for Player 2 to join (e.g. over Tailscale).
///   Join   — this machine is Player 2; it shows whatever the host streams (see NetSession / Mirror).
/// </summary>
[DefaultExecutionOrder(-500)] // run before players so the bot's buttons are ready this frame
public class GameManager : MonoBehaviour
{
    // ---- Register scenarios here ----
    static readonly Type[] ScenarioTypes =
    {
        typeof(ZombieSurvival),
        typeof(CrownClimb),
        typeof(SumoRing),
        typeof(SpeedChess),
        typeof(SpeedCheckers),
        typeof(SniperShowdown),
        typeof(SprayRush),
        typeof(ArcheryDuel),
        typeof(ApexRush),
        typeof(SquareUp),
        typeof(UntilSunrise),
    };

    public int RoundsToWin = 3;
    public float IntroSeconds = 4f;
    public float ResultSeconds = 3f;

    public static GameManager Instance { get; private set; }
    public readonly int[] Scores = new int[2];
    /// <summary>What the Mirror sends to the joiner. Null when there is nothing, or the joiner builds it itself.</summary>
    public Transform ScenarioRoot => current != null && !current.BuiltByJoiner ? current.transform : null;

    enum Phase : byte { Menu, Lobby, Connecting, Intro, Playing, Result, MatchOver }
    Phase phase = Phase.Menu;
    float phaseTimer;
    int round;
    int lastResult, lastSecond;
    Scenario current;
    Type lastType;
    readonly List<Type> deck = new List<Type>();
    static Type onlyGame; // picked on the menu: every round is this one; null = all games in rotation

    // What the HUD shows. Host/local: taken from `current`. Client: received from the host.
    Scenario hudScenario;
    string hudTypeName = "";
    float hudTimeLeft;
    float[] hudData;

    string joinAddress;
    int difficulty = 1;
    static readonly string[] Difficulties = { "EASY", "MED", "HARD" };
    string menuMessage = "";
    List<string> hostAddresses;

    /// <summary>
    /// Where a player's first-person view goes on THIS machine (normalized viewport), or null if not shown.
    /// Local: side-by-side split screen. Vs bot / host: Player 1 full screen. Joiner: Player 2 full screen.
    /// </summary>
    public static Rect? ViewportFor(int player)
    {
        var mode = NetSession.Mode;
        bool shown = mode == NetSession.Role.Client ? player == 1
                   : mode == NetSession.Role.Host || Bot.Active ? player == 0
                   : true;
        if (!shown) return null;
        if (mode != NetSession.Role.Offline || Bot.Active) return new Rect(0, 0, 1, 1);
        return new Rect(player * 0.5f, 0, 0.5f, 1);
    }

    bool IsClient => NetSession.Mode == NetSession.Role.Client;
    bool IsHost => NetSession.Mode == NetSession.Role.Host;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        new GameObject("GameManager").AddComponent<GameManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Application.runInBackground = true; // keep hosting/playing when the window loses focus
        joinAddress = PlayerPrefs.GetString("joinAddress", "");
        LoadSettings();
        SetQuality();

        // Scenarios bring their own cameras and lights; switch off whatever the scene had.
        foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None)) cam.gameObject.SetActive(false);
        foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None)) light.gameObject.SetActive(false);

        // Backdrop camera so the screen isn't empty between rounds.
        var backdrop = gameObject.AddComponent<Camera>();
        backdrop.clearFlags = CameraClearFlags.SolidColor;
        backdrop.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
        backdrop.cullingMask = 0;
        backdrop.depth = -100;
        gameObject.AddComponent<AudioListener>();
    }

    /// <summary>Smooth edges, crisp shadows and enough per-pixel lights for the lamp-lit scenes.</summary>
    static void SetQuality()
    {
        QualitySettings.antiAliasing = 4;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        QualitySettings.shadowDistance = 60f;
        QualitySettings.pixelLightCount = 8;
        QualitySettings.vSyncCount = 1;
    }

    // ------------------------------------------------------------------ settings

    bool showSettings;

    static void LoadSettings()
    {
        Controls.MouseSensitivity = PlayerPrefs.GetFloat("mouseSensitivity", Controls.MouseSensitivity);
        Sfx.Volume = PlayerPrefs.GetFloat("volume", Sfx.Volume);
        PostFx.On = PlayerPrefs.GetInt("postFx", 1) != 0;
        onlyGame = Array.Find(ScenarioTypes, t => t.Name == PlayerPrefs.GetString("onlyGame", ""));
    }

    static void SaveSettings()
    {
        PlayerPrefs.SetFloat("mouseSensitivity", Controls.MouseSensitivity);
        PlayerPrefs.SetFloat("volume", Sfx.Volume);
        PlayerPrefs.SetInt("postFx", PostFx.On ? 1 : 0);
        PlayerPrefs.SetString("onlyGame", onlyGame != null ? onlyGame.Name : "");
    }

    // ------------------------------------------------------------------ flow

    void Update()
    {
        if (phase != Phase.Menu && Controls.EscapePressed()) { ReturnToMenu(""); return; }

        if (Bot.Active)
        {
            bool live = current != null && current.IsPlaying;
            Bot.Set(live ? current.BotThink(1) : 0);
            Bot.Fps = live ? current.BotFps(1) : default(FpsInput);
        }

        // Mouse-look scenarios capture the cursor while a round is on screen.
        bool lockCursor = hudScenario != null && hudScenario.UsesMouse && (phase == Phase.Intro || phase == Phase.Playing || phase == Phase.Result)
                          && !(IsHost && !NetSession.Instance.PeerConnected);
        Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !lockCursor;

        if (IsClient) { UpdateClient(); return; }

        // Host: pause the match while Player 2 is disconnected.
        bool waitingForPeer = IsHost && phase != Phase.Lobby && !NetSession.Instance.PeerConnected;
        Time.timeScale = waitingForPeer ? 0f : SlowMo.Step(Time.unscaledDeltaTime);

        switch (phase)
        {
            case Phase.Lobby:
                if (NetSession.Instance.PeerConnected) NextRound();
                break;

            case Phase.Intro:
                int before = Mathf.CeilToInt(phaseTimer);
                phaseTimer -= Time.deltaTime;
                if (Mathf.CeilToInt(phaseTimer) != before && before <= 3 && phaseTimer > 0f) Sfx.Play(Sound.Beep);
                if (phaseTimer <= 0f) { phase = Phase.Playing; current.StartRound(); Sfx.Play(Sound.Go); }
                break;

            case Phase.Playing:
                int secs = Mathf.CeilToInt(current.TimeLeft);
                if (!current.Endless && secs != lastSecond && secs <= 5 && secs > 0 && !current.HasResult) Sfx.Play(Sound.Beep, 0.7f, 1.2f);
                lastSecond = secs;
                if (current.HasResult)
                {
                    SlowMo.Play(0.25f, 0.8f); // let the finishing blow land
                    lastResult = current.Result;
                    if (lastResult >= 0) Scores[lastResult]++;
                    Sfx.Play(lastResult >= 0 ? Sound.Win : Sound.Bump);
                    phase = Phase.Result;
                    phaseTimer = ResultSeconds;
                }
                break;

            case Phase.Result:
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f)
                {
                    DestroyCurrent();
                    if (Mathf.Max(Scores[0], Scores[1]) >= RoundsToWin) { phase = Phase.MatchOver; phaseTimer = 1f; Sfx.Play(Sound.Win, 1f, 0.75f); }
                    else NextRound();
                }
                break;

            case Phase.MatchOver:
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f && (Controls.ActionPressed(0) || Controls.ActionPressed(1)))
                {
                    Scores[0] = Scores[1] = 0;
                    round = 0;
                    NextRound();
                }
                break;
        }

        hudScenario = current;
        hudTypeName = current != null ? current.GetType().FullName : "";
        hudTimeLeft = current != null ? current.TimeLeft : 0f;
        hudData = current != null ? current.HudData() : null;
    }

    void UpdateClient()
    {
        var net = NetSession.Instance;
        if (net.ConnectFailed) ReturnToMenu(net.Status);
        else if (net.ReceivedSnapshot && !net.PeerConnected) ReturnToMenu("Disconnected from host.");
    }

    void NextRound()
    {
        round++;
        var type = DrawScenario();
        lastType = type;
        var go = new GameObject("Scenario: " + type.Name);
        current = (Scenario)go.AddComponent(type);
        current.BuildWorld();
        phase = Phase.Intro;
        phaseTimer = IntroSeconds;
    }

    void DestroyCurrent()
    {
        if (current != null) Destroy(current.gameObject);
        current = null;
        SlowMo.Clear();
        Resources.UnloadUnusedAssets(); // materials made for the round
    }

    void ReturnToMenu(string message)
    {
        NetSession.Stop();
        DestroyCurrent();
        if (hudScenario != null && hudScenario.gameObject != null) Destroy(hudScenario.gameObject);
        hudScenario = null;
        hudTypeName = "";
        hudData = null;
        Scores[0] = Scores[1] = 0;
        round = 0;
        Time.timeScale = 1f;
        menuMessage = message;
        Bot.Active = false;
        Bot.Clear();
        phase = Phase.Menu;
    }

    /// <summary>Shuffled deck: every scenario is played once before any repeats, never twice in a row.
    /// If one game was picked on the menu, always that one.</summary>
    Type DrawScenario()
    {
        if (onlyGame != null) return onlyGame;
        if (deck.Count == 0)
        {
            deck.AddRange(ScenarioTypes);
            for (int i = deck.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                var tmp = deck[i]; deck[i] = deck[j]; deck[j] = tmp;
            }
            if (deck.Count > 1 && deck[0] == lastType) { var tmp = deck[0]; deck[0] = deck[1]; deck[1] = tmp; }
        }
        var t = deck[0];
        deck.RemoveAt(0);
        return t;
    }

    // ------------------------------------------------------------------ network state

    /// <summary>Host → client: everything the HUD needs.</summary>
    public void WriteState(BinaryWriter w)
    {
        w.Write((byte)phase);
        w.Write(phaseTimer);
        w.Write((byte)Scores[0]);
        w.Write((byte)Scores[1]);
        w.Write(round);
        w.Write((sbyte)lastResult);
        w.Write(RoundsToWin);
        w.Write(hudTypeName);
        w.Write(hudTimeLeft);
        w.Write(hudData != null ? hudData.Length : 0);
        if (hudData != null) foreach (var f in hudData) w.Write(f);
        Mirror.WriteColor(w, RenderSettings.ambientSkyColor);
        Mirror.WriteColor(w, RenderSettings.ambientEquatorColor);
        Mirror.WriteColor(w, RenderSettings.ambientGroundColor);
        w.Write(RenderSettings.fog);
        Mirror.WriteColor(w, RenderSettings.fogColor);
        w.Write(RenderSettings.fogDensity);
    }

    public void ReadState(BinaryReader r)
    {
        phase = (Phase)r.ReadByte();
        phaseTimer = r.ReadSingle();
        Scores[0] = r.ReadByte();
        Scores[1] = r.ReadByte();
        round = r.ReadInt32();
        lastResult = r.ReadSByte();
        RoundsToWin = r.ReadInt32();
        string typeName = r.ReadString();
        hudTimeLeft = r.ReadSingle();
        int n = r.ReadInt32();
        if (hudData == null || hudData.Length != n) hudData = new float[n];
        for (int i = 0; i < n; i++) hudData[i] = r.ReadSingle();
        Color sky = Mirror.ReadColor(r), equator = Mirror.ReadColor(r), ground = Mirror.ReadColor(r);
        bool fog = r.ReadBoolean();
        Color fogColor = Mirror.ReadColor(r);
        float fogDensity = r.ReadSingle();
        Make.Atmosphere(sky, equator, ground, fogColor, fog ? fogDensity : 0f);

        if (typeName != hudTypeName)
        {
            // A local copy of the scenario: world-less and used only for its text and DrawHud, unless it's BuiltByJoiner.
            hudTypeName = typeName;
            if (hudScenario != null) Destroy(hudScenario.gameObject);
            hudScenario = null;
            var type = string.IsNullOrEmpty(typeName) ? null : Type.GetType(typeName);
            if (type != null && typeof(Scenario).IsAssignableFrom(type))
            {
                hudScenario = (Scenario)new GameObject("HUD: " + type.Name).AddComponent(type);
                if (hudScenario.BuiltByJoiner) hudScenario.BuildWorld();
            }
        }
        if (hudScenario != null) hudScenario.Mirrored(hudData);
    }

    // ------------------------------------------------------------------ HUD

    void OnGUI()
    {
        UI.Begin();
        float w = UI.W, h = UI.H;

        switch (phase)
        {
            case Phase.Menu: DrawMenu(w, h); return;
            case Phase.Lobby: DrawLobby(w, h); return;
            case Phase.Connecting:
                DrawBackdrop(w, h);
                var card = new Rect(w / 2 - 420, h / 2 - 140, 840, 280);
                UI.Panel(card, UI.Dark);
                UI.Text(new Rect(card.x, card.y + 30, card.width, 120), (NetSession.Instance != null ? NetSession.Instance.Status : "") + Dots(), 34);
                if (UI.Button(new Rect(w / 2 - 120, card.yMax - 90, 240, 60), "Cancel", UI.Accent)) ReturnToMenu("");
                return;
        }

        if (hudScenario != null && phase != Phase.MatchOver) hudScenario.DrawHud(hudData);
        if (phase != Phase.MatchOver) DrawScoreboard(w);

        switch (phase)
        {
            case Phase.Intro: DrawIntro(w, h); break;
            case Phase.Playing: DrawGo(w, h); break;
            case Phase.Result: DrawResult(w, h); break;
            case Phase.MatchOver: DrawMatchOver(w, h); break;
        }

        // Fade between rounds.
        float fade = phase == Phase.Intro ? Mathf.InverseLerp(IntroSeconds - 0.4f, IntroSeconds, phaseTimer)
                   : phase == Phase.Result ? Mathf.InverseLerp(0.4f, 0f, phaseTimer) : 0f;
        if (fade > 0f) UI.Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, fade));

        if (IsHost && !NetSession.Instance.PeerConnected)
        {
            UI.Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.6f));
            var r = new Rect(w / 2 - 520, h / 2 - 90, 1040, 180);
            UI.Panel(r, UI.Dark);
            UI.Text(new Rect(r.x, r.y + 20, r.width, 80), "PLAYER 2 DISCONNECTED", 44, UI.Accent);
            UI.Text(new Rect(r.x, r.y + 95, r.width, 50), "Paused until they rejoin  ·  Esc to quit", 26, UI.Muted, TextAnchor.MiddleCenter, false, 1);
        }
        if (IsClient || IsHost)
        {
            int me = IsClient ? 1 : 0;
            UI.Text(new Rect(20, h - 46, 600, 36), $"ONLINE  ·  you are {UI.Colored(IsClient ? "BLUE" : "RED", Make.PlayerColors[me])}", 22, UI.Muted, TextAnchor.MiddleLeft, true, 1);
        }
    }

    string PlayerLabel(int p) => p == 0 ? (Bot.Active ? "YOU" : "P1") : (Bot.Active ? "BOT" : "P2");

    void DrawScoreboard(float w)
    {
        float pip = 22, gap = 8, side = RoundsToWin * (pip + gap) + 70;
        var r = new Rect(w / 2 - side - 90, 18, (side + 90) * 2, 64);
        UI.Panel(r, UI.Dark);

        for (int p = 0; p < 2; p++)
        {
            var c = Make.PlayerColors[p];
            float labelX = p == 0 ? r.x + 16 : r.xMax - 76;
            UI.Text(new Rect(labelX, r.y, 60, r.height), PlayerLabel(p), 26, c);
            for (int i = 0; i < RoundsToWin; i++)
            {
                float x = p == 0 ? labelX + 70 + i * (pip + gap) : labelX - 14 - (i + 1) * (pip + gap) + gap;
                var pr = new Rect(x, r.y + (r.height - pip) / 2, pip, pip);
                UI.Circle(pr, new Color(0, 0, 0, 0.6f));
                if (i >= Scores[p]) continue;
                // The newest point pops while the result is on screen.
                float pop = phase == Phase.Result && p == lastResult && i == Scores[p] - 1 ? 4f + 5f * UI.Pulse(9) : 0f;
                if (pop > 0f) UI.Circle(new Rect(pr.x - pop, pr.y - pop, pip + pop * 2, pip + pop * 2), UI.Alpha(c, 0.35f));
                UI.Circle(new Rect(pr.x + 3, pr.y + 3, pip - 6, pip - 6), c);
            }
        }
        UI.Text(new Rect(w / 2 - 90, r.y + 2, 180, 30), "ROUND", 16, UI.Muted, TextAnchor.MiddleCenter, true, 0);
        UI.Text(new Rect(w / 2 - 90, r.y + 22, 180, 40), round.ToString(), 30, Color.white);

        if (phase == Phase.Playing)
        {
            bool endless = hudScenario != null && hudScenario.Endless;
            int secs = endless ? Mathf.FloorToInt(hudScenario.TimeLimit - hudTimeLeft) : Mathf.CeilToInt(hudTimeLeft);
            bool low = !endless && secs <= 10;
            var tr = new Rect(w / 2 - 70, r.yMax + 8, 140, 50);
            UI.Panel(tr, low ? Color.Lerp(UI.Dark, new Color(0.7f, 0.1f, 0.1f, 0.95f), UI.Pulse(10)) : UI.Dark);
            UI.Text(tr, $"{secs / 60}:{secs % 60:00}", 30, low ? Color.white : UI.Accent);
        }
    }

    void DrawIntro(float w, float h)
    {
        UI.Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.55f));
        if (hudScenario == null) return;

        var card = new Rect(w / 2 - 560, 140, 1120, 760);
        UI.Panel(card, UI.Dark);
        UI.Panel(new Rect(card.x, card.y, card.width, 8), UI.Accent);
        UI.Text(new Rect(card.x, card.y + 40, card.width, 40), MatchPoint ? $"ROUND {round}  ·  MATCH POINT" : $"ROUND {round}", 26, UI.Accent);
        UI.Text(new Rect(card.x, card.y + 80, card.width, 110), hudScenario.Title.ToUpper(), 84, Color.white, TextAnchor.MiddleCenter, true, 3);
        UI.Text(new Rect(card.x + 90, card.y + 200, card.width - 180, 130), hudScenario.Instructions, 28, UI.Muted, TextAnchor.UpperCenter, false, 1);

        // Controls, one rounded row per player.
        var lines = ControlLines();
        float y = card.y + 350;
        for (int i = 0; i < lines.Length; i++)
        {
            var row = new Rect(card.x + 90, y, card.width - 180, 64);
            UI.Panel(row, UI.Mid);
            UI.Panel(new Rect(row.x, row.y, 10, row.height), lines.Length == 1 ? Make.PlayerColors[0] : Make.PlayerColors[i]);
            UI.Text(new Rect(row.x + 30, row.y, row.width - 40, row.height), lines[i], 26, Color.white, TextAnchor.MiddleLeft, false, 1);
            y += 78;
        }

        // Countdown bubble.
        int n = Mathf.CeilToInt(phaseTimer);
        float frac = phaseTimer - Mathf.Floor(phaseTimer);
        float size = 120 + 40 * frac * frac;
        var centre = new Vector2(w / 2, card.yMax - 120);
        UI.Circle(centre, size / 2 + 6, new Color(0, 0, 0, 0.5f));
        UI.Circle(centre, size / 2, n <= 3 ? UI.Accent : UI.Mid);
        UI.Text(new Rect(centre.x - 100, centre.y - 60, 200, 120), n.ToString(), Mathf.RoundToInt(size * 0.55f), n <= 3 ? Color.black : Color.white, TextAnchor.MiddleCenter, true, 0);
        UI.Text(new Rect(card.x, card.yMax + 20, card.width, 40), $"First to {RoundsToWin} wins the match", 24, UI.Muted, TextAnchor.MiddleCenter, false, 1);
    }

    bool MatchPoint => Mathf.Max(Scores[0], Scores[1]) == RoundsToWin - 1;

    string[] ControlLines()
    {
        var hint = hudScenario.ControlsHint;
        var parts = hint.Split(new[] { "P2:" }, StringSplitOptions.None);
        string p1 = parts[0].Replace("P1:", "").Trim(), p2 = parts.Length > 1 ? parts[1].Trim() : "";
        if (Bot.Active) return new[] { $"<b>YOU</b>   {p1}   <color=#{UI.Hex(UI.Muted)}>(arrows + Enter work too)</color>" };
        if (IsHost || IsClient)
            return new[] { $"<b>YOU</b>   {(IsClient ? p2 : p1)}   <color=#{UI.Hex(UI.Muted)}>(either key set works online)</color>" };
        return new[] { $"<b>P1</b>   {p1}", $"<b>P2</b>   {p2}" };
    }

    void DrawGo(float w, float h)
    {
        if (hudScenario == null) return;
        float t = hudScenario.TimeLimit - hudTimeLeft;
        if (t > 0.8f) return;
        float a = 1f - t / 0.8f;
        int size = Mathf.RoundToInt(140 + 120 * t);
        UI.Text(new Rect(0, h / 2 - 150, w, 300), "GO!", size, UI.Alpha(UI.Accent, a), TextAnchor.MiddleCenter, true, 4);
    }

    void DrawResult(float w, float h)
    {
        float t = Mathf.Clamp01((ResultSeconds - phaseTimer - 0.2f) / 0.25f); // slide-in, once the slow motion is over
        if (t <= 0f) return;
        var band = new Rect(0, h / 2 - 110 * t, w, 220 * t);
        var c = lastResult >= 0 ? Make.PlayerColors[lastResult] : UI.Mid;
        UI.Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.35f * t));
        UI.Fill(band, UI.Alpha(Make.Shade(c, 0.55f), 0.95f));
        UI.Fill(new Rect(0, band.y, w, 6), c);
        UI.Fill(new Rect(0, band.yMax - 6, w, 6), c);
        if (t < 1f) return;
        string who = lastResult < 0 ? "DRAW" : $"{Make.PlayerName(lastResult).ToUpper()} WINS";
        UI.Text(new Rect(0, band.y + 20, w, 130), who, 96, Color.white, TextAnchor.MiddleCenter, true, 4);
        UI.Text(new Rect(0, band.y + 145, w, 50), lastResult < 0 ? "No point this round" : "+1 point", 30, UI.Alpha(Color.white, 0.85f), TextAnchor.MiddleCenter, false, 2);
    }

    void DrawMatchOver(float w, float h)
    {
        int champ = Scores[0] > Scores[1] ? 0 : 1;
        var c = Make.PlayerColors[champ];
        DrawBackdrop(w, h);
        for (int i = 0; i < 70; i++) // confetti
        {
            float seed = i * 0.6180339f % 1f, fall = 0.10f + 0.12f * (i * 0.3247f % 1f), at = (Time.unscaledTime * fall + i * 0.7549f) % 1f;
            float size = 8f + 10f * (i * 0.5698f % 1f), flip = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f + i));
            var bit = i % 3 == 0 ? UI.Accent : i % 3 == 1 ? c : Color.Lerp(c, Color.white, 0.5f);
            UI.Fill(new Rect(seed * w + 40f * Mathf.Sin(Time.unscaledTime * 1.3f + i), at * (h + 40f) - 20f, size, size * (0.2f + flip)), UI.Alpha(bit, 0.8f));
        }
        UI.Circle(new Vector2(w / 2, h * 0.38f), 300 + 20 * UI.Pulse(2), UI.Alpha(c, 0.12f));
        UI.Text(new Rect(0, h * 0.2f, w, 60), "CHAMPION", 36, UI.Accent);
        UI.Text(new Rect(0, h * 0.27f, w, 160), Make.PlayerName(champ).ToUpper(), 130, c, TextAnchor.MiddleCenter, true, 5);
        UI.Text(new Rect(0, h * 0.45f, w, 90), $"{UI.Colored(Scores[0].ToString(), Make.PlayerColors[0])}  —  {UI.Colored(Scores[1].ToString(), Make.PlayerColors[1])}", 72, Color.white);
        if (phaseTimer <= 0f)
            UI.Text(new Rect(0, h * 0.66f, w, 50), "Press Space or Enter for a rematch  ·  Esc for menu", 30, UI.Alpha(Color.white, 0.5f + 0.5f * UI.Pulse(3)), TextAnchor.MiddleCenter, true, 2);
    }

    /// <summary>Dark background with slowly drifting coloured blobs.</summary>
    void DrawBackdrop(float w, float h)
    {
        UI.Fill(new Rect(0, 0, w, h), new Color(0.05f, 0.055f, 0.08f, 1f));
        float t = Time.unscaledTime;
        for (int i = 0; i < 9; i++)
        {
            var c = i % 3 == 2 ? UI.Accent : Make.PlayerColors[i % 2];
            float x = w * (0.5f + 0.45f * Mathf.Sin(t * 0.07f * (1 + i * 0.3f) + i * 2.1f));
            float y = h * (0.5f + 0.45f * Mathf.Cos(t * 0.05f * (1 + i * 0.2f) + i * 1.3f));
            UI.Circle(new Vector2(x, y), 160 + 70 * Mathf.Sin(i * 1.7f), UI.Alpha(c, 0.07f));
        }
        UI.Vignette(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.8f));
    }

    static string Dots() => new string('.', 1 + (int)(Time.unscaledTime * 2f) % 3);

    void DrawMenu(float w, float h)
    {
        DrawBackdrop(w, h);
        string title = $"{UI.Colored("1", Make.PlayerColors[0])}<color=#FFFFFF>v</color>{UI.Colored("1", Make.PlayerColors[1])}  ARENA";
        UI.Text(new Rect(0, 90, w, 160), title, 140, Color.white, TextAnchor.MiddleCenter, true, 5);
        UI.Text(new Rect(0, 240, w, 40), (onlyGame != null ? "Every round is " + GameName(onlyGame) : "Every round a different game") + ". First to " + RoundsToWin + " wins.", 28, UI.Muted, TextAnchor.MiddleCenter, false, 1);

        float bw = 620, x = w / 2 - bw / 2, y = 330;
        var card = new Rect(x - 40, y - 30, bw + 80, 552 + PickerHeight);
        UI.Panel(card, UI.Alpha(UI.Dark, 0.8f));

        DrawGamePicker(new Rect(x, y - 6, bw, PickerHeight));
        y += PickerHeight + 14;

        if (UI.Button(new Rect(x, y, bw, 76), "PLAY LOCAL  ·  same keyboard", UI.Accent, false, 30))
        {
            menuMessage = "";
            NextRound();
        }
        y += 96;

        if (UI.Button(new Rect(x, y, bw - 250, 76), "PLAY VS BOT", UI.Accent, false, 30))
        {
            menuMessage = "";
            Bot.Active = true;
            Bot.Skill = difficulty / 2f;
            Bot.Clear();
            NextRound();
        }
        for (int i = 0; i < 3; i++)
            if (UI.Button(new Rect(x + bw - 240 + i * 82, y, 76, 76), Difficulties[i], UI.Accent, difficulty == i, 20)) difficulty = i;
        y += 96;

        if (UI.Button(new Rect(x, y, bw, 76), "HOST ONLINE  ·  Tailscale / LAN", Make.PlayerColors[1], false, 30))
        {
            menuMessage = "";
            var net = NetSession.StartHost();
            if (!net.Status.StartsWith("Hosting")) { ReturnToMenu(net.Status); return; }
            hostAddresses = NetSession.LocalAddresses();
            phase = Phase.Lobby;
        }
        y += 110;

        UI.Text(new Rect(x, y, bw, 34), "JOIN A HOST  —  Tailscale IP or machine name", 20, UI.Muted, TextAnchor.MiddleLeft, true, 0);
        y += 40;
        joinAddress = UI.TextField(new Rect(x, y, bw - 170, 70), joinAddress);
        if (UI.Button(new Rect(x + bw - 160, y, 160, 70), "JOIN", Make.PlayerColors[1], false, 30) && joinAddress.Trim().Length > 0)
        {
            PlayerPrefs.SetString("joinAddress", joinAddress.Trim());
            menuMessage = "";
            NetSession.StartClient(joinAddress);
            phase = Phase.Connecting;
        }
        y += 100;
        if (!string.IsNullOrEmpty(menuMessage)) UI.Text(new Rect(x - 100, y, bw + 200, 70), menuMessage, 24, new Color(1f, 0.55f, 0.5f), TextAnchor.UpperCenter, false, 1);

        UI.Text(new Rect(0, h - 70, w, 40),
            $"{UI.Colored("P1", Make.PlayerColors[0])}  W A S D + Space     {UI.Colored("P2", Make.PlayerColors[1])}  Arrows + Enter     Esc  menu",
            24, UI.Muted, TextAnchor.MiddleCenter, false, 1);

        DrawSettings(w);
    }

    const int PickerColumns = 5;
    const float PickerRow = 40f, PickerGap = 6f; // three rows have to clear the footer
    static float PickerHeight => 28f + (ScenarioTypes.Length / PickerColumns + 1) * (PickerRow + PickerGap) - PickerGap;

    /// <summary>"All games" plus one button per scenario, in rows. Online, the host's pick counts.</summary>
    static void DrawGamePicker(Rect r)
    {
        UI.Text(new Rect(r.x, r.y - 6, r.width, 30), "GAME", 20, UI.Muted, TextAnchor.MiddleLeft, true, 0);
        float bw = (r.width - PickerGap * (PickerColumns - 1)) / PickerColumns;
        for (int i = 0; i <= ScenarioTypes.Length; i++)
        {
            var type = i == 0 ? null : ScenarioTypes[i - 1];
            string label = type == null ? "ALL GAMES" : GameName(type).ToUpperInvariant();
            if (!UI.Button(new Rect(r.x + i % PickerColumns * (bw + PickerGap), r.y + 28 + i / PickerColumns * (PickerRow + PickerGap), bw, PickerRow), label, UI.Accent, onlyGame == type, 15)) continue;
            onlyGame = type;
            SaveSettings();
        }
    }

    /// <summary>"SumoRing" → "Sumo Ring".</summary>
    static string GameName(Type type) => System.Text.RegularExpressions.Regex.Replace(type.Name, "(?<=[a-z])(?=[A-Z])", " ");

    void DrawSettings(float w)
    {
        if (UI.Button(new Rect(w - 220, 30, 190, 56), "SETTINGS", UI.Accent, showSettings, 22)) showSettings = !showSettings;
        if (!showSettings) return;
        var r = new Rect(w - 450, 100, 420, 250);
        UI.Panel(r, UI.Dark);
        bool changed = Stepper(new Rect(r.x + 24, r.y + 22, r.width - 48, 56), "Mouse speed", $"{Controls.MouseSensitivity * 100f:0}", 2f, 40f, 0.01f, ref Controls.MouseSensitivity);
        changed |= Stepper(new Rect(r.x + 24, r.y + 96, r.width - 48, 56), "Volume", $"{Sfx.Volume * 10f:0}", 0f, 10f, 0.1f, ref Sfx.Volume);
        UI.Text(new Rect(r.x + 24, r.y + 170, 200, 56), "Glow effects", 24, UI.Muted, TextAnchor.MiddleLeft, true, 0);
        if (UI.Button(new Rect(r.xMax - 194, r.y + 170, 170, 56), PostFx.On ? "ON" : "OFF", UI.Accent, PostFx.On, 24)) { PostFx.On = !PostFx.On; changed = true; }
        if (changed) SaveSettings();
    }

    /// <summary>A "label  −  value  +" row. min and max are counted in steps.</summary>
    static bool Stepper(Rect r, string label, string shown, float min, float max, float step, ref float value)
    {
        UI.Text(new Rect(r.x, r.y, 200, r.height), label, 24, UI.Muted, TextAnchor.MiddleLeft, true, 0);
        int before = Mathf.RoundToInt(value / step), n = before;
        if (UI.Button(new Rect(r.xMax - 170, r.y, 50, r.height), "-", UI.Accent, false, 30)) n--;
        UI.Text(new Rect(r.xMax - 120, r.y, 70, r.height), shown, 26, Color.white, TextAnchor.MiddleCenter, true, 0);
        if (UI.Button(new Rect(r.xMax - 50, r.y, 50, r.height), "+", UI.Accent, false, 30)) n++;
        n = (int)Mathf.Clamp(n, min, max);
        if (n == before) return false;
        value = n * step;
        return true;
    }

    void DrawLobby(float w, float h)
    {
        DrawBackdrop(w, h);
        if (IsClient || hostAddresses == null) { UI.Text(new Rect(0, h / 2 - 40, w, 80), "Connected — starting" + Dots(), 44); return; }

        var card = new Rect(w / 2 - 480, 180, 960, 640);
        UI.Panel(card, UI.Dark);
        UI.Text(new Rect(card.x, card.y + 40, card.width, 80), "WAITING FOR PLAYER 2" + Dots(), 54, Color.white, TextAnchor.MiddleCenter, true, 3);
        UI.Text(new Rect(card.x, card.y + 130, card.width, 40), $"Have them click Join and enter one of these (port {NetSession.Port}):", 26, UI.Muted, TextAnchor.MiddleCenter, false, 1);
        float y = card.y + 200;
        foreach (var a in hostAddresses)
        {
            bool ts = a.Contains("Tailscale");
            var row = new Rect(card.x + 140, y, card.width - 280, 64);
            UI.Panel(row, ts ? UI.Alpha(Make.Shade(Make.PlayerColors[1], 0.5f), 0.95f) : UI.Mid);
            UI.Text(row, a, 32, ts ? Color.white : UI.Muted);
            y += 76;
            if (y > card.yMax - 160) break;
        }
        if (hostAddresses.Count == 0) UI.Text(new Rect(card.x, y, card.width, 60), "No network addresses found — is Tailscale running?", 26, new Color(1f, 0.55f, 0.5f));
        if (UI.Button(new Rect(w / 2 - 120, card.yMax - 100, 240, 64), "Cancel", UI.Accent)) ReturnToMenu("");
    }
}
