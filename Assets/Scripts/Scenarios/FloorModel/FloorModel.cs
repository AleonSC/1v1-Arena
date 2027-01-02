using Showroom;
using Showroom.Sim;
using UnityEngine;

/// <summary>
/// A furniture store at night. One player is one of the pieces and wants to get out: they may only walk while nobody looks. The other one
/// is the guard, sees it all through their own eyes and has to notice what has moved. The rules are in FloorModel/Sim (numbers in Rules.cs),
/// what there is to see in FloorModel/ShowView.cs, and the wood it is made of in Resources/FloorModel. This fits it into the arena.
///
/// Online the whole game is sent except for the store, which both build from the same number. The joiner's machine runs its own a little
/// ahead of it, with their hands on their side: see FloorModel/Sim/Online.cs. When it is over, only the host decides.
/// </summary>
public class FloorModel : Scenario
{
    public override string Title => "Floor Model";
    public override Briefing Briefing => new Briefing
    {
        View = "Hide and Seek",
        Goal = Roles(),
        RolesToCome = guards < 0,
        TimeUp = "The guard wins",
        Rules = new[]
        {
            ("Hold still", "In the light only what moves gives you away. The guard sees you like any other piece."),
            ("Exits", $"Two doors. Pushing one open takes about {Showroom.Sim.Rules.Push:0} seconds and creaks. It stays as far open as you got it."),
            ("Checks", $"The guard checks a piece from up close. {Showroom.Sim.Rules.Mistakes} wrong checks and they're fired."),
            ("Batteries", $"The flashlight lasts {Showroom.Sim.Rules.Battery:0} seconds. It charges at the green lamps."),
        },
        Controls = Keys(),
    };
    public override float TimeLimit => Showroom.Sim.Rules.Opening + Showroom.Sim.Rules.Night;
    public override bool ShowsClock => false; // it has its own
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;

    const float Frame = Showroom.Sim.Rules.Frame;
    const float Ending = 4.2f; // how long the end is looked at

    static int lastGuards = -1; // so the roles swap every time

    int guards = -1; // which player is the guard; the joiner's machine learns it from the host
    Match sim;
    ShowView view;
    ShowHud hud;
    ShowAudio sound;
    Brain brain;
    readonly Hands hands = new Hands(); // of whoever plays here
    Foresight.Hands line; // the host's, for what the joiner does
    ShowFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    /// <summary>Who plays at this machine, or -1.</summary>
    static int Here => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? 1 : 0;
    bool IGuard => Here >= 0 && Here == guards;

    /// <summary>Who is who, and what they're after.</summary>
    string Roles()
    {
        const string find = "find the piece of furniture that is walking to the exit", hide = "walk to an exit while the guard's light is elsewhere";
        if (guards < 0) return $"One of you is a piece of furniture: {hide}. The other is the night guard: {find}.";
        bool guard = GameManager.LocalPlayer == guards;
        return $"You are {UI.Colored(guard ? "the night guard" : "a piece of furniture", UI.Accent)}: {(guard ? find : hide)}.";
    }

    Briefing.Binding[] Keys()
    {
        var music = new Briefing.Binding("Music", "[M]", "");
        if (guards < 0) return new[] { new Briefing.Binding("Walk", "[W] [A] [S] [D]", "[Left stick]"), new Briefing.Binding("Look", "[Mouse]", "[Right stick]"), new Briefing.Binding("Run (Hold)", "[Left Shift]", "[A]"), music };
        int hides = 1 - guards;
        return new[]
        {
            new Briefing.Binding("Walk", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Look", "[Mouse]", "[Right stick]"),
            new Briefing.Binding("Run (Hold)", "[Left Shift]", "[A]") { Only = guards },
            new Briefing.Binding("Check a piece", "[Click] or [F]", "[RT]") { Only = guards },
            new Briefing.Binding("Light on or off", "[Right click] or [E]", "[LT]") { Only = guards },
            new Briefing.Binding("Run, loud (Hold)", "[Left Shift]", "[A]") { Only = hides },
            new Briefing.Binding("Throw a cushion", "[Click] or [F]", "[RT]") { Only = hides },
            music,
        };
    }

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        view = new ShowView(transform);
        hud = new ShowHud();
        sound = new ShowAudio(gameObject);
        if (NetSession.Mode == NetSession.Role.Client) return; // everything else once it's known who is who

        guards = lastGuards < 0 ? Random.Range(0, 2) : 1 - lastGuards;
        lastGuards = guards;
        int seed = Random.Range(1, 1000000);
        sim = new Match(seed, guards);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps, guards, wide: true);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    void Begin()
    {
        if (Here >= 0) hands.Reset(sim, Here);
        view.Reset(sim, Here);
        hud.Reset(); sound.Reset();
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (sim != null && open && Here >= 0 && Time.timeScale > 0f && !sim.Over) hands.Look(Controls.Fps(Here), IGuard);
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled steps
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Frame - 0.001f));
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(sim.Winner);
    }

    /// <summary>The clock waits while the end is looked at.</summary>
    protected override void Tick() { if (sim != null) TimeLeft = sim.Over ? TimeLeft + Time.deltaTime : Mathf.Max(sim.Opening + sim.Left, 0.05f); }

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) return;
        follower.Run(dt, open && Here >= 0 && sim != null ? hands.Take().Pack() : new Stick().Pack());
        if (!follower.Ready) return;
        if (sim != follower.Sim)
        {
            sim = follower.Sim;
            guards = sim.Guards;
            happened = follower.EventCount;
            Begin();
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
        var mine = hands.Take();
        var other = brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.Held[1].Pack())) : sim.Held[1];
        sim.Events.Clear(); // the bot has heard them
        sim.Step(mine, other);
        foreach (var e in sim.Events)
        {
            Happen(e);
            if (e.Kind == Ev.Over) SlowMo.Play(0.3f, 0.6f);
        }
    }

    void Happen(in Showroom.Sim.Event e) { hud.Happen(sim, e, IGuard); sound.Happen(sim, view, e, IGuard); }

    void Show(float dt)
    {
        view.Draw(sim, Here >= 0 ? hands : null, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), dt);
        hud.Tick(sim, IGuard, open, dt);
        sound.Update(sim, view, open, IGuard);
    }

    public override void DrawHud(float[] data) { if (sim != null) hud.Draw(sim, view, Here, open); }

    /// <summary>The game ends by itself. Should its clock and the arena's ever disagree, the guard wins.</summary>
    protected override int DecideOnTimeout() => sim.Over ? sim.Winner : guards;

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new ShowFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }
}
