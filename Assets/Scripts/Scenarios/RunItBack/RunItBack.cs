using Tapes;
using Tapes.Sim;
using UnityEngine;

/// <summary>
/// A schoolyard in 1996, two kids and a camcorder. One records a run over everything that stands in the yard; the other films it, and has to
/// run it again. Whoever can't gets a letter. The rules are in RunItBack/Sim (numbers in Rules.cs), how it looks in RunItBack/TapesView.cs. This
/// fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it, with their hands on whoever is theirs: see
/// RunItBack/Sim/Online.cs. When it is over, only the host decides.
/// </summary>
public class RunItBack : Scenario
{
    public override string Title => "Run It Back";
    public override Briefing Briefing => new Briefing
    {
        View = "Parkour",
        Goal = $"Record runs your rival can't copy. Whoever spells {Tapes.Sim.Rules.Word} loses.",
        Clock = $"0:{Tapes.Sim.Rules.Tape:00}/tape",
        Rules = new[]
        {
            ("Record", $"{Tapes.Sim.Rules.Fewest} moves or more. Fall, and the tape is ruined and your turn gone."),
            ("Copy", $"Do the same moves at the same places. Under {Tapes.Sim.Rules.Pass}% you get a letter."),
            ("Film", "Keep your rival in the picture. Only moves you filmed get a sticker on a worn tape."),
            ("Tapes wear out", "First you follow a ghost, later only the stickers, in the end nothing at all."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Run", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Look", "[Mouse]", "[Right stick]"),
            new Briefing.Binding("Jump", "[Space]", "[A]"),
            new Briefing.Binding("Slide", "[C]", "[B]"),
            new Briefing.Binding("Flip", "[Click] or [F]", "[RT]"),
            new Briefing.Binding("Stop the tape", "[R]", "[X]"),
            new Briefing.Binding("Skip a move", "[Q]", "[Y]"),
        },
        Moves = new[]
        {
            new Briefing.Binding("Vault", "Run at something low, [Space]", "Run at something low, [A]"),
            new Briefing.Binding("Wall run", "Jump along a wall, hold [Space]", "Jump along a wall, hold [A]"),
            new Briefing.Binding("Climb", "Jump at a wall, hold [Space]", "Jump at a wall, hold [A]"),
            new Briefing.Binding("Wall kick", "On a wall, [Space] again", "On a wall, [A] again"),
            new Briefing.Binding("Wall flip", "On a wall, [Click]", "On a wall, [RT]"),
            new Briefing.Binding("Back flip", "In the air, [S] + [Click]", "In the air, back + [RT]"),
            new Briefing.Binding("Side flip", "In the air, [A] or [D] + [Click]", "In the air, sideways + [RT]"),
            new Briefing.Binding("Roll", "[C] just before landing", "[B] just before landing"),
        },
    };
    public override bool Endless => true;
    public override bool ShowsClock => false; // the tape has its own
    public override bool OwnCountdown => true; // so has the camcorder
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    public override float ShadowDistance => 55f;

    const float Frame = Tapes.Sim.Rules.Frame;
    const float Ending = 3.4f; // how long the end is looked at

    Match sim;
    TapesView view;
    TapesAudio sound;
    Brain brain;
    readonly Hands hands = new Hands(); // of whoever plays here
    Foresight.Hands line; // the host's, for what the joiner does
    TapesFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    /// <summary>Who plays at this machine, or -1.</summary>
    static int Here => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? 1 : 0;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        // The computer shows how it's done. Between two people, chance decides
        int first = Bot.Active ? 1 : NetSession.Mode == NetSession.Role.Client ? 0 : Random.Range(0, 2);
        sim = new Match(first);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(Random.Range(1, 1000000), Stick.Taps, first, wide: true);
        view = new TapesView(transform);
        sound = new TapesAudio(view);
        if (Bot.Active) { brain = new Brain(Bot.Skill, Random.Range(1, 1000000)); sim.Computer = 1; sim.Puppet = brain; }
        Begin();
        Show(0.02f);
    }

    void Begin() { view.Reset(sim); hands.Reset(); }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (Here >= 0 && Time.timeScale > 0f) hands.Read(open ? Controls.Fps(Here) : default, sim, Here, view.Run, view.Man, dt);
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

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        follower.Run(dt, open && Here >= 0 ? hands.Take().Pack() : new Stick().Pack());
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
        sim.Step(hands.Take(), brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.Held[1].Pack())) : new Stick());
        foreach (var e in sim.Events)
        {
            Happen(e);
            if (e.Kind == Ev.Over) SlowMo.Play(0.3f, 0.8f);
        }
        sim.Events.Clear();
    }

    void Happen(in Tapes.Sim.Event e)
    {
        view.Happen(sim, e);
        if (e.Kind == Ev.Skip || e.Kind == Ev.Next && e.N == 8) hands.Cut();
    }

    void Show(float dt)
    {
        view.Draw(sim, Here >= 0 ? hands : null, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), open || CountingDown, dt);
        sound.Update(sim, open);
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new TapesFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }
}
