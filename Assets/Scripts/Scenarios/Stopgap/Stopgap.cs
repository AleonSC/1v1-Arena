using Gap;
using Gap.Sim;
using UnityEngine;

/// <summary>
/// Two people in a hurry on the wrong side of a canyon. The only outhouse for fifty miles is on the other side, and between
/// them and it stand three rocks and a lot of junk. They lay planks, logs and ladders from rock to rock, tape doors together,
/// throw sofas at each other, and whoever shuts the door behind them first wins.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second), with a small physics engine of its own (Sim/World.cs):
/// what tips, tips by its weight. Everything on screen is in GapView. Between them goes a GapState, which is also what online
/// play sends, so the joiner draws the canyon itself. The models are made in Blender: see Art/Stopgap.
/// </summary>
public class Stopgap : Scenario
{
    public override string Title => "Stopgap";
    public override Briefing Briefing => new Briefing
    {
        View = "First person",
        Goal = "You have to go! Bridge the canyon with junk. First to shut the outhouse door wins.",
        TimeUp = "Furthest across wins",
        Rules = new[]
        {
            ("Bridges", "Hold something long near the edge and look at the next rock. Green: let go."),
            ("Too short?", "Look at something else and tape it on. The widest gap needs that."),
            ("Odd junk", "Mattresses and tyres bounce you across. Small things fly far."),
            ("Planks and ladders", "They wear out in the end, unless there is tape on them."),
            ("Rude", "Throw things at your rival, shove them, or take their bridge."),
        },
        Controls = new[]
        {
            Briefing.Look,
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Small steps", "Hold [C]", "Hold [H]", "Hold [B]"),
            new Briefing.Binding("Pick up, put down", "[Click]", "[Enter]", "[RT]"),
            new Briefing.Binding("Throw (hold), shove", "[Right click]", "[O]", "[LT]"),
            new Briefing.Binding("Turn it", "[R]", "[U]", "[X]"),
            new Briefing.Binding("Tape something to it", "[Q]", "[P]", "[Y]"),
            new Briefing.Binding("Jump", "[Space]", "[Right Shift]", "[A]"),
            new Briefing.Binding("Music", "[M]", "[M]", ""),
        },
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 48f;

    const float Dt = 1f / 60f;
    /// <summary>How long everyone looks at the shut door before the round is called.</summary>
    const float Watch = 2.6f;

    GapSim sim; // null for the joiner
    Brain brain;
    GapStream stream;
    GapView view;
    readonly GapState now = new GapState();
    readonly GapState before = new GapState(), after = new GapState(); // the last two steps
    readonly Pad[] pads = new Pad[2], held = new Pad[2];
    float leftover, over;
    bool stepped; // since the hands were last read

    public override void BuildWorld()
    {
        view = new GapView(transform);
        if (NetSession.Mode == NetSession.Role.Client) { stream = new GapStream(); return; }

        int seed = Random.Range(1, 1000000);
        sim = new GapSim(seed);
        if (Bot.Active) brain = new Brain(sim, 1, Bot.Skill, seed + 1);
        before.Take(sim, 0f);
        after.Take(sim, 0f);
        now.Take(sim, 0f);
        view.Update(now, 0f);
    }

    void OnDestroy() => Resources.UnloadUnusedAssets();

    protected override void Update()
    {
        if (view == null) return;
        // Long hitches slow the game down rather than sending sofas through people.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            if (IsPlaying || HasResult) Run(dt);
            else { sim.Idle(Mathf.Clamp(dt, 0.001f, Dt)); before.Take(sim, Time.timeScale); after.Take(sim, Time.timeScale); }
            Between();
        }
        else if (!stream.Sample(now, dt)) return;
        view.Update(now, dt, stream?.Newest);
        base.Update();
    }

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            if (sim.Outcome != 0) { pads[i] = held[i] = default; continue; }
            if (stepped) pads[i] = default; // all of that has been dealt with
            var f = Controls.Fps(i);
            held[i] = new Pad { Move = f.Move, Grab = f.Fire, Throw = f.Aim, Turn = f.Reload, Tape = f.Extra, Jump = f.JumpHeld, Run = !f.Crouch };
            var p = held[i];
            // Whatever was tapped or turned since the last step still counts.
            p.Look = pads[i].Look + f.Look;
            p.Grab |= pads[i].Grab;
            p.Throw |= pads[i].Throw;
            p.Turn |= pads[i].Turn;
            p.Tape |= pads[i].Tape;
            p.Jump |= f.Jump || pads[i].Jump;
            pads[i] = p;
        }
        stepped = false;
        for (leftover += dt; leftover >= Dt; leftover -= Dt)
        {
            stepped = true;
            if (brain != null && sim.Outcome == 0) pads[1] = brain.Think(Dt);
            before.Take(sim, Time.timeScale);
            sim.Step(pads[0], pads[1], Dt);
            after.Take(sim, Time.timeScale);
            held.CopyTo(pads, 0);
        }
        if (sim.Outcome != 0) over += dt;
    }

    /// <summary>Screens are often quicker than the rules: shows the moment in between the last two steps.</summary>
    void Between()
    {
        now.Blend(before, after, leftover / Dt);
        if (sim.Outcome != 0) return;
        // Looking about doesn't wait for that.
        for (int i = 0; i < 2; i++)
            if (i == 0 || brain == null) GapView.Turn(now.Men[i], after.Men[i], pads[i].Look);
    }

    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // the rules decide what happens when it runs out: see GapSim
        if (sim.Outcome != 0 && over > Watch) DeclareWinner(sim.Outcome == 3 ? -1 : sim.Outcome - 1);
    }

    static readonly float[] alone = new float[1];
    float[] sent;
    /// <summary>Only somebody online needs to be told.</summary>
    public override float[] HudData() => sim == null || NetSession.Mode != NetSession.Role.Host ? alone : sent = after.Write(sent);
    public override Vector2 Unturned => pads[1].Look;
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
