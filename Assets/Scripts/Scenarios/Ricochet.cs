using Neon;
using Neon.Sim;
using UnityEngine;

/// <summary>
/// Dodgeball in a glass box, at night, in suits of light: the balls come off every wall, and whoever is quick bends out of their way
/// or takes them out of the air. The rules are in Neon/Sim (numbers in Rules.cs), how it looks in Neon/NeonView.cs, and the suit
/// comes from Art/Neon. This fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it, with their hands on their player: see
/// Neon/Sim/Online.cs. Whether the joiner has hit anybody, only the host decides.
/// </summary>
public class Ricochet : Scenario
{
    public override string Title => "Ricochet";
    public override Briefing Briefing => new Briefing
    {
        View = "3D dodgeball",
        Goal = "Put out all " + Rules.Lights + " lights on their suit.",
        TimeUp = "Most lights left, or next hit wins",
        Rules = new[]
        {
            ("Throw", "Balls bounce off every wall. The line shows where yours goes."),
            ("Dodge", "Hold it standing still: your feet lock, and you bend where you push. Forwards jumps."),
            ("On the move", "Dodge while running to dive, slide or flip."),
            ("Catch", "Press dodge just before a ball gets to you. It costs them a light."),
            ("White balls", "Harmless. Run up to one to take it."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Aim", "[Mouse]", "[I] [J] [K] [L]", "[Right stick]"),
            new Briefing.Binding("Throw (hold for more)", "[Click] or [F]", "[Enter]", "[RT]"),
            new Briefing.Binding("Dodge and catch", "[Space] or [Right click]", "[Right Shift] or [O]", "[A] or [LT]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;

    const float Frame = Rules.Frame;
    const float Ending = 4.4f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Game sim;
    NeonView view;
    NeonHud hud;
    Brain brain;
    readonly Hands[] hands = { new Hands(), new Hands() };
    Foresight.Hands line; // the host's, for what the joiner does
    NeonFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        bool joiner = NetSession.Mode == NetSession.Role.Client;
        int seed = joiner ? 1 : Random.Range(1, 1000000);
        sim = new Game(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps, wide: true);
        view = new NeonView(transform);
        hud = new NeonHud();
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin(false);
        Show(0.02f);
    }

    /// <summary>Everybody to their places. arrived: they are already playing.</summary>
    void Begin(bool arrived)
    {
        view.Reset(sim, arrived);
        hud.Reset();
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
        if (open && Time.timeScale > 0f) for (int p = 0; p < 2; p++) if (hands[p].Own) Read(p);
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Frame - 0.001f));
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(sim.Winner);
    }

    void Read(int p)
    {
        // Where the rival is from here: hands without a mouse keep their aim on them
        Court.Angles(p, Vector3.Lerp(sim.Poses[1 - p].At[Stance.Hips], sim.Poses[1 - p].Heart, 0.6f) - sim.Muzzle(p), out float yaw, out float pitch);
        bool mouse = !Controls.OnPad(p) && (p == 0 || Controls.SoloMachine);
        hands[p].Read(Controls.Fps(p), new Vector2(yaw, pitch), mouse, sim.R[p].Winding, Mathf.Min(0.1f, Time.unscaledDeltaTime));
    }

    /// <summary>The clock waits while the end is looked at, and goes on into overtime.</summary>
    protected override void Tick() => TimeLeft = sim.Over ? TimeLeft + Time.deltaTime : Mathf.Max(sim.Left, 0.05f);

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
            Begin(sim.Tick > 120);
        }
        open = sim.Tick > 0 || follower.Pace > 0f;
        view.Follow(follower.Before, sim);
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) view.Happen(sim, follower.Events[happened % most]);
        Show(dt * follower.Pace);
    }

    void Advance()
    {
        if (open)
        {
            Stick a = hands[0].Take(), b = brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.R[1].Held.Pack())) : hands[1].Take();
            bool live = IsPlaying && !sim.Over;
            sim.Step(live ? a : Stick.Idle(sim.R[0]), live ? b : Stick.Idle(sim.R[1]));
        }
        view.Tick(sim);
        foreach (var e in sim.Events)
        {
            view.Happen(sim, e);
            // Time holds its breath
            if (e.Kind == Ev.Coming) SlowMo.Play(0.28f, 0.45f);
            else if (e.Kind == Ev.Catch) SlowMo.Play(0.35f, 0.30f);
            else if (e.Kind == Ev.Hit && !sim.Over) SlowMo.Play(0.35f, 0.22f);
            else if (e.Kind == Ev.Won) SlowMo.Play(0.22f, 1.5f);
        }
        sim.Events.Clear();
    }

    void Show(float dt)
    {
        view.Draw(sim, hands, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), open, dt);
        hud.Tick(sim, view, dt);
    }

    /// <summary>The game ends by itself. Should its clock and the arena's ever disagree, it goes by the lights.</summary>
    protected override int DecideOnTimeout()
    {
        if (sim.Over) return sim.Winner;
        int a = sim.R[0].Lights, b = sim.R[1].Lights;
        return a == b ? -1 : a > b ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new NeonFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
