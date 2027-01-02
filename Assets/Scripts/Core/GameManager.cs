using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Runs the match: picks a scenario, explains it until everyone is ready, shows its intro if it has one, plays the round, awards the point,
/// then moves on to a different scenario until someone reaches RoundsToWin. Some fights are best of three: see GameManager.Bouts.cs.
/// Created automatically when you press Play (see Bootstrap below) — no scene setup needed.
///
/// Between matches everyone is in the living room (GameManager.Den.cs), where the match is set up on the TV. It begins with
/// both players facing off (GameManager.FaceOff.cs).
///
/// Modes, for as long as a match runs:
///   Local  — one player against the bot.
///   Host   — this machine runs the game as Player 1; Player 2 sits at another one (on the same network, or over Tailscale).
///   Client — this machine is Player 2, or only watches; it shows whatever the host streams (see NetSession / Mirror).
/// Online, up to four people share a living room, and two of these matches can run at once: see GameManager.Lobby.cs.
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
        typeof(Ripcord),
        typeof(CubeRage),
        typeof(GoldenParachute),
        typeof(DropQuiz),
        typeof(RainbowsEnd),
        typeof(Tightrope),
        typeof(Broadside),
        typeof(ThinIce),
        typeof(AceHigh),
        typeof(DumpsterDive),
        typeof(DeadAir),
        typeof(Blockfall),
        typeof(Monologue),
        typeof(LastTrain),
        typeof(Taken),
        typeof(SmallTown),
        typeof(Hush),
        typeof(Moonshadow),
        typeof(FleshWound),
        typeof(Redline),
        typeof(YoureWelcome),
        typeof(Updraft),
        typeof(BuzzOff),
        typeof(Stopgap),
        typeof(FloorWar),
        typeof(TheFloorIsLava),
        typeof(Getaway),
        typeof(ClaimJumpers),
        typeof(ExpressLane),
        typeof(ProbableCause),
        typeof(LooseEnds),
        typeof(Ricochet),
        typeof(SmallGods),
        typeof(EyeSpy),
        typeof(SoldSeparately),
        typeof(Pushover),
        typeof(Again),
        typeof(PostHaste),
        typeof(PopEm),
        typeof(MixedSignals),
        typeof(KickTheCan),
        typeof(BigAir),
        typeof(DrawTheLine), typeof(SpareParts), typeof(RabbitHole),
        typeof(RobbersAndRobbers), typeof(LaserTag), typeof(RunItBack), typeof(WishYouWereHere), typeof(SayCheese),
        typeof(MoonRace), typeof(SplashPage),
        typeof(PointedOut), typeof(TinBull),
        typeof(Shotgun), typeof(LooseBall),
        typeof(ShortCircuit),
        typeof(HangTime),
        typeof(QuietPlease),
        typeof(YouWatchIt),
        typeof(GuestOfHorror),
        typeof(SmallWheels),
        typeof(LastTwoStanding),
        typeof(DoubleTime),
        typeof(FloorModel),
        typeof(DressCode),
        typeof(HalfLight),
        typeof(HardShoulder),
        typeof(BigCrunch),
        typeof(SplitTheParty),
        typeof(NoPicnic),
    };
    /// <summary>What turns up between two of them now and then. It isn't on the TV.</summary>
    static readonly Type wildcard = typeof(Handoff);
    /// <summary>All of them by name, in order: online, both machines have to have the same ones (see NetSession.Fingerprint).</summary>
    public static string Games => string.Join("/", Array.ConvertAll(ScenarioTypes, t => t.FullName)) + "/" + wildcard.FullName;
    /// <summary>The next round is the wildcard, whatever the score. For trying it out: see the menu Tools → 1v1 Arena.</summary>
    public static bool WildcardNext;

    /// <summary>What this match is played to. The joiner gets it from the host.</summary>
    public int RoundsToWin { get; private set; } = MinWinScore;
    public float ResultSeconds = 3f;

    public static GameManager Instance { get; private set; }
    public readonly int[] Scores = new int[2];
    /// <summary>What the Mirror sends to the joiner. Null when there is nothing, or the joiner builds it itself.</summary>
    public Transform ScenarioRoot => current != null && !current.BuiltByJoiner ? current.transform : null;

    /// <summary>Host: the scenario sends its own numbers rather than the Mirror its picture. They are taken down in Update, before the scenario has its turn.</summary>
    public bool SendsNumbers => current != null && current.BuiltByJoiner;
    /// <summary>Host: see Scenario.Unturned.</summary>
    public Vector2 Unturned => current != null ? current.Unturned : Vector2.zero;
    /// <summary>The round is on, or has just been won: what the players do counts.</summary>
    public bool Live => phase == Phase.Playing || phase == Phase.Result;

    /// <summary>Lobby: the living room with the line open, on both machines. Connecting: our own, while we're calling.</summary>
    enum Phase : byte { Menu, Lobby, Connecting, /* the living room up to here */ FaceOff, Briefing, Intro, Countdown, Playing, /* between two rounds of the same game */ Interval, Result, MatchOver }
    Phase phase = Phase.Menu;
    float phaseTimer;
    int round;
    int lastResult, lastSecond;
    readonly int[] gains = new int[2]; // points in the last round: down to -1 in a wildcard
    int sinceWildcard; // normal rounds since the last one
    Scenario current;
    Type lastType;
    readonly List<Type> deck = new List<Type>();

    // Set on the TV. Online, the host's count. The rotation is what both players had picked when the match began.
    const int MinWinScore = 10, MaxWinScore = 25, WinScoreStep = 5;
    static int winScore = MinWinScore;
    static bool wildcards = true; // the Handoff may turn up: a switch on the TV
    static readonly HashSet<Type> rotation = new HashSet<Type>(ScenarioTypes);
    int gamesOn; // how many this match is played with: that's what the prize depends on

    // What the HUD shows. Host/local: taken from `current`. Client: received from the host.
    Scenario hudScenario;
    string hudTypeName = "";
    int hudRound, hudBout; // client: which round our copy of the scenario was made for, and which one within the game
    float hudTimeLeft;
    float[] hudData;

    List<string> hostAddresses;

    /// <summary>
    /// Where a player's camera draws on this machine: the whole screen for whoever plays here, null for the other one.
    /// Vs bot / host: Player 1. Joiner: Player 2. Spectators: whoever they look at.
    /// </summary>
    public static Rect? ViewportFor(int player) => player == LocalPlayer ? new Rect(0, 0, 1, 1) : (Rect?)null;

    /// <summary>The only human on this machine: 0, or 1 for the joiner. For spectators, whoever they look at.</summary>
    public static int LocalPlayer => NetSession.Mode == NetSession.Role.Client ? NetSession.Eyes : 0;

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
        Touring = false;
        Application.runInBackground = true; // keep hosting/playing when the window loses focus
        Den.Keeper.Open();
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
        StartCoroutine(Film());
    }

    /// <summary>Smooth edges, crisp shadows and enough per-pixel lights for the lamp-lit scenes.</summary>
    static void SetQuality()
    {
        QualitySettings.antiAliasing = 4;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        QualitySettings.pixelLightCount = 12; // per object; any more are dropped, which shows as seams between ground tiles
        QualitySettings.vSyncCount = 1;
    }

    /// <summary>As far as the scenario on screen wants them. Every frame: one that is on its way out can't leave its own behind.</summary>
    void SetShadows()
    {
        float far = Backdrop.ShadowDistance > 0f ? Backdrop.ShadowDistance : hudScenario != null ? hudScenario.ShadowDistance : 60f;
        if (QualitySettings.shadowDistance != far) QualitySettings.shadowDistance = far;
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
        NightFilm.Flicker = PlayerPrefs.GetInt("filmFlicker", 1) != 0;
        difficulty = Mathf.Clamp(PlayerPrefs.GetInt("difficulty", difficulty), 0, Difficulties.Length - 1);
        winScore = Mathf.Clamp(PlayerPrefs.GetInt("winScore", winScore), MinWinScore, MaxWinScore);
        wildcards = PlayerPrefs.GetInt("wildcards", 1) != 0;
        gameSort = (Den.Sim.GameSort)Mathf.Clamp(PlayerPrefs.GetInt("gameSort", 0), 0, Den.Sim.GameList.Sorts.Length - 1);
        LoadProfile();
    }

    static void SaveSettings()
    {
        PlayerPrefs.SetFloat("mouseSensitivity", Controls.MouseSensitivity);
        PlayerPrefs.SetFloat("volume", Sfx.Master);
        PlayerPrefs.SetFloat("effectsVolume", Sfx.Volume);
        PlayerPrefs.SetFloat("musicVolume", Sfx.Music);
        PlayerPrefs.SetInt("muted", Sfx.Muted ? 1 : 0);
        PlayerPrefs.SetInt("postFx", PostFx.On ? 1 : 0);
        PlayerPrefs.SetInt("filmFlicker", NightFilm.Flicker ? 1 : 0);
        PlayerPrefs.SetInt("difficulty", difficulty);
        if (NetSession.Mode != NetSession.Role.Client) PlayerPrefs.SetInt("winScore", winScore);
        PlayerPrefs.SetInt("wildcards", wildcards ? 1 : 0);
        PlayerPrefs.SetInt("gameSort", (int)gameSort);
    }

    // ------------------------------------------------------------------ flow

    void Update()
    {
        Controls.Notice();
        FollowTabs();
        if (InRound) PauseKeys();
        else if (phase == Phase.MatchOver && Controls.PausePressed()) { Tally(); LeaveMatch(); return; } // and not out of the seat as well
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        if (InDen || NetSession.Line != NetSession.Role.Offline) StepPeople(dt);
        if (InDen) StepDen(dt);
        LookAround();
        StepSteam();
        ForgetInfo();
        if (!InDen && den != null && den.Shown) CloseDen();
        if (phase != Phase.FaceOff && !Rehearsing) CloseFaceOff();
        Tally();
        if (phase <= Phase.Briefing && phase != Phase.FaceOff) GameArt.Prepare(); // hanging a picture takes a moment, so not while playing
        NightModels.Prepare(); // once, in the background

        // Host: the match also waits while Player 2 is disconnected.
        bool waitingForPeer = IsHost && !InDen && !NetSession.Instance.PeerConnected;
        UpdatePause(waitingForPeer);
        UseKeys(); // after it has taken down what everybody was holding
        if (waitingForPeer) // they get to read the briefing when they're back
        {
            ready[1] = false;
            if (phase == Phase.Briefing) dares[1] = false;
        }
        if (!IsClient) stranded = waitingForPeer && Stranded;
        if (phase == Phase.FaceOff) StepFaceOff(dt);
        SetShadows();

        if (Bot.Active && !Paused)
        {
            bool live = current != null && current.IsPlaying;
            Bot.Set(live ? current.BotThink(1) : 0);
            Bot.Fps = live ? current.BotFps(1) : default(FpsInput);
        }

        // Mouse-look scenarios capture the cursor while a round is on screen. Not before: the ready button can be clicked.
        // So does the living room for whoever sees it through their own eyes.
        bool lockCursor = hudScenario != null && hudScenario.UsesMouse && InRound && phase != Phase.Briefing && (!Paused || Resuming)
                          && !waitingForPeer && !NetSession.Watching
                          || LooksRound || PoolAims;
        Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !lockCursor && (phase != Phase.FaceOff || menuOpen);

        if (IsClient)
        {
            Time.timeScale = Paused ? 0f : 1f;
            StepIntro();
            return;
        }

        Time.timeScale = Paused || waitingForPeer ? 0f : SlowMo.Step(Time.unscaledDeltaTime);
        if (!Paused) { StepTour(); UpdatePhase(); }

        hudScenario = current;
        if (current != null) current.StartsIn = UntilStart;
        hudTypeName = current != null ? current.GetType().FullName : "";
        hudTimeLeft = current != null ? current.TimeLeft : 0f;
        hudData = current != null ? current.HudData() : null;
        StepIntro();
    }

    /// <summary>See Scenario.StartsIn.</summary>
    float UntilStart => phase == Phase.Countdown ? Mathf.Max(phaseTimer, 0f) : 0f;

    void UpdatePhase()
    {
        switch (phase)
        {
            case Phase.FaceOff:
                TickFaceOff();
                break;

            case Phase.Briefing:
                TickBriefing();
                break;

            case Phase.Intro:
                TickIntro();
                break;

            case Phase.Countdown:
                int before = Mathf.CeilToInt(phaseTimer);
                phaseTimer -= Time.deltaTime;
                bool quiet = current.Intro > 0f; // a film has sounds of its own
                // Skipping one goes to where it cuts to the game.
                if (quiet && phaseTimer > current.IntroSkipsTo && AskedToSkip(current.Intro - phaseTimer)) phaseTimer = current.IntroSkipsTo;
                if (Mathf.CeilToInt(phaseTimer) != before && phaseTimer > 0f && !quiet) Sfx.Play(Sound.Beep);
                if (phaseTimer <= 0f) { phase = Phase.Playing; current.StartRound(); if (!quiet) Sfx.Play(Sound.Go); }
                break;

            case Phase.Playing:
                phaseTimer = Mathf.Max(0f, phaseTimer - Time.deltaTime); // only for the fade
                int secs = Mathf.CeilToInt(current.TimeLeft);
                if (!current.Endless && secs != lastSecond && secs <= 5 && secs > 0 && !current.HasResult) Sfx.Play(Sound.Beep, 0.7f, 1.2f);
                lastSecond = secs;
                if (current.HasResult && !Touring) // a tour moves on by itself, and nobody gets anything
                {
                    SlowMo.Play(0.25f, 0.8f); // let the finishing blow land
                    lastResult = current.Result;
                    if (!bouts.End(lastResult)) { OpenInterval(); break; }
                    lastResult = bouts.Winner;
                    if (!current.Wildcard) perks.Round(lastResult, Scores[0], Scores[1], RoundsToWin, gains); // a point, and what they had to eat
                    for (int p = 0; p < 2; p++)
                    {
                        int had = Scores[p];
                        Scores[p] = Bridge.Sim.Rules.Settle(had, current.Wildcard ? current.Points(p) : gains[p]);
                        gains[p] = Scores[p] - had;
                    }
                    Sfx.Play(gains[0] > 0 || gains[1] > 0 ? Sound.Win : Sound.Bump);
                    phase = Phase.Result;
                    phaseTimer = ResultSeconds;
                }
                break;

            case Phase.Interval:
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f) NextBout();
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

    void StartMatch()
    {
        Scores[0] = Scores[1] = 0;
        round = 0;
        sinceWildcard = 99;
        RoundsToWin = winScore;
        ServePerks();
        gamesOn = rotation.Count;
        OpenFaceOff(); // and then the first round
    }

    void NextRound()
    {
        // A wildcard has no number of its own. Two in a row would look like the same round to the joiner.
        bool wild = WildcardNext && sinceWildcard > 0 || wildcards && Bridge.Sim.Rules.Due(round, sinceWildcard, Scores[0], Scores[1], RoundsToWin, UnityEngine.Random.value);
        if (wild) { sinceWildcard = 0; WildcardNext = false; }
        else { sinceWildcard++; round++; }
        Stage(wild ? wildcard : lastType = DrawScenario());
    }

    /// <summary>Puts a game up, and explains it.</summary>
    void Stage(Type type)
    {
        others = rotation.Count > 1;
        Build(type);
        bouts.Begin(current.WinsNeeded);
        OpenBriefing();
    }

    void Build(Type type)
    {
        var go = new GameObject("Scenario: " + type.Name);
        current = (Scenario)go.AddComponent(type);
        current.BuildWorld();
    }

    void DestroyCurrent()
    {
        if (current != null) Destroy(current.gameObject);
        current = null;
        SlowMo.Clear();
        BakedLight.Forget();
        Resources.UnloadUnusedAssets(); // materials made for the round
    }

    /// <summary>Hangs up, and back to our own living room. message: why, if it wasn't our idea.</summary>
    void ReturnToMenu(string message)
    {
        bool online = NetSession.Line != NetSession.Role.Offline;
        NetSession.Stop();
        EndMatch();
        if (online) GoHome();
        menuMessage = message;
        if (message.Length > 0) Show(Over.Phone);
        phase = Phase.Menu;
    }

    void EndMatch()
    {
        DestroyCurrent();
        if (hudScenario != null && hudScenario.gameObject != null) Destroy(hudScenario.gameObject);
        hudScenario = null;
        hudTypeName = "";
        hudData = null;
        Scores[0] = Scores[1] = 0;
        perks.Begin(Den.Sim.Food.None, Den.Sim.Food.None);
        round = 0;
        EndPause();
        Time.timeScale = 1f;
        Bot.Active = stranded = false;
        Bot.Clear();
        Make.Seats[0] = 0; Make.Seats[1] = 1;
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
        w.Write((byte)((ready[0] ? 1 : 0) | (ready[1] ? 2 : 0) | (dares[0] ? 4 : 0) | (dares[1] ? 8 : 0) | (stranded ? 16 : 0) | (others ? 32 : 0)));
        w.Write((byte)Scores[0]);
        w.Write((byte)Scores[1]);
        w.Write(round);
        w.Write((byte)bouts.Needed);
        w.Write((byte)bouts.Round);
        w.Write((byte)bouts.Won[0]);
        w.Write((byte)bouts.Won[1]);
        w.Write((sbyte)lastResult);
        w.Write((sbyte)gains[0]);
        w.Write((sbyte)gains[1]);
        perks.Write(w);
        w.Write(RoundsToWin);
        w.Write((byte)gamesOn);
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
        stranded = (whoIsReady & 16) != 0;
        others = (whoIsReady & 32) != 0;
        Scores[0] = r.ReadByte();
        Scores[1] = r.ReadByte();
        round = r.ReadInt32();
        bouts.Set(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
        lastResult = r.ReadSByte();
        gains[0] = r.ReadSByte();
        gains[1] = r.ReadSByte();
        perks.Read(r);
        RoundsToWin = r.ReadInt32();
        gamesOn = r.ReadByte();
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

        if (typeName != hudTypeName || round != hudRound || bouts.Round != hudBout)
        {
            // A local copy of the scenario: world-less and used only for its text and DrawHud, unless it's BuiltByJoiner.
            // A new one every round, also when the same game comes up again: roles change, and so does the world.
            hudTypeName = typeName;
            hudRound = round;
            hudBout = bouts.Round;
            if (hudScenario != null)
            {
                Destroy(hudScenario.gameObject);
                BakedLight.Forget();
                Resources.UnloadUnusedAssets(); // materials made for the round
            }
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
        hudScenario.StartsIn = UntilStart;
        hudScenario.Mirrored(hudData);
    }

    // ------------------------------------------------------------------ HUD

    void OnGUI()
    {
        UI.Begin();
        float w = UI.W, h = UI.H;

        if (InDen) { DrawDen(w, h); return; }

        if (hudScenario != null && phase != Phase.Briefing && phase != Phase.Intro && phase != Phase.MatchOver) hudScenario.DrawHud(hudData);
        if (phase == Phase.Briefing) Pixel.Dim(w, h, 0.75f);
        bool score = phase != Phase.Intro && (phase != Phase.Playing && phase != Phase.Countdown || hudScenario == null || hudScenario.ShowsScore);
        if (phase != Phase.MatchOver && phase != Phase.FaceOff && score) DrawScoreboard(w);
        if (phase == Phase.Briefing || phase == Phase.Countdown && score || phase == Phase.Result) DrawSnacks(w);

        switch (phase)
        {
            case Phase.FaceOff: DrawFaceOff(w, h); break;
            case Phase.Briefing: DrawBriefing(); break;
            case Phase.Intro: DrawIntro(w, h); break;
            case Phase.Countdown: DrawCountdown(w, h); break;
            case Phase.Playing: DrawGo(w, h); break;
            case Phase.Interval: DrawInterval(w, h); break;
            case Phase.Result: DrawResult(w, h); if (Wild) DrawToasts(w, h); break;
            case Phase.MatchOver: DrawMatchOver(w, h); DrawToasts(w, h); break;
        }

        // Fade between rounds.
        float fade = phase == Phase.Briefing ? Mathf.InverseLerp(0f, OpenSeconds, phaseTimer)
                   : phase == Phase.Countdown && (BetweenBouts || HasIntro || hudScenario != null && hudScenario.IntroEndsInBlack) ? Mathf.InverseLerp(Counted - FadeSeconds, Counted, phaseTimer)
                   : phase == Phase.Playing && hudScenario != null && hudScenario.StartsAtOnce ? Mathf.InverseLerp(0f, FadeSeconds, phaseTimer)
                   : phase == Phase.Result || phase == Phase.Interval ? Mathf.InverseLerp(FadeSeconds, 0f, phaseTimer) : 0f;
        if (introCut > 0f) fade = Mathf.Max(fade, introCut / FadeSeconds);
        if (fade > 0f) UI.Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, fade));

        if (menuOpen) DrawPauseMenu(w, h);
        else if (stranded)
        {
            Pixel.Dim(w, h, 0.65f);
            var r = new Rect(w / 2 - 520, h / 2 - 90, 1040, 180);
            Pixel.Window(r);
            Pixel.Title(new Rect(r.x, r.y + 30, r.width, 60), Make.PlayerName(1).ToUpper() + " DISCONNECTED", 40);
            UI.Pixels(new Rect(r.x, r.y + 104, r.width, 50), $"Paused until they rejoin  ·  {PauseKey} to leave", 37, Pixel.Mist);
        }
        else if (Paused) DrawPaused(w, h);
        if (NetSession.Watching) DrawWatching(h);
        else if ((IsClient || IsHost) && phase != Phase.Briefing && score && !menuOpen && !OtherPaused) // it would be in the way of the window, which says YOU
        {
            int me = IsClient ? 1 : 0;
            Pixel.Say(new Rect(20, h - 46, 600, 36), $"ONLINE  ·  you are {UI.Colored(IsClient ? "BLUE" : "RED", Pixel.TeamInk[me])}", 28, Pixel.Mist, TextAnchor.MiddleLeft);
        }
    }

    /// <summary>This round is a wildcard.</summary>
    bool Wild => hudScenario != null && hudScenario.Wildcard;

    static string PlayerLabel(int p) => Bot.Active ? p == 0 ? "YOU" : "BOT" : "P" + (Make.Seats[p] + 1);

    void DrawScoreboard(float w)
    {
        const float side = 220f;
        var r = new Rect(w / 2 - side - 90, 18, (side + 90) * 2, 64);
        Pixel.Box(r);

        for (int p = 0; p < 2; p++)
        {
            float labelX = p == 0 ? r.x + 16 : r.xMax - 76, x = p == 0 ? labelX + 70 : labelX - 164;
            UI.Pixels(new Rect(labelX, r.y, 60, r.height), PlayerLabel(p), 37, Pixel.TeamInk[p]);
            // A new point blinks while the result is on screen, and so does one that's gone.
            bool news = phase == Phase.Result && gains[p] != 0 && Pixel.Tick(0.4f);
            UI.Blocks(new Rect(x, r.y, 72, r.height), Scores[p].ToString(), 32, !news ? Color.white : gains[p] > 0 ? Pixel.TeamInk[p] : Pixel.Rose, TextAnchor.MiddleRight);
            UI.Pixels(new Rect(x + 82, r.y + 4, 70, r.height), "/ " + RoundsToWin, 32, Pixel.Mist, TextAnchor.MiddleLeft);
        }
        UI.Pixels(new Rect(w / 2 - 90, r.y + 7, 180, 22), Wild ? "WILDCARD" : "ROUND", 24, Pixel.Mist);
        UI.Blocks(new Rect(w / 2 - 90, r.y + 28, 180, 30), Wild ? "?" : round.ToString(), 24, Pixel.Gold);

        if (menuOpen || OtherPaused) return; // the pause window needs the room
        var tr = new Rect(w / 2 - ClockWide / 2f, r.yMax + ClockGap, ClockWide, ClockHigh);
        bool clock = phase == Phase.Playing && hudTimeLeft > (Wild ? 0.05f : -1e9f) && (hudScenario == null || hudScenario.ShowsClock);
        if (clock)
        {
            bool endless = hudScenario != null && hudScenario.Endless;
            int secs = endless ? Mathf.FloorToInt(hudScenario.TimeLimit - hudTimeLeft) : Mathf.CeilToInt(hudTimeLeft);
            bool low = !endless && secs <= 10;
            if (low && Pixel.Tick(0.5f)) Pixel.Box(tr, Pixel.Red, Color.white);
            else Pixel.Box(tr);
            UI.Blocks(tr, $"{secs / 60}:{secs % 60:00}", 22, low ? Color.white : Pixel.Gold);
            if (hudScenario != null && hudScenario.Hard) Pixel.Skull(new Rect(tr.xMax + ClockGap + (PipsWide > 0f ? PipsWide + ClockGap : 0f), tr.y + 1, 48, 48), Pixel.Red, Pixel.Red);
        }
        if (bouts.Needed > 1 && phase != Phase.Briefing) DrawBouts(tr, clock);
    }

    void DrawGo(float w, float h)
    {
        if (hudScenario == null || Wild || hudScenario.OwnCountdown || hudScenario.StartsAtOnce || HasIntro) return; // nobody goes anywhere yet
        float t = hudScenario.TimeLimit - hudTimeLeft;
        if (t > 0.8f) return;
        if (t > 0.5f && Pixel.Tick(0.1f)) return; // it flickers out
        Pixel.Title(new Rect(0, h / 2 - 150, w, 300), "GO!", 150 + 24 * Mathf.FloorToInt(t * 5f));
    }

    /// <summary>The stripe over the game that says who has won. since: how long that has been clear. False as long as there's no room on it yet.</summary>
    static bool ResultBand(float w, float h, float since, Color c, out Rect band)
    {
        float t = Mathf.Clamp01((since - 0.2f) / 0.25f); // slide-in, once the slow motion is over
        band = new Rect(0, h / 2 - 110 * t, w, 220 * t);
        if (t <= 0f) return false;
        Pixel.Dim(w, h, 0.35f * t);
        Pixel.Band(band, c);
        return t >= 1f;
    }

    void DrawResult(float w, float h)
    {
        var c = lastResult >= 0 ? Pixel.Team[lastResult] : !Wild && gains[0] + gains[1] > 0 ? Pixel.Team[perks.By] : gains[0] > 0 ? Pixel.Green : Pixel.Plum;
        if (!ResultBand(w, h, ResultSeconds - phaseTimer, c, out var band)) return;
        string who = hudScenario != null && hudScenario.Verdict != null ? hudScenario.Verdict : lastResult < 0 ? "DRAW" : $"{Make.PlayerName(lastResult).ToUpper()} WINS";
        Pixel.Title(new Rect(0, band.y + 30, w, 100), who, Pixel.Fitting(who, w - 120f, 80));
        int most = Mathf.Max(gains[0], gains[1]);
        bool bot = Bot.Active && lastResult == 1; // what would it spend it on?
        string Cash(int points) => "  ·  +" + Den.Sim.Catalogue.Money(Den.Sim.Savings.Round * points);
        string worth = most <= 0 ? "No point this round" : (most == 1 ? "+1 point" : $"+{most} points") + (bot ? "" : Cash(most));
        if (!Wild && perks.Did != Den.Sim.Food.None) worth += "  ·  " + perks.Say(PlayerLabel(perks.By));
        if (Wild)
        {
            string Side(int p) => $"{UI.Colored(PlayerLabel(p), Pixel.TeamInk[p])} {(gains[p] > 0 ? "+" : "")}{gains[p]}";
            worth = gains[0] > 0 && gains[1] > 0 ? "+1 point each" + (Bot.Active ? "" : Cash(1)) : gains[0] == 0 && gains[1] == 0 ? "No points for anyone" : $"{Side(0)}      {Side(1)}";
        }
        UI.Pixels(new Rect(0, band.y + 146, w, 50), worth, 47, Color.white);
    }

    void DrawMatchOver(float w, float h)
    {
        int champ = Scores[0] > Scores[1] ? 0 : 1;
        var c = Pixel.Team[champ];
        DrawBackdrop(w, h, c);
        for (int i = 0; i < 70; i++) // confetti
        {
            float seed = i * 0.6180339f % 1f, fall = 0.10f + 0.12f * (i * 0.3247f % 1f), at = (Time.unscaledTime * fall + i * 0.7549f) % 1f;
            float size = 8f + 4f * (i % 3), flip = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f + i));
            var bit = i % 3 == 0 ? Pixel.Gold : i % 3 == 1 ? Pixel.TeamInk[champ] : Color.white;
            float x = seed * w + 40f * Mathf.Sin(Time.unscaledTime * 1.3f + i), y = at * (h + 40f) - 20f;
            UI.Fill(new Rect(Mathf.Round(x / 4f) * 4f, Mathf.Round(y / 4f) * 4f, size, flip > 0.5f ? size : 4f), bit); // it moves in steps
        }
        string name = Make.PlayerName(champ).ToUpper();
        Pixel.Title(new Rect(0, h * 0.18f, w, 60), "CHAMPION", 46, Color.white, c);
        Pixel.Title(new Rect(0, h * 0.27f, w, 150), name, Pixel.Fitting(name, w - 160f, 128), champ);
        var board = new Rect(w / 2 - 230, h * 0.47f, 460, 110);
        Pixel.Window(board);
        for (int p = 0; p < 2; p++)
        {
            Pixel.Badge(new Rect(p == 0 ? board.x : board.xMax - 24, board.y, 24, board.height), "", Pixel.Team[p], 20);
            UI.Blocks(new Rect(board.x + 40 + p * 210, board.y, 170, board.height), Scores[p].ToString(), 64, Pixel.TeamInk[p]);
        }
        UI.Blocks(board, "-", 40, Pixel.Mist);
        if (!(Bot.Active && champ == 1)) Pixel.Say(new Rect(0, h * 0.47f + 122f, w, 50), "Prize money: " + Den.Sim.Catalogue.Money(Prize), 47, Pixel.Gold);
        if (phaseTimer <= 0f && Pixel.Tick(1.2f))
            Pixel.Say(new Rect(0, h * 0.66f, w, 50), NetSession.Watching ? $"They may want a rematch  ·  {PauseKey} to get up" : $"Press {(Controls.OnPad ? "A" : "Space or Enter")} for a rematch  ·  {PauseKey} for the living room", 47, Color.white);
    }

    static string Dots() => new string('.', 1 + (int)(Time.unscaledTime * 2f) % 3);
}
