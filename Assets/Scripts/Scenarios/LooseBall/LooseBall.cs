using Giants;
using Giants.Sim;
using UnityEngine;

/// <summary>
/// The two take turns at being the ball in a football match between giants, and whoever is kicked least wins. The rules are in LooseBall/Sim
/// (numbers in Rules.cs, the men in Man.cs), how it looks in LooseBall/GiantsView.cs, and the models come from Art/LooseBall. This fits it into the
/// arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it: see LooseBall/Sim/Online.cs.
/// </summary>
public class LooseBall : Scenario
{
    public override string Title => "Loose Ball";
    public override Briefing Briefing => new Briefing
    {
        View = "Party Game",
        Goal = "Take turns being the ball. Get kicked less than your rival.",
        TimeUp = "Fewer kicks wins",
        Rules = new[]
        {
            ("Turns", Rules.Turns / 2 + " turns each, " + Rules.Turn.ToString("0") + " seconds long. Every kick counts against you."),
            ("Orange lines", "That's where the next kick goes. Get off them."),
            ("Giants", "The longer your turn lasts, the more of them come after you."),
            ("Draw", "Same number of kicks: whoever stayed untouched longest wins."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Roll", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Dash", "[Space]", "[A]"),
        },
    };
    public override float TimeLimit => Rules.Whole;
    public override bool ShowsClock => false; // it's on the big sign
    public override bool UsesMouse => false;
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 110f;

    const float Frame = Rules.Frame;
    const float Ending = 6f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Game sim;
    GiantsView view;
    GiantsHud hud;
    GiantsAudio sound;
    Brain brain;
    Foresight.Hands line; // the host's, for what the joiner does
    GiantsFollower follower; // the joiner's, and of whoever watches
    Stick hand;
    bool open, tapped;
    float acc, ending;
    int happened, stride;

    /// <summary>Who sits at this machine, or -1.</summary>
    static int Me => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? Joined : 0;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        int seed = NetSession.Mode == NetSession.Role.Client ? 1 : Random.Range(1, 1000000);
        sim = new Game(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps, wide: false);
        view = new GiantsView(transform);
        hud = new GiantsHud();
        sound = new GiantsAudio(gameObject);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    void Begin()
    {
        view.Reset(sim);
        hud.Reset(sim);
        hand = default;
        tapped = false;
    }

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (open && Me >= 0 && Time.timeScale > 0f) Read();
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

    void Read()
    {
        var f = Controls.LocalBall();
        hand = new Stick { Move = f.Move, Dash = f.Dash };
        tapped |= f.Dash; // pressed and let go between two steps: it still counts
    }

    /// <summary>For one step of the game: as it will be on every machine.</summary>
    Stick Taken()
    {
        var s = hand;
        s.Dash |= tapped;
        tapped = false;
        return Stick.Unpack(s.Pack());
    }

    /// <summary>The clock waits while the end is looked at.</summary>
    protected override void Tick() => TimeLeft = sim.Over ? TimeLeft + Time.deltaTime : Mathf.Max(sim.Left, 0.05f);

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
            Begin();
        }
        open = sim.Tick > 0 || follower.Pace > 0f;
        view.Follow(follower.Before, sim);
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) Happen(follower.Events[happened % most]);
        Show(dt * follower.Pace);
    }

    void Advance()
    {
        if (open)
        {
            Stick a = Taken(), b = brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.Held[1].Pack())) : default;
            bool live = IsPlaying && !sim.Over;
            sim.Step(live ? a : default, live ? b : default);
        }
        view.Tick(sim);
        foreach (var e in sim.Events) Happen(e);
        sim.Events.Clear();
    }

    void Happen(Giants.Sim.Event e)
    {
        view.Happen(sim, e);
        hud.Happen(sim, e, Me);
        sound.Happen(sim, e, Me, view);
    }

    void Show(float dt)
    {
        view.Draw(sim, Me, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), dt);
        hud.Tick(sim, dt);
        sound.Draw(sim, Me, view, open, dt);
    }

    /// <summary>The game ends by itself. Should its clock and the arena's ever disagree, it goes by the kicks.</summary>
    protected override int DecideOnTimeout() => sim.Over ? sim.Winner : sim.Ahead;

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new GiantsFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, Me);
    }
}
