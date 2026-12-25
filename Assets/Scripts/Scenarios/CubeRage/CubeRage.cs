using System.Collections.Generic;
using Cubes;
using Cubes.Sim;
using UnityEngine;

/// <summary>
/// Cube club. Two players sit down to solve a cube each. They last three seconds: then both slam theirs on the table, and it goes
/// to pieces. Whoever has put all twenty back where they belong first has won. And a fist on the table shakes the other's loose.
///
/// The game itself is in Sim/ (no scene objects); everything on screen is in CubeView and CubeDesk.
/// Online, the joiner does things on its own copy at once and tells the host: see Sim/Online.cs. The models and the light were made
/// in Blender: see Art/CubeRage.
/// </summary>
public class CubeRage : Scenario
{
    public override string Title => "Cube Rage";
    public override Briefing Briefing => new Briefing
    {
        View = "First person",
        Goal = "You both smash your cube. Be the first to put it back together.",
        TimeUp = "More pieces in place wins",
        Rules = new[]
        {
            ("Rebuild it", "Twenty pieces came off. The six middles never do: they tell you which side gets which colour."),
            ("Where it goes", "Pick up a piece and the middles with its colours light up. It goes where those sides meet."),
            ("Which way round", "Spin the piece until its colours match. Right ones snap in, wrong ones stay loose."),
            ("The back", "Turn the whole cube to get at its other sides."),
            ("Thump", "When it's charged, thump the table: their pieces jump, and the last one they fitted falls out."),
            ("Hold on", "Their fist goes up first. Press the same button in time and you lose nothing."),
        },
        Controls = Controls.SoloMachine
            ? new[]
            {
                new Briefing.Binding("Take or place a piece", "[Click]", "[Click]", "[A]"), new Briefing.Binding("Spin the piece", "[Right click] or [Q] [E]", "[Right click] or [Q] [E]", "[LB] [RB]"),
                new Briefing.Binding("Turn the cube", "[W] [A] [S] [D]", "[W] [A] [S] [D]", "[Right stick]"), new Briefing.Binding("Thump, or hold on", "[Space]", "[Space]", "[Y]"),
                new Briefing.Binding("Move the hand", "[Mouse]", "[Mouse]", "[Left stick]"), new Briefing.Binding("Music on/off", "[M]", "[M]", ""),
            }
            : new[]
            {
                new Briefing.Binding("Move the hand", "[Mouse]", "[Arrows]", "[Left stick]"), new Briefing.Binding("Take or place a piece", "[Click]", "[Enter]", "[A]"),
                new Briefing.Binding("Spin the piece", "[Right click] or [Q] [E]", "[Comma] [Period]", "[LB] [RB]"), new Briefing.Binding("Turn the cube", "[W] [A] [S] [D]", "[I] [J] [K] [L]", "[Right stick]"),
                new Briefing.Binding("Thump, or hold on", "[Space]", "[Right Shift]", "[Y]"), new Briefing.Binding("Music on/off", "[M]", "[M]", ""),
            },
    };

    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 4f;

    Table own;                // the host's, or the only one
    Online.Follower follower; // the joiner's; null for everyone else
    Brain brain;              // the bot's; null without one
    CubeView view;
    CubeHud hud;
    CubeAudio sound;
    readonly Pointer[] hands = new Pointer[2]; // of whoever plays on this machine
    readonly Online.Log log = new Online.Log();
    readonly List<Moment> happened = new List<Moment>();
    float[] joiner, sent; // what they last sent, and what goes to them

    Table Game => follower != null ? follower.Table : own;

    public override void BuildWorld()
    {
        int viewer = GameManager.LocalPlayer, seed = Random.Range(1, 1000000);
        bool watching = NetSession.Watching;
        if (NetSession.Mode == NetSession.Role.Client) follower = new Online.Follower(watching);
        else
        {
            own = new Table(seed);
            if (Bot.Active) brain = new Brain(own, 1, Bot.Skill, seed + 1);
        }
        view = new CubeView(transform, seed);
        hud = new CubeHud(viewer);
        if (sound == null) sound = new CubeAudio(gameObject, viewer);
        for (int p = 0; p < 2; p++)
        {
            hands[p] = !watching && (viewer < 0 || viewer == p) ? new Pointer(p) : null;
            view.Desks[p].Mine = hands[p] != null;
        }
        view.Update(Game, 0f);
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
        bool live = follower != null ? follower.Soon || follower.On : CountingDown || IsPlaying || HasResult;
        if (dt > 0f) for (int p = 0; p < 2; p++) if (hands[p] != null) Play(p, dt);
        if (follower != null)
        {
            follower.Run(dt);
            happened.AddRange(follower.Happened);
            follower.Happened.Clear();
        }
        else if (IsPlaying || HasResult)
        {
            if (NetSession.Mode == NetSession.Role.Host) Online.Hear(own, joiner);
            brain?.Step(dt);
            own.Step(dt);
            foreach (var m in own.Moments) log.Add(m);
            happened.AddRange(own.Moments);
            own.Moments.Clear();
        }
        var table = Game;
        foreach (var m in happened)
        {
            view.React(table, m); hud.React(table, m); sound.React(table, m);
            // Only where nobody else's clock has to keep up.
            if (NetSession.Mode == NetSession.Role.Offline && m.Kind == Happening.Smashed && m.Who == 0) SlowMo.Play(0.2f, 0.35f);
        }
        happened.Clear();
        view.Update(table, dt);
        hud.Update(table, dt);
        sound.Update(table, view, hands, live, dt);
        base.Update();
    }

    /// <summary>What somebody on this machine does.</summary>
    void Play(int p, float dt)
    {
        var table = Game;
        var desk = view.Desks[p];
        var input = Controls.LocalCube(GameManager.LocalPlayer < 0 ? p : -1);
        var touch = new Cubes.Sim.Touch
        {
            HasMouse = input.HasMouse, Nudge = input.Nudge, Press = input.Press, Release = input.Release, Hold = input.Hold,
            Spin = input.Spin, TurnX = input.TurnX, TurnY = input.TurnY, Act = input.Act,
        };
        if (input.HasMouse)
        {
            // From the middle of the screen to the middle of their half of it.
            var mine = GameManager.ViewportFor(p) ?? new Rect(0f, 0f, 1f, 1f);
            touch.Mouse = input.Mouse - new Vector2((mine.center.x - 0.5f) * Screen.width / Mathf.Max(1, Screen.height), mine.center.y - 0.5f);
        }
        bool Give(Order o) => follower != null ? follower.Do(o) : IsPlaying && own.Do(p, o);
        hands[p].Update(table, desk.Sight, touch, Give, dt);
        desk.OnPiece = hands[p].OnPiece; desk.OnSlot = hands[p].OnSlot;
        if (hands[p].Refused) hud.Refuse(p);
    }

    protected override void Tick()
    {
        TimeLeft = Mathf.Max(0.01f, own.TimeLeft);
        if (own.Finished) DeclareWinner(own.Winner);
    }

    public override float[] HudData() => own == null || NetSession.Mode != NetSession.Role.Host ? null : sent = Online.Write(own, log, CountingDown, IsPlaying || HasResult, sent);
    public override void Mirrored(float[] data) => follower?.Receive(data);
    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => joiner = data;

    public override void DrawHud(float[] data) { if (view != null) hud.Draw(Game, hands); }
}
