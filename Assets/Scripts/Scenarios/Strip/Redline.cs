using Strip;
using Strip.Sim;
using UnityEngine;

/// <summary>
/// A drag race down a quarter of a mile of desert road, first to two runs. There's nothing to steer: it's all in the start and in
/// the gears, which go in with a lever in an H-shaped gate. Change up in the green, and into the right slot.
///
/// The race itself is in Sim/ (no scene objects, 120 steps a second); everything on screen is in StripView. Online, each machine
/// drives its own car against lights that both know beforehand: see Sim/Online.cs. The models and the light on them are made in
/// Blender: see Art/Strip.
/// </summary>
public class Redline : Scenario
{
    public override string Title => "Redline";
    public override Briefing Briefing => new Briefing
    {
        View = "Behind your car",
        Goal = $"Win the quarter mile. First to {Rules.ToWin} runs.",
        TimeUp = "",
        Rules = new[]
        {
            ("The start", "Hold the gas so the needle sits in the green. On the green light, throw it into 1st."),
            ("Too soon", "Leave before green and your engine dies for a second."),
            ("Changing up", "Shift while the needle is in the green. Early or late costs you speed."),
            ("The gate", "1 3 5 are up, 2 4 6 are down. Hold left for 1 and 2, right for 5 and 6, nothing for 3 and 4."),
            ("Wrong gear", "Go far too low and you hurt the engine. Too high and it bogs down."),
            ("Perfect", "A perfect shift goes in quicker and pulls harder for a moment."),
        },
        Controls = GameManager.LocalPlayer < 0
            ? new[]
            {
                new Briefing.Binding("Gas", "[Space]", "[Enter]", "[RT]"), new Briefing.Binding("Shift up, shift down", "[W] [S]", "[Up] [Down]", "[Left stick]"),
                new Briefing.Binding("Lever left, lever right", "[A] [D]", "[Left] [Right]", "[Left stick]"),
            }
            : new[]
            {
                new Briefing.Binding("Gas", "[Space]", "[Space]", "[RT]"), new Briefing.Binding("Shift up, shift down", "[W] [S]", "[W] [S]", "[Left stick]"),
                new Briefing.Binding("Lever left, lever right", "[A] [D]", "[A] [D]", "[Left stick]"),
            },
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

    public override void BuildWorld()
    {
        if (NetSession.Mode == NetSession.Role.Client) run = guest = new Guest(NetSession.Watching);
        else
        {
            int seed = Random.Range(1, 1000000);
            run = host = new Host(seed, Bot.Active ? new Brain(Bot.Skill, seed + 1) : null, NetSession.Mode == NetSession.Role.Host);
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
        pad.Gas = now.Gas;
        if (!racing) { pad = default; return pad; }
        pad.Left |= now.Left; pad.Right |= now.Right; pad.Up |= now.Up; pad.Down |= now.Down;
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
