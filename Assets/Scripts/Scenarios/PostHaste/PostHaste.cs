using System.Collections.Generic;
using Posts;
using Posts.Sim;
using UnityEngine;

/// <summary>
/// Two old masters on posts in a lake, in ink. Nobody can take a step: they punch, bend out of the way and block. The rules are in
/// PostHaste/Sim (numbers in Rules.cs), how it looks in PostHaste/PostsView.cs, and the masters come from Art/PostHaste. This fits it into the arena.
///
/// Online the host sends the state of the fight, and the joiner goes on from it by itself until the next one arrives. Its own master
/// is always ahead of that, by what its hands have done and the host hasn't heard of yet. What lands, only the host decides.
/// </summary>
public class PostHaste : Scenario
{
    public override string Title => "Post Haste";
    public override Briefing Briefing => new Briefing
    {
        View = "Fighting Game",
        Goal = "Knock them into the lake.",
        TimeUp = "Whoever has more HP left wins",
        Rules = new[]
        {
            ("Reading moves", "Pay attention to the flashing move indicators and dodge or block accordingly."),
            ("Block", "Push towards the direction of the attack to block it. Blocking takes minor damage."),
            ("Dodge", "Push away from the direction of an attack to dodge it. Some attacks can only be dodged with specific movements."),
            ("Counter", "Hit right after a dodge or an aimed block to hurt more. Block a kick, then punch on the side it came from: leg catch."),
            ("Fake out", "The gold bar is your fake out meter. Hold the fake out button and enter two attack inputs. Your character will fake out your opponent with the first attack and immediately pivot to the second."),
            ("Test jabs", "Test your opponent's reflexes with jabs that don't do damage."),
        },
        SticksLeft = true,
        SignSheet = "PostHaste/Signs", // Art/PostHaste/signs.py
        Signs = new[] { "Jab", "Kick", "Hook", "Uppercut", "Superman", "Clinch" },
        Controls = new[]
        {
            new Briefing.Binding("Left punch, Right punch", "[Left] [Right]", "[X] [B]"),
            new Briefing.Binding("Hook toggle", "[Up]", "[Y]"),
            new Briefing.Binding("Kick toggle", "[Down]", "[A]"),
            new Briefing.Binding("Block (multi-input)", "[W] [A] [S] [D]", ""),
            new Briefing.Binding("Block", "", "[Right stick]"),
            new Briefing.Binding("Dodge", "", "[Left stick]"),
            new Briefing.Binding("Hold to turn blocks into dodges", "[Space]", ""),
            new Briefing.Binding("Fakeout (Hold)", "[Left Shift]", "[RT]"),
            new Briefing.Binding("Test jab (Hold)", "", "[LT]"),
        },
        Moves = new[]
        {
            new Briefing.Binding("Hook", "[Up] then [Left] or [Right]", "[Y] then [X] or [B]"),
            new Briefing.Binding("Kick", "[Down] then [Left] or [Right]", "[A] then [X] or [B]"),
            new Briefing.Binding("Jab combo", "[Left] [Right] [Left]", "[X] [B] [X]"),
            new Briefing.Binding("Uppercut", "[Space] + [S] then [Left] or [Right]", "[Left stick] down then [X] or [B]"),
            new Briefing.Binding("Superman punch", "[Space] + [W] then [Left] or [Right]", "[Left stick] up then [X] or [B]"),
            new Briefing.Binding("Clinch", "[Left] + [Right]", "[X] + [B]"),
            new Briefing.Binding("Leg catch", "Block a kick, then [Left] or [Right]", "Block a kick, then [X] or [B]"),
            new Briefing.Binding("Fake out", "Hold [Shift] + two attacks", "Hold [RT] + two attacks"),
            new Briefing.Binding("Test jab", "[Space] + [Shift] then [Left] or [Right]", "Hold [LT] then [X] or [B]"),
        },
    };
    public override int WinsNeeded => 2;
    public override float TimeLimit => Posts.Sim.Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override float Intro => PostsFilm.Long;
    public override float IntroSkipsTo => PostsFilm.Long - PostsFilm.Cut;
    public override bool ShowsScore => !Filming;

