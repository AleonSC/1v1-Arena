using System.Collections.Generic;
using Saber;
using UnityEngine;
using InputQueue = Fighting.InputQueue;

/// <summary>
/// A duel with light sabers in a small ring. The rules are in Saber/SaberSim.cs, the moves in SaberMoves.cs, how they
/// look in SaberPose.cs and the models in Art/Blender. This fits it into the arena.
///
/// Online it doesn't use the Mirror: both machines draw their own. The host sends the state of the fight, and the
/// joiner plays on from it by itself until the next one arrives.
/// </summary>
public class SaberDuel : Scenario
{
    public override string Title => "Saber Duel";
    public override Briefing Briefing => new Briefing
    {
        View = "3D fighting game",
        Goal = "Cut your rival down.",
        TimeUp = "Most health wins",
        Rules = new[]
        {
            ("Slash", "Tap it up to three times. From further off, it's a lunge."),
            ("Heavy", "Slow, but it breaks a guard down. From further off, it's a leap."),
            ("Low sweep", "Trips your rival. Of the guards, only a low one stops it."),
            ("Guard height", "While guarding, hold up for high or down for low. High is best against heavies. Low stops sweeps, but not heavies."),
            ("Parry and dodge", "Raise your guard just before a blow, or dodge the way you hold."),
            ("The Force", "Toward pushes, away pulls, up throws them in the air, down slams them. Costs half the purple bar, and so does throwing your saber."),
            ("Saber Storm", "Hits fill the gold bar. When it's full, press slash and heavy together."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Slash", "[F]", "[Comma]", "[X]"),
            new Briefing.Binding("Heavy", "[G]", "[Period]", "[Y]"),
            new Briefing.Binding("Low sweep", "[T]", "[Semicolon]", "[A]"),
            new Briefing.Binding("The Force", "[H] + direction", "[/] + direction", "[Right stick]"),
            new Briefing.Binding("Guard", "Hold [Q]", "Hold [Right Ctrl]", "Hold [LT]"),
            new Briefing.Binding("Dodge", "[Left Shift]", "[Right Shift]", "[B]"),
            new Briefing.Binding("Saber throw", "[Q] + [H]", "[Right Ctrl] + [/]", "[LT] + [RT]"),
            new Briefing.Binding("Saber Storm", "[F] + [G]", "[Comma] + [Period]", "[X] + [Y]"),
        },
        HardMode = "Cuts take arms and legs, and stumps bleed.",
        HardRules = new[]
        {
            ("Losing a limb", "Under 60% health, a cut that catches you attacking or staggered takes one off. The next goes under 30%."),
            ("Which one", "First slash: left arm. Others and heavies: right arm. Sweep: a leg."),
            ("Left arm", "No Force, no saber throw, and your guard wears down faster."),
            ("Right arm", "The saber changes hands: slower swings, less damage."),
            ("Both arms", "You lose."),
            ("A leg", "Down on one knee: you crawl, and can't dodge, lunge or leap."),
            ("Bleeding", "A stump drains health for six seconds. It can't kill you."),
        },
    };
    public override float TimeLimit => 90f;
    public override bool BuiltByJoiner => true;

    const float Frame = 1f / 60f;
    const int Kept = 10, Header = 4 + Kept * 2; // events sent along each time, in case a snapshot gets lost
    const int Ahead = 5; // joiner: how many frames it may play on by itself

    static int rounds;

    Sim sim;
    View view;
    Saber.Bot bot;
    readonly InputQueue[] input = { new InputQueue(), new InputQueue() };
    readonly float[] shown = { Sim.Full, Sim.Full }; // health bars drain a moment after the hit
    bool open, joiner, met;
    float acc, scale = 1f, stage;
    int id, happened, hostTick;
    readonly List<Saber.Event> recent = new List<Saber.Event>();
    readonly float[] packet = new float[Header + Sim.Size];

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        sim = new Sim();
        view = new View(transform);
        view.Reset(sim);
        joiner = NetSession.Mode == NetSession.Role.Client;
        if (global::Bot.Active) bot = new Saber.Bot(global::Bot.Skill, Random.Range(1, 1000000));
        Show(1f);
    }

