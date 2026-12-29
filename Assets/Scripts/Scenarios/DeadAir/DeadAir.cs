using Derelict;
using Derelict.Sim;
using UnityEngine;

/// <summary>
/// One player is loose on a spaceship, looking for the control room the other is hiding in. The other sees them only as a
/// dot on an old monitor, where they were when it last swept the deck, and has the ship to kill them with: doors, vents,
/// steam, the lights and the airlocks. The players swap roles every time it's played.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in DeadAirView. Between them
/// goes a DeadAirState, which is also what online play sends, so the joiner draws the ship itself. The models and the
/// light in it are made in Blender: see Art/DeadAir.
/// </summary>
public class DeadAir : Scenario
{
    public override string Title => "Dead Air";
    public override Briefing Briefing => new Briefing
    {
        View = "First person",
        Goal = Roles(),
        RolesToCome = intruder < 0,
        TimeUp = "The operator wins",
        Rules = new[]
        {
            ("Monitor", $"The dot only moves every {Rules.SweepSeconds:0} seconds, with each sweep."),
            ("Airlocks", "They suck a room empty. Get out, or lock your boots."),
            ("Hazards", "Steam burns, thin air chokes, doors hurt. You can force doors open."),
            ("Power", "Every action and shut door costs the operator. At zero, all doors open."),
            ("Control rooms", "One of six is right. A wrong one says how far away it is."),
        },
        Controls = Keys(),
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 20f;

    const float Dt = 1f / 60f;

    static int lastIntruder = -1; // so the roles swap every time

    int intruder = -1; // which player it is; the online joiner's copy learns it from the state
    ShipSim sim;       // null for the joiner
    Brain brain;
    DeadAirStream stream;
    DeadAirView view;
    readonly DeadAirState now = new DeadAirState();
    readonly Pad[] pads = new Pad[2], held = new Pad[2]; // the intruder's, the operator's
    float leftover, after;
    float[] sent;
    bool ended;

    /// <summary>Who is who, and what they're after.</summary>
    string Roles()
    {
        string find = "find the operator's control room and open it", kill = "kill the intruder with the ship";
        if (intruder < 0) return $"One of you is the intruder: {find}. The other is the operator: {kill}.";
        int me = GameManager.LocalPlayer;
        if (me >= 0) return $"You are {UI.Colored(me == intruder ? "the intruder" : "the operator", UI.Accent)}: {(me == intruder ? find : kill)}.";
        return $"{UI.Colored(Make.PlayerName(intruder), Make.PlayerColors[intruder])} is the intruder: {find}. "
            + $"{UI.Colored(Make.PlayerName(1 - intruder), Make.PlayerColors[1 - intruder])} is the operator: {kill}.";
    }

    Briefing.Binding[] Keys()
    {
        var music = new Briefing.Binding("Music", "[M]", "[M]", "");
        if (intruder < 0) return new[] { Briefing.Look, Briefing.Move, music };
        return new[]
        {
            Briefing.Look, Briefing.Move,
            new Briefing.Binding("Force, crank, patch", "Hold [Click]", "Hold [Enter]", "Hold [RT]") { Only = intruder },
            new Briefing.Binding("Lock boots", "Hold [Space]", "Hold [Right Shift]", "Hold [A]") { Only = intruder },
            new Briefing.Binding("Crawl", "Hold [C]", "Hold [H]", "Hold [B]") { Only = intruder },
            new Briefing.Binding("Decoy beacon", "[R]", "[U]", "[X]") { Only = intruder },
            new Briefing.Binding("Doors, steam, airlocks", "[Click]", "[Enter]", "[RT]") { Only = 1 - intruder },
            new Briefing.Binding("Sweep now", "[R]", "[U]", "[X]") { Only = 1 - intruder },
            new Briefing.Binding("Lights out", "[Right click]", "[O]", "[LT]") { Only = 1 - intruder },
            music,
        };
    }

    public override void BuildWorld()
    {
        view = new DeadAirView(transform);
        if (NetSession.Mode == NetSession.Role.Client) { stream = new DeadAirStream(); return; }

        intruder = lastIntruder < 0 ? Random.Range(0, 2) : 1 - lastIntruder;
        lastIntruder = intruder;
        int seed = Random.Range(1, 1000000);
        sim = new ShipSim(seed);
        if (Bot.Active) brain = intruder == 1 ? new BoarderBrain(sim, Bot.Skill, seed + 1) : (Brain)new OperatorBrain(sim, Bot.Skill, seed + 1);
        now.Take(sim, intruder, 0f);
        view.Update(now, 0f);
    }

    void OnDestroy() => Resources.UnloadUnusedAssets();

    protected override void Update()
    {
        if (view == null) return;
        // Long hitches slow the game down rather than sending people through walls.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            if (IsPlaying) Run(dt);
            now.Take(sim, intruder, IsPlaying || HasResult ? Time.timeScale : 0f);
            if (HasResult) now.Time = sim.Time + (after += dt); // the ship goes on
        }
        else if (!stream.Sample(now, dt)) return;
        intruder = now.Intruder;
        view.Update(now, dt, stream?.Newest);
        base.Update();
    }

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            var f = Controls.Fps(i == 0 ? intruder : 1 - intruder);
            held[i] = new Pad { Move = f.Move, Fire = f.Fire, Hold = f.JumpHeld, Reload = f.Reload, Aim = f.Aim, Crouch = f.Crouch };
            var p = held[i];
            // Whatever was tapped or turned since the last step still counts.
            p.Look = pads[i].Look + f.Look;
            p.Fire |= pads[i].Fire; p.Reload |= pads[i].Reload; p.Aim |= pads[i].Aim;
            pads[i] = p;
        }
        int bot = brain == null ? -1 : intruder == 1 ? 0 : 1;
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
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // the ship docks when this runs out: see ShipSim
        if (sim.Outcome == 0 || ended) return;
        ended = true;
        SlowMo.Play(0.25f, 0.9f);
        DeclareWinner(sim.Outcome == 1 ? intruder : 1 - intruder);
    }

    public override float[] HudData() => sent = now.Write(sent);
    public override Vector2 Unturned => pads[1 - intruder].Look;
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
