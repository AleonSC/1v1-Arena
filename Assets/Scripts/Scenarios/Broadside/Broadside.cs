using Ships;
using Ships.Sim;
using UnityEngine;

/// <summary>
/// A duel between two wooden ships with one sailor each. That sailor is at the wheel, at a gun or down in the waist with a
/// bucket, never two of those at once. Shots leave holes, holes let the sea in, and whoever is full first goes down.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in ShipView. Between them goes a
/// ShipState, which is also what online play sends, so the joiner draws the sea and the ships itself. The models are made in
/// Blender: see Art/Broadside.
/// </summary>
public class Broadside : Scenario
{
    public override string Title => "Broadside";
    public override Briefing Briefing => new Briefing
    {
        View = "First person",
        Goal = "Sink the other ship. You're alone on yours: steer, shoot or bail, one at a time.",
        TimeUp = "Whoever has less water in their ship wins",
        Rules = new[]
        {
            ("Wheel", "Rudder and sail stay how you leave them, so set a course before you run to the guns."),
            ("Guns", "Two on each side, all loaded. Reloading takes a moment, and only while you stand there."),
            ("Aiming", "Shots drop. Put the mark with their distance on their hull, a little ahead of them."),
            ("Holes", "They never close. The lower the hole, the faster it leaks."),
            ("Bucket", "Stand in the water, scoop and throw. It only buys time."),
            ("Water", "A full ship sails slowly, turns badly and sinks."),
            ("Squall", "In the last 40 seconds the sea comes in by itself."),
        },
        Controls = new[]
        {
            Briefing.Look,
            new Briefing.Binding("Walk", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Switch wheel / guns", "[Right click] or [E]", "[O]", "[LT]"),
            new Briefing.Binding("Let go / take hold", "[Space]", "[Right Shift]", "[A]"),
            new Briefing.Binding("At the wheel: steer, sail", "[A] [D], [W] [S]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Shoot", "[Click]", "[Enter]", "[RT]"),
            new Briefing.Binding("Scoop, let go to throw", "Hold [Click]", "Hold [Enter]", "Hold [RT]"),
            new Briefing.Binding("Music on/off", "[M]", "[M]", ""),
        },
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const float Dt = 1f / 60f;
    /// <summary>How long everyone watches a ship go down before the round is called.</summary>
    const float Watch = 2.4f;

    static Broadside current; // owns the render settings below
    static float oldShadowDistance;

    ShipSim sim; // null for the joiner
    Brain brain;
    ShipStream stream;
    ShipView view;
    readonly ShipState now = new ShipState();
    readonly ShipState before = new ShipState(), after = new ShipState(); // the last two steps
    readonly Pad[] pads = new Pad[2], held = new Pad[2];
    float leftover;
    float[] sent;

    public override void BuildWorld()
    {
        if (current == null) oldShadowDistance = QualitySettings.shadowDistance;
        current = this;
        QualitySettings.shadowDistance = 70f;
        view = new ShipView(transform);
        if (NetSession.Mode == NetSession.Role.Client) { stream = new ShipStream(); return; }

        int seed = Random.Range(1, 1000000);
        sim = new ShipSim(seed);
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
        // Long hitches slow the game down rather than sending shots through ships.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            if (IsPlaying || HasResult) Run(dt);
            else { sim.Idle(dt); before.Take(sim, Time.timeScale); }
            after.Take(sim, Time.timeScale);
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
            held[i] = new Pad { Move = f.Move, Fire = f.Fire, Use = f.JumpHeld, Swap = f.Aim };
            var p = held[i];
            // Whatever was tapped or turned since the last step still counts.
            p.Look = pads[i].Look + f.Look;
            p.Fire |= pads[i].Fire;
            p.Swap |= pads[i].Swap;
            p.Use |= f.Jump || pads[i].Use;
            pads[i] = p;
        }
        for (leftover += dt; leftover >= Dt; leftover -= Dt)
        {
            if (brain != null && sim.Outcome == 0) pads[1] = brain.Think(Dt);
            before.Take(sim, Time.timeScale);
            sim.Step(pads[0], pads[1], Dt);
            held.CopyTo(pads, 0);
        }
    }

    /// <summary>Screens are often quicker than the rules: shows the moment in between the last two steps.</summary>
    void Between()
    {
        now.Blend(before, after, leftover / Dt);
        if (sim.Outcome != 0) return;
        // Looking about doesn't wait for that.
        for (int i = 0; i < 2; i++)
            if (i == 0 || brain == null) ShipView.Turn(now.Ships[i], after.Ships[i], pads[i].Look);
    }

    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // the rules decide what happens when it runs out: see ShipSim
        if (sim.Outcome == 0) return;
        float down = Mathf.Max(sim.Ships[0].Sinking, sim.Ships[1].Sinking);
        if (down > 0f && down < Watch) return;
        DeclareWinner(sim.Outcome == 3 ? -1 : sim.Outcome - 1);
    }

    public override float[] HudData() => sent = after.Write(sent);
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
