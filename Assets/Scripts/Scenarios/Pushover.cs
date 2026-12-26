using System.Collections.Generic;
using Push;
using Push.Sim;
using UnityEngine;

/// <summary>
/// A coin pusher for two: a long table full of coins, a golden monkey in the middle, and a player at either end who wants it over the
/// other one's edge. Every coin is a real one. The rules and the physics are in Push/Sim (numbers in Rules.cs), how it looks in
/// Push/PushView.cs, and the machine comes from Art/Push. This fits it into the arena.
///
/// Online the host plays the game and sends what there is to see, a third of the coins at a time (Push/Sim/Scene.cs). The joiner
/// sees that a moment later, but its own chute follows its own hands at once.
/// </summary>
public class Pushover : Scenario
{
    public override string Title => "Pushover";
    public override Briefing Briefing => new Briefing
    {
        View = "3D coin pusher",
        Goal = "Shove the statue off their edge.",
        TimeUp = "Whoever's half it stands on loses",
        Rules = new[]
        {
            ("Coins", "Shoot them to push the pile. What falls off your edge is yours to shoot again."),
            ("Ram", "Shoves the whole pile. Their gate stops it."),
            ("Gate", "A wall behind the statue, for two seconds. A big coin smashes it."),
            ("Magnet", "Your half holds on when they tilt, and pulls big coins over."),
            ("Tilt", "Everything slides their way. Now ram!"),
        },
        Controls = new[]
        {
            new Briefing.Binding("Aim", "[Mouse] or [A] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Shoot (hold)", "[Click]", "[Enter]", "[RT]"),
            new Briefing.Binding("Ram", "[Space]", "[Right Shift]", "[A]"),
            new Briefing.Binding("Gate / Magnet", "[Right click] / [E]", "[O] / [U]", "[LT] / [RB]"),
            new Briefing.Binding("Tilt / Big coin", "[Q] / [R]", "[H] / [P]", "[LB] / [X]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    public override float ShadowDistance => 36f;

    const int Kept = 12, Each = 6, Header = 5 + Kept * Each; // events sent along each time, in case an update gets lost
    const float Ending = 3.6f; // how long the end is looked at
    /// <summary>Which of the two sits at this machine, when it is the joiner's.</summary>
    const int Joined = 1;

    static int rounds;

    PushRun run;
    PushView view;
    PushHud hud;
    readonly Scene shown = new Scene();
    readonly Scene.Post post = new Scene.Post();
    readonly Scene.Stream stream = new Scene.Stream();
    readonly PushHands[] hands = { new PushHands(), new PushHands() };
    readonly float[] mine = new float[PushHands.Size];
    readonly List<Push.Sim.Event> recent = new List<Push.Sim.Event>();
    bool open, joiner, met, bot;
    float scale = 1f, ending, chute;
    int id, happened;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        joiner = NetSession.Mode == NetSession.Role.Client;
        bot = Bot.Active;
        view = new PushView(transform);
        hud = new PushHud();
        if (!joiner)
        {
            run = new PushRun(Random.Range(1, 1000000), bot ? new Brain(Bot.Skill, Random.Range(1, 1000000)) : null);
            run.Tick(0f, false, null, shown);
        }
        Begin(false);
        view.Draw(shown, false, 0f);
    }

    /// <summary>arrived: they are already playing.</summary>
    void Begin(bool arrived)
    {
        view.Reset(arrived);
        hud.Reset();
        chute = 0f;
        for (int p = 0; p < 2; p++)
        {
            hands[p].Reset();
            hands[p].Own = !NetSession.Watching && (joiner ? p == Joined : p == 0 || !bot && NetSession.Mode == NetSession.Role.Offline);
        }
    }

    void OnDestroy()
    {
        run?.Stop();
        view?.Destroy();
    }

    public override void StartRound() { base.StartRound(); open = true; }

    protected override void Update()
    {
        if (view == null) return;
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime);
        if (open && Time.timeScale > 0f) for (int p = 0; p < 2; p++) if (hands[p].Own) hands[p].Read(Controls.Fps(p), Mathf.Min(0.1f, Time.unscaledDeltaTime));
        if (joiner)
        {
            dt *= scale;
            if (stream.Sample(shown, dt, scale) && hands[Joined].Own && open && !shown.Over)
            {
                // Its own chute doesn't wait for the line
                chute = Mathf.MoveTowards(chute, hands[Joined].X * Game.Way(Joined) * Rules.ChuteReach, dt * Rules.ChuteRun * 1.6f);
                var me = shown.Sides[Joined];
                if (me.Out <= 0f) me.RamX = chute;
                me.X = chute;
                shown.Sides[Joined] = me;
            }
        }
        else
        {
            run.Tick(dt, open, Hands, shown);
            foreach (var e in run.Events)
            {
                view.Happen(shown, e);
                if (e.Kind == Ev.Won) SlowMo.Play(0.35f, 1.1f);
                else if (e.Kind == Ev.Clang || e.Kind == Ev.Smash) SlowMo.Play(0.4f, 0.10f);
                recent.Add(e);
                if (recent.Count > Kept) recent.RemoveAt(0);
                happened++;
            }
            run.Events.Clear();
        }
        view.Draw(shown, open, dt);
        hud.Tick(shown, open, dt);

        if (!joiner && run.Now.Over && IsPlaying && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(run.Now.Winner);
    }

    /// <summary>What a player does next. Once it is over they can only look on.</summary>
    Stick Hands(int p)
    {
        var s = hands[p].Take();
        if (!IsPlaying) s.Held = 0;
        return s;
    }

    /// <summary>The clock waits while the end is looked at.</summary>
    protected override void Tick() => TimeLeft = joiner || run.Now.Over ? TimeLeft + Time.deltaTime : Mathf.Max(run.Now.Left, 0.05f);

    /// <summary>The game ends by itself. Should its clock and the arena's ever disagree, it goes by where the statue stands.</summary>
    protected override int DecideOnTimeout()
    {
        var s = run != null ? run.Now : shown;
        return s.Over ? s.Winner : s.Statue.z > 0f ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData()
    {
        if (!joiner || !hands[Joined].Own) return null;
        hands[Joined].Write(mine, id);
        return mine;
    }

    public override void JoinerSent(float[] data)
    {
        if (joiner || run == null || bot || data == null || data.Length != PushHands.Size || (int)data[0] != id) return;
        if (open) hands[Joined].Hear(data);
    }

    public override float[] HudData()
    {
        if (NetSession.Mode != NetSession.Role.Host || run == null) return null;
        var d = post.Write(run.Now, Header);
        d[0] = id;
        d[1] = open ? 1f : 0f;
        d[2] = Time.timeScale;
        d[3] = happened;
        d[4] = 0f;
        for (int i = 0; i < Kept; i++)
        {
            bool on = i < recent.Count;
            var e = on ? recent[i] : default;
            int at = 5 + i * Each;
            d[at] = on ? (float)e.Kind : -1f;
            d[at + 1] = e.Who; d[at + 2] = e.N;
            d[at + 3] = e.At.x; d[at + 4] = e.At.y; d[at + 5] = e.At.z;
        }
        return d;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < Header + Scene.Header || view == null) return;
        joiner = true;
        bool fresh = !met || id != (int)d[0]; // the first we hear of it
        if (fresh) stream.Clear();
        if (!stream.Add(d, Header)) return;
        met = true;
        open = d[1] != 0f;
        scale = d[2];
        if (fresh) { id = (int)d[0]; happened = (int)d[3]; Begin(stream.Newest.Time > 2f); }

        // What happened since the last one, oldest first.
        int all = (int)d[3], count = 0;
        while (count < Kept && d[5 + count * Each] >= 0f) count++;
        for (int i = 0; i < count; i++)
        {
            int at = 5 + i * Each;
            if (all - count + i < happened) continue;
            view.Happen(shown, new Push.Sim.Event { Kind = (Ev)(int)d[at], Who = Mathf.Clamp((int)d[at + 1], 0, 1), N = (int)d[at + 2], At = new Vector3(d[at + 3], d[at + 4], d[at + 5]) });
        }
        happened = all;
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || joiner && !met || UnityEngine.Event.current.type != EventType.Repaint) return;
        hud.Draw(shown, view, open);
    }
}
