using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Den.Sim;
using UnityEngine;

/// <summary>
/// Moving the keys of a game: KEYS in its pause menu. Every game has its own, and so has every player: they're kept with the
/// rest of what this machine knows about them (see Den.Profile), so a change only counts for that player, in that game.
///
/// The keys of a game are the ones in its Briefing. Those can go anywhere on the keyboard or the mouse (see Den.Sim.Keymap), and
/// everything follows: the game itself (see Controls.Use), the picture of the controls, and the hints on the screen (see
/// Controls.Say). Gamepads, Esc, and looking round with the mouse stay as they are.
///
/// Whoever has a machine to themselves has the first player's keys, online as well. Two at one keyboard each have theirs.
/// </summary>
public partial class GameManager
{
    bool menuKeys;        // the pause menu shows the keys
    string asking;        // the one that is about to be moved, or null
    int askingSide;
    string keysNote = ""; // what came of the last one
    float deafUntil;      // the click that picked a key isn't one on whatever is under it

    // ------------------------------------------------------------------ whose keys are where

    /// <summary>What the player on a side of the screen has moved, in every game.</summary>
    /// <summary>What a player on this machine keeps as their favorite robot for Spare Parts.</summary>
    public static string FavoriteRobot(int side) => KeysOwner(side).Robot;
    public static void KeepRobot(int side, string robot) { var owner = KeysOwner(side); owner.Robot = robot; owner.SaveRobot(); }

    static Den.Profile KeysOwner(int side) => profiles[Controls.SoloMachine ? 0 : Slot(Make.Seats[side])];

    /// <summary>Where the keys of a game are now, for everybody at this machine.</summary>
    static Keymap KeysFor(Type game, Briefing info)
    {
        if (NetSession.Watching) return new Keymap();
        if (Controls.SoloMachine) return KeysOwner(0).Keys.Of(game.Name);
        return Keymap.Both(KeysOwner(0).Keys.Of(game.Name), OwnKeys(info, 0), KeysOwner(1).Keys.Of(game.Name), OwnKeys(info, 1));
    }

    /// <summary>The keys a side has in a game, and could move. One that both have is the first's.</summary>
    static List<string> OwnKeys(Briefing info, int side)
    {
        var own = new List<string>();
        foreach (var b in info.Controls)
            foreach (var (key, _) in Spelled(side == 0 ? b.P1 : b.P2))
                if (key != null && Keymap.Knows(key) && !own.Contains(key)) own.Add(key);
        if (side == 1) { var first = OwnKeys(info, 0); own.RemoveAll(first.Contains); }
        return own;
    }

    /// <summary>"Hold [Arrows]" in pieces: text, and keys by their names on the board, one at a time.</summary>
    static List<(string Key, string Text)> Spelled(string keys)
    {
        var parts = new List<(string, string)>();
        bool to = false;
        foreach (Match m in KeyParts.Matches(keys))
        {
            if (!m.Groups["key"].Success)
            {
                string text = m.Value.Trim();
                to = text == "to"; // "[1] to [0]"
                if (!to) parts.Add((null, text));
                continue;
            }
            string key = m.Groups["key"].Value;
            if (to) for (int n = 2; n <= 9; n++) parts.Add((n.ToString(), null));
            to = false;
            var several = key == "Arrows" ? ArrowKeys : key == "WASD" ? WasdKeys : key == "IJKL" ? LookKeys : null;
            if (several == null) parts.Add((KeyName(key, false), null));
            else foreach (string one in several) parts.Add((one, null));
        }
        return parts;
    }

    Scenario keysFor; // what Controls was last told about
    Phase keysIn;
    bool keysAlone, keysMoved;

    /// <summary>Called every frame, once it's clear whether the round stands still.</summary>
    void UseKeys()
    {
        bool alone = Controls.SoloMachine;
        if (keysMoved || keysFor != hudScenario || keysIn != phase || keysAlone != alone)
        {
            keysMoved = false;
            keysFor = hudScenario; keysIn = phase; keysAlone = alone;
            Controls.Use(hudScenario != null && InRound ? KeysFor(hudScenario.GetType(), hudScenario.Briefing) : null);
        }
        // Not in the window before a round, or in a menu: there Space is Space.
        Controls.Remapped = hudScenario != null && !Paused && !NetSession.Watching && (phase == Phase.Countdown || phase == Phase.Playing || phase == Phase.Interval || phase == Phase.Result);
    }

