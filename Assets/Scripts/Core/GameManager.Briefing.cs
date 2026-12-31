using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// The window between rounds. It explains the next game (see Briefing) and stays until everyone is ready:
/// both players, or just the human against the bot. Then a 3-2-1 with a clear view of the world.
/// Pausing brings the same window back, with other buttons (see GameManager.Pause.cs), and so does the ! of a game on the TV.
/// </summary>
public partial class GameManager
{
    /// <summary>The window ignores buttons for this long, so mashing at the end of a round doesn't skip it.</summary>
    const float OpenSeconds = 0.6f;
    const float CountdownSeconds = 3f;
    /// <summary>The game that is on has a film of its own instead of a 3-2-1 (see Scenario.Intro).</summary>
    bool HasIntro => hudScenario != null && hudScenario.Intro > 0f;
    float Counted => HasIntro ? hudScenario.Intro : CountdownSeconds;

    readonly bool[] ready = new bool[2];
    /// <summary>Hard mode, for games that have one: each player lights their half of a skull, and it takes both. Asked anew before every round.</summary>
    readonly bool[] dares = new bool[2];
    bool HardChosen => dares[0] && dares[1] && hudScenario != null && hudScenario.Briefing.HardMode != "";

    void OpenBriefing()
    {
        ready[0] = dares[0] = false;
        ready[1] = dares[1] = Bot.Active; // it's up for anything
        phase = Phase.Briefing;
        phaseTimer = OpenSeconds;
    }

    void TickBriefing()
    {
        phaseTimer = Mathf.Max(0f, phaseTimer - Time.deltaTime);
        for (int p = 0; p < 2; p++)
        {
            if (Controls.UpPressed(p)) ToggleDare(p);
            if (Controls.ActionPressed(p)) ToggleReady(p);
            if (Controls.Pressed(p, Controls.Down) && MaySwap(p)) { SwapGame(p); return; }
        }
        if (!ready[0] || !ready[1]) return;

        current.Hard = HardChosen;
        OpenRound();
    }

    /// <summary>3, 2, 1. Or a film. Or neither.</summary>
    void CountDown()
    {
        if (current.StartsAtOnce)
        {
            phase = Phase.Playing;
            phaseTimer = FadeSeconds; // it comes up out of black
            tourTime = 0f;
            current.StartRound();
            return;
        }
        phase = Phase.Countdown;
        phaseTimer = current.Intro > 0f ? current.Intro : CountdownSeconds;
        current.CountingDown = true;
        if (current.Intro <= 0f) Sfx.Play(Sound.Beep);
        else { ready[0] = false; ready[1] = Bot.Active; } // nobody has asked to skip the film yet
    }

    /// <summary>Pressing again takes it back, as long as the other player isn't ready.</summary>
    void ToggleReady(int p)
    {
        if (phase != Phase.Briefing || phaseTimer > 0f) return;
        ready[p] = !ready[p];
        Sfx.Play(ready[p] ? Sound.Pickup : Sound.Click, 0.6f);
    }

    /// <summary>Yes to hard mode, or never mind.</summary>
    void ToggleDare(int p)
    {
        if (phase != Phase.Briefing || phaseTimer > 0f || current.Briefing.HardMode == "" || Bot.Active && p == 1) return;
        dares[p] = !dares[p];
        if (HardChosen) Sfx.Play(Sound.Growl, 0.8f, 0.7f);
        else Sfx.Play(dares[p] ? Sound.Snap : Sound.Click, 0.6f);
    }

    bool MatchPoint => Mathf.Max(Scores[0], Scores[1]) == RoundsToWin - 1;

    // ------------------------------------------------------------------ the window

    void DrawBriefing()
    {
        if (hudScenario == null) return;
        var bar = DrawGameCard();
        if (Bot.Active) ReadyButton(bar, 0);
        else
            for (int p = 0; p < 2; p++) ReadyButton(Split(bar, p, 2), p);
        UI.Fit(1f); // back to full size
    }

    /// <summary>One of `count` equal parts of a row, 20 apart.</summary>
    static Rect Split(Rect row, int i, int count)
    {
        float width = (row.width - 20f * (count - 1)) / count;
        return new Rect(row.x + i * (width + 20f), row.y, width, row.height);
    }

