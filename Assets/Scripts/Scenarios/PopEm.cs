using System.Collections.Generic;
using Fair;
using Fair.Sim;
using UnityEngine;

/// <summary>
/// The stall at the fair where you pop balloons with darts, except that both of them throw the darts away and take out guns. In hard mode that's only the start: the two
/// of them shoot their way across the whole fair, from the cups to the hammer. The rules are in Fair/Sim (numbers in Rules.cs, places in
/// Track.cs), what there is to see in Fair/FairShow.cs, and the models come from Art/Fair.
///
/// Online it works like Ricochet: the host sends the state of the game, and the joiner plays on from it by itself until the next one
/// arrives, with its own hands on its own player. What has been hit, only the host decides.
/// </summary>
public class PopEm : Scenario
{
    public override string Title => "Pop 'Em";
    public override Briefing Briefing => new Briefing
    {
        View = "Carnival shooting",
        Goal = "Score more with your bullets than they do.",
        TimeUp = "Most points, or one last balloon",
        Rules = new[]
        {
            ("Balloons", Fair.Sim.Rules.Plain + " points. " + Fair.Sim.Rules.Own + " for one in your own color."),
            ("Ghosts", "They count too."),
            ("The hat", "He peeks over the counter now and then. " + Fair.Sim.Rules.Hat + " points."),
            ("Six shots", "Then you reload."),
            ("Last " + (int)Fair.Sim.Rules.Hurry + " seconds", "Double points."),
        },
        HardMode = "Shoot your way across the whole carnival",
        HardRules = new[]
        {
            ("Six stops", "Balloons, cups, water guns, ski ball, the hoop, the hammer."),
            ("On the way", "Run, bounce, surf and climb. First one there shoots first."),
            ("The hammer", "First to shoot it gets " + Fair.Sim.Rules.Bonus + " points."),
            ("Points", "Only bullets score. Most points at the end wins."),
            ("Your rival", "You can't shoot them. You can shove them."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Aim", "[Mouse]", "[I] [J] [K] [L]", "[Right stick]"),
            new Briefing.Binding("Shoot", "[Click] or [F]", "[Enter]", "[RT]"),
            new Briefing.Binding("Reload", "[R]", "[U]", "[X]"),
            new Briefing.Binding("Shove", "[Right click] or [E]", "[O]", "[LT]"),
            new Briefing.Binding("Hard mode: move", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Hard mode: jump", "[Space]", "[Right Shift]", "[A]"),
        },
    };
    public override float TimeLimit => Hard ? Fair.Sim.Rules.HardSeconds : Fair.Sim.Rules.Seconds;
    /// <summary>In hard mode every stop has its own clock (see FairHud).</summary>
    public override bool ShowsClock => !Hard;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;

    const float Frame = Fair.Sim.Rules.Frame;
    const int Kept = 16, Each = 7, Header = 4 + Kept * Each; // events sent along each time, in case a snapshot gets lost
    const int Ahead = 5; // joiner: how many frames it may play on by itself
    const float Ending = 2.6f; // how long the picture takes to close
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    static int rounds;

    Game sim;
    FairShow show;
    FairStage stage;
    FairHud hud;
    FairAudio sound;
    Brain brain;
    readonly FairEye[] eyes = new FairEye[3]; // red's, blue's, and the one they share at the booth
    readonly Hands[] hands = { new Hands(), new Hands() };
    readonly bool[] own = new bool[2];
    readonly float[] mine = new float[Hands.Size], packet = new float[Header + Game.Size];
    bool open, soon, joiner, met; // soon: it's being counted down
    float acc, scale = 1f, ending = -1f, opened;
    int id, seed, happened, hostTick, shown;
    float lastShown = -9f;
    readonly List<Fair.Sim.Event> recent = new List<Fair.Sim.Event>();

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        joiner = NetSession.Mode == NetSession.Role.Client;
        seed = joiner ? 1 : Random.Range(1, 1000000);
        stage = new FairStage();
        sound = new FairAudio(gameObject);
        for (int i = 0; i < 3; i++) eyes[i] = new FairEye(transform, i == 2 ? "Camera" : "Camera " + (i + 1));
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        SetUp(new Game(seed, Hard) { Judge = !joiner }, false);
        Show(0.02f);
    }

    /// <summary>Everybody to their places. arrived: they are already playing.</summary>
    void SetUp(Game game, bool arrived)
    {
        sim = game;
        show = new FairShow(sim);
        if (!arrived) show.Rehearse();
        hud = new FairHud();
        sound.Reset(arrived);
        opened = arrived ? 1f : 0f;
        ending = -1f;
        for (int p = 0; p < 2; p++)
        {
            hands[p].Reset();
            hands[p].Own = own[p] = !NetSession.Watching && (joiner ? p == Joined : p == 0 || brain == null && NetSession.Mode == NetSession.Role.Offline);
        }
    }

    void OnDestroy() { foreach (var e in eyes) e?.Free(); }

    public override void StartRound()
    {
        base.StartRound();
        Choose();
        open = true;
    }

    /// <summary>Whether it's hard mode only comes out during the briefing.</summary>
    void Choose() { if (!joiner && !open && sim.Hard != Hard) SetUp(new Game(seed, Hard), false); }

    protected override void Update()
    {
        if (show == null) return;
        Choose();
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime) * (joiner ? scale : 1f);
        if (open && Time.timeScale > 0f && !sim.Over) for (int p = 0; p < 2; p++) if (own[p]) Read(p);
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (!joiner && sim.Over && IsPlaying && ending >= Ending) DeclareWinner(sim.Winner);
    }

