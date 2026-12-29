using Belt;
using Belt.Sim;
using UnityEngine;

/// <summary>
/// Two people at a long conveyor belt each, face to face: things come along, and go into the slot for that kind of thing or into the
/// trash, wherever the labels hang just now. Nobody hears what was wrong until the slots are opened at the end. The rules are in Belt/Sim (numbers in
/// Rules.cs, the things in Things.cs), how it looks in Belt/BeltView.cs, and the hall, the things and the people come from Art/Belt. This fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it, with their hand on their belt: see
/// Belt/Sim/Online.cs.
/// </summary>
public class MixedSignals : Scenario
{
    public override string Title => "Mixed Signals";
    public override Briefing Briefing => new Briefing
    {
        View = "Your own conveyor belt, face to face",
        Goal = "Sort more things right than your rival.",
        TimeUp = "Each right one is +1, each wrong one -1",
        Rules = new[]
        {
            ("Sort", "Drop each thing into the slot for its kind. Labels trade places now and then."),
            ("Trash", "Throw out what's broken or rotten. If it wobbles, look underneath."),
            ("Can't decide?", "Let it ride by. That costs nothing."),
            ("Sabotage", "Throw your trash onto their belt: +1 if they sort it. " + Rules.Row + " right in a row earn you a trick."),
            ("The end", "Nobody tells you what's wrong until the slots are opened."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move your hand", "[Mouse] or [W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Hold, and let go", "Hold [Click] or [F]", "Hold [Enter]", "Hold [RT]"),
            new Briefing.Binding("Turn over, unwrap", "[Right click]", "[O]", "[LT]"),
            new Briefing.Binding("Throw to them", "[Space]", "[Right Shift]", "[A]"),
            new Briefing.Binding("Sabotage", "[E] or [Q]", "[U] or [H]", "[RB] or [LB]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    /// <summary>There's no time left to show while the slots are opened.</summary>
    public override bool ShowsClock => sim == null || !sim.Over;

    const float Frame = Rules.Frame;
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Sorting sim;
    BeltView view;
    BeltHud hud;
    Brain brain;
    readonly BeltHands[] hands = { new BeltHands(), new BeltHands() };
    Foresight.Hands line; // the host's, for what the joiner does
    BeltFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc;
    int happened, stride;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        int seed = NetSession.Mode == NetSession.Role.Client ? 1 : Random.Range(1, 1000000);
        sim = new Sorting(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps, wide: true);
        view = new BeltView(transform);
        hud = new BeltHud();
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    /// <summary>Everybody to their places.</summary>
    void Begin()
    {
        view.Reset(sim.Tick > 120);
        hud.Reset();
        for (int p = 0; p < 2; p++)
        {
            hands[p].Reset();
            hands[p].Own = !NetSession.Watching && (NetSession.Mode == NetSession.Role.Client ? p == Joined : p == 0 || brain == null && NetSession.Mode == NetSession.Role.Offline);
        }
    }

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (open && Time.timeScale > 0f) for (int p = 0; p < 2; p++) if (hands[p].Own) hands[p].Read(Controls.Fps(p), !Controls.OnPad(p) && (p == 0 || Controls.SoloMachine), Mathf.Min(0.1f, Time.unscaledDeltaTime));
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Frame - 0.001f));
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (sim.Done && IsPlaying) DeclareWinner(sim.Winner);
    }

    /// <summary>The game's own clock counts. Once it has run out there are still the slots to open.</summary>
    protected override void Tick() => TimeLeft = Mathf.Max(0.01f, sim.Left);

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        follower.Run(dt, hands[Joined].Now.Pack());
        if (!follower.Ready) { Show(dt); return; }
        if (sim != follower.Sim)
        {
            sim = follower.Sim;
            happened = follower.EventCount;
            Begin();
        }
        open = sim.Tick > 0 || follower.Pace > 0f;
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) view.Happen(sim, follower.Events[happened % most]);
        Show(dt * follower.Pace);
    }

    void Advance()
    {
        if (open)
        {
            Stick a = hands[0].Take(), b = brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.S[1].Hand.Pack())) : hands[1].Take();
            sim.Step(a, b);
        }
        foreach (var e in sim.Events) view.Happen(sim, e);
        sim.Events.Clear();
    }

    void Show(float dt)
    {
        view.Draw(sim, hands, Mathf.Clamp(follower != null && follower.Ready ? follower.Blend * Frame : acc, 0f, Frame), open, dt);
        hud.Tick(open, dt);
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new BeltFollower(hands[Joined].Take, NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
