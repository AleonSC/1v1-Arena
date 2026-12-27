using System.Collections.Generic;
using Foam;
using Foam.Sim;
using UnityEngine;

/// <summary>
/// A toy commercial from 1994: two kids in a backyard and one foam blaster. Ten darts as fast as you can click, then it's the other
/// one's turn, five times over, and whoever has hit more has won. In front of it you lean, duck and dive. The rules are in Foam/Sim
/// (numbers in Rules.cs), how it looks in Foam/FoamView.cs, and the yard comes from Art/Foam. This fits it into the arena.
///
/// Online it works like Ricochet: the host sends the state of the game, and the joiner plays on from it by itself until the next one
/// arrives, with its own hands on its own player. When a dart leaves and whom it hits, only the host decides.
/// </summary>
public class SoldSeparately : Scenario
{
    public override string Title => "Sold Separately";
    public override Briefing Briefing => new Briefing
    {
        View = "3D dart blaster duel",
        Goal = "Hit them with more darts than they hit you with.",
        Rules = new[]
        {
            ("Take turns", Rules.Darts + " darts, then the blaster goes over. " + Rules.Turns + " turns each."),
            ("Shoot", "One dart a click: click over and over. A burst goes wide."),
            ("Lean", "Hold it: your feet stay put and you lean where you push."),
            ("Dodge", "Tap it and push: a dive, a slide or a flip. On its own it's a jump."),
            ("Duck", "Under what's coming. It works while you lean or run, too."),
            ("Watch the blaster", "The mark on you shows where it points. It goes red as they shoot."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move and lean", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Aim", "[Mouse]", "[I] [J] [K] [L]", "[Right stick]"),
            new Briefing.Binding("Shoot", "[Click] or [F]", "[Enter]", "[RT]"),
            new Briefing.Binding("Dodge", "[Space]", "[Right Shift]", "[A]"),
            new Briefing.Binding("Lean", "[Right click] or [E]", "[O]", "[LT]"),
            new Briefing.Binding("Duck", "[C] or [Left Ctrl]", "[H]", "[B]"),
        },
    };
    public override bool Endless => true; // it lasts as long as ten turns do
    public override bool ShowsClock => false; // each turn has one of its own: see FoamHud
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    public override float ShadowDistance => 26f;

    const float Frame = Rules.Frame;
    const int Kept = 20, Each = 9, Header = 4 + Kept * Each; // events sent along each time, in case a snapshot gets lost
    const int Ahead = 5; // joiner: how many frames it may play on by itself
    const float Ending = 4.6f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    static int rounds;

    Game sim;
    FoamView view;
    FoamHud hud;
    Brain brain;
    readonly Hands[] hands = { new Hands(), new Hands() };
    readonly float[] mine = new float[Hands.Size], packet = new float[Header + Game.Size];
    bool open, joiner, met;
    float acc, scale = 1f, ending;
    int id, happened, hostTick;
    readonly List<Foam.Sim.Event> recent = new List<Foam.Sim.Event>();

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        joiner = NetSession.Mode == NetSession.Role.Client;
        sim = new Game(joiner ? 1 : Random.Range(1, 1000000)) { Judge = !joiner };
        view = new FoamView(transform);
        hud = new FoamHud();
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
        bool mouse = !Controls.OnPad(p) && (p == 0 || Controls.SoloMachine), armed = sim.Shooter == p && !sim.Over && (sim.Phase != Phase.Hand || sim.Wait < 1.2f);
        hands[p].Read(Controls.Fps(p), sim.Toward(p, sim.Heart(1 - p)), mouse, armed, Mathf.Min(0.1f, Time.unscaledDeltaTime));
    }

    /// <summary>The joiner's own player follows its own hands at once. When a dart leaves, the host decides.</summary>
    Stick Own()
    {
        if (!hands[Joined].Own) return sim.R[Joined].Held;
        var own = hands[Joined].Take();
        own.Fire = sim.R[Joined].Held.Fire;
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
                else if (e.Kind == Ev.Hit && sim.Drum == 0) SlowMo.Play(0.3f, 0.35f);
                else if (e.Kind == Ev.Won) SlowMo.Play(0.22f, 1.2f);
                recent.Add(e);
                if (recent.Count > Kept) recent.RemoveAt(0);
                happened++;
            }
        sim.Events.Clear(); // the joiner hears of them from the host
    }

    void Show(float dt)
    {
        view.Draw(sim, hands, Mathf.Clamp01(acc / Frame), open, dt);
        hud.Tick(sim);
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
            var e = new Foam.Sim.Event { Kind = (Ev)(int)d[at], Who = Mathf.Clamp((int)d[at + 1], 0, 1), N = (int)d[at + 2], At = new Vector3(d[at + 3], d[at + 4], d[at + 5]), Way = new Vector3(d[at + 6], d[at + 7], d[at + 8]) };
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
