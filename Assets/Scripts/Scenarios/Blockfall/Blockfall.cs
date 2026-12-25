using Fall;
using Fall.Sim;
using UnityEngine;

/// <summary>
/// Two people at the bottom of a shaft that is being filled with blocks two metres across, as in the puzzle everybody knows: run,
/// climb, kick off walls, and don't be underneath. Every level they come faster. Whoever is the last one standing wins.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in FallView. Between them goes a
/// FallState, which is also what online play sends, so the joiner draws the pit itself. The models are made in Blender: see
/// Art/Blockfall.
/// </summary>
public class Blockfall : Scenario
{
    public override string Title => "Blockfall";
    public override Briefing Briefing => new Briefing
    {
        View = "First person",
        Goal = "Giant blocks fall into the pit, faster every level. Climb what has landed, stay out from under the rest, and outlive your rival.",
        Rules = new[]
        {
            ("Marks", "A square closes in where a block will land. When it's full, the block is there."),
            ("Parkour", "Jump at an edge to climb it. Run along walls and kick off them."),
            ("Shove", "Push your rival under a block, or off a ledge."),
            ("Rows", "A full row vanishes, and everything above it drops."),
            ("Hiding", "Roofs give way after a few seconds. Walled in? Kick a block three times."),
            ("Gold block", "Grab it to drop a piece of your own wherever you aim."),
        },
        Controls = new[]
        {
            Briefing.Look,
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Jump, climb, wall kick", "[Space]", "[Right Shift]", "[A]"),
            new Briefing.Binding("Dash", "[C] or [Q]", "[H] or [P]", "[B]"),
            new Briefing.Binding("Shove, kick a block", "[Click]", "[Enter]", "[RT]"),
            new Briefing.Binding("Aim your piece, let go to drop", "Hold [Right click]", "Hold [O]", "Hold [LT]"),
            new Briefing.Binding("Music on/off", "[M]", "[M]", ""),
        },
    };
    public override bool UsesMouse => true;
    public override bool Endless => true;
    public override bool BuiltByJoiner => true;

    const float Dt = 1f / 60f;
    /// <summary>How long everyone looks at who is left before the round is called.</summary>
    const float Watch = 2.6f;

    static Blockfall current; // owns the render settings below
    static float oldShadowDistance;

    FallSim sim; // null for the joiner
    Brain brain;
    FallStream stream;
    FallView view;
    int seed;
    readonly FallState now = new FallState();
    readonly FallState before = new FallState(), after = new FallState(); // the last two steps
    readonly Pad[] pads = new Pad[2], held = new Pad[2];
    readonly float[] scratch = FallState.Scratch;
    float[] sent;
    float leftover, over;
    bool stepped; // since the hands were last read

    public override void BuildWorld()
    {
        if (current == null) oldShadowDistance = QualitySettings.shadowDistance;
        current = this;
        QualitySettings.shadowDistance = 34f;
        view = new FallView(transform);
        if (NetSession.Mode == NetSession.Role.Client) { stream = new FallStream(); return; }

        seed = Random.Range(1, 1000000);
        sim = new FallSim(seed);
        if (Bot.Active) brain = new Brain(sim, 1, Bot.Skill, seed + 1);
        before.Take(sim, seed, 0f);
        after.Take(sim, seed, 0f);
        now.Take(sim, seed, 0f);
        view.Update(now, 0f);
    }

    void OnDestroy()
    {
        if (current != this) return; // the next one has already been set up
        current = null;
        QualitySettings.shadowDistance = oldShadowDistance;
        Resources.UnloadUnusedAssets();
    }

    protected override void Update()
    {
        if (view == null) return;
        // Long hitches slow the game down rather than dropping blocks through people.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            if (IsPlaying || HasResult) Run(dt);
            else { sim.Idle(dt); before.Take(sim, seed, Time.timeScale); after.Take(sim, seed, Time.timeScale); }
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
            held[i] = new Pad { Move = f.Move, Aim = f.Aim, JumpHeld = f.JumpHeld };
            var p = held[i];
            // Whatever was tapped or turned since the last step still counts.
            p.Look = pads[i].Look + f.Look;
            p.Jump = pads[i].Jump || f.Jump;
            p.Shove = pads[i].Shove || f.Fire;
            p.Dash = pads[i].Dash || f.Crouch || f.Extra;
            p.Aim |= pads[i].Aim;
            pads[i] = p;
        }
        stepped = false;
        for (leftover += dt; leftover >= Dt; leftover -= Dt)
        {
            stepped = true;
            if (brain != null && sim.Outcome == 0) pads[1] = brain.Think(Dt);
            before.Take(sim, seed, Time.timeScale);
            sim.Step(pads[0], pads[1], Dt);
            after.Take(sim, seed, Time.timeScale);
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
            if (i == 0 || brain == null) FallView.Turn(now.Runners[i], after.Runners[i], pads[i].Look);
    }

    protected override void Tick()
    {
        if (sim != null && sim.Outcome != 0 && over > Watch) DeclareWinner(sim.Outcome == 3 ? -1 : sim.Outcome - 1);
    }

    static readonly float[] alone = new float[1];
    /// <summary>Only somebody online needs to be told.</summary>
    public override float[] HudData() => sim == null || NetSession.Mode != NetSession.Role.Host ? alone : sent = after.Write(sent, scratch);
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
