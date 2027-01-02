using Quiet;
using Quiet.Sim;
using UnityEngine;

/// <summary>
/// A library after closing time, in which only what makes a sound can be seen. Each of them has four books to find and to stamp at the front desk,
/// and the librarian, who can't see, goes for whatever she hears. The rules are in QuietPlease/Sim (numbers in Rules.cs), how it looks in
/// QuietPlease/QuietView.cs. This fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it, with their hands on their player: see
/// QuietPlease/Sim/Online.cs. Only the host decides when it is over.
/// </summary>
public class QuietPlease : Scenario
{
    public override string Title => "Quiet Please";
    public override Briefing Briefing => new Briefing
    {
        View = "Horror",
        Goal = $"Find your {Quiet.Sim.Rules.Books} books and stamp them at the front desk before your rival.",
        TimeUp = "Most books win",
        Rules = new[]
        {
            ("The librarian", "She can't see you, but she hears every step. If she gets you, you lose a book."),
            ("Your books", "They are in your color, and whisper \"here\" when you're near."),
            ("Be quiet", "Sneaking makes no sound. Breathing does: hold your breath when she's close."),
            ("Throw", "Whatever you throw makes a noise, and she goes there. Throw it at your rival."),
            ("Creaks", "Boards marked \"creak\" do just that."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Look", "[Mouse]", "[Right stick]"),
            new Briefing.Binding("Sneak (On, off)", "[C]", "[B]"),
            new Briefing.Binding("Run", "[Left Shift]", "[RB]"),
            new Briefing.Binding("Hold your breath", "Hold [Space]", "Hold [LB]"),
            new Briefing.Binding("Take, stamp", "Hold [E]", "Hold [A]"),
            new Briefing.Binding("Throw", "Hold [Click] or [F]", "Hold [RT]"),
            new Briefing.Binding("Pick what to throw", "[1] [2] [3]", "[D-pad]"),
        },
    };
    public override float TimeLimit => Quiet.Sim.Rules.Seconds;
    public override bool ShowsClock => false; // it has its own
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;

    const float Frame = Quiet.Sim.Rules.Frame;
    const float Ending = 4f; // how long the end is looked at

    Match sim;
    QuietView view;
    QuietHud hud;
    QuietAudio sound;
    Brain brain;
    readonly Hands hands = new Hands(); // of whoever plays here
    Foresight.Hands line; // the host's, for what the joiner does
    QuietFollower follower; // the joiner's, and of whoever watches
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
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps, wide: true);
        view = new QuietView(transform, sim, Here);
        hud = new QuietHud(Here);
        sound = new QuietAudio(gameObject, Here);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    void Begin()
    {
        view.Reset(sim);
        hud.Reset(sim);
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
        if (open && Here >= 0 && Time.timeScale > 0f) hands.Read(Controls.LocalQuiet(), sim.P[Here].Pick);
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
        foreach (var e in sim.Events) Happen(e);
        sim.Events.Clear();
    }

    void Happen(in Quiet.Sim.Event e) { view.Happen(sim, e); hud.Happen(sim, e); sound.Happen(sim, e, view); }

    void Show(float dt)
    {
        view.Draw(sim, Here >= 0 ? hands : null, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), open || CountingDown, dt);
        hud.Update(sim, open, dt);
        sound.Update(sim, hud, open);
    }

    /// <summary>Drawn from the whole game on both machines, so not from data.</summary>
    public override void DrawHud(float[] data)
    {
        if (view != null && UnityEngine.Event.current.type == EventType.Repaint && (open || CountingDown)) hud.Draw(sim, open);
    }

    /// <summary>The game ends by itself. Should its clock and the arena's ever disagree, it goes by the books.</summary>
    protected override int DecideOnTimeout() => sim.Over ? sim.Winner : sim.Ahead;

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new QuietFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }
}
