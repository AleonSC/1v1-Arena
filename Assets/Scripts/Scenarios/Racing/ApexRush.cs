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
    public override string Instructions => "Three laps: beat your rival to the flag. Boxes hold power-ups, side lanes hold more of them. A wormhole takes you past whoever is in front. Shove your rival's tail to spin them. Hold a drift to charge a slingshot, then let go. Drift and slipstream to fill your boost. Phase out, and rockets, mines and cars go straight through you.";
    public override string ControlsHint => "P1: W A S D drive, Space drift, Left Shift boost, E item, F phase      P2: Arrows drive, Enter drift, Right Shift boost, Right Ctrl item, Period phase";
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
            inputs[i] = new CarInput { steer = d.Steer, throttle = d.Gas, brake = d.Brake, drift = d.Drift, boost = d.Boost, use = d.Item, phase = d.Phase };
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
