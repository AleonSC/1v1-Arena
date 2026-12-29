using Aces;
using Aces.Sim;
using UnityEngine;

/// <summary>
/// A dogfight: two fighter planes over sea cliffs and clouds, with guns, rockets that home in, and barrel rolls and flares against those.
/// The rules are in Aces/Sim (numbers in Rules.cs), how it looks in Aces/AcesView.cs, and the models come from Art/Aces. This
/// fits it into the arena.
///
/// Online the whole battle is sent, and the joiner's machine runs its own a little ahead of it, with their hands on their plane, guns
/// and all: see Aces/Sim/Online.cs. Whether the joiner has hit anybody, only the host decides.
/// </summary>
public class AceHigh : Scenario
{
    public override string Title => "Ace High";
    public override Briefing Briefing => new Briefing
    {
        View = "3D dogfight",
        Goal = "Shoot your rival down " + Rules.Goal + " times.",
        TimeUp = "Most shoot-downs, then most health",
        Rules = new[]
        {
            ("Guns", "Aim at the ring ahead of them. Hold too long and they jam."),
            ("Rockets", "Keep them in front of you until the lock closes, then fire."),
            ("Rocket on you?", "Roll when it says ROLL, or drop flares."),
            ("Energy", "Brake to turn tighter, boost to get away. Both use it up."),
            ("Sky", "Clouds stop locks. Balloons give repairs, rockets or hot guns."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Fly (up is up)", "[Mouse] or [W] [A] [S] [D]", "[Arrows] or [I] [J] [K] [L]", "[Left stick]"),
            new Briefing.Binding("Guns", "[Click] or [F]", "[Enter]", "[RT]"),
            new Briefing.Binding("Rocket", "[Right click] or [E]", "[O]", "[LT]"),
            new Briefing.Binding("Boost", "Hold [Space]", "Hold [Right Shift]", "Hold [A]"),
            new Briefing.Binding("Brake, turn tighter", "Hold [C]", "Hold [H]", "Hold [B]"),
            new Briefing.Binding("Barrel roll", "[R]", "[U]", "[X]"),
            new Briefing.Binding("Flares", "[Q]", "[P]", "[Y]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;

    const float Frame = Rules.Frame;
    const float Ending = 2.4f; // how long the last explosion gets
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Battle sim;
    AcesView view;
    AcesHud hud;
    AcesMusic music;
    Brain brain;
    readonly Yoke[] hands = { new Yoke(), new Yoke() };
    Foresight.Hands line; // the host's, for what the joiner does
    AcesFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        int seed = NetSession.Mode == NetSession.Role.Client ? 1 : Random.Range(1, 1000000);
        sim = new Battle(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps, wide: true);
        view = new AcesView(transform);
        view.Reset();
        hud = new AcesHud();
        music = new AcesMusic(view.Eye(0).gameObject);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        view.Tick(sim);
        Show(0.02f);
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound()
    {
        base.StartRound();
        foreach (var h in hands) h.Reset();
        open = true;
    }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (open) for (int p = 0; p < 2; p++) if (p == 0 || brain == null && line == null) hands[p].Read(p, dt);
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Frame - 0.001f));
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(sim.Winner);
    }

    /// <summary>The clock waits while the last one falls.</summary>
    protected override void Tick() { if (sim.Over) TimeLeft += Time.deltaTime; }

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        if (open && !NetSession.Watching) hands[Joined].Read(Joined, dt * follower.Pace);
        follower.Run(dt, hands[Joined].Now.Pack());
        if (!follower.Ready) { Show(dt); return; }
        if (sim != follower.Sim)
        {
            sim = follower.Sim;
            happened = follower.EventCount;
            view.Reset(); hud.Reset(); hands[Joined].Reset();
        }
        open = sim.Tick > 0 || follower.Pace > 0f;
        view.Follow(follower.Before, sim);
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) view.Happen(sim, follower.Events[happened % most]);
        Show(open ? dt * follower.Pace : dt); // before the start there is still something to look at
    }

    void Advance()
    {
        if (open)
        {
            sim.Done = !IsPlaying; // time may have run out with both still up
            sim.Step(hands[0].Take(), brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.P[1].Held.Pack())) : hands[1].Take());
        }
        view.Tick(sim);
        foreach (var e in sim.Events)
        {
            view.Happen(sim, e);
            if (e.Kind == Ev.Down && sim.Over) SlowMo.Play(0.3f, 1.1f);
        }
        sim.Events.Clear();
    }

    void Show(float dt)
    {
        view.Draw(sim, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), open, dt);
        hud.Tick(sim, dt);
        bool both = sim.P[0].Flying && sim.P[1].Flying;
        float near = both ? Mathf.InverseLerp(420f, 160f, (sim.P[0].Pos - sim.P[1].Pos).magnitude) : 0f;
        bool last = sim.P[0].Kills == Rules.Goal - 1 || sim.P[1].Kills == Rules.Goal - 1 || open && TimeLeft < 25f && follower == null;
        music.Draw(Mathf.Clamp01(Mathf.Max(near, last ? 0.75f : 0f)), !open || sim.Over, dt);
    }

    protected override int DecideOnTimeout()
    {
        Aces.Sim.Plane a = sim.P[0], b = sim.P[1];
        if (a.Kills != b.Kills) return a.Kills > b.Kills ? 0 : 1;
        float x = a.Flying ? a.Hp : 0f, y = b.Flying ? b.Hp : 0f;
        return Mathf.Abs(x - y) < 0.01f ? -1 : x > y ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new AcesFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, hands, open);
    }
}
