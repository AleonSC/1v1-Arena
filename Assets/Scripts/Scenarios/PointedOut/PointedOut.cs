using Pointed;
using Pointed.Sim;
using UnityEngine;

/// <summary>
/// One of 3000 visitors to a convention is a player. The other one looks for them in what is an ordinary find-the-person picture, with a
/// mouse pointer: which is as high as a house to the one in the crowd. The rules are in PointedOut/Sim (numbers in Rules.cs), who is on the
/// screen where in PointedOut/PointView.cs, and how it is drawn in PointedOut/PointEye.cs. This fits it into the arena.
///
/// Online the whole game is sent except for the crowd, which both throw from the same number. The joiner's machine runs its own a little
/// ahead of it, with their hands on their side: see PointedOut/Sim/Online.cs. When it is over, only the host decides.
/// </summary>
public class PointedOut : Scenario
{
    public override string Title => "Pointed Out";
    public override Briefing Briefing => new Briefing
    {
        View = "Hide and Seek",
        Goal = Roles(),
        RolesToCome = seeks < 0,
        TimeUp = "The seeker wins",
        Rules = new[]
        {
            ("Tickets", $"Stand by one for a second to take it. The seeker then sees roughly where."),
            ("Copied looks", $"The hider can look like anyone next to them for {Pointed.Sim.Rules.WearTime:0} seconds, then waits {Pointed.Sim.Rules.WearWait:0}."),
            ("Wrong person", $"Turns the seeker's pointer into an hourglass for {Pointed.Sim.Rules.Hourglass:0} seconds."),
            ("The crowd", "People stroll away from the pointer and pretend it isn't there. Nobody but the hider runs. Some look nearly like them."),
        },
        Controls = Keys(),
    };
    public override float TimeLimit => Pointed.Sim.Rules.Seconds;
    public override bool ShowsClock => false; // it has its own
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;

    const float Frame = Pointed.Sim.Rules.Frame;
    const float Ending = 3.4f; // how long the end is looked at

    static int lastSeeks = -1; // so the roles swap every time

    int seeks = -1; // which player seeks; the joiner's machine learns it from the host
    Match sim;
    PointView view;
    PointHud hud;
    PointAudio sound;
    Brain brain;
    readonly Hands hands = new Hands(); // of whoever plays here
    Foresight.Hands line; // the host's, for what the joiner does
    PointFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    /// <summary>Who plays at this machine, or -1.</summary>
    static int Here => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? 1 : 0;
    bool IHide => Here >= 0 && Here != seeks;

    /// <summary>Who is who, and what they're after.</summary>
    string Roles()
    {
        string find = "find your rival in the crowd and click on them", hide = $"collect {Pointed.Sim.Rules.Needed} tickets before the giant pointer finds you";
        if (seeks < 0) return $"One of you hides in a crowd: {hide}. The other seeks: {find}.";
        bool seeker = GameManager.LocalPlayer == seeks;
        return $"You are {UI.Colored(seeker ? "the seeker" : "the hider", UI.Accent)}: {(seeker ? find : hide)}.";
    }

    Briefing.Binding[] Keys()
    {
        var music = new Briefing.Binding("Music", "[M]", "");
        if (seeks < 0) return new[] { new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Left stick]"), new Briefing.Binding("Look or point", "[Mouse]", "[Right stick]"), music };
        int hides = 1 - seeks;
        return new[]
        {
            new Briefing.Binding("Move the view", "[W] [A] [S] [D]", "[Left stick]") { Only = seeks },
            new Briefing.Binding("Pointer", "[Mouse]", "[Right stick]") { Only = seeks },
            new Briefing.Binding("Point out", "[Click] or [F]", "[RT]") { Only = seeks },
            new Briefing.Binding("Zoom (Hold)", "[Right click] or [E]", "[LT]") { Only = seeks },
            new Briefing.Binding("Walk", "[W] [A] [S] [D]", "[Left stick]") { Only = hides },
            new Briefing.Binding("Look", "[Mouse]", "[Right stick]") { Only = hides },
            new Briefing.Binding("Run (Hold)", "[Left Shift]", "[A]") { Only = hides },
            new Briefing.Binding("Copy a look", "[Right click] or [E]", "[LT]") { Only = hides },
            new Briefing.Binding("Wear it", "[Q]", "[Y]") { Only = hides },
            music,
        };
    }

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        view = new PointView(transform);
        hud = new PointHud();
        sound = new PointAudio(view);
        if (NetSession.Mode == NetSession.Role.Client) return; // everything else once it's known who is who

        seeks = lastSeeks < 0 ? Random.Range(0, 2) : 1 - lastSeeks;
        lastSeeks = seeks;
        int seed = Random.Range(1, 1000000);
        sim = new Match(seed, seeks);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps, seeks, wide: true);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    void Begin()
    {
        view.Reset(sim);
        hud.Reset(); sound.Reset();
        if (Here >= 0) hands.Reset(sim, Here);
    }

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (sim != null && open && Here >= 0 && Time.timeScale > 0f)
        {
            if (IHide) hands.Look(Controls.Fps(Here)); else hands.Point(Controls.Fps(Here), view, Controls.OnPad, sim.Glass <= 0f && sim.Stab <= 0f && !sim.Over, dt);
        }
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

    /// <summary>The clock waits while the end is looked at.</summary>
    protected override void Tick() { if (sim != null) TimeLeft = sim.Over ? TimeLeft + Time.deltaTime : Mathf.Max(sim.Left, 0.05f); }

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) return;
        follower.Run(dt, open && Here >= 0 && sim != null ? hands.Take().Pack() : new Stick { Seeks = follower.About == 1, Who = Match.Nobody }.Pack());
        if (!follower.Ready) return;
        if (sim != follower.Sim)
        {
            sim = follower.Sim;
            seeks = sim.Seeks;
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
        var mine = hands.Take();
        var other = brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.Held[1].Pack())) : sim.Held[1];
        sim.Step(mine, other);
        foreach (var e in sim.Events)
        {
            Happen(e);
            if (e.Kind == Ev.Over) SlowMo.Play(0.3f, 0.7f);
        }
        sim.Events.Clear();
    }

    void Happen(in Pointed.Sim.Event e) { view.Happen(e); hud.Happen(sim, e, IHide); sound.Happen(sim, e, IHide, Here >= 0); }

    void Show(float dt)
    {
        view.Tick(sim, Here >= 0 ? hands : null, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), dt);
        hud.Tick(sim, IHide, dt);
        sound.Update(sim, open, IHide);
    }

    public override void DrawHud(float[] data) { if (sim != null) hud.Draw(sim, view, Here >= 0 ? hands : null, open); }

    /// <summary>The game ends by itself. Should its clock and the arena's ever disagree, the seeker wins.</summary>
    protected override int DecideOnTimeout() => sim.Over ? sim.Winner : seeks;

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new PointFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }
}
