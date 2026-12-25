using Rainbow;
using Rainbow.Sim;
using UnityEngine;

/// <summary>
/// Third-person race over floating islands: two carriers, two courses side by side, a sack of gold each, held overhead. The
/// sack and every coin in it are simulated, so rough handling spills them. Most gold in the pot at the end of the rainbow wins.
///
/// The game itself is in Rainbow/Sim/ (no scene objects, 60 steps a second); everything on screen is in Rainbow/RainView.
/// Between them goes a RainState, which is also what online play sends, so the joiner draws the race itself. The models are
/// made in Blender: see Art/Rainbow.
/// </summary>
public class RainbowsEnd : Scenario
{
    public override string Title => "Rainbow's End";
    public override Briefing Briefing => new Briefing
    {
        View = "Third person",
        Goal = "Carry your sack of gold to the pot at the end of the rainbow. Most gold in the pot wins.",
        TimeUp = "Whoever got further wins",
        Rules = new[]
        {
            ("Spilling", "The sack swings, and coins fly out. Turn, start and stop gently."),
            ("Holding tight", "Closes the sack for landings, knocks and wind. You go slower and can't jump."),
            ("Climbing", "Walk into ivy or the beanstalk. Jump lunges over bare rock."),
            ("Falling", $"Costs {Rules.FallToll} coins and takes you back to your last flag."),
            ("Coins on the ground", "Walk over them to pick them up."),
            ("First at the pot", $"+{Rules.FirstBonus} coins. The other one has {Rules.LastCall:0} seconds left."),
        },
        Controls = new[]
        {
            Briefing.Look, Briefing.Move,
            new Briefing.Binding("Jump, lunge", "[Space]", "[Right Shift]", "[A]"),
            new Briefing.Binding("Hold tight", "Hold [Click]", "Hold [Enter]", "Hold [RT]"),
            new Briefing.Binding("Watch your rival", "Hold [Right click]", "Hold [O]", "Hold [LT]"),
        },
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const float Dt = 1f / 60f;

    RainbowSim sim; // null for the joiner
    Brain brain;
    RainStream stream;
    RainView view;
    readonly RainState now = new RainState();
    readonly RainState before = new RainState(), after = new RainState(); // the last two steps
    readonly Pad[] pads = new Pad[2], held = new Pad[2];
    float leftover;
    float[] sent;
    bool ended;

    public override void BuildWorld()
    {
        view = new RainView(transform);
        if (NetSession.Mode == NetSession.Role.Client) { stream = new RainStream(); return; }

        sim = new RainbowSim();
        if (Bot.Active) brain = new Brain(sim, 1, Bot.Skill, Random.Range(1, 1000000));
        before.Take(sim, 0f);
        after.Take(sim, 0f);
        now.Take(sim, 0f);
        view.Update(now, 0f);
    }

    protected override void Update()
    {
        if (view == null) return;
        // Long hitches slow the game down rather than sending people through the ground.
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
            held[i] = new Pad { Move = f.Move, Hug = f.Fire, Glance = f.Aim };
            var p = held[i];
            // Whatever was tapped or turned since the last step still counts.
            p.Look = pads[i].Look + f.Look;
            p.Jump = f.Jump || pads[i].Jump;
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
            now.Carriers[i].Yaw = after.Carriers[i].Yaw + pads[i].Look.x;
            now.Carriers[i].Pitch = Mathf.Clamp(after.Carriers[i].Pitch + pads[i].Look.y, -35f, 40f);
        }
    }

    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // the rules decide what happens when it runs out: see RainbowSim
        if (sim.Outcome == 0 || ended) return;
        ended = true;
        SlowMo.Play(0.4f, 0.6f);
        DeclareWinner(sim.Outcome == 3 ? -1 : sim.Outcome - 1);
    }

    public override float[] HudData() => sent = after.Write(sent);
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);

    void OnDestroy() => Resources.UnloadUnusedAssets();
}
