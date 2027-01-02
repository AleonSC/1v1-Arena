using Chute;
using Chute.Sim;
using UnityEngine;

/// <summary>
/// Two people jump out of a plane after the only parachute. Dive for it, tear it off each other, mind the geese. Whoever has it on
/// when it opens wins; the other one lands anyway.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in ChuteView. Between them goes a
/// ChuteState. The models are made in Blender: see Art/GoldenParachute.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it, so that both of them are equally quick:
/// see Sim/Online.cs.
/// </summary>
public class GoldenParachute : Scenario
{
    public override string Title => "Golden Parachute";
    public override Briefing Briefing => new Briefing
    {
        View = "Skydiving Game",
        Goal = "Two of you, one parachute. Be wearing it when it opens.",
        Rules = new[]
        {
            ("Catch it", "Dive down to it and touch it."),
            ("Buckles", "They close while you wear it. The fourth one wins."),
            ("Too low", "At 420 m it opens for whoever has it."),
            ("Fight for it", "Lunge to grab it, then hammer the button to tug it away."),
            ("Watch out", "Geese and pianos cost you a buckle, or the parachute."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Steer", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Dive (let go: brake)", "Hold [Space]", "Hold [A]"),
            new Briefing.Binding("Lunge (wearing it: roll)", "[Click] or [F]", "[RT]"),
            new Briefing.Binding("Tug", "Hammer [Click] or [F]", "Hammer [RT]"),
            new Briefing.Binding("Music", "[M]", ""),
        },
    };
    public override bool UsesMouse => true;
    public override bool Endless => true; // the ground sees to that
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 40f;

    const float Dt = 1f / 60f;

    ChuteSim sim; // null for the joiner
    Brain brain;
    Foresight.Hands line; // the host's, for what the joiner does
    ChuteFollower follower; // the joiner's, and of whoever watches
    ChuteScreen screen;
    ChuteView view;
    ChuteState now = new ChuteState();
    readonly ChuteState before = new ChuteState(), after = new ChuteState(); // the last two: the last two steps
    readonly Pad[] pads = new Pad[2];
    readonly bool[] held = new bool[2];
    float leftover;
    int stride;
    bool stepped; // since the hands were last read

    public override void BuildWorld()
    {
        view = new ChuteView(transform);
        if (NetSession.Mode == NetSession.Role.Client)
        {
            screen = new ChuteScreen();
            follower = new ChuteFollower(NetSession.Watching) { Picture = screen };
            return;
        }

        int seed = Random.Range(1, 1000000);
        sim = new ChuteSim(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Pad.Taps);
        if (Bot.Active) brain = new Brain(sim, 1, Bot.Skill, seed + 1);
        Freeze();
        now.Take(sim);
        view.Update(now, 0f);
    }

    void OnDestroy()
    {
        view?.Destroy();
        Resources.UnloadUnusedAssets();
    }

    void Freeze() { before.Take(sim); after.Take(sim); }
    bool Going => IsPlaying || HasResult;

    protected override void Update()
    {
        if (view == null) return;
        // Long hitches slow the game down rather than dropping people through a piano.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            if (Going) Run(dt); else Freeze();
            now.Blend(before, after, leftover / Dt);
        }
        else
        {
            Read(1);
            follower.Run(dt, NetSession.Watching ? 0 : pads[1].Pack());
            pads[1].Grab = false; // it remembers that by itself
            if (!follower.Ready) return;
            now = screen.Show(follower);
        }
        view.Update(now, dt);
        base.Update();
    }

    void Read(int i)
    {
        var f = Controls.Fps(i);
        bool grab = f.Fire || f.Extra;
        // A tap since the last step still counts.
        pads[i] = new Pad { Move = f.Move, Dive = f.JumpHeld || f.Crouch || f.Aim, Grab = grab && !held[i] || !stepped && pads[i].Grab };
        held[i] = grab;
    }

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++) Read(i);
        stepped = false;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Dt - 0.001f));
        for (leftover += dt; leftover >= Dt; leftover -= Dt)
        {
            stepped = true;
            if (brain != null) pads[1] = brain.Think(Dt);
            else if (line != null) pads[1] = Pad.Unpack(line.For(sim.Tick + 1, sim.Divers[1].Pushed.Still.Pack()));
            before.Take(sim);
            sim.Step(pads[0], pads[1], Dt);
            after.Take(sim);
            pads[0].Grab = pads[1].Grab = false;
        }
    }

    protected override void Tick()
    {
        // The result comes up over the field, while there's still something to look at.
        if (sim != null && (sim.Phase == Phase.Land && sim.PhaseTime > ChuteView.Watch || sim.Phase == Phase.Done)) DeclareWinner(sim.Winner);
    }

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) { if (sim != null) line?.Hear(data, sim.Tick); }
    static readonly float[] alone = new float[1];
    /// <summary>Only somebody online needs to be told.</summary>
    public override float[] HudData() => line == null ? alone : line.Write(sim, Going ? Time.timeScale : 0f, Mathf.Max(0f, leftover), stride);
    public override void Mirrored(float[] data) => follower?.Receive(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
