using Robed;
using Robed.Sim;
using UnityEngine;
using Phase = Robed.Sim.Phase;
using Rules = Robed.Sim.Rules;

/// <summary>
/// Two mannequins in robes of light on a stage of glass, with the controls of a certain kung fu game: strike, guard, parry, and above all get
/// out of the way. The rules are in DressCode/Sim (numbers in Rules.cs), how it looks in DressCode/DressView.cs. This fits it into the arena.
///
/// Online the whole fight is sent, and the joiner's machine runs its own a little ahead of it: see DressCode/Sim/Online.cs. Whether anybody was
/// hit, only the host decides.
/// </summary>
public class DressCode : Scenario
{
    public override string Title => "Dress Code";
    public override Briefing Briefing => new Briefing
    {
        View = "Fighting Game",
        Goal = "Take your rival down twice.",
        TimeUp = "Most health wins",
        Rules = new[]
        {
            ("Dodge", "High and middle blows: duck or weave. Low ones: hop."),
            ("Structure", "The bar under your health. Blocking and getting hit fill it, and when it's full it breaks."),
            ("Take down", "Do it while their structure is broken, or get their health to 0."),
            ("Back up", "After the first fall you get up again. You hit harder, but have less health."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Light", "[Click]", "[X]"),
            new Briefing.Binding("Heavy", "[Right click]", "[Y]"),
            new Briefing.Binding("Parry, guard (hold)", "[Space]", "[LB]"),
            new Briefing.Binding("Dash, run (hold)", "[Left Shift]", "[RT]"),
            new Briefing.Binding("Focus (hold)", "[F]", "[LT]"),
            new Briefing.Binding("Take down", "[X]", "[B]"),
        },
        Moves = new[]
        {
            new Briefing.Binding("Duck", "[Space] + [S]", "[LB] + [Left stick] down"),
            new Briefing.Binding("Weave", "[Space] + [A] or [D]", "[LB] + [Left stick] sideways"),
            new Briefing.Binding("Hop", "[Space] + [W]", "[LB] + [Left stick] up"),
            new Briefing.Binding("Parry", "[Space] just in time", "[LB] just in time"),
            new Briefing.Binding("Full combo", "[Click] four times", "[X] four times"),
            new Briefing.Binding("Double palm", "[Click] [Click] [Right click]", "[X] [X] [Y]"),
            new Briefing.Binding("Spinning heel", "[Right click] [Right click]", "[Y] [Y]"),
            new Briefing.Binding("Palm strike", "[S] then [W] + [Click]", "Back, forward + [X]"),
            new Briefing.Binding("Sweep", "[S] then [W] + [Right click]", "Back, forward + [Y]"),
            new Briefing.Binding("Charged fist", "Hold [Right click]", "Hold [Y]"),
            new Briefing.Binding("Flying kick", "Run + [Click]", "Run + [X]"),
            new Briefing.Binding("Eye strike", "Hold [F] + [Click]", "Hold [LT] + [X]"),
        },
    };
    public override int WinsNeeded => 2;
    public override float TimeLimit => Rules.Seconds;
    public override bool ShowsClock => false; // it counts the last seconds itself
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => sim == null || sim.Phase != Phase.Dress; // the robe is clicked on
    public override float ShadowDistance => 16f;

    const float Frame = Rules.Frame;

    Game sim;
    DressView view;
    DressHud hud;
    DressAudio sound;
    Brain brain;
    readonly Reflexes hands = new Reflexes(); // of whoever plays here
    Foresight.Hands line; // the host's, for what the joiner does
    DressFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    /// <summary>Who plays at this machine, or -1.</summary>
    static int Here => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? 1 : 0;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        sim = new Game(Random.Range(1, 1000000));
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(Random.Range(1, 1000000), Keys.Taps);
        if (Here == 0) sim.P[0].Robe = GameManager.FavoriteRobe;
        view = new DressView(transform);
        hud = new DressHud();
        sound = new DressAudio(view);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        if (Here >= 0) hands.Robe = GameManager.FavoriteRobe;
        Show(0.02f);
    }

    /// <summary>The next round: the same robes, and straight on.</summary>
    public override void Follow(Scenario last)
    {
        if (!(last is DressCode before) || before.sim == null || NetSession.Mode == NetSession.Role.Client) return;
        sim.Again(before.sim);
        Begin();
    }

    void Begin()
    {
        view.Reset(sim);
        hud.Reset();
        happened = follower != null ? follower.EventCount : sim.Moments.Count;
        if (Here >= 0) hands.Reset(sim.P[Here]);
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (open && Here >= 0 && Time.timeScale > 0f) Read();
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled steps
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Frame - 0.001f));
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (sim.Phase == Phase.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Rules.OverFor) DeclareWinner(sim.Winner);
    }

    void Read()
    {
        if (sim.Phase == Phase.Dress)
        {
            int did = hud.Choose(hands);
            if (did == 0) return;
            sound.Pick(did == 2);
            GameManager.FavoriteRobe = hands.Robe;
            return;
        }
        hands.Read(Controls.LocalDress());
    }

    /// <summary>The clock waits while robes are chosen and the end is looked at.</summary>
    protected override void Tick() => TimeLeft = Mathf.Max(sim.Left, 0.05f) + Time.deltaTime;

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        follower.Run(dt, open && Here >= 0 ? hands.Take() : Keys.Idle(sim.P[1]));
        if (!follower.Ready) { Show(dt); return; }
        if (sim != follower.Sim)
        {
            sim = follower.Sim;
            int robe = hands.Robe;
            Begin();
            if (Here >= 0 && sim.Phase == Phase.Dress) hands.Robe = robe;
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
        int mine = Here >= 0 ? hands.Take() : Keys.Idle(sim.P[0]);
        sim.Step(mine, brain != null ? brain.Think(sim, 1) : line != null ? line.For(sim.Tick + 1, sim.P[1].Held) : Keys.Idle(sim.P[1]));
        var told = sim.Moments;
        for (happened = Mathf.Max(happened, told.Count - Game.Kept); happened < told.Count; happened++) Happen(told[happened]);
    }

    void Happen(in Robed.Sim.Event e)
    {
        view.Happen(sim, e);
        hud.Happen(sim, e, view);
        sound.Happen(sim, e);
    }

    void Show(float dt)
    {
        view.Draw(sim, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), open || CountingDown, dt);
        hud.Update(sim, view, dt);
        sound.Update(sim, open, open ? sim.Pace : 1f);
    }

    /// <summary>The round ends by itself. Should its clock and the arena's ever disagree, it goes by falls, then by health.</summary>
    protected override int DecideOnTimeout()
    {
        if (sim.Phase == Phase.Over) return sim.Winner;
        float a = sim.P[0].Hp - 1000f * sim.P[0].Falls, b = sim.P[1].Hp - 1000f * sim.P[1].Falls;
        return a == b ? -1 : a > b ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new DressFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint || !open && !CountingDown) return;
        hud.Draw(sim, view, Here >= 0 ? hands : null, open);
    }
}
