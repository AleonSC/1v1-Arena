using Shoulder;
using Shoulder.Sim;
using UnityEngine;

/// <summary>
/// An action hero drives a truck with an EMP out of the city, and an assassin climbs along the outside to the cab. Below 30 mph it goes
/// off. When its battery is flat the truck stops, and the two finish it on the road with what they have left. Which of two films it is,
/// a summer evening or neon in the rain, is left to chance every time. The rules are in HardShoulder/Sim (numbers in Rules.cs), what there
/// is to see in HardShoulder/ShoulderView.cs and Resources/HardShoulder. This fits it into the arena.
///
/// Online the whole game is sent except for the road, which both throw from the same number. The joiner's machine runs its own a little
/// ahead of it, with their hands on their side: see HardShoulder/Sim/Online.cs. When it is over, only the host decides.
/// </summary>
public class HardShoulder : Scenario
{
    public override string Title => "Hard Shoulder";
    public override Briefing Briefing => new Briefing
    {
        View = "Action",
        Goal = Roles(),
        RolesToCome = driver < 0,
        TimeUp = "Most health wins",
        Rules = new[]
        {
            ("The EMP", $"It goes off if the truck stays below {Rules.Limit * Rules.Mph:0} mph for {Rules.Fuse:0} seconds. Then the assassin wins."),
            ("Traffic", "The truck drives by itself, you steer. Whatever it hits slows it down for a while."),
            ("Wind", "The faster the truck, the slower the climb. The mirrors don't show the roof."),
            ("The stop", $"After {Rules.Battery:0} seconds the EMP is dead and the truck stops. Finish it with what you have left."),
            ("Bandages", $"{Rules.Bandages} each. You can't steer or climb meanwhile, and the assassin has to be on the roof."),
        },
        Controls = Keys(),
        Moves = Combos(),
    };
    public override float TimeLimit => Rules.Battery + Rules.Stopping + Rules.Stand;
    public override bool ShowsClock => false; // it has its own
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    public override float ShadowDistance => 70f;

    const float Frame = Rules.Frame, Ending = 4.6f; // how long the end is looked at

    static int lastDriver = -1; // so the roles swap every time

    int driver = -1; // which player drives; the joiner's machine learns it from the host
    Match sim;
    ShoulderView view;
    ShoulderHud hud;
    ShoulderAudio sound;
    Brain brain;
    Camera waits; // the joiner's, until it is known which film it is
    readonly ShoulderHands hands = new ShoulderHands(); // of whoever plays here
    Foresight.Hands line; // the host's, for what the joiner does
    ShoulderFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    /// <summary>Who plays at this machine, or -1.</summary>
    static int Here => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? 1 : 0;

    /// <summary>Who is who, and what they're after.</summary>
    string Roles()
    {
        const string drive = "keep the truck moving until the EMP's battery is flat, and survive", climb = "climb along the truck to the cab and kill the driver";
        if (driver < 0) return $"One of you is the driver: {drive}. The other is the assassin: {climb}.";
        bool drives = GameManager.LocalPlayer == driver;
        return $"You are {UI.Colored(drives ? "the driver" : "the assassin", UI.Accent)}: {(drives ? drive : climb)}.";
    }

    Briefing.Binding[] Keys()
    {
        var look = new Briefing.Binding("Look", "[Mouse]", "[Right stick]"); var fire = new Briefing.Binding("Fire, hit", "[Click]", "[RT]");
        var punch = new Briefing.Binding("Punch", "[V]", "[R3]"); var load = new Briefing.Binding("Reload", "[R]", "[X]"); var heal = new Briefing.Binding("Bandage (Hold)", "[Q]", "[LB]"); var music = new Briefing.Binding("Music", "[M]", "");
        if (driver < 0) return new[] { new Briefing.Binding("Steer, climb", "[W] [A] [S] [D]", "[Left stick]"), look, fire, new Briefing.Binding("Dodge (Hold)", "[Space]", "[A]"), heal, load, punch, new Briefing.Binding("Weapons", "[1] [2] [3]", "[Y]"), music };
        int kills = 1 - driver;
        return new[]
        {
            new Briefing.Binding("Steer, walk", "[W] [A] [S] [D]", "[Left stick]") { Only = driver },
            new Briefing.Binding("Climb, walk", "[W] [A] [S] [D]", "[Left stick]") { Only = kills },
            look, fire,
            new Briefing.Binding("Clipboard (Hold)", "[Right click]", "[LT]") { Only = driver },
            new Briefing.Binding("Aim (Hold)", "[Right click]", "[LT]") { Only = kills },
            new Briefing.Binding("Dodge (Hold)", "[Space]", "[A]") { Only = driver },
            new Briefing.Binding("Drop back, roll", "[Space]", "[A]") { Only = kills },
            heal,
            new Briefing.Binding("Gas", "[E]", "[RB]") { Only = kills },
            new Briefing.Binding("Shaped charge", "[F]", "[D-pad up]") { Only = kills },
            new Briefing.Binding("Lie flat, jump off", "[C]", "[B]") { Only = kills },
            new Briefing.Binding("Crouch", "[C]", "[B]") { Only = driver },
            new Briefing.Binding("Run on foot", "[Left Shift]", "[L3]"),
            load, punch,
            new Briefing.Binding("Weapons", "[1] [2] [3]", "[Y]") { Only = driver },
            new Briefing.Binding("Weapons", "[1] [2]", "[Y]") { Only = kills },
            music,
        };
    }

