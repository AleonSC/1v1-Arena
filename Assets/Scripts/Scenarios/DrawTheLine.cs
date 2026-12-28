using System.Collections.Generic;
using Doodle;
using Doodle.Sim;
using UnityEngine;

/// <summary>
/// One sheet of paper and two players who both look at it. One of them runs across it, to the folded corner and on to the next sheet, and the other
/// has the pencil and draws things in the way: walls, holes and tangles. Then they swap. The rules are in Doodle/Sim (numbers in Rules.cs), and what
/// it looks like in Doodle/DoodleArt.cs.
///
/// Online it works like Kick the Can: the host sends the state of the game, and the joiner plays on from it by itself until the next one arrives, with
/// its own hands. What happened, only the host says.
/// </summary>
public class DrawTheLine : Scenario
{
    public override string Title => "Draw the Line";
    public override Briefing Briefing => new Briefing
    {
        View = "Shared sheet of paper",
        Goal = "Run to the folded corner of more sheets than they do.",
        TimeUp = "You swap. Most sheets wins",
        Rules = new[]
        {
            ("Runner", "Get to the corner, and there's a new sheet. Touch the pencil while it draws and it snaps."),
            ("Eraser", "Rubs pencil out, until it's worn down. Print stays."),
            ("Line", "A wall. The longer it is, the harder to rub out."),
            ("Loop", "A hole. Fall in and you're back at the start."),
            ("Scribble", "A tangle. It slows you down."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Run", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Rub out (hold)", "[Space]", "[Enter] or [Right Shift]", "[A]"),
            new Briefing.Binding("Move pencil", "[Mouse] or [W] [A] [S] [D]", "[Mouse] or [Arrows]", "[Left stick]"),
            new Briefing.Binding("Draw (hold)", "[Click] or [Space]", "[Click] or [Enter]", "[A]"),
        },
    };
    public override float TimeLimit => Rules.Turn;
    public override bool BuiltByJoiner => true;

    const float Frame = Rules.Frame;
    const int Kept = 16, Each = 3, Header = 4 + Kept * Each; // events sent along each time, in case a snapshot gets lost
    const int Ahead = 5; // joiner: how many frames it may play on by itself
    const float Ending = 1.6f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    static int rounds;

    Game sim;
    DoodleView view;
    DoodleHud hud;
    DoodleAudio sound;
    Brain brain;
    readonly Hands[] hands = { new Hands(), new Hands() };
    readonly bool[] own = new bool[2];
    readonly float[] mine = new float[Hands.Size], packet = new float[Header + Game.Size];
    bool open, joiner, met;
    float acc, scale = 1f, ending = -1f;
    int id, happened, hostTick;
    readonly List<Doodle.Sim.Event> recent = new List<Doodle.Sim.Event>();

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        joiner = NetSession.Mode == NetSession.Role.Client;
        view = new DoodleView(transform);
        hud = new DoodleHud();
        sound = new DoodleAudio(gameObject);
        int seed = Random.Range(1, 1000000);
        if (Bot.Active) brain = new Brain(Bot.Skill, seed + 1);
        SetUp(new Game(seed));
        Show(0.02f);
    }

    void SetUp(Game game)
    {
        sim = game;
        view.Art.Reset(sim);
        ending = -1f;
        for (int p = 0; p < 2; p++)
        {
            hands[p].Reset();
            hands[p].Own = own[p] = !NetSession.Watching && (joiner ? p == Joined : p == 0 || brain == null && NetSession.Mode == NetSession.Role.Offline);
        }
    }

    void OnDestroy() => view?.Free();

    public override void StartRound()
    {
        base.StartRound();
        open = true;
    }

    protected override void Update()
    {
        if (sim == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime) * (joiner ? scale : 1f);
        if (open && Time.timeScale > 0f && !sim.Over) for (int p = 0; p < 2; p++) if (own[p]) hands[p].Read(sim, p, view.ToSheet, dt);
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (!joiner && sim.Over && IsPlaying && ending >= Ending) DeclareWinner(sim.Winner);
    }

    /// <summary>Each turn has the whole clock. It waits between the two (just far enough down that nobody reads GO! before they do), and at the end.</summary>
    protected override void Tick() => TimeLeft = sim.Over ? TimeLeft + Time.deltaTime : sim.Now == Stage.Swap ? Rules.Turn - 0.85f : Mathf.Max(sim.Left, 0.05f);

    Stick Joiners => own[Joined] ? hands[Joined].Now : sim.Hands[Joined];

    void Advance()
    {
        if (!open || joiner && sim.Tick - hostTick >= Ahead) return;
        view.Art.Before(sim);
        if (joiner) sim.Step(sim.Hands[0], Joiners);
        else
        {
            Stick a = hands[0].Now, b = brain != null ? brain.Think(sim, 1) : hands[1].Now;
            if (IsPlaying) sim.Step(a, b);
        }
        // The joiner hears of everything from the host
        if (!joiner)
            foreach (var e in sim.Events)
            {
                Happen(e);
                recent.Add(e);
                if (recent.Count > Kept) recent.RemoveAt(0);
                happened++;
            }
        sim.Events.Clear();
    }

    /// <summary>For the eyes and ears of whoever sits here.</summary>
    void Happen(Doodle.Sim.Event e)
    {
        view.Art.Hear(sim, e);
        sound.Hear(e);
    }

    protected override int DecideOnTimeout() => sim.Winner;

    // ---------------------------------------------------------------- what's on the screen

    void Show(float dt)
    {
        view.Art.Blend = open ? Mathf.Clamp01(acc / Frame) : 1f;
        view.Art.Advance(dt);
        hud.Advance(sim, dt);
        if (sim.Over) ending = Mathf.Max(0f, ending) + Time.deltaTime;
        view.Draw(sim);
        sound.Update(sim, open, dt);
    }

    public override void DrawHud(float[] data)
    {
        if (sim == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, own, open);
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData()
    {
        if (!joiner || !own[Joined]) return null;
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
            packet[at + 1] = e.At.x; packet[at + 2] = e.At.y;
        }
        sim.Save(packet, Header);
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < Header + Game.Size || sim == null) return;
        joiner = true;
        bool fresh = !met || id != (int)d[0]; // the first we hear of it
        int before = sim.Tick;
        Vector2 pos = sim.Pos, pen = sim.Pen;
        var game = fresh ? new Game(Game.SeedOf(d, Header)) : sim;
        if (!game.Load(d, Header)) return;
        met = true;
        open = d[1] == 1f;
        scale = d[2];
        hostTick = game.Tick;
        if (fresh) { id = (int)d[0]; happened = (int)d[3]; SetUp(game); }

        // What happened since the last one, oldest first.
        int all = (int)d[3], count = 0;
        while (count < Kept && d[4 + count * Each] >= 0f) count++;
        for (int i = 0; i < count; i++)
        {
            int at = 4 + i * Each;
            if (all - count + i < happened) continue;
            Happen(new Doodle.Sim.Event { Kind = (Ev)(int)d[at], At = new Vector2(d[at + 1], d[at + 2]) });
        }
        happened = all;

        // Back to where this machine had already got to.
        int ahead = fresh || !open ? 0 : Mathf.Clamp(before - hostTick, 0, Ahead);
        for (int k = 0; k < ahead; k++) { view.Art.Before(sim); sim.Step(sim.Hands[0], Joiners); }
        sim.Events.Clear();
        if (!fresh && sim.Tick == before) view.Art.Corrected(pos - sim.Pos, pen - sim.Pen);
    }
}