    void Read(int p)
    {
        bool mouse = !Controls.OnPad(p) && (p == 0 || Controls.SoloMachine);
        hands[p].Read(Controls.Fps(p), sim, p, mouse, Mathf.Min(0.1f, Time.unscaledDeltaTime));
    }

    /// <summary>The clock waits while the end is looked at, and goes on into overtime.</summary>
    protected override void Tick() => TimeLeft = sim.Over ? TimeLeft + Time.deltaTime : Mathf.Max(sim.Left, 0.05f);

    /// <summary>Hands off, eyes where they were.</summary>
    static Stick Idle(Toon p) => new Stick { Yaw = p.Yaw, Pitch = p.Pitch };

    void Advance()
    {
        if (!open || joiner && sim.Tick - hostTick >= Ahead) return;
        show.Before();
        if (joiner) sim.Step(sim.P[0].Held, own[Joined] ? hands[Joined].Take() : sim.P[Joined].Held);
        else
        {
            Stick a = hands[0].Take(), b = brain != null ? brain.Think(sim, 1) : hands[1].Take();
            bool live = IsPlaying && !sim.Over;
            sim.Step(live ? a : Idle(sim.P[0]), live ? b : Idle(sim.P[1]));
        }
        foreach (var e in sim.Events)
        {
            // The joiner hears of everything from the host, but for its own gun: nobody waits for that
            if (joiner) { if (Mine(e) && Fresh(e)) Happen(e); continue; }
            Happen(e);
            recent.Add(e);
            if (recent.Count > Kept) recent.RemoveAt(0);
            happened++;
        }
        sim.Events.Clear();
    }

    /// <summary>For the eyes and ears of whoever sits here.</summary>
    void Happen(Fair.Sim.Event e)
    {
        show.Hear(e);
        hud.Hear(e);
        sound.Hear(sim, e, eyes);
    }

    bool Mine(Fair.Sim.Event e) => own[Joined] && e.Who == Joined && (e.Kind == Ev.Shot || e.Kind == Ev.Click);

    /// <summary>Until the host has heard of a shot too, it's taken back and fired again a few times. It's seen once for every press, or as often as the gun goes off by itself.</summary>
    bool Fresh(Fair.Sim.Event e)
    {
        float since = Time.unscaledTime - lastShown;
        if (hands[Joined].Shots == shown && (since < Fair.Sim.Rules.Between * 1.2f || !hands[Joined].Firing)) return false;
        shown = hands[Joined].Shots;
        lastShown = Time.unscaledTime;
        return true;
    }

    /// <summary>The game ends by itself. Should its clock and the arena's ever disagree, it goes by the points.</summary>
    protected override int DecideOnTimeout() => sim.Over ? sim.Winner : sim.Leader;

    // ---------------------------------------------------------------- what's on the screen