    /// <summary>
    /// The window itself: the game's picture, goal, rules and controls. Returns the bar along the bottom, for its buttons.
    /// It shrinks to fit, so call UI.Fit(1f) after drawing those. paused: says so in the corner, with this note above it.
    /// about: explains this game instead of the one that's on, before there is a match (see DrawInfo).
    /// </summary>
    Rect DrawGameCard(string paused = null, Scenario about = null)
    {
        var game = about != null ? about : hudScenario;
        var size = UI.Fit(1640f);
        float w = size.x, h = size.y, top = about != null ? 0f : 98f * h / UI.H; // below the scoreboard, which doesn't shrink

        const float pad = 40f, footer = 92f;
        var card = new Rect(w / 2f - 780f, 0f, 1560f, 964f);
        card.y = top + Mathf.Max(0f, (h - top - card.height) * 0.4f);
        Pixel.Window(Pixel.Grow(card, -6f));
        float x = card.x + pad, inner = card.width - pad * 2f, room = 0f; // room: what the corner on the right takes up
        var bar = new Rect(x, card.yMax - footer - 27f, inner, footer);
        if (paused != null)
        {
            UI.Pixels(new Rect(x, card.y + 28f, inner, 30f), paused, 28, Pixel.Mist, TextAnchor.MiddleRight);
            Pixel.Title(new Rect(x, card.y + 64f, inner, 56f), "PAUSED", 46, TextAnchor.MiddleRight);
            room = 310f;
        }
        if (game == null) return bar;
        var info = game.Briefing;

        // The game's picture, name and goal. Little signs among the rules or a movelist need the room: then the goal has a single line.
        bool signs = info.Signs.Length > 0;
        float header = signs || info.Moves.Length > 0 ? 214f : 262f, tall = header - 55f;
        var picture = new Rect(x + 4f, card.y + 36f, tall * 4f / 3f, tall);
        Pixel.Edge(picture);
        if (Event.current.type == EventType.Repaint) Cover(picture, game.GetType(), Time.unscaledTime);
        bool dare = paused == null && about == null && info.HardMode != "";
        if (dare) room = 520f;
        float tx = picture.xMax + 36f, tw = card.xMax - pad - tx;
        string progress = about != null ? "HOW TO PLAY" : Wild ? "WILDCARD  ·  between two rounds" : $"ROUND {round}  ·  FIRST TO {RoundsToWin}{(MatchPoint ? "  ·  MATCH POINT" : "")}", title = game.Title.ToUpper();
        UI.Pixels(new Rect(tx, card.y + 28f, tw, 30f), progress, 28, Pixel.Mist, TextAnchor.MiddleLeft);
        if (about != null && info.RolesToCome) UI.Pixels(new Rect(tx, card.y + 28f, tw, 30f), "Each role has more controls: you'll see yours before the round", 28, Pixel.Gold, TextAnchor.MiddleRight);
        Pixel.Title(new Rect(tx, card.y + 64f, tw, 56f), title, Pixel.Fitting(title, tw - room, 46), TextAnchor.MiddleLeft);
        var goal = new Rect(tx, card.y + 126f, dare ? tw - room : tw, header - 184f);
        int large = 34;
        while (large > 24 && UI.PixelHeight(info.Goal, goal.width, large) > goal.height) large--;
        UI.PixelText(goal, info.Goal, large, Color.white);
        float chip = tx;
        Chip(ref chip, card.y + header - 52f, info.View);
        int limit = Mathf.RoundToInt(game.TimeLimit);
        bool several = game.WinsNeeded > 1;
        if (several) Chip(ref chip, card.y + header - 52f, "Best of " + Bouts.BestOf(game.WinsNeeded));
        Chip(ref chip, card.y + header - 52f, info.Clock != "" ? "Time limit: " + info.Clock : game.Endless ? "No time limit" : $"Time limit: {limit / 60}:{limit % 60:00}{(several ? "/round" : "")}");
        if (!game.Endless) Chip(ref chip, card.y + header - 52f, "Time up: " + info.TimeUp);
        if (paused != null && game.Hard) Chip(ref chip, card.y + header - 52f, "HARD MODE", true);
        if (about != null && info.HardMode != "") Chip(ref chip, card.y + header - 52f, "Has a hard mode", true);
        if (dare) DrawDare(new Rect(card.xMax - pad - 500f, card.y + 36f, 494f, 160f), info);

        // Rules on the left, controls on the right, and the ready buttons along the bottom.
        float y = card.y + header, bodyHeight = card.height - header - footer - 50f, ruleWidth = signs ? 640f : 600f;
        UI.Fill(new Rect(x - pad + 6f, y, card.width - 12f, 4f), Pixel.Ink);
        UI.Fill(new Rect(x + ruleWidth + 30f, y, 4f, bodyHeight + 4f), Pixel.Ink);
        UI.Fill(new Rect(x - pad + 6f, y + bodyHeight + 4f, card.width - 12f, 4f), Pixel.Ink);
        bool grim = about == null && info.HardMode != "" && (paused != null ? game.Hard : dares[0] || dares[1] && !Bot.Active);
        DrawRules(new Rect(x, y + 18f, ruleWidth, bodyHeight - 18f), grim ? info.HardRules : info.Rules, grim, grim ? null : info);
        float left = x + ruleWidth + 62f;
        DrawControls(new Rect(left, y + 18f, card.xMax - pad - left, bodyHeight - 18f), info, KeysFor(game.GetType()), paused != null || about != null || !Paused); // not through the pause menu
        return bar;
    }

