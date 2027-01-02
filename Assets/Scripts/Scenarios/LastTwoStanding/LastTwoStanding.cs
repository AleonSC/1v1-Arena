using System.Collections.Generic;
using Standing;
using Standing.Sim;
using UnityEngine;
using Rules = Standing.Sim.Rules;

/// <summary>
/// A shootout in a ruined street, seen over the shoulder: two guns and two gadgets each, and every hit slows whoever takes it. The rules
/// are in LastTwoStanding/Sim (numbers in Rules.cs), how it looks in LastTwoStanding/StandingView.cs. This fits it into the arena.
///
/// Online the whole round is sent, and the joiner's machine runs its own a little ahead of it, with their hands on their soldier: see
/// LastTwoStanding/Sim/Online.cs. What they hit on their own screen counts; who is down, only the host decides.
/// </summary>
public class LastTwoStanding : Scenario
{
    public override string Title => "Last Two Standing";
    public override Briefing Briefing => new Briefing
    {
        View = "Shooter",
        Goal = "Take your rival down before they get you.",
        TimeUp = "Most health wins",
        Rules = new[]
        {
            ("Kit", "Pick two guns and two gadgets before each round."),
            ("Wounds", "The more damage you've taken, the slower you move."),
            ("Medkit", $"A gadget. {Rules.HealFor:0} seconds of bandaging give {Rules.Heal:0} health. A hit stops it."),
            ("Flare", $"After {Rules.Flare:0} seconds you both see where the other one is."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Look", "[Mouse]", "[Right stick]"),
            new Briefing.Binding("Fire", "[Click]", "[RT]"),
            new Briefing.Binding("Aim (Hold)", "[Right click]", "[LT]"),
            new Briefing.Binding("Sprint", "[Left Shift]", "[L3]"),
            new Briefing.Binding("Jump, climb", "[Space]", "[A]"),
            new Briefing.Binding("Crouch, slide", "[C]", "[B]"),
            new Briefing.Binding("Dive", "[V]", "[R3]"),
            new Briefing.Binding("Reload", "[R]", "[X]"),
            new Briefing.Binding("Punch", "[F]", "[D-pad up]"),
            new Briefing.Binding("Gadgets", "[Q] [E]", "[LB] [RB]"),
            new Briefing.Binding("Weapons", "[1] [2] [3]", "[Y]"),
        },
    };
    public override int WinsNeeded => 2;
    public override float TimeLimit => Rules.Seconds;
    public override bool ShowsClock => false; // it has its own
    public override bool StartsAtOnce => true; // with the intro and the kits: its 3-2-1 comes after those
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => sim == null || sim.Phase != Phase.Kit || Filming; // the kit is clicked together
    public override bool ShowsScore => !(open && Filming);
    public override float ShadowDistance => 70f;

    const float Frame = Rules.Frame, Dip = 0.45f; // seconds, from black after the intro

    Duel sim;
    StandingView view;
    StandingHud hud;
    StandingAudio sound;
    Brain brain;
    readonly Hands hands = new Hands(); // of whoever plays here
    Foresight.Hands line; // the host's, for what the joiner does
    StandingFollower follower; // the joiner's, and of whoever watches
    StandingFilm film; // while it plays
    readonly List<PointerEvent> clicks = new List<PointerEvent>();
    bool open, seen;
    float acc, ending, dip;
    int happened, stride;

    /// <summary>Who plays at this machine, or -1.</summary>
    static int Here => NetSession.Watching ? -1 : NetSession.Mode == NetSession.Role.Client ? 1 : 0;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        sim = new Duel(Random.Range(1, 1000000)) { Trust = NetSession.Mode == NetSession.Role.Host };
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(Random.Range(1, 1000000), Stick.Taps, wide: true);
        view = new StandingView(transform);
        hud = new StandingHud();
        sound = new StandingAudio(view);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin();
        if (Here >= 0 && GameManager.FavoriteKit > 0) hands.Kit = Kit.Of(GameManager.FavoriteKit);
        Show(0.02f);
    }

    /// <summary>The next round: the kits are the ones they had.</summary>
    public override void Follow(Scenario last)
    {
        if (!(last is LastTwoStanding before) || before.sim == null || NetSession.Mode == NetSession.Role.Client) return;
        sim.Again(before.sim);
        if (Here >= 0) hands.Kit = sim.P[Here].Kit;
    }

