using System.Collections.Generic;
using Belt;
using Belt.Sim;
using UnityEngine;

/// <summary>
/// Two people at a long conveyor belt each, face to face: things come along, and go into the slot for that kind of thing or into the
/// trash, wherever the labels hang just now. Nobody hears what was wrong until the slots are opened at the end. The rules are in Belt/Sim (numbers in
/// Rules.cs, the things in Things.cs), how it looks in Belt/BeltView.cs, and the hall, the things and the people come from Art/Belt. This fits it into the arena.
///
/// Online it works like Loose Ends: the host sends the state of the game, and the joiner plays on from it by itself until the next
/// one arrives, with its own hand on its own belt.
/// </summary>
public class MixedSignals : Scenario
{
    public override string Title => "Mixed Signals";
    public override Briefing Briefing => new Briefing
    {
        View = "Your own conveyor belt, face to face",
        Goal = "Sort more things right than your rival.",
        TimeUp = "Each right one is +1, each wrong one -1",
        Rules = new[]
        {
            ("Sort", "Drop each thing into the slot for its kind. Labels trade places now and then."),
            ("Trash", "Throw out what's broken or rotten. If it wobbles, look underneath."),
            ("Can't decide?", "Let it ride by. That costs nothing."),
            ("Sabotage", "Throw your trash onto their belt: +1 if they sort it. " + Rules.Row + " right in a row earn you a trick."),
            ("The end", "Nobody tells you what's wrong until the slots are opened."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move your hand", "[Mouse] or [W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Hold, and let go", "Hold [Click] or [F]", "Hold [Enter]", "Hold [RT]"),
            new Briefing.Binding("Turn over, unwrap", "[Right click]", "[O]", "[LT]"),
            new Briefing.Binding("Throw to them", "[Space]", "[Right Shift]", "[A]"),
            new Briefing.Binding("Sabotage", "[E] or [Q]", "[U] or [H]", "[RB] or [LB]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    /// <summary>There's no time left to show while the slots are opened.</summary>
    public override bool ShowsClock => sim == null || !sim.Over;

    const float Frame = Rules.Frame;
    const int Kept = 16, Each = 5, Header = 4 + Kept * Each; // events sent along each time, in case a snapshot gets lost
    const int Ahead = 5; // joiner: how many frames it may play on by itself
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    static int rounds;

    Sorting sim;
    BeltView view;
    BeltHud hud;
    Brain brain;
    readonly BeltHands[] hands = { new BeltHands(), new BeltHands() };
    readonly float[] mine = new float[BeltHands.Size];
    bool open, joiner, met;
    float acc, scale = 1f;
    int id, happened, hostTick;
    readonly List<Belt.Sim.Event> recent = new List<Belt.Sim.Event>();
    float[] packet;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        joiner = NetSession.Mode == NetSession.Role.Client;
        sim = new Sorting(joiner ? 1 : Random.Range(1, 1000000));
        view = new BeltView(transform);
        hud = new BeltHud();
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    /// <summary>Everybody to their places.</summary>
    void Begin()
    {
        view.Reset(met && sim.Tick > 120);
        hud.Reset();
        for (int p = 0; p < 2; p++)
        {
            hands[p].Reset();
            hands[p].Own = !NetSession.Watching && (joiner ? p == Joined : p == 0 || brain == null && NetSession.Mode == NetSession.Role.Offline);
        }
    }

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime) * (joiner ? scale : 1f);
        if (open && Time.timeScale > 0f) for (int p = 0; p < 2; p++) if (hands[p].Own) hands[p].Read(Controls.Fps(p), !Controls.OnPad(p) && (p == 0 || Controls.SoloMachine), Mathf.Min(0.1f, Time.unscaledDeltaTime));
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (!joiner && sim.Done && IsPlaying) DeclareWinner(sim.Winner);
    }

    /// <summary>The game's own clock counts. Once it has run out there are still the slots to open.</summary>
    protected override void Tick() => TimeLeft = Mathf.Max(0.01f, sim.Left);

    /// <summary>The joiner's own belt follows its own hands at once.</summary>
    Stick Own() => hands[Joined].Own ? hands[Joined].Take() : sim.S[Joined].Hand;

    void Advance()
    {
        if (open && !(joiner && sim.Tick - hostTick >= Ahead))
        {
            if (joiner) sim.Step(sim.S[0].Hand, Own());
            else
            {
                Stick a = hands[0].Take(), b = brain != null ? brain.Think(sim, 1) : hands[1].Take();
                sim.Step(a, b);
            }
        }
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
        view.Draw(sim, hands, Mathf.Clamp(acc, 0f, Frame), open, dt);
        hud.Tick(open, dt);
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
        if (joiner || sim == null || brain != null || data == null || data.Length != BeltHands.Size || (int)data[0] != id) return;
        if (open) hands[Joined].Hear(data);
    }

    public override float[] HudData()
    {
        if (NetSession.Mode != NetSession.Role.Host || sim == null) return null;
        if (packet == null) packet = new float[Header + Sorting.Size];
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
            packet[at + 1] = e.Who; packet[at + 2] = e.N; packet[at + 3] = e.X; packet[at + 4] = e.Z;
        }
        sim.Save(packet, Header);
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < Header + Sorting.Size || view == null) return;
        joiner = true;
        bool fresh = !met || id != (int)d[0]; // the first we hear of it
        int seed = Sorting.SeedOf(d, Header);
        if (seed != sim.Seed) { sim = new Sorting(seed); fresh = true; } // the host has dealt the things
        int before = sim.Tick;
        if (!sim.Load(d, Header)) return;
        met = true;
        open = d[1] != 0f;
        scale = d[2];
        hostTick = sim.Tick;
        if (fresh) { id = (int)d[0]; happened = (int)d[3]; Begin(); }

        // What happened since the last one, oldest first.
        int all = (int)d[3], count = 0;
        while (count < Kept && d[4 + count * Each] >= 0f) count++;
        for (int i = 0; i < count; i++)
        {
            int at = 4 + i * Each;
            if (all - count + i >= happened)
                view.Happen(sim, new Belt.Sim.Event { Kind = (Ev)(int)d[at], Who = Mathf.Clamp((int)d[at + 1], 0, 1), N = (int)d[at + 2], X = d[at + 3], Z = d[at + 4] });
        }
        happened = all;

        // Back to where this machine had already got to.
        int ahead = fresh || !open ? 0 : Mathf.Clamp(before - hostTick, 0, Ahead);
        for (int k = 0; k < ahead; k++) sim.Step(sim.S[0].Hand, Own());
        sim.Events.Clear();
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
