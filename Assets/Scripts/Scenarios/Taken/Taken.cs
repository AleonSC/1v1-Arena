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
        View = "Third person in the air, then first person",
        Goal = Roles(),
        TimeUp = "The farmer wins",
        Rules = new[]
        {
            ("In the air", "The beam tears off roofs and takes haystacks, crates and cows. What it takes is gone when the search starts on foot."),
            ("The battery", $"Flying, beam and heat view all drain it. A cow puts {Rules.CowGain:0}% back. When it's empty the ship has to land, for good."),
            ("Tagged", $"Hold the beam on the farmer and a tracker sticks: it gives them away {Rules.TrackerTimes} times once the alien is on foot."),
            ("Hiding", "A heat pulse shows the farmer through walls, but not in a hideout, until they've warmed it up."),
            ("Caught", "Hammer the button to break loose before you're dragged to the ship. It gets harder every time."),
            ("Taking turns", "You swap roles every time you play this."),
        },
        Controls = Keys(),
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const float Dt = 1f / 60f;

    static int lastPilot = -1; // so the roles swap every time
    static Taken current;      // owns the render settings below
    static float oldShadowDistance;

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
        string take = "take the farm apart from the air, then land, find the farmer and drag them to your ship", last = "stay out of its hands until morning, or hot-wire its ship and fly off in it";
        if (pilot < 0) return $"One of you is the alien: {take}. The other is the farmer: {last}.";
        int me = GameManager.LocalPlayer;
        if (me >= 0) return $"You are {UI.Colored(me == pilot ? "the alien" : "the farmer", UI.Accent)}: {(me == pilot ? take : last)}.";
        return $"{UI.Colored(Make.PlayerName(pilot), Make.PlayerColors[pilot])} is the alien: {take}. "
            + $"{UI.Colored(Make.PlayerName(1 - pilot), Make.PlayerColors[1 - pilot])} is the farmer: {last}.";
    }

    Briefing.Binding[] Keys()
    {
        var music = new Briefing.Binding("Music on/off", "[M]", "[M]", "");
        if (pilot < 0) return new[] { Briefing.Look, Briefing.Move, music };
        int farmer = 1 - pilot;
        if (GameManager.LocalPlayer < 0)
        {
            // Both at one screen: too many for a row each, but they use the same buttons.
            string Both(string a, string b) => UI.Colored(a, Make.PlayerColors[pilot]) + " / " + UI.Colored(b, Make.PlayerColors[farmer]);
            return new[]
            {
                Briefing.Look, Briefing.Move,
                new Briefing.Binding(Both("Beam; ray, grab, search", "hide, use, break loose"), "[Click]", "[Enter]", "[RT]"),
                new Briefing.Binding(Both("Heat view; heat pulse", "torch in its eyes"), "[Right click]", "[O]", "[LT]"),
                new Briefing.Binding(Both("Land; leap", "hold to sprint"), "[Space]", "[Right Shift]", "[A]"),
                new Briefing.Binding(UI.Colored("Shotgun, once found", Make.PlayerColors[farmer]), "[R]", "[U]", "[X]") { Only = farmer },
                new Briefing.Binding(UI.Colored("Crouch: no noise", Make.PlayerColors[farmer]), "Hold [C]", "Hold [H]", "Hold [B]") { Only = farmer },
                music,
            };
        }
        return new[]
        {
            Briefing.Look, Briefing.Move,
            new Briefing.Binding("Beam; ray, grab, search", "[Click]", "[Enter]", "[RT]") { Only = pilot },
            new Briefing.Binding("Heat view; heat pulse", "[Right click]", "[O]", "[LT]") { Only = pilot },
            new Briefing.Binding("Land; leap", "[Space]", "[Right Shift]", "[A]") { Only = pilot },
            new Briefing.Binding("Hide, use, break loose", "[Click]", "[Enter]", "[RT]") { Only = farmer },
            new Briefing.Binding("Torch: hold it in its eyes", "Hold [Right click]", "Hold [O]", "Hold [LT]") { Only = farmer },
            new Briefing.Binding("Sprint", "Hold [Shift]", "Hold [Right Shift]", "Hold [A]") { Only = farmer },
            new Briefing.Binding("Shotgun, once found", "[R]", "[U]", "[X]") { Only = farmer },
            new Briefing.Binding("Crouch: no noise", "Hold [C]", "Hold [H]", "Hold [B]") { Only = farmer },
            music,
        };
    }

    public override void BuildWorld()
    {
        if (current == null) oldShadowDistance = QualitySettings.shadowDistance;
        current = this;
        QualitySettings.shadowDistance = 60f; // the pilot looks down from far up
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

    void OnDestroy()
    {
        if (current != this) return; // the next one has already been set up
        current = null;
        QualitySettings.shadowDistance = oldShadowDistance;
        Resources.UnloadUnusedAssets();
    }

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
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
