using System.Collections.Generic;
using Splash;
using Splash.Sim;
using UnityEngine;
using Pad = Fighting.Pad;

/// <summary>
/// A fight in the style of a manga: ink on paper, with colour only in what hurts. One button is one move, and every move that lands can go
/// on into another; what they leave in the air, the words and the panels are drawn as they happen. The rules are in SplashPage/Sim (numbers in
/// Rules.cs), how it looks in SplashPage/Page.cs. This fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it: see SplashPage/Sim/Online.cs. Whether anybody was
/// hit, only the host decides.
/// </summary>
public class SplashPage : Scenario
{
    public override string Title => "Splash Page";
    public override Briefing Briefing => new Briefing
    {
        View = "Fighting Game",
        Goal = "Knock your rival out.",
        TimeUp = "Most health wins",
        Rules = new[]
        {
            ("One button, one move", "Any move that lands flows into another. Each works once per combo."),
            ("Guard", "Hold it against anything. Raise it just in time and it costs nothing. Block too much and it breaks."),
            ("Recover", "Thrown into the air? Press any button to catch yourself. Hold a direction to choose where."),
            ("Vanish", "Puts you behind them, past their guard."),
            ("Meter", "Fills with every blow. Vanish takes a third of it, Splash all of it."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move, jump", "[A] [D], [W]", "[Left stick]"),
            new Briefing.Binding("Guard (hold)", "[S]", "[LT]"),
            new Briefing.Binding("Hail (hold)", "[J]", "[X]"),
            new Briefing.Binding("Crescent", "[K]", "[Y]"),
            new Briefing.Binding("Riser", "[L]", "[B]"),
            new Briefing.Binding("Vanish", "[I]", "[A]"),
            new Briefing.Binding("Splash", "[Q]", "[LB]"),
            new Briefing.Binding("Dash", "[Space]", "[RT]"),
        },
        Moves = new[]
        {
            new Briefing.Binding("Long combo", "[J] then [K] then [L] then [I]", "[X] then [Y] then [B] then [A]"),
            new Briefing.Binding("Big finish", "[J] then [K] then [Q]", "[X] then [Y] then [LB]"),
            new Briefing.Binding("Dive kick", "[W] then [K]", "[Left stick] up then [Y]"),
            new Briefing.Binding("Hop back", "Away + [Space]", "Away + [RT]"),
            new Briefing.Binding("Recover in the air", "[Space]", "[RT]"),
        },
    };
    public override int WinsNeeded => 2;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const float Frame = Rules.Frame;
    const float Ending = 3.6f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    /// <summary>What each move is on, in the order of the list on the page.</summary>
    static readonly (string Keys, string Pad)[] buttons = { ("J", "X"), ("K", "Y"), ("L", "B"), ("I", "A"), ("Q", "LB") };

    Game sim;
    Board board;
    SplashAudio sound;
    Brain brain;
    readonly Fighting.InputQueue[] input = { new Fighting.InputQueue(), new Fighting.InputQueue() };
    Foresight.Hands line; // the host's, for what the joiner does
    SplashFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc, ending;
    int happened, stride;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        sim = new Game();
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(Random.Range(1, 1000000), Keys.Taps);
        board = new Board();
        sound = new SplashAudio(board.Root);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        board.Page.Me = NetSession.Mode == NetSession.Role.Client && !NetSession.Watching ? Joined : 0;
        Begin();
        Show(0.02f);
    }

    void Begin()
    {
        board.Page.Reset(sim);
        happened = follower != null ? follower.EventCount : 0;
    }

    void OnDestroy()
    {
        board?.Dispose();
        Controls.TriggerGuard = false;
    }

    public override void StartRound()
    {
        base.StartRound();
        open = true;
        for (int p = 0; p < 2; p++) if (Own(p)) input[p].Reset(p);
    }

    /// <summary>Whether that player's hands are read on this machine.</summary>
    static bool Own(int p) => !NetSession.Watching && (NetSession.Mode == NetSession.Role.Client ? p == Joined : p == 0 || !Bot.Active && NetSession.Mode == NetSession.Role.Offline);

