using System.Collections.Generic;
using Bmx;
using Bmx.Sim;
using UnityEngine;
using Tape = Hockey.Sim.Tape;

/// <summary>
/// Two BMX bikes in a park with a wall all the way round it: jumps, spins, flips and grinds for points. The rules are in Bmx/Sim (numbers in
/// Rules.cs, the park in Park.cs), how it looks in Bmx/BmxView.cs. This fits it into the arena.
///
/// Online the host sends the state of the game, and the joiner rides on from it by itself until the next one arrives. It's always ahead of
/// that by what its own hands have done and the host hasn't heard of yet, so its bike answers at once. What counts, the host decides.
/// </summary>
public class BigAir : Scenario
{
    public override string Title => "Big Air";
    public override Briefing Briefing => new Briefing
    {
        View = "3D BMX stunts",
        Goal = "Score more than your rival in two minutes of tricks.",
        TimeUp = "Most points wins",
        Rules = new[]
        {
            ("Combos", "Different tricks multiply. It's only yours once you've landed and ridden on for a moment."),
            ("Land it", "Let go and the bike levels out by itself. Still mid-trick at the ground: you fall and lose the combo."),
            ("Mix it up", "The same trick again is worth less and less."),
            ("Gold spot", "Tricks off whatever is lit up in gold count double."),
            ("Ram them", "Ride into your rival, faster than they are, and half of their open combo is yours."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Steer, in the air: spin", "[A] [D]", "[Left] [Right]", "[Left stick]"),
            new Briefing.Binding("Sprint, in the air: frontflip", "[W]", "[Up]", "[Left stick] up"),
            new Briefing.Binding("Brake, in the air: backflip", "[S]", "[Down]", "[Left stick] down"),
            new Briefing.Binding("Pedal harder", "Hold [Left Shift]", "Hold [Period]", "Hold [RT]"),
            new Briefing.Binding("Bunny hop", "[E]", "[Slash]", "[RB]"),
            new Briefing.Binding("Crouch, let go to jump", "Hold [Space]", "Hold [Right Shift]", "Hold [A]"),
            new Briefing.Binding("Barspin", "[F]", "[J]", "[X]"),
            new Briefing.Binding("Tailwhip", "[G]", "[K]", "[Y]"),
            new Briefing.Binding("Superman", "Hold [H]", "Hold [L]", "Hold [B]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const int Kept = 14, Each = 10, Header = 6; // events sent along each time, in case a snapshot gets lost
    const int Ahead = 24; // joiner: how many steps it may ride on by itself
    const float Ending = 2.8f; // how long the end is looked at
    /// <summary>Which of the two sits at the joiner's machine.</summary>
    const int Joined = 1;

    static int rounds;

    Game game;
    BmxView view;
    BmxHud hud;
    BmxAudio sound;
    Brain brain;
    readonly Hands[] hands = { new Hands(), new Hands() };
    bool open, soon, joiner, met;
    float acc, scale = 1f, ending;
    int id, happened, hostTick;
    readonly List<Moment> recent = new List<Moment>();
    readonly float[] packet = new float[Header + Kept * Each + Game.Size], mine = new float[Hands.Size];
    readonly Stick[] unheard = new Stick[Hands.Kept];
    readonly Tape tape = new Tape(null);

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        joiner = NetSession.Mode == NetSession.Role.Client;
        game = new Game(joiner ? 0 : Random.Range(0, 100000));
        view = new BmxView(transform);
        view.Reset(game);
        hud = new BmxHud();
        sound = new BmxAudio(view.Eye(0).gameObject);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Show(0.02f);
    }

    public override void StartRound()
    {
        base.StartRound();
        foreach (var h in hands) h.Reset();
        open = true;
    }

    /// <summary>Whether player p's hands are at this machine. Nobody who only watches rides anything.</summary>
    bool Here(int p) => !NetSession.Watching && (joiner ? p == Joined : p == 0 || brain == null && NetSession.Mode == NetSession.Role.Offline);

    protected override void Update()
    {
        if (view == null) return;
        base.Update();
        if (!joiner) soon = CountingDown || open;

        float dt = Mathf.Min(0.1f, Time.deltaTime) * (joiner ? scale : 1f);
        if (open && Time.timeScale > 0f) for (int p = 0; p < 2; p++) if (Here(p)) Read(p);
        if (Mathf.Abs(dt - Rules.Dt) < 0.0012f) dt = Rules.Dt; // lock to 60 Hz displays: no dropped or doubled steps
        acc += dt;
        int n = 0;
        while (acc >= Rules.Dt - 0.00001f && n++ < 6) { acc -= Rules.Dt; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (!joiner && game.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(game.Winner);
    }

    void OnDestroy() => view?.Free();

    void Read(int p)
    {
        var b = Controls.LocalBike(Controls.SoloMachine ? -1 : p);
        hands[p].Read(b.Move, (b.Jump ? Stick.Jump : 0) | (b.Bars ? Stick.Bars : 0) | (b.Whip ? Stick.Whip : 0) | (b.Super ? Stick.Super : 0) | (b.Pedal ? Stick.Pedal : 0) | (b.Hop ? Stick.Hop : 0));
    }

    /// <summary>The game keeps its own clock, and waits for whoever is still in the air at the end of it.</summary>
    protected override void Tick() => TimeLeft = game.Over ? TimeLeft + Time.deltaTime : Mathf.Max(game.Left, 0.05f);

    void Advance()
    {
        if (open && !(joiner && game.Tick - hostTick >= Ahead))
        {
            view.Before(game);
            if (joiner) game.Step(game.R[0].Held, Here(Joined) ? hands[Joined].Take() : game.R[Joined].Held);
            else
            {
                Stick a = hands[0].Take(), b = brain != null ? brain.Think(game, 1) : hands[1].Take();
                game.Step(a, b);
            }
        }
        if (!joiner)
            foreach (var m in game.Events)
            {
                Happen(m);
                recent.Add(m);
                if (recent.Count > Kept) recent.RemoveAt(0);
                happened++;
            }
        game.Events.Clear(); // the joiner hears of them from the host
    }

    void Happen(in Moment m) { view.Happen(game, m); hud.Happen(game, m); sound.Happen(game, m); }

    void Show(float dt)
    {
        int stage = open ? 2 : soon ? 1 : 0;
        view.Draw(game, open ? Mathf.Clamp01(acc / Rules.Dt) : 1f, stage, dt);
        hud.Update(game, dt);
        sound.Update(game, stage, dt);
    }

    protected override int DecideOnTimeout() => game.Over ? game.Winner : game.Leader;

    // ---------------------------------------------------------------- online

    public override float[] JoinerData()
    {
        if (!joiner || !Here(Joined)) return null;
        hands[Joined].Write(mine, id);
        return mine;
    }

    public override void JoinerSent(float[] data)
    {
        if (joiner || game == null || brain != null || data == null || data.Length != Hands.Size || (int)data[0] != id) return;
        if (open) hands[Joined].Hear(data);
    }

    public override float[] HudData()
    {
        if (NetSession.Mode != NetSession.Role.Host || game == null) return null;
        packet[0] = id;
        packet[1] = (open ? 1f : 0f) + (soon ? 2f : 0f);
        packet[2] = Time.timeScale;
        packet[3] = happened;
        packet[4] = recent.Count;
        packet[5] = hands[Joined].Reached;
        for (int i = 0; i < recent.Count; i++)
        {
            var m = recent[i];
            int at = Header + i * Each;
            packet[at] = (float)m.What; packet[at + 1] = m.Who; packet[at + 2] = m.Much; packet[at + 3] = (float)m.Kind; packet[at + 4] = m.At.x; packet[at + 5] = m.At.y; packet[at + 6] = m.At.z;
            packet[at + 7] = m.Gold ? 1f : 0f; packet[at + 8] = m.Turns; packet[at + 9] = m.Flips;
        }
        tape.Data = packet;
        game.Sync(tape.Start(true, Header + Kept * Each));
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < packet.Length || view == null) return;
        joiner = true;
        bool fresh = !met || id != (int)d[0]; // this copy lives on when the same game is played twice in a row
        met = true;
        if (fresh) { id = (int)d[0]; happened = (int)d[3]; hands[Joined].Reset(); }
        open = ((int)d[1] & 1) != 0;
        soon = ((int)d[1] & 2) != 0;
        scale = d[2];
        Vector3 a = game.R[0].Pos, b = game.R[1].Pos;
        tape.Data = d;
        game.Sync(tape.Start(false, Header + Kept * Each));
        hostTick = game.Tick;
        if (fresh) { view.Reset(game); hud.Reset(); }

        // What happened since the last one, oldest first.
        int all = (int)d[3], count = Mathf.Clamp((int)d[4], 0, Kept);
        for (int i = 0; i < count; i++)
        {
            int at = Header + i * Each;
            if (all - count + i < happened) continue;
            Happen(new Moment { What = (Happening)(int)d[at], Who = Mathf.Clamp((int)d[at + 1], 0, 1), Much = (int)d[at + 2], Kind = (Kind)(int)d[at + 3], At = new Vector3(d[at + 4], d[at + 5], d[at + 6]), Gold = d[at + 7] > 0f, Turns = (int)d[at + 8], Flips = (int)d[at + 9] });
        }
        happened = all;

        // Back to where this machine had already got to: whatever its own hands did since.
        int n = open && Here(Joined) ? hands[Joined].Since((int)d[5], unheard) : 0;
        view.Before(game);
        for (int k = 0; k < n; k++) { view.Before(game); game.Step(game.R[0].Held, unheard[k]); }
        game.Events.Clear();
        if (!fresh) { view.Corrected(0, game.R[0].Pos - a); view.Corrected(1, game.R[1].Pos - b); }
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || !open && !soon || Event.current.type != EventType.Repaint) return;
        hud.Draw(game, view, open);
    }
}
