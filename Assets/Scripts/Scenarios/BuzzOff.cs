using Buzz;
using Buzz.Sim;
using UnityEngine;

/// <summary>
/// A drone race on Christmas night. The drones are four centimetres across, so the course goes where nothing else fits: under the
/// couch, up through the grandfather clock, down the dollhouse's stairs, inside the wall, through the air duct and round the tree.
/// The rules are in Buzz/Sim (numbers in Rules.cs, the way in Course.cs), how it looks in Buzz/BuzzView.cs, and the models come from
/// Art/Buzz. This fits it into the arena.
///
/// Online the whole race is sent, and the joiner's machine runs its own a little ahead of it, with their hands on their drone: see
/// Buzz/Sim/Online.cs. What becomes of the rival, and who was first, only the host decides.
/// </summary>
public class BuzzOff : Scenario
{
    public override string Title => "Buzz Off";
    public override Briefing Briefing => new Briefing
    {
        View = "3D drone race",
        Goal = "Fly " + Rules.Laps + " laps round the house before your rival does.",
        TimeUp = "Furthest ahead wins",
        Rules = new[]
        {
            ("Steering", "Let go and it follows the lights. Steer to cut corners."),
            ("Boost", "Runs on charge. Hoops give the most."),
            ("More charge", "Skim a wall without touching, or stay on your rival's tail."),
            ("Crashes", "Scrapes slow you. Head-on costs two seconds."),
            ("Watch out", "Train, pendulum, toast, fan and cat won't stop for you."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Fly (up is up)", "[Mouse] or [W] [A] [S] [D]", "[Arrows] or [I] [J] [K] [L]", "[Left stick]"),
            new Briefing.Binding("Boost", "Hold [Space] or [Click]", "Hold [Right Shift] or [Enter]", "Hold [A] or [RT]"),
            new Briefing.Binding("Brake, turn tighter", "Hold [C]", "Hold [H]", "Hold [B]"),
            new Briefing.Binding("Goggles", "[R]", "[U]", "[X]"),
        },
    };
    public override float TimeLimit => Rules.TimeLimit;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;

    const float Ending = 2.6f; // how long the finish gets
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Race race;
    Solid walls;
    BuzzView view;
    BuzzHud hud;
    BuzzAudio sound;
    Brain brain;
    readonly Hands[] hands = { new Hands(), new Hands() };
    Foresight.Hands line; // the host's, for what the joiner does
    BuzzFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        walls = BuzzLook.Walls();
        race = new Race(walls);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(Random.Range(1, 1000000), Stick.Taps, wide: true);
        view = new BuzzView(transform, walls);
        view.Reset(race);
        hud = new BuzzHud();
        hud.Reset();
        var ear = view.Eye(0) ?? view.Eye(1);
        sound = new BuzzAudio(ear != null ? ear.Camera.gameObject : gameObject);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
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
        race.Soon = CountingDown || open;
        if (open) for (int p = 0; p < 2; p++) if (p == 0 || brain == null && line == null) hands[p].Read(p, dt);
        Goggles();
        if (Mathf.Abs(dt - 2f * Rules.Dt) < 0.0012f) dt = 2f * Rules.Dt; // lock to 60 Hz displays: no dropped or doubled steps
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Rules.Dt - 0.001f));
        while (acc >= Rules.Dt - 0.00001f && n++ < 12) { acc -= Rules.Dt; Advance(); }
        if (n >= 12) acc = 0f;
        Show(dt);

        if (race.Winner >= 0 && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(race.Winner);
    }

    void Goggles() { for (int p = 0; p < 2; p++) if (hands[p].TakeView() && view.Eye(p) != null) view.Eye(p).Goggles = !view.Eye(p).Goggles; }

    /// <summary>The clock waits while the winner flies out.</summary>
    protected override void Tick() { if (race.Winner >= 0) TimeLeft += Time.deltaTime; }

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        if (open && !NetSession.Watching) hands[Joined].Read(Joined, dt * follower.Pace);
        Goggles();
        follower.Run(dt, hands[Joined].Take().Pack());
        if (!follower.Ready) { Show(dt); return; }
        if (race != follower.Sim)
        {
            race = follower.Sim;
            happened = follower.EventCount;
            view.Reset(race); hud.Reset(); hands[Joined].Reset();
        }
        open = race.Tick > 0 || follower.Pace > 0f;
        view.Follow(follower.Before, race);
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) Happen(follower.Events[happened % most]);
        Show(open ? dt * follower.Pace : dt); // before the start there is still something to look at
    }

    void Advance()
    {
        if (open)
        {
            view.Before(race);
            race.HandsOff = !IsPlaying && race.Winner < 0; // time has run out
            race.Step(hands[0].Take(), brain != null ? brain.Think(race, 1) : line != null ? Stick.Unpack(line.For(race.Tick + 1, race.D[1].Held.Pack())) : hands[1].Take());
            view.Step(race);
        }
        foreach (var m in race.Events)
        {
            Happen(m);
            if (m.Kind == Happening.Finish && race.Winner == m.Who) SlowMo.Play(0.35f, 0.9f);
        }
        race.Events.Clear();
    }

    void Happen(in Moment m) { view.Happen(race, m); hud.Happen(race, m); sound.Happen(race, m); }

    void Show(float dt)
    {
        int stage = open ? 2 : race.Soon ? 1 : 0;
        view.Draw(race, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Rules.Dt), stage, dt);
        hud.Update(race, open, dt);
        sound.Update(race, stage, dt);
    }

    protected override int DecideOnTimeout() => race.Leader;

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, race.Tick);
    public override float[] HudData() => line?.Write(race, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new BuzzFollower(walls, NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || !open && !race.Soon || Event.current.type != EventType.Repaint) return;
        hud.Draw(race, view, hands, open);
    }
}