    void OnDestroy()
    {
        view?.Destroy();
        Controls.TriggerSpecial = Controls.ForceStick = false;
    }

    public override void StartRound()
    {
        base.StartRound();
        for (int p = 0; p < 2; p++) input[p].Reset(p);
        Open();
        Sfx.Play(Sound.SaberOn, 0.8f, 0.92f);
        Sfx.Play(Sound.SaberOn, 0.8f, 1.06f);
    }

    void Open()
    {
        open = true;
        foreach (var d in view.D) d.Lit = true;
    }

    protected override void Update()
    {
        if (view == null) return;
        Controls.TriggerSpecial = Controls.ForceStick = true; // every frame: the round before this one switches them off as it goes
        if (!joiner && !open) sim.Maims = Hard; // they agree on it before the countdown
        if (!joiner && open) for (int p = 0; p < 2; p++) input[p].Read(p);
        base.Update();

        float dt = Mathf.Min(0.1f, Time.deltaTime) * (joiner ? scale : 1f);
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        int n = 0;
        while (acc >= Frame - 0.00001f && n++ < 6) { acc -= Frame; Advance(); }
        if (n >= 6) acc = 0f;
        Show(dt);
    }

    /// <summary>The clock waits for the special move.</summary>
    protected override void Tick() { if (sim.Star >= 0 || sim.Finisher >= 0) TimeLeft += Time.deltaTime; }

    void Advance()
    {
        if (open && !(joiner && sim.Tick - hostTick >= Ahead))
        {
            if (joiner) sim.Step(sim.P[0].Held, sim.P[1].Held);
            else
            {
                int a = input[0].Take(), b = bot != null ? bot.Think(sim, 1) : input[1].Take();
                bool live = IsPlaying; // time may have run out with both still standing
                sim.Step(live ? a : 0, live ? b : 0);
            }
        }
        view.Tick(sim);
        if (!joiner)
            foreach (var e in sim.Events)
            {
                view.Happen(sim, e);
                recent.Add(e);
                if (recent.Count > Kept) recent.RemoveAt(0);
                happened++;
            }
        sim.Events.Clear(); // the joiner hears of them from the host
        if (sim.Over && !joiner) DeclareWinner(sim.Winner);
    }

    void Show(float dt)
    {
        view.Draw(sim, Mathf.Clamp01(acc / Frame), dt);
        stage = Mathf.MoveTowards(stage, view.Staged ? 1f : 0f, dt * 6f);
        for (int p = 0; p < 2; p++) if (view.Ached[p] > 0.45f || shown[p] < sim.P[p].Hp) shown[p] = Mathf.MoveTowards(shown[p], sim.P[p].Hp, dt * 45f);
    }

    protected override int DecideOnTimeout()
    {
        float a = sim.P[0].Hp, b = sim.P[1].Hp;
        return Mathf.Abs(a - b) < 0.01f ? -1 : a > b ? 0 : 1;
    }

    // ---------------------------------------------------------------- online

    public override float[] HudData()
    {
        if (NetSession.Mode != NetSession.Role.Host || sim == null) return null;
        packet[0] = id;
        packet[1] = open ? 1f : 0f;
        packet[2] = Time.timeScale;
        packet[3] = happened;
        for (int i = 0; i < Kept; i++)
        {
            bool on = i < recent.Count;
            packet[4 + i * 2] = on ? (float)recent[i].Kind : -1f;
            packet[5 + i * 2] = on ? recent[i].Who : 0f;
        }
        sim.Save(packet, Header);
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < packet.Length || view == null) return;
        joiner = true;
        bool fresh = !met || id != (int)d[0]; // this copy lives on when the same game is played twice in a row
        met = true;
        if (fresh)
        {
            id = (int)d[0];
            happened = (int)d[3];
            open = false;
            foreach (var one in view.D) one.Lit = false;
        }
        scale = d[2];
        int before = sim.Tick;
        sim.Load(d, Header);
        if (fresh) view.Reset(sim);
        hostTick = sim.Tick;
        if (d[1] != 0f && !open) Open();
        if (fresh) { shown[0] = sim.P[0].Hp; shown[1] = sim.P[1].Hp; }

