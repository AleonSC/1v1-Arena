using Skate;
using Skate.Sim;
using UnityEngine;

/// <summary>
/// An ice skating race down a frozen canal, into a town at dusk. Speed comes from pushing off with one foot and then the other, in
/// time: left click, right click, and so on. First over the line wins.
///
/// The race itself is in Sim/ (no scene objects, 120 steps a second); everything on screen is in SkateView. Online, the joiner runs
/// the same race a little ahead of the host's word, and every push is judged by the moment it was made: see Sim/Online.cs. The
/// models and the light on them are made in Blender: see Art/Skate.
/// </summary>
public class ThinIce : Scenario
{
    public override string Title => "Thin Ice";
    public override Briefing Briefing => new Briefing
    {
        View = "Behind your skater",
        Goal = $"Be the first to skate the {Course.Length:0} metres to the finish.",
        TimeUp = "Furthest ahead wins",
        Rules = new[]
        {
            ("The rhythm", "Push left, right, left, right. A light glides from foot to foot: click while it's inside the circle."),
            ("On the beat", "The closer to the beat, the stronger the push. Clicking faster only makes you slower."),
            ("A streak", "Perfect pushes in a row make each one stronger."),
            ("Bends", "The beat gets quicker as you speed up, and quicker still in a bend. Miss it and you drift wide."),
            ("Thin ice", "Red lanterns mark it. Steer round, or it breaks under you. The snow by the banks is slow too."),
            ("Slipstream", "There's less wind right behind your rival. And you can shove them aside."),
        },
        Controls = GameManager.LocalPlayer < 0
            ? new[]
            {
                new Briefing.Binding("Push left", "[Left click] or [F]", "[,]", "[LT]"), new Briefing.Binding("Push right", "[Right click] or [G]", "[.]", "[RT]"),
                new Briefing.Binding("Steer", "[A] [D]", "[Left] [Right]", "[Left stick]"), new Briefing.Binding("Music on/off", "[M]", "[M]", ""),
            }
            : new[]
            {
                new Briefing.Binding("Push left", "[Left click]", "[Left click]", "[LT]"), new Briefing.Binding("Push right", "[Right click]", "[Right click]", "[RT]"),
                new Briefing.Binding("Steer", "[A] [D]", "[A] [D]", "[Left stick]"), new Briefing.Binding("Music on/off", "[M]", "[M]", ""),
            },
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

    public override void BuildWorld()
    {
        if (NetSession.Mode == NetSession.Role.Client) run = guest = new Guest(NetSession.Watching);
        else
        {
            int seed = Random.Range(1, 1000000);
            run = host = new Host(seed, Bot.Active ? new Brain(1, Bot.Skill, seed + 1) : null, NetSession.Mode == NetSession.Role.Host);
        }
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

    public override void DrawHud(float[] data) { if (run != null) hud.Draw(run, host != null ? IsPlaying || HasResult : guest.Running); }
}
