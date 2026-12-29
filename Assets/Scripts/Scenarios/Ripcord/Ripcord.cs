using System.Collections.Generic;
using Rip;
using Rip.Sim;
using UnityEngine;

/// <summary>
/// Two spinning blades in a canyon, or on top of a volcano. Both players put theirs together from cards, then pull the cord as the
/// needle is in the gold. From there on they stand at the edge and shout: attack, counterattack, defend, flee. The blade does it for a
/// moment, and which of the two shouts beats the other decides what a blow is worth. Spin is health: whoever stops turning or falls
/// off has lost, and at half its spin a blade wakes the beast inside it, whose power can be called then.
///
/// The game itself is in Sim/ (no scene objects, 120 steps a second); everything on screen is in RipView. Online, the joiner's machine
/// runs the same game a little ahead of the host's: see Sim/Online.cs. The models are made in Blender: see Art/Ripcord.
/// </summary>
public class Ripcord : Scenario
{
    public override string Title => "Ripcord";
    public override Briefing Briefing => new Briefing
    {
        View = "Battle Game",
        Goal = "Out-spin the other blade, or knock it off the edge.",
        TimeUp = "Most spin wins",
        Rules = new[]
        {
            ("Build and pull", "Take four cards, then pull the cord while the needle is in the gold."),
            ("Shout", "Your blade does it for two seconds. Then you need to catch your breath."),
            ("What beats what", "Attack beats flee, counter beats attack, defend beats counter, flee beats defend."),
            ("Watch them", "Their shout stands over their head: answer it."),
            ("Beasts", "At half spin your blade's beast wakes. Then you can call its power; defend stops it."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Attack", "[W]", "[Left stick] up"), new Briefing.Binding("Defend", "[A]", "[Left stick] left"),
            new Briefing.Binding("Counterattack", "[D]", "[Left stick] right"), new Briefing.Binding("Flee", "[S]", "[Left stick] down"),
            new Briefing.Binding("Take a card, pull the cord, call your beast", "[Space] or [Click]", "[A]"),
            new Briefing.Binding("Choose a card", "[A] [D] or [Mouse]", "[Left stick]"), new Briefing.Binding("Music", "[M]", ""),
        },
    };

    // One clock for the cards, one for the fight. While they pull it already shows the fight's.
    Phase Stage => arena == null ? Phase.Pick : arena.Phase;
    public override float TimeLimit => Stage == Phase.Pick ? Rules.PickSeconds : Stage == Phase.Pull ? Rules.FightSeconds + 1f : Rules.FightSeconds;
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 48f;

    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Arena arena;
    Brain brain;             // the bot's; null without one
    Foresight.Hands line;    // the host's, for what the joiner does
    RipFollower follower;    // the joiner's, and of whoever watches
    RipView view;
    RipHud hud;
    RipAudio sound;
    readonly List<PointerEvent> clicks = new List<PointerEvent>();
    int held, tapped, point;
    int happened, stride = 1;
    float leftover, over;
    bool open;

    public override void BuildWorld()
    {
        int seed = NetSession.Mode == NetSession.Role.Client ? 1 : Random.Range(1, 1000000);
        arena = new Arena(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Pad.Taps);
        if (Bot.Active) brain = new Brain(arena, 1, Bot.Skill, seed + 1);
        int viewer = NetSession.Watching ? 2 : GameManager.LocalPlayer; // 2: neither
        view = new RipView(transform, arena.Place);
        hud = new RipHud(viewer);
        sound = new RipAudio(gameObject, viewer);
        view.Update(arena, 1f, false, 0f, 0.02f);
    }

    void OnDestroy()
    {
        if (view == null) return;
        view.Destroy();
        Resources.UnloadUnusedAssets();
    }

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.1f); // a long hitch slows the game down
        if (NetSession.Mode == NetSession.Role.Client) Follow(dt); else Run(dt);
        base.Update();
    }

    /// <summary>The host's game, or the only one.</summary>
    void Run(float dt)
    {
        if (open)
        {
            if (IsPlaying) Want(0); else held = tapped = 0;
            int n = 0;
            for (leftover += dt; leftover >= Rules.Dt; leftover -= Rules.Dt, n++)
            {
                Pad other = brain != null ? brain.Think() : line != null ? Pad.Unpack(line.For(arena.Tick + 1, new Pad(arena.Seats[1].Held, arena.Seats[1].Point).Pack())) : default;
                arena.Step(new Pad(held | tapped, point), other);
                tapped = 0; // was pressed for a moment only
            }
            stride = Mathf.Max(1, n);
        }
        for (happened = Mathf.Max(happened, arena.Moments.Count - Arena.Kept); happened < arena.Moments.Count; happened++) React(arena.Moments[happened], true);
        Show(leftover / Rules.Dt, CountingDown || open, dt);
    }

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(1f, CountingDown, dt); return; }
        if (open && !NetSession.Watching) Want(Joined);
        follower.Run(dt, new Pad(held | tapped, point).Pack());
        tapped = 0;
        if (!follower.Ready) { Show(1f, false, dt); return; }
        if (arena != follower.Sim)
        {
            arena = follower.Sim;
            happened = follower.EventCount;
            held = tapped = point = 0;
            view.Reset(arena); hud.Reset();
        }
        open = arena.Tick > 0 || follower.Pace > 0f;
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) React(follower.Events[happened % most], false);
        Show(follower.Blend, true, open ? dt * follower.Pace : dt);
    }

    void React(in Moment m, bool ours)
    {
        view.React(arena, m); hud.React(arena, m); sound.React(arena, m);
        if (!ours) return; // the joiner is told how fast time goes
        if (m.Kind == Happening.Out || m.Kind == Happening.Toppled) SlowMo.Play(0.3f, 0.55f);
        else if (m.Kind == Happening.Hit && m.What > 9f) SlowMo.Play(0.12f, 0.07f);
    }

    void Show(float between, bool live, float dt)
    {
        sound.Update(arena, live, dt);
        view.Keys = hud.Keys(arena);
        view.Update(arena, Mathf.Clamp01(between), live, sound.Beat, dt);
        hud.Update(arena, dt);
    }

    static readonly int[] buttons = { Pad.Up, Pad.Down, Pad.Left, Pad.Right, Pad.Act }; // in the order of Controls

    /// <summary>What the player at this machine is holding, and what they have pressed since the last step.</summary>
    void Want(int p)
    {
        held = 0;
        for (int b = 0; b < buttons.Length; b++)
        {
            if (Controls.Held(p, b)) held |= buttons[b];
            if (Controls.Pressed(p, b)) tapped |= buttons[b];
        }
        if (!Controls.Pointer(p, out var at, clicks)) { point = 0; return; }
        point = RipHud.CardAt(arena, p, at);
        // A click beside the cards takes nothing; after that, anywhere will do.
        foreach (var e in clicks) if (e.Down && (arena.Phase != Phase.Pick || (point = RipHud.CardAt(arena, p, e.Pos)) > 0)) tapped |= Pad.Click;
    }

    protected override void Tick()
    {
        TimeLeft = arena.Phase == Phase.Pull ? Rules.FightSeconds : Mathf.Max(0.01f, arena.Clock);
        if (arena.Phase != Phase.Over) return;
        over += Time.deltaTime;
        if (over > Rules.OverSeconds) DeclareWinner(arena.Winner);
    }

    // ---------------------------------------------------------------- online

    public override float[] HudData() => line?.Write(arena, open ? Time.timeScale : 0f, Mathf.Max(0f, leftover), stride);
    public override void JoinerSent(float[] data) => line?.Hear(data, arena.Tick);
    public override float[] JoinerData() => follower?.Send();

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new RipFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(arena, view);
    }
}
