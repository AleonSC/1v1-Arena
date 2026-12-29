using System.Collections.Generic;
using Fighting;
using UnityEngine;

/// <summary>
/// A fighting game: pick a fighter, then two knockouts win it. Brought over from the Fighting-Game repository.
/// The fight itself (rules, moves, CPU opponent, drawing) is in Fighting/; this fits it into the arena.
///
/// Online it doesn't use the Mirror. The fight gives the same result from the same buttons, so the host sends the
/// buttons both players have pressed and the joiner plays the fight out itself, at the full 60 frames a second.
/// </summary>
public class SquareUp : Scenario
{
    public override string Title => "Square Up";
    public override Briefing Briefing => new Briefing
    {
        View = "2D fighting game",
        Goal = "Pick a fighter, then knock your rival out.",
        TimeUp = "Most health wins",
        Rules = new[]
        {
            ("Block", "Hold away from your rival. Add down to crouch."),
            ("Read the glow", $"{UI.Colored("White", Color.white)}: block either way. {UI.Colored("Green", new Color(0.45f, 0.9f, 0.45f))}: crouch. "
                + $"{UI.Colored("Orange", new Color(1f, 0.65f, 0.25f))}: stand. {UI.Colored("Purple", new Color(0.8f, 0.55f, 1f))}: can't be blocked."),
            ("Combo", "Light, heavy, special, each as the last one connects."),
            ("Throw", "Can't be blocked. Press throw yourself to escape."),
            ("Parry", "Tap toward your rival just before a hit lands."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move, jump, crouch", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Light", "[F]", "[Comma]", "[X]"),
            new Briefing.Binding("Heavy", "[G]", "[Period]", "[Y]"),
            new Briefing.Binding("Special", "[H]", "[Slash]", "[B]"),
            new Briefing.Binding("Throw", "[T]", "[Semicolon]", "[A]"),
            new Briefing.Binding("Dash", "[Left Shift]", "[Right Shift]", "[RT]"),
            new Briefing.Binding("Weave (down or up)", "[Q]", "[Right Ctrl]", "[LT]"),
        },
    };
    public override int WinsNeeded => 2;
    public override float TimeLimit => Sim.RoundFrames / 60f;

    const float Frame = 1f / 60f, PickTime = 15f;
    const int PoseFrames = 160; // how long the winner poses before holding still. The sim starts another round at 170
    const int CatchUp = 4, SkipAhead = 40; // joiner: frames behind the host before it hurries, and before it jumps

    static readonly int[] lastPick = { 0, 1 }; // whoever you played last is picked for you next time
    static int fights;

    Stage stage;
    Sim sim;
    Cpu cpu;
    readonly InputQueue[] input = { new InputQueue(), new InputQueue() };
    readonly int[] pick = { 0, 1 };
    readonly bool[] locked = new bool[2];
    bool open; // the intro is over
    float acc, pace = Frame, sinceKo;

    // The buttons of the whole fight, as pairs: the frame they changed on, and both players' masks in one number.
    readonly List<float> log = new List<float>();
    int id, logged = -1;

