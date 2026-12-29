using Ends;
using Ends.Sim;
using UnityEngine;

/// <summary>
/// Cleaning up a space station without any weight: two astronauts put things back, plug cables in and strap it all down, and take
/// each other's jobs over. Nobody says what's right until Mission Control looks at every job at the end. The rules are in Ends/Sim
/// (numbers in Rules.cs), how it looks in Ends/EndsView.cs, and the models come from Art/Ends. This fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it, with their hands on their astronaut:
/// see Ends/Sim/Online.cs. What becomes of the other one, only the host decides.
/// </summary>
public class LooseEnds : Scenario
{
    public override string Title => "Loose Ends";
    public override Briefing Briefing => new Briefing
    {
        View = "First person, no gravity",
        Goal = "Do more jobs right than your rival before Mission Control inspects.",
        TimeUp = "Each right job is +1, each wrong one -1",
        Rules = new[]
        {
            ("Put back", "Food, tools and cargo go where their label is. SOAP isn't SOUP."),
            ("Plug in", "Every cable fits every port. Only one is right."),
            ("Strap down", "The engines fire 3 times and fling whatever's loose. That's you too, so hold on."),
            ("Take over", "A job counts for whoever did it last. Undo their straps to redo it."),
            ("Inspection", "Nobody tells you what's wrong until the end."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Float where you look", "[Mouse] + [W] [A] [S] [D]", "[I] [J] [K] [L] + [Arrows]", "[Sticks]"),
            new Briefing.Binding("Take, put, plug in", "[Click] or [F]", "[Enter]", "[RT]"),
            new Briefing.Binding("Strap, undo straps", "Hold [Click] or [F]", "Hold [Enter]", "Hold [RT]"),
            new Briefing.Binding("Push off a wall", "[Space]", "[Right Shift]", "[A]"),
            new Briefing.Binding("Hold on", "Hold [Space]", "Hold [Right Shift]", "Hold [A]"),
            new Briefing.Binding("Throw, or shove", "[Right click] or [E]", "[O]", "[LT]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    /// <summary>There's no time left to show during the inspection.</summary>
    public override bool ShowsClock => sim == null || !sim.Over;

    const float Frame = Rules.Frame;
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Cleanup sim;
    EndsView view;
    EndsHud hud;
    Brain brain;
    readonly Grip[] hands = { new Grip(), new Grip() };
    Foresight.Hands line; // the host's, for what the joiner does
    EndsFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc;
    int happened, stride;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        int seed = NetSession.Mode == NetSession.Role.Client ? 1 : Random.Range(1, 1000000);
        sim = new Cleanup(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps, wide: true);
        view = new EndsView(transform);
        hud = new EndsHud();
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
            hands[p].Reset(sim.C[p].Yaw);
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
        if (open && Time.timeScale > 0f) for (int p = 0; p < 2; p++) if (hands[p].Own) hands[p].Read(Controls.Fps(p));
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Frame - 0.001f));
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (sim.Done && IsPlaying) DeclareWinner(sim.Report.Winner);
    }

    /// <summary>The game's own clock counts. Once it has run out there's still the inspection to come.</summary>
    protected override void Tick() => TimeLeft = Mathf.Max(0.01f, sim.Left);

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        follower.Run(dt, hands[Joined].Now.Pack());
        if (!follower.Ready) { Show(dt); return; }
        if (sim != follower.Sim)
        {
            sim = follower.Sim; // the host has dealt the labels
            happened = follower.EventCount;
            Begin();
        }
        open = sim.Tick > 0 || follower.Pace > 0f;
        view.Follow(follower.Before, sim, dt);
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) view.Happen(sim, follower.Events[happened % most]);
        Show(open ? dt * follower.Pace : dt);
    }

    void Advance()
    {
        if (open)
        {
            Stick a = hands[0].Take(), b = brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.C[1].Held.Pack())) : hands[1].Take();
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
        (follower = follower ?? new EndsFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
