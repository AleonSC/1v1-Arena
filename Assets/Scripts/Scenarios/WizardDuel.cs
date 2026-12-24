using System.Collections.Generic;
using UnityEngine;
using Wizardry;

/// <summary>
/// Two wizards, eight spells and a dark hall that the spells light up. The rules are in Wizard/WizardSim.cs, what a spell
/// costs in Spells.cs, how it all looks in WizardView.cs and Caster.cs, and the models in Art/Wizard. This fits it into
/// the arena.
///
/// Online it doesn't use the Mirror: both machines draw their own. The host sends the state of the duel, and the joiner
/// plays on from it by itself until the next one arrives.
/// </summary>
public class WizardDuel : Scenario
{
    public override string Title => "Wizard Duel";
    public override Briefing Briefing => new Briefing
    {
        View = "Over the shoulder",
        Goal = "Beat the other wizard with your spells.",
        TimeUp = "Most health wins",
        Rules = new[]
        {
            ("Cooldowns", "A spell needs a while before you can cast it again. Sparks are always ready: hold the button."),
            ("Barrier", "Stops what comes from ahead. Raise it just before a spell lands, and the spell flies back."),
            ("Freeze", "Ice holds your rival, and the next hit hurts more. Frozen yourself? Hammer any spell."),
            ("Levitation", "Draws a circle where you aim. Whoever steps into it floats, you too, and can't dodge."),
            ("Vortex", "Drags your rival in and swallows spells, then bursts. Your fireball sets it off early."),
            ("Lightning", "Slow to cast, but nothing outruns it. Cast it both at once and the wands lock: hammer spark."),
        },
        Controls = new[]
        {
            Briefing.Look, Briefing.Move,
            new Briefing.Binding("Spark, Fireball", "[Click] [Right click]", "[Enter] [O]", "[RT] [LT]"),
            new Briefing.Binding("Barrier, Freeze", "[Q] [E]", "[H] [U]", "[LB] [RB]"),
            new Briefing.Binding("Lightning, Levitate", "[R] [F]", "[P] [Y]", "[X] [Y]"),
            new Briefing.Binding("Vortex, Blink", "[C] [Space]", "[N] [Right Shift]", "[B] [A]"),
        },
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const float Frame = 1f / 60f;
    const int Kept = 14, One = 9, Header = 6 + Kept * One; // events sent along each time, in case a snapshot gets lost
    const int Ahead = 5; // joiner: how many frames it may play on by itself

    static int rounds;

    Sim sim;
    View view;
    Hud hud;
    Wizardry.Bot bot;
    readonly Pad[] pads = new Pad[2];
    readonly Vector2[] look = new Vector2[2];
    bool open, joiner, met;
    float acc, scale = 1f;
    int id, happened, hostTick;
    Vector2 behind; // joiner: what the host had read of the mouse, but not used yet
    readonly List<Wizardry.Event> recent = new List<Wizardry.Event>();
    readonly float[] packet = new float[Header + Sim.Size];

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        sim = new Sim();
        joiner = NetSession.Mode == NetSession.Role.Client;
        view = new View(transform);
        view.Reset();
        hud = new Hud(view);
        hud.Reset(sim);
        if (global::Bot.Active) bot = new Wizardry.Bot(global::Bot.Skill, Random.Range(1, 1000000));
        view.Tick(sim);
        view.Draw(sim, 1f, 0f, look);
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound()
    {
        base.StartRound();
        for (int p = 0; p < 2; p++) { pads[p] = default; sim.P[p].Held = Controls.Fps(p).Spells; } // what's down already doesn't count as pressed
        open = true;
    }

    protected override void Update()
    {
        if (view == null) return;
        if (!joiner && open)
            for (int p = 0; p < 2; p++)
            {
                var f = Controls.Fps(p);
                pads[p].Move = f.Move; pads[p].Held = f.Spells;
                pads[p].Look += f.Look; pads[p].Taps |= f.Cast; // whatever was tapped or turned since the last step still counts
            }
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime) * (joiner ? scale : 1f);
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;

        for (int p = 0; p < 2; p++) look[p] = joiner || (bot != null && p == 1) ? Vector2.zero : pads[p].Look;
        if (joiner && NetSession.Instance != null) look[1] = NetSession.Instance.LookOffset + behind;
        view.Draw(sim, Mathf.Clamp01(acc / Frame), dt, look);
        hud.Tick(sim, dt);
    }

