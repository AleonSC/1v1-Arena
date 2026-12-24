using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// The window between rounds. It explains the next game (see Briefing) and stays until everyone is ready:
/// both players, or just the human against the bot. Then a 3-2-1 with a clear view of the world.
/// </summary>
public partial class GameManager
{
    /// <summary>The window ignores buttons for this long, so mashing at the end of a round doesn't skip it.</summary>
    const float OpenSeconds = 0.6f;
    const float CountdownSeconds = 3f;

    readonly bool[] ready = new bool[2];

    void OpenBriefing()
    {
        ready[0] = false;
        ready[1] = Bot.Active;
        phase = Phase.Briefing;
        phaseTimer = OpenSeconds;
    }

    void TickBriefing(bool waitingForPeer)
    {
        phaseTimer = Mathf.Max(0f, phaseTimer - Time.deltaTime);
        if (waitingForPeer) ready[1] = false; // they get to read it when they're back
        for (int p = 0; p < 2; p++)
            if (Controls.ActionPressed(p)) ToggleReady(p);
        if (!ready[0] || !ready[1]) return;

        phase = Phase.Countdown;
        phaseTimer = CountdownSeconds;
        current.CountingDown = true;
        Sfx.Play(Sound.Beep);
    }

    /// <summary>Pressing again takes it back, as long as the other player isn't ready.</summary>
    void ToggleReady(int p)
    {
        if (phase != Phase.Briefing || phaseTimer > 0f) return;
        ready[p] = !ready[p];
        Sfx.Play(ready[p] ? Sound.Pickup : Sound.Click, 0.6f);
    }

    bool MatchPoint => Mathf.Max(Scores[0], Scores[1]) == RoundsToWin - 1;

    // ------------------------------------------------------------------ the window

    static readonly Color CardColor = new Color(0.075f, 0.085f, 0.12f, 0.97f), LineColor = new Color(1f, 1f, 1f, 0.09f), KeyColor = new Color(0.27f, 0.3f, 0.39f);

    void DrawBriefing()
    {
        if (hudScenario == null) return;
        var info = hudScenario.Briefing;
        var size = UI.Fit(1640f);
        float w = size.x, h = size.y, top = 98f * h / UI.H; // below the scoreboard, which doesn't shrink

        const float pad = 40f, header = 262f, footer = 92f;
        var card = new Rect(w / 2f - 780f, 0f, 1560f, 912f);
        card.y = top + Mathf.Max(0f, (h - top - card.height) * 0.4f);
        UI.Panel(card, CardColor);
        float x = card.x + pad, inner = card.width - pad * 2f;

        // The game's picture, name and goal.
        var picture = new Rect(x, card.y + 30f, 270f, 216f);
        if (Event.current.type == EventType.Repaint) GameArt.Draw(hudScenario.GetType(), picture, Time.unscaledTime);
        UI.Corners(picture, UI.Alpha(CardColor, 1f));
        float tx = picture.xMax + 34f, tw = card.xMax - pad - tx;
        string progress = $"ROUND {round}  ·  FIRST TO {RoundsToWin}{(MatchPoint ? "  ·  MATCH POINT" : "")}";
        UI.Text(new Rect(tx, card.y + 28f, tw, 30f), progress, 21, UI.Accent, TextAnchor.MiddleLeft, true, 0);
        UI.Text(new Rect(tx, card.y + 56f, tw, 74f), hudScenario.Title.ToUpper(), 60, Color.white, TextAnchor.MiddleLeft, true, 0);
        UI.Text(new Rect(tx, card.y + 132f, tw, 66f), info.Goal, 26, Color.white, TextAnchor.UpperLeft, false, 0);
        float chip = tx;
        Chip(ref chip, card.y + 206f, info.View);
        int limit = Mathf.RoundToInt(hudScenario.TimeLimit);
        Chip(ref chip, card.y + 206f, hudScenario.Endless ? "No time limit" : $"Time limit {limit / 60}:{limit % 60:00}");
        if (!hudScenario.Endless) Chip(ref chip, card.y + 206f, "Time up: " + info.TimeUp);

        // Rules on the left, controls on the right, and the ready buttons along the bottom.
        float y = card.y + header, bodyHeight = card.height - header - footer - 40f, ruleWidth = 690f;
        UI.Fill(new Rect(x, y, inner, 2f), LineColor);
        UI.Fill(new Rect(x + ruleWidth + 30f, y + 22f, 2f, bodyHeight - 30f), LineColor);
        DrawRules(new Rect(x, y + 18f, ruleWidth, bodyHeight - 18f), info);
        float left = x + ruleWidth + 62f;
        DrawControls(new Rect(left, y + 18f, card.xMax - pad - left, bodyHeight - 18f), info);

        var bar = new Rect(x, card.yMax - footer - 24f, inner, footer);
        if (Bot.Active) ReadyButton(bar, 0);
        else
            for (int p = 0; p < 2; p++) ReadyButton(new Rect(bar.x + p * (inner + 20f) / 2f, bar.y, (inner - 20f) / 2f, bar.height), p);

        UI.Fit(1f); // back to full size
    }

