using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Runs the match: picks a scenario, explains it until everyone is ready, plays the round, awards the point,
/// then moves on to a different scenario until someone reaches RoundsToWin.
/// Created automatically when you press Play (see Bootstrap below) — no scene setup needed.
///
/// Modes (chosen on the start menu):
///   Local  — both players on one keyboard.
///   Host   — this machine runs the game as Player 1; waits for Player 2 to join (e.g. over Tailscale).
///   Join   — this machine is Player 2; it shows whatever the host streams (see NetSession / Mirror).
/// </summary>
[DefaultExecutionOrder(-500)] // run before players so the bot's buttons are ready this frame
public partial class GameManager : MonoBehaviour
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
        typeof(SaberDuel),
        typeof(WizardDuel),
        typeof(UntilSunrise),
        typeof(Heist),
        typeof(TheCurse),
        typeof(AirHockey),
        typeof(CastleSiege),
        typeof(CrashTest),
        typeof(Skysunder),
        typeof(Masquerade),
        typeof(RainbowsEnd),
        typeof(Tightrope),
        typeof(Broadside),
        typeof(ThinIce),
        typeof(AceHigh),
        typeof(DumpsterDive),
        typeof(DeadAir),
        typeof(Blockfall),
    };

    /// <summary>What this match is played to. The joiner gets it from the host.</summary>
    public int RoundsToWin { get; private set; } = 3;
    public float ResultSeconds = 3f;

    public static GameManager Instance { get; private set; }
    public readonly int[] Scores = new int[2];
    /// <summary>What the Mirror sends to the joiner. Null when there is nothing, or the joiner builds it itself.</summary>
    public Transform ScenarioRoot => current != null && !current.BuiltByJoiner ? current.transform : null;

    enum Phase : byte { Menu, Lobby, Connecting, /* menus up to here */ Briefing, Countdown, Playing, Result, MatchOver }
    Phase phase = Phase.Menu;
    float phaseTimer;
    int round;
    int lastResult, lastSecond;
    Scenario current;
    Type lastType;
    readonly List<Type> deck = new List<Type>();

    // Picked on the menu. Online, the host's count.
    const int MaxWinScore = 10;
    static int winScore = 3;
    static readonly HashSet<Type> rotation = new HashSet<Type>(ScenarioTypes);

    // What the HUD shows. Host/local: taken from `current`. Client: received from the host.
    Scenario hudScenario;
    string hudTypeName = "";
    float hudTimeLeft;
    float[] hudData;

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

    /// <summary>The only human on this machine: 0, or 1 for the joiner. -1 when both players share it.</summary>
    public static int LocalPlayer => !Controls.SoloMachine ? -1 : NetSession.Mode == NetSession.Role.Client ? 1 : 0;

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
        QualitySettings.pixelLightCount = 12; // per object; any more are dropped, which shows as seams between ground tiles
        QualitySettings.vSyncCount = 1;
    }

    // ------------------------------------------------------------------ settings

    static void LoadSettings()
    {
        Controls.MouseSensitivity = PlayerPrefs.GetFloat("mouseSensitivity", Controls.MouseSensitivity);
        Sfx.Master = PlayerPrefs.GetFloat("volume", Sfx.Master);
        Sfx.Volume = PlayerPrefs.GetFloat("effectsVolume", Sfx.Volume);
        Sfx.Music = PlayerPrefs.GetFloat("musicVolume", Sfx.Music);
        Sfx.Muted = PlayerPrefs.GetInt("muted", 0) != 0;
        PostFx.On = PlayerPrefs.GetInt("postFx", 1) != 0;
        difficulty = Mathf.Clamp(PlayerPrefs.GetInt("difficulty", difficulty), 0, Difficulties.Length - 1);
        winScore = Mathf.Clamp(PlayerPrefs.GetInt("winScore", winScore), 1, MaxWinScore);
        // The games left out are what's saved, so a new game starts in the rotation.
        var left = PlayerPrefs.GetString("gamesLeftOut", "").Split(',');
        rotation.Clear();
        foreach (var type in ScenarioTypes) if (Array.IndexOf(left, type.Name) < 0) rotation.Add(type);
    }

    static void SaveSettings()
    {
        PlayerPrefs.SetFloat("mouseSensitivity", Controls.MouseSensitivity);
        PlayerPrefs.SetFloat("volume", Sfx.Master);
        PlayerPrefs.SetFloat("effectsVolume", Sfx.Volume);
        PlayerPrefs.SetFloat("musicVolume", Sfx.Music);
        PlayerPrefs.SetInt("muted", Sfx.Muted ? 1 : 0);
        PlayerPrefs.SetInt("postFx", PostFx.On ? 1 : 0);
        PlayerPrefs.SetInt("difficulty", difficulty);
        PlayerPrefs.SetInt("winScore", winScore);
        PlayerPrefs.SetString("gamesLeftOut", string.Join(",", Array.ConvertAll(Array.FindAll(ScenarioTypes, t => !rotation.Contains(t)), t => t.Name)));
    }

    // ------------------------------------------------------------------ flow

    void Update()
    {
        if (InRound) PauseKeys();
        else if (phase != Phase.Menu && Controls.EscapePressed()) { ReturnToMenu(""); return; }
        if (phase <= Phase.Connecting) MenuKeys();
        if (phase <= Phase.Briefing) GameArt.Prepare(); // hanging a picture takes a moment, so not while playing

        // Host: the match also waits while Player 2 is disconnected.
        bool waitingForPeer = IsHost && phase != Phase.Lobby && !NetSession.Instance.PeerConnected;
        UpdatePause(waitingForPeer);
        if (waitingForPeer) // they get to read the briefing when they're back
        {
            ready[1] = false;
            if (phase == Phase.Briefing) dares[1] = false;
        }

        if (Bot.Active && !Paused)
        {
            bool live = current != null && current.IsPlaying;
            Bot.Set(live ? current.BotThink(1) : 0);
            Bot.Fps = live ? current.BotFps(1) : default(FpsInput);
        }

        // Mouse-look scenarios capture the cursor while a round is on screen. Not before: the ready button can be clicked.
        bool lockCursor = hudScenario != null && hudScenario.UsesMouse && InRound && phase != Phase.Briefing && (!Paused || Resuming)
                          && !waitingForPeer;
        Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !lockCursor;

        if (IsClient)
        {
            Time.timeScale = Paused ? 0f : 1f;
            UpdateClient();
            return;
        }

        Time.timeScale = Paused || waitingForPeer ? 0f : SlowMo.Step(Time.unscaledDeltaTime);
        if (!Paused) UpdatePhase();

        hudScenario = current;
        hudTypeName = current != null ? current.GetType().FullName : "";
        hudTimeLeft = current != null ? current.TimeLeft : 0f;
        hudData = current != null ? current.HudData() : null;
    }

    void UpdatePhase()
    {
        switch (phase)
        {
            case Phase.Lobby:
                if (NetSession.Instance.PeerConnected) StartMatch();
                break;

            case Phase.Briefing:
                TickBriefing();
                break;

            case Phase.Countdown:
                int before = Mathf.CeilToInt(phaseTimer);
                phaseTimer -= Time.deltaTime;
                if (Mathf.CeilToInt(phaseTimer) != before && phaseTimer > 0f) Sfx.Play(Sound.Beep);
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
                if (phaseTimer <= 0f && (Controls.ActionPressed(0) || Controls.ActionPressed(1))) StartMatch();
                break;
        }
    }

    void UpdateClient()
    {
        var net = NetSession.Instance;
        if (net.ConnectFailed) ReturnToMenu(net.Status);
        else if (net.ReceivedSnapshot && !net.PeerConnected) ReturnToMenu("Disconnected from host.");
    }

    void StartMatch()
    {
        Scores[0] = Scores[1] = 0;
        round = 0;
        RoundsToWin = winScore;
        NextRound();
    }

    void NextRound()
    {
        round++;
        var type = DrawScenario();
        lastType = type;
        var go = new GameObject("Scenario: " + type.Name);
        current = (Scenario)go.AddComponent(type);
        current.BuildWorld();
        OpenBriefing();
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
        EndPause();
        Time.timeScale = 1f;
        menuMessage = message;
        Bot.Active = false;
        Bot.Clear();
        phase = Phase.Menu;
    }

    /// <summary>Shuffled deck: every scenario in the rotation is played once before any repeats, never twice in a row
    /// (unless it's the only one).</summary>
    Type DrawScenario()
    {
        if (deck.Count == 0)
        {
            deck.AddRange(rotation);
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

    /// <summary>Joiner: what the scenario wants to tell the host's.</summary>
    public float[] JoinerData => hudScenario != null ? hudScenario.JoinerData() : null;
    /// <summary>Host: here it is.</summary>
    public void JoinerSent(float[] data) { if (current != null) current.JoinerSent(data); }

    /// <summary>Host → client: everything the HUD needs.</summary>
    public void WriteState(BinaryWriter w)
    {
        w.Write((byte)phase);
        w.Write(phaseTimer);
        w.Write(pausedBy);
        w.Write(resumeIn);
        w.Write((byte)((ready[0] ? 1 : 0) | (ready[1] ? 2 : 0) | (dares[0] ? 4 : 0) | (dares[1] ? 8 : 0)));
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
        pausedBy = r.ReadByte();
        resumeIn = r.ReadSingle();
        int whoIsReady = r.ReadByte();
        for (int p = 0; p < 2; p++) { ready[p] = (whoIsReady & (1 << p)) != 0; dares[p] = (whoIsReady & (4 << p)) != 0; }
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
        if (hudScenario == null) return;
        hudScenario.Hard = HardChosen;
        hudScenario.Mirrored(hudData);
    }

    // ------------------------------------------------------------------ HUD

    void OnGUI()
    {
        UI.Begin();
        float w = UI.W, h = UI.H;

        switch (phase)
        {
            case Phase.Menu: DrawMenu(); return;
            case Phase.Lobby: DrawLobby(w, h); return;
            case Phase.Connecting:
                DrawBackdrop(w, h, w / 2);
                var card = new Rect(w / 2 - 420, h / 2 - 140, 840, 280);
                UI.Panel(card, UI.Dark);
                UI.Text(new Rect(card.x, card.y + 30, card.width, 120), (NetSession.Instance != null ? NetSession.Instance.Status : "") + Dots(), 34);
                if (UI.Button(new Rect(w / 2 - 120, card.yMax - 90, 240, 60), "Cancel", UI.Accent, raised: true)) ReturnToMenu("");
                return;
        }

        if (hudScenario != null && phase != Phase.Briefing && phase != Phase.MatchOver) hudScenario.DrawHud(hudData);
        if (phase == Phase.Briefing) UI.Fill(new Rect(0, 0, w, h), new Color(0.02f, 0.025f, 0.04f, 0.72f));
        if (phase != Phase.MatchOver) DrawScoreboard(w);

        switch (phase)
        {
            case Phase.Briefing: DrawBriefing(); break;
            case Phase.Countdown: DrawCountdown(w, h); break;
            case Phase.Playing: DrawGo(w, h); break;
            case Phase.Result: DrawResult(w, h); break;
            case Phase.MatchOver: DrawMatchOver(w, h); break;
        }

        // Fade between rounds.
        float fade = phase == Phase.Briefing ? Mathf.InverseLerp(0f, OpenSeconds, phaseTimer)
                   : phase == Phase.Result ? Mathf.InverseLerp(0.4f, 0f, phaseTimer) : 0f;
        if (fade > 0f) UI.Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, fade));

        if (menuOpen) DrawPauseMenu(w, h);
        else if (IsHost && !NetSession.Instance.PeerConnected)
        {
            UI.Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.6f));
            var r = new Rect(w / 2 - 520, h / 2 - 90, 1040, 180);
            UI.Panel(r, UI.Dark);
            UI.Text(new Rect(r.x, r.y + 20, r.width, 80), "PLAYER 2 DISCONNECTED", 44, UI.Accent);
            UI.Text(new Rect(r.x, r.y + 95, r.width, 50), "Paused until they rejoin  ·  Esc for the menu", 26, UI.Muted, TextAnchor.MiddleCenter, false, 1);
        }
        else if (Paused) DrawPaused(w, h);
        if (IsClient || IsHost)
        {
            int me = IsClient ? 1 : 0;
            UI.Text(new Rect(20, h - 46, 600, 36), $"ONLINE  ·  you are {UI.Colored(IsClient ? "BLUE" : "RED", Make.PlayerColors[me])}", 22, UI.Muted, TextAnchor.MiddleLeft, true, 1);
        }
    }

    string PlayerLabel(int p) => p == 0 ? (Bot.Active ? "YOU" : "P1") : (Bot.Active ? "BOT" : "P2");

    void DrawScoreboard(float w)
    {
        const int maxPips = 5; // longer matches show a number instead
        bool pips = RoundsToWin <= maxPips;
        float pip = 22, gap = 8, side = Mathf.Min(RoundsToWin, maxPips) * (pip + gap) + 70;
        var r = new Rect(w / 2 - side - 90, 18, (side + 90) * 2, 64);
        UI.Panel(r, UI.Dark);

        for (int p = 0; p < 2; p++)
        {
            var c = Make.PlayerColors[p];
            float labelX = p == 0 ? r.x + 16 : r.xMax - 76;
            UI.Text(new Rect(labelX, r.y, 60, r.height), PlayerLabel(p), 26, c);
            if (!pips)
            {
                float x = p == 0 ? labelX + 70 : labelX - 164;
                UI.Text(new Rect(x, r.y, 72, r.height), Scores[p].ToString(), 40, Color.white, TextAnchor.MiddleRight);
                UI.Text(new Rect(x + 80, r.y + 4, 70, r.height), "/ " + RoundsToWin, 24, UI.Muted, TextAnchor.MiddleLeft);
            }
            for (int i = 0; pips && i < RoundsToWin; i++)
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

        if (phase == Phase.Playing && !menuOpen && !OtherPaused) // the pause window needs the room
        {
            bool endless = hudScenario != null && hudScenario.Endless;
            int secs = endless ? Mathf.FloorToInt(hudScenario.TimeLimit - hudTimeLeft) : Mathf.CeilToInt(hudTimeLeft);
            bool low = !endless && secs <= 10;
            var tr = new Rect(w / 2 - 70, r.yMax + 8, 140, 50);
            UI.Panel(tr, low ? Color.Lerp(UI.Dark, new Color(0.7f, 0.1f, 0.1f, 0.95f), UI.Pulse(10)) : UI.Dark);
            UI.Text(tr, $"{secs / 60}:{secs % 60:00}", 30, low ? Color.white : UI.Accent);
            if (hudScenario != null && hudScenario.Hard) UI.Skull(new Rect(tr.xMax + 8, tr.y + 3, 44, 44), HardColor, HardColor);
        }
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
        DrawBackdrop(w, h, champ == 0 ? w * 0.88f : w * 0.12f); // the winner's colour takes over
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

    static string Dots() => new string('.', 1 + (int)(Time.unscaledTime * 2f) % 3);

    void DrawLobby(float w, float h)
    {
        DrawBackdrop(w, h, w / 2);
        if (IsClient || hostAddresses == null) { UI.Text(new Rect(0, h / 2 - 40, w, 80), "Connected — starting" + Dots(), 44); return; }

        var card = new Rect(w / 2 - 480, 180, 960, 640);
        UI.Panel(card, UI.Dark);
        UI.Text(new Rect(card.x, card.y + 24, card.width, 80), "WAITING FOR PLAYER 2" + Dots(), 54, Color.white, TextAnchor.MiddleCenter, true, 3);
        UI.Text(new Rect(card.x, card.y + 96, card.width, 36), MatchSummary(), 26, Color.white, TextAnchor.MiddleCenter, true, 1);
        UI.Text(new Rect(card.x, card.y + 142, card.width, 40), $"Have them open Online and join one of these (port {NetSession.Port}):", 26, UI.Muted, TextAnchor.MiddleCenter, false, 1);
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
        if (UI.Button(new Rect(w / 2 - 120, card.yMax - 100, 240, 64), "Cancel", UI.Accent, raised: true)) ReturnToMenu("");
    }
}
