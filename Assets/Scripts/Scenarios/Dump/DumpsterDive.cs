using Dump;
using Dump.Sim;
using UnityEngine;

/// <summary>
/// Two people thrown into a pit full of rubbish. Five bananas are buried in it, and whoever burns three of them wins: dig one
/// out, carry it to the incinerator and press the button, while the other one throws tellies.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in DumpView. Between them goes a
/// DumpState, which is also what online play sends, so the joiner draws the pit itself. The models are made in Blender: see
/// Art/Dump.
/// </summary>
public class DumpsterDive : Scenario
{
    public override string Title => "Dumpster Dive";
    public override Briefing Briefing => new Briefing
    {
        View = "First person",
        Goal = "Five bananas are buried in the rubbish. Dig one out, carry it to the incinerator and press the button. First to burn three wins.",
        TimeUp = "Whoever has burnt more bananas wins",
        Rules = new[]
        {
            ("Bananas", "Deep in the heaps. Flies buzz over them: look and listen."),
            ("Grabbing", "Things stay in your hand only while you hold the button."),
            ("Throwing", "The longer you aim, the farther it flies. Heavy things knock people over."),
            ("Holding on", "Up close, grab your rival to slow them down."),
            ("Punching", "Arms make them drop things, legs make them stumble."),
            ("Held?", "Punch the arm that holds you a few times, or grab them back."),
            ("Incinerator", "Whoever presses gets what's in it, so guard yours. It spits out the peel."),
        },
        Controls = new[]
        {
            Briefing.Look,
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Grab and keep hold", "Hold [Right click]", "Hold [O]", "Hold [LT]"),
            new Briefing.Binding("Aim, let go to throw", "Hold [Click]", "Hold [Enter]", "Hold [RT]"),
            new Briefing.Binding("Punch, press the button", "[Click]", "[Enter]", "[RT]"),
            new Briefing.Binding("Jump", "[Space]", "[Right Shift]", "[A]"),
            new Briefing.Binding("Run", "Hold [Left Shift]", "Keep holding [Right Shift]", "Keep holding [A]"),
            new Briefing.Binding("Music on/off", "[M]", "[M]", ""),
        },
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const float Dt = 1f / 60f;
    /// <summary>How long everyone watches the last banana burn before the round is called.</summary>
    const float Watch = 2.2f;

    static DumpsterDive current; // owns the render settings below
    static float oldShadowDistance;

    DumpSim sim; // null for the joiner
    Brain brain;
    DumpStream stream;
    DumpView view;
    readonly DumpPost post = new DumpPost();
    readonly DumpState now = new DumpState();
    readonly DumpState before = new DumpState(), after = new DumpState(); // the last two steps
    readonly Pad[] pads = new Pad[2], held = new Pad[2];
    float leftover, over;
    bool stepped; // since the hands were last read

    public override void BuildWorld()
    {
        if (current == null) oldShadowDistance = QualitySettings.shadowDistance;
        current = this;
        QualitySettings.shadowDistance = 42f;
        view = new DumpView(transform);
        if (NetSession.Mode == NetSession.Role.Client) { stream = new DumpStream(DumpLook.Piles); return; }

        int seed = Random.Range(1, 1000000);
        sim = new DumpSim(DumpLook.Pit, DumpLook.Piles, seed);
        if (Bot.Active) brain = new Brain(sim, 1, Bot.Skill, seed + 1);
        before.Take(sim, 0f);
        after.Take(sim, 0f);
        now.Take(sim, 0f);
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
        // Long hitches slow the game down rather than sending tellies through people.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            if (IsPlaying || HasResult) Run(dt);
            else { sim.Idle(dt); before.Take(sim, Time.timeScale); after.Take(sim, Time.timeScale); }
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
            held[i] = new Pad { Move = f.Move, Grab = f.Aim, Hit = f.Fire, Jump = f.JumpHeld, Run = f.Sprint };
            var p = held[i];
            // Whatever was tapped or turned since the last step still counts.
            p.Look = pads[i].Look + f.Look;
            p.Hit |= pads[i].Hit;
            p.Grab |= pads[i].Grab;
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
            if (i == 0 || brain == null) DumpView.Turn(now.Divers[i], after.Divers[i], pads[i].Look);
    }

    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // the rules decide what happens when it runs out: see DumpSim
        if (sim.Outcome != 0 && over > Watch) DeclareWinner(sim.Outcome == 3 ? -1 : sim.Outcome - 1);
    }

    static readonly float[] alone = new float[1];
    /// <summary>Only somebody online needs to be told.</summary>
    public override float[] HudData() => sim == null || NetSession.Mode != NetSession.Role.Host ? alone : post.Write(after, sim.Heap);
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
