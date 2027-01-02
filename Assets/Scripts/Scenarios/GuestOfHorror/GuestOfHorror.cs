using Manor;
using Manor.Sim;
using UnityEngine;

/// <summary>
/// A mansion out of 1996: every room is a picture, seen from wherever somebody has left a camera. One is a guest who has to find three keys and get out before
/// midnight. The other is the house, which looks into any room it likes and spends dread on butlers, hounds and bear traps. Then they swap, and whoever
/// got further as the guest wins. The rules are in GuestOfHorror/Sim (numbers in Rules.cs), how it looks in GuestOfHorror/ManorView.cs. This fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it, with their hands on the guest or the cards: see
/// GuestOfHorror/Sim/Online.cs. Only the host decides when a visit is over.
/// </summary>
public class GuestOfHorror : Scenario
{
    public override string Title => "Guest of Horror";
    public override Briefing Briefing => new Briefing
    {
        View = "Survival horror",
        Goal = "Find three keys and leave by the front door. Then you are the house, and your rival is the guest.",
        TimeUp = "Most keys win, then the quicker guest",
        Rules = new[]
        {
            ("The guest", "You can't shoot everything. Keys are in the presents, but so are teeth: shoot the ones that twitch."),
            ("The clock", "Strikes when you need a lead, and says which room the next key is in. Your rival hears it too."),
            ("The house", "Go to any room, whenever you like. Place monsters and traps where the guest isn't looking."),
            ("Dread", "Everything costs some, and it comes back slowly. Keep it for the big one, or spend it now?"),
            ("Green candles", "The house is watching this room."),
            ("The sewing room", "Nothing gets in while its candle burns."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Guest: walk, turn", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Run, turn around", "[Left Shift], [Q]", "[X], [B]"),
            new Briefing.Binding("Aim, fire", "Hold [F], [Space]", "Hold [LT], [A]"),
            new Briefing.Binding("Use, tonic, map", "[E], [H], [M]", "[A], [Y], [View]"),
            new Briefing.Binding("House: pick a card", "[1] to [8] or [Click]", "[LB] [RB]"),
            new Briefing.Binding("Place it, go through a door", "[Click]", "[Left stick], [A]"),
            new Briefing.Binding("Another angle", "[Q] [E]", "[D-pad]"),
            new Briefing.Binding("Follow the bell", "[Space]", "[X]"),
        },
    };
    /// <summary>Longer than both visits can take: they have clocks of their own.</summary>
    public override float TimeLimit => 2f * Manor.Sim.Rules.Seconds + Manor.Sim.Rules.Between + 20f;
    public override bool ShowsClock => false;
    public override bool BuiltByJoiner => true;
    /// <summary>The house needs its pointer.</summary>
    public override bool UsesMouse => sim != null && Here >= 0 && sim.IsGuest == Here && sim.Phase == Manor.Sim.Phase.Visit;

    const float Frame = Manor.Sim.Rules.Frame;
    const float Ending = 6f; // how long the end is looked at

    Match sim;
    ManorView view;
    /// <summary>The guest's, and the house's.</summary>
    readonly ManorHud[] huds = new ManorHud[2];
    ManorAudio sound;
    Brain brain;
    Hands hands; // of whoever plays here
    Foresight.Hands line; // the host's, for what the joiner does
    ManorFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    /// <summary>Who plays at this machine, or -1.</summary>
    static int Here => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? 1 : 0;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        int seed = Random.Range(1, 1000000);
        sim = new Match(seed, NetSession.Mode == NetSession.Role.Offline ? 0 : -1); // against a bot one is the guest first, and sees what it's about
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps, wide: true);
        view = new ManorView(transform, Here);
        for (int i = 0; i < 2; i++) huds[i] = new ManorHud(i == 1, Here);
        sound = new ManorAudio(gameObject, Here);
        if (Here >= 0) hands = new Hands(Here, huds[0]);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    void Begin()
    {
        view.Reset(sim);
        hands?.Reset(sim);
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (open && hands != null && Time.timeScale > 0f) { hands.Over(ManorPicture.Place(0, 1)); hands.Read(sim, dt); sound.Click(hands.Heard); hands.Heard = 0; }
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

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        follower.Run(dt, open && hands != null ? hands.Take().Pack() : Stick.Idle(sim.Held[1]).Pack());
        if (!follower.Ready) { Show(dt); return; }
        if (sim != follower.Sim)
        {
            sim = follower.Sim;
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
        sim.Step(hands.Take(), brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.Held[1].Pack())) : Stick.Idle(sim.Held[1]));
        foreach (var e in sim.Events) Happen(e);
        sim.Events.Clear();
    }

    void Happen(in Manor.Sim.Event e)
    {
        if (e.Kind == Ev.Begin) hands?.Reset(sim);
        view.Happen(sim, e);
        foreach (var h in huds) h.Happen(sim, e);
        sound.Happen(sim, e);
    }

    void Show(float dt)
    {
        view.Draw(sim, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), dt, open && hands != null ? hands.Ghost : default);
        foreach (var h in huds) h.Update(dt);
        sound.Update(sim, open);
    }

    /// <summary>Drawn from the whole game on both machines, so not from data. Whoever only watches sees both sides.</summary>
    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint || !open) return;
        if (Here >= 0) huds[sim.IsGuest == Here ? 0 : 1].Draw(sim, ManorPicture.Place(0, 1), hands);
        else for (int i = 0; i < 2; i++) huds[i].Draw(sim, ManorPicture.Place(i, 2), null);
    }

    /// <summary>It ends by itself. Should its clocks and the arena's ever disagree, nobody has won.</summary>
    protected override int DecideOnTimeout() => sim.Over ? sim.Winner : -1;

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new ManorFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }
}
