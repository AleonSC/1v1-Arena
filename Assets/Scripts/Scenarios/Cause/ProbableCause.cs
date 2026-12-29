using TrafficStop;
using TrafficStop.Sim;
using UnityEngine;

/// <summary>
/// Pulled over on a bridge with contraband all over the car. One player is the driver: they stuff it into hiding spots before the
/// officer gets there, and then have to talk, stall, and get every piece of it out of the far window and into the river whenever
/// the officer can't look. The other is the officer, who has questions to ask, papers to run, and a radio, headlights, a hat and
/// a siren to deal with; a lie gets them a look into something. The players swap roles every time it's played.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in CauseView. Between them goes a
/// CauseState, which is also what online play sends, so the joiner draws the road itself. The models are made in Blender: see
/// Art/Cause.
/// </summary>
public class ProbableCause : Scenario
{
    public override string Title => "Probable Cause";
    public override Briefing Briefing => new Briefing
    {
        View = "First person",
        Goal = Roles(),
        RolesToCome = cop < 0,
        TimeUp = "The driver wins",
        Rules = new[]
        {
            ("Hide it", $"The driver stuffs {Rules.Pieces} pieces into hiding spots. The officer picks a dog, a crowbar or a headset."),
            ("Throw it", "When the officer can't look, take a piece out and throw it out of the far window."),
            ("Questions", $"Stick to the driver's story. After {Rules.Questions} answers and the papers, the officer keeps the car."),
            ("A lie", "A wrong answer or silence lets the officer open a hiding spot."),
            ("Distractions", "There are signs of each: headlights far off, static, a gust of wind."),
        },
        Controls = Keys(),
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 32f;

    const float Dt = 1f / 60f;

    static int lastCop = -1; // so the roles swap every time

    int cop = -1; // which player is the officer; the online joiner's copy learns it from the state
    StopSim sim;  // null for the joiner
    DriverBrain driverBrain;
    OfficerBrain officerBrain;
    CauseStream stream;
    CauseView view;
    readonly CauseState now = new CauseState();
    readonly Pad[] pads = new Pad[2], held = new Pad[2]; // the driver's, the officer's
    float leftover, after;
    float[] sent;
    bool ended;

    /// <summary>Who is who, and what they're after.</summary>
    string Roles()
    {
        string hide = $"get all {Rules.Pieces} pieces of contraband into the river unseen", find = "catch them with it, or finish your questions first";
        if (cop < 0) return $"One of you is the driver: {hide}. The other is the officer: {find}.";
        int me = GameManager.LocalPlayer;
        if (me >= 0) return $"You are {UI.Colored(me == cop ? "the officer" : "the driver", UI.Accent)}: {(me == cop ? find : hide)}.";
        return $"{UI.Colored(Make.PlayerName(1 - cop), Make.PlayerColors[1 - cop])} is the driver: {hide}. "
            + $"{UI.Colored(Make.PlayerName(cop), Make.PlayerColors[cop])} is the officer: {find}.";
    }

    Briefing.Binding[] Keys()
    {
        var music = new Briefing.Binding("Music", "[M]", "[M]", "");
        if (cop < 0) return new[] { Briefing.Look, Briefing.Move, music };
        int driver = 1 - cop;
        return new[]
        {
            Briefing.Look,
            new Briefing.Binding("Take, hide, throw", "Hold [Click]", "Hold [Enter]", "Hold [RT]") { Only = driver },
            new Briefing.Binding("Answer (down: stall)", "[A] [W] [D] [S]", "[Arrows]", "[Left stick]") { Only = driver },
            new Briefing.Binding("Hide it in your lap", "Hold [C]", "Hold [H]", "Hold [B]") { Only = driver },
            new Briefing.Binding("Ready; \"Look over there!\"", "[Space]", "[Right Shift]", "[A]") { Only = driver },
            new Briefing.Binding("Walk, answer radio", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]") { Only = cop },
            new Briefing.Binding("Ask, use, open", "[Click]", "[Enter]", "[RT]") { Only = cop },
            new Briefing.Binding("Ready; slam the roof", "[Space]", "[Right Shift]", "[A]") { Only = cop },
            new Briefing.Binding("Bend down", "Hold [C]", "Hold [H]", "Hold [B]") { Only = cop },
            new Briefing.Binding("Ask again, harder", "[R]", "[U]", "[X]") { Only = cop },
            music,
        };
    }

    public override void BuildWorld()
    {
        if (NetSession.Mode == NetSession.Role.Client) { stream = new CauseStream(); return; } // built once it's known who is who

        cop = lastCop < 0 ? Random.Range(0, 2) : 1 - lastCop;
        lastCop = cop;
        int seed = Random.Range(1, 1000000);
        sim = new StopSim(seed);
        if (Bot.Active) { if (cop == 1) officerBrain = new OfficerBrain(sim, Bot.Skill, seed + 1); else driverBrain = new DriverBrain(sim, Bot.Skill, seed + 1); }
        view = new CauseView(transform, cop);
        now.Take(sim, cop, 0f);
        view.Update(now, 0f);
    }

    void OnDestroy() => Resources.UnloadUnusedAssets();

    protected override void Update()
    {
        // Long hitches slow the game down rather than letting hands jump.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            if (IsPlaying) Run(dt);
            now.Take(sim, cop, IsPlaying || HasResult ? Time.timeScale : 0f);
            if (HasResult) now.Time = sim.Time + (after += dt); // the night goes on
        }
        else
        {
            if (stream == null || !stream.Sample(now, dt)) return;
            cop = now.Cop;
            if (view == null) view = new CauseView(transform, cop);
        }
        view.Update(now, dt, stream?.Newest);
        base.Update();
    }

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            var f = Controls.Fps(i == 0 ? 1 - cop : cop);
            held[i] = new Pad { Move = f.Move, Fire = f.Fire, Jump = f.JumpHeld, Reload = f.Reload, Aim = f.Aim, Crouch = f.Crouch };
            var p = held[i];
            // Whatever was tapped or turned since the last step still counts.
            p.Look = pads[i].Look + f.Look;
            p.Fire |= pads[i].Fire; p.Reload |= pads[i].Reload; p.Aim |= pads[i].Aim; p.Jump |= pads[i].Jump | f.Jump;
            pads[i] = p;
        }
        for (leftover += dt; leftover >= Dt && sim.Outcome == 0; leftover -= Dt)
        {
            if (driverBrain != null) pads[0] = driverBrain.Think(Dt);
            if (officerBrain != null) pads[1] = officerBrain.Think(Dt);
            sim.Tick(pads[0], pads[1], Dt);
            held.CopyTo(pads, 0);
        }
    }

    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // what happens when this runs out is up to StopSim
        if (sim.Outcome == 0 || ended) return;
        ended = true;
        SlowMo.Play(0.25f, 0.9f);
        DeclareWinner(sim.Outcome == 1 ? cop : 1 - cop);
    }

    public override float[] HudData() => sent = now.Write(sent);
    public override Vector2 Unturned => pads[cop].Look;
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
