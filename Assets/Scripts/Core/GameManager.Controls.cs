using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The controls in the window between rounds and in the pause menu: a picture of the keyboard, the mouse and a gamepad, and
/// under it what everything does. What a key does gives it its colour, which is the same on every device and in the list.
/// It is all worked out from Briefing.Controls, so a game only has to name its keys there.
/// </summary>
public partial class GameManager
{
    /// <summary>One for every action, in the order of the list. Dark lettering has to stay readable on them, and none is a player's red or blue.</summary>
    static readonly Color[] ActionColors =
    {
        new Color(1f, 0.79f, 0.27f), new Color(0.4f, 0.87f, 0.55f), new Color(0.76f, 0.63f, 1f), new Color(1f, 0.6f, 0.3f), new Color(0.38f, 0.87f, 0.9f),
        new Color(1f, 0.62f, 0.83f), new Color(0.8f, 0.93f, 0.4f), new Color(0.94f, 0.92f, 0.87f), new Color(0.82f, 0.66f, 0.48f), new Color(0.62f, 0.72f, 0.72f),
    };
    static readonly Color RestColor = new Color(0.17f, 0.19f, 0.26f), DeviceColor = new Color(0.115f, 0.13f, 0.18f), RestInk = new Color(0.72f, 0.75f, 0.82f, 0.42f);

    /// <summary>
    /// The keys on the board, a row at a time: name, what's printed on it if that's something else, and width in keys.
    /// The first row is only drawn for games that use the numbers.
    /// </summary>
    static readonly (string Name, string Print, float Width)[][] Board =
    {
        new[] { ("`", "", 1f), ("1", "", 1f), ("2", "", 1f), ("3", "", 1f), ("4", "", 1f), ("5", "", 1f), ("6", "", 1f), ("7", "", 1f), ("8", "", 1f), ("9", "", 1f), ("0", "", 1f), ("-", "", 1f), ("=", "", 1f), ("Backspace", "Back", 2f) },
        new[] { ("Tab", "", 1.5f), ("Q", "", 1f), ("W", "", 1f), ("E", "", 1f), ("R", "", 1f), ("T", "", 1f), ("Y", "", 1f), ("U", "", 1f), ("I", "", 1f), ("O", "", 1f), ("P", "", 1f), ("[", "", 1f), ("]", "", 1f), ("\\", "", 1.5f) },
        new[] { ("Caps", "", 1.75f), ("A", "", 1f), ("S", "", 1f), ("D", "", 1f), ("F", "", 1f), ("G", "", 1f), ("H", "", 1f), ("J", "", 1f), ("K", "", 1f), ("L", "", 1f), (";", "", 1f), ("'", "", 1f), ("Enter", "", 2.25f) },
        new[] { ("Left Shift", "Shift", 2.25f), ("Z", "", 1f), ("X", "", 1f), ("C", "", 1f), ("V", "", 1f), ("B", "", 1f), ("N", "", 1f), ("M", "", 1f), (",", "", 1f), (".", "", 1f), ("/", "", 1f), ("Right Shift", "Shift", 2.75f) },
        new[] { ("Left Ctrl", "Ctrl", 1.5f), ("Win", " ", 1.25f), ("Left Alt", "Alt", 1.25f), ("Space", "", 6.25f), ("Right Alt", "Alt", 1.25f), ("Menu", " ", 1.25f), ("Right Ctrl", "Ctrl", 2.25f) },
    };
    const float BoardWidth = 15f, ArrowsLeft = 15.3f, ArrowsRight = 18.3f, MouseWidth = 2.7f; // in keys

    /// <summary>The colour of every key that does something, by its name on the board. A gamepad's start with "pad ".</summary>
    static readonly Dictionary<string, Color> lit = new Dictionary<string, Color>();
    /// <summary>Whose key it is, with two players at one keyboard: 0, 1, or 2 for both.</summary>
    static readonly Dictionary<string, int> owners = new Dictionary<string, int>();
    static readonly List<Briefing.Binding> shown = new List<Briefing.Binding>();

