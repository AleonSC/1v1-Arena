using Hang;
using Hang.Sim;
using UnityEngine;

/// <summary>
/// A chase over a city in the rain, on film, in 1933: a cat burglar and a private eye swing up an avenue on lines that don't hold for long,
/// and kick and yank each other off them. Whoever falls into the street has lost. The rules are in HangTime/Sim (numbers in Rules.cs), how it
/// looks in HangTime/HangView.cs. This fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it, with their hands on their player: see
/// HangTime/Sim/Online.cs. Who has fallen, only the host decides.
/// </summary>
public class HangTime : Scenario
{
    public override string Title => "Hang Time";
    public override Briefing Briefing => new Briefing
    {
        View = "Fighting Game",
        Goal = "Keep swinging. Whoever falls first loses.",
        TimeUp = "Fewest hits taken wins",
        Rules = new[]
        {
            ("Swinging", "Hold to hang on a line. Let go on the way up to fly higher."),
            ("Lines", "Fray after a few seconds, sooner as the round goes on. Let go before they snap."),
            ("Hits", "Cut your rival's line and stun them. Every hit stuns for longer."),
            ("Dodging", "At the last moment it slows time and makes all of your moves ready."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Swing (Hold)", "[Space]", "[A]"),
            new Briefing.Binding("Steer", "[A] [D]", "[Left stick]"),
            new Briefing.Binding("Drop faster (Hold)", "[S]", "[Left stick] down"),
            new Briefing.Binding("Kick", "[Click]", "[X]"),
            new Briefing.Binding("Yank", "[Right click]", "[Y]"),
            new Briefing.Binding("Dodge", "[Left Shift]", "[B]"),
        },
    };
    public override int WinsNeeded => 2;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    public override float ShadowDistance => 150f;

    const float Ending = 3.2f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Chase sim;
    HangView view;
    HangHud hud;
    HangAudio sound;
    Brain brain;
    readonly HangHands hands = new HangHands(); // of whoever plays here
    Foresight.Hands line; // the host's, for what the joiner does
    HangFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    /// <summary>Who plays at this machine, or -1.</summary>
    static int Here => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? Joined : 0;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        int seed = NetSession.Mode == NetSession.Role.Client ? 1 : Random.Range(1, 1000000);
        sim = new Chase(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps);
        hud = new HangHud(Here);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Build(seed);
        sound = new HangAudio(gameObject, Here);
        Show(0.02f);
    }

    /// <summary>The avenue of this number, and everybody in it.</summary>
    void Build(int seed)
    {
        view?.Destroy();
        for (int i = transform.childCount - 1; view != null && i >= 0; i--) { var old = transform.GetChild(i).gameObject; old.SetActive(false); Destroy(old); }
        view = new HangView(transform, sim, Here, seed);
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
        if (open && Here >= 0 && Time.timeScale > 0f) hands.Read(Controls.LocalHang());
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
            Build(1);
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
        sim.Step(hands.Take(), brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.P[1].Held.Pack())) : default);
        foreach (var m in sim.Events)
        {
            Happen(m);
            if (m.Kind == Ev.Fall) SlowMo.Play(0.35f, 0.8f);
        }
        sim.Events.Clear();
    }

    void Happen(in Moment m) { view.Happen(sim, m); sound?.Happen(sim, m); }

    void Show(float dt)
    {
        view.Draw(sim, open ? Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Rules.Dt) : 1f, open || CountingDown, dt);
        hud.Update(sim, open, dt);
        sound?.Update(sim, open || CountingDown, open);
    }

    /// <summary>Nobody has fallen in time: whoever was hit less often.</summary>
    protected override int DecideOnTimeout()
    {
        int a = sim.P[0].Hits, b = sim.P[1].Hits;
        return sim.Over ? sim.Winner : a == b ? -1 : a < b ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new HangFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || !open && !CountingDown || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
