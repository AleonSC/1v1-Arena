using System.Collections.Generic;
using Aces;
using Aces.Sim;
using UnityEngine;

/// <summary>
/// A dogfight: two fighter planes over sea cliffs and clouds, with guns, rockets that home in, and barrel rolls and flares against those.
/// The rules are in Aces/Sim (numbers in Rules.cs), how it looks in Aces/AcesView.cs, and the models come from Art/Aces. This
/// fits it into the arena.
///
/// Online it works like Skysunder: the host sends the state of the battle, and the joiner plays on from it by itself until the
/// next one arrives, with its own hands on its own plane.
/// </summary>
public class AceHigh : Scenario
{
    public override string Title => "Ace High";
    public override Briefing Briefing => new Briefing
    {
        View = "3D dogfight",
        Goal = "Shoot your rival down " + Rules.Goal + " times.",
        TimeUp = "Most shoot-downs wins, then most health",
        Rules = new[]
        {
            ("Guns", "Aim at the small ring ahead of them: that's where they will be. Hold too long and the guns jam."),
            ("Rockets", "Keep them in front of you until the lock closes, then fire."),
            ("Rocket on you?", "Barrel roll when it says ROLL (bullets bounce off too), or drop flares: they blow up every rocket locked on to you, but take " + Rules.FlareEvery + " seconds to come back."),
            ("Get behind them", "Brake to turn tighter, boost to get away. Both use the same energy."),
            ("Hide", "Nothing can lock on to you inside a cloud."),
            ("Balloons", "Fly through or shoot one: repairs, rockets, or red-hot guns."),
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
    const int Kept = 14, Each = 5, Header = 4 + Kept * Each; // events sent along each time, in case a snapshot gets lost
    const int Ahead = 5; // joiner: how many frames it may play on by itself
    const float Ending = 2.4f; // how long the last explosion gets

    static int rounds;

    Battle sim;
    AcesView view;
    AcesHud hud;
    AcesMusic music;
    Brain brain;
    readonly Yoke[] hands = { new Yoke(), new Yoke() };
    bool open, joiner, met;
    float acc, scale = 1f, ending;
    int id, happened, hostTick;
    readonly List<Aces.Sim.Event> recent = new List<Aces.Sim.Event>();
    readonly Dictionary<int, float[]> packets = new Dictionary<int, float[]>(); // one for each size it can have

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        joiner = NetSession.Mode == NetSession.Role.Client;
        sim = new Battle(joiner ? 1 : Random.Range(1, 1000000));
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

    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime) * (joiner ? scale : 1f);
        if (joiner) hands[Joined].Read(Joined, dt); // only to fly on between two messages, and to show the stick
        else if (open) for (int p = 0; p < 2; p++) if (p == 0 || brain == null) hands[p].Read(p, dt);
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (!joiner && sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(sim.Winner);
    }

    /// <summary>The clock waits while the last one falls.</summary>
    protected override void Tick() { if (sim.Over) TimeLeft += Time.deltaTime; }

    /// <summary>The joiner's own plane follows its own hands at once. What it fires, the host decides.</summary>
    Stick Own()
    {
        Stick mine = hands[Joined].Take(), told = sim.P[Joined].Held;
        mine.Guns = told.Guns; mine.Rocket = told.Rocket; mine.Roll = told.Roll; mine.Flares = told.Flares;
        return mine;
    }

    void Advance()
    {
        if (open && !(joiner && sim.Tick - hostTick >= Ahead))
        {
            if (joiner) sim.Step(sim.P[0].Held, Own());
            else
            {
                Stick a = hands[0].Take(), b = brain != null ? brain.Think(sim, 1) : hands[1].Take();
                bool live = IsPlaying; // time may have run out with both still up
                sim.Step(live ? a : default, live ? b : default);
            }
        }
        view.Tick(sim);
        if (!joiner)
            foreach (var e in sim.Events)
            {
                view.Happen(sim, e);
                if (e.Kind == Ev.Down && sim.Over) SlowMo.Play(0.3f, 1.1f);
                recent.Add(e);
                if (recent.Count > Kept) recent.RemoveAt(0);
                happened++;
            }
        sim.Events.Clear(); // the joiner hears of them from the host
    }

    void Show(float dt)
    {
        view.Draw(sim, Mathf.Clamp01(acc / Frame), open, dt);
        hud.Tick(sim, dt);
        bool both = sim.P[0].Flying && sim.P[1].Flying;
        float near = both ? Mathf.InverseLerp(420f, 160f, (sim.P[0].Pos - sim.P[1].Pos).magnitude) : 0f;
        bool last = sim.P[0].Kills == Rules.Goal - 1 || sim.P[1].Kills == Rules.Goal - 1 || open && TimeLeft < 25f && !joiner;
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

    public override float[] HudData()
    {
        if (NetSession.Mode != NetSession.Role.Host || sim == null) return null;
        int handfuls = sim.Handfuls();
        if (!packets.TryGetValue(handfuls, out var packet)) packets[handfuls] = packet = new float[Header + Battle.Size(handfuls)];
        packet[0] = id;
        packet[1] = open ? 1f : 0f;
        packet[2] = Time.timeScale;
        packet[3] = happened;
        for (int i = 0; i < Kept; i++)
        {
            bool on = i < recent.Count;
            var e = on ? recent[i] : default;
            int at = 4 + i * Each;
            packet[at] = on ? (float)e.Kind : -1f;
            packet[at + 1] = e.Who; packet[at + 2] = e.At.x; packet[at + 3] = e.At.y; packet[at + 4] = e.At.z;
        }
        sim.Save(packet, Header, handfuls);
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < Header + Battle.Size(0) || view == null) return;
        joiner = true;
        bool fresh = !met || id != (int)d[0]; // this copy lives on when the same game is played twice in a row
        met = true;
        if (fresh) { id = (int)d[0]; happened = (int)d[3]; view.Reset(); hud.Reset(); hands[Joined].Reset(); }
        open = d[1] != 0f;
        scale = d[2];
        int before = sim.Tick;
        Vector3 a = sim.P[0].Pos, b = sim.P[1].Pos;
        if (!sim.Load(d, Header)) return;
        hostTick = sim.Tick;

        // What happened since the last one, oldest first.
        int all = (int)d[3], count = 0;
        while (count < Kept && d[4 + count * Each] >= 0f) count++;
        for (int i = 0; i < count; i++)
        {
            int at = 4 + i * Each;
            if (all - count + i >= happened) view.Happen(sim, new Aces.Sim.Event { Kind = (Ev)(int)d[at], Who = Mathf.Clamp((int)d[at + 1], 0, 1), At = new Vector3(d[at + 2], d[at + 3], d[at + 4]) });
        }
        happened = all;

        // Back to where this machine had already got to.
        int ahead = fresh || !open ? 0 : Mathf.Clamp(before - hostTick, 0, Ahead);
        for (int k = 0; k < ahead; k++) sim.Step(sim.P[0].Held, Own());
        sim.Events.Clear();
        if (!fresh && sim.Tick == before) view.Corrected(a - sim.P[0].Pos, b - sim.P[1].Pos); // it slides over, not jumps
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, hands, open);
    }
}
