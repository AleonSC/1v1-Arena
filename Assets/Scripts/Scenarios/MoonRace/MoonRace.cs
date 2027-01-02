using Lunar;
using Lunar.Sim;
using UnityEngine;

/// <summary>
/// Two children's race to the moon: land softly and with fuel to spare, dig up what you can lift, and be back in your hoop before time is up.
/// The rules are in MoonRace/Sim (numbers in Rules.cs, the ground and what is in it in Luna.cs), how it looks in MoonRace/LunarView.cs, and the
/// models come from Art/MoonRace. This fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it: see MoonRace/Sim/Online.cs.
/// </summary>
public class MoonRace : Scenario
{
    public override string Title => "Moon Race";
    public override Briefing Briefing => new Briefing
    {
        View = "Party Game",
        Goal = "Land, collect samples and get back to space with more points than your rival.",
        TimeUp = "Samples that aren't back in space don't count",
        Rules = new[]
        {
            ("Landing", "Points for a soft touchdown, for fuel left over and for hitting the rings of your colour."),
            ("Samples", "Dig them up. Heavy ones are worth more, but they slow you down and need more fuel to lift."),
            ("Storing", "Empty your bag at your lander, then go and get more."),
            ("Fuel cans", "There are two on the moon. Each one you bring to your lander adds " + Mathf.RoundToInt(Rules.Can) + "% fuel, so it can lift more."),
            ("Take off", "Climb back in, then fly through your hoop with what you have. First one home gets " + Rules.First + " points, and the other has " + Rules.LastCall + " seconds left."),
            ("Flag", "The first flag on the hill in the middle is worth " + Rules.Flag + "."),
            ("Crashes", "Your lander can be taped up again, but that costs time and fuel."),
            ("Bumping", "Hop into your rival and they drop the last thing in their bag."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Steer, walk", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Look", "[Mouse]", "[Right stick]"),
            new Briefing.Binding("Burn (Hold), hop", "[Space]", "[A]"),
            new Briefing.Binding("Soft burn (Hold)", "[Left Shift]", "[LT]"),
            new Briefing.Binding("Dig, store, climb in (Hold)", "[E]", "[X]"),
            new Briefing.Binding("Drop sample", "[Q]", "[B]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool ShowsClock => false; // it's on the HUD
    public override bool UsesMouse => true;
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 90f; // from high up you see all of it

    const float Frame = Rules.Frame;
    const float Ending = 6.5f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Game sim;
    LunarView view;
    LunarHud hud;
    LunarAudio sound;
    Brain brain;
    Foresight.Hands line; // the host's, for what the joiner does
    LunarFollower follower; // the joiner's, and of whoever watches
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
        view = new LunarView(transform);
        hud = new LunarHud();
        sound = new LunarAudio(gameObject);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    void Begin()
    {
        view.Reset(sim, Me);
        hud.Reset(sim);
        hand = tapped = default;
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
        var f = Controls.LocalMoon();
        view.Eye.Turn(f.Look);
        // Up is where the camera looks
        hand = new Stick { Move = view.Eye.Out(f.Move), Burn = f.Burn, Gentle = f.Gentle, Use = f.Use, Drop = f.Drop };
        // Pressed and let go between two steps: it still counts
        tapped.Burn |= hand.Burn; tapped.Use |= hand.Use; tapped.Drop |= hand.Drop;
    }

    /// <summary>For one step of the game: as it will be on every machine.</summary>
    Stick Taken()
    {
        var s = hand;
        s.Burn |= tapped.Burn; s.Use |= tapped.Use; s.Drop |= tapped.Drop;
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

    void Happen(Lunar.Sim.Event e)
    {
        view.Happen(sim, e, Me);
        hud.Happen(sim, e, Me);
        sound.Happen(sim, e, Me, view);
    }

    void Show(float dt)
    {
        view.Draw(sim, Me, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), dt);
        hud.Tick(sim, Me, dt);
        sound.Draw(sim, Me, view, open, dt);
    }

    /// <summary>The game ends by itself. Should its clock and the arena's ever disagree, it goes by the points.</summary>
    protected override int DecideOnTimeout()
    {
        int a = sim.Points(0), b = sim.Points(1);
        return sim.Over ? sim.Winner : a == b ? -1 : a > b ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new LunarFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, Me, open);
    }
}
