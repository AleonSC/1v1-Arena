using Hockey;
using Hockey.Sim;
using UnityEngine;

/// <summary>
/// Air hockey in an arcade. First to 7, or whoever leads after two and a half minutes. The puck picks up power-ups for whoever
/// hit it last, and every so often the table itself plays along: bumpers, portals, a black hole and more.
///
/// The game itself is in Sim/ (no scene objects, 120 steps a second); everything on screen is in HockeyView. Online, the joiner
/// runs the same game a little ahead of the host's word, so that their own mallet answers at once: see Sim/Online.cs. The models
/// and the light on them are made in Blender: see Art/Hockey.
/// </summary>
public class AirHockey : Scenario
{
    public override string Title => "Air Hockey";
    public override Briefing Briefing => new Briefing
    {
        View = GameManager.LocalPlayer < 0 ? "From the side" : "From your end",
        Goal = $"Be the first to score {Rules.GoalsToWin} goals.",
        TimeUp = "More goals wins",
        Rules = new[]
        {
            ("Power-ups", "Shoot the puck over a coin. It goes to whoever hit the puck last. You can hold one."),
            ("What they do", "Fireball, ghost puck, shield, giant mallet, freeze, and three pucks at once."),
            ("The table", "Watch the scoreboard: bumpers, portals, a black hole, a windmill, sliding goals and wide goals."),
            ("Fireball", "It knocks away whoever stops it. A shield puts it out."),
            ("Seven seconds", "Sit on the puck for longer and it's blown over to your rival."),
            ("Golden goal", "Level when the time is up? The next goal wins, and the goals keep growing."),
        },
        Controls = GameManager.LocalPlayer < 0
            ? new[] { Briefing.Move, new Briefing.Binding("Use power-up", "[Space]", "[Enter]", "[A]"), new Briefing.Binding("Music on/off", "[M]", "[M]", "") }
            : new[]
            {
                new Briefing.Binding("Move", "[Mouse]", "[Mouse]", "[Left stick]"), new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Arrows]", ""),
                new Briefing.Binding("Use power-up", "[Click]", "[Click]", "[A]"), new Briefing.Binding("Music on/off", "[M]", "[M]", ""),
            },
    };

    /// <summary>With two at one screen nobody gets the mouse: it's far quicker than keys.</summary>
    public override bool UsesMouse => Controls.SoloMachine;
    public override float TimeLimit => Rules.MatchSeconds;
    public override bool Endless => run != null && run.Rink.Golden;
    public override bool BuiltByJoiner => true;

    /// <summary>Metres on the table for a degree of looking round, which is what the mouse is measured in. The far end looks shorter than it is.</summary>
    static readonly Vector2 Reach = new Vector2(0.021f, 0.029f);

    Runner run;
    Host host;   // null for the joiner
    Guest guest; // null for everyone else
    HockeyView view;
    HockeyHud hud;
    HockeyAudio sound;
    readonly Vector2[] hand = new Vector2[2]; // where each player's mouse has been taken to, on the table
    readonly bool[] mouse = new bool[2], tapped = new bool[2];
    float[] sent, moves;
    float golden;

    public override void BuildWorld()
    {
        int viewer = GameManager.LocalPlayer;
        if (NetSession.Mode == NetSession.Role.Client) run = guest = new Guest(NetSession.Watching);
        else
        {
            int seed = Random.Range(1, 1000000);
            run = host = new Host(seed, Bot.Active ? new Brain(1, Bot.Skill, seed + 1) : null, NetSession.Mode == NetSession.Role.Host);
        }
        view = new HockeyView(transform, viewer);
        hud = new HockeyHud(viewer);
        if (sound == null) sound = new HockeyAudio(gameObject, viewer);
        view.Update(run, false, 0f, 0f);
    }

    void OnDestroy()
    {
        if (view == null) return;
        view.Destroy();
        Resources.UnloadUnusedAssets();
    }

    protected override void Update()
    {
        if (view == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.1f); // a long hitch slows the game down
        bool live;
        if (host != null)
        {
            live = CountingDown || IsPlaying || HasResult;
            if (IsPlaying || HasResult)
            {
                var one = Want(0, dt);
                if (host.Run(dt, one, Bot.Active || NetSession.Mode == NetSession.Role.Host ? default : Want(1, dt))) tapped[0] = tapped[1] = false;
            }
        }
        else
        {
            live = guest.Soon;
            if (guest.Run(dt, Want(1, dt))) tapped[1] = false;
            moves = guest.Write(moves);
        }
        foreach (var e in run.Happened) { hud.React(e); sound.React(run, e); React(e); }
        sound.Update(run, live, dt);
        view.Update(run, live, sound.Beat, dt);
        hud.Update(dt);
        run.Happened.Clear();
        base.Update();
    }

    void React(Moment e)
    {
        // Only where nobody else's clock has to keep up.
        if (NetSession.Mode != NetSession.Role.Offline) return;
        if (e.Kind == Happening.Goal) SlowMo.Play(0.22f, 0.32f);
        else if (e.Kind == Happening.FireStop) SlowMo.Play(0.3f, 0.12f);
    }

    /// <summary>What a player on this machine is doing: the mouse moves the mallet itself, keys and sticks push it.</summary>
    Pad Want(int player, float dt)
    {
        var f = Controls.Fps(player);
        bool alone = Controls.SoloMachine;
        tapped[player] |= Controls.Pressed(player, Controls.Action);
        var pad = new Pad { Use = tapped[player] || Controls.Held(player, Controls.Action) || f.Fire };
        tapped[player] = pad.Use;
        ref var mallet = ref run.Rink.Mallet[player];
        if (f.Move.sqrMagnitude > 0.01f) { mouse[player] = false; pad.Aim = OnTable(player, f.Move); return pad; }
        if (alone && f.Look != Vector2.zero)
        {
            if (!mouse[player]) hand[player] = mallet.At;
            mouse[player] = true;
            hand[player] += OnTable(player, new Vector2(f.Look.x * Reach.x, f.Look.y * Reach.y));
        }
        if (!mouse[player]) return pad;
        // The hand stays where the mallet can follow, so turning round answers at once.
        hand[player] = run.Rink.Allowed(player, hand[player], mallet.Radius);
        pad.Direct = true; pad.Aim = hand[player];
        return pad;
    }

    /// <summary>Right and up on that player's screen, as directions on the table.</summary>
    static Vector2 OnTable(int player, Vector2 v) => !Controls.SoloMachine ? new Vector2(-v.y, v.x) : player == 0 ? v : -v;

    protected override void Tick()
    {
        var rink = run.Rink;
        if (rink.Golden) golden += Time.deltaTime;
        TimeLeft = rink.Golden ? TimeLimit - golden : Mathf.Max(0.01f, rink.Clock);
        if (rink.Phase == Phase.Over) DeclareWinner(rink.Winner);
    }

    public override float[] HudData() => host == null || NetSession.Mode != NetSession.Role.Host ? null : sent = host.Write(sent, IsPlaying || HasResult, CountingDown);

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

    public override void DrawHud(float[] data) { if (run != null) hud.Draw(run); }
}
