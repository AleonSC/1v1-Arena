using Foresight;
using Pursuit;
using Pursuit.Sim;
using UnityEngine;

/// <summary>
/// Cops and robbers, in cars, in the rain. The robber stops in four gold rings for four bags and then has to get out of the city
/// by the tunnel, the bridge or the highway. The cop has three minutes to wreck them, to pin them down, or just to keep them in.
/// Each has three gadgets of their own. The players swap cars every time it's played.
///
/// The chase itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in GetawayView. Between them goes
/// a GetawayState. Online the whole chase is sent, and the joiner's machine runs its own a little ahead of it: see Sim/Online.cs.
/// The models are made in Blender: see Art/Getaway.
/// </summary>
public class Getaway : Scenario
{
    public override string Title => "Getaway";
    public override Briefing Briefing => new Briefing
    {
        View = "Behind your car",
        Goal = Roles(),
        TimeUp = "The cop wins",
        Rules = new[]
        {
            ("Bags", $"Stop in a gold ring for {Rules.LoadTime:0} seconds. After {Rules.Bags}, the ways out turn green."),
            ("Wrecked", "Ramming hurts the robber's car most. Walls and traffic hurt less."),
            ("Busted", $"Robber boxed in, cop beside them for {Rules.BustTime:0.#} seconds."),
            ("Nitro", "Drifts and near misses fill it up."),
            ("Out of sight", "The cop only knows where the robber was last seen."),
        },
        Controls = Keys(),
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const float Dt = 1f / 60f;

    static int lastCop = -1; // so the roles swap every time

    int cop = -1; // which player is the cop; the online joiner's copy learns it from the state
    ChaseSim sim; // null for the joiner
    CopBrain copBot;
    RobberBrain robberBot;
    Hands hands; // the host's, for the joiner's car
    ChaseFollower follower; // the joiner's
    GetawayStream stream; // for someone who only watches
    GetawayView view;
    readonly GetawayState now = new GetawayState();
    readonly Pedals[] pedals = new Pedals[2]; // the cop's, the robber's
    float leftover;
    int stride;
    bool ended;

    /// <summary>Who is who, and what they're after.</summary>
    string Roles()
    {
        string catch_ = "wreck the robber's car or box it in", run = $"grab {Rules.Bags} bags, then leave the city";
        if (cop < 0) return $"One of you is the cop: {catch_}. The other is the robber: {run}.";
        int me = GameManager.LocalPlayer;
        if (me >= 0) return $"You are {UI.Colored(me == cop ? "the cop" : "the robber", UI.Accent)}: {(me == cop ? catch_ : run)}.";
        return $"{UI.Colored(Make.PlayerName(cop), Make.PlayerColors[cop])} is the cop: {catch_}. "
            + $"{UI.Colored(Make.PlayerName(1 - cop), Make.PlayerColors[1 - cop])} is the robber: {run}.";
    }

    Briefing.Binding[] Keys()
    {
        var steer = new Briefing.Binding("Steer, gas, brake", "[W] [A] [S] [D]", "[Arrows]", "[Stick] [RT] [LT]");
        var drift = new Briefing.Binding("Drift", "Hold [Space]", "Hold [Enter]", "Hold [RB]");
        var nitro = new Briefing.Binding("Nitro", "Hold [Left Shift]", "Hold [Right Shift]", "Hold [A]");
        var music = new Briefing.Binding("Music", "[M]", "[M]", "");
        if (cop < 0) return new[] { steer, drift, nitro, Gadget(0, "First gadget"), Gadget(1, "Second gadget"), Gadget(2, "Third gadget"), music };
        return new[]
        {
            steer, drift, nitro,
            Gadget(0, "Spikes", cop), Gadget(1, "Roadblock", cop), Gadget(2, "Helicopter: finds them", cop),
            Gadget(0, "Oil slick", 1 - cop), Gadget(1, "Smoke", 1 - cop), Gadget(2, "Taxi disguise", 1 - cop),
            music,
        };
    }

    static Briefing.Binding Gadget(int which, string what, int only = -1)
    {
        var b = which == 0 ? new Briefing.Binding(what, "[Q]", "[Comma]", "[Right stick]") : which == 1 ? new Briefing.Binding(what, "[E]", "[Right Ctrl]", "[X]") : new Briefing.Binding(what, "[F]", "[Period]", "[Y]");
        if (only >= 0) b.Only = only;
        return b;
    }

    public override void BuildWorld()
    {
        if (NetSession.Mode == NetSession.Role.Client) return; // built once it's known who is who

        cop = lastCop < 0 ? Random.Range(0, 2) : 1 - lastCop;
        lastCop = cop;
        int seed = Random.Range(1, 1000000);
        sim = new ChaseSim(seed);
        if (NetSession.Mode == NetSession.Role.Host) hands = new Hands(seed, Pedals.Taps, cop);
        if (Bot.Active) { if (cop == 1) copBot = new CopBrain(sim, Bot.Skill, seed + 1); else robberBot = new RobberBrain(sim, Bot.Skill, seed + 1); }
        view = new GetawayView(transform, cop);
        now.Take(sim, cop, 0f);
        view.Update(now, false, false, 0f);
    }

    void OnDestroy() => Resources.UnloadUnusedAssets();

    protected override void Update()
    {
        // Long hitches slow the game down rather than sending cars through walls.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            if (IsPlaying || HasResult) Run(dt);
            now.Take(sim, cop, IsPlaying || HasResult ? Time.timeScale : 0f);
        }
        else
        {
            if (follower != null)
            {
                follower.Run(dt, Feet(Controls.Drive(1)).Pack());
                if (!follower.Ready) return;
                now.Take(follower);
            }
            else if (stream == null || !stream.Sample(now, dt)) return;
            cop = now.Cop;
            if (view == null) view = new GetawayView(transform, cop);
        }
        view.Update(now, CountingDown || now.Pace > 0f, sim == null, dt);
        base.Update();
    }