    /// <summary>What a key in a Briefing is called on the board.</summary>
    static string KeyName(string key, bool pad)
    {
        if (pad) return "pad " + (key == "Stick" ? "Left stick" : key);
        switch (key)
        {
            case "Comma": return ",";
            case "Period": return ".";
            case "Slash": return "/";
            case "Semicolon": return ";";
            case "Quote": return "'";
            case "Shift": return "Left Shift";
            case "Ctrl": return "Left Ctrl";
            case "Left click": return "Click";
            case "Right-click": return "Right click";
            // Several at once, which go by their first.
            case "WASD": return "W";
            case "IJKL": return "I";
            case "Arrows": return "Up";
            default: return key;
        }
    }

    /// <summary>Lights the keys in "Hold [Space]" that no action has yet. True if there were any.</summary>
    static bool Light(string keys, bool pad, int owner, Color c)
    {
        bool any = false;
        void One(string name)
        {
            if (!pad) owners[name] = owners.TryGetValue(name, out int had) && had != owner ? 2 : owner;
            if (lit.ContainsKey(name)) return;
            lit[name] = c;
            any = true;
        }
        string last = "", between = "";
        foreach (System.Text.RegularExpressions.Match m in KeyParts.Matches(keys))
        {
            if (!m.Groups["key"].Success) { between = m.Value.Trim(); continue; }
            string key = m.Groups["key"].Value;
            if (key == "Arrows" && !pad) foreach (string arrow in new[] { "Up", "Down", "Left", "Right" }) One(arrow);
            else One(KeyName(key, pad));
            if (between == "to" && last == "1" && key == "0") for (int n = 2; n <= 9; n++) One(n.ToString()); // "[1] to [0]"
            last = key;
            between = "";
        }
        return any;
    }

    static Color? KeyTint(string key) => lit.TryGetValue(KeyName(key, false), out var c) ? c : (Color?)null;
    static Color? PadTint(string key) => lit.TryGetValue(KeyName(key, true), out var c) ? c : (Color?)null;

