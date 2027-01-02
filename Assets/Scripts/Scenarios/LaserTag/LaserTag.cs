using Laser;
using Laser.Sim;
using UnityEngine;

/// <summary>
/// Laser tag on the screen of an arcade cabinet from 1983: glowing lines on black, two towers, and a phaser that runs out of power. The
/// rules are in LaserTag/Sim (numbers in Rules.cs), how it looks in LaserTag/LaserView.cs. This fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it, with their hands on their player: see
/// LaserTag/Sim/Online.cs. What they hit on their own screen counts; when it is over, only the host decides.
/// </summary>
public class LaserTag : Scenario
{
    public override string Title => "Laser Tag";
    public override Briefing Briefing => new Briefing
    {
        View = "Shooter",
        Goal = "Score more points than your rival.",
        TimeUp = "Most points, or next point wins",
        Rules = new[]
        {
            ("Tag", $"One hit is {Laser.Sim.Rules.Tag} point. They're out for {Laser.Sim.Rules.Out:0} seconds, then safe for a moment."),
            ("Towers", $"Hit theirs {Laser.Sim.Rules.Hits} times from inside the ring around it: {Laser.Sim.Rules.Prize} points."),
            ("Power", $"You have {Laser.Sim.Rules.Shots} shots. They come back slowly, or fast at your own tower."),
            ("Small map", "Shows your rival when they shoot, run close by or are in the open."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Look", "[Mouse]", "[Right stick]"),
            new Briefing.Binding("Shoot", "[Click] or [F]", "[RT]"),
            new Briefing.Binding("Jump", "[Space]", "[A]"),
            new Briefing.Binding("Duck (Hold)", "[C]", "[B]"),
        },
    };
    public override float TimeLimit => Laser.Sim.Rules.Seconds;
    public override bool ShowsClock => false; // it has its own
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;

    const float Frame = Laser.Sim.Rules.Frame;
    const float Ending = 3.2f; // how long the end is looked at

    Match sim;
    LaserView view;
    LaserAudio sound;
    Brain brain;
    readonly Hands hands = new Hands(); // of whoever plays here
    Foresight.Hands line; // the host's, for what the joiner does
    LaserFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    /// <summary>Who plays at this machine, or -1.</summary>
    static int Here => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? 1 : 0;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        sim = new Match();
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(Random.Range(1, 1000000), Stick.Taps, wide: true);
        view = new LaserView(transform);
        sound = new LaserAudio(view);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    void Begin()
    {
        view.Reset(sim);
        sound.Reset();
        if (Here >= 0) hands.Reset(sim.P[Here]);
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (open && Here >= 0 && Time.timeScale > 0f) hands.Read(Controls.Fps(Here), Slower());
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled steps
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Frame - 0.001f));
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(sim.Winner);
    }

    /// <summary>A stick turns more slowly while it is on the rival.</summary>
    float Slower()
    {
        if (!Controls.OnPad) return 1f;
        Player me = sim.P[Here], other = sim.P[1 - Here];
        var to = other.Chest - me.Eye;
        return other.Out <= 0f && Vector3.Angle(to, Player.Way(hands.Yaw, hands.Pitch)) < 5f && Field.Open(me.Eye, other.Chest) ? 0.5f : 1f;
    }

    /// <summary>The clock waits while the end is looked at, and goes on into overtime.</summary>
    protected override void Tick() => TimeLeft = sim.Over ? TimeLeft + Time.deltaTime : Mathf.Max(sim.Left, 0.05f);

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        follower.Run(dt, open && Here >= 0 ? hands.Take().Pack() : Stick.Idle(sim.P[1]).Pack());
        if (!follower.Ready) { Show(dt); return; }
        if (sim != follower.Sim)
        {
            sim = follower.Sim;
            happened = follower.EventCount;
            Begin();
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
        sim.Step(hands.Take(), brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.P[1].Held.Pack())) : Stick.Idle(sim.P[1]));
        foreach (var e in sim.Events)
        {
            Happen(e);
            if (e.Kind == Ev.Over) SlowMo.Play(0.3f, 0.8f);
        }
        sim.Events.Clear();
    }

    void Happen(in Laser.Sim.Event e) { view.Happen(sim, e); sound.Happen(sim, e); }

    void Show(float dt)
    {
        view.Draw(sim, Here >= 0 ? hands : null, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), open || CountingDown, dt);
        sound.Update(sim, open);
    }

    /// <summary>The game ends by itself. Should its clock and the arena's ever disagree, it goes by the points.</summary>
    protected override int DecideOnTimeout()
    {
        int a = sim.P[0].Score, b = sim.P[1].Score;
        return sim.Over ? sim.Winner : a == b ? -1 : a > b ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new LaserFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }
}
