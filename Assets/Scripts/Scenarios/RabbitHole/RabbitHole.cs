using Rabbit;
using Rabbit.Sim;
using UnityEngine;

/// <summary>
/// Down the rabbit hole: Alice and the White Rabbit fall side by side, faster and faster, past clocks, keyholes and playing cards that turn
/// in their way. Whoever still has a heart when the other has none wins. The rules are in RabbitHole/Sim (numbers in Rules.cs), how it looks
/// in RabbitHole/RabbitView.cs. This fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it, with their hands on their player: see
/// RabbitHole/Sim/Online.cs. Who is out, only the host decides.
/// </summary>
public class RabbitHole : Scenario
{
    public override string Title => "Rabbit Hole";
    public override Briefing Briefing => new Briefing
    {
        View = "Survival Game",
        Goal = "Fall further than your rival.",
        Rules = new[]
        {
            ("Falling", "The hole never ends, and it only gets faster."),
            ("In the way", "Clock hands, keyholes and playing cards turn, slide and change shape. Fly through the gaps."),
            ("Hearts", $"You have {Rules.Hearts}. Hitting something costs one. No hearts left: you lose."),
            ("Bumping", "Fly into your rival to knock them off course."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Fly", "[W] [A] [S] [D] or [Mouse]", "[Left stick] or [Right stick]"),
        },
    };
    public override bool Endless => true;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;

    const float Ending = 3.4f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Tumble sim;
    RabbitView view;
    RabbitHud hud;
    RabbitAudio sound;
    Brain brain;
    readonly Hands hands = new Hands(); // of whoever plays here
    Foresight.Hands line; // the host's, for what the joiner does
    RabbitFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    /// <summary>Who plays at this machine, or -1.</summary>
    static int Here => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? Joined : 0;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        int seed = NetSession.Mode == NetSession.Role.Client ? 1 : Random.Range(1, 1000000);
        sim = new Tumble(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps, wide: true);
        view = new RabbitView(transform, Here);
        hud = new RabbitHud(Here);
        sound = new RabbitAudio(view.Camera.gameObject, Here);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    void Begin() { view.Reset(sim); hud.Reset(); sound.Reset(); hands.Reset(); }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (open && Here >= 0 && Time.timeScale > 0f) hands.Read(Controls.Fps(Here), sim.P[Here].At);
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (Mathf.Abs(dt - 2f * Rules.Dt) < 0.0012f) dt = 2f * Rules.Dt; // lock to 60 Hz displays: no dropped or doubled steps
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Rules.Dt - 0.001f));
        while (acc >= Rules.Dt - 0.00001f && n++ < 12) { acc -= Rules.Dt; Advance(); }
        if (n >= 12) acc = 0f;
        Show(dt);

        if (sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(sim.Winner);
    }

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        follower.Run(dt, hands.Take().Pack());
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
        Show(open ? dt * follower.Pace : dt); // before the start they are falling already
    }

    void Advance()
    {
        if (!open) return;
        view.Before(sim);
        sim.Step(hands.Take(), brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.P[1].Held.Pack())) : default);
        foreach (var m in sim.Events)
        {
            Happen(m);
            if (m.Kind == Happening.Out) SlowMo.Play(0.3f, 0.9f);
        }
        sim.Events.Clear();
    }

    void Happen(in Moment m) { view.Happen(sim, m); hud.Happen(m); sound.Happen(sim, m); }

    void Show(float dt)
    {
        view.Draw(sim, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Rules.Dt), open, dt);
        hud.Update(sim, open, dt);
        sound.Update(sim, open || CountingDown, open, dt);
    }

    /// <summary>It has no time limit. Should the arena ever stop it, it goes by the hearts.</summary>
    protected override int DecideOnTimeout()
    {
        int a = sim.P[0].Hearts, b = sim.P[1].Hearts;
        return sim.Over ? sim.Winner : a == b ? -1 : a > b ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new RabbitFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || !open && !CountingDown || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, hands, open);
    }
}
