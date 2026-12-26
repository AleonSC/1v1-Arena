using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Quiz;
using Quiz.Sim;
using UnityEngine;

/// <summary>
/// A quiz show with trapdoors. Buzz in and answer, or dare your rival to. Every mistake costs a bolt of the trapdoor you stand on,
/// and there are four.
///
/// The game itself is in Sim/ (no scene objects); everything on screen is in QuizView. Between them goes a QuizState, which is also
/// what online play sends. The questions are in Resources/Quiz/Questions.txt, which says how to add some.
/// </summary>
public class DropQuiz : Scenario
{
    public override string Title => "Drop Quiz";
    public override Briefing Briefing => new Briefing
    {
        View = "One screen for both",
        Goal = "Know more than your rival. Every trapdoor hangs on four bolts, and every question costs somebody one.",
        Rules = new[]
        {
            ("Buzz", "The first to press answers. Buzz early and you don't get to read the rest."),
            ("Right or wrong", "Right costs them a bolt. Wrong, or too slow, costs you one."),
            ("Dare", "Buzz, then press it again: now they have to answer. Three dares each."),
            ("Nobody buzzes?", "Then both of you answer, in secret."),
            ("Numbers", "Turn your dial. The nearest wins. Exactly right gives you a bolt back."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Buzz, then dare", "[Space]", "[Enter]", "[A]"),
            new Briefing.Binding("Answer (the one on that side)", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Turn the dial", "[A] [D], faster [W] [S]", "[Left] [Right], faster [Up] [Down]", "[Left stick]"),
            new Briefing.Binding("Music on/off", "[M]", "[M]", ""),
        },
    };
    public override bool Endless => true; // there are only eight bolts
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 20f;

    const float Dt = 1f / 60f;
    /// <summary>How long a buzz waits, online, for one that was earlier.</summary>
    const float Grace = 0.2f;
    /// <summary>Into the fall: when the result comes up.</summary>
    const float Watch = 4.2f;

    QuizSim sim; // null for the joiner
    Bank bank;
    Brain brain;
    QuizStream stream;
    QuizView view;
    int seed, buzzes, heard;
    readonly QuizState now = new QuizState(), before = new QuizState(), after = new QuizState(); // the last two: the last two steps
    readonly Pad[] pads = new Pad[2];
    readonly float[] mine = new float[3];
    float[] sent;
    float leftover, total;
    bool stepped;

    public override void BuildWorld()
    {
        view = new QuizView(transform);
        if (NetSession.Mode == NetSession.Role.Client) { stream = new QuizStream(); return; }

        var text = Resources.Load<TextAsset>("Quiz/Questions");
        bank = new Bank(text != null ? text.text : "");
        foreach (string line in bank.Wrong) Debug.LogWarning("Questions.txt, not a question: " + line);
        Remember();
        seed = Random.Range(1, 1000000);
        sim = new QuizSim(bank, seed) { Grace = NetSession.Mode == NetSession.Role.Host ? Grace : 0f };
        if (Bot.Active) brain = new Brain(sim, 1, Bot.Skill, seed + 1);
        Freeze();
        now.Take(sim, seed, total, 0f);
        view.Update(now, 0f);
    }

    void OnDestroy()
    {
        if (bank != null) Keep();
        view?.Destroy();
        Resources.UnloadUnusedAssets();
    }

    // ---------------------------------------------------------------- what has been asked before

    const string Asked = "DropQuizAsked";

    void Remember()
    {
        foreach (string s in PlayerPrefs.GetString(Asked, "").Split(','))
            if (uint.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint key)) bank.Asked.Add(key);
    }

    void Keep() => PlayerPrefs.SetString(Asked, string.Join(",", bank.Asked.Select(k => k.ToString("x", CultureInfo.InvariantCulture))));

    // ---------------------------------------------------------------- every frame

    void Freeze() { before.Take(sim, seed, total, Time.timeScale); after.Take(sim, seed, total, Time.timeScale); }

    protected override void Update()
    {
        if (view == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            if (IsPlaying || HasResult) Run(dt); else { total += dt; Freeze(); }
            now.Blend(before, after, leftover / Dt);
        }
        else
        {
            if (!stream.Sample(now, dt)) return;
            // When they buzzed, by the question as it stood on their own screen: that's what counts.
            if (!NetSession.Watching && now.Phase == Phase.Ask && Controls.Pressed(1, Controls.Action)) { buzzes++; mine[0] = buzzes; mine[1] = now.Round; mine[2] = now.Clock; }
        }
        view.Update(now, dt);
        base.Update();
    }

    static Way Pick(int who) =>
        Controls.Pressed(who, Controls.Up) ? Way.Up : Controls.Pressed(who, Controls.Left) ? Way.Left : Controls.Pressed(who, Controls.Right) ? Way.Right : Controls.Pressed(who, Controls.Down) ? Way.Down : Way.None;

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            var old = pads[i];
            pads[i] = new Pad
            {
                Pick = Pick(i), Go = Controls.Pressed(i, Controls.Action),
                Turn = (Controls.Held(i, Controls.Right) ? 1 : 0) - (Controls.Held(i, Controls.Left) ? 1 : 0),
                Lift = (Controls.Held(i, Controls.Up) ? 1 : 0) - (Controls.Held(i, Controls.Down) ? 1 : 0),
            };
            if (stepped) continue;
            // A tap since the last step still counts.
            pads[i].Go |= old.Go;
            if (pads[i].Pick == Way.None) pads[i].Pick = old.Pick;
        }
        stepped = false;
        for (leftover += dt; leftover >= Dt; leftover -= Dt)
        {
            stepped = true;
            total += Dt;
            if (brain != null) pads[1] = brain.Think(Dt);
            // Their buzz comes with the time it was made: see JoinerSent.
            if (sim.Grace > 0f && (sim.Phase == Phase.Ask || sim.Phase == Phase.Close)) pads[1].Go = false;
            before.Take(sim, seed, total - Dt, Time.timeScale);
            sim.Step(pads[0], pads[1], Dt);
            after.Take(sim, seed, total, Time.timeScale);
            for (int i = 0; i < 2; i++) { pads[i].Go = false; pads[i].Pick = Way.None; }
        }
    }

    protected override void Tick()
    {
        if (sim != null && (sim.Phase == Phase.Fall && sim.Time > Watch || sim.Phase == Phase.Done)) DeclareWinner(sim.Winner);
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => stream != null ? mine : null;

    public override void JoinerSent(float[] data)
    {
        if (sim == null || data.Length < 3) return;
        int n = (int)data[0];
        if (n == heard) return;
        heard = n;
        // No further back than a very slow line explains.
        if (IsPlaying && (int)data[1] == sim.Round) sim.Buzz(1, Mathf.Clamp(data[2], sim.Clock - 0.4f, sim.Clock));
    }

    static readonly float[] alone = new float[1];
    /// <summary>Only somebody online needs to be told.</summary>
    public override float[] HudData() => sim == null || NetSession.Mode != NetSession.Role.Host ? alone : sent = after.Write(sent);
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