    void Show(float dt)
    {
        // Between two steps they already look where the hands point
        if (open && !sim.Over)
            for (int p = 0; p < 2; p++)
                if (own[p]) { Game.Limits(sim.P[p], out float side, out float low, out float high); sim.P[p].Yaw = Mathf.Clamp(hands[p].Yaw, -side, side); sim.P[p].Pitch = Mathf.Clamp(hands[p].Pitch, low, high); }
        show.Blend = open ? Mathf.Clamp01(acc / Frame) : 0f;
        show.Beat += dt * 1.87f;
        if (!joiner) soon = CountingDown;
        if (soon || open) show.Practise(dt, open);
        show.Advance(dt);
        hud.Tick(sim, dt);

        // At the booth both of them look at the same picture. The rest of the fair is too large for that
        for (int i = 0; i < 3; i++) eyes[i].Show(sim.Hard ? i < 2 ? GameManager.ViewportFor(i) : null : i == 2 ? new Rect(0f, 0f, 1f, 1f) : (Rect?)null);
        if (soon || open) opened = Mathf.MoveTowards(opened, 1f, Mathf.Min(0.05f, Time.unscaledDeltaTime) / 0.9f);
        if (sim.Over) ending = Mathf.Max(0f, ending) + Time.deltaTime;
        for (int i = 0; i < 3; i++)
        {
            if (!eyes[i].On) continue;
            var seen = show.Look(i == 2 ? -1 : i, eyes[i].Wide, dt);
            eyes[i].Look(seen, show.Now, show.Flash * 0.5f, Iris(seen));
            stage.Camera = eyes[i].World;
            show.Draw(stage, seen, i == 2 ? -1 : i);
        }
        sound.Draw(sim, eyes, open, show.Drill);
    }

    /// <summary>The picture opens from a dot, and at the end it closes round whoever has won.</summary>
    Vector3 Iris(in Seen seen)
    {
        var at = new Vector2(0.5f, 0.5f);
        float full = 0.62f * Mathf.Max(1.2f, seen.Wide);
        if (!sim.Over) return opened >= 1f ? new Vector3(0.5f, 0.5f, 3f) : new Vector3(0.5f, 0.5f, full * opened * opened);
        if (sim.Winner >= 0 && FairShow.Place(seen, show.Spot(sim.Winner) + Vector3.up * 1.25f, out var head)) at = new Vector2(Mathf.Clamp(head.x, 0.1f, 0.9f), Mathf.Clamp(head.y, 0.2f, 0.8f));
        // Quickly to a small hole, and there it waits
        float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((ending - 0.5f) / 0.9f));
        return new Vector3(at.x, at.y, Mathf.Lerp(full * 1.6f, 0.17f, u));
    }

    public override void DrawHud(float[] data)
    {
        if (show == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, show, eyes, own, open, ending);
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
        packet[1] = open ? 1f : CountingDown ? 2f : 0f;
        packet[2] = Time.timeScale;
        packet[3] = happened;
        for (int i = 0; i < Kept; i++)
        {
            bool on = i < recent.Count;
            var e = on ? recent[i] : default;
            int at = 4 + i * Each;
            packet[at] = on ? (float)e.Kind : -1f;
            packet[at + 1] = e.Who; packet[at + 2] = e.N; packet[at + 3] = e.What;
            packet[at + 4] = e.At.x; packet[at + 5] = e.At.y; packet[at + 6] = e.At.z;
        }
        sim.Save(packet, Header);
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < Header + Game.Size || show == null) return;
        joiner = true;
        sim.Judge = false;
        bool wasHard = sim.Hard;
        int before = sim.Tick;
        Vector3 a = sim.P[0].Pos, b = sim.P[1].Pos;
        if (!sim.Load(d, Header)) return;
        bool fresh = !met || id != (int)d[0] || wasHard != sim.Hard; // the first we hear of it
        met = true;
        open = d[1] == 1f;
        soon = d[1] == 2f;
        scale = d[2];
        hostTick = sim.Tick;
        if (fresh) { id = (int)d[0]; happened = (int)d[3]; SetUp(sim, sim.Tick > 120); }

        // What happened since the last one, oldest first.
        int all = (int)d[3], count = 0;
        while (count < Kept && d[4 + count * Each] >= 0f) count++;
        for (int i = 0; i < count; i++)
        {
            int at = 4 + i * Each;
            if (all - count + i < happened) continue;
            var e = new Fair.Sim.Event { Kind = (Ev)(int)d[at], Who = Mathf.Clamp((int)d[at + 1], 0, 1), N = (int)d[at + 2], What = (int)d[at + 3], At = new Vector3(d[at + 4], d[at + 5], d[at + 6]) };
            if (!Mine(e)) Happen(e);
        }
        happened = all;

        // Back to where this machine had already got to.
        int ahead = fresh || !open ? 0 : Mathf.Clamp(before - hostTick, 0, Ahead);
        for (int k = 0; k < ahead; k++) { show.Before(); sim.Step(sim.P[0].Held, own[Joined] ? hands[Joined].Take() : sim.P[Joined].Held); }
        foreach (var e in sim.Events) if (Mine(e) && Fresh(e)) Happen(e);
        sim.Events.Clear();
        if (!fresh && sim.Tick == before) { show.Corrected(0, a - sim.P[0].Pos); show.Corrected(1, b - sim.P[1].Pos); }
    }
}