    void Advance()
    {
        if (open && !(joiner && sim.Tick - hostTick >= Ahead))
        {
            if (joiner) sim.Step(Same(0), Same(1));
            else
            {
                if (bot != null) pads[1] = bot.Think(sim, 1);
                bool live = IsPlaying; // time may have run out with both still standing
                sim.Step(live ? pads[0] : default, live ? pads[1] : default);
                for (int p = 0; p < 2; p++) { pads[p].Look = Vector2.zero; pads[p].Taps = 0; }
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
        if (sim.Over && !joiner && !HasResult) { SlowMo.Play(0.3f, 0.8f); DeclareWinner(sim.Winner); }
    }

    /// <summary>Somebody going on as they are, for as long as the host is silent.</summary>
    Pad Same(int p)
    {
        var m = sim.P[p];
        var f = Sight.Flat(m.Yaw);
        var go = m.Vel / (Rules.Speed * (m.Casting >= 0 ? SpellBook.Of((Spell)m.Casting).Pace : 1f));
        return new Pad { Move = new Vector2(go.x * f.y - go.y * f.x, Vector2.Dot(go, f)), Held = m.Held };
    }

    protected override int DecideOnTimeout()
    {
        float a = sim.P[0].Hp, b = sim.P[1].Hp;
        return Mathf.Abs(a - b) < 0.01f ? -1 : a > b ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] HudData()
    {
        if (NetSession.Mode != NetSession.Role.Host || sim == null) return null;
        packet[0] = id;
        packet[1] = open ? 1f : 0f;
        packet[2] = Time.timeScale;
        packet[3] = happened;
        packet[4] = pads[1].Look.x;
        packet[5] = pads[1].Look.y;
        for (int i = 0; i < Kept; i++)
        {
            int at = 6 + i * One;
            if (i >= recent.Count) { packet[at] = -1f; continue; }
            var e = recent[i];
            packet[at] = (float)e.Kind; packet[at + 1] = e.Who; packet[at + 2] = (float)e.What;
            packet[at + 3] = e.At.x; packet[at + 4] = e.At.y; packet[at + 5] = e.At.z;
            packet[at + 6] = e.To.x; packet[at + 7] = e.To.y; packet[at + 8] = e.To.z;
        }
        sim.Save(packet, Header);
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < packet.Length || view == null) return;
        joiner = true;
        bool fresh = !met || id != (int)d[0]; // this copy lives on when the same game is played twice in a row
        met = true;
        if (fresh)
        {
            id = (int)d[0];
            happened = (int)d[3];
            view.Reset();
        }
        open = d[1] != 0f;
        scale = d[2];
        behind = new Vector2(d[4], d[5]);
        int before = sim.Tick;
        sim.Load(d, Header);
        hostTick = sim.Tick;
        if (fresh) hud.Reset(sim);

        // What happened since the last one, oldest first.
        int all = (int)d[3], count = 0;
        while (count < Kept && d[6 + count * One] >= 0f) count++;
        for (int i = 0; i < count; i++)
        {
            int at = 6 + i * One;
            if (all - count + i >= happened)
                view.Happen(sim, new Wizardry.Event
                {
                    Kind = (Ev)(int)d[at], Who = (int)d[at + 1], What = (Spell)(int)d[at + 2],
                    At = new Vector3(d[at + 3], d[at + 4], d[at + 5]), To = new Vector3(d[at + 6], d[at + 7], d[at + 8]),
                }, false);
        }
        happened = all;

        // Back to where this machine had already got to.
        for (int ahead = Mathf.Clamp(before - hostTick, 0, Ahead); ahead > 0 && open && !fresh; ahead--) sim.Step(Same(0), Same(1));
        sim.Events.Clear();
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, open);
    }
}