    // Joiner
    bool joiner;
    int hostTick, played, playing;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++fights;
        stage = new Stage();
        pick[0] = lastPick[0];
        pick[1] = Bot.Active ? Random.Range(0, Roster.All.Length) : lastPick[1];
        locked[1] = Bot.Active;
    }

    void OnDestroy() => stage?.Dispose();

    public override void StartRound()
    {
        base.StartRound();
        if (sim == null) TimeLeft = PickTime; // the arena's timer shows the time left to pick, then the fight's own clock
        open = true;
        for (int p = 0; p < 2; p++) input[p].Reset(p);
    }

    protected override void Tick()
    {
        if (sim == null)
        {
            for (int p = 0; p < 2; p++) Choose(p);
            if ((!locked[0] || !locked[1]) && TimeLeft > 0f) return;
            lastPick[0] = pick[0];
            if (!Bot.Active) lastPick[1] = pick[1];
            BeginFight();
        }
        // The arena shouts "GO!" for the first 0.8 s of the time limit, so stay just past that until the fight is on.
        TimeLeft = sim.Phase == Phase.Intro ? TimeLimit - 0.9f : sim.Time / 60f;
    }

    void Choose(int p)
    {
        do
        {
            int before = input[p].Now, press = input[p].Take() & ~before, n = Roster.All.Length;
            if (locked[p]) continue;
            int step = ((press & Pad.R) != 0 ? 1 : 0) - ((press & Pad.L) != 0 ? 1 : 0);
            if (step != 0) { pick[p] = (pick[p] + step + n) % n; Sfx.Play(Sound.Click); }
            if ((press & (Pad.Buttons | Pad.Dash)) != 0) { locked[p] = true; Sfx.Play(Sound.Pickup, 0.7f); }
        } while (input[p].Waiting);
    }

    /// <summary>The same two fighters again. They stand on their marks during the 3-2-1, which does for the fight's own "Ready", so they can go on GO.</summary>
    public override void Follow(Scenario last)
    {
        for (int p = 0; p < 2; p++) { pick[p] = ((SquareUp)last).pick[p]; locked[p] = true; }
        BeginFight();
        while (sim.Phase == Phase.Intro) sim.Step(0, 0); // the joiner's skips it too: it's behind
    }

    void BeginFight()
    {
        if (Bot.Active) cpu = new Cpu(Mathf.RoundToInt(Bot.Skill * 2f));
        sim = new Sim(Roster.All[pick[0]].Id, Roster.All[pick[1]].Id);
        stage.Reset();
        acc = sinceKo = 0f;
    }

    protected override void Update()
    {
        if (stage == null) return; // the joiner's copy, before its first snapshot
        if (!joiner && open) for (int p = 0; p < 2; p++) input[p].Read(p);
        base.Update();

        if (sim == null)
        {
            if (open) stage.DrawPick(pick, locked); else stage.DrawEmpty();
            return;
        }
        if (open || joiner) Advance();
        stage.DrawFight(sim, pace < Frame * 0.9f ? Mathf.Clamp01(acc / Frame) : 1f); // displays above 60 Hz get frames in between
    }

    void Advance()
    {
        float dt = Time.deltaTime;
        if (joiner)
        {
            int behind = hostTick - sim.Tick;
            if (sim.Phase != Phase.Over && behind > SkipAhead) Skip();
            else if (behind > CatchUp) dt *= 1.25f;
            if (sim.Phase == Phase.Over && (sinceKo += Time.deltaTime) < 0.8f) dt *= 0.25f; // the host's slow motion
        }
        dt = Mathf.Min(0.1f, dt);
        if (Mathf.Abs(dt - Frame) < 0.0012f) dt = Frame; // lock to 60 Hz displays: no dropped or doubled frames
        acc += dt;
        pace = dt < Frame * 0.6f ? dt : pace + (dt - pace) * 0.05f;
        int n = 0;
        while (acc >= Frame - 0.00001f && n++ < 5) { acc -= Frame; Step(); }
        if (n >= 5) acc = 0f;
    }

    void Step()
    {
        bool over = sim.Phase == Phase.Over;
        if (over ? sim.PhaseT >= PoseFrames : joiner && sim.Tick >= hostTick) { stage.Hold(); return; }

        if (over) sim.Step(0, 0); // buttons no longer matter, so the joiner needn't wait for the host's
        else if (joiner) Replay();
        else
        {
            int a = input[0].Take(), b = cpu != null ? cpu.Think(sim, 1) : input[1].Take();
            Record(a | b << Shift);
            sim.Step(a, b);
            if (sim.Phase == Phase.Over) DeclareWinner(sim.Last);
        }
        stage.Tick(sim);
    }

    // ---------------------------------------------------------------- online

    const int Header = 8, Shift = 11, Mask = (1 << Shift) - 1; // two 11-bit masks fit a float exactly
    float[] packet;

    void Record(int masks)
    {
        if (masks == logged) return;
        logged = masks;
        log.Add(sim.Tick);
        log.Add(masks);
    }

    public override float[] HudData()
    {
        if (NetSession.Mode != NetSession.Role.Host) return null;
        if (packet == null || packet.Length != Header + log.Count)
        {
            packet = new float[Header + log.Count];
            log.CopyTo(packet, Header);
        }
        packet[0] = id;
        packet[1] = open ? 1 : 0;
        for (int p = 0; p < 2; p++) { packet[2 + p] = pick[p]; packet[4 + p] = locked[p] ? 1 : 0; }
        packet[6] = sim != null ? 1 : 0;
        packet[7] = sim != null ? sim.Tick : 0;
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < Header) return;
        joiner = true;
        if (stage == null) stage = new Stage();
        if (id != (int)d[0]) // the first we hear of it
        {
            id = (int)d[0];
            sim = null;
            log.Clear();
            played = playing = 0;
        }
        open = d[1] != 0;
        for (int p = 0; p < 2; p++) { pick[p] = (int)d[2 + p]; locked[p] = d[4 + p] != 0; }
        for (int i = Header + log.Count; i < d.Length; i++) log.Add(d[i]); // it only ever grows
        hostTick = (int)d[7];
        if (sim == null && d[6] != 0) BeginFight();
    }

    void Replay()
    {
        while (played < log.Count && log[played] <= sim.Tick) { playing = (int)log[played + 1]; played += 2; }
        sim.Step(playing & Mask, playing >> Shift);
    }

    /// <summary>Far behind, after joining mid-fight or a long hiccup: catch up unseen.</summary>
    void Skip()
    {
        while (sim.Tick < hostTick && sim.Phase != Phase.Over) Replay();
        stage.Reset();
    }

    // ---------------------------------------------------------------- text

    static Font display, plain;
    static GUIStyle style;

    static readonly string[] Tips =
    {
        "Combo: light, heavy, special, each as the last one lands. Uppercut (away + heavy), then hold up, to juggle.",
        "Dash to dodge. Tap toward just before a hit to parry it. Hold weave, then down to duck or up to hop.",
    };

    /// <summary>"You" and "Bot", or "P1" and "P2" when sharing a screen.</summary>
    static string Who(int p)
    {
        if (!Controls.SoloMachine) return "P" + (p + 1);
        if (NetSession.Watching) return "P" + (Make.Seats[p] + 1);
        return p == GameManager.LocalPlayer ? "You" : Bot.Active ? "Bot" : "Rival";
    }

    public override void DrawHud(float[] data)
    {
        if (stage == null || !open) return;
        if (style == null) style = new GUIStyle { wordWrap = false, clipping = TextClipping.Overflow };
        if (display == null) display = Resources.Load<Font>("Fonts/DelaGothicOne-Regular");
        if (plain == null) plain = Resources.Load<Font>("Fonts/Outfit-SemiBold");
        if (sim == null) PickText(); else FightText();
    }

    void PickText()
    {
        float mid = stage.W / 2;
        Label("Pick your fighter", mid, 98, 36, Ink.Dark, 0, true);
        Label("vs", mid, 240, 54, Ink.Dark, 0, true);
        for (int p = 0; p < 2; p++)
        {
            var c = Roster.All[pick[p]];
            float x = stage.SideX(p);
            Label($"{c.Name} ({Who(p)})", x, 372, 26, Ink.Dark, 0, true);
            Label(c.Style, x, 396, 16, Ink.Dark, 0);
            for (int n = 0; n < Roster.All.Length; n++)
                Label(Roster.All[n].Name, stage.ChipX(p, n) + Stage.ChipW / 2, Stage.ChipY + Stage.ChipH / 2, 16, n == pick[p] ? Color.white : (Color)Ink.Dark, 0);
            Label(locked[p] ? "Ready" : Who(p) == "Rival" ? "Choosing..." : "Left or right to choose, any attack to lock in", x, 466, 15, Ink.Dark, 0);
        }
        for (int i = 0; i < Tips.Length; i++) Label(Tips[i], mid, 500 + i * 20, 14, Ink.Dark, 0);
    }

    void FightText()
    {
        float mid = stage.W / 2;
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? 16 : stage.W - 16;
            int anchor = i == 0 ? -1 : 1;
            var hurt = sim.P[1 - i];
            Label($"{sim.Chars[i].Name} ({Who(i)})", x, 54, 17, Ink.Dark, anchor);
            if (hurt.Combo < 2) continue;
            Label($"{hurt.Combo} hits", x, 104, 32, Ink.Dark, anchor, true);
            Label($"{hurt.ComboDamage} damage", x, 134, 17, Ink.Dark, anchor);
        }
        if (sim.Phase == Phase.Intro) Outlined("Ready", mid, 205, 82, 7);
        else if (sim.Phase == Phase.Over) Outlined(sim.Reason, mid, 150, 82, 7); // clear of the arena's result banner
        else if (sim.P[0].St == St.Clash || sim.P[0].Dueling)
        {
            Outlined(sim.ClashCount > 1 ? "Clash x" + sim.ClashCount : "Clash", mid, 130, 46, 4);
            if (sim.P[0].St == St.Clash) Outlined("Attack again! Special beats heavy, heavy beats light", mid, 168, 20, 2);
        }
    }

    void Outlined(string s, float x, float y, float size, float thick)
    {
        for (int a = 0; a < 12; a++) Label(s, x + Mathf.Cos(a * Mathf.PI / 6) * thick, y + Mathf.Sin(a * Mathf.PI / 6) * thick, size, Ink.Dark, 0, true);
        Label(s, x, y, size, Color.white, 0, true);
    }

    /// <summary>In the stage's units. anchor: -1 left, 0 centre, 1 right. y is the vertical middle of the line.</summary>
    void Label(string s, float x, float y, float size, Color c, int anchor, bool big = false)
    {
        float k = stage.Scale / UI.Scale, left = stage.OffX / UI.Scale, top = stage.OffY / UI.Scale;
        style.font = big ? display : plain;
        style.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * k));
        style.normal.textColor = c;
        style.alignment = anchor < 0 ? TextAnchor.MiddleLeft : anchor == 0 ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight;
        GUI.Label(new Rect(left + (anchor < 0 ? x : anchor == 0 ? x - 600 : x - 1200) * k, top + (y - size) * k, 1200 * k, size * 2 * k), s, style);
    }
}
