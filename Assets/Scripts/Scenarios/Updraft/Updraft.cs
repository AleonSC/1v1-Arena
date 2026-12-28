using System.Collections.Generic;
using Fold;
using Fold.Sim;
using UnityEngine;

/// <summary>
/// Two players on a balcony at the top of a skyscraper, each with one sheet of paper. Both fold a plane, both throw it out over the
/// town, and then it is up to the air. All they can still do is blow a gust at it now and then. How far it goes, how long it stays
/// up and where it comes down is the score.
///
/// The game itself is in Sim/ (no scene objects, 240 steps a second): a real sheet of paper, the air on every part of it, and the
/// wind around the houses. Everything on screen is in FoldView. Online, the joiner runs the same game and is put right by the
/// host's word: see Sim/Online.cs. The models come from Model-Storage: see Art/Updraft.
/// </summary>
public class Updraft : Scenario
{
    public override string Title => "Updraft";
    public override Briefing Briefing => new Briefing
    {
        View = "Behind your plane",
        Goal = "Fold a better paper plane than your rival, throw it, and nudge it along.",
        TimeUp = "Most points wins",
        Rules = new[]
        {
            ("Fold", "Six settings. A test glide shows each change, and says what to fix."),
            ("Throw", "Aim, hold to wind up, let go. Too long and your hand shakes."),
            ("Gusts", $"Once it flies, blow at it from any side. You have {Rules.Gusts}, and they come back."),
            ("Wind", "Birds circle where warm air rises. Behind tall houses it's rough."),
            ("Points", $"{Rules.PerMetre:0} a metre, {Rules.PerSecond:0} a second, plus tricks. Landing on a marked roof: {Rules.Marked[0]} to {Rules.Marked[2]}, double inside the ring."),
        },
        Controls = Controls.SoloMachine
            ? new[]
            {
                new Briefing.Binding("Choose a setting", "[W] [S] or [Mouse]", "[W] [S] or [Mouse]", "[Left stick]"), new Briefing.Binding("Change it", "[A] [D] or [Click]", "[A] [D] or [Click]", "[Left stick]"),
                new Briefing.Binding("Done folding", "[Space]", "[Space]", "[A]"), new Briefing.Binding("Aim", "[Mouse] or [W] [A] [S] [D]", "[Mouse] or [W] [A] [S] [D]", "[Left stick]"),
                new Briefing.Binding("Throw (hold, let go)", "[Click] or [Space]", "[Click] or [Space]", "[A]"), new Briefing.Binding("Blow a gust", "[W] [A] [S] [D] or [Click]", "[W] [A] [S] [D] or [Click]", "[Left stick]"),
                new Briefing.Binding("Watch rival's plane", "[Space]", "[Space]", "[A]"),
                new Briefing.Binding("Music", "[M]", "[M]", ""),
            }
            : new[]
            {
                new Briefing.Binding("Choose a setting", "[W] [S]", "[Up] [Down]", "[Left stick]"), new Briefing.Binding("Change it", "[A] [D]", "[Left] [Right]", "[Left stick]"),
                new Briefing.Binding("Done folding", "[Space]", "[Enter]", "[A]"), new Briefing.Binding("Aim", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
                new Briefing.Binding("Throw (hold, let go)", "[Space]", "[Enter]", "[A]"), new Briefing.Binding("Blow a gust", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
                new Briefing.Binding("Music", "[M]", "[M]", ""),
            },
    };

    // One clock for folding, one for throwing, and one for the flight. A second more than there is, or it would say "GO!" each time.
    public override float TimeLimit => game == null || game.Phase == Phase.Fold ? Rules.FoldSeconds : game.Phase == Phase.Tally || game.Thrown(0) && game.Thrown(1) ? Rules.FlySeconds + 1f : Rules.ThrowSeconds + 1f;
    public override bool BuiltByJoiner => true;

    Game game;
    Follower follower; // the joiner's; null for everyone else
    Brain brain;       // the bot's; null without one
    FoldView view;
    FoldHud hud;
    FoldAudio sound;
    readonly Tape tape = new Tape();
    readonly Pad[] pads = new Pad[2];
    readonly List<PointerEvent> clicks = new List<PointerEvent>();
    readonly List<Moment> happened = new List<Moment>();
    readonly float[] held = new float[2]; // for how long left or right has been down
    float[] joiner; // what they last sent
    float leftover, clock;
    int pointed, viewer;
    bool grabbed, looks;
    Vector2 look;

    public override void BuildWorld()
    {
        viewer = GameManager.LocalPlayer;
        if (NetSession.Mode == NetSession.Role.Client) { follower = new Follower(); game = follower.Game; }
        else
        {
            int round = Random.Range(1, 1000000);
            game = new Game(round) { Remote = NetSession.Mode == NetSession.Role.Host };
            if (Bot.Active) brain = new Brain(game, 1, Bot.Skill, round + 1);
        }
        view = new FoldView(transform, game, viewer);
        hud = new FoldHud(viewer);
        if (sound == null) sound = new FoldAudio(gameObject, viewer);
        for (int p = 0; p < 2; p++) view.Dress(p, GameManager.Dressed(p));
        view.Update(game, 0f);
    }

    void OnDestroy()
    {
        if (view == null) return;
        view.Destroy();
        Resources.UnloadUnusedAssets();
    }

    int Watched => viewer < 0 ? -1 : view.Watched;

    protected override void Update()
    {
        if (view == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.1f); // a long hitch slows the game down
        bool live;
        if (follower != null)
        {
            live = follower.Soon;
            // Someone who only watches has no hands here.
            if (follower.Running && !NetSession.Watching) Want(1);
            follower.Run(dt, ref pads[1]);
            happened.AddRange(follower.Happened);
            follower.Happened.Clear();
        }
        else
        {
            live = CountingDown || IsPlaying || HasResult;
            if (IsPlaying || HasResult) Run(dt);
        }
        foreach (var m in happened) { view.React(game, m); hud.React(game, m); sound.React(game, m, Watched); React(m); }
        happened.Clear();
        view.Update(game, dt);
        sound.Update(game, live, Watched, dt);
        hud.Update(game, dt);
        base.Update();
    }

    void React(Moment m)
    {
        // Only where nobody else's clock has to keep up.
        if (NetSession.Mode == NetSession.Role.Offline && m.Kind == Happening.Landed && game.Score(m.Who).Ring) SlowMo.Play(0.3f, 0.5f);
        if (m.Kind == Happening.Opened) { looks = grabbed = false; look = new Vector2(0f, 4f); }
    }

    /// <summary>The host's game, or the only one.</summary>
    void Run(float dt)
    {
        if (IsPlaying)
        {
            Want(0);
            // What the joiner folds and throws was decided on their own screen.
            if (NetSession.Mode == NetSession.Role.Host) { Follower.Hear(joiner, game); happened.AddRange(game.Moments); game.Moments.Clear(); }
            else if (!Bot.Active) Want(1);
        }
        else pads[0] = pads[1] = default;
        for (leftover += dt; leftover >= Rules.Dt; leftover -= Rules.Dt)
        {
            if (brain != null && IsPlaying && game.Wind.Ready) pads[1] = brain.Think();
            game.Step(pads[0], pads[1]);
            for (int p = 0; p < 2; p++) Follower.Hold(ref pads[p]); // a press is for one step
            happened.AddRange(game.Moments);
            game.Moments.Clear();
        }
    }

    /// <summary>What a player on this machine wants. Held down, a key goes on changing a setting.</summary>
    void Want(int p)
    {
        ref var pad = ref pads[p];
        bool act = Controls.Pressed(p, Controls.Action);
        if (game.Phase == Phase.Fold)
        {
            if (Controls.Pressed(p, Controls.Up)) pad.Row = -1;
            if (Controls.Pressed(p, Controls.Down)) pad.Row = 1;
            int side = (Controls.Held(p, Controls.Right) ? 1 : 0) - (Controls.Held(p, Controls.Left) ? 1 : 0);
            if (Controls.Pressed(p, Controls.Left)) pad.Change = -1;
            if (Controls.Pressed(p, Controls.Right)) pad.Change = 1;
            held[p] = side == 0 ? 0f : held[p] + Time.deltaTime;
            if (held[p] > 0.42f) { held[p] -= 0.11f; pad.Change = side; }
            pad.Act |= act;
            pad.Hold = pad.Looks = false; pad.Push = Vector2.zero;
            if (p == Mathf.Max(0, viewer)) Point(p, ref pad);
            return;
        }
        pad.Push = new Vector2((Controls.Held(p, Controls.Right) ? 1f : 0f) - (Controls.Held(p, Controls.Left) ? 1f : 0f), (Controls.Held(p, Controls.Up) ? 1f : 0f) - (Controls.Held(p, Controls.Down) ? 1f : 0f));
        pad.Hold = Controls.Held(p, Controls.Action);
        if (game.Thrown(p)) Blow(p, ref pad);
        if (viewer == p)
        {
            Look(p, ref pad);
            if (game.Phase == Phase.Air && game.Thrown(p) && act) view.Switch();
        }
    }

    /// <summary>
    /// Each press of a direction is one gust that way, and holding another one as well makes it go between the two. A click blows
    /// from the plane towards the mouse. Not while they watch the other plane: they couldn't see what it does.
    /// </summary>
    void Blow(int p, ref Pad pad)
    {
        if (viewer >= 0 && view.Watched != p) return;
        if (Controls.Pressed(p, Controls.Left) || Controls.Pressed(p, Controls.Right) || Controls.Pressed(p, Controls.Up) || Controls.Pressed(p, Controls.Down)) pad.Blow = pad.Push;
        if (viewer != p || !Controls.Pointer(p, out _, clicks)) return;
        foreach (var e in clicks)
        {
            if (!e.Down) continue;
            var way = e.Pos - view.Spot(p);
            if (way.sqrMagnitude > 0.0009f) pad.Blow = way.normalized;
        }
    }

    /// <summary>The mouse on the panel. Only for someone alone at this machine.</summary>
    void Point(int p, ref Pad pad)
    {
        if (!Controls.Pointer(p, out var at, clicks)) return;
        hud.At(game, p, at, out int row, out _, out _);
        foreach (var e in clicks)
        {
            if (!e.Down) continue;
            hud.At(game, p, e.Pos, out int on, out int set, out bool done);
            if (done) pad.Act = true;
            else if (on > 0) { pad.Point = on; pad.Set = set; }
        }
        // Resting on a row doesn't stop the keys from choosing another.
        if (row != pointed && row > 0 && pad.Point == 0) pad.Point = row;
        pointed = row;
    }

    /// <summary>The mouse aims from the moment it is moved; keys take over again when they are used.</summary>
    void Look(int p, ref Pad pad)
    {
        if (pad.Push != Vector2.zero) looks = false;
        if (!Controls.Pointer(p, out var at, clicks)) { pad.Looks = false; return; }
        var to = new Vector2(at.x * 62f, at.y * 62f + 4f);
        if ((to - look).sqrMagnitude > 1f && pad.Push == Vector2.zero) looks = true;
        look = to;
        foreach (var e in clicks) grabbed = e.Down;
        pad.Hold |= grabbed;
        pad.Looks = looks; pad.Look = to;
    }

    protected override void Tick()
    {
        if (game.Phase != Phase.Tally) clock = game.Clock; // it stands still while the scores are read out
        TimeLeft = Mathf.Max(0.01f, clock);
        if (game.Phase == Phase.Tally && game.Age > Rules.TallySeconds) DeclareWinner(game.Winner);
    }

    public override float[] HudData() => follower != null || NetSession.Mode != NetSession.Role.Host ? null : Follower.Write(game, tape, CountingDown, IsPlaying || HasResult);

    public override void Mirrored(float[] data)
    {
        if (follower == null || data == null) return;
        if (follower.IsForAnother(data))
        {
            // Still the copy from another round. GameManager makes a new one for each, so this is only to be safe.
            view.Destroy();
            foreach (Transform child in transform) Destroy(child.gameObject);
            happened.Clear();
            BuildWorld();
        }
        follower.Receive(data);
    }

    public override float[] JoinerData() => NetSession.Watching ? null : follower?.Send();
    public override void JoinerSent(float[] data) => joiner = data;

    public override void DrawHud(float[] data) { if (game != null) hud.Draw(game, view); }
}
