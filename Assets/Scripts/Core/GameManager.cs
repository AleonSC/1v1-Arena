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
    };

    public int RoundsToWin = 3;
    public float IntroSeconds = 4f;
    public float ResultSeconds = 3f;

    public static GameManager Instance { get; private set; }
    public readonly int[] Scores = new int[2];
    public Transform ScenarioRoot => current != null ? current.transform : null;

    enum Phase : byte { Menu, Lobby, Connecting, Intro, Playing, Result, MatchOver }
    Phase phase = Phase.Menu;
    float phaseTimer;
    int round;
    int lastResult;
    Scenario current;
    Type lastType;
    readonly List<Type> deck = new List<Type>();

    // What the HUD shows. Host/local: taken from `current`. Client: received from the host.
    Scenario hudScenario;
    string hudTypeName = "";
    float hudTimeLeft;
    float[] hudData;

    string joinAddress;
    int difficulty = 1;
    static readonly string[] Difficulties = { "Easy", "Norm", "Hard" };
    string menuMessage = "";
    List<string> hostAddresses;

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

    // ------------------------------------------------------------------ flow

    void Update()
    {
        if (phase != Phase.Menu && Controls.EscapePressed()) { ReturnToMenu(""); return; }

        if (Bot.Active) Bot.Set(current != null && current.IsPlaying ? current.BotThink(1) : 0);

        if (IsClient) { UpdateClient(); return; }

        // Host: pause the match while Player 2 is disconnected.
        bool waitingForPeer = IsHost && phase != Phase.Lobby && !NetSession.Instance.PeerConnected;
        Time.timeScale = waitingForPeer ? 0f : 1f;

        switch (phase)
        {
            case Phase.Lobby:
                if (NetSession.Instance.PeerConnected) NextRound();
                break;

            case Phase.Intro:
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f) { phase = Phase.Playing; current.StartRound(); }
                break;

            case Phase.Playing:
                if (current.HasResult)
                {
                    lastResult = current.Result;
                    if (lastResult >= 0) Scores[lastResult]++;
                    phase = Phase.Result;
                    phaseTimer = ResultSeconds;
                }
                break;

            case Phase.Result:
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f)
                {
                    DestroyCurrent();
                    if (Mathf.Max(Scores[0], Scores[1]) >= RoundsToWin) { phase = Phase.MatchOver; phaseTimer = 1f; }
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

    /// <summary>Shuffled deck: every scenario is played once before any repeats, never twice in a row.</summary>
    Type DrawScenario()
    {
        if (deck.Count == 0)
        {
            deck.AddRange(ScenarioTypes);
            for (int i = deck.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (deck[i], deck[j]) = (deck[j], deck[i]);
            }
            if (deck.Count > 1 && deck[0] == lastType) (deck[0], deck[1]) = (deck[1], deck[0]);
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
        Mirror.WriteColor(w, RenderSettings.ambientLight);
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
        RenderSettings.ambientLight = Mirror.ReadColor(r);

        if (typeName != hudTypeName)
        {
            // A local, world-less copy of the scenario, used only for its text and DrawHud.
            hudTypeName = typeName;
            if (hudScenario != null) Destroy(hudScenario.gameObject);
            hudScenario = null;
            var type = string.IsNullOrEmpty(typeName) ? null : Type.GetType(typeName);
            if (type != null && typeof(Scenario).IsAssignableFrom(type))
                hudScenario = (Scenario)new GameObject("HUD: " + type.Name).AddComponent(type);
        }
    }

    // ------------------------------------------------------------------ HUD

    GUIStyle big, mid, small, button, field;

    void OnGUI()
    {
        if (big == null)
        {
            big = new GUIStyle(GUI.skin.label) { fontSize = 56, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };
            mid = new GUIStyle(big) { fontSize = 30 };
            small = new GUIStyle(big) { fontSize = 22, fontStyle = FontStyle.Normal };
            button = new GUIStyle(GUI.skin.button) { fontSize = 24 };
            field = new GUIStyle(GUI.skin.textField) { fontSize = 24, alignment = TextAnchor.MiddleLeft };
        }
        float w = Screen.width, h = Screen.height;

        switch (phase)
        {
            case Phase.Menu: DrawMenu(w, h); return;
            case Phase.Lobby: DrawLobby(w, h); return;
            case Phase.Connecting:
                Shadow(new Rect(0, h * 0.4f, w, 60), NetSession.Instance != null ? NetSession.Instance.Status : "", mid);
                if (GUI.Button(new Rect(w / 2 - 100, h * 0.55f, 200, 50), "Cancel", button)) ReturnToMenu("");
                return;
        }

        if (hudScenario != null && phase != Phase.MatchOver) hudScenario.DrawHud(hudData);

        if (phase != Phase.MatchOver)
        {
            string timer = phase == Phase.Playing ? $"   Time {Mathf.CeilToInt(hudTimeLeft)}" : "";
            Panel(new Rect(w / 2 - 260, 8, 520, 48), 0.5f);
            Shadow(new Rect(w / 2 - 260, 8, 520, 48),
                $"<color=#{Hex(0)}>P1 {Scores[0]}</color>  —  <color=#{Hex(1)}>{Scores[1]} P2</color>   Round {round}{timer}", mid);
        }

        switch (phase)
        {
            case Phase.Intro:
                if (hudScenario == null) break;
                Panel(new Rect(0, 0, w, h), 0.6f);
                Shadow(new Rect(0, h * 0.18f, w, 80), hudScenario.Title, big);
                Shadow(new Rect(w * 0.15f, h * 0.32f, w * 0.7f, 120), hudScenario.Instructions, small);
                Shadow(new Rect(w * 0.1f, h * 0.52f, w * 0.8f, 60), ControlsText(), small);
                Shadow(new Rect(0, h * 0.66f, w, 80), Mathf.CeilToInt(phaseTimer).ToString(), big);
                Shadow(new Rect(0, h * 0.82f, w, 40), $"First to {RoundsToWin} wins", small);
                break;

            case Phase.Result:
                Panel(new Rect(0, h * 0.38f, w, h * 0.24f), 0.65f);
                Shadow(new Rect(0, h * 0.4f, w, h * 0.2f),
                    lastResult < 0 ? "DRAW — no point" : $"<color=#{Hex(lastResult)}>{Make.PlayerName(lastResult).ToUpper()}</color> WINS THE ROUND", big);
                break;

            case Phase.MatchOver:
                int champ = Scores[0] > Scores[1] ? 0 : 1;
                Panel(new Rect(0, 0, w, h), 0.85f);
                Shadow(new Rect(0, h * 0.3f, w, 100), $"<color=#{Hex(champ)}>{Make.PlayerName(champ).ToUpper()}</color> WINS THE MATCH!", big);
                Shadow(new Rect(0, h * 0.45f, w, 60), $"{Scores[0]} — {Scores[1]}", mid);
                Shadow(new Rect(0, h * 0.6f, w, 60), "Press Space or Enter for a rematch  ·  Esc for menu", small);
                break;
        }

        if (IsHost && !NetSession.Instance.PeerConnected)
        {
            Panel(new Rect(0, h * 0.42f, w, h * 0.16f), 0.85f);
            Shadow(new Rect(0, h * 0.42f, w, h * 0.16f), "Player 2 disconnected — paused until they rejoin (Esc to quit)", mid);
        }
        if (IsClient || IsHost)
            Shadow(new Rect(10, h - 34, w - 20, 30), IsClient ? "Online — you are Player 2 (blue)" : "Online — you are Player 1 (red)", small);
    }

    string ControlsText()
    {
        // Online, each player may use either key set on their own keyboard.
        if (Bot.Active) return "You: W A S D + Space  or  Arrows + Enter.   " + hudScenario.ControlsHint.Split(new[] { "P2:" }, StringSplitOptions.None)[0].Trim();
        if (IsHost || IsClient) return "Use W A S D + Space  or  Arrows + Enter.   " + hudScenario.ControlsHint.Replace("P2:", "\nP2:");
        return hudScenario.ControlsHint;
    }

    void DrawMenu(float w, float h)
    {
        Panel(new Rect(0, 0, w, h), 0.4f);
        Shadow(new Rect(0, h * 0.1f, w, 80), "1v1 ARENA", big);
        float bw = 460, x = w / 2 - bw / 2, y = h * 0.3f;

        if (GUI.Button(new Rect(x, y, bw, 56), "Play local (same keyboard)", button))
        {
            menuMessage = "";
            NextRound();
        }
        y += 76;
        difficulty = GUI.Toolbar(new Rect(x + bw - 220, y, 220, 56), difficulty, Difficulties, button);
        if (GUI.Button(new Rect(x, y, bw - 230, 56), "Play vs bot", button))
        {
            menuMessage = "";
            Bot.Active = true;
            Bot.Skill = difficulty / 2f;
            Bot.Clear();
            NextRound();
        }
        y += 76;
        if (GUI.Button(new Rect(x, y, bw, 56), "Host online (Tailscale / LAN)", button))
        {
            menuMessage = "";
            var net = NetSession.StartHost();
            if (!net.Status.StartsWith("Hosting")) { ReturnToMenu(net.Status); return; }
            hostAddresses = NetSession.LocalAddresses();
            phase = Phase.Lobby;
        }
        y += 96;
        Shadow(new Rect(x, y, bw, 36), "Join a host — Tailscale IP or machine name:", small);
        y += 42;
        joinAddress = GUI.TextField(new Rect(x, y, bw - 130, 50), joinAddress, 100, field);
        if (GUI.Button(new Rect(x + bw - 120, y, 120, 50), "Join", button) && joinAddress.Trim().Length > 0)
        {
            PlayerPrefs.SetString("joinAddress", joinAddress.Trim());
            menuMessage = "";
            NetSession.StartClient(joinAddress);
            phase = Phase.Connecting;
        }
        y += 80;
        if (!string.IsNullOrEmpty(menuMessage)) Shadow(new Rect(w * 0.1f, y, w * 0.8f, 80), menuMessage, small);
    }

    void DrawLobby(float w, float h)
    {
        Panel(new Rect(0, 0, w, h), 0.4f);
        if (IsClient || hostAddresses == null) { Shadow(new Rect(0, h * 0.4f, w, 60), "Connected — starting...", mid); return; }
        Shadow(new Rect(0, h * 0.12f, w, 60), "Waiting for Player 2...", big);
        Shadow(new Rect(0, h * 0.25f, w, 40), $"Tell them to Join one of these addresses (port {NetSession.Port}):", small);
        float y = h * 0.32f;
        foreach (var a in hostAddresses) { Shadow(new Rect(0, y, w, 40), a, mid); y += 44; }
        if (hostAddresses.Count == 0) { Shadow(new Rect(0, y, w, 40), "(no network addresses found — is Tailscale running?)", small); y += 44; }
        if (GUI.Button(new Rect(w / 2 - 100, y + 30, 200, 50), "Cancel", button)) ReturnToMenu("");
    }

    static string Hex(int p) => ColorUtility.ToHtmlStringRGB(Make.PlayerColors[p]);

    static void Panel(Rect r, float alpha)
    {
        var old = GUI.color;
        GUI.color = new Color(0, 0, 0, alpha);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    public static void Shadow(Rect r, string text, GUIStyle style)
    {
        var old = GUI.color;
        GUI.color = Color.black;
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), StripColor(text), style);
        GUI.color = old;
        GUI.Label(r, text, style);
    }

    static string StripColor(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<.*?>", "");
}
