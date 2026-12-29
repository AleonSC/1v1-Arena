using Abduction;
using Abduction.Sim;
using UnityEngine;

/// <summary>
/// A farm in the middle of nowhere, three minutes before dawn. One player hangs over it in a flying saucer and pulls it apart
/// from above, roofs, haystacks, cows and all, until the battery runs out; then they have to go down and look for the farmer on
/// foot. The other is the farmer. The players swap roles every time it's played.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in TakenView. Between them goes
/// a TakenState, which is also what online play sends, so the joiner draws the farm itself. The models are made in Blender:
/// see Art/Taken.
/// </summary>
public class Taken : Scenario
{
    public override string Title => "Taken";
    public override Briefing Briefing => new Briefing
    {
        View = "Third, then first person",
        Goal = Roles(),
        RolesToCome = pilot < 0,
        TimeUp = "The farmer wins",
        Rules = new[]
        {
            ("In the air", "Beam away roofs, haystacks and crates: fewer places to hide later."),
            ("Battery", "Flying, beam and heat view drain it. A cow adds a little."),
            ("Tracker", $"Hold the beam on the farmer. It gives them away {Rules.TrackerTimes} times on foot."),
            ("Hiding", "Heat pulses see through walls, but not into a hideout until it warms up."),
            ("Caught", "Hammer the button to break loose."),
        },
        Controls = Keys(),
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 60f; // the pilot looks down from far up

    const float Dt = 1f / 60f;

    static int lastPilot = -1; // so the roles swap every time

    int pilot = -1; // which player is the alien; the online joiner's copy learns it from the state
    TakenSim sim;   // null for the joiner
    Brain brain;
    TakenStream stream;
    TakenView view;
    readonly TakenState now = new TakenState();
    readonly Pad[] pads = new Pad[2], held = new Pad[2]; // the farmer's, the alien's
    float leftover, after;
    float[] sent;
    bool ended;

    /// <summary>Who is who, and what they're after.</summary>
    string Roles()
    {
        string take = "wreck the farm from the air, then land and drag the farmer to your ship", last = "hide until morning, or steal the alien's ship";
        if (pilot < 0) return $"One of you is the alien: {take}. The other is the farmer: {last}.";
        int me = GameManager.LocalPlayer;
        if (me >= 0) return $"You are {UI.Colored(me == pilot ? "the alien" : "the farmer", UI.Accent)}: {(me == pilot ? take : last)}.";
        return $"{UI.Colored(Make.PlayerName(pilot), Make.PlayerColors[pilot])} is the alien: {take}. "
            + $"{UI.Colored(Make.PlayerName(1 - pilot), Make.PlayerColors[1 - pilot])} is the farmer: {last}.";
    }

    Briefing.Binding[] Keys()
    {
        var music = new Briefing.Binding("Music", "[M]", "[M]", "");
        if (pilot < 0) return new[] { Briefing.Look, Briefing.Move, music };
        int farmer = 1 - pilot;
        return new[]
        {
            Briefing.Look, Briefing.Move,
            new Briefing.Binding("Beam, grab, search", "[Click]", "[Enter]", "[RT]") { Only = pilot },
            new Briefing.Binding("Heat view, heat pulse", "[Right click]", "[O]", "[LT]") { Only = pilot },
            new Briefing.Binding("Land, leap", "[Space]", "[Right Shift]", "[A]") { Only = pilot },
            new Briefing.Binding("Hide, use, break loose", "[Click]", "[Enter]", "[RT]") { Only = farmer },
            new Briefing.Binding("Torch: dazzle it", "Hold [Right click]", "Hold [O]", "Hold [LT]") { Only = farmer },
            new Briefing.Binding("Sprint", "Hold [Shift]", "Hold [Right Shift]", "Hold [A]") { Only = farmer },
            new Briefing.Binding("Shotgun (find it)", "[R]", "[U]", "[X]") { Only = farmer },
            new Briefing.Binding("Crouch (silent)", "Hold [C]", "Hold [H]", "Hold [B]") { Only = farmer },
            music,
        };
    }

    public override void BuildWorld()
    {
        if (NetSession.Mode == NetSession.Role.Client) { stream = new TakenStream(); return; } // built once it's known who is who

        pilot = lastPilot < 0 ? Random.Range(0, 2) : 1 - lastPilot;
        lastPilot = pilot;
        int seed = Random.Range(1, 1000000);
        sim = new TakenSim(seed);
        if (Bot.Active) brain = pilot == 1 ? new AlienBrain(sim, Bot.Skill, seed + 1) : (Brain)new FarmerBrain(sim, Bot.Skill, seed + 1);
        view = new TakenView(transform, pilot);
        now.Take(sim, pilot, 0f);
        view.Update(now, 0f);
    }

    void OnDestroy() => Resources.UnloadUnusedAssets();

    protected override void Update()
    {
        // Long hitches slow the game down rather than sending people through walls.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            if (IsPlaying) Run(dt);
            now.Take(sim, pilot, IsPlaying || HasResult ? Time.timeScale : 0f);
            if (HasResult) now.Time = sim.Time + (after += dt); // the night goes on
        }
        else
        {
            if (stream == null || !stream.Sample(now, dt)) return;
            pilot = now.Pilot;
            if (view == null) view = new TakenView(transform, pilot);
        }
        view.Update(now, dt, stream?.Newest);
        base.Update();
    }

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            var f = Controls.Fps(i == 0 ? 1 - pilot : pilot);
            held[i] = new Pad { Move = f.Move, Fire = f.Fire, Jump = i == 0 ? f.Sprint || f.JumpHeld : f.JumpHeld, Reload = f.Reload, Aim = f.Aim, Crouch = f.Crouch };
            var p = held[i];
            // Whatever was tapped or turned since the last step still counts.
            p.Look = pads[i].Look + f.Look;
            p.Fire |= pads[i].Fire; p.Reload |= pads[i].Reload; p.Aim |= pads[i].Aim; p.Jump |= pads[i].Jump | f.Jump;
            pads[i] = p;
        }
        int bot = brain == null ? -1 : pilot == 1 ? 1 : 0;
        for (leftover += dt; leftover >= Dt && sim.Outcome == 0; leftover -= Dt)
        {
            if (bot >= 0) pads[bot] = brain.Think(Dt);
            sim.Step(pads[0], pads[1], Dt);
            held.CopyTo(pads, 0);
        }
    }

    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // the sun comes up when this runs out: see TakenSim
        if (sim.Outcome == 0 || ended) return;
        ended = true;
        SlowMo.Play(0.25f, 0.9f);
        DeclareWinner(sim.Outcome == 1 ? pilot : 1 - pilot);
    }

    public override float[] HudData() => sent = now.Write(sent);
    public override Vector2 Unturned => pads[pilot].Look;
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
