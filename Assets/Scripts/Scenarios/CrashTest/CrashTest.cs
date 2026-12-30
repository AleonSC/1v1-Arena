using Crash;
using Crash.Sim;
using UnityEngine;

/// <summary>
/// First-person knife fight between two testers in a crash-test lab, among the dummies. A jab hits what it is aimed at, and
/// only that: arms get slow and unsteady, legs limp, and a limb that has had enough stops working.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in CrashView. Between them
/// goes a CrashState, which is also what online play sends, so the joiner draws the lab itself. The models and the light
/// in it are made in Blender: see Art/CrashTest.
/// </summary>
public class CrashTest : Scenario
{
    public override string Title => "Crash Test";
    public override Briefing Briefing => new Briefing
    {
        View = "Fighting Game",
        Goal = "Win the knife fight, or take out both their arms.",
        TimeUp = "Least damage taken wins",
        Rules = new[]
        {
            ("Breath", "Every jab costs some. Without it you're slow and weak."),
            ("Shield", "It's small. Aim it at the knife, then stab back."),
            ("Parry", "Stab at a knife that's coming. It leaves them wide open."),
            ("Limbs", "A stab in the leg makes them stumble. A lost knife arm costs the shield."),
            ("Sled", "When the alarm goes, get off the rails."),
        },
        Controls = new[]
        {
            Briefing.Look, Briefing.Move,
            new Briefing.Binding("Jab", "[Click]", "[RT]"),
            new Briefing.Binding("Shield up", "Hold [Right click]", "Hold [LT]"),
            new Briefing.Binding("Crouch", "Hold [C]", "Hold [B]"),
            new Briefing.Binding("Sprint", "Hold [Left Shift]", "Hold [A]"),
            new Briefing.Binding("Music", "[M]", ""),
        },
        Moves = new[]
        {
            new Briefing.Binding("Parry", "[Click] on a knife that's coming", "[RT] on a knife that's coming"),
            new Briefing.Binding("Heavy stab", "Hold [Click]", "Hold [RT]"),
            new Briefing.Binding("Feint", "Hold [Click] then [Right click]", "Hold [RT] then [LT]"),
        },
    };
    public override bool UsesMouse => true;
    public override int WinsNeeded => 2;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 12f;

    const float Dt = 1f / 60f;

    CrashSim sim; // null for the joiner
    Brain brain;
    CrashStream stream;
    CrashView view;
    readonly CrashState now = new CrashState();
    readonly CrashState before = new CrashState(), after = new CrashState(); // the last two steps
    readonly Pad[] pads = new Pad[2], held = new Pad[2];
    float leftover;
    float[] sent;
    bool ended;

    // Online, the joiner sends how often they clicked, and the time of the moment that was on their screen at the last click.
    readonly float[] mine = new float[2];
    int theirClicks = -1;
    bool wasDown;

    public override void BuildWorld()
    {
        view = new CrashView(transform);
        if (NetSession.Mode == NetSession.Role.Client) { stream = new CrashStream(); return; }

        int seed = Random.Range(1, 1000000);
        sim = new CrashSim(seed);
        if (Bot.Active) brain = new Brain(sim, 1, Bot.Skill, seed + 1);
        before.Take(sim, 0f);
        after.Take(sim, 0f);
        now.Take(sim, 0f);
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
            bool going = IsPlaying || HasResult; // whoever lost still has to fall over
            if (going) Run(dt);
            after.Take(sim, going ? Time.timeScale : 0f);
            Between();
        }
        else
        {
            Press();
            if (!stream.Sample(now, dt)) return;
        }
        view.Update(now, dt, stream?.Newest);
        base.Update();
    }

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            if (sim.Outcome != 0) { pads[i] = held[i] = default; continue; }
            var f = Controls.Fps(i);
            bool far = i == 1 && NetSession.Mode == NetSession.Role.Host; // their clicks come through JoinerSent
            held[i] = new Pad { Move = f.Move, Fire = f.Fire && !far, Hold = f.Fire, Aim = f.Aim, Crouch = f.Crouch, Sprint = f.Sprint };
            var p = held[i];
            p.Saw = pads[i].Saw;
            // Whatever was tapped or turned since the last step still counts.
            p.Look = pads[i].Look + f.Look;
            p.Fire |= pads[i].Fire;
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
            // Pointing doesn't wait for that.
            now.Fighters[i].AimYaw = after.Fighters[i].AimYaw + pads[i].Look.x;
            now.Fighters[i].AimPitch = Mathf.Clamp(after.Fighters[i].AimPitch + pads[i].Look.y, -Rules.LookDown, Rules.LookUp);
        }
    }

    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // the rules decide what happens when it runs out: see CrashSim
        if (sim.Outcome == 0 || ended) return;
        ended = true;
        SlowMo.Play(0.3f, 0.8f);
        DeclareWinner(sim.Outcome == 3 ? -1 : sim.Outcome - 1);
    }

    /// <summary>Joiner: takes down a click, along with what was on the screen.</summary>
    void Press()
    {
        if (GameManager.Paused) { wasDown = true; return; } // that's the menu they click on
        bool down = Controls.LocalFps().Fire;
        if (down && !wasDown) { mine[0]++; mine[1] = now.Time; }
        wasDown = down;
    }

    public override float[] JoinerData() => stream != null && !NetSession.Watching ? mine : null;

    public override void JoinerSent(float[] data)
    {
        if (sim == null || data == null || data.Length != mine.Length) return;
        int clicks = Mathf.RoundToInt(data[0]), more = clicks - theirClicks;
        bool counts = theirClicks >= 0 && more > 0 && more < 20 && IsPlaying; // otherwise it's from the round before, or before the start
        theirClicks = clicks;
        if (!counts) return;
        pads[1].Fire = true;
        pads[1].Saw = data[1];
    }

    public override float[] HudData() => sent = after.Write(sent);
    public override Vector2 Unturned => pads[1].Look;
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
