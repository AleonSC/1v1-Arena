using Strip;
using Strip.Sim;
using UnityEngine;

/// <summary>
/// A drag race in a comic, driven to a song: tap the gas on the beat to feed the engine, and change gear when the beat drops. First to
/// two runs, each quicker than the one before, in another place and to another song (Sim/Tour.cs).
///
/// The race itself is in Sim/ (no scene objects, 120 steps a second), and what there is to play in Sim/Chart.cs, which the song is
/// made from as well (StripSongs). Everything on screen is in StripView, inked by StripPage, with StripHud on top. Online, each
/// machine drives its own car against lights that both know beforehand: see Sim/Online.cs. The models are made in Blender: Art/Redline.
/// </summary>
public class Redline : Scenario
{
    public override string Title => "Redline";
    public override Briefing Briefing => new Briefing
    {
        View = "Racing Game",
        Goal = $"Drive to the beat and cross the line first. First to {Rules.ToWin} runs, each in a new place with a new song.",
        TimeUp = "",
        Rules = new[]
        {
            ("Tap the gas", "When a note reaches the ring. On the beat, your engine gets more power."),
            ("Shift", "When the big arrow reaches the ring: up, then down, then up again. A new gear needs it, or you run out of revs."),
            ("Start", "Tap with the three yellow lights, then shift up on green. Not before!"),
            ("Miss or mash", "And you lose power."),
        },
        Controls = new[] { new Briefing.Binding("Gas", "[Space]", "[RT]"), new Briefing.Binding("Shift up, shift down", "[W] [S]", "[Left stick]") },
    };

    /// <summary>Only there so that the clock has something to count from: the match ends by itself, see Rules.MostRuns.</summary>
    public override float TimeLimit => 600f;
    public override bool Endless => true;
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 1f; // nothing here casts any: see StripLook.Plain

    /// <summary>How long the last slip can be read before the round is over.</summary>
    const float LastSlip = 1.6f;

    Runner run;
    Host host;   // null for the joiner
    Guest guest; // null for everyone else
    StripView view;
    StripHud hud;
    StripAudio sound;
    readonly Pad[] pads = new Pad[2]; // presses that no step has used yet
    float[] sent, moves;
    /// <summary>The place this machine saw last: the next match begins somewhere else.</summary>
    static int last = -1;

    public override void BuildWorld()
    {
        if (NetSession.Mode == NetSession.Role.Client) run = guest = new Guest(NetSession.Watching);
        else
        {
            int seed = Tour.Fresh(Random.Range(1, 1000000), last);
            run = host = new Host(seed, Bot.Active ? new Brain(Bot.Skill, seed) : null, NetSession.Mode == NetSession.Role.Host);
        }
        view = new StripView(transform);
        hud = new StripHud();
        if (sound == null) sound = new StripAudio(gameObject);
        view.Update(run, false, false, 0f);
    }

    void OnDestroy()
    {
        if (view == null) return;
        view.Destroy();
        Resources.UnloadUnusedAssets();
    }

    bool Racing => host != null ? IsPlaying || HasResult : guest.Running;

    protected override void Update()
    {
        if (view == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.1f); // a long hitch slows the race down
        bool racing = Racing, soon = racing || CountingDown;
        if (host != null)
        {
            var one = Want(0, racing);
            var two = Bot.Active || NetSession.Mode == NetSession.Role.Host ? default : Want(1, racing);
            if (host.Run(dt, one, two, racing)) Used();
        }
        else
        {
            if (guest.Run(dt, Want(1, racing))) Used();
            racing = guest.Running;
            soon |= racing || guest.Ready;
            moves = guest.Write(moves);
        }
        foreach (var e in run.Happened) { hud.React(run, e); sound.React(run, e); view.React(run, e); }
        run.Happened.Clear();
        if (run.Meet.Seed != 0) last = run.Meet.Place;
        sound.Update(run, racing, dt);
        view.Update(run, soon, racing, dt);
        hud.Update(run, dt);
        base.Update();
    }

    void Used() { pads[0] = pads[1] = default; }

    /// <summary>What a player on this machine does. A press waits here until a step has seen it.</summary>
    Pad Want(int player, bool racing)
    {
        var now = Controls.Gears(player);
        ref var pad = ref pads[player];
        if (!racing) { pad = default; return pad; }
        pad.Gas |= now.Gas; pad.Up |= now.Up; pad.Down |= now.Down;
        return pad;
    }

    protected override void Tick()
    {
        var m = run.Meet;
        if (m.Champion >= 0 && m.Shown >= LastSlip) DeclareWinner(m.Champion == Meet.Nobody ? -1 : m.Champion);
    }

    public override float[] HudData() => host == null || NetSession.Mode != NetSession.Role.Host ? null : sent = host.Write(sent);

    public override void Mirrored(float[] data)
    {
        if (guest == null || data == null) return;
        if (guest.IsForAnother(data))
        {
            // Still the copy from another round. GameManager makes a new one for each, so this is only to be safe.
            view.Destroy();
            foreach (Transform child in transform) Destroy(child.gameObject);
            BuildWorld();
        }
        guest.Receive(data);
    }

    public override float[] JoinerData() => moves;
    public override void JoinerSent(float[] data) => host?.Receive(data);

    public override void DrawHud(float[] data) { if (run != null) hud.Draw(run, Racing, view.Dark); }
}
