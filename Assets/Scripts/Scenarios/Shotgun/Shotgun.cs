using Dibs;
using Dibs.Sim;
using UnityEngine;

/// <summary>
/// Two kids want the front seat. While Mom pays they fill a bag in the shop, and then they run for the car, across a parking lot in the worst
/// storm in years. The rules are in Shotgun/Sim (numbers in Rules.cs, what can be bought in Goods.cs, the shop and the lot in Place.cs), how it
/// looks in Shotgun/DibsView.cs, and the models come from Art/Shotgun. This fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it: see Shotgun/Sim/Online.cs.
/// </summary>
public class Shotgun : Scenario
{
    public override string Title => "Shotgun";
    public override Briefing Briefing => new Briefing
    {
        View = "Racing Game",
        Goal = "Get into the front seat before your rival.",
        TimeUp = "The one closer to the car wins",
        Rules = new[]
        {
            ("In the store", "Fill your bag before Mom has paid. Four things fit in. They lie somewhere else every round."),
            ("The sprint", "When Mom's checked out, the doors open. Now you can use what's in your bag."),
            ("Storm", "Glowing ground means lightning or a falling car. Get off it."),
            ("Parking lot", "Jump over potholes, crates and carts. Look both ways at the road."),
            ("The seat", "Climbing in takes a moment. A shove starts it again."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Take, jump", "[Space]", "[A]"),
            new Briefing.Binding("Shove", "[E] or [Click]", "[X] or [RT]"),
            new Briefing.Binding("Use item", "[1] [2] [3] [4]", "[LB] [Y] [B] [RB]"),
        },
    };
    public override int WinsNeeded => 2; // best of three
    public override float TimeLimit => Rules.Seconds;
    public override bool ShowsClock => false; // it's on the HUD
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 46f;

    const float Frame = Rules.Frame;
    const float Ending = 4.8f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Game sim;
    DibsView view;
    DibsHud hud;
    DibsAudio sound;
    Brain brain;
    Foresight.Hands line; // the host's, for what the joiner does
    DibsFollower follower; // the joiner's, and of whoever watches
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
        view = new DibsView(transform);
        hud = new DibsHud();
        sound = new DibsAudio(gameObject);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    void Begin()
    {
        view.Reset(sim);
        hud.Reset(sim);
        sound.Reset();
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
        var f = Controls.LocalShopper();
        hand = new Stick { Move = f.Move, Do = f.Do, Shove = f.Shove, One = f.One, Two = f.Two, Three = f.Three, Four = f.Four };
        // Pressed and let go between two steps: it still counts
        tapped.Do |= hand.Do; tapped.Shove |= hand.Shove;
        for (int k = 0; k < Rules.Slots; k++) if (hand.Slot(k)) tapped.Push(k);
    }

    /// <summary>For one step of the game: as it will be on every machine.</summary>
    Stick Taken()
    {
        var s = hand;
        s.Do |= tapped.Do; s.Shove |= tapped.Shove;
        for (int k = 0; k < Rules.Slots; k++) if (tapped.Slot(k)) s.Push(k);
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

    void Happen(Dibs.Sim.Event e)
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

    /// <summary>The game ends by itself. Should its clock and the arena's ever disagree, it goes by who is nearer.</summary>
    protected override int DecideOnTimeout()
    {
        float a = sim.Away(0), b = sim.Away(1);
        return sim.Over ? sim.Winner : Mathf.Abs(a - b) < 0.05f ? -1 : a < b ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new DibsFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, Me, open);
    }
}
