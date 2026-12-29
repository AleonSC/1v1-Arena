using System.Collections.Generic;
using Scrap;
using Scrap.Sim;
using UnityEngine;

/// <summary>
/// Build a robot out of parts, then drive it by remote from outside a steel box until one of the two is scrap. The rules, the
/// physics and what breaks are in Scrap/Sim (numbers in Rules.cs), how it looks in Scrap/ScrapView.cs, and the models come from
/// Art/Scrap. This fits it into the arena.
///
/// Online the whole fight is sent, and the joiner's machine runs its own a little ahead of it, with their hands on their robot: see
/// Scrap/Sim/Online.cs. What breaks, and who has won, only the host decides.
/// </summary>
public class SpareParts : Scenario
{
    public override string Title => "Spare Parts";
    public override Briefing Briefing => new Briefing
    {
        View = "Robot combat",
        Goal = "Build a robot. Wreck theirs.",
        TimeUp = "The robot in better shape wins",
        Rules = new[]
        {
            ("Build", "Body, drive, weapon and armour, up to " + Rules.MostMass.ToString("0") + " kg. Walkers may weigh more."),
            ("Damage", "Hits dent, tear and pierce plates right where they land. What's behind them breaks next."),
            ("Win", "Wreck the frame, the battery or the brain."),
            ("Counted out", "Can't move for " + Rules.CountSeconds.ToString("0") + " seconds? You lose."),
            ("The box", "Floor saws come up. The pit opens in the last " + Rules.PitLeft.ToString("0") + " seconds."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Drive and pick parts", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Weapon", "[Click] or [F]", "[Enter]", "[RT]"),
            new Briefing.Binding("Spin the other way / get back up", "[Right click] or [E]", "[O]", "[LT]"),
            new Briefing.Binding("Slide sideways (hold)", "[Left Shift]", "[Right Shift]", "[A]"),
            new Briefing.Binding("Ready", "[Space]", "[Enter]", "[A]"),
            new Briefing.Binding("Save favorite / camera", "[Q]", "[P]", "[Y]"),
            new Briefing.Binding("Load favorite", "[R]", "[U]", "[X]"),
            new Briefing.Binding("Music", "[M]", "[M]", ""),
        },
    };
    public override int WinsNeeded => 2;
    public override float TimeLimit => Rules.FightSeconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => box == null || box.Phase != Phase.Build; // the parts can be clicked
    public override bool ShowsClock => box != null && box.Phase == Phase.Fight;
    public override float ShadowDistance => 26f;

