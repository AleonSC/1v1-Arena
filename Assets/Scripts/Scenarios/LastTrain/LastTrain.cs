using System.Collections.Generic;
using Train;
using Train.Sim;
using UnityEngine;

/// <summary>
/// A gunfight on the roof of a moving train, in turns: both pick three moves in secret, and then all three play out at the same time.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in TrainView. Between them goes a
/// TrainState, which is also what online play sends, so the joiner draws the desert itself. The models are made in Blender: see
/// Art/LastTrain.
/// </summary>
public class LastTrain : Scenario
{
    public override string Title => "Last Train";
    public override Briefing Briefing => new Briefing
    {
        View = "Turn-Based Duel",
        Goal = "Hit your rival three times.",
        TimeUp = "Most hearts wins. Tied? Next hit",
        Rules = new[]
        {
            ("Turns", "Both pick three moves in secret. Then they play out together."),
            ("Beats", "Shoot beats kick, kick beats duck, duck beats shoot."),
            ("One bullet", "Duck to reload. You both see who's loaded."),
            ("Switch side", "Dodges a shot or a kick, once a turn."),
            ("Tunnel", "On the marked move, duck or kick, or it hits you."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Shoot", "[Space]", "[A]"),
            new Briefing.Binding("Duck and load", "[S]", "[Left stick]"),
            new Briefing.Binding("Step in, kick (up close)", "[W]", "[Left stick]"),
            new Briefing.Binding("Switch side", "[A] [D]", "[Left stick]"),
            new Briefing.Binding("Music", "[M]", ""),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool ShowsClock => false; // it hangs on a bill of its own: see TrainHud
    // What there is to see before the round: see TrainIntro.
    public override float IntroSeconds => TrainIntro.End;
    public override bool IntroEndsInBlack => true;
    public override void DrawOpening() => view?.DrawIntro();

    const float Dt = 1f / 60f;
    static readonly (int Button, Move Move)[] buttons = { (Controls.Action, Move.Shoot), (Controls.Down, Move.Duck), (Controls.Up, Move.Kick), (Controls.Left, Move.Switch), (Controls.Right, Move.Switch) };

    static LastTrain current; // the newest one

    TrainSim sim; // null for the joiner
    Brain brain;
    TrainStream stream;
    TrainView view;
    readonly TrainState now = new TrainState();
    readonly TrainState before = new TrainState(), after = new TrainState(); // the last two steps
    readonly Queue<Move>[] picks = { new Queue<Move>(), new Queue<Move>() };
    float leftover;
    float[] sent;
    bool ended;

    public override void BuildWorld()
    {
        current = this;
        view = new TrainView(transform);
        if (NetSession.Mode == NetSession.Role.Client)
        {
            stream = new TrainStream();
            now.Take(new TrainSim(1), 0f); // something to look at until the host is heard
            view.Update(now, 0f);
            return;
        }

        int seed = Random.Range(1, 1000000);
        sim = new TrainSim(seed);
        if (Bot.Active) brain = new Brain(sim, 1, Bot.Skill, seed + 1);
        before.Take(sim, 0f);
        after.Take(sim, 0f);
        now.Take(sim, 0f);
        view.Update(now, 0f);
    }

    void OnDestroy()
    {
        view?.Free();
        if (current != this) return; // the next one has already been set up
        current = null;
        Resources.UnloadUnusedAssets();
    }

    protected override void Update()
    {
        if (view == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            bool going = IsPlaying || HasResult; // whoever lost still has a way to go
            if (going) Run(dt);
            after.Take(sim, going ? Time.timeScale : 0f);
            now.Blend(before, after, leftover / Dt); // screens are often quicker than the rules
        }
        else if (!stream.Sample(now, dt)) return;
        view.IntroAt = IntroAt;
        view.Update(now, dt);
        base.Update();
    }

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            if (sim.Stage != Stage.Plan || !IsPlaying) { picks[i].Clear(); continue; }
            if (i == 1 && brain != null) continue;
            foreach (var (button, move) in buttons) if (Controls.Pressed(i, button)) picks[i].Enqueue(move);
        }
        for (leftover += dt; leftover >= Dt; leftover -= Dt)
        {
            before.Take(sim, 1f);
            int heard = sim.MomentCount;
            Move Next(int i) => i == 1 && brain != null ? brain.Think(Dt) : picks[i].Count > 0 ? picks[i].Dequeue() : Move.None;
            sim.Step(Next(0), Next(1), Dt);
            for (; heard < sim.MomentCount; heard++)
                switch (sim.Moments[heard % TrainSim.Kept].Kind)
                {
                    case Happening.Shot: SlowMo.Play(0.25f, 0.4f); break;
                    case Happening.Clash: SlowMo.Play(0.2f, 0.2f); break;
                    case Happening.Hurt: SlowMo.Play(0.2f, 0.22f); break;
                    case Happening.Over: SlowMo.Play(0.35f, 0.9f); break;
                }
        }
    }

    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // the rules decide what happens when it runs out: see TrainSim
        if (sim.Outcome == 0 || ended || sim.Over < Rules.FallTime) return;
        ended = true;
        DeclareWinner(sim.Outcome - 1);
    }

    // What the host has picked stays on the host's machine until it plays out.
    public override float[] HudData() => sent = after.Write(sent, true);
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
