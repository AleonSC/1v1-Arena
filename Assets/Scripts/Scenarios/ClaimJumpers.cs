using System.Collections.Generic;
using Claim;
using Claim.Sim;
using UnityEngine;

/// <summary>
/// A gold rush in an asteroid belt: two astronauts cut ore out of the rocks, tow it home on a line and fill the silo of their ship,
/// or see to it that the other one doesn't. The rules are in Claim/Sim (numbers in Rules.cs), how it looks in Claim/ClaimView.cs,
/// and the models come from Art/Claim. This fits it into the arena.
///
/// Online it works like Ace High: the host sends the state of the game, and the joiner plays on from it by itself until the next
/// one arrives, with its own hands on its own miner.
/// </summary>
public class ClaimJumpers : Scenario
{
    public override string Title => "Claim Jumpers";
    public override Briefing Briefing => new Briefing
    {
        View = "3D space mining",
        Goal = "First to fill their silo with " + Rules.Goal + " ore.",
        TimeUp = "Most ore in the silo wins, then most on the line",
        Rules = new[]
        {
            ("Mine", "Cut ore out of the asteroids: iron is worth 1, gold 3, crystal 5. It hooks onto your line by itself."),
            ("Bring it home", "Fly to the glowing mouth of your ship. The more you tow, the slower you turn and stop."),
            ("Cut their line", "Aim the cutter at it, and what they were towing is anybody's. On their suit it knocks them out."),
            ("Rob their silo", "Burn the striped hatch at the back of their ship, and " + Rules.Spill + " ore pours out. They get an alarm."),
            ("Charges", "Stick one to rock as a trap, to their back, or to their ship's mouth to jam it. Hidden on loose ore, it goes off inside their ship."),
            ("Careful", "Crystals blow up when they are hit or shot. In the last minute a nugget worth 10 comes down in the middle."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Fly where you look", "[Mouse] + [W] [A] [S] [D]", "[I] [J] [K] [L] + [Arrows]", "[Sticks]"),
            new Briefing.Binding("Cutter", "Hold [Click] or [F]", "Hold [Enter]", "Hold [RT]"),
            new Briefing.Binding("Draw loose ore in", "Hold [Right click] or [E]", "Hold [O]", "Hold [LT]"),
            new Briefing.Binding("Boost", "Hold [Space]", "Hold [Right Shift]", "Hold [A]"),
            new Briefing.Binding("Throw a charge", "[R]", "[U]", "[X]"),
            new Briefing.Binding("Fling your ore away", "[Q]", "[P]", "[Y]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;

    const float Frame = Rules.Frame;
    const int Kept = 16, Each = 6, Header = 4 + Kept * Each; // events sent along each time, in case a snapshot gets lost
    const int Ahead = 5; // joiner: how many frames it may play on by itself
    const float Ending = 2.6f; // how long the winner is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    static int rounds;

    Dig sim;
    ClaimView view;
    ClaimHud hud;
    Brain brain;
    readonly Grip[] hands = { new Grip(), new Grip() };
    readonly float[] mine = new float[Grip.Size];
    bool open, joiner, met;
    float acc, scale = 1f, ending;
    int id, happened, hostTick;
    readonly List<Claim.Sim.Event> recent = new List<Claim.Sim.Event>();
    float[] packet;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        joiner = NetSession.Mode == NetSession.Role.Client;
        sim = new Dig(joiner ? 1 : Random.Range(1, 1000000));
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

        if (!joiner && sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(sim.Winner);
    }

    /// <summary>The clock waits while the winner is looked at.</summary>
    protected override void Tick() { if (sim.Over) TimeLeft += Time.deltaTime; }

    /// <summary>The joiner's own miner follows its own hands at once. What it throws and lets go of, the host decides.</summary>
    Stick Own()
    {
        if (!hands[Joined].Own) return sim.M[Joined].Held;
        Stick own = hands[Joined].Take(), told = sim.M[Joined].Held;
        own.Throw = told.Throw; own.Drop = told.Drop;
        return own;
    }

    /// <summary>Hands off, eyes where they were.</summary>
    static Stick Idle(Miner m) => new Stick { Yaw = m.Yaw, Pitch = m.Pitch };

    void Advance()
    {
        if (open && !(joiner && sim.Tick - hostTick >= Ahead))
        {
            if (joiner) sim.Step(sim.M[0].Held, Own());
            else
            {
                Stick a = hands[0].Take(), b = brain != null ? brain.Think(sim, 1) : hands[1].Take();
                bool live = IsPlaying && !sim.Over; // time may have run out with both still at it
                sim.Step(live ? a : Idle(sim.M[0]), live ? b : Idle(sim.M[1]));
            }
        }
        view.Tick(sim);
        if (!joiner)
            foreach (var e in sim.Events)
            {
                view.Happen(sim, e);
                if (e.Kind == Ev.Won) SlowMo.Play(0.3f, 1.1f);
                recent.Add(e);
                if (recent.Count > Kept) recent.RemoveAt(0);
                happened++;
            }
        sim.Events.Clear(); // the joiner hears of them from the host
    }

    void Show(float dt)
    {
        view.Draw(sim, hands, Mathf.Clamp01(acc / Frame), open, dt);
        hud.Tick(sim, view, dt);
    }

    protected override int DecideOnTimeout()
    {
        int a = sim.Ships[0].Score, b = sim.Ships[1].Score;
        if (a == b) { a = sim.Haul(0); b = sim.Haul(1); }
        return a == b ? -1 : a > b ? 0 : 1;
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
        if (packet == null) packet = new float[Header + sim.Size];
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
            packet[at + 1] = e.Who; packet[at + 2] = e.At.x; packet[at + 3] = e.At.y; packet[at + 4] = e.At.z; packet[at + 5] = e.N;
        }
        sim.Save(packet, Header);
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < Header + 4 || view == null) return;
        joiner = true;
        bool fresh = !met || id != (int)d[0]; // the first we hear of it
        int seed = Dig.SeedOf(d, Header);
        if (seed != sim.Field.Seed) { sim = new Dig(seed); fresh = true; } // the host has thrown the dice for where the rocks are
        int before = sim.Tick;
        Vector3 a = sim.M[0].Pos, b = sim.M[1].Pos;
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
            if (all - count + i >= happened) view.Happen(sim, new Claim.Sim.Event { Kind = (Ev)(int)d[at], Who = Mathf.Clamp((int)d[at + 1], 0, 1), At = new Vector3(d[at + 2], d[at + 3], d[at + 4]), N = (int)d[at + 5] });
        }
        happened = all;

        // Back to where this machine had already got to.
        int ahead = fresh || !open ? 0 : Mathf.Clamp(before - hostTick, 0, Ahead);
        for (int k = 0; k < ahead; k++) sim.Step(sim.M[0].Held, Own());
        sim.Events.Clear();
        if (!fresh && sim.Tick == before) view.Corrected(a - sim.M[0].Pos, b - sim.M[1].Pos); // it slides over, not jumps
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
