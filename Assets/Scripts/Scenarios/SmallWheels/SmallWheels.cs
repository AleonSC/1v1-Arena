using UnityEngine;
using Wheels;
using Wheels.Sim;

/// <summary>
/// Two hands on fingerboards race over the furniture of a bedroom, from the top of the bookcase to the rug, and do tricks for points on the
/// way. Only somebody who gets there can win; if both do, points decide. The rules are in SmallWheels/Sim (numbers in Rules.cs, the course in
/// Park.cs), how it looks in SmallWheels/WheelsView.cs. This fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it, with their hands on their board: see
/// SmallWheels/Sim/Online.cs. Who shoves whom, who is home and who has won, only the host decides.
/// </summary>
public class SmallWheels : Scenario
{
    public override string Title => "Small Wheels";
    public override Briefing Briefing => new Briefing
    {
        View = "Sports Game",
        Goal = "Ride from the bookcase to the rug with more points than your rival.",
        TimeUp = "Only a finisher can win. Both home: most points",
        Rules = new[]
        {
            ("The floor", "Touch it and you're back at the last checkpoint, without your open combo."),
            ("Combos", "Different tricks multiply. It's yours once you've ridden on for a moment. A manual keeps it open."),
            ("Same again", "Everything pays for two jumps only, and the same trick is worth less each time."),
            ("Paint", "A combo you've landed paints its spot. Tricks off your rival's paint count double."),
            ("First home", "The sooner, the bigger the bonus. Your rival then has 30 seconds left."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Push", "[W]", "[Left stick] up"),
            new Briefing.Binding("Steer and lean", "[A] [D]", "[Left stick]"),
            new Briefing.Binding("Brake", "[S]", "[Left stick] down"),
            new Briefing.Binding("Trick stick (Hold)", "[Click]", "[Right stick]"),
            new Briefing.Binding("Ollie", "[Space]", "[A]"),
            new Briefing.Binding("Kickflip", "[J]", ""),
            new Briefing.Binding("Heelflip", "[H]", ""),
            new Briefing.Binding("Shove-it", "[K]", ""),
            new Briefing.Binding("Rotate", "[Q] [E]", "[LB] [RB]"),
            new Briefing.Binding("Grab (Hold)", "[Right click]", "[RT]"),
            new Briefing.Binding("Manual (Hold)", "[Left Shift]", "[B]"),
            new Briefing.Binding("Checkpoint", "[R]", "[Y]"),
        },
        Moves = new[]
        {
            new Briefing.Binding("Ollie", "Hold [Click], drag down, flick up", "[Right stick] down, then up"),
            new Briefing.Binding("Kickflip", "Hold [Click], drag down, flick up left", "[Right stick] down, then up left"),
            new Briefing.Binding("Heelflip", "Hold [Click], drag down, flick up right", "[Right stick] down, then up right"),
            new Briefing.Binding("Shove-it", "Hold [Click], drag down, then sideways", "[Right stick] down, then sideways"),
            new Briefing.Binding("Tre flip", "[J] + [K]", "Kickflip, then shove-it"),
            new Briefing.Binding("360", "[Q] [Q] or [E] [E]", "[LB] [LB] or [RB] [RB]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    public override float ShadowDistance => 110f;

    const float Ending = 2.8f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Game game;
    WheelsView view;
    WheelsHud hud;
    WheelsAudio sound;
    Brain brain;
    readonly WheelsHands hands = new WheelsHands(); // of whoever plays here
    Foresight.Hands line; // the host's, for what the joiner does
    WheelsFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    /// <summary>Who plays at this machine, or -1.</summary>
    static int Here => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? Joined : 0;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        game = new Game();
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(Random.Range(1, 1000000), Stick.Taps);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        view = new WheelsView(transform, game, Here);
        hud = new WheelsHud(Here);
        sound = new WheelsAudio(gameObject);
        hands.Reset();
        Show(0.02f);
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    /// <summary>The game has a clock of its own: once somebody is home there is less time left. And the end is looked at first.</summary>
    protected override void Tick() => TimeLeft = game.Over ? TimeLeft + Time.deltaTime : Mathf.Max(game.Left, 0.05f);

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (open && Here >= 0 && Time.timeScale > 0f) hands.Read(Controls.LocalWheels(), dt);
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (Mathf.Abs(dt - Rules.Dt) < 0.0012f) dt = Rules.Dt; // lock to 60 Hz displays: no dropped or doubled steps
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Rules.Dt - 0.001f));
        while (acc >= Rules.Dt - 0.00001f && n++ < 7) { acc -= Rules.Dt; Advance(); }
        if (n >= 7) acc = 0f;
        Show(dt);

        if (game.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(game.Winner);
    }

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        follower.Run(dt, hands.Take().Pack());
        if (!follower.Ready) { Show(dt); return; }
        if (game != follower.Sim)
        {
            game = follower.Sim;
            happened = follower.EventCount;
            view.Reset(game); hud.Reset(); hands.Reset();
        }
        open = game.Tick > 0 || follower.Pace > 0f;
        view.Before(follower.Before);
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) Happen(follower.Events[happened % most]);
        Show(open ? dt * follower.Pace : dt);
    }

    void Advance()
    {
        if (!open) return;
        view.Before(game);
        game.Step(hands.Take(), brain != null ? brain.Think(game, 1) : line != null ? Stick.Unpack(line.For(game.Tick + 1, game.R[1].Held.Pack())) : default);
        foreach (var m in game.Events) Happen(m);
        game.Events.Clear();
    }

    void Happen(in Moment m) { view.Happen(m); hud.Happen(game, view, m); sound?.Happen(game, view, m); }

    void Show(float dt)
    {
        view.Draw(game, open ? Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Rules.Dt) : 1f, dt);
        hud.Update(game, dt);
        sound?.Update(game, view, open);
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, game.Tick);
    public override float[] HudData() => line?.Write(game, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new WheelsFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || !open && !CountingDown || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(game, view, hands.At, hands.Set, open);
    }
}
