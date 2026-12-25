using System.Collections.Generic;
using Rip;
using Rip.Sim;
using UnityEngine;

/// <summary>
/// Two spinning blades in a dish. Both players put theirs together from cards, then pull the cord as the needle is in the gold.
/// From there on nobody touches anything: spin is health, whoever stops turning or flies out has lost, and at half its spin
/// a blade wakes the beast inside it.
///
/// The game itself is in Sim/ (no scene objects, 240 steps a second); everything on screen is in RipView. Online, the joiner runs
/// the same game and is put right by the host's word: see Sim/Online.cs. The models are made in Blender: see Art/Ripcord.
/// </summary>
public class Ripcord : Scenario
{
    public override string Title => "Ripcord";
    public override Briefing Briefing => new Briefing
    {
        View = "Stadium camera",
        Goal = "Out-spin the other blade, or knock it out of the dish.",
        TimeUp = "More spin wins",
        Rules = new[]
        {
            ("Build", "Take four cards: a beast, a ring, a tip and a cord. Each is a small edge."),
            ("Pull", "Pull the cord while the needle is in the gold. Only one try."),
            ("Hold your nerve", "Each swing of the needle is faster, but a clean pull is worth more, up to the fourth."),
            ("Hands off", "Once it flies, luck and physics decide. Spin is health: every hit costs some."),
            ("Beasts", "At half its spin a blade wakes its beast, which uses its power again and again."),
            ("Ring out", "Three gaps in the wall. Fly out through one and you've lost."),
        },
        Controls = Controls.SoloMachine
            ? new[]
            {
                new Briefing.Binding("Choose a card", "[Mouse] or [A] [D]", "[Mouse] or [A] [D]", "[Left stick]"), new Briefing.Binding("Take it", "[Click] or [Space]", "[Click] or [Space]", "[A]"),
                new Briefing.Binding("Pull the cord", "[Click] or [Space]", "[Click] or [Space]", "[A]"), new Briefing.Binding("Music on/off", "[M]", "[M]", ""),
            }
            : new[]
            {
                new Briefing.Binding("Choose a card", "[A] [D]", "[Left] [Right]", "[Left stick]"), new Briefing.Binding("Take it", "[Space]", "[Enter]", "[A]"),
                new Briefing.Binding("Pull the cord", "[Space]", "[Enter]", "[A]"), new Briefing.Binding("Music on/off", "[M]", "[M]", ""),
            },
    };

    // One clock for the cards, one for the fight. While they pull it already shows the fight's.
    Phase Stage => follower == null ? arena == null ? Phase.Pick : arena.Phase : follower.Told > arena.Phase ? follower.Told : arena.Phase;
    public override float TimeLimit => Stage == Phase.Pick ? Rules.PickSeconds : Stage == Phase.Pull ? Rules.FightSeconds + 1f : Rules.FightSeconds;
    public override bool BuiltByJoiner => true;

    Arena arena;
    Follower follower; // the joiner's; null for everyone else
    Brain brain;       // the bot's; null without one
    RipView view;
    RipHud hud;
    RipAudio sound;
    readonly Tape tape = new Tape();
    readonly Pad[] pads = new Pad[2];
    readonly List<PointerEvent> clicks = new List<PointerEvent>();
    readonly List<Moment> happened = new List<Moment>();
    float[] joiner; // what they last sent
    Vector2 seen;
    float leftover, over;
    int pointed;

    public override void BuildWorld()
    {
        int viewer = GameManager.LocalPlayer;
        if (NetSession.Mode == NetSession.Role.Client) { follower = new Follower(); arena = follower.Arena; }
        else
        {
            int seed = Random.Range(1, 1000000);
            arena = new Arena(seed) { Remote = NetSession.Mode == NetSession.Role.Host };
            if (Bot.Active) brain = new Brain(arena, 1, Bot.Skill, seed + 1);
        }
        view = new RipView(transform);
        hud = new RipHud(viewer);
        if (sound == null) sound = new RipAudio(gameObject, viewer);
        view.Update(arena, false, 0f, 0f);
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
        if (follower != null)
        {
            live = follower.Soon;
            if (follower.Running)
            {
                bool click = Point(1, out int on);
                follower.Point(on, click);
                if (click || Controls.Pressed(1, Controls.Action)) follower.Pull();
            }
            follower.Run(dt);
            happened.AddRange(follower.Happened);
            follower.Happened.Clear();
        }
        else
        {
            live = CountingDown || IsPlaying || HasResult;
            if (IsPlaying || HasResult) Run(dt);
        }
        foreach (var m in happened) { view.React(arena, m); hud.React(arena, m); sound.React(arena, m); React(m); }
        happened.Clear();
        sound.Update(arena, live, dt);
        view.Update(arena, live, sound.Beat, dt);
        hud.Update(arena, dt);
        base.Update();
    }