    void Begin()
    {
        view.Reset(sim);
        hud.Reset();
        sound.Reset();
        if (Here >= 0) hands.Reset(sim.P[Here]);
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); Tick(); open = true; }

    /// <summary>The intro comes before the first round. Everybody can skip theirs, and nobody has to wait for the other one's.</summary>
    bool Filming => !seen && sim != null && sim.Phase == Phase.Kit && sim.Filmed < Rules.Film && !GameManager.Touring;

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (open && Filming) { if (film != null && Time.timeScale > 0f && film.Skipped(clicks)) seen = true; }
        else if (open && Here >= 0 && Time.timeScale > 0f) Read(dt);
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled steps
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Frame - 0.001f));
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (sim.Phase == Phase.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Rules.OverFor) DeclareWinner(sim.Winner);
    }

    void Read(float dt)
    {
        if (sim.Phase == Phase.Kit)
        {
            int did = hud.Choose(hands, view);
            if (did > 0) sound.Pick(did == 2);
            if (did > 0) GameManager.FavoriteKit = hands.Kit.Number;
            return;
        }
        hands.Read(Controls.LocalStand(), sim.P[Here], Slower(), dt);
    }

    /// <summary>A stick turns more slowly while it is on the rival.</summary>
    float Slower()
    {
        if (!Controls.OnPad) return 1f;
        Soldier me = sim.P[Here], other = sim.P[1 - Here];
        if (me.Dead || other.Dead || me.Slot == 2) return 1f;
        Vector3 to = other.Chest - me.Shoulder, way = Soldier.Look(hands.Yaw, hands.Pitch);
        return Vector3.Cross(to, way).magnitude < 2.4f && Vector3.Dot(to, way) > 0f && to.magnitude < 55f && sim.Sees(me, other) ? 0.55f : 1f;
    }

    /// <summary>The clock waits while kits are chosen and the end is looked at, and goes on into overtime.</summary>
    protected override void Tick() => TimeLeft = Mathf.Clamp(Rules.Seconds - sim.Time, 0.05f, Rules.Seconds - 1f /* or the arena says GO! all that time */) + Time.deltaTime;

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        follower.Run(dt, open && Here >= 0 ? hands.Take(sim.Phase).Pack() : Stick.Idle(sim.P[1]).Pack());
        if (!follower.Ready) { Show(dt); return; }
        if (sim != follower.Sim)
        {
            sim = follower.Sim;
            happened = follower.EventCount;
            Kit kit = hands.Kit;
            Begin();
            if (Here >= 0 && GameManager.FavoriteKit > 0) hands.Kit = kit;
        }
        open = sim.Tick > 0 || follower.Pace > 0f;
        view.Before(follower.Before);
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) Happen(follower.Events[happened % most]);
        Show(open ? dt * follower.Pace : dt);
    }

    void Advance()
    {
        if (!open) return;
        view.Before(sim);
        var mine = Here >= 0 ? hands.Take(sim.Phase) : Stick.Idle(sim.P[0]);
        sim.Step(mine, brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack(line.For(sim.Tick + 1, sim.P[1].Held.Pack())) : Stick.Idle(sim.P[1]));
        foreach (var e in sim.Events)
        {
            Happen(e);
            if (e.Kind == Ev.Down) SlowMo.Play(0.32f, 0.75f);
        }
        sim.Events.Clear();
    }

    void Happen(in Standing.Sim.Event e)
    {
        if (e.Kind == Ev.Count && Here >= 0) { hands.Reset(sim.P[Here]); view.Before(sim); }
        view.Happen(sim, e, Here >= 0 ? hands : null);
        hud.Happen(sim, e, view);
        sound.Happen(sim, e);
    }

    void Show(float dt)
    {
        dip = Mathf.Max(0f, dip - dt);
        if (Filming && open)
        {
            if (film == null) film = new StandingFilm(view, GameManager.LocalPlayer);
            film.Draw(dt, sim.Filmed);
            sound.Update(film, dt);
            return;
        }
        if (film != null)
        {
            film.End(); film = null; seen = true; dip = Dip;
            view.Reset(sim, false);
        }
        bool ready = (open || CountingDown) && !Filming;
        view.Draw(sim, Here >= 0 ? hands : null, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), ready, dt);
        hud.Update(sim, view, dt);
        sound.Update(sim, open, dt);
    }

    /// <summary>The round ends by itself. Should its clock and the arena's ever disagree, it goes by their health.</summary>
    protected override int DecideOnTimeout()
    {
        float a = sim.P[0].Hp, b = sim.P[1].Hp;
        return sim.Phase == Phase.Over ? sim.Winner : a == b ? -1 : a > b ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new StandingFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint || !open && !CountingDown) return;
        if (film != null) { film.Over(); return; }
        if (Filming) return;
        hud.Draw(sim, view, Here >= 0 ? hands : null, open);
        if (dip > 0f) UI.Fill(new Rect(0f, 0f, UI.W, 1080f), new Color(0f, 0f, 0f, dip / Dip));
    }
}