    const float Frame = Posts.Sim.Rules.Frame;
    const int Kept = 16, Each = 10, Header = 5 + Kept * Each; // events sent along each time, in case a snapshot gets lost
    const int Ahead = 5; // joiner: for how many frames it guesses what the host's master does
    const float Ending = 4.4f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    static int rounds;

    Game sim;
    PostsView view;
    PostsHud hud;
    Brain brain;
    readonly Hands[] hands = { new Hands(), new Hands() };
    readonly float[] mine = new float[Hands.Size], packet = new float[Header + Game.Size], said = new float[Game.Size];
    readonly Stick[] unheard = new Stick[Hands.Kept];
    bool open, joiner, met;
    float acc, scale = 1f, ending, film = -1f; // film: how far it is, in seconds. Below 0: it isn't on
    int id, happened, reached, waited;
    readonly List<Posts.Sim.Event> recent = new List<Posts.Sim.Event>();

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        joiner = NetSession.Mode == NetSession.Role.Client;
        sim = new Game { Judge = !joiner };
        view = new PostsView(transform);
        hud = new PostsHud();
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0f);
    }

    /// <summary>Both on to their posts.</summary>
    void Begin()
    {
        view.Reset(sim);
        hud.Reset(sim);
        for (int p = 0; p < 2; p++)
        {
            hands[p].Reset();
            hands[p].Own = !NetSession.Watching && (joiner ? p == Joined : p == 0 || brain == null && NetSession.Mode == NetSession.Role.Offline);
        }
    }

    /// <summary>It is on, and hasn't cut to the game yet.</summary>
    bool Filming => film >= 0f && film < PostsFilm.Cut;

    /// <summary>The film goes by the arena's clock. The joiner hears of that only now and then, and goes on by itself in between.</summary>
    void Roll(float dt)
    {
        if (open || StartsIn <= 0f) { film = -1f; return; }
        float at = Mathf.Max(0f, PostsFilm.Long - StartsIn), next = film + dt;
        film = !joiner || film < 0f || Mathf.Abs(at - next) > 0.25f ? at : Mathf.Lerp(next, at, 1f - Mathf.Exp(-3f * dt));
    }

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
        Roll(dt);
        Show(dt);

        if (!joiner && sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(sim.Winner);
    }

    void Read(int p)
    {
        var f = Controls.LocalFists();
        hands[p].Read(new Stick { Move = f.Move, Arms = f.Guard, Left = f.Left, Right = f.Right, High = f.High, Low = f.Low, Fake = f.Fake, Dodge = f.Dodge, Test = f.Test });
    }

    /// <summary>The clock waits while the end is looked at, and goes on into overtime.</summary>
    protected override void Tick() => TimeLeft = sim.Over ? TimeLeft + Time.deltaTime : Mathf.Max(sim.Left, 0.05f);

    void Advance()
    {
        if (joiner && met)
        {
            waited++;
            if (open) hands[Joined].Take();
            Guess();
        }
        else if (!open) sim.Wait();
        else
        {
            Stick a = hands[0].Take(), b = brain != null ? brain.Think(sim, 1) : hands[1].Take();
            bool live = IsPlaying && !sim.Over;
            sim.Step(live ? a : default, live ? b : default);
        }
        view.Tick(sim);
        if (!joiner)
            foreach (var e in sim.Events)
            {
                Happen(e);
                Slow(e);
                recent.Add(e);
                if (recent.Count > Kept) recent.RemoveAt(0);
                happened++;
            }
        sim.Events.Clear(); // the joiner hears of them from the host
    }

    /// <summary>Joiner: from what the host said last to what it is like by now.</summary>
    void Guess()
    {
        sim.Load(said, 0);
        int steps = Mathf.Min(waited, Ahead), own = steps;
        if (open && hands[Joined].Own) own = hands[Joined].Since(reached, unheard);
        else for (int k = 0; k < steps; k++) unheard[k] = sim.F[Joined].Held;
        sim.Guess(steps, unheard, own);
    }

    void Happen(Posts.Sim.Event e) { view.Happen(sim, e); hud.Happen(sim, e); }

    /// <summary>Time holds its breath.</summary>
    static void Slow(Posts.Sim.Event e)
    {
        bool jab = Game.Kind(e.N) == Blow.Jab;
        if (e.Kind == Ev.Miss && e.M == 1) SlowMo.Play(jab ? 0.5f : 0.3f, jab ? 0.16f : 0.36f);
        else if (e.Kind == Ev.Block && e.M == (int)Went.Aimed) SlowMo.Play(0.4f, jab ? 0.12f : 0.24f);
        else if (e.Kind == Ev.Hit && (e.M == 1 || Game.Kind(e.N) == Blow.Superman)) SlowMo.Play(0.35f, 0.22f);
        else if (e.Kind == Ev.Catch) SlowMo.Play(0.45f, 0.18f);
        else if (e.Kind == Ev.Out && e.N >= 0) SlowMo.Play(0.22f, 1.3f);
    }

    void Show(float dt)
    {
        view.Draw(sim, Mathf.Clamp01(acc / Frame), open, film, dt);
        hud.Tick(sim, open, Time.timeScale > 0f ? Mathf.Min(0.1f, Time.unscaledDeltaTime) : 0f);
    }

    /// <summary>The fight ends by itself. Should its clock and the arena's ever disagree, it goes by what they have left.</summary>
    protected override int DecideOnTimeout()
    {
        if (sim.Over) return sim.Winner;
        int a = Mathf.CeilToInt(sim.F[0].Health), b = Mathf.CeilToInt(sim.F[1].Health);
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
        packet[4] = hands[Joined].Reached;
        for (int i = 0; i < Kept; i++)
        {
            bool on = i < recent.Count;
            var e = on ? recent[i] : default;
            int at = 5 + i * Each;
            packet[at] = on ? (float)e.Kind : -1f;
            packet[at + 1] = e.Who; packet[at + 2] = e.N; packet[at + 3] = e.M;
            packet[at + 4] = e.At.x; packet[at + 5] = e.At.y; packet[at + 6] = e.At.z;
            packet[at + 7] = e.Way.x; packet[at + 8] = e.Way.y; packet[at + 9] = e.Way.z;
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
        if (!sim.Load(d, Header)) return;
        System.Array.Copy(d, Header, said, 0, Game.Size);
        met = true;
        open = d[1] != 0f;
        scale = d[2];
        reached = (int)d[4];
        waited = 0;
        if (fresh) { id = (int)d[0]; happened = (int)d[3]; Begin(); }

        // What happened since the last one, oldest first.
        int all = (int)d[3], count = 0;
        while (count < Kept && d[5 + count * Each] >= 0f) count++;
        for (int i = 0; i < count; i++)
        {
            int at = 5 + i * Each;
            if (all - count + i < happened) continue;
            Happen(new Posts.Sim.Event { Kind = (Ev)(int)d[at], Who = Mathf.Clamp((int)d[at + 1], 0, 1), N = (int)d[at + 2], M = (int)d[at + 3], At = new Vector3(d[at + 4], d[at + 5], d[at + 6]), Way = new Vector3(d[at + 7], d[at + 8], d[at + 9]) });
        }
        happened = all;

        Guess();
        if (!fresh) view.Corrected(sim);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || Filming || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, open);
    }

    public override void DrawIntro(string round)
    {
        if (view != null && Filming && UnityEngine.Event.current.type == EventType.Repaint) hud.Film(film, round);
    }
}
