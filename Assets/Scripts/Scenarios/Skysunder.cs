using System.Collections.Generic;
using Sunder;
using Sunder.Sim;
using UnityEngine;
using InputQueue = Fighting.InputQueue;

/// <summary>
/// A duel in the air over a drowned valley: two rivals, five forms each, bought in the middle of the fight. The rules are in
/// Sunder/Sim (numbers in Rules.cs), how it looks in Sunder/SunderView.cs, and the models come from Art/Sunder. This fits it
/// into the arena.
///
/// Online it works like Saber Duel, without the Mirror: the host sends the state of the fight, and the joiner plays on from
/// it by itself until the next one arrives.
/// </summary>
public class Skysunder : Scenario
{
    public override string Title => "Skysunder";
    public override Briefing Briefing => new Briefing
    {
        View = "3D arena fighter",
        Goal = "Beat your rival out of the sky.",
        TimeUp = "Most health wins",
        Rules = new[]
        {
            ("Transform", "Fighting and charging fill the gold bar. When it's full, go up a form: five, each stronger. Or spend it on your finale."),
            ("Combo", "Tap Melee a few times, then Ki Blast to send them flying. Holding Melee does it too, and breaks a guard."),
            ("Follow up", "They're flying? Ki Blast appears in their way, Perception slams them down, Dash flies after them."),
            ("Guard", "Raised at the last moment it puts you behind them. So does pressing it just as a chaser appears."),
            ("Perception", "Turns blows, bolts and beams aside while your energy lasts. A full Smash goes through it."),
            ("Beams", "When two meet, hammer your attack buttons."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Fly", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Up / down", "[Space] / [Ctrl]", "[Enter] / [Quote]", "[LB] / [LT]"),
            new Briefing.Binding("Melee (hold: Smash)", "[Click]", "[Comma]", "[X]"),
            new Briefing.Binding("Ki Blast (hold: heavy)", "[Right click]", "[Period]", "[Y]"),
            new Briefing.Binding("Perception", "Hold [Q]", "Hold [/]", "Hold [B]"),
            new Briefing.Binding("Guard", "Hold [E]", "Hold [Right Ctrl]", "Hold [RB]"),
            new Briefing.Binding("Dash", "[F]", "[Right Shift]", "[A]"),
            new Briefing.Binding("Charge", "Hold [Shift]", "Hold [Semicolon]", "Hold [RT]"),
            new Briefing.Binding("Dragon Dash", "[Shift] + [F]", "[Semicolon] + [Right Shift]", "[RT] + [A]"),
            new Briefing.Binding("Beam", "[Shift] + [Right click]", "[Semicolon] + [Period]", "[RT] + [Y]"),
            new Briefing.Binding("Finale", "[Shift] + [Q]", "[Semicolon] + [/]", "[RT] + [B]"),
            new Briefing.Binding("Transform", "[Z]", "[O]", "[D-pad up]"),
            new Briefing.Binding("Revenge, when hit", "[R]", "[P]", "[Right stick]"),
        },
    };
    public override float TimeLimit => 180f;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;

    const float Frame = Rules.Frame;
    const int Kept = 12, Each = 5, Header = 4 + Kept * Each; // events sent along each time, in case a snapshot gets lost
    const int Ahead = 5; // joiner: how many frames it may play on by itself

    static int rounds;

    Duel sim;
    SunderView view;
    SunderHud hud;
    SunderMusic music;
    Brain brain;
    readonly InputQueue[] input = { new InputQueue(), new InputQueue() };
    bool open, joiner, met;
    float acc, scale = 1f;
    int id, happened, hostTick;
    readonly List<Sunder.Sim.Event> recent = new List<Sunder.Sim.Event>();
    readonly float[] packet = new float[Header + Duel.Size];

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        sim = new Duel();
        view = new SunderView(transform);
        view.Reset();
        hud = new SunderHud();
        music = new SunderMusic(view.Eye(0).gameObject);
        joiner = NetSession.Mode == NetSession.Role.Client;
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        view.Tick(sim);
        Show(1f);
    }

    void OnDestroy()
    {
        view?.Destroy();
        Controls.Flying = false;
    }

    public override void StartRound()
    {
        base.StartRound();
        for (int p = 0; p < 2; p++) input[p].Reset(p);
        open = true;
    }

    protected override void Update()
    {
        if (view == null) return;
        Controls.Flying = true; // every frame: the round before this one switches them off as it goes
        if (!joiner && open) for (int p = 0; p < 2; p++) input[p].Read(p);
        for (int p = 0; p < 2; p++) if (Controls.FightQuiet(p)) hud.Quiet[p] = !hud.Quiet[p];
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime) * (joiner ? scale : 1f);
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);
    }

    /// <summary>The clock waits while someone has the stage.</summary>
    protected override void Tick() { if (sim.Star >= 0) TimeLeft += Time.deltaTime; }

    void Advance()
    {
        if (open && !(joiner && sim.Tick - hostTick >= Ahead))
        {
            if (joiner) sim.Step(sim.P[0].Held, sim.P[1].Held);
            else
            {
                int a = input[0].Take(), b = brain != null ? brain.Think(sim, 1) : input[1].Take();
                bool live = IsPlaying; // time may have run out with both still standing
                for (int p = 0; p < 2; p++) sim.P[p].Stick = live ? Controls.FightStick(p) : Vector2.zero;
                sim.Step(live ? a : 0, live ? b : 0);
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
        if (sim.Over && !joiner) DeclareWinner(sim.Winner);
    }

    void Show(float dt)
    {
        view.Draw(sim, Mathf.Clamp01(acc / Frame), dt);
        hud.Tick(sim, dt);
        music.Draw(Mathf.Clamp01((sim.P[0].Form + sim.P[1].Form) / 5f), !open || sim.Over, dt);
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
        for (int i = 0; i < Kept; i++)
        {
            bool on = i < recent.Count;
            var e = on ? recent[i] : default;
            int at = 4 + i * Each;
            packet[at] = on ? (float)e.Kind : -1f;
            packet[at + 1] = e.Who; packet[at + 2] = e.At.x; packet[at + 3] = e.At.y; packet[at + 4] = e.At.z;
        }
        sim.Save(packet, Header);
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < packet.Length || view == null) return;
        joiner = true;
        bool fresh = !met || id != (int)d[0]; // the first we hear of it
        met = true;
        if (fresh) { id = (int)d[0]; happened = (int)d[3]; view.Reset(); hud.Reset(); }
        open = d[1] != 0f;
        scale = d[2];
        int before = sim.Tick;
        sim.Load(d, Header);
        hostTick = sim.Tick;

        // What happened since the last one, oldest first.
        int all = (int)d[3], count = 0;
        while (count < Kept && d[4 + count * Each] >= 0f) count++;
        for (int i = 0; i < count; i++)
        {
            int at = 4 + i * Each;
            if (all - count + i >= happened) view.Happen(sim, new Sunder.Sim.Event { Kind = (Ev)(int)d[at], Who = (int)d[at + 1], At = new Vector3(d[at + 2], d[at + 3], d[at + 4]) }, false);
        }
        happened = all;

        // Back to where this machine had already got to.
        for (int ahead = Mathf.Clamp(before - hostTick, 0, Ahead); ahead > 0 && open && !fresh; ahead--) sim.Step(sim.P[0].Held, sim.P[1].Held);
        sim.Events.Clear();
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