    static void Chip(ref float x, float y, string text)
    {
        const int size = 20;
        float width = UI.Measure(text, size, true) + 28f;
        UI.Panel(new Rect(x, y, width, 38f), UI.Mid);
        UI.Text(new Rect(x, y, width, 38f), text, size, UI.Muted, TextAnchor.MiddleCenter, true, 0);
        x += width + 10f;
    }

    static void Heading(Rect r, string text) => UI.Text(new Rect(r.x, r.y, r.width, 30f), text, 20, UI.Accent, TextAnchor.MiddleLeft, true, 0);

    static void DrawRules(Rect r, Briefing info)
    {
        Heading(r, "HOW IT WORKS");
        const float indent = 24f, name = 28f;
        const int size = 21;
        float width = r.width - indent, text = 0f;
        foreach (var rule in info.Rules) text += name + UI.TextHeight(rule.Text, width, size, false);
        // Spread out to fill the column, but not so far that it falls apart.
        float y = r.y + 42f, gap = Mathf.Clamp((r.yMax - y - text) / Mathf.Max(1, info.Rules.Length), 4f, 20f);
        foreach (var rule in info.Rules)
        {
            UI.Circle(new Vector2(r.x + 6f, y + name / 2f), 5f, UI.Accent);
            UI.Text(new Rect(r.x + indent, y, width, name), rule.Name, 22, Color.white, TextAnchor.MiddleLeft, true, 0);
            y += name;
            float height = UI.TextHeight(rule.Text, width, size, false);
            UI.Text(new Rect(r.x + indent, y, width, height), rule.Text, size, UI.Muted, TextAnchor.UpperLeft, false, 0);
            y += height + gap;
        }
    }

    /// <summary>A row per control. Columns: one per player on this machine, then the gamepad if there is one.</summary>
    static void DrawControls(Rect r, Briefing info)
    {
        Heading(r, "CONTROLS");
        int me = LocalPlayer, pads = Controls.Pads, players = me < 0 ? 2 : 1, columns = players + (pads > 0 ? 1 : 0);
        const float actionWidth = 208f, row = 48f;
        float width = (r.width - actionWidth) / columns, y = r.y;
        for (int c = 0; c < columns; c++)
        {
            bool pad = c == players;
            string title = pad ? (me < 0 && pads == 1 ? "P2 GAMEPAD" : "GAMEPAD") : me >= 0 ? "YOU" : "PLAYER " + (c + 1);
            UI.Text(new Rect(r.x + actionWidth + c * width, y, width, 30f), title, 18, pad ? UI.Muted : Tint(me >= 0 ? me : c), TextAnchor.MiddleLeft, true, 0);
        }
        y += 42f;
        foreach (var b in info.Controls)
        {
            if (b.Only >= 0 && me >= 0 && b.Only != me) continue;
            if (b.P1 == "" && pads == 0) continue; // only on a gamepad
            UI.Text(new Rect(r.x, y, actionWidth, row), b.Action, 21, Color.white, TextAnchor.MiddleLeft, true, 0);
            for (int c = 0; c < columns; c++)
            {
                bool pad = c == players;
                if (!pad && me < 0 && b.Only >= 0 && b.Only != c) continue;
                // Alone on a machine you can use every key; Player 1's (with the mouse) are the ones to learn.
                DrawKeys(new Rect(r.x + actionWidth + c * width, y, width - 12f, row), pad ? b.Pad : me < 0 && c == 1 ? b.P2 : b.P1, 19);
            }
            y += row;
            UI.Fill(new Rect(r.x, y - 1f, r.width, 1f), LineColor);
        }
        string note = me >= 0 ? "Player 2's keys (arrows, Enter and so on) work too." : pads == 0 ? "Player 2 can also plug in a gamepad." : "";
        UI.Text(new Rect(r.x, y + 10f, r.width, 28f), note, 18, UI.Alpha(UI.Muted, 0.75f), TextAnchor.MiddleLeft, false, 0);
    }

    static readonly Regex KeyParts = new Regex(@"\[(?<key>[^\]]+)\]|(?<text>[^\[\]]*[^\[\]\s][^\[\]]*)");