    static void DrawControls(Rect r, Briefing info)
    {
        if (Event.current.type != EventType.Repaint) return; // there's nothing to click
        int me = LocalPlayer, pads = Controls.Pads;
        bool shared = me < 0; // two players at this keyboard
        // A single gamepad is Player 2's. Without one, that's who could use one.
        bool PadFor(Briefing.Binding b) => b.Only < 0 || (shared ? pads > 1 || b.Only == 1 : b.Only == me);
        bool KeysFor(Briefing.Binding b, int p) => b.Only < 0 || b.Only == (shared ? p : me);

        lit.Clear();
        owners.Clear();
        shown.Clear();
        int colors = 0;
        foreach (var b in info.Controls)
        {
            var c = ActionColors[colors % ActionColors.Length];
            bool any = false;
            // Alone on a machine you can use every key; Player 1's (with the mouse) are the ones to learn.
            if (KeysFor(b, 0)) any |= Light(b.P1, false, 0, c);
            if (shared && KeysFor(b, 1)) any |= Light(b.P2, false, 1, c);
            if (PadFor(b)) any |= Light(b.Pad, true, 0, c);
            if (any) colors++;
            if (shared || b.Only < 0 || b.Only == me) shown.Add(b);
        }

        Heading(r, "CONTROLS", UI.Accent);
        string note = NetSession.Watching ? "" : !shared ? "Player 2's keys (arrows, Enter and so on) work too" : pads == 0 ? "Player 2 can also plug in a gamepad" : "";
        UI.Text(new Rect(r.x, r.y, r.width, 30f), note, 17, UI.Alpha(UI.Muted, 0.75f), TextAnchor.MiddleRight, false, 0);
        float y = DrawKeyboard(new Rect(r.x, r.y + 38f, r.width, 164f), shared) + 14f;

        const float padWidth = 244f;
        string padTitle = shared && pads < 2 ? "P2 GAMEPAD" : "GAMEPAD";
        DrawPad(new Rect(r.xMax - padWidth, y, padWidth, r.yMax - y), pads > 0);

        // The list: a column of keys for each player, or one for the keys and one for the gamepad.
        const float header = 24f;
        float width = r.width - padWidth - 20f, action = width * 0.4f, column = (width - action) / 2f;
        bool second = !shared || pads > 0; // the second column is the gamepad's
        for (int c = 0; c < 2; c++)
        {
            string title = c == 1 && second ? padTitle : !shared ? NetSession.Watching ? "KEYS" : "YOU" : "PLAYER " + (c + 1);
            UI.Text(new Rect(r.x + action + c * column, y, column, header), title, 16, c == 1 && (!shared || pads > 1) ? UI.Muted : Tint(shared ? c : me), TextAnchor.MiddleLeft, true, 0);
        }
        y += header + 2f;
        float row = Mathf.Clamp((r.yMax - y) / Mathf.Max(1, shown.Count), 22f, 38f);
        int size = Mathf.Min(16, Mathf.FloorToInt((row - 4f) / 1.75f));
        foreach (var b in shown)
        {
            var name = new Rect(r.x, y, action - 10f, row);
            int big = 18;
            while (big > 12 && UI.TextHeight(b.Action, name.width, big, true) > row) big--;
            UI.Text(name, b.Action, big, Color.white, TextAnchor.MiddleLeft, true, 0);
            for (int c = 0; c < 2; c++)
            {
                bool pad = c == 1 && second;
                if (pad ? !PadFor(b) : !KeysFor(b, c)) continue;
                string keys = pad ? b.Pad : c == 1 ? b.P2 : b.P1;
                keys = keys.Replace("[W] [A] [S] [D]", "[WASD]").Replace("[I] [J] [K] [L]", "[IJKL]");
                DrawKeys(new Rect(r.x + action + c * column, y, column - 10f, row), keys, size, false, pad ? PadTint : (System.Func<string, Color?>)KeyTint);
            }
            y += row;
            UI.Fill(new Rect(r.x, y - 1f, width, 1f), LineColor);
        }
    }

    // ------------------------------------------------------------------ keyboard and mouse

    /// <summary>As big as fits, in the middle of a rect. Returns where it ends.</summary>
    static float DrawKeyboard(Rect r, bool shared)
    {
        const float edge = 7f; // of the case, around the keys
        bool numbers = lit.ContainsKey("1"), mouse = lit.ContainsKey("Mouse") || lit.ContainsKey("Click") || lit.ContainsKey("Right click") || lit.ContainsKey("Wheel");
        int first = numbers ? 0 : 1, rows = Board.Length - first;
        float across = ArrowsRight + (mouse ? MouseWidth + 0.4f : 0f);
        float u = Mathf.Min((r.width - edge * 2f) / across, (r.height - edge * 2f) / rows);
        float x = r.center.x - (across * u) / 2f, y = r.y + edge, bottom = y + rows * u;
        UI.Panel(new Rect(x - edge, r.y, ArrowsRight * u + edge * 2f - 2f, rows * u + edge * 2f - 2f), DeviceColor);
        for (int i = first; i < Board.Length; i++)
        {
            float at = 0f;
            foreach (var (name, print, width) in Board[i])
            {
                DrawKey(new Rect(x + at * u, y + (i - first) * u, width * u, u), name, print == "" ? name : print, shared);
                at += width;
            }
        }
        float ax = x + ArrowsLeft * u;
        DrawKey(new Rect(ax + u, bottom - u * 2f, u, u), "Up", "", shared);
        DrawKey(new Rect(ax, bottom - u, u, u), "Left", "", shared);
        DrawKey(new Rect(ax + u, bottom - u, u, u), "Down", "", shared);
        DrawKey(new Rect(ax + u * 2f, bottom - u, u, u), "Right", "", shared);
        float end = bottom + edge - 2f;
        if (mouse)
        {
            float high = Mathf.Min(end - r.y, MouseWidth * u * 1.55f);
            DrawMouse(new Rect(x + (across - MouseWidth) * u, end - high, MouseWidth * u, high));
        }
        return end;
    }