    const float Frame = Rules.Frame;
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    Box box;
    ScrapView view;
    ScrapHud hud;
    ScrapAudio sound;
    Brain brain;
    Foresight.Hands line; // the host's, for what the joiner does
    ScrapFollower follower; // the joiner's, and of whoever watches
    /// <summary>What they hold, and what they have pressed since the last step.</summary>
    readonly Pad[] held = new Pad[2], taps = new Pad[2];
    readonly bool[] looked = new bool[2], loaded = new bool[2];
    /// <summary>A favorite that is being put together, and for how many frames it has been done.</summary>
    readonly Build[] wanted = new Build[2];
    readonly int[] done = { Done, Done };
    const int Done = 30; // half a second, in which the host may still say otherwise
    readonly List<PointerEvent> clicks = new List<PointerEvent>();
    bool open;
    float acc;
    int happened, stride;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        bool joiner = NetSession.Mode == NetSession.Role.Client;
        int seed = joiner ? 1 : Random.Range(1, 1000000), viewer = NetSession.Watching ? -2 : GameManager.LocalPlayer;
        box = new Box(seed);
        if (NetSession.Mode == NetSession.Role.Host) line = new Foresight.Hands(seed, Pad.Taps, wide: true);
        view = new ScrapView(transform, viewer);
        hud = new ScrapHud(viewer);
        sound = new ScrapAudio(gameObject, viewer);
        if (Bot.Active) brain = new Brain(Random.Range(1, 1000000), Bot.Skill);
        view.Jump(box);
        Show(0.02f);
    }

    /// <summary>The next round begins with the robots of the last one, repaired, and with less time to change them.</summary>
    public override void Follow(Scenario last)
    {
        if (!(last is SpareParts before) || before.box == null || NetSession.Mode == NetSession.Role.Client) return;
        box.Rebuild(before.box);
        view.Jump(box);
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    bool Own(int p) => !NetSession.Watching && (NetSession.Mode == NetSession.Role.Client ? p == Joined : p == 0 || brain == null && NetSession.Mode == NetSession.Role.Offline);

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        hud.Point(false, default);
        if (open && Time.timeScale > 0f) for (int p = 0; p < 2; p++) if (Own(p)) Read(p);
        if (NetSession.Mode == NetSession.Role.Client) { Follow(dt); return; }
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        stride = Mathf.Max(1, Mathf.CeilToInt(dt / Frame - 0.001f));
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);
        if (box.Phase == Phase.Over && box.Age >= Rules.OverSeconds && IsPlaying && Time.timeScale > 0f) DeclareWinner(box.Winner);
    }

    /// <summary>What a player does now. Presses stay until a step has seen them.</summary>
    void Read(int p)
    {
        ref var pad = ref taps[p];
        var hands = Controls.Fps(p);
        bool building = box.Phase == Phase.Build, keep = hands.Extra && !looked[p], load = hands.Reload && !loaded[p];
        held[p] = default;
        if (building)
        {
            pad.Up |= Controls.Pressed(p, Controls.Up); pad.Down |= Controls.Pressed(p, Controls.Down);
            pad.Left |= Controls.Pressed(p, Controls.Left); pad.Right |= Controls.Pressed(p, Controls.Right);
            pad.Act |= Controls.Pressed(p, Controls.Action);
            if (!Controls.OnPad(p) && Controls.Pointer(p, out var at, clicks))
            {
                Vector2 On(Vector2 v) => new Vector2(UI.W * 0.5f + v.x * UI.H, UI.H * 0.5f - v.y * UI.H);
                hud.Point(true, On(at));
                foreach (var c in clicks) if (c.Down && hud.Pick(p, On(c.Pos), out int row, out int way)) { pad.Row = row; pad.Way = way; }
                foreach (var c in clicks) if (c.Down) { keep |= hud.Keeps(p, On(c.Pos)); load |= hud.Loads(p, On(c.Pos)); }
            }
            if (keep) Keep(p);
            if (load) Load(p);
            Assemble(p, ref pad);
        }
        else
        {
            pad.Fire |= hands.Fire; pad.Alt |= hands.Aim;
            held[p] = new Pad { Fire = hands.Fire, Alt = hands.Aim, Go = hands.Move.y, Side = hands.Sprint ? hands.Move.x : 0f, Turn = hands.Sprint ? 0f : hands.Move.x };
            if (keep && GameManager.LocalPlayer >= 0) view.FromBooth = !view.FromBooth;
        }
        looked[p] = hands.Extra; loaded[p] = hands.Reload;
    }

    Pad Take(int p) { var now = held[p].With(taps[p]); taps[p] = default; return now; }

    // ---------------------------------------------------------------- favorites

    void Keep(int p)
    {
        var b = box.Robots[p].Build;
        if (!b.Legal) { hud.Say(p, "Too heavy to save"); return; }
        GameManager.KeepRobot(p, b.Text());
        hud.Say(p, "Saved as your favorite");
        Sfx.Play(Sound.Pickup, 0.6f);
    }

    void Load(int p)
    {
        if (box.Robots[p].Done) return;
        if (!Build.Read(GameManager.FavoriteRobot(p), out wanted[p])) { hud.Say(p, "No favorite saved yet"); return; }
        done[p] = 0;
        hud.Say(p, "Favorite loaded");
    }

    /// <summary>Presses for them until it is their favorite.</summary>
    void Assemble(int p, ref Pad pad)
    {
        if (done[p] >= Done) return;
        if (box.Robots[p].Done) { done[p] = Done; return; }
        bool more = box.Robots[p].Build.Towards(wanted[p], out var next);
        if (!more && (pad.Left || pad.Right || pad.Act || pad.Way > 0)) { done[p] = Done; return; } // they go on from there
        done[p] = more ? 0 : done[p] + 1;
        if (more) pad = next;
    }

    /// <summary>The clock only runs during the fight, and waits while the end is looked at.</summary>
    protected override void Tick() => TimeLeft = box.Phase == Phase.Over ? TimeLeft + Time.deltaTime : Mathf.Max(box.Clock, 0.05f);

    void Advance()
    {
        if (open)
        {
            Pad a = Take(0), b = brain != null ? brain.Think(box, 1) : line != null ? Pad.Unpack(line.For(box.Tick + 1, box.Drove(1).Pack())) : Take(1);
            box.Step(IsPlaying ? a : default, IsPlaying ? b : default);
        }
        view.Tick(box);
        for (happened = Mathf.Max(happened, box.Moments.Count - box.Moments.Kept); happened < box.Moments.Count; happened++)
        {
            var e = box.Moments[happened];
            Happen(e);
            // Time holds its breath.
            if (e.Kind == Happening.Won) SlowMo.Play(0.22f, 1.5f);
            else if (box.Phase != Phase.Fight) continue;
            else if (e.Kind == Happening.Disarmed || e.Kind == Happening.Wheel) SlowMo.Play(0.35f, 0.35f);
            else if (e.Kind == Happening.Strike && e.What != 3 && e.Power > 5200f) SlowMo.Play(0.45f, 0.18f);
        }
    }

    void Happen(in Moment e) { view.Happen(box, e); hud.Happen(box, e); sound.Happen(box, view, e); }

    /// <summary>One frame of the joiner's, or of whoever watches.</summary>
    void Follow(float dt)
    {
        if (follower == null) { Show(dt); return; }
        follower.Tap(taps[Joined]);
        taps[Joined] = default;
        follower.Run(dt, held[Joined].Pack());
        if (!follower.Ready) { Show(dt); return; }
        if (box != follower.Sim)
        {
            box = follower.Sim;
            happened = follower.EventCount;
            view.Jump(box);
        }
        open = box.Tick > 0 || follower.Pace > 0f;
        view.Follow(follower.Before, box);
        int most = follower.Events.Length;
        for (happened = Mathf.Max(happened, follower.EventCount - most); happened < follower.EventCount; happened++) Happen(follower.Events[happened % most]);
        Show(dt * follower.Pace);
    }

    void Show(float dt)
    {
        view.Draw(box, Mathf.Clamp01(follower != null && follower.Ready ? follower.Blend : acc / Frame), dt);
        hud.Update(box, dt);
        sound.Update(box, view, dt);
    }

    /// <summary>The fight ends by itself. Should its clock and the arena's ever disagree, it goes by what is left of them.</summary>
    protected override int DecideOnTimeout()
    {
        if (box.Phase == Phase.Over) return box.Winner;
        float a = box.Robots[0].Condition, b = box.Robots[1].Condition;
        return Mathf.Abs(a - b) < 0.005f ? -1 : a > b ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData() => follower?.Send();
    public override void JoinerSent(float[] data) => line?.Hear(data, box.Tick);
    public override float[] HudData() => line?.Write(box, open ? Time.timeScale : 0f, Mathf.Max(0f, acc), stride);

    public override void Mirrored(float[] data)
    {
        if (data == null || view == null) return;
        (follower = follower ?? new ScrapFollower(NetSession.Watching) { Picture = view }).Receive(data);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(box, view, open);
    }
}
