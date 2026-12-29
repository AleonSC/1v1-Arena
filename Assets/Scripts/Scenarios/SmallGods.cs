using Gods;
using Gods.Sim;
using UnityEngine;

/// <summary>
/// Two gods at a table in a hallway that goes on for too long, each with a small planet over a saucer. Sun and rain make their own
/// people do well; meteors, ice ages and bad ideas keep the other's from it. Whoever's people leave first wins. The rules are in
/// Gods/Sim (numbers in Rules.cs), how it looks in Gods/GodsView.cs, and the models come from Art/Gods. This fits it into the arena.
///
/// Online the state of the game is sent, and the joiner's machine runs its own a little ahead of it, with their hands on their
/// planet: see Gods/Sim/Online.cs. What the other god catches, and who leaves first, only the host decides.
/// </summary>
public class SmallGods : Scenario
{
    public override string Title => "Small Gods";
    public override Briefing Briefing => new Briefing
    {
        View = "First person",
        Goal = "Raise tiny people on your planet until they launch a rocket.",
        TimeUp = "Whoever's people have got further wins",
        Rules = new[]
        {
            ("Green is good", "Dry land needs rain, wet land needs sun. People spread over green land and get on by themselves."),
            ("Faith", "The more people you have, the more faith you get. It pays for miracles."),
            ("Look up", "On their planet your hands do harm: meteors, ice ages, bad ideas."),
            ("Catch", "Look at a meteor on its way to you and throw it back. That's free, and faster."),
            ("Lift-off", "A finished rocket takes 7 seconds to leave. One hit stops it."),
        },
        Controls = new[]
        {
            Briefing.Look,
            new Briefing.Binding("Turn your planet", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Sun, or a meteor", "[Click] or [F]", "[Enter]", "[RT]"),
            new Briefing.Binding("Rain, or an ice age", "[Right click] or [E]", "[O]", "[LT]"),
            new Briefing.Binding("A good idea, or a bad one", "Hold [Space]", "Hold [Right Shift]", "Hold [A]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    /// <summary>There's no time left to show once it's over.</summary>
    public override bool ShowsClock => sim == null || !sim.Over;

    const float Frame = Rules.Frame;
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Creation sim;
    GodsView view;
    GodsHud hud;
    Brain brain;
    readonly Hands[] hands = { new Hands(), new Hands() };
    Foresight.Hands line; // the host's, for what the joiner does
    GodsFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc;
    int happened, stride;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        int seed = NetSession.Mode == NetSession.Role.Client ? 1 : Random.Range(1, 1000000);
        sim = new Creation(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Gesture.Taps, wide: true);
        view = new GodsView(transform);
        hud = new GodsHud();
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    /// <summary>Everybody to their places.</summary>
    void Begin()
    {
        view.Reset(sim);
        hud.Reset();
        for (int p = 0; p < 2; p++)
        {
            hands[p].Reset(sim.G[p].Yaw, sim.G[p].Pitch);
            hands[p].Own = !NetSession.Watching && (NetSession.Mode == NetSession.Role.Client ? p == Joined : p == 0 || brain == null && NetSession.Mode == NetSession.Role.Offline);
        }
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (open && Time.timeScale > 0f) for (int p = 0; p < 2; p++) if (hands[p].Own) hands[p].Read(Controls.Fps(p), view.Slow(p));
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

    /// <summary>The game's own clock counts. Once it has run out there's still something to see.</summary>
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
        view.Follow(follower.Before, sim, follower.Lead);
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) view.Happen(sim, follower.Events[happened % most]);
        Show(dt * follower.Pace);
    }

    void Advance()
    {
        if (open)
        {
            Gesture a = hands[0].Take(), b = brain != null ? brain.Think(sim, 1) : line != null ? Gesture.Unpack(line.For(sim.Tick + 1, sim.G[1].Held.Pack())) : hands[1].Take();
            sim.Step(a, b);
        }
        view.Tick(sim);
        foreach (var e in sim.Events) view.Happen(sim, e);
        sim.Events.Clear();
    }

    void Show(float dt)
    {
        view.Draw(sim, hands, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), open, dt);
        hud.Tick(sim, open, dt);
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new GodsFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
