using System.Collections.Generic;
using Tin;
using Tin.Sim;
using UnityEngine;

/// <summary>
/// Two kids on a street, one tin can, all of them clay, and a cameraman who runs after it. That picture is the one that counts: up is away from
/// the lens, whichever way it looks by now, and somebody can run into whoever holds it. In a corner of it is what the camera in your own kid's hand sees,
/// straight ahead. The rules are in Tin/Sim (numbers in Rules.cs, the cameraman in
/// Game.cs), what there is to see in Tin/TinShow.cs, and the models come from Art/Tin.
///
/// Online it works like Pop 'Em: the host sends the state of the game, and the joiner plays on from it by itself until the next one arrives, with its own
/// hands on its own player. What happened, only the host says.
/// </summary>
public class KickTheCan : Scenario
{
    public override string Title => "Kick the Can";
    public override Briefing Briefing => new Briefing
    {
        View = "Shared camera, and your own",
        Goal = "Kick the can more often than they do.",
        TimeUp = "Most kicks, or the next one",
        Rules = new[]
        {
            ("Controls", "Up is away from the big picture's lens. When it turns, so do you."),
            ("Small picture", "From the camera in your own hand. Its middle is where you kick."),
            ("Tap", "A quick poke. 1 kick."),
            ("Hold", "A big boot. Also 1 kick, but it floors them if it hits."),
            ("String", "Yanks the can over to you."),
            ("Bump", "Tilts the picture, and the controls."),
            ("Thumb", "Covers their side of the lens."),
            ("Rewind", "The can goes back to where it was " + (int)Tin.Sim.Rules.Back + " seconds ago."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Run", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Kick", "[Space] or [Click]", "[Enter] or [Right Shift]", "[A] or [RT]"),
            new Briefing.Binding("String", "[R]", "[U]", "[X]"),
            new Briefing.Binding("Bump", "[Q]", "[P]", "[Y]"),
            new Briefing.Binding("Thumb", "[E]", "[O]", "[LT]"),
            new Briefing.Binding("Rewind", "[C]", "[H]", "[B]"),
        },
    };
    public override float TimeLimit => Tin.Sim.Rules.Seconds;
    /// <summary>It has one of its own, out of clay.</summary>
    public override bool ShowsClock => false;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;

    const float Frame = Tin.Sim.Rules.Frame;
    const int Kept = 16, Each = 6, Header = 4 + Kept * Each; // events sent along each time, in case a snapshot gets lost
    const int Ahead = 5; // joiner: how many frames it may play on by itself
    const float Ending = 2.4f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    static int rounds;

