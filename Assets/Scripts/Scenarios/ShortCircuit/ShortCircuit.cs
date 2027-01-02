using Rc;
using Rc.Sim;
using UnityEngine;

/// <summary>
/// Two remote control cars on a small track that both see all of. First each picks a car on the workbench, then they race over a road rug, through
/// the backyard, or along a chalk line on the sidewalk. The rules are in ShortCircuit/Sim (numbers in Rules.cs, the tracks in Track.cs), how it
/// looks in ShortCircuit/RcView.cs, and the places and models come from Art/ShortCircuit. This fits it into the arena.
///
/// Online the whole race is sent, and the joiner's machine runs its own a little ahead of it: see ShortCircuit/Sim/Online.cs.
/// </summary>
public class ShortCircuit : Scenario
{
    public override string Title => "Short Circuit";
    public override Briefing Briefing => new Briefing
    {
        View = "Racing Game",
        Goal = "Be the first to finish " + Rules.Laps + " laps.",
        TimeUp = "Whoever is ahead wins",
        Rules = new[]
        {
            ("Pick a car", "The buggy lands every jump, the monster truck shoves hardest, the rally car is the fastest."),
            ("Steering", "Left and right are the car's own. When it comes towards you, they are the other way round on the screen."),
            ("Boost", "Batteries fill it. So does drifting, and flying."),
            ("Off the track", "It's slower there. Get lost, and your car is put back."),
            ("Watch out", "The rug has a cat, the backyard mud and bumps, and the sidewalk's track crosses itself."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Steer, pick a car", "[A] [D]", "[Left stick]"),
            new Briefing.Binding("Gas", "[W]", "[RT]"),
            new Briefing.Binding("Brake, reverse", "[S]", "[LT]"),
            new Briefing.Binding("Drift (Hold), ready", "[Space]", "[B]"),
            new Briefing.Binding("Boost (Hold)", "[Left Shift]", "[A]"),
        },
    };
    public override float TimeLimit => Rules.RaceFor;
    public override bool ShowsClock => false; // the HUD has one when it matters
    public override bool BuiltByJoiner => true;
    public override bool OwnCountdown => true; // there are lights at the start, once both have a car
    public override float ShadowDistance => 36f;

    const float Frame = Rules.Frame;
    const float Ending = 4.5f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;
    static int last = -1;

    Game sim;
    RcView view;
    RcHud hud;
    RcAudio sound;
    Brain brain;
    Foresight.Hands line; // the host's, for what the joiner does
    RcFollower follower; // the joiner's, and of whoever watches
    Stick hand, tapped;
    bool open;
    float acc, ending;
    int happened, stride;

    /// <summary>Who sits at this machine, or -1.</summary>
    static int Me => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? Joined : 0;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        if (NetSession.Mode == NetSession.Role.Client) return; // the host says which place it is: see Mirrored
        int seed = Random.Range(1, 1000000), place = last < 0 ? Random.Range(0, Track.Count) : (last + Random.Range(1, Track.Count)) % Track.Count; // never the same twice running
        last = place;
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps, place);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin(new Game(seed, place));
        Show(0.02f);
    }

    void Begin(Game g)
    {
        sim = g;
        if (view == null)
        {
            view = new RcView(transform, g.Track.Place);
            hud = new RcHud(g.Track.Place);
            sound = new RcAudio(gameObject);
        }
        view.Reset(sim);
        hud.Reset(sim);
        hand = tapped = default;
    }

    void OnDestroy() { view?.Destroy(); Resources.UnloadUnusedAssets(); } // the places are large pictures

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        base.Update();
        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (open && Me >= 0 && Time.timeScale > 0f) Read();
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (view == null) return;
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Frame - 0.001f));
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(sim.Winner);
    }

    void Read()
    {
        var d = Controls.LocalDrive();
        hand = new Stick { Steer = d.Steer, Gas = d.Gas, Brake = d.Brake, Drift = d.Drift, Boost = d.Boost, Left = d.Steer < -0.5f, Right = d.Steer > 0.5f, Ok = Controls.OnPad ? d.Boost || d.Drift : d.Drift };
        // Pressed and let go between two steps: it still counts
        tapped.Left |= hand.Left; tapped.Right |= hand.Right; tapped.Ok |= hand.Ok;
    }

    /// <summary>For one step of the game: as it will be on every machine.</summary>
    Stick Taken()
    {
        var s = hand;
        s.Left |= tapped.Left; s.Right |= tapped.Right; s.Ok |= tapped.Ok;
        tapped = default;
        return Stick.Unpack(s.Pack());
    }

    /// <summary>The clock only runs during the race, and waits while the end is looked at.</summary>
    protected override void Tick() => TimeLeft = sim == null || sim.Over || sim.Phase != Phase.Race ? Mathf.Max(TimeLeft, 0f) + Time.deltaTime : Mathf.Max(sim.Left, 0.05f);

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) return;
        follower.Run(dt, hand.Pack());
        if (!follower.Ready) return;
        if (sim != follower.Sim)
        {
            Begin(follower.Sim);
            follower.Picture = view;
            happened = follower.EventCount;
        }
        open = sim.Tick > 0 || follower.Pace > 0f;
        view.Follow(follower.Before, sim);
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) Happen(follower.Events[happened % most]);
        Show(dt * follower.Pace);
    }

    void Advance()
    {
        if (open)
        {
            Stick a = Taken(), b = brain != null ? Stick.Unpack(brain.Think(sim, 1).Pack()) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.Cars[1].Held.Pack())) : default;
            sim.Step(IsPlaying ? a : default, IsPlaying ? b : default);
        }
        view.Tick(sim);
        foreach (var e in sim.Events) Happen(e);
        sim.Events.Clear();
    }

    void Happen(Rc.Sim.Event e)
    {
        view.Happen(sim, e, Me);
        hud.Happen(sim, e, Me);
        sound.Happen(sim, e, Me);
    }

    void Show(float dt)
    {
        view.Draw(sim, Me, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), dt);
        hud.Tick(sim, Me, dt);
        sound.Draw(sim, Me, view, open, dt);
    }

    /// <summary>The race ends by itself. Should its clock and the arena's ever disagree, whoever is ahead wins.</summary>
    protected override int DecideOnTimeout() => sim == null ? -1 : sim.Over ? sim.Winner : sim.First;

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data != null) (follower = follower ?? new RcFollower(NetSession.Watching)).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, Me, open);
    }

    public override void DrawCountdown(float left) { if (hud != null) hud.Wait = left; }
}
