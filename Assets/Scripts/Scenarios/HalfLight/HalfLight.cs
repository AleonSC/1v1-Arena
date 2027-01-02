using HalfPipe;
using HalfPipe.Sim;
using UnityEngine;

/// <summary>
/// Two light cycles in a white half pipe under a blue sky, up to 1,000 miles an hour. Now and then the pipe closes to a tunnel, and they can
/// ride over the roof. Each leaves a wall of light: beside it the other one gets faster, touching it costs. A dash makes them faster, or knocks the other one aside. The rules are in HalfLight/Sim
/// (numbers in Rules.cs, the track in Track.cs), how it looks in HalfLight/HalfView.cs. This fits it into the arena.
///
/// Online the whole race is sent, and the joiner's machine runs its own a little ahead of it: see HalfLight/Sim/Online.cs.
/// </summary>
public class HalfLight : Scenario
{
    public override string Title => "Half Light";
    public override Briefing Briefing => new Briefing
    {
        View = "Racing Game",
        Goal = "Be the first over the line.",
        TimeUp = "Whoever is ahead wins",
        Rules = new[]
        {
            ("Speed", "It comes by itself. Arrows and a slipstream take you to 1,000 mph."),
            ("Arrows", "Each gives you 32 mph."),
            ("Yellow gates", "Go around them. A crash costs a lot of speed."),
            ("Walls of light", "Ride beside your rival's for a slipstream. Touch it, and you slow down."),
            ("Dash", "A burst of speed. Steer into your rival with it to knock them aside."),
            ("Tunnels", "Ride over the roof. Get down before it ends."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Steer", "[A] [D]", "[Left stick]"),
            new Briefing.Binding("Brake (Hold)", "[S]", "[LT]"),
            new Briefing.Binding("Dash", "[Space]", "[A]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const float Ending = 3.4f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Race sim;
    HalfView view;
    HalfHud hud;
    HalfAudio sound;
    Brain brain;
    Stick hand;
    Foresight.Hands line; // the host's, for what the joiner does
    HalfFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    /// <summary>Who plays at this machine, or -1.</summary>
    static int Here => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? Joined : 0;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        sim = new Race();
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(Random.Range(1, 1000000), Stick.Taps);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        view = new HalfView(transform, Here);
        hud = new HalfHud(Here);
        sound = new HalfAudio(gameObject, Here);
        Show(0.02f);
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (Here >= 0 && Time.timeScale > 0f) { var d = Controls.LocalDrive(); hand = open ? new Stick { Steer = d.Steer, Brake = d.Brake, Dash = d.Drift || d.Boost } : default; }
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (Mathf.Abs(dt - Rules.Dt) < 0.0012f) dt = Rules.Dt; // lock to 60 Hz displays: no dropped or doubled steps
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Rules.Dt - 0.001f));
        while (acc >= Rules.Dt - 0.00001f && n++ < 6) { acc -= Rules.Dt; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(sim.Winner);
    }

    /// <summary>The clock waits while the end is looked at.</summary>
    protected override void Tick() { if (sim.Over) TimeLeft += Time.deltaTime; }

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        follower.Run(dt, hand.Pack());
        if (!follower.Ready) { Show(dt); return; }
        if (sim != follower.Sim)
        {
            sim = follower.Sim;
            happened = follower.EventCount;
            view.Reset(); hud.Reset();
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
        // The host's own hands are rounded as the joiner's are, so that both ride the same
        sim.Step(Stick.Unpack(hand.Pack()), brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.Riders[1].Held.Pack())) : default);
        foreach (var m in sim.Events) Happen(m);
        sim.Events.Clear();
    }

    void Happen(in Moment m) { view.Happen(sim, m); hud.Happen(sim, m); sound?.Happen(sim, view, m); }

    void Show(float dt)
    {
        view.Draw(sim, open ? Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Rules.Dt) : 1f, dt);
        hud.Update(sim, view, open, dt);
        sound?.Update(sim, view, open, dt);
    }

    /// <summary>Nobody got there in time: whoever is ahead.</summary>
    protected override int DecideOnTimeout() => sim.Over ? sim.Winner : sim.First;

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new HalfFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || !open && !CountingDown || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
