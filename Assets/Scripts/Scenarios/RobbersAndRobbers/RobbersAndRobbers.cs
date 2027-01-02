using Robbers;
using Robbers.Sim;
using UnityEngine;

/// <summary>
/// Two burglars turn up at the same mansion on the same night. The rules are in RobbersAndRobbers/Sim (numbers in Rules.cs, the house in House.cs),
/// how it looks in RobbersAndRobbers/RobbersView.cs, and the models come from Art/RobbersAndRobbers. This fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it: see RobbersAndRobbers/Sim/Online.cs.
/// </summary>
public class RobbersAndRobbers : Scenario
{
    public override string Title => "Robbers and Robbers";
    public override Briefing Briefing => new Briefing
    {
        View = "Stealth Game",
        Goal = "Get more loot into your car than the other robber.",
        TimeUp = "What isn't in your car is lost",
        Rules = new[]
        {
            ("The car", "Only what's in it counts. Bring your sack back before it gets too heavy."),
            ("Guards", "Walking is silent, running isn't. Caught, you drop it all and get thrown out."),
            ("Tricks", "Send guards after them: throw things, or ring, light up or tip off the room they're in."),
            ("Each other", "Shove them and they drop their best piece. Pick their pocket from behind."),
            ("The vault", "Crack it in the hall for the diamond. Mind the beams!"),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Run (loud)", "Hold [Left Shift]", "Hold [LT]"),
            new Briefing.Binding("Take", "Hold [Space]", "Hold [A]"),
            new Briefing.Binding("Shove", "[E]", "[X]"),
            new Briefing.Binding("Point", "[Mouse]", "[Right stick]"),
            new Briefing.Binding("Throw", "Hold [Click]", "Hold [RT]"),
            new Briefing.Binding("Ring their phone", "[1]", "[LB]"),
            new Briefing.Binding("Light their room", "[2]", "[RB]"),
            new Briefing.Binding("Tip off guards", "[3]", "[Y]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool ShowsClock => false; // it's on the HUD
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 92f; // the camera is a long way up

    const float Frame = Rules.Frame;
    const float Ending = 5f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Game sim;
    RobbersView view;
    RobbersHud hud;
    RobbersAudio sound;
    Brain brain;
    Foresight.Hands line; // the host's, for what the joiner does
    RobbersFollower follower; // the joiner's, and of whoever watches
    Stick hand, tapped;
    Vector2 aim;
    Vector2 mouse;
    bool open, pointed;
    float acc, ending;
    int happened, stride;

    /// <summary>Who sits at this machine, or -1.</summary>
    static int Me => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? Joined : 0;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        int seed = NetSession.Mode == NetSession.Role.Client ? 1 : Random.Range(1, 1000000);
        sim = new Game(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps, wide: true);
        view = new RobbersView(transform);
        hud = new RobbersHud();
        sound = new RobbersAudio(gameObject);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    void Begin()
    {
        view.Reset(sim);
        hud.Reset(sim);
        hand = tapped = default;
        aim = House.Middle(Room.Hall);
        pointed = false;
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (open && Me >= 0 && Time.timeScale > 0f) Read(Mathf.Min(0.1f, Time.unscaledDeltaTime));
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Frame - 0.001f));
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(sim.Winner);
    }

    void Read(float dt)
    {
        var f = Controls.LocalThief();
        // A mouse points at the floor. A stick moves the same spot over it
        if (f.HasMouse && !Controls.OnPad && (!pointed || (f.Mouse - mouse).sqrMagnitude > 1e-9f)) { mouse = f.Mouse; pointed = true; }
        if (!Controls.OnPad && pointed) aim = view.Eye.Floor(mouse);
        else if (f.Aim.sqrMagnitude > 0.03f) aim += f.Aim * (f.Aim.magnitude * 17f * dt);
        aim = new Vector2(Mathf.Clamp(aim.x, House.West, House.East), Mathf.Clamp(aim.y, House.South, House.North));
        hand = new Stick { Move = f.Move, Run = f.Run, Take = f.Take, Shove = f.Shove, Throw = f.Throw, Phone = f.Phone, Light = f.Light, Tip = f.Tip, Aim = aim };
        // Pressed and let go between two steps: it still counts
        tapped.Take |= f.Take; tapped.Shove |= f.Shove; tapped.Phone |= f.Phone; tapped.Light |= f.Light; tapped.Tip |= f.Tip;
    }

    /// <summary>For one step of the game: as it will be on every machine.</summary>
    Stick Taken()
    {
        var s = hand;
        s.Take |= tapped.Take; s.Shove |= tapped.Shove; s.Phone |= tapped.Phone; s.Light |= tapped.Light; s.Tip |= tapped.Tip;
        tapped = default;
        return Stick.Unpack(s.Pack());
    }

    /// <summary>The clock waits while the end is looked at.</summary>
    protected override void Tick() => TimeLeft = sim.Over ? TimeLeft + Time.deltaTime : Mathf.Max(sim.Left, 0.05f);

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        follower.Run(dt, hand.Pack());
        if (!follower.Ready) { Show(dt); return; }
        if (sim != follower.Sim)
        {
            sim = follower.Sim;
            happened = follower.EventCount;
            Begin();
        }
        open = sim.Tick > 0 || follower.Pace > 0f;
        view.Follow(follower.Before, sim);
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) Happen(follower.Events[happened % most]);
        Show(dt * follower.Pace);
    }

    void Advance()
    {
        if (open)
        {
            Stick a = Taken(), b = brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.P[1].Held.Pack())) : default;
            bool live = IsPlaying && !sim.Over;
            sim.Step(live ? a : default, live ? b : default);
        }
        view.Tick(sim);
        foreach (var e in sim.Events) Happen(e);
        sim.Events.Clear();
    }

    void Happen(Robbers.Sim.Event e)
    {
        view.Happen(sim, e, Me);
        hud.Happen(sim, e, Me);
        sound.Happen(sim, e, Me, view);
    }

    void Show(float dt)
    {
        view.Draw(sim, Me, open && Me >= 0 ? aim : (Vector2?)null, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), open, dt);
        hud.Tick(sim, Me, dt);
        sound.Draw(sim, Me, view, open, dt);
    }

    /// <summary>The game ends by itself. Should its clock and the arena's ever disagree, it goes by the cars.</summary>
    protected override int DecideOnTimeout()
    {
        int a = sim.P[0].Banked, b = sim.P[1].Banked;
        return sim.Over ? sim.Winner : a == b ? -1 : a > b ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new RobbersFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, Me, open);
    }
}