    void React(Moment m)
    {
        // Only where nobody else's clock has to keep up.
        if (NetSession.Mode != NetSession.Role.Offline) return;
        if (m.Kind == Happening.Out || m.Kind == Happening.Toppled) SlowMo.Play(0.3f, 0.55f);
        else if (m.Kind == Happening.Hit && m.What > 9f) SlowMo.Play(0.12f, 0.07f);
    }

    /// <summary>The host's game, or the only one.</summary>
    void Run(float dt)
    {
        if (IsPlaying)
        {
            Want(0);
            if (NetSession.Mode == NetSession.Role.Host)
            {
                Want(1);
                // Their pull was judged on their own screen: only that counts, or they'd be punished for the way it had to travel.
                var hand = Follower.Hand(joiner, arena, ref seen);
                if (arena.Phase == Phase.Pull) pads[1].Act = false;
                pads[1].Act |= hand.Act; pads[1].Pulled = hand.Pulled;
                if (hand.Point > 0) pads[1].Point = hand.Point;
            }
            else if (!Bot.Active) Want(1);
        }
        for (leftover += dt; leftover >= Rules.Dt; leftover -= Rules.Dt)
        {
            if (brain != null) pads[1] = brain.Think();
            arena.Step(pads[0], pads[1]);
            pads[0] = pads[1] = default; // a press is for one step
            happened.AddRange(arena.Moments);
            arena.Moments.Clear();
        }
    }

    /// <summary>What a player on this machine, or the joiner by their keys, has pressed since the last step.</summary>
    void Want(int p)
    {
        ref var pad = ref pads[p];
        if (Controls.Pressed(p, Controls.Left)) pad.Move = -1;
        if (Controls.Pressed(p, Controls.Right)) pad.Move = 1;
        pad.Act |= Controls.Pressed(p, Controls.Action);
        if (p != Mathf.Max(0, GameManager.LocalPlayer)) return;
        bool click = Point(p, out int on);
        if (on > 0) pad.Point = on;
        // A click beside the cards takes nothing; to pull, anywhere will do.
        pad.Act |= click && (on > 0 || arena.Phase == Phase.Pull);
        if (click && arena.Phase == Phase.Pick && on > 0) pad.Point = on;
    }

    /// <summary>The mouse: whether it was clicked, and the card (from 1) it has just moved onto or clicked. Only for someone alone at this machine.</summary>
    bool Point(int p, out int on)
    {
        on = 0;
        if (!Controls.Pointer(p, out var at, clicks)) return false; // keeps still while the game is paused
        bool click = false;
        int now = RipHud.CardAt(arena, p, at);
        foreach (var e in clicks) if (e.Down) { click = true; now = RipHud.CardAt(arena, p, e.Pos); }
        int here = now + 10 * arena.Seats[p].Row;
        if (click || here != pointed) on = now; // resting on a card doesn't stop the keys from choosing another
        pointed = here;
        return click;
    }

    protected override void Tick()
    {
        TimeLeft = arena.Phase == Phase.Pull ? Rules.FightSeconds : Mathf.Max(0.01f, arena.Clock);
        if (arena.Phase != Phase.Over) return;
        over += Time.deltaTime;
        if (over > Rules.OverSeconds) DeclareWinner(arena.Winner);
    }

    public override float[] HudData() => follower != null || NetSession.Mode != NetSession.Role.Host ? null : Follower.Write(arena, tape, CountingDown, IsPlaying || HasResult);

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

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => joiner = data;

    public override void DrawHud(float[] data) { if (arena != null) hud.Draw(arena); }
}