    /// <summary>One key. With two players at the keyboard, its edge shows whose it is.</summary>
    static void DrawKey(Rect cell, string name, string print, bool shared)
    {
        bool on = lit.TryGetValue(name, out var c);
        float lip = on ? 4f : 2f;
        var key = new Rect(cell.x, cell.y, cell.width - 3f, cell.height - 3f);
        var edge = !on ? Make.Shade(RestColor, 0.6f) : shared && owners[name] < 2 ? Tint(owners[name]) : Make.Shade(c, 0.5f);
        UI.Panel(key, edge);
        key.height -= lip;
        UI.Panel(key, on ? c : RestColor);
        var ink = on ? UI.Ink : RestInk;
        int turn = System.Array.IndexOf(Compass, name);
        if (turn >= 0) Arrow(key.center, cell.height * 0.3f, turn, ink);
        else UI.Text(key, print, Mathf.RoundToInt(cell.height * (print.Length > 1 ? 0.37f : 0.47f)), ink, TextAnchor.MiddleCenter, true, 0);
    }

    /// <summary>Clockwise from the top.</summary>
    static readonly string[] Compass = { "Up", "Right", "Down", "Left" };

    /// <summary>turn: in quarters, clockwise from pointing up.</summary>
    static void Arrow(Vector2 centre, float size, int turn, Color c)
    {
        var was = GUI.matrix;
        GUI.matrix = was * Matrix4x4.TRS(centre, Quaternion.Euler(0f, 0f, turn * 90f), Vector3.one) * Matrix4x4.Translate(-centre);
        UI.Triangle(new Rect(centre.x - size / 2f, centre.y - size * 0.42f, size, size * 0.84f), c);
        GUI.matrix = was;
    }

    /// <summary>Arrows out from the middle: this is something you move.</summary>
    static void Arrows(Vector2 centre, float reach, float size, Color c)
    {
        for (int k = 0; k < 4; k++) Arrow(centre + new Vector2(k == 1 ? reach : k == 3 ? -reach : 0f, k == 0 ? -reach : k == 2 ? reach : 0f), size, k, c);
    }

    static void DrawMouse(Rect r)
    {
        Color Of(string name) => lit.TryGetValue(name, out var c) ? c : RestColor;
        const float gap = 3f, rim = 4f;
        float split = r.height * 0.42f, half = r.width / 2f;
        Pill(r, new Rect(0f, 0f, r.width, r.height), DeviceColor);
        // Its two buttons and its back are one shape, cut in three.
        var inside = new Rect(r.x + rim, r.y + rim, r.width - rim * 2f, r.height - rim * 2f);
        Pill(inside, new Rect(0f, 0f, half - rim - gap / 2f, split - rim), Of("Click"));
        Pill(inside, new Rect(half - rim + gap / 2f, 0f, half - rim, split - rim), Of("Right click"));
        Pill(inside, new Rect(0f, split - rim + gap, inside.width, inside.height), Of("Mouse"));
        var wheel = new Rect(r.center.x - 6f, r.y + split * 0.32f, 12f, split * 0.5f);
        UI.Panel(new Rect(wheel.x - 3f, wheel.y - 3f, wheel.width + 6f, wheel.height + 6f), DeviceColor);
        UI.Panel(wheel, lit.ContainsKey("Wheel") ? Of("Wheel") : KeyColor);
        if (lit.ContainsKey("Mouse")) Arrows(new Vector2(r.center.x, r.y + split + (r.height - split) * 0.46f), r.width * 0.2f, r.width * 0.14f, UI.Ink);
    }