    /// <summary>What takes two hands.</summary>
    Briefing.Binding[] Combos()
    {
        if (driver < 0) return System.Array.Empty<Briefing.Binding>();
        if (GameManager.LocalPlayer != driver) return new[]
        {
            new Briefing.Binding("Under a low sign", "Hold [C] on the roof", "Hold [B] on the roof"),
            new Briefing.Binding("Block", "[Right click] with the knife", "[LT] with the knife"),
            new Briefing.Binding("Roll on foot", "[Space] + [W] [A] [S] [D]", "[A] + [Left stick]"),
        };
        return new[]
        {
            new Briefing.Binding("Duck", "[Space] + [S]", "[A] + [Left stick] down"),
            new Briefing.Binding("Lean away", "[Space] + [A] / [D]", "[A] + [Left stick] sideways"),
            new Briefing.Binding("Counter", "[Right click] as they strike", "[LT] as they strike"),
        };
    }

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        if (NetSession.Mode == NetSession.Role.Client) { waits = Make.Cam(transform, "Waits", Color.black); return; } // everything else once it's known who is who

        driver = lastDriver < 0 ? Random.Range(0, 2) : 1 - lastDriver;
        lastDriver = driver;
        int seed = Random.Range(1, 1000000);
        sim = new Match(seed, driver) { Trust = NetSession.Mode == NetSession.Role.Host };
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps, driver, wide: true);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Build();
        Show(0.02f);
    }

    /// <summary>The film this game is.</summary>
    void Build()
    {
        if (waits != null) { waits.gameObject.SetActive(false); Destroy(waits.gameObject); waits = null; }
        if (view != null && view.Rain != sim.Rain || sound == null)
        {
            if (view != null) Clear();
            view = new ShoulderView(transform, sim.Rain, driver);
            hud = new ShoulderHud(sim.Rain);
            sound = new ShoulderAudio(gameObject, sim.Rain);
            if (follower != null) follower.Picture = view;
        }
        if (Here >= 0) hands.Reset(sim.P[Here]);
        view.Reset(sim); hud.Reset(); sound.Reset(Here);
    }

    void Clear()
    {
        view.Destroy();
        for (int i = transform.childCount - 1; i >= 0; i--) { var old = transform.GetChild(i).gameObject; old.SetActive(false); Destroy(old); }
        foreach (var s in GetComponents<AudioSource>()) Destroy(s);
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null && NetSession.Mode != NetSession.Role.Client) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (sim != null && open && Here >= 0 && Time.timeScale > 0f && sim.Phase != Phase.Over) hands.Read(Controls.LocalStand(), sim.P[Here], 1f, Time.deltaTime);
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled steps
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Frame - 0.001f));
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (sim.Phase == Phase.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(sim.Winner);
    }

    /// <summary>The clock waits while the end is looked at.</summary>
    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = sim.Phase == Phase.Over ? TimeLeft + Time.deltaTime : Mathf.Max(0.05f, sim.Phase == Phase.Drive ? sim.Battery + Rules.Stopping + Rules.Stand : sim.Phase == Phase.Stopping ? sim.Left + Rules.Stand : sim.Left);
    }

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) return;
        follower.Run(dt, open && Here >= 0 && sim != null ? hands.Take().Pack() : new Stick().Pack());
        if (!follower.Ready) return;
        if (sim != follower.Sim)
        {
            sim = follower.Sim;
            driver = sim.Driver;
            happened = follower.EventCount;
            Build();
        }
        open = sim.Tick > 0 || follower.Pace > 0f;
        view.Before(follower.Before);
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) Happen(follower.Events[happened % most]);
        Show(open ? dt * follower.Pace : dt);
    }

    void Advance()
    {
        if (!open) return;
        view.Before(sim);
        var mine = hands.Take();
        var other = brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.P[1].Held.Pack())) : sim.P[1].Held;
        sim.Events.Clear(); // the bot has heard them
        sim.Step(mine, other);
        foreach (var e in sim.Events)
        {
            Happen(e);
            if (e.Kind == Ev.End) SlowMo.Play(0.3f, 0.8f);
        }
    }

    void Happen(in Shoulder.Sim.Event e) { view.Happen(sim, e, Here >= 0 ? hands : null); hud.Happen(sim, e, Here); sound.Happen(sim, e); }

    void Show(float dt)
    {
        bool ready = open || CountingDown;
        view.Draw(sim, Here >= 0 ? hands : null, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), ready, dt);
        hud.Tick(sim, Here, dt);
        sound.Update(sim, view, ready, open);
    }

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, Here, open);
    }

    /// <summary>The game ends by itself. Should its clock and the arena's ever disagree, most health wins.</summary>
    protected override int DecideOnTimeout()
    {
        if (sim.Phase == Phase.Over) return sim.Winner;
        float a = sim.P[0].Hp, b = sim.P[1].Hp;
        return Mathf.Abs(a - b) < 0.01f ? -1 : a > b ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null) return;
        (follower = follower ?? new ShoulderFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }
}