    // ------------------------------------------------------------------ moving one

    void ShowPauseKeys(bool show)
    {
        menuKeys = show;
        asking = null;
        keysNote = "";
        UI.FocusFirst();
    }

    /// <summary>Called from Update while a key is about to be moved: the next one that's pressed is where to.</summary>
    void ListenForKey()
    {
        if (Controls.PausePressed() || hudScenario == null) { asking = null; keysNote = ""; return; }
        string to = Controls.AnyPressed();
        if (to == null) return;
        deafUntil = Time.unscaledTime + 0.3f;
        if (to == "") { keysNote = "That key can't be used. Try another one"; return; }

        var info = hudScenario.Briefing;
        string game = hudScenario.GetType().Name;
        var owner = KeysOwner(askingSide);
        var keys = owner.Keys.Of(game);
        var own = OwnKeys(info, askingSide);
        if (!Controls.SoloMachine)
        {
            var both = KeysFor(hudScenario.GetType(), info);
            foreach (string theirs in OwnKeys(info, 1 - askingSide))
                if (both.Now(theirs) == to) { keysNote = $"{Make.PlayerName(1 - askingSide)} uses {Keymap.Label(to)}. Try another one"; return; }
            keys.Settle(both, own);
        }
        string other = keys.Bind(asking, to, own);
        keysNote = other == null ? "" : $"{ActionOn(info, askingSide, other)} is on {Keymap.Label(keys.Now(other))} now";
        asking = null;
        KeysChanged(owner);
        Sfx.PlayLocal(Sound.Pickup, 0.6f);
    }

    void KeysChanged(Den.Profile owner)
    {
        owner.SaveKeys();
        keysMoved = true;
    }

    static string ActionOn(Briefing info, int side, string key)
    {
        int me = LocalPlayer;
        foreach (var b in info.Controls)
            if ((me < 0 || b.Only < 0 || b.Only == me) && Spelled(side == 0 ? b.P1 : b.P2).Exists(part => part.Key == key)) return b.Action;
        return "Something else";
    }

    // ------------------------------------------------------------------ the page

