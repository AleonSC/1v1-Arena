using System.Collections.Generic;
using Neon;
using Neon.Sim;
using UnityEngine;

/// <summary>
/// Dodgeball in a glass box, at night, in suits of light: the balls come off every wall, and whoever is quick bends out of their way
/// or takes them out of the air. The rules are in Neon/Sim (numbers in Rules.cs), how it looks in Neon/NeonView.cs, and the suit
/// comes from Art/Neon. This fits it into the arena.
///
/// Online it works like Claim Jumpers: the host sends the state of the game, and the joiner plays on from it by itself until the
/// next one arrives, with its own hands on its own player. Who is hit and what is caught, only the host decides.
/// </summary>
public class Ricochet : Scenario
{
    public override string Title => "Ricochet";
    public override Briefing Briefing => new Briefing
    {
        View = "3D dodgeball",
        Goal = "Put out all " + Rules.Lights + " lights on their suit.",
        TimeUp = "Most lights left, or next hit wins",
        Rules = new[]
        {
            ("Throw", "Balls bounce off every wall. The line shows where yours goes."),
            ("Dodge", "Hold it standing still: your feet lock, and you bend where you push. Forwards jumps."),
            ("On the move", "Dodge while running to dive, slide or flip."),
            ("Catch", "Press dodge just before a ball gets to you. It costs them a light."),
            ("White balls", "Harmless. Run up to one to take it."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Aim", "[Mouse]", "[I] [J] [K] [L]", "[Right stick]"),
            new Briefing.Binding("Throw (hold for more)", "[Click] or [F]", "[Enter]", "[RT]"),
            new Briefing.Binding("Dodge and catch", "[Space] or [Right click]", "[Right Shift] or [O]", "[A] or [LT]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;

    const float Frame = Rules.Frame;
    const int Kept = 16, Each = 9, Header = 4 + Kept * Each; // events sent along each time, in case a snapshot gets lost
    const int Ahead = 5; // joiner: how many frames it may play on by itself
    const float Ending = 4.4f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    static int rounds;

    Game sim;
    NeonView view;
    NeonHud hud;
    Brain brain;
    readonly Hands[] hands = { new Hands(), new Hands() };
    readonly float[] mine = new float[Hands.Size], packet = new float[Header + Game.Size];
    bool open, joiner, met;
    float acc, scale = 1f, ending;
    int id, happened, hostTick;
    readonly List<Neon.Sim.Event> recent = new List<Neon.Sim.Event>();

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        joiner = NetSession.Mode == NetSession.Role.Client;
        sim = new Game(joiner ? 1 : Random.Range(1, 1000000)) { Judge = !joiner };
        view = new NeonView(transform);
        hud = new NeonHud();
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin(false);
        Show(0.02f);
    }

    /// <summary>Everybody to their places. arrived: they are already playing.</summary>
    void Begin(bool arrived)
    {
        view.Reset(sim, arrived);
        hud.Reset();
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
        if (open && Time.timeScale > 0f) for (int p = 0; p < 2; p++) if (hands[p].Own) Read(p);
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (!joiner && sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(sim.Winner);
    }

    void Read(int p)
    {
        // Where the rival is from here: hands without a mouse keep their aim on them
        Court.Angles(p, Vector3.Lerp(sim.Poses[1 - p].At[Stance.Hips], sim.Poses[1 - p].Heart, 0.6f) - sim.Muzzle(p), out float yaw, out float pitch);
        bool mouse = !Controls.OnPad(p) && (p == 0 || Controls.SoloMachine);
        hands[p].Read(Controls.Fps(p), new Vector2(yaw, pitch), mouse, sim.R[p].Winding, Mathf.Min(0.1f, Time.unscaledDeltaTime));
    }

    /// <summary>The clock waits while the end is looked at, and goes on into overtime.</summary>
    protected override void Tick() => TimeLeft = sim.Over ? TimeLeft + Time.deltaTime : Mathf.Max(sim.Left, 0.05f);

    /// <summary>The joiner's own player follows its own hands at once. When the ball leaves them, the host decides.</summary>
    Stick Own()
    {
        if (!hands[Joined].Own) return sim.R[Joined].Held;
        var own = hands[Joined].Take();
        own.Throw = sim.R[Joined].Held.Throw;
        return own;
    }

    /// <summary>Hands off, eyes where they were.</summary>
    static Stick Idle(Runner r) => new Stick { Yaw = r.Yaw, Pitch = r.Pitch };

    void Advance()
    {
        if (open && !(joiner && sim.Tick - hostTick >= Ahead))
        {
            if (joiner) sim.Step(sim.R[0].Held, Own());
            else
            {
                Stick a = hands[0].Take(), b = brain != null ? brain.Think(sim, 1) : hands[1].Take();
                bool live = IsPlaying && !sim.Over;
                sim.Step(live ? a : Idle(sim.R[0]), live ? b : Idle(sim.R[1]));
            }
        }
        view.Tick(sim);
        if (!joiner)
            foreach (var e in sim.Events)
            {
                view.Happen(sim, e);
                // Time holds its breath
                if (e.Kind == Ev.Coming) SlowMo.Play(0.28f, 0.45f);
                else if (e.Kind == Ev.Catch) SlowMo.Play(0.35f, 0.30f);
                else if (e.Kind == Ev.Hit && !sim.Over) SlowMo.Play(0.35f, 0.22f);
                else if (e.Kind == Ev.Won) SlowMo.Play(0.22f, 1.5f);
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

    /// <summary>The game ends by itself. Should its clock and the arena's ever disagree, it goes by the lights.</summary>
    protected override int DecideOnTimeout()
    {
        if (sim.Over) return sim.Winner;
        int a = sim.R[0].Lights, b = sim.R[1].Lights;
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
        if (joiner || sim == null || brain != null || data == null || data.Length != Hands.Size || (int)data[0] != id) return;
        if (open) hands[Joined].Hear(data);
    }

    public override float[] HudData()
    {
        if (NetSession.Mode != NetSession.Role.Host || sim == null) return null;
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
            packet[at + 1] = e.Who; packet[at + 2] = e.N;
            packet[at + 3] = e.At.x; packet[at + 4] = e.At.y; packet[at + 5] = e.At.z;
            packet[at + 6] = e.Way.x; packet[at + 7] = e.Way.y; packet[at + 8] = e.Way.z;
        }
        sim.Save(packet, Header);
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < Header + Game.Size || view == null) return;
        joiner = true;
        sim.Judge = false;
        bool fresh = !met || id != (int)d[0]; // the first we hear of it
        int before = sim.Tick;
        Vector3 a = sim.R[0].Root, b = sim.R[1].Root;
        if (!sim.Load(d, Header)) return;
        met = true;
        open = d[1] != 0f;
        scale = d[2];
        hostTick = sim.Tick;
        if (fresh) { id = (int)d[0]; happened = (int)d[3]; Begin(sim.Tick > 120); }

        // What happened since the last one, oldest first.
        int all = (int)d[3], count = 0;
        while (count < Kept && d[4 + count * Each] >= 0f) count++;
        for (int i = 0; i < count; i++)
        {
            int at = 4 + i * Each;
            if (all - count + i < happened) continue;
            var e = new Neon.Sim.Event { Kind = (Ev)(int)d[at], Who = Mathf.Clamp((int)d[at + 1], 0, 1), N = (int)d[at + 2], At = new Vector3(d[at + 3], d[at + 4], d[at + 5]), Way = new Vector3(d[at + 6], d[at + 7], d[at + 8]) };
            view.Happen(sim, e);
        }
        happened = all;

        // Back to where this machine had already got to.
        int ahead = fresh || !open ? 0 : Mathf.Clamp(before - hostTick, 0, Ahead);
        for (int k = 0; k < ahead; k++) sim.Step(sim.R[0].Held, Own());
        sim.Events.Clear();
        if (!fresh && sim.Tick == before) view.Corrected(a - sim.R[0].Root, b - sim.R[1].Root); // it slides over, not jumps
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
