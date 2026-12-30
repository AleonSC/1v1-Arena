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
        View = "Naval Combat",
        Goal = "Sink the other ship. Steer, shoot or bail: one at a time.",
        TimeUp = "Less water in the ship wins",
        Rules = new[]
        {
            ("Wheel", "It stays how you leave it. Set a course, then run to the guns."),
            ("Guns", "They only reload while you stand there. Spam the shoot button to load faster."),
            ("Aim", "Shots drop. Put the distance mark on their hull, a little ahead."),
            ("Holes", "They never close. Low ones leak fastest."),
            ("Bail", "Stand in the water, scoop and throw. A full ship sinks."),
        },
        Controls = new[]
        {
            Briefing.Look,
            new Briefing.Binding("Walk", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Switch wheel / guns", "[Right click] or [E]", "[LT]"),
            new Briefing.Binding("Let go / take hold", "[Space]", "[A]"),
            new Briefing.Binding("Wheel: steer, sail", "[A] [D], [W] [S]", "[Left stick]"),
            new Briefing.Binding("Shoot", "[Click]", "[RT]"),
            new Briefing.Binding("Scoop (let go: throw)", "Hold [Click]", "Hold [RT]"),
            new Briefing.Binding("Music", "[M]", ""),
        },
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 70f;
    public override bool ShowsClock => false; // it has its own: see ShipHud

    const float Dt = 1f / 60f;
    /// <summary>How long everyone watches a ship go down before the round is called.</summary>
    const float Watch = 2.4f;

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

    void OnDestroy() { ShipPens.Forget(); Resources.UnloadUnusedAssets(); }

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
        bool stepped = false;
        for (leftover += dt; leftover >= Dt; leftover -= Dt)
        {
            if (brain != null && sim.Outcome == 0) pads[1] = brain.Think(Dt);
            before.Take(sim, Time.timeScale);
            sim.Step(pads[0], pads[1], Dt);
            held.CopyTo(pads, 0);
            stepped = true;
        }
        // What the rules have seen is done with. If it lingered, they'd miss the short gaps between quick clicks.
        if (stepped) pads[0] = pads[1] = default;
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
    public override Vector2 Unturned => pads[1].Look;
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
