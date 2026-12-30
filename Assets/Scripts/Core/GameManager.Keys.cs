using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Den.Sim;
using UnityEngine;

/// <summary>
/// Moving the keys of a game: KEYS in its pause menu. Every game has its own, and so has every player: theirs are kept with the
/// rest of what this machine knows about them (see Den.Profile), so a change only counts for that player, in that game.
///
/// The keys of a game are the ones in its Briefing. Those can go anywhere on the keyboard or the mouse (see Den.Sim.Keymap), and
/// everything follows: the game itself (see Controls.Use), the picture of the controls, and the hints on the screen (see
/// Controls.Say). Gamepads, Esc, and looking round with the mouse stay as they are.
/// </summary>
public partial class GameManager
{
    bool menuKeys;        // the pause menu shows the keys
    string asking;        // the one that is about to be moved, or null
    string keysNote = ""; // what came of the last one
    float deafUntil;      // the click that picked a key isn't one on whatever is under it

    // ------------------------------------------------------------------ whose keys are where

    /// <summary>What whoever plays at this machine keeps as their favorite robot for Spare Parts.</summary>
    public static string FavoriteRobot { get => profile.Robot; set { profile.Robot = value; profile.SaveRobot(); } }

    /// <summary>What whoever plays at this machine last took with them in Last Two Standing. 0: nothing yet.</summary>
    public static int FavoriteKit { get => profile.Kit; set { if (profile.Kit == value) return; profile.Kit = value; profile.SaveKit(); } }

    /// <summary>The robe whoever plays at this machine last wore in Dress Code.</summary>
    public static int FavoriteRobe { get => profile.Robe; set { if (profile.Robe == value) return; profile.Robe = value; profile.SaveRobe(); } }

    /// <summary>Where the keys of a game are now, for whoever plays at this machine.</summary>
    static Keymap KeysFor(Type game) => NetSession.Watching ? new Keymap() : profile.Keys.Of(game.Name);

    /// <summary>The keys you have in a game, and could move.</summary>
    static List<string> OwnKeys(Briefing info)
    {
        var own = new List<string>();
        foreach (var b in info.Controls)
            foreach (var (key, _) in Spelled(b.Keys))
                if (key != null && Keymap.Knows(key) && !own.Contains(key)) own.Add(key);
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
            var several = key == "Arrows" ? ArrowKeys : key == "WASD" ? WasdKeys : null;
            if (several == null) parts.Add((KeyName(key, false), null));
            else foreach (string one in several) parts.Add((one, null));
        }
        return parts;
    }

    Scenario keysFor; // what Controls was last told about
    Phase keysIn;
    bool keysMoved;

    /// <summary>Called every frame, once it's clear whether the round stands still.</summary>
    void UseKeys()
    {
        if (keysMoved || keysFor != hudScenario || keysIn != phase)
        {
            keysMoved = false;
            keysFor = hudScenario; keysIn = phase;
            Controls.Use(hudScenario != null && InRound ? KeysFor(hudScenario.GetType()) : null);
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
        var keys = profile.Keys.Of(hudScenario.GetType().Name);
        string other = keys.Bind(asking, to, OwnKeys(info));
        keysNote = other == null ? "" : $"{ActionOn(info, other)} is on {Keymap.Label(keys.Now(other))} now";
        asking = null;
        KeysChanged();
        Sfx.PlayLocal(Sound.Pickup, 0.6f);
    }

    void KeysChanged()
    {
        profile.SaveKeys();
        keysMoved = true;
    }

    static string ActionOn(Briefing info, string key)
    {
        int me = LocalPlayer;
        foreach (var b in info.Controls)
            if ((b.Only < 0 || b.Only == me) && Spelled(b.Keys).Exists(part => part.Key == key)) return b.Action;
        return "Something else";
    }

    // ------------------------------------------------------------------ the page

    void DrawPauseKeys()
    {
        var e = Event.current;
        if ((asking != null || Time.unscaledTime < deafUntil) && (e.type == EventType.MouseDown || e.type == EventType.MouseUp)) e.Use();

        var info = hudScenario.Briefing;
        int me = LocalPlayer;
        var map = KeysFor(hudScenario.GetType());
        var own = OwnKeys(info);
        var rows = new List<Briefing.Binding>();
        foreach (var b in info.Controls)
            if ((b.Only < 0 || b.Only == me) && Spelled(b.Keys).Exists(part => part.Key != null && Keymap.Knows(part.Key))) rows.Add(b);

        const float wide = 1000f, top = 58f;
        var size = UI.Fit(wide + 60f);
        float row = Mathf.Min(56f, 590f / Mathf.Max(1, rows.Count));
        var r = Card(size.x, size.y, wide, 160f + top + rows.Count * row + 160f, "KEYS");
        UI.Pixels(new Rect(r.x, r.y - 22f, r.width, 34f), $"Only for {hudScenario.Title}. Click a key to move it", 30, Pixel.Mist);

        float names = r.width * 0.42f, column = r.width - names;
        float y = r.y + top;
        for (int i = 0; i < rows.Count; i++, y += row)
        {
            var b = rows[i];
            if (i % 2 == 0) UI.Fill(new Rect(r.x - 14f, y, r.width + 28f, row), UI.Alpha(Pixel.Ink, 0.4f));
            int text = Mathf.Min(34, Mathf.FloorToInt(row * 0.62f));
            float whole = UI.MeasurePixels(b.Action, text);
            if (whole > names - 16f) text = Mathf.FloorToInt(text * (names - 16f) / whole);
            UI.Pixels(new Rect(r.x, y, names, row), b.Action, text, Color.white, TextAnchor.MiddleLeft);
            var box = new Rect(r.x + names, y, column - 16f, row);
            if (KeyButtons(box, b.Keys, map, own) is string key)
            {
                asking = key;
                keysNote = "";
            }
        }

        var line = new Rect(r.x, y + 10f, r.width, 40f);
        if (asking != null) UI.Pixels(line, keysNote != "" ? keysNote : $"Press a key for {ActionOn(info, asking)}. Esc: never mind", 32, keysNote != "" ? Pixel.Rose : Pixel.Gold);
        else UI.Pixels(line, keysNote, 32, Pixel.Gold);

        var bar = new Rect(r.x, r.yMax - 60f, r.width, 60f);
        if (Pixel.Button(Split(bar, 0, 2), "RESET ALL", 42) && asking == null)
        {
            map.Reset(own);
            KeysChanged();
            keysNote = "Back to how they were";
        }
        bool back = Pixel.Button(Split(bar, 1, 2), "BACK", 42);
        UI.Fit(1f); // back to full size
        if (back) ShowPauseKeys(false);
    }

    /// <summary>The keys of an action, each a button. Gold: it's been moved. Returns the one that was clicked, by the name the game has for it.</summary>
    string KeyButtons(Rect r, string keys, Keymap map, List<string> own)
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
            if (!own.Contains(part.Key)) { Pixel.Key(box, Now(part.Key), size, Pixel.Night, Pixel.Mist); continue; } // the mouse itself
            bool mine = asking == part.Key;
            if (UI.Hit(box, out bool hot) && asking == null) clicked = part.Key;
            Pixel.Key(box, mine ? Pixel.Tick(0.6f) ? "?" : "" : Now(part.Key), size, mine ? Pixel.Red : map.Now(part.Key) != part.Key ? Pixel.Gold : Color.white, mine ? Color.white : Pixel.Ink);
            if (hot && asking == null) Pixel.Ring(box, 2f, 4f, Pixel.Rust);
        }
        return clicked;
    }
}