    /// <summary>"Hold [Space]": what's in brackets looks like a key. Shrinks if it doesn't fit. Returns how wide it came out.</summary>
    static float DrawKeys(Rect r, string keys, int size)
    {
        var parts = KeyParts.Matches(keys);
        const float space = 6f;
        float Width(Match m, int at) => m.Groups["key"].Success ? Mathf.Max(at * 1.75f, UI.Measure(m.Groups["key"].Value, at, true) + at) : UI.Measure(m.Value.Trim(), at, false);
        float Total(int at)
        {
            float sum = -space;
            foreach (Match m in parts) sum += Width(m, at) + space;
            return sum;
        }
        while (size > 12 && Total(size) > r.width) size--;

        float x = r.x, height = size * 1.75f;
        foreach (Match m in parts)
        {
            var box = new Rect(x, r.center.y - height / 2f, Width(m, size), height);
            if (m.Groups["key"].Success)
            {
                UI.Panel(new Rect(box.x, box.y + 3f, box.width, box.height), Make.Shade(KeyColor, 0.45f));
                UI.Panel(box, KeyColor);
                UI.Text(box, m.Groups["key"].Value, size, Color.white, TextAnchor.MiddleCenter, true, 0);
            }
            else UI.Text(new Rect(box.x, box.y, box.width + 20f, box.height), m.Value.Trim(), size, UI.Muted, TextAnchor.MiddleLeft, false, 0);
            x += box.width + space;
        }
        return x - space - r.x;
    }

    /// <summary>Lights up in the player's colour once they're ready. Works with their Action button, or a click if it's yours to press.</summary>
    void ReadyButton(Rect r, int p)
    {
        int me = LocalPlayer;
        bool mine = me < 0 || me == p, hot = false;
        if (mine && UI.Hit(r, out hot))
        {
            if (IsClient) NetSession.PressAction(); // the host keeps track
            else ToggleReady(p);
        }
        var c = Make.PlayerColors[p];
        if (hot || ready[p]) UI.Panel(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), hot ? Color.white : c);
        UI.Panel(r, ready[p] ? Make.Shade(c, 0.62f) : UI.Mid);

        var badge = new Vector2(r.x + 58f, r.center.y);
        if (ready[p])
        {
            UI.Circle(badge, 26f, Color.white);
            UI.Tick(badge, 34f, Make.Shade(c, 0.62f));
        }
        else Face(badge, 26f, c, p == 0 ? 1f : -1f, false);

        float x = r.x + 108f, width = r.xMax - x - 10f;
        UI.Text(new Rect(x, r.y + 10f, width, 38f), me == p ? "YOU" : Make.PlayerName(p).ToUpper(), 27, Color.white, TextAnchor.MiddleLeft, true, 0);
        var line = new Rect(x, r.y + 46f, width, 36f);
        int pads = Controls.Pads;
        string pad = pads > 1 || (pads == 1 && (me >= 0 || p == 1)) ? " [A]" : "";
        if (ready[p]) UI.Text(line, ready[1 - p] ? "Ready!" : $"Ready! Waiting for {(me == 1 - p ? "you" : Make.PlayerName(1 - p))}" + Dots(), 21, Color.white, TextAnchor.MiddleLeft, false, 0);
        else if (mine) DrawKeys(line, $"Press [{(me < 0 && p == 1 ? "Enter" : "Space")}]{pad} or click when you're ready", 20);
        else UI.Text(line, "Not ready yet", 21, UI.Muted, TextAnchor.MiddleLeft, false, 0);
    }

    // ------------------------------------------------------------------ 3, 2, 1

    void DrawCountdown(float w, float h)
    {
        UI.Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.25f));
        int n = Mathf.Max(1, Mathf.CeilToInt(phaseTimer));
        float frac = phaseTimer - Mathf.Floor(phaseTimer), size = 200f + 60f * frac * frac;
        var centre = new Vector2(w / 2f, h / 2f);
        UI.Circle(centre, size / 2f + 8f, new Color(0, 0, 0, 0.5f));
        UI.Circle(centre, size / 2f, UI.Accent);
        UI.Text(new Rect(centre.x - 200f, centre.y - 100f, 400f, 200f), n.ToString(), Mathf.RoundToInt(size * 0.55f), Color.black, TextAnchor.MiddleCenter, true, 0);
        if (hudScenario != null) UI.Text(new Rect(0, h / 2f - 260f, w, 90f), hudScenario.Title.ToUpper(), 60, Color.white, TextAnchor.MiddleCenter, true, 3);
    }
}
