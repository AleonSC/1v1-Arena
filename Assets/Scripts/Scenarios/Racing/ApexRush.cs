using Foresight;
using Racing;
using Racing.Sim;
using UnityEngine;

/// <summary>
/// Three laps of a neon circuit (a different one every time) through traffic, first of the two players over the line wins.
///
/// The racing itself is in Sim/ (no scene objects, 120 steps a second); everything on screen is in RaceView.
/// Between them goes a RaceState. Online, the joiner's machine runs the race as well: see Sim/Online.cs.
/// </summary>
public class ApexRush : Scenario
{
    public override string Title => "Apex Rush";
    public override Briefing Briefing => new Briefing
    {
        View = "Racing",
        Goal = "Finish three laps before your rival. The other cars are traffic.",
        TimeUp = "Furthest ahead wins",
        Rules = new[]
        {
            ("Power-ups", "Drive through boxes and store up to three. Side lanes have more."),
            ("Drift", "Hold it while you steer. Longer slides, bigger slingshot."),
            ("Boost", "Drift or drive close behind others to fill it."),
            ("Phase", "Rockets, mines and cars pass through you for a moment."),
            ("Ram", "Hit your rival's tail to spin them round."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Steer, gas, brake", "[W] [A] [S] [D]", "[Arrows]", "[Stick] [RT] [LT]"),
            new Briefing.Binding("Drift", "Hold [Space]", "Hold [Enter]", "Hold [LB]"),
            new Briefing.Binding("Boost", "[Left Shift]", "[Right Shift]", "[RB]"),
            new Briefing.Binding("Power-up", "[E]", "[Right Ctrl]", "[X]"),
            new Briefing.Binding("Next power-up", "[Q] or [Wheel]", "[Comma]", "[Right stick]"),
            new Briefing.Binding("Phase", "[F]", "[Period]", "[Y]"),
            new Briefing.Binding("Music", "[M]", "[M]", ""),
        },
    };
    public override float TimeLimit => 240f;
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 180f;

    static int last = -1;    // the circuit of the race before
    static ApexRush current; // whose sky it is

    /// <summary>Any circuit but the one from last time.</summary>
    static Track Anywhere()
    {
        int n = Random.Range(0, last < 0 ? Layout.All.Length : Layout.All.Length - 1);
        if (last >= 0 && n >= last) n++;
        return Track.Of(last = n);
    }

    Track track;
    Race race; // null for the joiner
    Hands hands; // the host's, for the joiner's car
    RaceFollower follower; // the joiner's
    RaceStream stream; // for someone who only watches
    RaceView view;
    readonly RaceState now = new RaceState();
    readonly CarInput[] inputs = new CarInput[Race.Players];
    float leftover;
    int stride;

    public override void BuildWorld()
    {
        current = this;
        Controls.DriftLeft = true; // for the joiner too: their machine reads their own gamepad
        if (NetSession.Mode == NetSession.Role.Client) return; // the host says which circuit it is: see Mirrored

        track = Anywhere();
        view = new RaceView(transform, track);
        int seed = Random.Range(1, 1000000);
        race = new Race(track, Bot.BySkill(0.95f, 1f), seed);
        if (NetSession.Mode == NetSession.Role.Host) hands = new Hands(seed, Presses.Taps, track.Which);
        race.Computer[1] = Bot.Active;
        now.Take(race, 1, 0);
        view.Update(now, 0);
    }

    void OnDestroy()
    {
        if (current != this) return; // the next race has already been set up
        current = null;
        Controls.DriftLeft = false;
        RenderSettings.skybox = null;
        Surroundings.Leave();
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
        else if (follower != null)
        {
            follower.Run(dt, Presses.Pack(Feet(1)));
            if (!follower.Ready) return;
            now.Take(follower);
        }
        else if (stream == null || !stream.Sample(now, dt)) return;
        view.Update(now, dt);
        base.Update();
    }

    void Drive(float dt)
    {
        inputs[0] = Feet(0);
        CarInput second = Feet(1);
        stride = Mathf.CeilToInt(dt / Race.Dt);
        for (leftover += dt; leftover >= Race.Dt; leftover -= Race.Dt)
        {
            inputs[1] = hands != null ? Presses.Unpack((int)hands.For(race.Tick + 1, Presses.Pack(second))) : second;
            race.Step(inputs);
        }
        Car a = race.Cars[0], b = race.Cars[1];
        if (a.finishTime >= 0 || b.finishTime >= 0) DeclareWinner(a.place < b.place ? 0 : 1);
    }

    static CarInput Feet(int player)
    {
        var d = Controls.Drive(player);
        return new CarInput { steer = d.Steer, throttle = d.Gas, brake = d.Brake, drift = d.Drift, boost = d.Boost, use = d.Item, scroll = d.Scroll, phase = d.Phase };
    }

    protected override int DecideOnTimeout() =>
        race.Cars[0].pose.progress == race.Cars[1].pose.progress ? -1 : race.Cars[0].pose.progress > race.Cars[1].pose.progress ? 0 : 1;

    public override float[] HudData() => hands?.Write(race, now.pace, leftover, stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || data.Length < 40) return;
        if (view == null) view = new RaceView(transform, track = Track.Of(Word.Of(data).About));
        if (NetSession.Watching) (stream = stream ?? new RaceStream(track)).Add(data);
        else (follower = follower ?? new RaceFollower(track)).Receive(data);
    }

    public override float[] JoinerData() => NetSession.Watching ? null : follower?.Send();
    public override void JoinerSent(float[] data) => hands?.Hear(data, race.Tick);

    public override void DrawHud(float[] data)
    {
        if (view != null) view.DrawHud(now);
    }
}
