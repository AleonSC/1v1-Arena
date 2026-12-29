using Claim;
using Claim.Sim;
using UnityEngine;

/// <summary>
/// A gold rush in an asteroid belt: two astronauts cut ore out of the rocks, tow it home on a line and fill the silo of their ship,
/// or see to it that the other one doesn't. The rules are in Claim/Sim (numbers in Rules.cs), how it looks in Claim/ClaimView.cs,
/// and the models come from Art/Claim. This fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it, with their hands on their miner: see
/// Claim/Sim/Online.cs. What becomes of the other one, and who has won, only the host decides.
/// </summary>
public class ClaimJumpers : Scenario
{
    public override string Title => "Claim Jumpers";
    public override Briefing Briefing => new Briefing
    {
        View = "3D space mining",
        Goal = "First to fill their silo with " + Rules.Goal + " ore.",
        TimeUp = "Most ore in the silo, then on the line",
        Rules = new[]
        {
            ("Mine", "Cut ore loose: iron 1, gold 3, crystal 5. Crystals blow up if hit."),
            ("Bring it home", "Fly into your ship's glowing mouth. Heavy loads steer badly."),
            ("Steal", "Cut their line, or burn the striped hatch on their ship."),
            ("Charges", "Stick one to rock, their back, or their ship's mouth."),
            ("Last minute", "A nugget worth 10 lands in the middle."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Fly where you look", "[Mouse] + [W] [A] [S] [D]", "[I] [J] [K] [L] + [Arrows]", "[Sticks]"),
            new Briefing.Binding("Cutter", "Hold [Click] or [F]", "Hold [Enter]", "Hold [RT]"),
            new Briefing.Binding("Pull ore in", "Hold [Right click] or [E]", "Hold [O]", "Hold [LT]"),
            new Briefing.Binding("Boost", "Hold [Space]", "Hold [Right Shift]", "Hold [A]"),
            new Briefing.Binding("Throw charge", "[R]", "[U]", "[X]"),
            new Briefing.Binding("Fling your ore", "[Q]", "[P]", "[Y]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;

    const float Frame = Rules.Frame;
    const float Ending = 2.6f; // how long the winner is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Dig sim;
    ClaimView view;
    ClaimHud hud;
    Brain brain;
    readonly Grip[] hands = { new Grip(), new Grip() };
    Foresight.Hands line; // the host's, for what the joiner does
    ClaimFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        bool joiner = NetSession.Mode == NetSession.Role.Client;
        int seed = joiner ? 1 : Random.Range(1, 1000000);
        sim = new Dig(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps, wide: true);
        view = new ClaimView(transform);
        hud = new ClaimHud();
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    /// <summary>Everybody to their places.</summary>
    void Begin()
    {
        view.Reset(sim);
        hud.Reset();
        for (int p = 0; p < 2; p++)
        {
            hands[p].Reset(sim.M[p].Yaw);
            hands[p].Own = !NetSession.Watching && (NetSession.Mode == NetSession.Role.Client ? p == Joined : p == 0 || brain == null && NetSession.Mode == NetSession.Role.Offline);
        }
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (open && Time.timeScale > 0f) for (int p = 0; p < 2; p++) if (hands[p].Own) hands[p].Read(Controls.Fps(p));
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

    /// <summary>The clock waits while the winner is looked at.</summary>
    protected override void Tick() { if (sim.Over) TimeLeft += Time.deltaTime; }

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        follower.Run(dt, hands[Joined].Now.Pack());
        if (!follower.Ready) { Show(dt); return; }
        if (sim != follower.Sim)
        {
            sim = follower.Sim; // the host has thrown the dice for where the rocks are
            happened = follower.EventCount;
            Begin();
        }
        open = sim.Tick > 0 || follower.Pace > 0f;
        view.Follow(follower.Before, sim);
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) view.Happen(sim, follower.Events[happened % most]);
        Show(open ? dt * follower.Pace : dt);
    }

    void Advance()
    {
        if (open)
        {
            Stick a = hands[0].Take(), b = brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.M[1].Held.Pack())) : hands[1].Take();
            bool live = IsPlaying && !sim.Over; // time may have run out with both still at it
            sim.Step(live ? a : Stick.Idle(sim.M[0]), live ? b : Stick.Idle(sim.M[1]));
        }
        view.Tick(sim);
        foreach (var e in sim.Events)
        {
            view.Happen(sim, e);
            if (e.Kind == Ev.Won) SlowMo.Play(0.3f, 1.1f);
        }
        sim.Events.Clear();
    }

    void Show(float dt)
    {
        view.Draw(sim, hands, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), open, dt);
        hud.Tick(sim, view, dt);
    }

    protected override int DecideOnTimeout()
    {
        int a = sim.Ships[0].Score, b = sim.Ships[1].Score;
        if (a == b) { a = sim.Haul(0); b = sim.Haul(1); }
        return a == b ? -1 : a > b ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new ClaimFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
