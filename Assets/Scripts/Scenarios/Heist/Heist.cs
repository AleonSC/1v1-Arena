using Robbery;
using Robbery.Sim;
using UnityEngine;

/// <summary>
/// First-person stealth. One player robs a museum at night, the other guards it: $4M of loot sets off a lockdown, and
/// then the thief has 45 seconds to break out. The players swap roles every time it's played.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in HeistView. Between them
/// goes a HeistState, which is also what online play sends, so the joiner draws the museum itself. The models and the
/// light in it are made in Blender: see Art/Heist.
/// </summary>
public class Heist : Scenario
{
    public override string Title => "Heist";
    public override Briefing Briefing => new Briefing
    {
        View = "First person",
        Goal = Roles(),
        TimeUp = "The guard wins",
        Rules = new[]
        {
            ("The loot", $"The thief cuts it out of its cases. ${Rules.Need}M is enough, and the Star in the middle is worth ${HeistSim.Worth(Museum.Star)}M."),
            ("Lockdown", $"Once they have it, the thief gets {Rules.EscapeSeconds:0} seconds to force a green exit."),
            ("Alarms", "Cameras, lasers, open cases and running feet give the thief away. Sneak or slide under the lasers."),
            ("Getting caught", "The first two times the thief gets away with a flashbang, but drops some loot. The third time is final."),
            ("Power cut", $"The thief has one: {Rules.BlackoutTime:0} seconds without cameras, lasers or grilles."),
            ("Taking turns", "You swap roles every time you play this."),
        },
        Controls = Keys(),
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.StealSeconds;
    public override bool BuiltByJoiner => true;

    const float Dt = 1f / 60f;

    static int lastThief = -1; // so the roles swap every time
    static Heist current;      // owns the render settings below
    static float oldShadowDistance;

    int thief = -1; // which player it is; the online joiner's copy learns it from the state
    HeistSim sim;   // null for the joiner
    Brain brain;
    HeistStream stream;
    HeistView view;
    readonly HeistState now = new HeistState();
    readonly Pad[] pads = new Pad[2], held = new Pad[2]; // the thief's, the guard's
    float leftover;
    float[] sent;
    bool ended;

    /// <summary>Who is who, and what they're after.</summary>
    string Roles()
    {
        string steal = $"steal ${Rules.Need}M and get out", stop = "catch the thief, or keep them in until the police come";
        if (thief < 0) return $"One of you is the thief: {steal}. The other is the guard: {stop}.";
        int me = GameManager.LocalPlayer;
        if (me >= 0) return $"You are {UI.Colored(me == thief ? "the thief" : "the guard", UI.Accent)}: {(me == thief ? steal : stop)}.";
        return $"{UI.Colored(Make.PlayerName(thief), Make.PlayerColors[thief])} is the thief: {steal}. "
            + $"{UI.Colored(Make.PlayerName(1 - thief), Make.PlayerColors[1 - thief])} is the guard: {stop}.";
    }

    Briefing.Binding[] Keys()
    {
        var music = new Briefing.Binding("Music on/off", "[M]", "[M]", "");
        if (thief < 0) return new[] { Briefing.Look, Briefing.Move, music };
        if (GameManager.LocalPlayer < 0)
        {
            // Both at one screen: too many for a row each, but they use the same buttons.
            string Both(string a, string b) => UI.Colored(a, Make.PlayerColors[thief]) + " / " + UI.Colored(b, Make.PlayerColors[1 - thief]);
            string Held(int p) => p == thief ? "Hold " : "";
            string Aimed(int p) => p == thief ? "" : "Hold ";
            return new[]
            {
                Briefing.Look, Briefing.Move,
                new Briefing.Binding(Both("Cut", "grab, dart"), Held(0) + "[Click]", Held(1) + "[Enter]", "[RT]"),
                new Briefing.Binding(Both("Slide", "lunge"), "[Space]", "[Right Shift]", "[A]"),
                new Briefing.Binding(Both("Smoke", "grilles"), "[R]", "[U]", "[X]"),
                new Briefing.Binding(Both("Power", "cameras"), Aimed(0) + "[Right click]", Aimed(1) + "[O]", "[LT]"),
                new Briefing.Binding(UI.Colored("Sneak", Make.PlayerColors[thief]), "Hold [C]", "Hold [H]", "Hold [B]") { Only = thief },
                music,
            };
        }
        return new[]
        {
            Briefing.Look, Briefing.Move,
            new Briefing.Binding("Cut, force doors", "Hold [Click]", "Hold [Enter]", "Hold [RT]") { Only = thief },
            new Briefing.Binding("Slide", "[Space]", "[Right Shift]", "[A]") { Only = thief },
            new Briefing.Binding("Sneak", "Hold [C]", "Hold [H]", "Hold [B]") { Only = thief },
            new Briefing.Binding("Smoke", "[R]", "[U]", "[X]") { Only = thief },
            new Briefing.Binding("Cut the power", "[Right click]", "[O]", "[LT]") { Only = thief },
            new Briefing.Binding("Grab, or dart", "[Click]", "[Enter]", "[RT]") { Only = 1 - thief },
            new Briefing.Binding("Lunge", "[Space]", "[Right Shift]", "[A]") { Only = 1 - thief },
            new Briefing.Binding("Drop the grilles", "[R]", "[U]", "[X]") { Only = 1 - thief },
            new Briefing.Binding("Security cameras", "Hold [Right click]", "Hold [O]", "Hold [LT]") { Only = 1 - thief },
            music,
        };
    }

    public override void BuildWorld()
    {
        if (current == null) oldShadowDistance = QualitySettings.shadowDistance;
        current = this;
        QualitySettings.shadowDistance = 30f;
        view = new HeistView(transform);
        if (NetSession.Mode == NetSession.Role.Client) { stream = new HeistStream(); return; }

        thief = lastThief < 0 ? Random.Range(0, 2) : 1 - lastThief;
        lastThief = thief;
        int seed = Random.Range(1, 1000000);
        sim = new HeistSim(seed);
        if (Bot.Active) brain = thief == 1 ? new ThiefBrain(sim, Bot.Skill, seed + 1) : (Brain)new GuardBrain(sim, Bot.Skill, seed + 1);
        now.Take(sim, thief, 0f);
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
            now.Take(sim, thief, IsPlaying || HasResult ? Time.timeScale : 0f);
            if (HasResult) now.Time = sim.Time + (after += dt); // the alarm goes on
        }
        else if (!stream.Sample(now, dt)) return;
        thief = now.Thief;
        view.Update(now, dt, stream?.Newest);
        base.Update();
    }
    float after;

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            var f = Controls.Fps(i == 0 ? thief : 1 - thief);
            held[i] = new Pad { Move = f.Move, Fire = f.Fire, Reload = f.Reload, Aim = f.Aim, Crouch = f.Crouch };
            var p = held[i];
            // Whatever was tapped or turned since the last step still counts.
            p.Look = pads[i].Look + f.Look;
            p.Jump = pads[i].Jump || f.Jump; p.Fire |= pads[i].Fire; p.Reload |= pads[i].Reload; p.Aim |= pads[i].Aim;
            pads[i] = p;
        }
        int bot = brain == null ? -1 : thief == 1 ? 0 : 1;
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
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // the police come when this runs out: see HeistSim
        if (sim.Outcome == 0 || ended) return;
        ended = true;
        SlowMo.Play(0.25f, 0.9f);
        DeclareWinner(sim.Outcome == 1 ? thief : 1 - thief);
    }

    public override float[] HudData() => sent = now.Write(sent);
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
