using Sector;
using Sector.Sim;
using UnityEngine;

/// <summary>
/// A race through a shooting range in the rain, on the beat of a song: every target stands on a hit of "Sector 7 Loop". Whoever keeps to it
/// runs faster, and the song with them. A drone that got away zaps whoever comes past, and enough of that is a stun. After every leg comes one
/// shot at a board, aimed on the beat, and a drum to load. The rules are in DoubleTime/Sim (numbers in Rules.cs), how it looks in DoubleTime/SectorView.cs.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it, with their hands on their player: see
/// DoubleTime/Sim/Online.cs. Who has won, only the host decides.
/// </summary>
public class DoubleTime : Scenario
{
    public override string Title => "Double Time";
    public override Briefing Briefing => new Briefing
    {
        View = "Rhythm Shooter",
        Goal = "Shoot on the beat to run faster. First to the finish wins.",
        TimeUp = "Whoever is further ahead wins",
        Rules = new[]
        {
            ("Targets", "Shoot when the ring closes on one. Perfect shots speed you up the most."),
            ("Misses", "A drone you miss zaps you on your way past. Each zap slows you down, until one stuns you."),
            ("Bullseye", "Pull your sights to the middle on the beat. The closer you hit, the faster you start again."),
            ("Reload", "Press as each cell lines up. A perfect one loads two."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Shoot, fire, load", "[Space]", "[A]"),
            new Briefing.Binding("Pull sights", "[Arrows]", "[D-pad]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    public override bool OwnCountdown => true;

    const float Ending = 3.4f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Match sim;
    SectorView view;
    SectorHud hud;
    SectorAudio sound;
    Brain brain;
    readonly SectorHands hands = new SectorHands(); // of whoever plays here
    Foresight.Hands line; // the host's, for what the joiner does
    MatchFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    /// <summary>Who plays at this machine, or -1.</summary>
    static int Here => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? Joined : 0;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        int seed = NetSession.Mode == NetSession.Role.Client ? 1 : Random.Range(1, 1000000);
        sim = new Match(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps);
        hud = new SectorHud(Here);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Build();
        sound = new SectorAudio(gameObject, Here);
        Show(0.02f);
    }

    /// <summary>The street of this match, and everybody in it.</summary>
    void Build()
    {
        var before = view;
        before?.Destroy();
        if (before != null) for (int i = transform.childCount - 1; i >= 0; i--) { var old = transform.GetChild(i).gameObject; if (old.GetComponent<SectorTape>() != null) continue; old.SetActive(false); Destroy(old); }
        view = new SectorView(transform, sim, Here);
        if (follower != null) follower.Picture = view;
        hud.Reset(); sound?.Reset(); hands.Reset();
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (open && Here >= 0 && Time.timeScale > 0f) hands.Read(Controls.LocalSector());
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (Mathf.Abs(dt - 2f * Rules.Dt) < 0.0012f) dt = 2f * Rules.Dt; // lock to 60 Hz displays: no dropped or doubled steps
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Rules.Dt - 0.001f));
        while (acc >= Rules.Dt - 0.00001f && n++ < 12) { acc -= Rules.Dt; Advance(); }
        if (n >= 12) acc = 0f;
        Show(dt);

        if (sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(sim.Winner);
    }

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        follower.Run(dt, hands.Take().Pack());
        if (!follower.Ready) { Show(dt); return; }
        if (sim != follower.Sim)
        {
            sim = follower.Sim;
            happened = follower.EventCount;
            Build();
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
        sim.Step(hands.Take(), brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, 0)) : default);
        foreach (var m in sim.Events) Happen(m);
        sim.Events.Clear();
    }

    void Happen(in Moment m) { view.Happen(sim, m); hud.Happen(m); sound?.Happen(sim, m); }

    void Show(float dt)
    {
        float blend = open ? Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Rules.Dt) : 1f;
        view.Draw(sim, blend, open, dt);
        hud.Update(sim, open, dt);
        sound?.Update(sim, view, blend, open, follower != null && follower.Ready ? follower.Pace : 1f);
    }

    /// <summary>Nobody has reached the finish in time: whoever is further ahead.</summary>
    protected override int DecideOnTimeout() => sim.Over ? sim.Winner : sim.Ahead;

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new MatchFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    /// <summary>Four beats are counted in once it begins: see SectorHud.</summary>
    public override void DrawCountdown(float left) { }

    public override void DrawHud(float[] data)
    {
        if (view == null || !open && !CountingDown || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
