using Masked;
using Masked.Sim;
using UnityEngine;

/// <summary>
/// Seen from above: a masked ball. Both players are somebody in the crowd, and nobody is told who. Run three errands without
/// being noticed, or work out who your rival is and shoot them. Shooting anybody else loses.
///
/// A prototype, in plain shapes. The game itself is in Masquerade/Sim (no scene objects, 60 steps a second); BallView and
/// BallHud draw it. Between them goes a BallState, which is also what online play sends, so the joiner draws the ball itself.
/// </summary>
public class Masquerade : Scenario
{
    public override string Title => "Masquerade";
    public override Briefing Briefing => new Briefing
    {
        View = "Top-down",
        Goal = "Run three errands without being noticed, or find your rival in the crowd and shoot them",
        TimeUp = "Most errands wins",
        Rules = new[]
        {
            ("Find yourself", "Nobody is marked, not even you. Move a little and see which guest does the same."),
            ("Blend in", "Everybody else is just a guest. They stroll, linger and bow. So should you."),
            ("Errands", "Bow at the three golden circles. A chime tells everybody, a moment later: who was standing there?"),
            ("Lie low", $"After a chime, your next errand doesn't count for {Rules.LieLow:0} seconds."),
            ("Pistol", "Drawing takes a second and everybody sees it. Let go to shoot whoever is circled: anybody but your rival, and you lose."),
            ("It's getting late", "Guests go home as midnight nears. There are fewer and fewer to hide behind."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Walk, aim", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Bow (errand)", "Tap [Space]", "Tap [Enter]", "Tap [A]"),
            new Briefing.Binding("Draw the pistol", "Hold [Space]", "Hold [Enter]", "Hold [A]"),
            new Briefing.Binding("Shoot", "Let go", "Let go", "Let go"),
            new Briefing.Binding("Put it away", "Let go early", "Let go early", "Let go early"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const float Dt = 1f / 60f;
    /// <summary>How long everybody can see who was who before the result comes up.</summary>
    const float EndingSeconds = 2.4f;

    BallSim sim; // null for the joiner
    Brain brain;
    BallView view;
    readonly BallState now = new BallState();
    readonly Pad[] pads = new Pad[2];
    readonly bool[] tapped = new bool[2];
    float leftover, after;
    float[] sent;
    bool ended, ready;

    public override void BuildWorld()
    {
        view = new BallView(transform);
        if (NetSession.Mode == NetSession.Role.Client) return;

        int seed = Random.Range(1, 1000000);
        sim = new BallSim(seed);
        if (Bot.Active) brain = new Brain(sim, 1, Bot.Skill, seed + 1);
        now.Take(sim);
        ready = true;
        view.Update(now, 0f);
    }

    protected override void Update()
    {
        if (!ready) return;
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            if (IsPlaying || HasResult) Run(dt);
            now.Take(sim);
            Hear();
        }
        view.Update(now, dt);
        base.Update();
    }

    void Run(float dt)
    {
        for (int p = 0; p < 2; p++)
        {
            tapped[p] |= Controls.ActionPressed(p); // even if it's over before the next step
            pads[p] = new Pad { Move = new Vector2(Controls.Horizontal(p), Controls.Vertical(p)), Action = Controls.ActionHeld(p) || tapped[p] };
        }
        for (leftover += dt; leftover >= Dt; leftover -= Dt)
        {
            if (brain != null) pads[1] = brain.Think(Dt);
            sim.Step(pads[0], pads[1], Dt);
            for (int p = 0; p < 2; p++)
            {
                tapped[p] = false;
                pads[p].Action = Controls.ActionHeld(p);
            }
        }
        if (sim.End != Ending.None) after += dt;
    }

    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // midnight is for BallSim to call
        if (sim.End == Ending.None || ended || after < EndingSeconds) return;
        ended = true;
        DeclareWinner(sim.Winner);
    }

    /// <summary>Sounds: the joiner hears them too (see Sfx).</summary>
    void Hear()
    {
        foreach (var m in sim.Moments)
            switch (m.Kind)
            {
                case Happening.Chime: Sfx.Play(Sound.Ding); break;
                case Happening.GunOut: Sfx.Play(Sound.Bolt); break;
                case Happening.GunAway: Sfx.Play(Sound.Reload, 0.5f); break;
                case Happening.Startle: Sfx.Play(Sound.Cheer, 0.45f, 1.5f); break;
                case Happening.Shot: Sfx.Play(Sound.Sniper); Sfx.Play(Sound.Stomp, 0.7f, 0.7f); break;
                case Happening.Midnight: Sfx.Play(Sound.Ding, 1f, 0.5f); break;
            }
        sim.Moments.Clear();
    }

    public override float[] HudData() => sim != null ? sent = now.Write(sent) : null;
    public override void Mirrored(float[] data) => ready |= now.Read(data);

    public override void DrawHud(float[] data) { if (ready) BallHud.Draw(now, view); }
}
