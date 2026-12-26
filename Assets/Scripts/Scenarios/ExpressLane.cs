using Mart;
using Mart.Sim;
using UnityEngine;

/// <summary>
/// Third-person race through a supermarket: two shopping lists, two carts, three registers. Whoever stands at a register
/// first with everything on their list in the cart wins. Hard knocks throw things back out.
///
/// The game itself is in Mart/Sim/ (no scene objects, 60 steps a second); everything on screen is in Mart/MartView. Between
/// them goes a MartState, which is also what online play sends, so the joiner draws the shop itself. The models are made in
/// Blender: see Art/Mart.
/// </summary>
public class ExpressLane : Scenario
{
    public override string Title => "Express Lane";
    public override Briefing Briefing => new Briefing
    {
        View = "Third person",
        Goal = "Get everything on your list, then pay at a register. First one through wins.",
        TimeUp = "Fullest cart wins",
        Rules = new[]
        {
            ("Your list", "Ten things. The number is the aisle."),
            ("Take", "Drive up to a shelf. Signs show what you need."),
            ("Register", "Stay in the lane until all is scanned, or start again."),
            ("Ride", "Jump on your cart: fast, but tiring and hard to steer."),
            ("Crash", "Hit a shelf or get rammed, and things fall out."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Push, turn, back up", "[W] [A] [S] [D]", "[Arrows]", "[Stick] [RT] [LT]"),
            new Briefing.Binding("Take", "[E] or [Space]", "[Right Ctrl] or [Enter]", "[X]"),
            new Briefing.Binding("Ride the cart", "Hold [Left Shift]", "Hold [Right Shift]", "Hold [A]"),
            new Briefing.Binding("Music", "[M]", "[M]", ""),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 1f; // nothing here casts any: the light is all worked out beforehand

    const float Dt = 1f / 60f;

    MartSim sim; // null for the joiner
    Brain brain;
    MartStream stream;
    MartView view;
    readonly MartState now = new MartState();
    readonly MartState before = new MartState(), after = new MartState(); // the last two steps
    readonly Pad[] pads = new Pad[2], held = new Pad[2];
    float leftover;
    float[] sent;
    bool ended;

    public override void BuildWorld()
    {
        view = new MartView(transform);
        if (NetSession.Mode == NetSession.Role.Client) { stream = new MartStream(); return; }

        sim = new MartSim(Random.Range(1, 1000000));
        if (Bot.Active) brain = new Brain(sim, 1, Bot.Skill, Random.Range(1, 1000000));
        before.Take(sim, 0f);
        after.Take(sim, 0f);
        now.Take(sim, 0f);
        view.Update(now, 0f);
    }

    protected override void Update()
    {
        if (view == null) return;
        // Long hitches slow the game down rather than sending carts through shelves.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            bool going = IsPlaying || HasResult;
            if (going) Run(dt);
            after.Take(sim, going ? Time.timeScale : 0f);
            now.Blend(before, after, leftover / Dt); // screens are often quicker than the rules: the moment in between
        }
        else if (!stream.Sample(now, dt)) return;
        view.Update(now, dt);
        base.Update();
    }

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            if (sim.Outcome != 0) { pads[i] = held[i] = default; continue; }
            var d = Controls.Drive(i);
            held[i] = new Pad { Steer = d.Steer, Gas = d.Gas, Brake = d.Brake, Ride = d.Boost, Grab = d.Item || d.Drift };
            var p = held[i];
            p.Grab |= pads[i].Grab; // whatever was tapped since the last step still counts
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

    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // the rules decide what happens when it runs out: see MartSim
        if (sim.Outcome == 0 || ended) return;
        ended = true;
        SlowMo.Play(0.4f, 0.6f);
        DeclareWinner(sim.Outcome == 3 ? -1 : sim.Outcome - 1);
    }

    public override float[] HudData() => sent = after.Write(sent);
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);

    void OnDestroy()
    {
        view?.Close();
        Resources.UnloadUnusedAssets();
    }
}
