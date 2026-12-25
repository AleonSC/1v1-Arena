using Hushed;
using Hushed.Sim;
using UnityEngine;

/// <summary>
/// Two killers who know each other's face, on a platform at rush hour. Whoever is hit three times loses, and so does whoever gets
/// noticed. If neither has happened when the last train comes, both get on it, and it's knives.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in HushView. Between them goes a
/// HushState, which is also what online play sends, so the joiner draws the station itself. The models are made in Blender: see
/// Art/Hush.
/// </summary>
public class Hush : Scenario
{
    public override string Title => "Hush";
    public override Briefing Briefing => new Briefing
    {
        View = "Over the shoulder",
        Goal = "Your rival is somewhere on this platform. Hit them three times, or get them noticed, and don't be noticed yourself. Still standing when the last train comes? Then it's knives on board.",
        TimeUp = "Next stop: whoever has more health",
        Rules = new[]
        {
            ("Eyes", "Shooting, running or bleeding while people look fills your attention bar. Full: the police have you."),
            ("Trains", "While one roars through, nobody notices a shot. The boards say when."),
            ("The crowd", "Good cover, but hitting one of them fills half your bar."),
            ("Turning heads", "Shoot a lamp or a window near your rival, and everybody looks at them."),
            ("Wounds", "You leave a trail until you stand still and press on it."),
            ("Knives", "A guard stops a slash, a stab goes through a guard, a slash beats a stab. Guard at the last moment to parry."),
        },
        Controls = new[]
        {
            Briefing.Look,
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Shoot  ·  slash, hold to stab", "[Click]", "[Enter]", "[RT]"),
            new Briefing.Binding("Steady the pistol  ·  guard", "Hold [Right click]", "Hold [O]", "Hold [LT]"),
            new Briefing.Binding("Hurry  ·  dodge", "[Left Shift] / [Space]", "[Right Shift]", "[A]"),
            new Briefing.Binding("Press on a wound", "Hold [R]", "Hold [U]", "Hold [X]"),
            new Briefing.Binding("Music on/off", "[M]", "[M]", ""),
        },
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const float Dt = 1f / 60f;
    /// <summary>How long everyone watches the end before the round is called.</summary>
    const float Watch = 3f;

    static Hush current; // owns the render settings below
    static float oldShadowDistance;

    HushSim sim; // null for the joiner
    Brain brain;
    HushStream stream;
    HushView view;
    readonly HushState now = new HushState();
    readonly HushState before = new HushState(), after = new HushState(); // the last two steps
    readonly Pad[] pads = new Pad[2], held = new Pad[2];
    float leftover, over;
    bool stepped; // since the hands were last read
    float[] post;
    static readonly float[] alone = new float[1];

    public override void BuildWorld()
    {
        if (current == null) oldShadowDistance = QualitySettings.shadowDistance;
        current = this;
        QualitySettings.shadowDistance = 1f; // nothing here casts any: the light is all worked out beforehand
        view = new HushView(transform);
        if (NetSession.Mode == NetSession.Role.Client) { stream = new HushStream(); return; }

        int seed = Random.Range(1, 1000000);
        sim = new HushSim(seed);
        if (Bot.Active) brain = new Brain(sim, 1, Bot.Skill, seed + 1);
        before.Take(sim, 0f);
        after.Take(sim, 0f);
        now.Take(sim, 0f);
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
        float dt = Mathf.Min(Time.deltaTime, 0.1f); // long hitches slow the game down
        if (sim != null)
        {
            if (IsPlaying || HasResult) Run(dt);
            else { sim.Idle(dt); before.Take(sim, Time.timeScale); after.Take(sim, Time.timeScale); }
            Between();
        }
        else if (!stream.Sample(now, dt)) return;
        view.Update(now, dt, stream?.Newest);
        base.Update();
    }

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            if (sim.Outcome != 0) { pads[i] = held[i] = default; continue; }
            if (stepped) pads[i] = default; // all of that has been dealt with
            var f = Controls.Fps(i);
            held[i] = new Pad { Move = f.Move, Fire = f.Fire, Ready = f.Aim, Hurry = f.Sprint || f.JumpHeld, Press = f.Reload };
            var p = held[i];
            // Whatever was tapped or turned since the last step still counts.
            p.Look = pads[i].Look + f.Look;
            p.Fire |= pads[i].Fire;
            p.Ready |= pads[i].Ready;
            p.Hurry |= f.Jump || pads[i].Hurry;
            pads[i] = p;
        }
        stepped = false;
        for (leftover += dt; leftover >= Dt; leftover -= Dt)
        {
            stepped = true;
            if (brain != null && sim.Outcome == 0) pads[1] = brain.Think(Dt);
            before.Take(sim, Time.timeScale);
            sim.Step(pads[0], pads[1], Dt);
            after.Take(sim, Time.timeScale);
            held.CopyTo(pads, 0);
        }
        if (sim.Outcome != 0) over += dt;
    }

    /// <summary>Screens are often quicker than the rules: shows the moment in between the last two steps.</summary>
    void Between()
    {
        now.Blend(before, after, leftover / Dt);
        if (sim.Outcome != 0 || sim.Phase != Phase.Station) return;
        // Looking about doesn't wait for that.
        for (int i = 0; i < 2; i++)
            if (i == 0 || brain == null) HushView.Turn(now.Seats[i], after.Seats[i], pads[i].Look);
    }

    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // the rules decide what happens when it runs out: see HushSim.Train.cs
        if (sim.Outcome != 0 && over > Watch) DeclareWinner(sim.Outcome == 3 ? -1 : sim.Outcome - 1);
    }

    // ---------------------------------------------------------------- online

    /// <summary>Only somebody online needs to be told.</summary>
    public override float[] HudData() => sim == null || NetSession.Mode != NetSession.Role.Host ? alone : post = after.Write(post);
    public override void Mirrored(float[] data) => stream?.Add(data);
    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
