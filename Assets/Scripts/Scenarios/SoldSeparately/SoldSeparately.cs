using Foam;
using Foam.Sim;
using UnityEngine;

/// <summary>
/// A toy commercial from 1994: two kids in a backyard and one foam blaster. Ten darts as fast as you can click, then it's the other
/// one's turn, five times over, and whoever has hit more has won. In front of it you lean, duck and dive. The rules are in SoldSeparately/Sim
/// (numbers in Rules.cs), how it looks in SoldSeparately/FoamView.cs, and the yard comes from Art/SoldSeparately. This fits it into the arena.
///
/// Online the whole game is sent, and the joiner's machine runs its own a little ahead of it, with their hands on their player: see
/// SoldSeparately/Sim/Online.cs. Whether the joiner has hit anybody, only the host decides.
/// </summary>
public class SoldSeparately : Scenario
{
    public override string Title => "Sold Separately";
    public override Briefing Briefing => new Briefing
    {
        View = "Shooter",
        Goal = "Hit them more than they hit you.",
        Clock = $"0:{Rules.TurnFor:00}/round",
        Rules = new[]
        {
            ("Take turns", $"One shooter, one dodger. {Rules.Turns} rounds each, {Rules.Darts} darts per round. The gun switches hands each round."),
            ("Power-ups", "Power-ups spawn each round and offer different gameplay buffs. Shoot the power-up to claim it."),
            ("Dodge", "Tap Dodge and push to dive. Hold Lean and push to lean. Duck running sideways to slide."),
            ("Watch the blaster", "The mark on you shows where it points. It goes red as they shoot."),
        },
        SticksLeft = true,
        Controls = new[]
        {
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Left stick]"),
            new Briefing.Binding("Aim", "[Mouse]", "[Right stick]"),
            new Briefing.Binding("Shoot", "[Click] or [F]", "[RT]"),
            new Briefing.Binding("Dodge", "[Space]", "[A]"),
            new Briefing.Binding("Lean (Hold)", "[Right click] or [E]", "[LT]"),
            new Briefing.Binding("Duck (Hold)", "[C]", "[B]"),
        },
        Moves = new[]
        {
            new Briefing.Binding("Dive", "[A] or [D] + [Space]", "[Left stick] sideways + [A]"),
            new Briefing.Binding("Slide", "[W] + [Space]", "[Left stick] up + [A]"),
            new Briefing.Binding("Backflip", "[S] + [Space]", "[Left stick] down + [A]"),
            new Briefing.Binding("Jump", "[Space]", "[A]"),
            new Briefing.Binding("Lean", "Hold [Right click] + [W] [A] [S] [D]", "Hold [LT] + [Left stick]"),
            new Briefing.Binding("Low slide", "[A] or [D] + [C]", "[Left stick] sideways + [B]"),
        },
    };
    public override bool Endless => true; // it lasts as long as ten turns do
    public override bool ShowsClock => false; // each turn has one of its own: see FoamHud
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    public override float ShadowDistance => 26f;
    // The film before the first turn: see FoamFilm.
    public override float IntroSeconds => FoamFilm.Seconds;
    public override bool IntroEndsInBlack => true;
    public override void DrawOpening() => view?.DrawFilm(IntroAt);

    const float Frame = Rules.Frame;
    const int Ahead = 5; // for whoever watches: how many frames their machine may play on by itself
    const float Ending = 4.6f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Game sim;
    FoamView view;
    FoamHud hud;
    Brain brain;
    readonly Hands[] hands = { new Hands(), new Hands() };
    Foresight.Hands line; // the host's, for what the joiner does
    FoamFollower follower; // the joiner's
    readonly Foresight.Tape tape = new Foresight.Tape(); // for whoever only watches
    bool open, joiner, met;
    float acc, scale = 1f, ending;
    int id, happened, hostTick, stride;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        joiner = NetSession.Mode == NetSession.Role.Client;
        int seed = joiner ? 1 : Random.Range(1, 1000000);
        sim = new Game(seed) { Judge = !joiner };
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Stick.Taps);
        view = new FoamView(transform);
        hud = new FoamHud();
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin(false);
        Show(0.02f);
    }

    /// <summary>Everybody to their places. arrived: they are already playing.</summary>
    void Begin(bool arrived)
    {
        view.Reset(sim, arrived);
        hud.Reset();
        for (int p = 0; p < 2; p++)
        {
            hands[p].Reset();
            hands[p].Own = !NetSession.Watching && (joiner ? p == Joined : p == 0 || brain == null && NetSession.Mode == NetSession.Role.Offline);
        }
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime) * (joiner && follower == null ? scale : 1f);
        if (open && Time.timeScale > 0f) for (int p = 0; p < 2; p++) if (hands[p].Own) Read(p);
        if (follower != null) { Follow(dt); return; }
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Frame - 0.001f));
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);

        if (!joiner && sim.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(sim.Winner);
    }

    void Read(int p)
    {
        // Where the rival is from here: hands without a mouse keep their aim on them
        bool mouse = !Controls.OnPad, armed = sim.Shooter == p && !sim.Over && (sim.Phase != Phase.Hand || sim.Wait < 1.2f);
        hands[p].Read(Controls.Fps(p), sim.Toward(p, sim.Heart(1 - p)), mouse, armed, Mathf.Min(0.1f, Time.unscaledDeltaTime));
    }

    /// <summary>One frame of the joiner's.</summary>
    void Follow(float dt)
    {
        follower.Run(dt, hands[Joined].Now.Pack(sim.Shooter == Joined));
        if (!follower.Ready) { Show(dt); return; }
        if (sim != follower.Sim)
        {
            sim = follower.Sim;
            happened = follower.EventCount;
            Begin(sim.Tick > 120);
        }
        open = sim.Tick > 0 || follower.Pace > 0f;
        view.Follow(follower);
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) view.Happen(sim, follower.Events[happened % most]);
        Show(dt * follower.Pace);
    }

    /// <summary>Hands off, eyes where they were.</summary>
    static Stick Idle(Runner r) => new Stick { Yaw = r.Yaw, Pitch = r.Pitch };

    void Advance()
    {
        if (open && !(joiner && sim.Tick - hostTick >= Ahead))
        {
            if (joiner) sim.Step(sim.R[0].Held, sim.R[1].Held);
            else
            {
                Stick a = hands[0].Take(), b = brain != null ? brain.Think(sim, 1) : line != null ? Stick.Unpack((int)line.For(sim.Tick + 1, sim.R[1].Held.Pack(sim.Shooter == 1))) : hands[1].Take();
                bool live = IsPlaying && !sim.Over;
                sim.Step(live ? a : Idle(sim.R[0]), live ? b : Idle(sim.R[1]));
            }
        }
        view.Tick(sim);
        if (!joiner)
            foreach (var e in sim.Events)
            {
                view.Happen(sim, e);
                // Time holds its breath
                if (e.Kind == Ev.Coming) SlowMo.Play(0.28f, 0.45f);
                else if (e.Kind == Ev.Hit && sim.Drum == 0) SlowMo.Play(0.3f, 0.35f);
                else if (e.Kind == Ev.Won) SlowMo.Play(0.22f, 1.2f);
            }
        sim.Events.Clear(); // whoever watches hears of them from the host
    }

    void Show(float dt)
    {
        if (IntroAt >= 0f && IntroAt < FoamFilm.Seconds) { view.Film(sim, IntroAt, GameManager.LocalPlayer, dt); return; }
        if (IntroAt < 0f) FoamView.PrepareFilm(); // the briefing is still up
        view.CutFilm();
        view.Draw(sim, hands, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), open, dt);
        hud.Tick(sim, view);
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, sim.Tick);
    public override float[] HudData() => line?.Write(sim, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        joiner = true;
        if (NetSession.Watching) Watch(data);
        else (follower = follower ?? new FoamFollower(hands[Joined].Take)).Receive(data);
    }

    /// <summary>Whoever only watches sees the host's game, and what happens between two of its words is made up.</summary>
    void Watch(float[] data)
    {
        tape.Data = data;
        tape.Start(false);
        var word = new Foresight.Word();
        word.Sync(tape);
        bool fresh = !met || id != word.Id; // the first we hear of it
        if (fresh) sim = new Game(word.Id) { Judge = false };
        int before = sim.Tick;
        Vector3 a = sim.R[0].Root, b = sim.R[1].Root;
        sim.Sync(tape);
        met = true;
        scale = word.Pace;
        open = scale > 0f || sim.Tick > 0;
        hostTick = sim.Tick;
        if (fresh) { id = word.Id; happened = sim.MomentCount; Begin(sim.Tick > 120); }

        // What happened since the last one, oldest first.
        int all = sim.MomentCount;
        for (int n = Mathf.Max(happened, all - Game.Kept); n < all; n++) view.Happen(sim, sim.Moments[n % Game.Kept]);
        happened = all;

        // Back to where this machine had already got to.
        int ahead = fresh || !open ? 0 : Mathf.Clamp(before - hostTick, 0, Ahead);
        for (int k = 0; k < ahead; k++) sim.Step(sim.R[0].Held, sim.R[1].Held);
        sim.Events.Clear();
        if (!fresh && sim.Tick == before) view.Corrected(sim, a - sim.R[0].Root, b - sim.R[1].Root); // it slides over, not jumps
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(sim, view, open);
    }
}
