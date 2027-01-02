using Sunder;
using Sunder.Sim;
using UnityEngine;
using InputQueue = Fighting.InputQueue;

/// <summary>
/// A duel out in the void, on one of six stages picked at random: two rivals, five forms each, bought in the middle of the fight. The rules are in
/// Skysunder/Sim (numbers in Rules.cs), how it looks in Skysunder/SunderView.cs, and the models come from Art/Skysunder. This fits it
/// into the arena.
///
/// Online the host sends the whole fight, and the joiner's runs ahead of it, by just enough for what they press to arrive in time:
/// see Skysunder/Sim/Online.cs and Core/Net/Sim/Foresight.cs.
/// </summary>
public class Skysunder : Scenario
{
    public override string Title => "Skysunder";
    public override Briefing Briefing => new Briefing
    {
        View = "Fighting Game",
        Goal = "Beat your rival out of the sky.",
        TimeUp = "Most health wins",
        Rules = new[]
        {
            ("Combo", "Tap Melee a few times, then Ki Blast to send them flying."),
            ("Follow up", "They're flying? Ki Blast hits again, Perception slams, Dash gives chase."),
            ("Gold bar", "Full? Transform into a stronger form, or spend it on your finale."),
            ("Guard", "Just in time, it puts you behind them. A full Smash breaks it."),
            ("Perception", "Turns attacks aside while energy lasts. A full Smash goes through it."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Fly", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Up / down", "[Space] / [Ctrl]", "[LB] / [LT]"),
            new Briefing.Binding("Melee (hold: Smash)", "[Click]", "[X]"),
            new Briefing.Binding("Ki Blast (hold: heavy)", "[Right click]", "[Y]"),
            new Briefing.Binding("Perception", "Hold [Q]", "Hold [B]"),
            new Briefing.Binding("Guard", "Hold [E]", "Hold [RB]"),
            new Briefing.Binding("Dash", "[F]", "[A]"),
            new Briefing.Binding("Charge", "Hold [Shift]", "Hold [RT]"),
            new Briefing.Binding("Dragon Dash", "[Shift] + [F]", "[RT] + [A]"),
            new Briefing.Binding("Beam", "[Shift] + [Right click]", "[RT] + [Y]"),
            new Briefing.Binding("Finale", "[Shift] + [Q]", "[RT] + [B]"),
            new Briefing.Binding("Transform", "[Z]", "[D-pad up]"),
            new Briefing.Binding("Revenge, when hit", "[R]", "[Right stick]"),
        },
    };
    public override float TimeLimit => 180f;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;

    const float Frame = Rules.Frame;
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Duel sim;
    SunderView view;
    SunderHud hud;
    SunderMusic music;
    Brain brain;
    readonly InputQueue[] input = { new InputQueue(), new InputQueue() };
    Foresight.Hands line; // the host's, for what the joiner does
    SunderFollower follower; // the joiner's, and of whoever watches
    bool open;
    float acc;
    int happened, stride;
    /// <summary>The stage of the fight before, which isn't picked again right away.</summary>
    static int last = Stages.Open;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        // Nobody but whoever runs the fight picks a stage. The joiner hears of it with the first word, and sees only the void until then.
        bool runs = NetSession.Mode != NetSession.Role.Client;
        if (runs) { int next = Random.Range(0, last < 0 ? Stages.Count : Stages.Count - 1); last = last >= 0 && next >= last ? next + 1 : next; }
        sim = new Duel(runs ? last : Stages.Open);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(Random.Range(1, 1000000), Hold.Taps, last, wide: true);
        view = new SunderView(transform);
        view.Reset();
        hud = new SunderHud();
        music = new SunderMusic(view.Eye(0).gameObject);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        view.Tick(sim);
        Show(1f, 0f);
    }

    void OnDestroy()
    {
        view?.Destroy();
        Controls.Flying = false;
    }

    public override void StartRound()
    {
        base.StartRound();
        for (int p = 0; p < 2; p++) input[p].Reset(p);
        open = true;
    }

    protected override void Update()
    {
        if (view == null) return;
        Controls.Flying = true; // every frame: the round before this one switches them off as it goes
        bool joiner = NetSession.Mode == NetSession.Role.Client;
        if (open) for (int p = joiner ? Joined : 0; p < 2; p++) input[p].Read(p);
        for (int p = 0; p < 2; p++) if (Controls.FightQuiet(p)) hud.Quiet[p] = !hud.Quiet[p];
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (joiner && Follow(dt)) return;
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Frame - 0.001f));
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; if (joiner) view.Tick(sim); else Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt, acc / Frame);
    }

    /// <summary>The clock waits while someone has the stage.</summary>
    protected override void Tick() { if (sim.Star >= 0) TimeLeft += Time.deltaTime; }

    /// <summary>What the hands at this machine do in the next step.</summary>
    Hold Take(int p) => new Hold(input[p].Take(), Controls.FightStick(p));

    /// <summary>One frame of the joiner's, or of whoever watches. False before the fight: then they only stand there.</summary>
    bool Follow(float dt)
    {
        if (follower == null) return false;
        follower.Run(dt, new Hold(input[Joined].Now, Controls.FightStick(Joined)).Pack());
        if (!follower.Ready) return false;
        if (sim != follower.Sim)
        {
            sim = follower.Sim;
            happened = follower.EventCount;
            view.Reset(); hud.Reset();
            open = false;
        }
        if (!open)
        {
            if (sim.Tick == 0 && follower.Pace <= 0f) return false;
            open = true;
            input[Joined].Reset(Joined);
        }
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) view.Happen(sim, follower.Events[happened % most]);
        Show(dt * follower.Pace, follower.Blend);
        return true;
    }

    void Advance()
    {
        if (open)
        {
            Hold a = Take(0), b = brain != null ? new Hold(brain.Think(sim, 1)) : line != null ? Hold.Unpack(line.For(sim.Tick + 1, sim.P[1].Hands.Pack())) : Take(1);
            sim.Done = !IsPlaying; // time may have run out with both still standing
            sim.Step(a, b);
        }
        view.Tick(sim);
        foreach (var e in sim.Events) view.Happen(sim, e);
        sim.Events.Clear();
        if (sim.Over) DeclareWinner(sim.Winner);
    }

    /// <summary>t: how far it is from the last step to the next.</summary>
    void Show(float dt, float t)
    {
        view.Draw(sim, Mathf.Clamp01(t), dt);
        hud.Tick(sim, dt);
        music.Draw(Mathf.Clamp01((sim.P[0].Form + sim.P[1].Form) / 5f), !open || sim.Over, dt);
    }

    protected override int DecideOnTimeout()
    {
        float a = sim.P[0].Hp, b = sim.P[1].Hp;
        return Mathf.Abs(a - b) < 0.01f ? -1 : a > b ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new SunderFollower(NetSession.Watching, () => Take(Joined)) { Picture = view, Stepped = view.Tick }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
