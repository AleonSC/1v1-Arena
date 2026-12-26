using FloorIsLava;
using FloorIsLava.Sim;
using UnityEngine;

/// <summary>
/// Third-person parkour race through a house whose floor is lava: from the bedroom, over furniture, lamps, banisters, a toy
/// train and a stove, to the couch in the living room. Whoever sits down first wins. Burning only costs time; cushions can be
/// stood on, or thrown at the other one.
///
/// The game itself is in Lava/Sim/ (no scene objects, 60 steps a second); everything on screen is in Lava/LavaView. Between
/// them goes a LavaState, which is also what online play sends, so the joiner draws the race itself. The models are made in
/// Blender: see Art/Lava. The players are the kids from the living room, in what they wear there.
/// </summary>
public class TheFloorIsLava : Scenario
{
    public override string Title => "The Floor Is Lava";
    public override Briefing Briefing => new Briefing
    {
        View = "Third person",
        Goal = "Get from your bed to the couch without touching the floor. First on the couch wins.",
        TimeUp = "Whoever got further wins",
        Rules = new[]
        {
            ("The floor", $"Burns. You lose {Rules.BurnTime + 0.6f:0} seconds and go back to where you last stood."),
            ("Ledges", "Jump against one and you climb up."),
            ("Lamps, plane, fan", "Jump at them to hang on. Jump again to let go."),
            ("Cushions", "Walk over one to pick it up. Thrown on lava it floats a while. Thrown at your rival it knocks them over."),
            ("Shoving", "Without a cushion, throw shoves whoever is in front of you."),
            ("Things that help", "Beds and the couch bounce, banisters slide, the train takes you along."),
        },
        Controls = new[]
        {
            Briefing.Look, Briefing.Move,
            new Briefing.Binding("Jump, let go", "[Space]", "[Right Shift]", "[A]"),
            new Briefing.Binding("Throw, shove", "[Click]", "[Enter]", "[RT]"),
        },
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const float Dt = 1f / 60f;

    LavaSim sim; // null for the joiner
    Brain brain;
    LavaStream stream;
    LavaView view;
    LavaState now, before, after; // what is shown, and the last two steps
    readonly Pad[] pads = new Pad[2], held = new Pad[2];
    readonly bool[] pressed = new bool[2];
    float leftover;
    float[] sent;
    bool ended;

    public override void BuildWorld()
    {
        view = new LavaView(transform);
        now = new LavaState(view.Plan);
        if (NetSession.Mode == NetSession.Role.Client) { stream = new LavaStream(view.Plan); return; }

        before = new LavaState(view.Plan);
        after = new LavaState(view.Plan);
        sim = new LavaSim();
        if (Bot.Active) brain = new Brain(sim, 1, Bot.Skill, Random.Range(1, 1000000));
        before.Take(sim, 0f);
        after.Take(sim, 0f);
        now.Take(sim, 0f);
        view.Update(now, 0f);
    }

    protected override void Update()
    {
        if (view == null) return;
        // Long hitches slow the game down rather than sending people through the furniture.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            bool going = IsPlaying || HasResult;
            if (going) Run(dt);
            after.Take(sim, going ? Time.timeScale : 0f);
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
            var f = Controls.Fps(i);
            held[i] = new Pad { Move = f.Move, Hold = f.JumpHeld };
            var p = held[i];
            // Whatever was tapped or turned since the last step still counts.
            p.Look = pads[i].Look + f.Look;
            p.Jump = f.Jump || pads[i].Jump;
            p.Act = f.Fire && !pressed[i] || pads[i].Act;
            pressed[i] = f.Fire;
            pads[i] = p;
        }
        for (leftover += dt; leftover >= Dt; leftover -= Dt)
        {
            if (brain != null && sim.Outcome == 0) pads[1] = brain.Think(Dt);
            before.Take(sim, 1f);
            sim.Step(pads[0], pads[1], Dt);
            held.CopyTo(pads, 0);
        }
    }

    /// <summary>Screens are often quicker than the rules: shows the moment in between the last two steps.</summary>
    void Between()
    {
        now.Blend(before, after, leftover / Dt);
        if (sim.Outcome != 0) return;
        for (int i = 0; i < 2; i++)
        {
            if (i == 1 && brain != null) continue;
            // Turning doesn't wait for that.
            now.Kids[i].Yaw = after.Kids[i].Yaw + pads[i].Look.x;
            now.Kids[i].Pitch = Mathf.Clamp(after.Kids[i].Pitch + pads[i].Look.y, -35f, 40f);
        }
    }

    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // the rules decide what happens when it runs out: see LavaSim
        if (sim.Outcome == 0 || ended) return;
        ended = true;
        SlowMo.Play(0.4f, 0.6f);
        DeclareWinner(sim.Outcome == 3 ? -1 : sim.Outcome - 1);
    }

    public override float[] HudData() => sent = after.Write(sent);
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) { if (sim != null || stream?.Newest != null) view?.DrawHud(now); }

    void OnDestroy()
    {
        LavaLook.Off();
        Resources.UnloadUnusedAssets();
    }
}