    static void Chip(ref float x, float y, string text, bool red = false)
    {
        const int size = 28;
        float width = UI.MeasurePixels(text, size) + 24f;
        UI.Fill(new Rect(x, y, width, 34f), red ? Pixel.Red : Pixel.Night);
        UI.Pixels(new Rect(x, y, width, 34f), text, size, red ? Color.white : Pixel.Mist);
        x += width + 10f;
    }

    /// <summary>
    /// The skull that switches hard mode on. Its left half is Player 1's and its right half Player 2's: each lights their own,
    /// with their Up button or a click.
    /// </summary>
    void DrawDare(Rect r, Briefing info)
    {
        int me = NetSession.Watching ? 2 : LocalPlayer; // 2: neither
        bool on = HardChosen;
        if (!Paused && me < 2) // not through the pause menu
        {
            if (UI.Hit(r, out bool hot))
            {
                if (IsClient) NetSession.Press(Controls.Up); // the host keeps track
                else ToggleDare(me);
            }
            if (hot) Pixel.Ring(r, 5f, 6f, Pixel.Team[me]);
        }
        UI.Fill(r, on ? Pixel.Red : Pixel.Night);
        Pixel.Ring(r, 0f, Pixel.Line, on && Pixel.Tick(0.6f) ? Pixel.Gold : Color.white);

        var skull = new Rect(r.x + 14f, r.y + 14f, 132f, 132f);
        Color Half(int p) => dares[p] ? on ? Color.white : Pixel.TeamInk[p] : Pixel.Plum;
        Pixel.Skull(skull, Half(0), Half(1));

        float x = skull.xMax + 18f, width = r.xMax - x - 16f;
        UI.Blocks(new Rect(x, r.y + 12f, width, 34f), "HARD MODE", 26, on ? Pixel.Gold : Color.white, TextAnchor.MiddleLeft);
        UI.PixelText(new Rect(x, r.y + 50f, width, 60f), info.HardMode, 26, on ? Color.white : Pixel.Mist);
        var line = new Rect(x, r.yMax - 46f, width, 36f);
        bool solo = Bot.Active;
        void Told(string what, Color c) => UI.Pixels(line, what, 28, c, TextAnchor.MiddleLeft);
        if (on) { Told(solo ? "It's on" : "You both agreed", Color.white); return; }
        if (me == 2) { Told(dares[0] || dares[1] ? $"{Make.PlayerName(dares[0] ? 0 : 1)} wants it" : "It takes both of them", Pixel.Mist); return; }
        if (dares[me]) { Told($"Waiting for {Make.PlayerName(1 - me)}" + Dots(), Color.white); return; }
        // Whoever hasn't agreed yet is told how to.
        string key = Controls.OnPad ? "D-pad up" : "W"; // the stick does it too
        DrawKeys(line, $"{(solo || !dares[1 - me] ? "Press" : "Your rival wants it. Press")} [{key}]{(Controls.OnPad ? "" : " or click")}", 28);
    }

