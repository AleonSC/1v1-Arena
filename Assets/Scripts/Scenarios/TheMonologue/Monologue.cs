using Foresight;
using Lair;
using Lair.Sim;
using UnityEngine;

/// <summary>
/// The good guy against the bad guy. One player is the villain, whose great laser only charges while he gives his evil
/// speech; the other breaks into his volcano and runs up five floors to the big red button. The villain can spring traps,
/// but not while he talks. The players swap roles every time it's played.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in LairView. Between them goes a
/// LairState. Online the whole game is sent, and the joiner's machine runs its own a little ahead of it, so that whoever they
/// play answers at once: see Sim/Online.cs. The models, the light in them and the way everybody moves are made in Blender: see
/// Art/TheMonologue.
/// </summary>
public class Monologue : Scenario
{
    public override string Title => "The Monologue";
    public override Briefing Briefing => new Briefing
    {
        View = "Platformer",
        Goal = Roles(),
        RolesToCome = hero < 0,
        TimeUp = "The hero wins",
        Rules = new[]
        {
            ("Speech", "The laser only charges while the villain talks."),
            ("Traps", "Three per floor. The villain can't use them while talking."),
            ("Vanity", "While talking, the villain only sees which floor the hero is on."),
            ("Dodging", "Jump trapdoors, sharks and low beams. Slide under high beams."),
            ("Last word", "Escape a trap, then punch for a cool line: it interrupts the speech."),
        },
        Controls = Keys(),
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const float Dt = LairFollower.Dt;
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    static int lastHero = -1;    // so the roles swap every time
    static Monologue current;    // owns the pictures that are let go below

    int hero = -1; // which player it is; the online joiner's copy learns it from the host
    LairSim sim, last; // last: a step before. The joiner's are the follower's
    Brain brain;
    Hands line; // the host's, for what the joiner does
    LairFollower follower; // the joiner's, and of whoever watches
    readonly LairSlips slips = new LairSlips();
    readonly Tape tape = new Tape();
    LairView view;
    readonly LairState now = new LairState();
    readonly Pad[] pads = new Pad[2]; // the hero's, the villain's
    float leftover;
    int stride = 1;
    bool ended;

    /// <summary>Who is who, and what they're after.</summary>
    string Roles()
    {
        string save = "get to the big red button and press it", doom = "finish your evil speech first";
        if (hero < 0) return $"One of you is the hero: {save}. The other is the villain: {doom}.";
        int me = GameManager.LocalPlayer;
        return $"You are {UI.Colored(me == hero ? "the hero" : "the villain", UI.Accent)}: {(me == hero ? save : doom)}.";
    }

    Briefing.Binding[] Keys()
    {
        var music = new Briefing.Binding("Music", "[M]", "");
        if (hero < 0) return new[] { new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Left stick]"), new Briefing.Binding("Action", "[Space]", "[A]"), music };
        int villain = 1 - hero;
        return new[]
        {
            new Briefing.Binding("Run", "[A] [D]", "[Left stick]") { Only = hero },
            new Briefing.Binding("Jump, slide", "[W], [S]", "[Left stick]") { Only = hero },
            new Briefing.Binding("Punch, cool line", "[Space]", "[A]") { Only = hero },
            new Briefing.Binding("Give speech", "Hold [Space]", "Hold [A]") { Only = villain },
            new Briefing.Binding("Pick a trap", "[A] [D]", "[Left stick]") { Only = villain },
            new Briefing.Binding("Trap (laser high), trap (laser low)", "[W], [S]", "[Left stick]") { Only = villain },
            music,
        };
    }

    public override void BuildWorld()
    {
        current = this;
        view = new LairView(transform);
        if (NetSession.Mode == NetSession.Role.Client)
        {
            now.Take(new LairSim(1), 0, 0f); // the host's game replaces this one
            view.Update(now, 0f);
            view.Forget();
            return;
        }
        hero = lastHero < 0 ? Random.Range(0, 2) : 1 - lastHero;
        lastHero = hero;
        int seed = Random.Range(1, 1000000);
        sim = new LairSim(seed); last = new LairSim(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Hands(seed, Pad.Taps, hero);
        if (Bot.Active) brain = new Brain(sim, hero == 1, Bot.Skill, seed + 1);
        now.Take(sim, hero, 0f);
        view.Update(now, 0f);
    }

    void OnDestroy()
    {
        view?.Dispose();
        if (current != this) return;
        current = null;
        Resources.UnloadUnusedAssets();
    }

    protected override void Update()
    {
        if (view == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (NetSession.Mode == NetSession.Role.Client) { if (!Follow(dt)) return; }
        else
        {
            bool going = IsPlaying || HasResult;
            if (going) Run(dt);
            now.Between(last, sim, leftover / Dt, hero, going ? Time.timeScale : 0f);
            now.Hear(sim);
        }
        view.Update(now, dt);
        base.Update();
    }

    /// <summary>What a player holds down now.</summary>
    static Pad Held(int player) => new Pad { Move = new Vector2(Controls.Horizontal(player), Controls.Vertical(player)), Act = Controls.ActionHeld(player), Hit = Controls.ActionPressed(player) };

    /// <summary>One frame of the joiner's, or of whoever watches. False: nothing from the host yet.</summary>
    bool Follow(float dt)
    {
        if (follower == null) return false;
        follower.Run(dt, NetSession.Watching ? 0 : Held(Joined).Pack());
        if (!follower.Ready) return false;
        if (sim != follower.Sim) { sim = follower.Sim; hero = follower.HeroIs; view.Forget(); }
        now.Between(follower.Before, sim, follower.Blend, hero, follower.Pace);
        now.Hear(follower);
        slips.Move(now);
        return true;
    }

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            int p = i == 0 ? hero : 1 - hero;
            if (sim.Outcome != 0) { pads[i] = default; continue; }
            bool hit = pads[i].Hit;
            pads[i] = Held(p);
            pads[i].Hit |= hit;
        }
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Dt - 0.001f));
        for (leftover += dt; leftover >= Dt; leftover -= Dt)
        {
            if (brain != null) pads[hero == 1 ? 0 : 1] = brain.Think(Dt);
            if (line != null) pads[hero == Joined ? 0 : 1] = Pad.Unpack(line.For(sim.Tick + 1, (hero == Joined ? sim.HeroHeld : sim.VillainHeld).Pack()));
            sim.Sync(tape.Start(true)); last.Sync(tape.Start(false));
            int heard = sim.Moments.Count;
            sim.Step(pads[0], pads[1], Dt);
            for (int i = 0; i < 2; i++) pads[i].Hit = false;
            for (int i = heard; i < sim.Moments.Count; i++)
            {
                var kind = sim.Moments[i].Kind;
                if (kind == Happening.Stopped) SlowMo.Play(0.2f, 0.35f);
                else if (kind == Happening.Knock || kind == Happening.Caught) SlowMo.Play(0.2f, 0.05f); // so that it can be felt
            }
        }
    }

    protected override void Tick()
    {
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // the game ends it, not the clock
        if (sim.Outcome == 0 || ended) return;
        // First everybody sees the last scene.
        if (sim.Over < (sim.Outcome == 2 ? 5f : sim.Late ? 3.4f : 4.6f)) return;
        ended = true;
        DeclareWinner(sim.Outcome == 1 ? hero : 1 - hero);
    }

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, IsPlaying || HasResult ? Time.timeScale : 0f, leftover, stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new LairFollower(NetSession.Watching) { Picture = slips }).Receive(data);
    }

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
