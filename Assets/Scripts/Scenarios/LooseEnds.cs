using System.Collections.Generic;
using Ends;
using Ends.Sim;
using UnityEngine;

/// <summary>
/// Cleaning up a space station without any weight: two astronauts put things back, plug cables in and strap it all down, and take
/// each other's jobs over. Nobody says what's right until Mission Control looks at every job at the end. The rules are in Ends/Sim
/// (numbers in Rules.cs), how it looks in Ends/EndsView.cs, and the models come from Art/Ends. This fits it into the arena.
///
/// Online it works like Claim Jumpers: the host sends the state of the game, and the joiner plays on from it by itself until the
/// next one arrives, with its own hands on its own astronaut.
/// </summary>
public class LooseEnds : Scenario
{
    public override string Title => "Loose Ends";
    public override Briefing Briefing => new Briefing
    {
        View = "First person, no gravity",
        Goal = "Do more jobs right than your rival before Mission Control inspects.",
        TimeUp = "Every right job is +1, every wrong one -1. Then fewest wrong, then most strapped",
        Rules = new[]
        {
            ("Put it back", "Food, tools and cargo each have a labelled place. Read twice: SOAP doesn't go where SOUP goes."),
            ("Plug it in", "Every cable fits every port. Only one is right."),
            ("Strap it down", "It takes time, but a strapped job stays put and is hard to take over."),
            ("Take over", "A job counts for whoever did it last. Undo your rival's straps, and it's yours."),
            ("Hold on", "The engines fire three times. Whatever isn't strapped flies to one end, and so do you."),
            ("The inspection", "Nobody tells you what's wrong. Mission Control counts at the end, job by job."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Float where you look", "[Mouse] + [W] [A] [S] [D]", "[I] [J] [K] [L] + [Arrows]", "[Sticks]"),
            new Briefing.Binding("Take, put, plug in", "[Click] or [F]", "[Enter]", "[RT]"),
            new Briefing.Binding("Strap down, undo", "Hold [Click] or [F]", "Hold [Enter]", "Hold [RT]"),
            new Briefing.Binding("Push off a wall", "[Space]", "[Right Shift]", "[A]"),
            new Briefing.Binding("Hold on", "Hold [Space]", "Hold [Right Shift]", "Hold [A]"),
            new Briefing.Binding("Throw, or shove", "[Right click] or [E]", "[O]", "[LT]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    /// <summary>There's no time left to show during the inspection.</summary>
    public override bool ShowsClock => sim == null || !sim.Over;

    const float Frame = Rules.Frame;
    const int Kept = 16, Each = 7, Header = 4 + Kept * Each; // events sent along each time, in case a snapshot gets lost
    const int Ahead = 5; // joiner: how many frames it may play on by itself
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    static int rounds;

    Cleanup sim;
    EndsView view;
    EndsHud hud;
    Brain brain;
    readonly Grip[] hands = { new Grip(), new Grip() };
    readonly float[] mine = new float[Grip.Size];
    bool open, joiner, met;
    float acc, scale = 1f;
    int id, happened, hostTick;
    readonly List<Ends.Sim.Event> recent = new List<Ends.Sim.Event>();
    float[] packet;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        joiner = NetSession.Mode == NetSession.Role.Client;
        sim = new Cleanup(joiner ? 1 : Random.Range(1, 1000000));
        view = new EndsView(transform);
        hud = new EndsHud();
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
            hands[p].Reset(sim.C[p].Yaw);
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
        if (open && Time.timeScale > 0f) for (int p = 0; p < 2; p++) if (hands[p].Own) hands[p].Read(Controls.Fps(p));
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (!joiner && sim.Done && IsPlaying) DeclareWinner(sim.Report.Winner);
    }

    /// <summary>The game's own clock counts. Once it has run out there's still the inspection to come.</summary>
    protected override void Tick() => TimeLeft = Mathf.Max(0.01f, sim.Left);

    /// <summary>The joiner's own astronaut follows its own hands at once.</summary>
    Stick Own() => hands[Joined].Own ? hands[Joined].Take() : sim.C[Joined].Held;

    void Advance()
    {
        if (open && !(joiner && sim.Tick - hostTick >= Ahead))
        {
            if (joiner) sim.Step(sim.C[0].Held, Own());
            else
            {
                Stick a = hands[0].Take(), b = brain != null ? brain.Think(sim, 1) : hands[1].Take();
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
        if (joiner || sim == null || brain != null || data == null || data.Length != Grip.Size || (int)data[0] != id) return;
        if (open) hands[Joined].Hear(data);
    }

    public override float[] HudData()
    {
        if (NetSession.Mode != NetSession.Role.Host || sim == null) return null;
        if (packet == null) packet = new float[Header + Cleanup.Size];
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
            packet[at + 1] = e.Who; packet[at + 2] = e.At.x; packet[at + 3] = e.At.y; packet[at + 4] = e.At.z; packet[at + 5] = e.N; packet[at + 6] = e.Power;
        }
        sim.Save(packet, Header);
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < Header + Cleanup.Size || view == null) return;
        joiner = true;
        bool fresh = !met || id != (int)d[0]; // the first we hear of it
        int seed = Cleanup.SeedOf(d, Header);
        if (seed != sim.Seed) { sim = new Cleanup(seed); fresh = true; } // the host has dealt the labels
        int before = sim.Tick;
        Vector3 a = sim.C[0].Pos, b = sim.C[1].Pos;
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
                view.Happen(sim, new Ends.Sim.Event { Kind = (Ev)(int)d[at], Who = Mathf.Clamp((int)d[at + 1], 0, 1), At = new Vector3(d[at + 2], d[at + 3], d[at + 4]), N = (int)d[at + 5], Power = d[at + 6] });
        }
        happened = all;

        // Back to where this machine had already got to.
        int ahead = fresh || !open ? 0 : Mathf.Clamp(before - hostTick, 0, Ahead);
        for (int k = 0; k < ahead; k++) sim.Step(sim.C[0].Held, Own());
        sim.Events.Clear();
        if (!fresh && sim.Tick == before) view.Corrected(a - sim.C[0].Pos, b - sim.C[1].Pos); // it slides over, not jumps
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
