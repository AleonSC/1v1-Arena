using Bull;
using Bull.Sim;
using UnityEngine;

/// <summary>
/// Two cowboys and a mechanical bull, in a silent film. It asks for one thing after the other, and each time it is harder; whoever sits on
/// it does what it asks, or falls off. Three rides each, and the seconds are added up. The rules are in TinBull/Sim (numbers in Rules.cs),
/// how it looks in TinBull/BullView.cs, and the models come from Art/TinBull. This fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it: see TinBull/Sim/Online.cs.
/// </summary>
public class TinBull : Scenario
{
    public override string Title => "Tin Bull";
    public override Briefing Briefing => new Briefing
    {
        View = "Party Game",
        Goal = "Stay on the bull for longer than your rival.",
        Clock = $"{Mathf.RoundToInt(Bull.Sim.Rules.Longest) / 60}:{Mathf.RoundToInt(Bull.Sim.Rules.Longest) % 60:00}/ride",
        Rules = new[]
        {
            ("Take turns", $"You and your rival ride by turns, {Bull.Sim.Rules.Tries} times each. The most seconds in all wins."),
            ("Calls", "The bull tells you what to do: tap, hold, mash, lean, follow arrows, go round. Do it in time."),
            ("Grip", "Every call you miss costs grip. No grip left, and you fly."),
            ("It gets worse", "Trot, Buck, Wild, Fury. Calls get faster, and later you hold one key and do something else too."),
            ("Crossed out", "A key with a red line through it: don't touch it."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Tap, mash, hold", "[E]", "[X]"),
            new Briefing.Binding("Tap, mash, hold", "[Space]", "[A]"),
            new Briefing.Binding("Tap, mash", "[F]", "[RT]"),
            new Briefing.Binding("Hold", "[Left Shift]", "[LT]"),
            new Briefing.Binding("Arrows, lean", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Go round", "[Mouse]", "[Right stick]"),
        },
    };
    public override bool Endless => true;
    public override bool ShowsClock => false; // every ride has its own
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    public override float ShadowDistance => 45f; // the whole stage

    const float Frame = Bull.Sim.Rules.Frame;
    const float Ending = 6.5f; // how long the final count is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Match sim;
    BullView view;
    BullHud hud;
    BullAudio sound;
    Brain brain;
    Foresight.Hands line; // the host's, for what the joiner does
    BullFollower follower; // the joiner's, and of whoever watches
    Stick hand, tapped;
    Vector2 swirl; // which way the mouse has just gone
    int pushed = -1; // the arrow the stick points at
    bool open;
    float acc, ending;
    int happened, stride;

    /// <summary>Who sits at this machine, or -1.</summary>
    static int Me => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? Joined : 0;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        int seed = NetSession.Mode == NetSession.Role.Client ? 1 : Random.Range(1, 1000000);
        sim = new Match(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps, wide: false);
        view = new BullView(transform);
        hud = new BullHud();
        sound = new BullAudio(gameObject);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        Show(0.02f);
    }

    void Begin()
    {
        view.Reset(sim);
        hud.Reset(sim);
        hand = tapped = default;
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (open && Me >= 0 && Time.timeScale > 0f) Read(dt);
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Frame - 0.001f));
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(sim.Winner);
    }

    void Read(float dt)
    {
        var f = Controls.LocalRodeo();
        // The stick points at an arrow until it's let go, or points clearly at another
        Vector2 push = f.Stick, off = new Vector2(Mathf.Abs(push.x), Mathf.Abs(push.y));
        if (push.magnitude < 0.35f) pushed = -1;
        else if (push.magnitude > 0.55f && Mathf.Max(off.x, off.y) > 1.25f * Mathf.Min(off.x, off.y)) pushed = off.x > off.y ? push.x > 0f ? 1 : 3 : push.y > 0f ? 0 : 2;
        // A mouse that goes round: which way it has just been going goes round as well, just as often
        swirl = swirl * Mathf.Exp(-dt * 26f) + f.Mouse;
        var round = f.Round.magnitude > 0.45f ? f.Round : swirl.magnitude > 7f ? swirl : Vector2.zero;

        hand = new Stick { Held = f.Keys, Arrows = f.Arrows | (pushed >= 0 ? 1 << pushed : 0), Lean = f.Lean, Goes = round != Vector2.zero, Round = round != Vector2.zero ? Mathf.Atan2(round.y, round.x) * Mathf.Rad2Deg : hand.Round };
        // Pressed and let go between two steps: it still counts
        tapped.Held |= hand.Held; tapped.Arrows |= hand.Arrows;
    }

    /// <summary>For one step of the game: as it will be on every machine.</summary>
    Stick Taken()
    {
        var s = hand;
        s.Held |= tapped.Held; s.Arrows |= tapped.Arrows;
        tapped = default;
        return Stick.Unpack(s.Pack());
    }

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        follower.Run(dt, hand.Pack());
        if (!follower.Ready) { Show(dt); return; }
        if (sim != follower.Sim)
        {
            sim = follower.Sim;
            happened = follower.EventCount;
            Begin();
        }
        open = sim.Tick > 0 || follower.Pace > 0f;
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) Happen(follower.Events[happened % most]);
        Show(dt * follower.Pace);
    }

    void Advance()
    {
        if (open)
        {
            Stick a = Taken(), b = brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.Rider == 1 ? sim.Held.Pack() : 0)) : default;
            bool live = IsPlaying && !sim.Over;
            sim.Step(live ? a : default, live ? b : default);
        }
        foreach (var e in sim.Events) Happen(e);
        sim.Events.Clear();
    }

    void Happen(Bull.Sim.Event e)
    {
        view.Happen(sim, e);
        hud.Happen(sim, e, Me);
        sound.Happen(sim, e, Me);
    }

    void Show(float dt)
    {
        view.Draw(sim, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), dt);
        hud.Tick(sim, Me, dt);
        sound.Draw(sim, Me, view, open, dt);
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new BullFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, Me);
    }
}
