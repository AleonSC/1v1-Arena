using Lair;
using Lair.Sim;
using UnityEngine;

/// <summary>
/// The good guy against the bad guy. One player is the villain, whose great laser only charges while he gives his evil
/// speech; the other breaks into his volcano and runs up five floors to the big red button. The villain can spring traps,
/// but not while he talks. The players swap roles every time it's played.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in LairView. Between them goes a
/// LairState, which is also what online play sends, so the joiner draws the lair itself. The models, the light in them and
/// the way everybody moves are made in Blender: see Art/Monologue.
/// </summary>
public class Monologue : Scenario
{
    public override string Title => "The Monologue";
    public override Briefing Briefing => new Briefing
    {
        View = "Side view",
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

    const float Dt = 1f / 60f;

    static int lastHero = -1;    // so the roles swap every time
    static Monologue current;    // owns the pictures that are let go below

    int hero = -1; // which player it is; the online joiner's copy learns it from the state
    LairSim sim;   // null for the joiner
    Brain brain;
    LairStream stream;
    LairView view;
    readonly LairState now = new LairState(), before = new LairState(), after = new LairState();
    readonly Pad[] pads = new Pad[2]; // the hero's, the villain's
    float leftover, over;
    float[] sent;
    bool ended;

    /// <summary>Who is who, and what they're after.</summary>
    string Roles()
    {
        string save = "get to the big red button and press it", doom = "finish your evil speech first";
        if (hero < 0) return $"One of you is the hero: {save}. The other is the villain: {doom}.";
        int me = GameManager.LocalPlayer;
        if (me >= 0) return $"You are {UI.Colored(me == hero ? "the hero" : "the villain", UI.Accent)}: {(me == hero ? save : doom)}.";
        return $"{UI.Colored(Make.PlayerName(hero), Make.PlayerColors[hero])} is the hero: {save}. "
            + $"{UI.Colored(Make.PlayerName(1 - hero), Make.PlayerColors[1 - hero])} is the villain: {doom}.";
    }

    Briefing.Binding[] Keys()
    {
        var music = new Briefing.Binding("Music", "[M]", "[M]", "");
        if (hero < 0) return new[] { new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"), new Briefing.Binding("Action", "[Space]", "[Enter]", "[A]"), music };
        int villain = 1 - hero;
        return new[]
        {
            new Briefing.Binding("Run", "[A] [D]", "[Arrows]", "[Left stick]") { Only = hero },
            new Briefing.Binding("Jump, slide", "[W], [S]", "[Arrows]", "[Left stick]") { Only = hero },
            new Briefing.Binding("Punch, cool line", "[Space]", "[Enter]", "[A]") { Only = hero },
            new Briefing.Binding("Give speech", "Hold [Space]", "Hold [Enter]", "Hold [A]") { Only = villain },
            new Briefing.Binding("Pick a trap", "[A] [D]", "[Arrows]", "[Left stick]") { Only = villain },
            new Briefing.Binding("Trap (laser high), trap (laser low)", "[W], [S]", "[Arrows]", "[Left stick]") { Only = villain },
            music,
        };
    }

    public override void BuildWorld()
    {
        current = this;
        view = new LairView(transform);
        if (NetSession.Mode == NetSession.Role.Client)
        {
            stream = new LairStream();
            now.Take(new LairSim(1), 0, 0f, 0f); // the host's moments replace this one
            view.Update(now, 0f);
            view.Forget();
            return;
        }
        hero = lastHero < 0 ? Random.Range(0, 2) : 1 - lastHero;
        lastHero = hero;
        int seed = Random.Range(1, 1000000);
        sim = new LairSim(seed);
        if (Bot.Active) brain = new Brain(sim, hero == 1, Bot.Skill, seed + 1);
        before.Take(sim, hero, 0f, 0f); after.Take(sim, hero, 0f, 0f); now.Take(sim, hero, 0f, 0f);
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
        if (stream == null)
        {
            bool going = IsPlaying || HasResult;
            if (going) Run(dt);
            after.Take(sim, hero, over, going ? Time.timeScale : 0f);
            now.Blend(before, after, leftover / Dt);
        }
        else
        {
            if (!stream.Sample(now, dt)) return; // nothing from the host yet
            hero = now.HeroIs;
        }
        view.Update(now, dt);
        base.Update();
    }

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            int p = i == 0 ? hero : 1 - hero;
            if (sim.Outcome != 0) { pads[i] = default; continue; }
            pads[i].Move = new Vector2(Controls.Horizontal(p), Controls.Vertical(p));
            pads[i].Act = Controls.ActionHeld(p);
            pads[i].Hit |= Controls.ActionPressed(p);
        }
        for (leftover += dt; leftover >= Dt; leftover -= Dt)
        {
            if (brain != null) pads[hero == 1 ? 0 : 1] = brain.Think(Dt);
            before.Take(sim, hero, over, 1f);
            int heard = sim.MomentCount;
            sim.Step(pads[0], pads[1], Dt);
            for (int i = 0; i < 2; i++) pads[i].Hit = false;
            if (sim.Outcome != 0) over += Dt;
            for (int i = heard; i < sim.MomentCount; i++)
            {
                var kind = sim.Moments[i % LairSim.Kept].Kind;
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
        if (over < (sim.Outcome == 2 ? 5f : sim.Late ? 3.4f : 4.6f)) return;
        ended = true;
        DeclareWinner(sim.Outcome == 1 ? hero : 1 - hero);
    }

    public override float[] HudData() => sent = after.Write(sent);
    public override void Mirrored(float[] data) => stream?.Add(data);
    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