    /// <summary>The part of an upright pill that shows through a window, given from the pill's corner.</summary>
    static void Pill(Rect r, Rect window, Color c)
    {
        GUI.BeginClip(new Rect(r.x + window.x, r.y + window.y, window.width, window.height));
        float radius = r.width / 2f;
        var middle = new Vector2(radius - window.x, radius - window.y);
        UI.Circle(middle, radius, c);
        UI.Circle(middle + new Vector2(0f, r.height - r.width), radius, c);
        UI.Fill(new Rect(-window.x, middle.y, r.width, r.height - r.width), c);
        GUI.EndClip();
    }

    // ------------------------------------------------------------------ gamepad

    static void DrawPad(Rect r, bool pluggedIn)
    {
        const float title = 24f, triggers = 0.23f; // how far those stick out, for a width of 1
        if (!pluggedIn) UI.Text(new Rect(r.x, r.y, r.width, title), "NOT PLUGGED IN", 16, UI.Alpha(UI.Muted, 0.75f), TextAnchor.MiddleCenter, true, 0);
        r.yMin += title;
        const float tall = UI.PadHeight + triggers;
        float wide = Mathf.Min(r.width, r.height / tall), s = wide / 100f;
        var body = new Rect(r.center.x - wide / 2f, r.center.y - wide * tall / 2f + wide * triggers, wide, wide * UI.PadHeight);
        Vector2 At(float x, float y) => new Vector2(body.x + x * s, body.y + y * s); // in hundredths of its width, from the top left

        // Behind it, the triggers over the bumpers.
        for (int side = 0; side < 2; side++)
        {
            string hand = side == 0 ? "L" : "R";
            float x = side == 0 ? 13f : 63f;
            Shoulder(new Rect(At(x + 2.5f, -22f), new Vector2(19f, 11f) * s), hand + "T");
            Shoulder(new Rect(At(x, -9.8f), new Vector2(24f, 16f) * s), hand + "B");
        }
        UI.PadBody(body, Make.Shade(KeyColor, 0.72f));

        Stick(At(23.5f, 19f), 8.6f * s, "Left stick");
        Stick(At(62.5f, 34f), 8.6f * s, "Right stick");
        Vector2 cross = At(37.5f, 34f), face = At(76.5f, 19f);
        float arm = 6.8f * s, thick = 4.6f * s;
        UI.Panel(new Rect(cross.x - arm, cross.y - thick / 2f, arm * 2f, thick), DeviceColor);
        UI.Panel(new Rect(cross.x - thick / 2f, cross.y - arm, thick, arm * 2f), DeviceColor);
        UI.Circle(At(43f, 18f), 1.9f * s, DeviceColor);
        UI.Circle(At(57f, 18f), 1.9f * s, DeviceColor);
        for (int k = 0; k < 4; k++)
        {
            string name = k == 0 ? "Y" : k == 1 ? "B" : k == 2 ? "A" : "X";
            var at = face + new Vector2(k == 1 ? 1f : k == 3 ? -1f : 0f, k == 0 ? -1f : k == 2 ? 1f : 0f) * 8.3f * s;
            bool on = lit.TryGetValue("pad " + name, out var c);
            UI.Circle(at, 5.2f * s, on ? c : DeviceColor);
            UI.Text(new Rect(at.x - 20f, at.y - 20f, 40f, 40f), name, Mathf.RoundToInt(6.2f * s), on ? UI.Ink : RestInk, TextAnchor.MiddleCenter, true, 0);
        }

        void Shoulder(Rect at, string name)
        {
            bool on = lit.TryGetValue("pad " + name, out var c);
            UI.Panel(at, on ? c : RestColor);
            UI.Text(new Rect(at.x, at.y, at.width, 10.5f * s), name, Mathf.RoundToInt(6f * s), on ? UI.Ink : RestInk, TextAnchor.MiddleCenter, true, 0);
        }
        void Stick(Vector2 at, float radius, string name)
        {
            bool on = lit.TryGetValue("pad " + name, out var c);
            UI.Circle(at, radius, DeviceColor);
            UI.Circle(at, radius * 0.82f, on ? c : RestColor);
            if (on) Arrows(at, radius * 0.5f, radius * 0.36f, UI.Ink);
        }
    }
}