        // What happened since the last one, oldest first.
        int all = (int)d[3], count = 0;
        while (count < Kept && d[4 + count * 2] >= 0f) count++;
        for (int i = 0; i < count; i++)
            if (all - count + i >= happened) view.Happen(sim, new Saber.Event { Kind = (Ev)(int)d[4 + i * 2], Who = (int)d[5 + i * 2] }, false);
        happened = all;

        // Back to where this machine had already got to.
        for (int ahead = Mathf.Clamp(before - hostTick, 0, Ahead); ahead > 0 && open && !fresh; ahead--) sim.Step(sim.P[0].Held, sim.P[1].Held);
        sim.Events.Clear();
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        float w = UI.W, wide = Mathf.Min(560f, w / 2f - 370f);
        DrawSting(w);
        for (int p = 0; p < 2; p++)
        {
            var f = sim.P[p];
            var c = Make.PlayerColors[p];
            float ache = view.Ache(p), x = (p == 0 ? w / 2f - 340f - wide : w / 2f + 340f) + 14f * ache * Mathf.Sin(Time.time * 85f);
            // Everything empties towards the middle of the screen.
            Rect Bar(float y, float high, float t, float of = 1f) { float all = wide * of, on = all * Mathf.Clamp01(t); return new Rect(p == 0 ? x + wide - on : x, y, on, high); }
            UI.Panel(new Rect(x - 6f, 20f, wide + 12f, 60f), Color.Lerp(UI.Dark, UI.Danger, ache));
            UI.Fill(Bar(26f, 28f, 1f), new Color(0f, 0f, 0f, 0.55f));
            UI.Fill(Bar(26f, 28f, shown[p] / Sim.Full), Color.Lerp(Color.white, UI.Accent, view.Ached[p] * 2.5f)); // what the last blows took: gold, as one of the bars is red
            UI.Fill(Bar(26f, 28f, f.Hp / Sim.Full), f.Hp <= 25f ? Color.Lerp(c, Color.white, 0.45f * UI.Pulse(9f)) : c);
            if (f.Bleed > 0 && !sim.Over) // what a stump still takes
            {
                float left = Mathf.Max(1f, f.Hp - f.Bleed * Sim.BleedRate / 60f), from = wide * left / Sim.Full, on = wide * f.Hp / Sim.Full - from;
                if (on > 0f) UI.Fill(new Rect(p == 0 ? x + wide - from - on : x + from, 26f, on, 28f), Color.Lerp(new Color(0.3f, 0f, 0.02f), new Color(0.75f, 0.04f, 0.05f), UI.Pulse(7f)));
            }
            UI.Fill(Bar(26f, 9f, f.Hp / Sim.Full), new Color(1f, 1f, 1f, 0.16f));

            bool tired = view.Call == Ev.Tired && view.Caller == p && view.Called < 0.4f;
            UI.Fill(Bar(60f, 6f, 1f), new Color(0f, 0f, 0f, 0.55f));
            UI.Fill(Bar(60f, 6f, f.Guard / Sim.Full), f.Guard < 30f ? Color.Lerp(UI.Danger, Color.white, 0.5f * UI.Pulse(12f)) : new Color(0.92f, 0.94f, 1f));
            // Force: one half for each push.
            for (int k = 0; k < 2; k++)
            {
                float half = wide * 0.5f - 2f, on = half * Mathf.Clamp01(f.Force / Sim.PushCost - k), from = k * (wide * 0.5f + 2f);
                Rect Half(float width) => new Rect(p == 0 ? x + wide - from - width : x + from, 69f, width, 6f);
                UI.Fill(Half(half), tired ? UI.Alpha(UI.Danger, 0.7f) : new Color(0f, 0f, 0f, 0.55f));
                UI.Fill(Half(on), f.NoOffArm ? new Color(0.24f, 0.23f, 0.28f) : on >= half ? new Color(0.65f, 0.5f, 1f) : new Color(0.42f, 0.34f, 0.62f));
            }
            if (sim.Maims && stage <= 0f) DrawBody(p == 0 ? x : x + wide, p);
            if (f.St == St.Reach) // which way does what
            {
                var hint = new Rect(x + wide / 2f - 170f, 118f, 340f, 44f);
                UI.Text(hint, p == 0 ? "‹ Pull" : "‹ Push", 34, Color.white, TextAnchor.MiddleLeft, true, 2);
                UI.Text(hint, p == 0 ? "Push ›" : "Pull ›", 34, Color.white, TextAnchor.MiddleRight, true, 2);
                hint.y -= 32f;
                UI.Text(hint, "Lift", 34, Color.white, TextAnchor.MiddleCenter, true, 2);
                hint.y += 64f;
                UI.Text(hint, "Slam", 34, Color.white, TextAnchor.MiddleCenter, true, 2);
            }
        }
        if (!open) return;
        for (int p = 0; p < 2; p++) DrawLost(w, p);
        if (stage <= 0f) for (int p = 0; p < 2; p++) DrawMeter(w, p);
        if (stage > 0f) DrawStage(w);
        if (sim.Locked) DrawLock(w);
        else DrawCall(w);
    }

    /// <summary>The edge of the screen goes red for whoever is hit: all round for a player who has it to themselves, on their own side where two share it.</summary>
    void DrawSting(float w)
    {
        int me = GameManager.LocalPlayer;
        for (int p = 0; p < 2; p++)
        {
            float ache = view.Ache(p);
            if (ache < 0.02f || me >= 0 && me != p) continue;
            if (me == p) UI.Vignette(new Rect(0f, 0f, w, 1080f), UI.Alpha(UI.Danger, 0.5f * ache));
            else UI.Glow(new Rect(p == 0 ? -0.2f * w : 0.8f * w, -270f, 0.4f * w, 1620f), UI.Alpha(UI.Danger, 0.7f * ache));
        }
    }

    /// <summary>The health they just lost, over their head. A string of blows adds up.</summary>
    void DrawLost(float w, int p)
    {
        float t = view.Ached[p];
        if (t >= 1f || view.Staged) return;
        float size = 44f + 34f * Mathf.Clamp01(view.Lost[p] / 30f), pop = 1f + 0.7f * Mathf.Exp(-t * 16f);
        var at = view.Over(p);
        var r = new Rect(at.x * w - 150f, Mathf.Max(170f, (1f - at.y) * 1080f - 100f - 36f * t), 300f, 100f);
        UI.Text(r, "-" + Mathf.Max(1, Mathf.RoundToInt(view.Lost[p])), Mathf.RoundToInt(size * pop), UI.Alpha(Color.Lerp(Color.white, UI.Danger, t * 7f), Mathf.Clamp01((1f - t) * 4f)), TextAnchor.MiddleCenter, true, 4);
    }

    /// <summary>Hard mode: what is left of them, seen from behind, and what that means. edge: the outer end of their health bar.</summary>
    void DrawBody(float edge, int p)
    {
        const float wide = 48f, y = 96f;
        var f = sim.P[p];
        float x = p == 0 ? edge : edge - wide;
        var whole = Color.Lerp(Make.PlayerColors[p], Color.white, 0.3f);
        var gone = new Color(0.45f, 0.03f, 0.05f, 0.55f + 0.45f * UI.Pulse(6f) * Mathf.Clamp01(f.Bleed));
        Color Of(int part) => (f.Lost & part) != 0 ? gone : whole;
        UI.Panel(new Rect(x - 8f, y - 8f, wide + 16f, 112f), UI.Dark);
        UI.Circle(new Vector2(x + 24f, y + 9f), 9f, Of(Saber.Part.Head));
        UI.Fill(new Rect(x + 13f, y + 21f, 22f, 32f), whole);
        UI.Fill(new Rect(x + 3f, y + 21f, 8f, 34f), Of(Saber.Part.LeftArm));
        UI.Fill(new Rect(x + 37f, y + 21f, 8f, 34f), Of(Saber.Part.RightArm));
        UI.Fill(new Rect(x + 13f, y + 55f, 10f, 40f), Of(Saber.Part.LeftLeg));
        UI.Fill(new Rect(x + 25f, y + 55f, 10f, 40f), Of(Saber.Part.RightLeg));

        float line = y - 6f;
        void Say(string what, Color c)
        {
            UI.Text(new Rect(p == 0 ? x + wide + 18f : x - 278f, line, 260f, 28f), what, 22, c, p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, true, 2);
            line += 27f;
        }
        if (f.Bleed > 0 && !sim.Over) Say("Bleeding", Color.Lerp(UI.Danger, Color.white, 0.4f * UI.Pulse(6f)));
        if (f.NoOffArm) Say("No Force", Color.white);
        if (f.NoSwordArm) Say("Weak swings", Color.white);
        if (f.Lame) Say("No dodging", Color.white);
    }

    /// <summary>The special move's own bar, in the bottom corner.</summary>
    void DrawMeter(float w, int p)
    {
        const float wide = 440f, high = 16f, y = 996f;
        var f = sim.P[p];
        float x = p == 0 ? 60f : w - 60f - wide, on = wide * Mathf.Clamp01(f.Meter / Sim.Full);
        bool full = f.Meter >= Sim.Full;
        UI.Panel(new Rect(x - 6f, y - 6f, wide + 12f, high + 12f), UI.Dark);
        UI.Fill(new Rect(x, y, wide, high), new Color(0f, 0f, 0f, 0.55f));
        UI.Fill(new Rect(p == 0 ? x : x + wide - on, y, on, high), full ? Color.Lerp(UI.Accent, Color.white, 0.6f * UI.Pulse(9f)) : new Color(0.8f, 0.56f, 0.16f));
        UI.Text(new Rect(x, y - 52f, wide, 44f), full ? "SABER STORM READY" : "SABER STORM", full ? 32 : 22, full ? Color.Lerp(UI.Accent, Color.white, 0.5f * UI.Pulse(9f)) : UI.Alpha(Color.white, 0.55f), p == 0 ? TextAnchor.LowerLeft : TextAnchor.LowerRight, true, 2);
    }

    /// <summary>Black bars, the name of the move, and a count of the blows.</summary>
    void DrawStage(float w)
    {
        float high = 112f * Mathf.SmoothStep(0f, 1f, stage);
        UI.Fill(new Rect(0f, 0f, w, high), Color.black);
        UI.Fill(new Rect(0f, 1080f - high, w, high), Color.black);
        int who = Mathf.Max(sim.Star, sim.Finisher);
        if (who < 0) return;
        var f = sim.P[who];
        var c = Color.Lerp(Make.PlayerColors[who], Color.white, 0.25f);
        if (sim.Star >= 0)
        {
            float t = f.F / (float)Sim.FlashTime, slide = 260f * Mathf.Pow(1f - Mathf.Clamp01(t * 3f), 3f) + 40f * t, a = Mathf.Clamp01(t * 6f);
            // On the side where there is nobody.
            var r = new Rect(who == 0 ? w * 0.5f + slide : w * 0.5f - 800f - slide, 410f, 800f, 130f);
            UI.Text(r, "SABER", 120, UI.Alpha(c, a), TextAnchor.MiddleCenter, true, 4);
            r.y += 118f;
            UI.Text(r, "STORM", 120, UI.Alpha(c, a), TextAnchor.MiddleCenter, true, 4);
            return;
        }
        int hits = 0, last = 0;
        foreach (var b in Sim.Blows) if (b.At <= f.F) { hits++; last = b.At; }
        if (f.F >= Sim.CrashAt) { hits++; last = Sim.CrashAt; }
        float pop = 1f + 0.55f * Mathf.Exp(-(f.F - last) / 3.5f), left = Mathf.Clamp01((Sim.FinishTime - f.F) / 12f);
        float x = who == 0 ? 120f : w - 420f;
        UI.Text(new Rect(x, 770f, 300f, 120f), hits.ToString(), Mathf.RoundToInt(110f * pop), UI.Alpha(UI.Accent, left), TextAnchor.LowerCenter, true, 4);
        UI.Text(new Rect(x, 884f, 300f, 50f), hits == 1 ? "HIT" : "HITS", 38, UI.Alpha(Color.white, left), TextAnchor.MiddleCenter, true, 3);
    }

    void DrawLock(float w)
    {
        const float wide = 620f, high = 26f, y = 856f; // below the hands: the blades cross at the top
        float mid = w / 2f, at = Mathf.Clamp(sim.LockV, -1f, 1f) * wide / 2f, shake = 3f * Mathf.Sin(Time.unscaledTime * 60f);
        UI.Text(new Rect(0f, y - 78f, w, 64f), "BLADES LOCKED", 50, Color.white, TextAnchor.MiddleCenter, true, 3);
        UI.Panel(new Rect(mid - wide / 2f - 6f, y - 6f, wide + 12f, high + 12f), UI.Dark);
        UI.Fill(new Rect(mid - wide / 2f, y, wide / 2f + at, high), Make.PlayerColors[0]);
        UI.Fill(new Rect(mid + at, y, wide / 2f - at, high), Make.PlayerColors[1]);
        UI.Glow(new Vector2(mid + at, y + high / 2f + shake), 46f, new Color(1f, 0.9f, 0.7f, 0.9f));
        UI.Fill(new Rect(mid + at - 3f, y - 10f, 6f, high + 20f), Color.white);
        UI.Text(new Rect(0f, y + 42f, w, 44f), "Hammer slash!", 32, UI.Alpha(UI.Accent, 0.6f + 0.4f * UI.Pulse(16f)), TextAnchor.MiddleCenter, true, 2);
    }

    void DrawCall(float w)
    {
        string s = view.Call == Ev.Parry ? "PARRY" : view.Call == Ev.Break ? "GUARD BROKEN" : view.Call == Ev.Unlock ? "OVERPOWERED" : view.Call == Ev.Sever ? (view.Took & Saber.Part.Legs) != 0 ? "LEG OFF" : "ARM OFF" : null;
        float t = view.Called / 0.9f;
        if (s == null || t >= 1f || sim.Over) return;
        float pop = 1f + 0.5f * Mathf.Exp(-t * 22f), a = Mathf.Clamp01((1f - t) * 3f);
        // On the side of whoever pulled it off.
        int side = view.Call == Ev.Break || view.Call == Ev.Sever ? 1 - view.Caller : view.Caller;
        var r = new Rect(w / 2f + (side == 0 ? -780f : 180f), sim.Maims ? 200f : 150f, 600f, 90f);
        UI.Text(r, s, Mathf.RoundToInt(58f * pop), UI.Alpha(Color.Lerp(Make.PlayerColors[side], Color.white, 0.35f), a), TextAnchor.MiddleCenter, true, 4);
    }
}
