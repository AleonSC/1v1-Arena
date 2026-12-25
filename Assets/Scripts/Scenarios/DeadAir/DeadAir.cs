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
        TimeUp = "The operator wins",
        Rules = new[]
        {
            ("The monitor", $"The dot is where the intruder was at the last sweep, every {Rules.SweepSeconds:0} seconds. It doesn't move in between."),
            ("The airlocks", "They pull everyone out of the room, and out of the next if its door is open. Get out, or lock your boots to the deck."),
            ("Steam, dark, doors", "Steam burns, thin air chokes, and a door that shuts on you hurts. Doors and vents can be forced open."),
            ("Power", "Everything the operator does costs some, and every shut door keeps on costing. At zero they all fly open."),
            ("Six control rooms", $"Cranking a hatch open takes {Rules.HatchTime:0} seconds. In a wrong one, the terminal says how far away the right one is."),
            ("Taking turns", "You swap roles every time you play this."),
        },
        Controls = Keys(),
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const float Dt = 1f / 60f;

    static int lastIntruder = -1; // so the roles swap every time
    static DeadAir current;       // owns the render settings below
    static float oldShadowDistance;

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
        string find = "find the control room the operator is in, and open it", kill = "kill the intruder with the ship before they find you";
        if (intruder < 0) return $"One of you is the intruder: {find}. The other is the operator: {kill}.";
        int me = GameManager.LocalPlayer;
        if (me >= 0) return $"You are {UI.Colored(me == intruder ? "the intruder" : "the operator", UI.Accent)}: {(me == intruder ? find : kill)}.";
        return $"{UI.Colored(Make.PlayerName(intruder), Make.PlayerColors[intruder])} is the intruder: {find}. "
            + $"{UI.Colored(Make.PlayerName(1 - intruder), Make.PlayerColors[1 - intruder])} is the operator: {kill}.";
    }

    Briefing.Binding[] Keys()
    {
        var music = new Briefing.Binding("Music on/off", "[M]", "[M]", "");
        if (intruder < 0) return new[] { Briefing.Look, Briefing.Move, music };
        if (GameManager.LocalPlayer < 0)
        {
            // Both at one screen: too many for a row each, but they use the same buttons.
            string Both(string a, string b) => UI.Colored(a, Make.PlayerColors[intruder]) + " / " + UI.Colored(b, Make.PlayerColors[1 - intruder]);
            string Held(int p) => p == intruder ? "Hold " : "";
            return new[]
            {
                Briefing.Look, Briefing.Move,
                new Briefing.Binding(Both("Force, crank, patch", "switch"), Held(0) + "[Click]", Held(1) + "[Enter]", "[RT]"),
                new Briefing.Binding(Both("Beacon", "sweep now"), "[R]", "[U]", "[X]"),
                new Briefing.Binding(UI.Colored("Lock boots", Make.PlayerColors[intruder]), "Hold [Space]", "Hold [Right Shift]", "Hold [A]") { Only = intruder },
                new Briefing.Binding(UI.Colored("Crawl", Make.PlayerColors[intruder]), "Hold [C]", "Hold [H]", "Hold [B]") { Only = intruder },
                new Briefing.Binding(UI.Colored("Lights out", Make.PlayerColors[1 - intruder]), "[Right click]", "[O]", "[LT]") { Only = 1 - intruder },
                music,
            };
        }
        return new[]
        {
            Briefing.Look, Briefing.Move,
            new Briefing.Binding("Force, crank, patch", "Hold [Click]", "Hold [Enter]", "Hold [RT]") { Only = intruder },
            new Briefing.Binding("Lock boots", "Hold [Space]", "Hold [Right Shift]", "Hold [A]") { Only = intruder },
            new Briefing.Binding("Crawl", "Hold [C]", "Hold [H]", "Hold [B]") { Only = intruder },
            new Briefing.Binding("Drop a decoy beacon", "[R]", "[U]", "[X]") { Only = intruder },
            new Briefing.Binding("Doors, steam, airlocks", "[Click]", "[Enter]", "[RT]") { Only = 1 - intruder },
            new Briefing.Binding("Sweep now", "[R]", "[U]", "[X]") { Only = 1 - intruder },
            new Briefing.Binding("Lights out in a room", "[Right click]", "[O]", "[LT]") { Only = 1 - intruder },
            music,
        };
    }

    public override void BuildWorld()
    {
        if (current == null) oldShadowDistance = QualitySettings.shadowDistance;
        current = this;
        QualitySettings.shadowDistance = 20f;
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
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
