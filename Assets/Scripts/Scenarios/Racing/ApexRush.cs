using Racing;
using Racing.Sim;
using UnityEngine;

/// <summary>
/// Three laps of a neon circuit through traffic, first of the two players over the line wins.
///
/// The racing itself is in Sim/ (no scene objects, 120 steps a second); everything on screen is in RaceView.
/// Between them goes a RaceState, which is also what online play sends, so the joiner draws the race itself.
/// </summary>
public class ApexRush : Scenario
{
    public override string Title => "Apex Rush";
    public override Briefing Briefing => new Briefing
    {
        View = "Racing",
        Goal = "Finish three laps before your rival. The other cars are only traffic.",
        TimeUp = "Furthest ahead wins",
        Rules = new[]
        {
            ("Power-ups", "Drive through a box. You can store three and scroll between them. If you're behind you get more rockets, turbos and wormholes, if you're ahead more shields and mines."),
            ("Drifting", "Steer and hold drift. The longer you slide, the bigger the slingshot when you let go."),
            ("Boost", "Drifting and driving close behind others fill the bar."),
            ("Phase", "For a second and a half, rockets, mines and cars go straight through you. Recharges in 15 seconds."),
            ("Side lanes", "Follow the signs. They're narrow, but have more boxes."),
            ("Contact", "Ram your rival's tail to spin them round."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Steer, gas, brake", "[W] [A] [S] [D]", "[Arrows]", "[Stick] [RT] [LT]"),
            new Briefing.Binding("Drift", "Hold [Space]", "Hold [Enter]", "Hold [RB]"),
            new Briefing.Binding("Boost", "[Left Shift]", "[Right Shift]", "[A]"),
            new Briefing.Binding("Power-up", "[E]", "[Right Ctrl]", "[X]"),
            new Briefing.Binding("Next power-up", "[Q] or [Wheel]", "[Comma]", "[Right stick]"),
            new Briefing.Binding("Phase", "[F]", "[Period]", "[Y]"),
            new Briefing.Binding("Music on/off", "[M]", "[M]", ""),
        },
    };
    public override float TimeLimit => 240f;
    public override bool BuiltByJoiner => true;

    static Track track;      // the same every time, so only worked out once
    static ApexRush current; // owns the render settings below
    static float oldShadowDistance;

    Race race; // null for the joiner
    RaceStream stream;
    RaceView view;
    readonly RaceState now = new RaceState();
    readonly CarInput[] inputs = new CarInput[Race.Players];
    float leftover;
    float[] sent;

    public override void BuildWorld()
    {
        if (track == null) track = new Track();
        if (current == null) oldShadowDistance = QualitySettings.shadowDistance;
        current = this;
        QualitySettings.shadowDistance = 180f;

        view = new RaceView(transform, track);
        if (NetSession.Mode == NetSession.Role.Client) { stream = new RaceStream(track); return; }
        race = new Race(track, Bot.BySkill(0.95f, 1f), Random.Range(1, 1000000));
        race.Computer[1] = Bot.Active;
        now.Take(race, 1, 0);
        view.Update(now, 0);
    }

    void OnDestroy()
    {
        if (current != this) return; // the next race has already been set up
        current = null;
        QualitySettings.shadowDistance = oldShadowDistance;
        RenderSettings.skybox = null;
        Resources.UnloadUnusedAssets();
    }

    protected override void Update()
    {
        if (view == null) return;
        // Long hitches slow the game down rather than teleporting the cars.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (race != null)
        {
            bool running = IsPlaying || HasResult;
            if (running) Drive(dt);
            now.Take(race, leftover / Race.Dt, running ? Time.timeScale : 0);
        }
        else if (!stream.Sample(now, dt)) return;
        view.Update(now, dt);
        base.Update();
    }

    void Drive(float dt)
    {
        for (int i = 0; i < inputs.Length; i++)
        {
            var d = Controls.Drive(i);
            inputs[i] = new CarInput { steer = d.Steer, throttle = d.Gas, brake = d.Brake, drift = d.Drift, boost = d.Boost, use = d.Item, scroll = d.Scroll, phase = d.Phase };
        }
        for (leftover += dt; leftover >= Race.Dt; leftover -= Race.Dt)
        {
            race.Step(inputs);
            for (int i = 0; i < Race.Players; i++) now.Note(i, race.Cars[i]);
        }
        Car a = race.Cars[0], b = race.Cars[1];
        if (a.finishTime >= 0 || b.finishTime >= 0) DeclareWinner(a.place < b.place ? 0 : 1);
    }

    protected override int DecideOnTimeout() =>
        race.Cars[0].pose.progress == race.Cars[1].pose.progress ? -1 : race.Cars[0].pose.progress > race.Cars[1].pose.progress ? 0 : 1;

    public override float[] HudData() => sent = now.Write(sent);
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data)
    {
        if (view != null) view.DrawHud(now);
    }
}