    static void Heading(Rect r, string text, Color c) => UI.Blocks(new Rect(r.x, r.y, r.width, 30f), text, 19, c, TextAnchor.MiddleLeft);

    const float SignSize = 60f, SignLine = 20f, SignsHigh = SignSize + SignLine + 12f;

    /// <summary>What to look out for: Briefing.Signs.</summary>
    static void DrawSigns(Rect r, Briefing info)
    {
        int count = info.Signs.Length;
        var sheet = Resources.Load<Texture2D>(info.SignSheet);
        for (int i = 0; i < count; i++)
        {
            var place = Split(r, i, count);
            var box = new Rect(place.center.x - SignSize / 2f, r.y + 2f, SignSize, SignSize);
            UI.Fill(Pixel.Grow(box, 3f), Pixel.Ink);
            if (sheet != null) GUI.DrawTextureWithTexCoords(box, sheet, new Rect(i / (float)count, 0f, 1f / count, 1f));
            UI.Pixels(new Rect(place.x, box.yMax + 5f, place.width, SignLine), info.Signs[i], 25, Color.white);
        }
    }

    static void DrawRules(Rect r, (string Name, string Text)[] rules, bool hard, Briefing signs)
    {
        float extra = signs != null && signs.Signs.Length > 0 ? SignsHigh : 0f, name = extra > 0f ? 27f : 34f;
        var c = hard ? Pixel.Rose : Pixel.Gold;
        Heading(r, hard ? "WHAT HARD MODE ADDS" : "HOW IT WORKS", c);
        const float indent = 26f, closest = 2f;
        int size = 32;
        float width = r.width - indent, y = r.y + 40f;
        float Total(int at)
        {
            float sum = extra;
            foreach (var rule in rules) sum += name + UI.PixelHeight(rule.Text, width, at);
            return sum;
        }
        while (size > 21 && Total(size) + closest * (rules.Length - 1) > r.yMax - y) size--; // a wordy game, rather than running into the buttons
        // Spread out to fill the column, but not so far that it falls apart.
        float gap = Mathf.Clamp((r.yMax - y - Total(size)) / Mathf.Max(1, rules.Length), closest, 18f);
        foreach (var rule in rules)
        {
            UI.Fill(new Rect(r.x, y + name / 2f - 5f, 12f, 12f), c);
            UI.Pixels(new Rect(r.x + indent, y, width, name), rule.Name, 37, Color.white, TextAnchor.MiddleLeft);
            y += name;
            float height = UI.PixelHeight(rule.Text, width, size);
            UI.PixelText(new Rect(r.x + indent, y, width, height), rule.Text, size, Pixel.Pale);
            y += height;
            if (extra > 0f) { DrawSigns(new Rect(r.x + indent, y, width, extra), signs); y += extra; extra = 0f; }
            y += gap;
        }
    }

    static readonly Regex KeyParts = new Regex(@"\[(?<key>[^\]]+)\]|(?<text>[^\[\]]*[^\[\]\s][^\[\]]*)");

    /// <summary>"Hold [Space]": what's in brackets looks like a key, and the arrows have theirs on it. Shrinks if it doesn't fit. Returns how wide it came out.</summary>
    static float DrawKeys(Rect r, string keys, int size, Color? ink = null)
    {
        var parts = KeyParts.Matches(keys);
        const float space = 8f;
        float Width(Match m, int at) => m.Groups["key"].Success ? Turn(m) >= 0 ? at * 1.3f : Pixel.KeyWidth(m.Groups["key"].Value, at) : UI.MeasurePixels(m.Value.Trim(), at);
        int Turn(Match m) => System.Array.IndexOf(Compass, m.Groups["key"].Value);
        float Total(int at)
        {
            float sum = -space;
            foreach (Match m in parts) sum += Width(m, at) + space;
            return sum;
        }
        while (size > 19 && Total(size) > r.width) size--;

        float x = r.x, height = size * 1.3f;
        foreach (Match m in parts)
        {
            var box = new Rect(x, r.center.y - height / 2f, Width(m, size), height);
            if (m.Groups["key"].Success)
            {
                Pixel.Key(box, Turn(m) >= 0 ? "" : m.Groups["key"].Value, size, Color.white, Pixel.Ink);
                if (Turn(m) >= 0) Pixel.Arrow(box.center - new Vector2(0f, 2f), size * 0.5f, Turn(m), Pixel.Ink);
            }
            else UI.Pixels(new Rect(box.x, box.y, box.width + 20f, box.height), m.Value.Trim(), size, ink ?? Pixel.Mist, TextAnchor.MiddleLeft);
            x += box.width + space;
        }
        return x - space - r.x;
    }