    void DrawPauseKeys()
    {
        var e = Event.current;
        if ((asking != null || Time.unscaledTime < deafUntil) && (e.type == EventType.MouseDown || e.type == EventType.MouseUp)) e.Use();

        var info = hudScenario.Briefing;
        int me = LocalPlayer;
        bool shared = me < 0;
        var map = KeysFor(hudScenario.GetType(), info);
        List<string> first = OwnKeys(info, 0), second = shared ? OwnKeys(info, 1) : null;
        var rows = new List<Briefing.Binding>();
        foreach (var b in info.Controls)
        {
            bool Has(string keys) => Spelled(keys).Exists(part => part.Key != null && Keymap.Knows(part.Key));
            if ((shared || b.Only < 0 || b.Only == me) && (Has(b.P1) || shared && Has(b.P2))) rows.Add(b);
        }

        float wide = shared ? 1400f : 1000f;
        var size = UI.Fit(wide + 60f);
        float row = Mathf.Min(56f, 590f / Mathf.Max(1, rows.Count)), top = shared ? 100f : 58f;
        var r = Card(size.x, size.y, wide, 160f + top + rows.Count * row + 160f, "KEYS");
        UI.Pixels(new Rect(r.x, r.y - 22f, r.width, 34f), $"Only for {hudScenario.Title}{(shared ? ", for each of you" : "")}. Click a key to move it", 30, Pixel.Mist);

        float names = shared ? r.width * 0.31f : r.width * 0.42f, column = (r.width - names) / (shared ? 2f : 1f);
        for (int p = 0; p < 2 && shared; p++)
        {
            float x = r.x + names + p * column;
            Pixel.Badge(new Rect(x, r.y + 46f, 28f, 28f), (Make.Seats[p] + 1).ToString(), Pixel.Team[p], 15);
            UI.Pixels(new Rect(x + 38f, r.y + 42f, column - 38f, 36f), Make.PlayerName(p).ToUpper(), 30, Tint(p), TextAnchor.MiddleLeft);
        }

        float y = r.y + top;
        for (int i = 0; i < rows.Count; i++, y += row)
        {
            var b = rows[i];
            if (i % 2 == 0) UI.Fill(new Rect(r.x - 14f, y, r.width + 28f, row), UI.Alpha(Pixel.Ink, 0.4f));
            int text = Mathf.Min(34, Mathf.FloorToInt(row * 0.62f));
            float whole = UI.MeasurePixels(b.Action, text);
            if (whole > names - 16f) text = Mathf.FloorToInt(text * (names - 16f) / whole);
            UI.Pixels(new Rect(r.x, y, names, row), b.Action, text, Color.white, TextAnchor.MiddleLeft);
            for (int side = 0; side < (shared ? 2 : 1); side++)
            {
                var box = new Rect(r.x + names + side * column, y, column - 16f, row);
                if (KeyButtons(box, side == 0 ? b.P1 : b.P2, side, map, side == 0 ? first : second) is string key)
                {
                    asking = key;
                    askingSide = side;
                    keysNote = "";
                }
            }
        }

        var line = new Rect(r.x, y + 10f, r.width, 40f);
        if (asking != null) UI.Pixels(line, keysNote != "" ? keysNote : $"Press a key for {ActionOn(info, askingSide, asking)}. Esc: never mind", 32, keysNote != "" ? Pixel.Rose : Pixel.Gold);
        else UI.Pixels(line, keysNote, 32, Pixel.Gold);

        var bar = new Rect(r.x, r.yMax - 60f, r.width, 60f);
        int count = shared ? 3 : 2;
        for (int side = 0; side < count - 1; side++)
            if (Pixel.Button(Split(bar, side, count), shared ? "RESET " + Make.PlayerName(side).ToUpper() : "RESET ALL", 42) && asking == null)
            {
                var owner = KeysOwner(side);
                owner.Keys.Of(hudScenario.GetType().Name).Reset(side == 0 ? first : second);
                KeysChanged(owner);
                keysNote = "Back to how they were";
            }
        bool back = Pixel.Button(Split(bar, count - 1, count), "BACK", 42);
        UI.Fit(1f); // back to full size
        if (back) ShowPauseKeys(false);
    }

    /// <summary>The keys of an action, each a button. Gold: it's been moved. Returns the one that was clicked, by the name the game has for it.</summary>
    string KeyButtons(Rect r, string keys, int side, Keymap map, List<string> own)
    {
        const float space = 8f;
        var parts = Spelled(keys);
        string Now(string key) => Keymap.Knows(key) ? map.Now(key) ?? "-" : key;
        float Width((string Key, string Text) part, int at) => part.Key != null ? Pixel.KeyWidth(Now(part.Key), at) : UI.MeasurePixels(part.Text, at);
        float Total(int at)
        {
            float sum = -space;
            foreach (var part in parts) sum += Width(part, at) + space;
            return sum;
        }
        int size = Mathf.Min(32, Mathf.FloorToInt(r.height * 0.58f));
        while (size > 15 && Total(size) > r.width) size--;

        string clicked = null;
        float x = r.x, height = size * 1.35f;
        foreach (var part in parts)
        {
            var box = new Rect(x, r.center.y - height / 2f, Width(part, size), height);
            x += box.width + space;
            if (part.Key == null) { UI.Pixels(box, part.Text, size, Pixel.Mist); continue; }
            if (!own.Contains(part.Key)) { Pixel.Key(box, Now(part.Key), size, Pixel.Night, Pixel.Mist); continue; } // the mouse itself, or the other player's
            bool mine = asking == part.Key && askingSide == side;
            if (UI.Hit(box, out bool hot) && asking == null) clicked = part.Key;
            Pixel.Key(box, mine ? Pixel.Tick(0.6f) ? "?" : "" : Now(part.Key), size, mine ? Pixel.Red : map.Now(part.Key) != part.Key ? Pixel.Gold : Color.white, mine ? Color.white : Pixel.Ink);
            if (hot && asking == null) Pixel.Ring(box, 2f, 4f, Pixel.Rust);
        }
        return clicked;
    }
}