    Game sim;
    TinShow show;
    TinStage stage;
    readonly TinStage[] small = new TinStage[2]; // what the cameras in their own hands see, for whoever sits here
    TinEye eye;
    TinHud hud;
    TinAudio sound;
    Brain brain;
    readonly Hands[] hands = { new Hands(), new Hands() };
    readonly bool[] own = new bool[2];
    readonly float[] mine = new float[Hands.Size], packet = new float[Header + Game.Size];
    bool open, soon, joiner, met; // soon: it's being counted down
    float acc, scale = 1f, ending = -1f, opened;
    int id, happened, hostTick;
    readonly List<Tin.Sim.Event> recent = new List<Tin.Sim.Event>();

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        joiner = NetSession.Mode == NetSession.Role.Client;
        eye = new TinEye(transform);
        stage = new TinStage(eye.World);
        sound = new TinAudio(gameObject);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        SetUp(new Game { Judge = !joiner }, false);
        Show(0.02f);
    }

    /// <summary>Everybody to their places. arrived: they are already playing.</summary>
    void SetUp(Game game, bool arrived)
    {
        sim = game;
        show = new TinShow(sim);
        hud = new TinHud();
        sound.Reset(arrived);
        opened = arrived ? 1f : 0f;
        ending = -1f;
        for (int p = 0; p < 2; p++)
        {
            hands[p].Reset();
            hands[p].Own = own[p] = !NetSession.Watching && (joiner ? p == Joined : p == 0 || brain == null && NetSession.Mode == NetSession.Role.Offline);
        }
    }

    void OnDestroy() => eye?.Free();

    public override void StartRound()
    {
        base.StartRound();
        open = true;
    }

    protected override void Update()
    {
        if (show == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime) * (joiner ? scale : 1f);
        if (open && Time.timeScale > 0f && !sim.Over) for (int p = 0; p < 2; p++) if (own[p]) hands[p].Read(Controls.Fps(p));
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (!joiner && sim.Over && IsPlaying && ending >= Ending) DeclareWinner(sim.Winner);
    }

    /// <summary>The clock waits while the end is looked at, and goes on into overtime.</summary>
    protected override void Tick() => TimeLeft = sim.Over ? TimeLeft + Time.deltaTime : Mathf.Max(sim.Left, 0.05f);

    void Advance()
    {
        if (!open || joiner && sim.Tick - hostTick >= Ahead) return;
        show.Before();
        if (joiner) sim.Step(sim.P[0].Held, own[Joined] ? hands[Joined].Take() : sim.P[Joined].Held);
        else
        {
            Stick a = hands[0].Take(), b = brain != null ? brain.Think(sim, 1) : hands[1].Take();
            bool live = IsPlaying && !sim.Over;
            sim.Step(live ? a : default, live ? b : default);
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
    void Happen(Tin.Sim.Event e)
    {
        show.Hear(e);
        hud.Hear(e);
        sound.Hear(e, eye.Seen, own);
    }

    /// <summary>The game ends by itself. Should its clock and the arena's ever disagree, it goes by the kicks.</summary>
    protected override int DecideOnTimeout() => sim.Over ? sim.Winner : sim.Leader;

    // ---------------------------------------------------------------- what's on the screen

    void Show(float dt)
    {
        show.Blend = open ? Mathf.Clamp01(acc / Frame) : 1f;
        show.Beat += dt * 1.5f;
        if (!joiner) soon = CountingDown;
        show.Advance(dt);
        hud.Tick(dt);
        if (soon || open) opened = Mathf.MoveTowards(opened, 1f, Mathf.Min(0.05f, Time.unscaledDeltaTime) / 0.7f);
        if (sim.Over) ending = Mathf.Max(0f, ending) + Time.deltaTime;

        // Whose thumb comes from which side
        var thumbs = new Vector4(0f, 0f, 0f, 1f);
        for (int p = 0; p < 2; p++)
        {
            float t = show.Thumb(p);
            if (t <= 0f) continue;
            if (sim.P[p].Side < 0f) { if (t > thumbs.x) { thumbs.x = t; thumbs.z = p; } }
            else if (t > thumbs.y) { thumbs.y = t; thumbs.w = p; }
        }
        var seen = show.Look(eye.Wide);
        eye.Look(seen, show.Now, show.Wild, show.Jolt, opened, thumbs);
        show.Draw(stage, seen);
        for (int p = 0; p < 2; p++)
        {
            if (!own[p]) continue;
            small[p] ??= new TinStage(eye.Held(p));
            eye.Hold(p, show.Held(p), show.Now, show.Small);
            if (show.Small > 0f) show.Draw(small[p], show.Held(p), p);
        }
        sound.Draw(sim, seen, open, show.Wild);
    }

    public override void DrawHud(float[] data)
    {
        if (show == null || UnityEngine.Event.current.type != EventType.Repaint || opened < 0.8f) return;
        hud.Draw(sim, show, eye.Seen, own, open);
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
            packet[at + 1] = e.Who; packet[at + 2] = e.N;
            packet[at + 3] = e.At.x; packet[at + 4] = e.At.y; packet[at + 5] = e.At.z;
        }
        sim.Save(packet, Header);
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < Header + Game.Size || show == null) return;
        joiner = true;
        sim.Judge = false;
        int before = sim.Tick;
        Vector2 a = sim.P[0].Pos, b = sim.P[1].Pos;
        Vector3 can = sim.Can, lens = sim.Eye;
        if (!sim.Load(d, Header)) return;
        bool fresh = !met || id != (int)d[0]; // the first we hear of it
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
            Happen(new Tin.Sim.Event { Kind = (Ev)(int)d[at], Who = Mathf.Clamp((int)d[at + 1], 0, 1), N = d[at + 2], At = new Vector3(d[at + 3], d[at + 4], d[at + 5]) });
        }
        happened = all;

        // Back to where this machine had already got to.
        int ahead = fresh || !open ? 0 : Mathf.Clamp(before - hostTick, 0, Ahead);
        for (int k = 0; k < ahead; k++) { show.Before(); sim.Step(sim.P[0].Held, own[Joined] ? hands[Joined].Take() : sim.P[Joined].Held); }
        sim.Events.Clear();
        if (!fresh && sim.Tick == before) show.Corrected(a - sim.P[0].Pos, b - sim.P[1].Pos, can - sim.Can, lens - sim.Eye);
    }
}
