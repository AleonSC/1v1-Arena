using Beach;
using Beach.Sim;
using UnityEngine;

/// <summary>
/// Two bathers steal the sea, one bucket at a time. The rules are in WishYouWereHere/Sim (numbers in Rules.cs, the beach and what lies on it in
/// Shore.cs), how it looks in WishYouWereHere/BeachView.cs, and the models come from Art/WishYouWereHere. This fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it: see WishYouWereHere/Sim/Online.cs.
/// </summary>
public class WishYouWereHere : Scenario
{
    public override string Title => "Wish You Were Here";
    public override Briefing Briefing => new Briefing
    {
        View = "Party Game",
        Goal = "Steal more of the sea than your rival.",
        TimeUp = "The fuller tank wins",
        Rules = new[]
        {
            ("Your tank", "Fill anything you find in the sea, then empty it into the tank with your colour. Full to the brim wins at once."),
            ("Containers", "Small ones are quick. Big ones hold more, but slow you down."),
            ("Spilling", "Sprinting spills water. Walking hardly does."),
            ("Lifeguard", "Taking water while the pelican looks costs you all you carry. Go right up to him when he naps and wake him: he looks for your rival."),
            ("Paddle", "Hit your rival and half their water is gone. Not with a wheelbarrow or bathtub in your hands."),
            ("Holes", "Puncture up to 3 containers, even in your rival's hands. They leak for good."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Sprint (spills)", "Hold [Left Shift]", "Hold [LT]"),
            new Briefing.Binding("Take, fill, pour, wake", "Hold [Space]", "Hold [A]"),
            new Briefing.Binding("Paddle", "[E] or [Click]", "[X] or [RT]"),
            new Briefing.Binding("Puncture (3 times)", "[Q]", "[Y]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool ShowsClock => false; // it's on the HUD
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 48f; // the picture is one long view of the beach

    const float Frame = Rules.Frame;
    const float Ending = 5f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Game sim;
    BeachView view;
    BeachHud hud;
    BeachAudio sound;
    Brain brain;
    Foresight.Hands line; // the host's, for what the joiner does
    BeachFollower follower; // the joiner's, and of whoever watches
    Stick hand, tapped;
    bool open;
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
        view = new BeachView(transform);
        hud = new BeachHud();
        sound = new BeachAudio(gameObject);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    void Begin()
    {
        view.Reset(sim);
        hud.Reset(sim);
        hand = tapped = default;
    }

    void OnDestroy() => view?.Destroy();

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
        var f = Controls.LocalThief(); // the same hands as a burglar's
        hand = new Stick { Move = f.Move, Run = f.Run, Use = f.Take, Hit = f.Shove || f.Throw, Poke = f.Poke };
        // Pressed and let go between two steps: it still counts
        tapped.Use |= hand.Use; tapped.Hit |= hand.Hit; tapped.Poke |= hand.Poke;
    }

    /// <summary>For one step of the game: as it will be on every machine.</summary>
    Stick Taken()
    {
        var s = hand;
        s.Use |= tapped.Use; s.Hit |= tapped.Hit; s.Poke |= tapped.Poke;
        tapped = default;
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
            Stick a = Taken(), b = brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.P[1].Held.Pack())) : default;
            bool live = IsPlaying && !sim.Over;
            sim.Step(live ? a : default, live ? b : default);
        }
        view.Tick(sim);
        foreach (var e in sim.Events) Happen(e);
        sim.Events.Clear();
    }

    void Happen(Beach.Sim.Event e)
    {
        view.Happen(sim, e, Me);
        hud.Happen(sim, e, Me);
        sound.Happen(sim, e, Me);
    }

    void Show(float dt)
    {
        view.Draw(sim, Me, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), dt);
        hud.Tick(sim, Me, dt);
        sound.Draw(sim, Me, view, open, dt);
    }

    /// <summary>The game ends by itself. Should its clock and the arena's ever disagree, it goes by the tanks.</summary>
    protected override int DecideOnTimeout()
    {
        float a = sim.P[0].Tank, b = sim.P[1].Tank;
        return sim.Over ? sim.Winner : Mathf.Abs(a - b) < 0.05f ? -1 : a > b ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new BeachFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, Me, open);
    }
}
