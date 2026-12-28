using System.Collections.Generic;
using Loops;
using Loops.Sim;
using UnityEngine;

/// <summary>
/// Two people on a ship whose last twenty seconds happen over and over. Whatever they do, they do again in every loop that
/// follows, while they themselves do something else: hold a door open, and walk through it the next time. Whoever is in the escape
/// pod first gets away. The rules are in Loops/Sim (numbers in Rules.cs), how it looks in Loops/LoopsView.cs, and the models come
/// from Art/Loops. This fits it into the arena.
///
/// Online it works like Claim Jumpers: the host sends the state of the game, and the joiner plays on from it by itself until the
/// next one arrives, with its own hands on its own player.
/// </summary>
public class Again : Scenario
{
    public override string Title => "Again";
    public override Briefing Briefing => new Briefing
    {
        View = "Third person",
        Goal = "Get to the escape pod with the help of your echoes, and of theirs.",
        TimeUp = "Whoever got further wins",
        Rules = new[]
        {
            ("20 seconds", "Then the ship starts again, and your echo does everything you just did. Nothing can stop it."),
            ("Help yourself", "Loop 1: hold the lever. Loop 2: your echo holds it, so run through the door."),
            ("Four in a row", "Lever, plate, shutter, wheel. The line at the top says what to do next."),
            ("Ambush", "Your first two shoves of a loop come back every loop. Red on the floor: here comes theirs."),
            ("Remember", "Their echoes open doors for you too. Fires and the loose tank: the same in every loop."),
        },
        Controls = new[]
        {
            Briefing.Look,
            new Briefing.Binding("Run", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Hold on, or wait", "Hold [E] or [Right click]", "Hold [O]", "Hold [LT]"),
            new Briefing.Binding("Shove", "[Click] or [F]", "[Enter]", "[RT]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    /// <summary>There's no time left to show once it's over.</summary>
    public override bool ShowsClock => sim == null || !sim.Over;

    const float Frame = Rules.Frame;
    const int Kept = 16, Each = 5, Header = 5 + Kept * Each; // events sent along each time, in case a snapshot gets lost
    const int Ahead = 5; // joiner: how many frames it may play on by itself
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    static int rounds;

    Voyage sim;
    LoopsView view;
    LoopsHud hud;
    Brain brain;
    readonly Hands[] hands = { new Hands(), new Hands() };
    readonly float[] mine = new float[Hands.Size];
    bool open, joiner, met;
    float acc, scale = 1f;
    int id, happened, hostTick, loop;
    readonly List<Loops.Sim.Event> recent = new List<Loops.Sim.Event>();
    float[] packet;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        joiner = NetSession.Mode == NetSession.Role.Client;
        sim = new Voyage(joiner ? 1 : Random.Range(1, 1000000)) { Judge = !joiner };
        view = new LoopsView(transform);
        hud = new LoopsHud();
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    /// <summary>Everybody to their bunks.</summary>
    void Begin()
    {
        view.Reset(sim);
        hud.Reset();
        loop = sim.Loop;
        for (int p = 0; p < 2; p++)
        {
            hands[p].Reset();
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
        if (open && Time.timeScale > 0f) for (int p = 0; p < 2; p++) if (hands[p].Own) hands[p].Read(Controls.Fps(p), sim.Phase == Phase.Run);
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

    /// <summary>The joiner's own player follows its own hands at once.</summary>
    Stick Own() => hands[Joined].Own ? hands[Joined].Take() : sim.Live[Joined].Stick;

    void Advance()
    {
        if (open && !(joiner && sim.Tick - hostTick >= Ahead))
        {
            if (joiner) sim.Step(sim.Live[0].Stick, Own());
            else
            {
                Stick a = hands[0].Take(), b = brain != null ? brain.Think(sim, 1) : hands[1].Take();
                sim.Step(a, b);
            }
        }
        Turned();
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

    /// <summary>A new loop: everybody looks ahead again.</summary>
    void Turned()
    {
        if (sim.Loop == loop) return;
        loop = sim.Loop;
        foreach (var h in hands) if (h.Own) h.Wake();
    }

    void Show(float dt)
    {
        view.Draw(sim, hands, Mathf.Clamp01(acc / Frame), open, dt);
        hud.Tick(sim, view, open, dt);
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
        if (packet == null) packet = new float[Header + Voyage.Size];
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
            packet[at + 1] = e.Who; packet[at + 2] = e.N; packet[at + 3] = e.At.x; packet[at + 4] = e.At.y;
        }
        sim.Save(packet, Header);
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < Header + Voyage.Size || view == null) return;
        joiner = true;
        bool fresh = !met || id != (int)d[0]; // the first we hear of it
        int seed = (int)d[4];
        if (seed != sim.Seed) { sim = new Voyage(seed) { Judge = false }; fresh = true; } // the host's ship has troubles of its own
        int before = sim.Tick;
        if (!sim.Load(d, Header)) return;
        met = true;
        open = d[1] != 0f;
        scale = d[2];
        hostTick = sim.Tick;
        if (fresh) { id = (int)d[0]; happened = (int)d[3]; Begin(); }
        Turned();

        // What happened since the last one, oldest first.
        int all = (int)d[3], count = 0;
        while (count < Kept && d[5 + count * Each] >= 0f) count++;
        for (int i = 0; i < count; i++)
        {
            int at = 5 + i * Each;
            if (all - count + i >= happened)
                view.Happen(sim, new Loops.Sim.Event { Kind = (Ev)(int)d[at], Who = Mathf.Clamp((int)d[at + 1], -1, 1), N = Mathf.Clamp((int)d[at + 2], -1, 15), At = new Vector2(d[at + 3], d[at + 4]) });
        }
        happened = all;

        // Back to where this machine had already got to.
        int ahead = fresh || !open ? 0 : Mathf.Clamp(before - hostTick, 0, Ahead);
        for (int k = 0; k < ahead; k++) sim.Step(sim.Live[0].Stick, Own());
        sim.Events.Clear();
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