    /// <summary>Lights up in the player's colour once they're ready. Works with their Action button, or a click if it's yours to press.</summary>
    void ReadyButton(Rect r, int p)
    {
        int me = NetSession.Watching ? 2 : LocalPlayer; // 2: neither
        bool mine = me == p, hot = false;
        if (mine && !Paused && UI.Hit(r, out hot)) // not through the pause menu
        {
            if (IsClient) NetSession.Press(Controls.Action); // the host keeps track
            else ToggleReady(p);
        }
        bool lit = hot && !ready[p];
        Pixel.Plate(r, ready[p] ? Pixel.Team[p] : lit ? Pixel.Gold : Pixel.Night, hot);
        var badge = new Rect(r.x, r.y, r.height, r.height);
        if (ready[p])
        {
            UI.Fill(badge, Color.white);
            Pixel.Check(badge.center, 56f, Pixel.Team[p]);
        }
        else Pixel.Badge(badge, (Make.Seats[p] + 1).ToString(), Pixel.Team[p], 46);

        float x = badge.xMax + 22f, width = r.xMax - x - 20f;
        UI.Blocks(new Rect(x, r.y + 12f, width, 34f), mine ? "YOU" : Make.PlayerName(p).ToUpper(), 26, lit ? Pixel.Ink : Color.white, TextAnchor.MiddleLeft);
        var line = new Rect(x, r.y + 48f, width, 38f);
        if (ready[p]) UI.Pixels(line, ready[1 - p] ? "Ready!" : $"Ready! Waiting for {(me == 1 - p ? "you" : Make.PlayerName(1 - p))}" + Dots(), 32, Color.white, TextAnchor.MiddleLeft);
        else if (mine) DrawKeys(line, Controls.OnPad ? "Press [A] when you're ready" : "Press [Space] or click when you're ready", 28, lit ? Pixel.Ink : Pixel.Mist);
        else UI.Pixels(line, "Not ready yet", 32, Pixel.Mist, TextAnchor.MiddleLeft);
    }

    // ------------------------------------------------------------------ 3, 2, 1

    void DrawCountdown(float w, float h)
    {
        if (HasIntro)
        {
            hudScenario.DrawIntro(bouts.Decider ? "DECIDING ROUND" : "ROUND " + bouts.Round);
            if (Counted - phaseTimer >= IntroDeaf && phaseTimer > hudScenario.IntroSkipsTo) DrawSkip(w, h);
            return;
        }
        if (hudScenario != null && hudScenario.OwnCountdown) { hudScenario.DrawCountdown(phaseTimer); return; }
        Pixel.Dim(w, h, 0.3f);
        Pixel.Title(new Rect(0f, h / 2f - 200f, w, 400f), Mathf.Max(1, Mathf.CeilToInt(phaseTimer)).ToString(), Popping(phaseTimer, 190));
        if (hudScenario == null) return;
        string title = bouts.Round == 1 ? hudScenario.Title.ToUpper() : bouts.Decider ? "DECIDING ROUND" : "ROUND " + bouts.Round;
        Pixel.Title(new Rect(0f, h / 2f - 280f, w, 90f), title, Pixel.Fitting(title, w - 120f, 64), Color.white, Pixel.Blue);
        if (!HardChosen) return;
        Pixel.Title(new Rect(0f, h / 2f + 160f, w, 60f), "HARD MODE", 46, Color.white, Pixel.Red);
        Pixel.Skull(new Rect(w / 2f - 64f, h / 2f + 240f, 128f, 128f), Color.white, Color.white);
    }
}
