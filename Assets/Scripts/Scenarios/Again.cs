using Loops;
using Loops.Sim;
using UnityEngine;

/// <summary>
/// Two people on a ship whose last 25 seconds happen over and over. Whatever they do, they do again in every loop that
/// follows, while they themselves do something else: hold a door open, and walk through it the next time. Whoever is in the escape
/// pod first gets away. The rules are in Loops/Sim (numbers in Rules.cs), how it looks in Loops/LoopsView.cs, and the models come
/// from Art/Loops. This fits it into the arena.
///
/// Online the state of the game is sent, and the joiner's machine runs its own a little ahead of it, with their hands on their
/// player: see Loops/Sim/Online.cs. Whether the joiner has hit anybody, and who gets away, only the host decides.
/// </summary>
public class Again : Scenario
{
    public override string Title => "Again";
    public override Briefing Briefing => new Briefing
    {
        View = "Third person",
        Goal = "Be first into the escape pod.",
        TimeUp = "Whoever got further wins",
        Rules = new[]
        {
            (Rules.Loop + " seconds", "Then the ship restarts, and your echo repeats everything you did."),
            ("Help yourself", "Hold the lever now, run through the door next loop. Their echoes open doors for you too."),
            ("Ambush", "Shoves repeat as well. A red floor means one is coming."),
        },
        Controls = new[]
        {
            Briefing.Look,
            new Briefing.Binding("Run", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Hold on, or wait", "Hold [E] or [Right click]", "Hold [O]", "Hold [LT]"),
            new Briefing.Binding("Shove", "[Click] or [F]", "[Enter]", "[RT]"),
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

    Voyage sim;
    LoopsView view;
    LoopsHud hud;
    Brain brain;
    readonly Hands[] hands = { new Hands(), new Hands() };
    Foresight.Hands line; // the host's, for what the joiner does
    LoopsFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc;
    int happened, stride, loop;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        int seed = NetSession.Mode == NetSession.Role.Client ? 1 : Random.Range(1, 1000000);
        sim = new Voyage(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps, wide: true);
        view = new LoopsView(transform);
        hud = new LoopsHud();
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    /// <summary>Everybody to their bunks.</summary>
    void Begin()
    {
        view.Reset(sim);
        hud.Reset();
        loop = sim.Loop;
        for (int p = 0; p < 2; p++)
        {
            hands[p].Reset();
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
        if (open && Time.timeScale > 0f) for (int p = 0; p < 2; p++) if (hands[p].Own) hands[p].Read(Controls.Fps(p), sim.Phase == Phase.Run);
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
        Turned();
        view.Follow(follower.Before, sim);
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) view.Happen(sim, follower.Events[happened % most]);
        Show(dt * follower.Pace);
    }

    void Advance()
    {
        if (open)
        {
            Stick a = hands[0].Take(), b = brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.Live[1].Stick.Pack())) : hands[1].Take();
            sim.Step(a, b);
        }
        Turned();
        view.Tick(sim);
        foreach (var e in sim.Events) view.Happen(sim, e);
        sim.Events.Clear();
    }

    /// <summary>A new loop: everybody looks ahead again. Once for each, even if the host's word should put the joiner back before it.</summary>
    void Turned()
    {
        if (sim.Loop <= loop) return;
        loop = sim.Loop;
        foreach (var h in hands) if (h.Own) h.Wake();
    }

    void Show(float dt)
    {
        view.Draw(sim, hands, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), open, dt);
        hud.Tick(sim, view, open, dt);
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new LoopsFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
