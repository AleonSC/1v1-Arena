using UnityEngine;
using Watch;
using Watch.Sim;

/// <summary>
/// A dark workshop, two padlocks, and a tailor's dummy that only moves while nobody looks at it. Whoever gets five pins open first is out; whoever
/// it reaches isn't. The rules are in YouWatchIt/Sim (numbers in Rules.cs), how it looks in YouWatchIt/WatchView.cs. This fits it into the arena.
///
/// Online the whole round is sent, and the joiner's machine runs its own a little ahead of it, with their hands on their lock: see
/// YouWatchIt/Sim/Online.cs. Only the host decides when it is over.
/// </summary>
public class YouWatchIt : Scenario
{
    public override string Title => "You Watch It";
    public override Briefing Briefing => new Briefing
    {
        View = "Horror",
        Goal = $"Pick all {Watch.Sim.Rules.Pins} pins of your padlock before your rival, or before it gets you.",
        TimeUp = "Whoever it's after loses",
        Rules = new[]
        {
            ("The dummy", "It only moves while nobody's looking at it. Listen for its steps."),
            ("Head down", "Let go to look up. A pin left half done drops back."),
            ("Stare it down", "If it's after you, look up until it turns on your rival. The nearer it is, the faster."),
            ("The bulb", "It blinks more and more. It can move then too."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Look down and pick", "Hold [Space] or [Click]", "Hold [A] or [RT]"),
            new Briefing.Binding("Look around", "[Mouse]", "[Right stick]"),
        },
    };
    public override float TimeLimit => Watch.Sim.Rules.Bulb;
    public override bool ShowsClock => false; // the bulb is the clock
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    public override int WinsNeeded => 2;

    const float Frame = Watch.Sim.Rules.Frame;

    Match sim;
    WatchView view;
    WatchHud hud;
    WatchAudio sound;
    Brain brain;
    readonly Hands hands = new Hands(); // of whoever plays here
    Foresight.Hands line; // the host's, for what the joiner does
    WatchFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    /// <summary>Who plays at this machine, or -1.</summary>
    static int Here => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? 1 : 0;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        int seed = Random.Range(1, 1000000);
        sim = new Match(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps, wide: false);
        view = new WatchView(transform, sim, Here);
        hud = new WatchHud(Here);
        sound = new WatchAudio(gameObject, Here);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    void Begin()
    {
        view.Reset(sim);
        hud.Reset();
        sound.Reset();
        hands.Reset();
    }

    void OnDestroy() { view?.Destroy(); Resources.UnloadUnusedAssets(); } // its pictures are large; the next round's view already has those it needs

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (Here >= 0 && Time.timeScale > 0f) hands.Read(Controls.LocalWatch());
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled steps
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Frame - 0.001f));
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        // Whoever lost sees more of it than whoever won
        if (sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= (sim.How == End.Out ? 4.6f : sim.Winner < 0 ? 1.8f : 3.2f)) DeclareWinner(sim.Winner);
    }

    /// <summary>The clock waits while the end is looked at.</summary>
    protected override void Tick() => TimeLeft = sim.Over ? TimeLeft + Time.deltaTime : Mathf.Max(sim.Bulb, 0.05f);

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        follower.Run(dt, open && Here >= 0 ? hands.Take().Pack() : 0L);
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
        sim.Step(hands.Take(), brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.P[1].Held.Pack())) : default);
        foreach (var e in sim.Events) Happen(e);
        sim.Events.Clear();
    }

    void Happen(in Watch.Sim.Event e) { view.Happen(sim, e); hud.Happen(sim, e); sound.Happen(sim, e); }

    void Show(float dt)
    {
        view.Draw(sim, hands.Look, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), open, dt);
        hud.Update(sim, view, dt);
        sound.Update(sim, view, open, dt);
    }

    /// <summary>Drawn from the whole round on both machines, so not from data.</summary>
    public override void DrawHud(float[] data)
    {
        if (view != null && UnityEngine.Event.current.type == EventType.Repaint && (open || CountingDown)) hud.Draw(sim, view, open);
    }

    /// <summary>The round ends by itself. Should its clock and the arena's ever disagree, it goes by who it's after.</summary>
    protected override int DecideOnTimeout() => sim.Over ? sim.Winner : sim.Ahead;

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new WatchFollower(NetSession.Watching)).Receive(data);
    }
}
