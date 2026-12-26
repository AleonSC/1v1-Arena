using System.Collections.Generic;
using Gods;
using Gods.Sim;
using UnityEngine;

/// <summary>
/// Two gods at a table in a hallway that goes on for too long, each with a small planet over a saucer. Sun and rain make their own
/// people do well; meteors, ice ages and bad ideas keep the other's from it. Whoever's people leave first wins. The rules are in
/// Gods/Sim (numbers in Rules.cs), how it looks in Gods/GodsView.cs, and the models come from Art/Gods. This fits it into the arena.
///
/// Online it works like Claim Jumpers: the host sends the state of the game, and the joiner plays on from it by itself until the
/// next one arrives, with its own hands on its own planet.
/// </summary>
public class SmallGods : Scenario
{
    public override string Title => "Small Gods";
    public override Briefing Briefing => new Briefing
    {
        View = "First person",
        Goal = "Raise tiny people on your planet until they launch a rocket.",
        TimeUp = "Whoever's people have got further wins",
        Rules = new[]
        {
            ("Green is good", "Dry land needs rain, wet land needs sun. People spread over green land and get on by themselves."),
            ("Faith", "The more people you have, the more faith you get. It pays for miracles."),
            ("Look up", "On their planet your hands do harm: meteors, ice ages, bad ideas."),
            ("Catch", "Look at a meteor on its way to you and click. Throwing it back is free, and faster."),
            ("Lift-off", "A finished rocket takes 7 seconds to leave. One hit stops it."),
        },
        Controls = new[]
        {
            Briefing.Look,
            new Briefing.Binding("Turn your planet", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Sun, or a meteor", "[Click] or [F]", "[Enter]", "[RT]"),
            new Briefing.Binding("Rain, or an ice age", "[Right click] or [E]", "[O]", "[LT]"),
            new Briefing.Binding("A good idea, or a bad one", "Hold [Space]", "Hold [Right Shift]", "Hold [A]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    /// <summary>There's no time left to show once it's over.</summary>
    public override bool ShowsClock => sim == null || !sim.Over;

    const float Frame = Rules.Frame;
    const int Kept = 16, Each = 7, Header = 5 + Kept * Each; // events sent along each time, in case a snapshot gets lost
    const int Ahead = 5; // joiner: how many frames it may play on by itself
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    static int rounds;

    Creation sim;
    GodsView view;
    GodsHud hud;
    Brain brain;
    readonly Hands[] hands = { new Hands(), new Hands() };
    readonly float[] mine = new float[Hands.Size];
    bool open, joiner, met;
    float acc, scale = 1f;
    int id, happened, hostTick;
    readonly List<Gods.Sim.Event> recent = new List<Gods.Sim.Event>();
    float[] packet;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        joiner = NetSession.Mode == NetSession.Role.Client;
        sim = new Creation(joiner ? 1 : Random.Range(1, 1000000));
        view = new GodsView(transform);
        hud = new GodsHud();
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
            hands[p].Reset(sim.G[p].Yaw, sim.G[p].Pitch);
            hands[p].Own = !NetSession.Watching && (joiner ? p == Joined : p == 0 || brain == null && NetSession.Mode == NetSession.Role.Offline);
        }
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime) * (joiner ? scale : 1f);
        if (open && Time.timeScale > 0f) for (int p = 0; p < 2; p++) if (hands[p].Own) hands[p].Read(Controls.Fps(p), view.Slow(p));
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (!joiner && sim.Done && IsPlaying) DeclareWinner(sim.Winner);
    }

    /// <summary>The game's own clock counts. Once it has run out there's still something to see.</summary>
    protected override void Tick() => TimeLeft = Mathf.Max(0.01f, sim.Left);

    /// <summary>The joiner's own god follows its own hands at once.</summary>
    Gesture Own() => hands[Joined].Own ? hands[Joined].Take() : sim.G[Joined].Held;

    void Advance()
    {
        if (open && !(joiner && sim.Tick - hostTick >= Ahead))
        {
            if (joiner) sim.Step(sim.G[0].Held, Own());
            else
            {
                Gesture a = hands[0].Take(), b = brain != null ? brain.Think(sim, 1) : hands[1].Take();
                sim.Step(a, b);
            }
        }
        view.Tick(sim);
        if (!joiner)
            foreach (var e in sim.Events)
            {
                view.Happen(sim, e);
                recent.Add(e);
                if (recent.Count > Kept) recent.RemoveAt(0);
                happened++;
            }
        sim.Events.Clear(); // the joiner hears of them from the host
    }

    void Show(float dt)
    {
        view.Draw(sim, hands, Mathf.Clamp01(acc / Frame), open, dt);
        hud.Tick(sim, open, dt);
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData()
    {
        if (!joiner || !hands[Joined].Own) return null;
        hands[Joined].Write(mine, id);
        return mine;
    }

    public override void JoinerSent(float[] data)
    {
        if (joiner || sim == null || brain != null || data == null || data.Length != Hands.Size || (int)data[0] != id) return;
        if (open) hands[Joined].Hear(data);
    }

    public override float[] HudData()
    {
        if (NetSession.Mode != NetSession.Role.Host || sim == null) return null;
        if (packet == null) packet = new float[Header + Creation.Size];
        packet[0] = id;
        packet[1] = open ? 1f : 0f;
        packet[2] = Time.timeScale;
        packet[3] = happened;
        packet[4] = sim.Seed;
        for (int i = 0; i < Kept; i++)
        {
            bool on = i < recent.Count;
            var e = on ? recent[i] : default;
            int at = 5 + i * Each;
            packet[at] = on ? (float)e.Kind : -1f;
            packet[at + 1] = e.Who; packet[at + 2] = e.At.x; packet[at + 3] = e.At.y; packet[at + 4] = e.At.z; packet[at + 5] = e.N; packet[at + 6] = e.Power;
        }
        sim.Save(packet, Header);
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < Header + Creation.Size || view == null) return;
        joiner = true;
        bool fresh = !met || id != (int)d[0]; // the first we hear of it
        int seed = (int)d[4];
        if (seed != sim.Seed) { sim = new Creation(seed); fresh = true; } // the host's planets have a climate of their own
        int before = sim.Tick;
        if (!sim.Load(d, Header)) return;
        met = true;
        open = d[1] != 0f;
        scale = d[2];
        hostTick = sim.Tick;
        if (fresh) { id = (int)d[0]; happened = (int)d[3]; Begin(); }

        // What happened since the last one, oldest first.
        int all = (int)d[3], count = 0;
        while (count < Kept && d[5 + count * Each] >= 0f) count++;
        for (int i = 0; i < count; i++)
        {
            int at = 5 + i * Each;
            if (all - count + i >= happened)
                view.Happen(sim, new Gods.Sim.Event { Kind = (Ev)(int)d[at], Who = Mathf.Clamp((int)d[at + 1], 0, 1), At = new Vector3(d[at + 2], d[at + 3], d[at + 4]), N = (int)d[at + 5], Power = d[at + 6] });
        }
        happened = all;

        // Back to where this machine had already got to.
        int ahead = fresh || !open ? 0 : Mathf.Clamp(before - hostTick, 0, Ahead);
        for (int k = 0; k < ahead; k++) sim.Step(sim.G[0].Held, Own());
        sim.Events.Clear();
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
