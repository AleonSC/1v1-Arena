using Skate;
using Skate.Sim;
using UnityEngine;

/// <summary>
/// An ice skating race, on one of a few maps: down a frozen canal into a town at dusk, along a fjord under the northern lights,
/// through an icebound harbour, or up to a palace at first light. Speed comes from pushing off with one foot and then the other, in
/// time: left click, right click, and so on. First over the line wins.
///
/// The race itself is in Sim/ (no scene objects, 120 steps a second); everything on screen is in SkateView. Online, the joiner runs
/// the same race a little ahead of the host's word, and every push is judged by the moment it was made: see Sim/Online.cs. The
/// models and the light on them are made in Blender: see Art/ThinIce. Which map it is follows from the race's number: see Course.Of.
/// </summary>
public class ThinIce : Scenario
{
    public override string Title => "Thin Ice";
    public override Briefing Briefing => new Briefing
    {
        View = "Racing Game",
        Goal = $"First to skate {Course.Length:0} metres wins.",
        TimeUp = "Furthest ahead wins",
        Rules = new[]
        {
            ("Rhythm", "Push left, right, left, right, each while the light is in the circle."),
            ("Timing", "On the beat is stronger, and perfect streaks add up. Rushing slows you."),
            ("Burst", "A full streak of eight: push both feet at once to sprint. It empties the streak."),
            ("Bends", "The beat gets quicker. Miss it and you drift wide."),
            ("Thin ice", "Red lanterns mark it. Steer round, or it breaks."),
            ("Your rival", "Skate behind them for less wind, or shove them aside."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Push left", "[Left click] or [F]", "[LT]"), new Briefing.Binding("Push right", "[Right click] or [G]", "[RT]"),
            new Briefing.Binding("Steer", "[A] [D]", "[Left stick]"), new Briefing.Binding("Music", "[M]", ""),
        },
        Moves = new[] { new Briefing.Binding("Burst", "[Left click] + [Right click]", "[LT] + [RT]") },
    };

    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.TimeLimit;
    public override bool BuiltByJoiner => true;

    Runner run;
    Host host;   // null for the joiner
    Guest guest; // null for everyone else
    SkateView view;
    SkateHud hud;
    SkateAudio sound;
    readonly Pad[] taps = new Pad[2]; // pushes that no step has used yet
    float[] sent, moves;
    static int last = -1; // the map of the race before

    public override void BuildWorld()
    {
        if (NetSession.Mode == NetSession.Role.Client) return; // the host says which map it is: see Mirrored
        int seed = Course.SeedFor(Anywhere(), Random.Range(1, 1000000));
        run = host = new Host(seed, Bot.Active ? new Brain(1, Bot.Skill, seed + 1) : null, NetSession.Mode == NetSession.Role.Host);
        Show();
    }

    /// <summary>Any map but the one from last time.</summary>
    static int Anywhere()
    {
        int n = Random.Range(0, last < 0 ? Course.All.Length : Course.All.Length - 1);
        if (last >= 0 && n >= last) n++;
        return last = n;
    }

    void Show()
    {
        view = new SkateView(transform, run.Race);
        hud = new SkateHud();
        if (sound == null) sound = new SkateAudio(gameObject);
        view.Update(run, false, false, 0f);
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
        float dt = Mathf.Min(Time.deltaTime, 0.1f); // a long hitch slows the race down
        bool soon, racing;
        if (host != null)
        {
            racing = IsPlaying || HasResult;
            soon = CountingDown || racing;
            var one = Want(0, racing);
            var two = Bot.Active || NetSession.Mode == NetSession.Role.Host ? default : Want(1, racing);
            if (racing && host.Run(dt, one, two)) Used();
        }
        else
        {
            soon = guest.Soon;
            racing = guest.Running;
            if (guest.Run(dt, Want(1, racing))) Used();
            moves = guest.Write(moves);
        }
        foreach (var e in run.Happened) { hud.React(e); sound.React(run, e); view.React(run, e); }
        run.Happened.Clear();
        sound.Update(run, racing, dt);
        view.Update(run, soon, racing, dt);
        hud.Update(run.Race, dt);
        base.Update();
    }

    void Used() { for (int p = 0; p < 2; p++) taps[p].Left = taps[p].Right = false; }

    /// <summary>What a player on this machine does. A push waits here until a step takes it.</summary>
    Pad Want(int player, bool racing)
    {
        var now = Controls.Skate(player);
        ref var pad = ref taps[player];
        pad.Steer = now.Steer;
        if (racing) { pad.Left |= now.Left; pad.Right |= now.Right; }
        return pad;
    }

    protected override void Tick()
    {
        TimeLeft = Mathf.Max(0f, TimeLimit - run.Race.Time);
        if (run.Race.Winner >= 0) DeclareWinner(run.Race.Winner);
    }

    protected override int DecideOnTimeout() => run.Race.Leader;

    public override float[] HudData() => host == null || NetSession.Mode != NetSession.Role.Host ? null : sent = host.Write(sent, IsPlaying || HasResult, CountingDown);

    public override void Mirrored(float[] data)
    {
        int round = Guest.RoundOf(data);
        if (host != null || round == 0) return;
        if (guest == null || guest.IsForAnother(data))
        {
            if (view != null)
            {
                // Still the copy from another round. GameManager makes a new one for each, so this is only to be safe.
                view.Destroy();
                foreach (Transform child in transform) Destroy(child.gameObject);
            }
            run = guest = new Guest(NetSession.Watching, round);
            Show();
        }
        guest.Receive(data);
    }

    public override float[] JoinerData() => moves;
    public override void JoinerSent(float[] data) => host?.Receive(data);

    public override void DrawHud(float[] data) { if (run != null) hud.Draw(run, host != null ? IsPlaying || HasResult : guest.Running); }
}
