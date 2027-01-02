using Crunch;
using Crunch.Sim;
using UnityEngine;

/// <summary>
/// Two gods sit cross-legged above a galaxy each and move it by hand. They throw its planets into the other one's black hole. One that eats
/// too much swallows the universe, one without planets has nothing left to be a galaxy of. The rules are in BigCrunch/Sim (numbers in Rules.cs,
/// the galaxies in Heavens.cs, the planets in Swarm.cs), how it looks in BigCrunch/CrunchView.cs. This fits it into the arena.
///
/// Online the galaxies are sent, and the joiner's machine runs its own a little ahead of them: see BigCrunch/Sim/Online.cs. Thirty-six thousand
/// planets are too many to send, so each machine has its own, and the joiner's are kept to how many the host counts.
/// </summary>
public class BigCrunch : Scenario
{
    public override string Title => "Big Crunch";
    public override Briefing Briefing => new Briefing
    {
        View = "Sports Game",
        Goal = "Throw planets into your rival's black hole until it swallows the universe.",
        TimeUp = "The smaller black hole wins",
        Rules = new[]
        {
            ("Black hole", "The ring around it fills up with every planet it eats. Full: you lose."),
            ("Planets", "They are your ammo. Without any you become a rogue black hole, and lose."),
            ("Steal planets", "Brush past a small galaxy. Throws that miss your black hole are yours too."),
            ("Small galaxies", "Full of planets. But swallow their black hole, and yours grows."),
            ("Aim", "The dots show where your throw will fly. White: it hits."),
            ("Powers", "Three help you, three hurt your rival."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move your galaxy", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Aim", "[Mouse]", "[Right stick]"),
            new Briefing.Binding("Throw planets (Hold)", "[Click] or [Space]", "[RT]"),
            new Briefing.Binding("Halo: throws bounce off", "[Q]", "[X]"),
            new Briefing.Binding("Swift Hands: throw faster", "[E]", "[Y]"),
            new Briefing.Binding("White Hole: shrink yours", "[R]", "[B]"),
            new Briefing.Binding("Famine: theirs eats faster", "[F]", "[LB]"),
            new Briefing.Binding("Dead Weight: slow them", "[C]", "[LT]"),
            new Briefing.Binding("Quake: shake theirs loose", "[V]", "[RB]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const float Ending = 4.4f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Heavens sim;
    Swarm swarm;
    CrunchView view;
    CrunchHud hud;
    CrunchAudio sound;
    Brain brain;
    Stick hand;
    Foresight.Hands line; // the host's, for what the joiner does
    CrunchFollower follower; // the joiner's, and of whoever watches
    bool open, pointed;
    float acc, ending, aim, aimed;
    Vector2 mouse;
    int happened, stride;

    /// <summary>Who plays at this machine, or -1.</summary>
    static int Here => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? Joined : 0;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        sim = new Heavens();
        swarm = new Swarm(Random.Range(1, 1000000));
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(Random.Range(1, 1000000), Stick.Taps, wide: true);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        view = new CrunchView(transform, Here);
        hud = new CrunchHud(Here);
        sound = new CrunchAudio(gameObject, Here);
        view.Before(sim);
        Show(0.02f);
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (Here >= 0 && Time.timeScale > 0f) Read();
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (Mathf.Abs(dt - Rules.Dt) < 0.0012f) dt = Rules.Dt; // lock to 60 Hz displays: no dropped or doubled steps
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Rules.Dt - 0.001f));
        while (acc >= Rules.Dt - 0.00001f && n++ < 4) { acc -= Rules.Dt; Advance(); }
        if (n >= 4) acc = 0f;
        Show(dt);

        if (sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(1 - sim.Loser);
    }

    /// <summary>The clock waits while the end is looked at.</summary>
    protected override void Tick() { if (sim.Over) TimeLeft += Time.deltaTime; }

    /// <summary>What whoever plays here does. They aim with the mouse or the right stick, and at the rival as long as they use neither.</summary>
    void Read()
    {
        if (!open) { hand = default; return; }
        var f = Controls.LocalCrunch();
        Vector2 at = view.At[Here], way = view.At[1 - Here] - at;
        aimed -= Time.deltaTime;
        if (f.HasMouse && (f.Mouse - mouse).sqrMagnitude > 1e-9f) { mouse = f.Mouse; pointed = true; }
        if (f.Aim.sqrMagnitude > 0.09f) { way = f.Aim; aimed = 0.4f; pointed = false; aim = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg; }
        else if (pointed && !Controls.OnPad) { var to = view.Eye.Ground(mouse) - at; if (to.sqrMagnitude > 1f) way = to; }
        if (aimed <= 0f || f.Aim.sqrMagnitude > 0.09f) aim = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg; // a stick that is let go of along with the throw still counts
        int cast = (f.Halo ? 1 : 0) | (f.Swift ? 2 : 0) | (f.White ? 4 : 0) | (f.Famine ? 8 : 0) | (f.Lead ? 16 : 0) | (f.Quake ? 32 : 0);
        hand = new Stick { Move = f.Move, Aim = aim, Hold = f.Throw, Cast = cast };
    }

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
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++)
        {
            var m = follower.Events[happened % most];
            swarm.Happen(sim, m, Mathf.Max(0, sim.Tick - m.Tick) * Rules.Dt);
            Happen(m);
        }
        // The planets here go at the pace of the galaxies
        float pace = open ? dt * follower.Pace : 0f;
        acc += pace;
        int n = 0;
        while (acc >= Rules.Dt - 0.00001f && n++ < 4) { acc -= Rules.Dt; swarm.Step(sim); swarm.Match(sim); sound?.Hear(swarm); hud.Hear(swarm); }
        if (n >= 4) acc = 0f;
        Show(open ? pace : dt);
    }

    void Advance()
    {
        if (!open) return;
        view.Before(sim);
        // The host's own hands are rounded as the joiner's are, so that both play the same
        sim.Step(Stick.Unpack(hand.Pack()), brain != null ? brain.Think(sim, 1, swarm) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.G[1].Held.Pack())) : default);
        foreach (var m in sim.Events) { swarm.Happen(sim, m, 0f); Happen(m); }
        sim.Events.Clear();
        swarm.Step(sim);
        swarm.Tell(sim);
        sound?.Hear(swarm);
        hud.Hear(swarm);
    }

    void Happen(in Moment m) { view.Happen(sim, m); hud.Happen(sim, m); sound?.Happen(sim, m); }

    void Show(float dt)
    {
        bool ahead = follower != null && follower.Ready;
        view.Draw(sim, swarm, open ? Mathf.Clamp01(ahead ? follower.Blend : acc / Rules.Dt) : 1f, open ? Mathf.Clamp01(acc / Rules.Dt) : 1f, dt);
        hud.Update(sim, open, dt);
        sound?.Update(sim, open, dt);
    }

    /// <summary>Nobody lost in time: the smaller black hole wins.</summary>
    protected override int DecideOnTimeout() => sim.Over ? 1 - sim.Loser : sim.Lighter;

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new CrunchFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || !open && !CountingDown || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