    static Pedals Feet(DriveInput d) => new Pedals { Steer = d.Steer, Gas = d.Gas, Brake = d.Brake, Drift = d.Drift, Nitro = d.Boost, Use = (d.Scroll != 0 ? 1 : 0) | (d.Item ? 2 : 0) | (d.Phase ? 4 : 0) };

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            int before = leftover < Dt ? pedals[i].Use : 0; // whatever was tapped since the last step still counts
            pedals[i] = Feet(Controls.Drive(i == Rules.Cop ? cop : 1 - cop));
            pedals[i].Use |= before & held[i];
            held[i] = pedals[i].Use;
        }
        stride = Mathf.CeilToInt(dt / Dt);
        int theirs = cop == 1 ? Rules.Cop : Rules.Robber;
        for (leftover += dt; leftover >= Dt; leftover -= Dt)
        {
            if (hands != null) pedals[theirs] = Pedals.Unpack((int)hands.For(sim.Tick + 1, pedals[theirs].Pack()));
            if (copBot != null) pedals[Rules.Cop] = copBot.Think(Dt);
            if (robberBot != null) pedals[Rules.Robber] = robberBot.Think(Dt);
            sim.Step(pedals[Rules.Cop], pedals[Rules.Robber], Dt);
        }
    }
    readonly int[] held = new int[2];

    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // the city is sealed off when this runs out: see ChaseSim
        if (sim.Outcome == Ending.None || ended) return;
        ended = true;
        SlowMo.Play(0.25f, 0.9f);
        DeclareWinner(sim.Outcome == Ending.Escaped ? 1 - cop : cop);
    }

    public override float[] HudData() => hands?.Write(sim, now.Pace, leftover, stride);

    public override void Mirrored(float[] data)
    {
        if (data == null) return;
        if (NetSession.Watching) (stream = stream ?? new GetawayStream()).Add(data);
        else (follower = follower ?? new ChaseFollower()).Receive(data);
    }

    public override float[] JoinerData() => NetSession.Watching ? null : follower?.Send();
    public override void JoinerSent(float[] data) => hands?.Hear(data, sim.Tick);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