    protected override void Update()
    {
        if (board == null) return;
        Controls.TriggerGuard = true; // every frame: the round before this one switches it off as it goes
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (open && Time.timeScale > 0f) for (int p = 0; p < 2; p++) if (Own(p)) input[p].Read(p);
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Frame - 0.001f));
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(sim.Winner);
    }

    /// <summary>The clock waits while the end is looked at.</summary>
    protected override void Tick() => TimeLeft = sim.Over ? TimeLeft + Time.deltaTime : Mathf.Max(sim.Left / 60f, 0.05f);

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        follower.Run(dt, Latest(input[Joined]));
        if (!follower.Ready) { Show(dt); return; }
        if (sim != follower.Sim) { sim = follower.Sim; Begin(); }
        open = sim.Tick > 0 || follower.Pace > 0f;
        board.Page.Before(follower.Before);
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) Happen(follower.Events[happened % most]);
        Show(dt * follower.Pace);
    }

    /// <summary>One step of the host's.</summary>
    void Advance()
    {
        if (!open) return;
        board.Page.Before(sim);
        int a = Pressed(input[0].Take()), b = brain != null ? brain.Think(sim, 1) : line != null ? (int)line.For(sim.Tick + 1, sim.P[1].Held) : Pressed(input[1].Take());
        bool live = IsPlaying && !sim.Over;
        sim.Step(live ? a : 0, live ? b : 0);
        var told = sim.Moments;
        for (happened = Mathf.Max(happened, told.Count - Game.Kept); happened < told.Count; happened++)
        {
            var e = told[happened];
            Happen(e);
            if (e.Kind == Ev.Sharp) SlowMo.Play(0.35f, 0.25f);
            else if (e.Kind == Ev.Won && sim.P[0].Hp * sim.P[1].Hp <= 0f) SlowMo.Play(0.25f, 1.1f);
        }
    }

    void Happen(in Splash.Sim.Event e)
    {
        board.Page.Happen(sim, e);
        sound.Happen(sim, e, board.Page);
    }

    void Show(float dt)
    {
        var page = board.Page;
        for (int i = 0; i < buttons.Length; i++) page.Keys[i] = Controls.Say(buttons[i].Keys, buttons[i].Pad);
        page.Catch = Controls.Say("Space", "RT");
        for (int p = 0; p < 2; p++) page.Names[p] = Make.PlayerName(p);
        board.Draw(sim, open ? Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame) : 1f, dt);
        sound.Draw(sim, open, dt);
    }

    /// <summary>All of what was pressed since the frame before, and what is held now: the follower keeps its own steps.</summary>
    static int Latest(Fighting.InputQueue from)
    {
        int tapped = 0, now;
        do { int before = Pressed(from.Now); now = Pressed(from.Take()); tapped |= now & ~before; } while (from.Waiting);
        return now | tapped & (int)Keys.Taps;
    }

    /// <summary>The buttons of the arena's fighting games, as this one calls them.</summary>
    static int Pressed(int pad)
    {
        int k = pad & (Keys.Left | Keys.Right | Keys.Up | Keys.Down); // the same four bits
        if ((pad & Pad.Light) != 0) k |= Keys.Hail;
        if ((pad & Pad.Heavy) != 0) k |= Keys.Crescent;
        if ((pad & Pad.Special) != 0) k |= Keys.Riser;
        if ((pad & Pad.Throw) != 0) k |= Keys.Vanish;
        if ((pad & Pad.Weave) != 0) k |= Keys.Splash;
        if ((pad & Pad.Dash) != 0) k |= Keys.Dash;
        return k;
    }

    /// <summary>The fight ends by itself. Should its clock and the arena's ever disagree, it goes by health.</summary>
    protected override int DecideOnTimeout()
    {
        if (sim.Over) return sim.Winner;
        float a = sim.P[0].Hp, b = sim.P[1].Hp;
        return a == b ? -1 : a > b ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || board == null) return;
        (follower = follower ?? new SplashFollower(NetSession.Watching) { Picture = board.Page }).Receive(data);
    }
}
