using Chute;
using Chute.Sim;
using UnityEngine;

/// <summary>
/// Two people jump out of a plane after the only parachute. Dive for it, tear it off each other, mind the geese. Whoever has it on
/// when it opens wins; the other one lands anyway.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in ChuteView. Between them goes a
/// ChuteState, which is also what online play sends, so the joiner draws the sky itself. The models are made in Blender: see
/// Art/Chute.
/// </summary>
public class GoldenParachute : Scenario
{
    public override string Title => "Golden Parachute";
    public override Briefing Briefing => new Briefing
    {
        View = "Behind you",
        Goal = "Two of you jump, with one parachute. Have it on your back when it opens.",
        Rules = new[]
        {
            ("Catch it", "Dive to get down to it, and touch it."),
            ("Buckles", "While you have it on, it buckles itself up. The fourth buckle opens it, and you win."),
            ("Too low", "At 420 m it opens by itself, for whoever has it."),
            ("Fight for it", "A lunge grabs it. Then both of you tug: hammer the button. Buckles help to hold on."),
            ("Mind your way", "Geese and falling pianos cost you a buckle, or the parachute. Balloons just bounce."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Steer", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Dive (let go to brake)", "Hold [Space]", "Hold [Right Shift]", "Hold [A]"),
            new Briefing.Binding("Lunge, or roll away with it on", "[Click] or [F]", "[Enter]", "[RT]"),
            new Briefing.Binding("Tug", "Hammer [Click] or [F]", "Hammer [Enter]", "Hammer [RT]"),
            new Briefing.Binding("Music on/off", "[M]", "[M]", ""),
        },
    };
    public override bool UsesMouse => true;
    public override bool Endless => true; // the ground sees to that
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 40f;

    const float Dt = 1f / 60f;

    ChuteSim sim; // null for the joiner
    Brain brain;
    ChuteStream stream;
    ChuteView view;
    readonly ChuteState now = new ChuteState(), before = new ChuteState(), after = new ChuteState(); // the last two: the last two steps
    readonly Pad[] pads = new Pad[2];
    readonly bool[] held = new bool[2];
    readonly float[] scratch = ChuteState.Scratch;
    float[] sent;
    float leftover, clock;
    bool stepped; // since the hands were last read

    public override void BuildWorld()
    {
        view = new ChuteView(transform);
        if (NetSession.Mode == NetSession.Role.Client) { stream = new ChuteStream(); return; }

        int seed = Random.Range(1, 1000000);
        sim = new ChuteSim(seed);
        if (Bot.Active) brain = new Brain(sim, 1, Bot.Skill, seed + 1);
        Freeze();
        now.Take(sim, clock, 0f);
        view.Update(now, 0f);
    }

    void OnDestroy()
    {
        view?.Destroy();
        Resources.UnloadUnusedAssets();
    }

    /// <summary>Nothing moves but the clock.</summary>
    void Freeze() { before.Take(sim, clock, Time.timeScale); after.Take(sim, clock, Time.timeScale); }

    protected override void Update()
    {
        if (view == null) return;
        // Long hitches slow the game down rather than dropping people through a piano.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            if (IsPlaying || HasResult) Run(dt); else { clock += dt; Freeze(); }
            now.Blend(before, after, leftover / Dt);
        }
        else if (!stream.Sample(now, dt)) return;
        view.Update(now, dt);
        base.Update();
    }

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            var f = Controls.Fps(i);
            bool grab = f.Fire || f.Extra;
            // A tap since the last step still counts.
            pads[i] = new Pad { Move = f.Move, Dive = f.JumpHeld || f.Crouch || f.Aim, Grab = grab && !held[i] || !stepped && pads[i].Grab };
            held[i] = grab;
        }
        stepped = false;
        for (leftover += dt; leftover >= Dt; leftover -= Dt)
        {
            stepped = true;
            clock += Dt;
            if (brain != null) pads[1] = brain.Think(Dt);
            before.Take(sim, clock - Dt, Time.timeScale);
            sim.Step(pads[0], pads[1], Dt);
            after.Take(sim, clock, Time.timeScale);
            pads[0].Grab = pads[1].Grab = false;
        }
    }

    protected override void Tick()
    {
        // The result comes up over the field, while there's still something to look at.
        if (sim != null && (sim.Phase == Phase.Land && sim.PhaseTime > ChuteView.Watch || sim.Phase == Phase.Done)) DeclareWinner(sim.Winner);
    }

    static readonly float[] alone = new float[1];
    /// <summary>Only somebody online needs to be told.</summary>
    public override float[] HudData() => sim == null || NetSession.Mode != NetSession.Role.Host ? alone : sent = after.Write(sent, scratch);
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
