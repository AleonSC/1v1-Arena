using Hushed;
using Hushed.Sim;
using UnityEngine;

/// <summary>
/// Two killers who know each other's face, on a platform at rush hour. Whoever is hit three times or knifed from behind loses, and
/// so does whoever gets noticed. If neither has happened when the last train comes, both get on it, and it's knives.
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
        View = "Stealth Game",
        Goal = "Find your rival in the crowd. Hit them three times, or knife them from behind.",
        TimeUp = "Most health wins",
        Rules = new[]
        {
            ("Shots", "Only people right beside you notice. The third time, they fetch a guard: leave the area."),
            ("Attention", "Running or bleeding in view fills your bar. Full: you're caught."),
            ("Quiet kill", "Stroll up right behind your rival while nobody near is looking."),
            ("Trains", "While one roars through, nobody notices a shot."),
            ("Distract", "Shoot a lamp or window near your rival: everybody looks at them."),
            ("Wounds", "You leave a trail until you stand still and press on it."),
            ("Knives", "On the packed last train: small cuts, up to three in a row. Blocking takes breath."),
        },
        Controls = new[]
        {
            Briefing.Look,
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Shoot · knife", "[Click]", "[RT]"),
            new Briefing.Binding("Steady aim · block", "Hold [Right click]", "Hold [LT]"),
            new Briefing.Binding("Hurry · slip aside", "[Left Shift] / [Space]", "[A]"),
            new Briefing.Binding("Press on wound", "Hold [R]", "Hold [X]"),
            new Briefing.Binding("Music", "[M]", ""),
        },
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 1f; // nothing here casts any: the light is all worked out beforehand
    // The film before the round: see HushFilm.
    public override float IntroSeconds => HushFilm.Seconds;
    public override bool IntroEndsInBlack => true;
    public override void DrawOpening() => view?.DrawOpening();

    const float Dt = 1f / 60f;
    /// <summary>How long everyone watches the end before the round is called.</summary>
    const float Watch = 3f;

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

    void OnDestroy() => Resources.UnloadUnusedAssets();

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
        view.IntroAt = IntroAt;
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
    public override Vector2 Unturned => pads[1].Look;
    public override void Mirrored(float[] data) => stream?.Add(data);
    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
