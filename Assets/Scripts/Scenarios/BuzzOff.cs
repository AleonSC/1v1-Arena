using System.Collections.Generic;
using Buzz;
using Buzz.Sim;
using UnityEngine;
using Tape = Hockey.Sim.Tape;

/// <summary>
/// A drone race on Christmas night. The drones are four centimetres across, so the course goes where nothing else fits: under the
/// couch, up through the grandfather clock, down the dollhouse's stairs, inside the wall, through the air duct and round the tree.
/// The rules are in Buzz/Sim (numbers in Rules.cs, the way in Course.cs), how it looks in Buzz/BuzzView.cs, and the models come from
/// Art/Buzz. This fits it into the arena.
///
/// Online it works like Ace High: the host sends the state of the race, and the joiner flies on from it by itself until the next one
/// arrives, with its own hands on its own drone.
/// </summary>
public class BuzzOff : Scenario
{
    public override string Title => "Buzz Off";
    public override Briefing Briefing => new Briefing
    {
        View = "3D drone race",
        Goal = "Fly your tiny drone " + Rules.Laps + " times round the house before your rival does.",
        TimeUp = "Whoever got further wins",
        Rules = new[]
        {
            ("Steering", "Let go and it follows the lights by itself. Steer to cut corners and dodge things."),
            ("Boost", "Runs on charge. Hoops give the most, but they hang where it's tight."),
            ("Close shaves", "Fly fast right along a wall, without touching it: that charges too."),
            ("Behind them", "Stay right on their tail and you take their charge."),
            ("Crashes", "Scraping costs speed. Hitting something head-on costs about two seconds."),
            ("The house", "The train, the pendulum, the toast, the fan and the cat don't stop for anybody."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Fly (up is up)", "[Mouse] or [W] [A] [S] [D]", "[Arrows] or [I] [J] [K] [L]", "[Left stick]"),
            new Briefing.Binding("Boost", "Hold [Space] or [Click]", "Hold [Right Shift] or [Enter]", "Hold [A] or [RT]"),
            new Briefing.Binding("Brake, turn tighter", "Hold [C]", "Hold [H]", "Hold [B]"),
            new Briefing.Binding("Goggles on or off", "[R]", "[U]", "[X]"),
        },
    };
    public override float TimeLimit => Rules.TimeLimit;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;

    const int Kept = 12, Each = 6, Header = 5; // events sent along each time, in case a snapshot gets lost
    const int Ahead = 14; // joiner: how many steps it may fly on by itself
    const float Ending = 2.6f; // how long the finish gets
    const int Joined = 1; // which of the two sits at the joiner's machine

    static int rounds;

    Race race;
    Solid walls;
    BuzzView view;
    BuzzHud hud;
    BuzzAudio sound;
    Brain brain;
    readonly Hands[] hands = { new Hands(), new Hands() };
    bool open, soon, joiner, met;
    float acc, scale = 1f, ending;
    int id, happened, hostTick;
    readonly List<Moment> recent = new List<Moment>();
    readonly float[] packet = new float[Header + Kept * Each + Race.Size];
    readonly Tape tape = new Tape(null);

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        joiner = NetSession.Mode == NetSession.Role.Client;
        walls = BuzzLook.Walls();
        race = new Race(walls);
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

    /// <summary>Nobody who only watches flies anything.</summary>
    static bool Flies => !NetSession.Watching;

    protected override void Update()
    {
        if (view == null) return;
        base.Update();
        if (!joiner) soon = CountingDown || open;

        float dt = Mathf.Min(0.1f, Time.deltaTime) * (joiner ? scale : 1f);
        if (joiner) { if (Flies) hands[Joined].Read(Joined, dt); } // only to fly on between two messages, and to show the stick
        else if (open) for (int p = 0; p < 2; p++) if (p == 0 || brain == null) hands[p].Read(p, dt);
        for (int p = 0; p < 2; p++) if (hands[p].TakeView() && view.Eye(p) != null) view.Eye(p).Goggles = !view.Eye(p).Goggles;

        if (Mathf.Abs(dt - 2f * Rules.Dt) < 0.0012f) dt = 2f * Rules.Dt; // lock to 60 Hz displays: no dropped or doubled steps
        acc += dt;
        int n = 0;
        while (acc >= Rules.Dt - 0.00001f && n++ < 12) { acc -= Rules.Dt; Advance(); }
        if (n >= 12) acc = 0f;
        Show(dt);

        if (!joiner && race.Winner >= 0 && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(race.Winner);
    }

    /// <summary>The clock waits while the winner flies out.</summary>
    protected override void Tick() { if (race.Winner >= 0) TimeLeft += Time.deltaTime; }

    /// <summary>The joiner's own drone follows its own hands at once.</summary>
    Stick Own() => Flies ? hands[Joined].Take() : race.D[Joined].Held;

    void Advance()
    {
        if (open && !(joiner && race.Tick - hostTick >= Ahead))
        {
            view.Before(race);
            if (joiner) race.Step(race.D[0].Held, Own());
            else
            {
                Stick a = hands[0].Take(), b = brain != null ? brain.Think(race, 1) : hands[1].Take();
                bool live = IsPlaying || race.Winner >= 0;
                race.Step(live ? a : default, live ? b : default);
            }
            view.Step(race);
        }
        if (!joiner)
            foreach (var m in race.Events)
            {
                Happen(m);
                if (m.Kind == Happening.Finish && race.Winner == m.Who) SlowMo.Play(0.35f, 0.9f);
                recent.Add(m);
                if (recent.Count > Kept) recent.RemoveAt(0);
                happened++;
            }
        race.Events.Clear(); // the joiner hears of them from the host
    }

    void Happen(in Moment m) { view.Happen(race, m); hud.Happen(race, m); sound.Happen(race, m); }

    void Show(float dt)
    {
        int stage = open ? 2 : soon ? 1 : 0;
        view.Draw(race, Mathf.Clamp01(acc / Rules.Dt), stage, dt);
        hud.Update(race, open, dt);
        sound.Update(race, stage, dt);
    }

    protected override int DecideOnTimeout() => race.Leader;

    // ---------------------------------------------------------------- online

    public override float[] HudData()
    {
        if (NetSession.Mode != NetSession.Role.Host || race == null) return null;
        packet[0] = id;
        packet[1] = (open ? 1f : 0f) + (soon ? 2f : 0f);
        packet[2] = Time.timeScale;
        packet[3] = happened;
        packet[4] = recent.Count;
        for (int i = 0; i < recent.Count; i++)
        {
            var m = recent[i];
            int at = Header + i * Each;
            packet[at] = (float)m.Kind; packet[at + 1] = m.Who; packet[at + 2] = m.At.x; packet[at + 3] = m.At.y; packet[at + 4] = m.At.z; packet[at + 5] = m.What;
        }
        tape.Data = packet;
        race.Sync(tape.Start(true, Header + Kept * Each));
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < packet.Length || view == null) return;
        joiner = true;
        bool fresh = !met || id != (int)d[0]; // this copy lives on when the same game is played twice in a row
        met = true;
        if (fresh) { id = (int)d[0]; happened = (int)d[3]; hands[Joined].Reset(); }
        open = ((int)d[1] & 1) != 0;
        soon = ((int)d[1] & 2) != 0;
        scale = d[2];
        int before = race.Tick;
        Vector3 a = race.D[0].Pos, b = race.D[1].Pos;
        tape.Data = d;
        race.Sync(tape.Start(false, Header + Kept * Each));
        hostTick = race.Tick;
        if (fresh) { view.Reset(race); hud.Reset(); }

        // What happened since the last one, oldest first.
        int all = (int)d[3], count = Mathf.Clamp((int)d[4], 0, Kept);
        for (int i = 0; i < count; i++)
        {
            int at = Header + i * Each;
            if (all - count + i >= happened) Happen(new Moment { Kind = (Happening)(int)d[at], Who = Mathf.Clamp((int)d[at + 1], 0, 1), At = new Vector3(d[at + 2], d[at + 3], d[at + 4]), What = d[at + 5] });
        }
        happened = all;

        // Back to where this machine had already got to.
        int ahead = fresh || !open ? 0 : Mathf.Clamp(before - hostTick, 0, Ahead);
        for (int k = 0; k < ahead; k++) { view.Before(race); race.Step(race.D[0].Held, Own()); }
        race.Events.Clear();
        if (!fresh && race.Tick == before) view.Corrected(race.D[0].Pos - a, race.D[1].Pos - b); // it slides over, not jumps
        else view.Before(race);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || !open && !soon || Event.current.type != EventType.Repaint) return;
        hud.Draw(race, view, hands, open);
    }
}
