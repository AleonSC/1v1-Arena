using System.Collections.Generic;
using System.Text.RegularExpressions;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The controls in the window between rounds and in the pause menu: a picture of the keyboard and the mouse, or of a gamepad, each
/// on a tab of its own. It turns to whatever the player presses, and they can pick one themselves. There are
/// lines from the keys to labels around it that say what they do. It is all worked out from Briefing.Controls, so a game only
/// has to name its keys there. Keys that were moved show where they are now (see GameManager.Keys.cs). An action has the same
/// colour everywhere.
/// </summary>
public partial class GameManager
{
    /// <summary>One for every action, in the order they come up. Dark lettering has to stay readable on them, and none is a player's red or blue.</summary>
    static readonly Color[] ActionColors =
    {
        new Color(1f, 0.79f, 0.27f), new Color(0.4f, 0.87f, 0.55f), new Color(0.76f, 0.63f, 1f), new Color(1f, 0.6f, 0.3f), new Color(0.38f, 0.87f, 0.9f),
        new Color(1f, 0.62f, 0.83f), new Color(0.8f, 0.93f, 0.4f), new Color(0.94f, 0.92f, 0.87f), new Color(0.82f, 0.66f, 0.48f), new Color(0.62f, 0.72f, 0.72f),
        new Color(0.28f, 0.68f, 0.6f), new Color(0.74f, 0.7f, 0.36f),
    };
    static readonly Color RestColor = new Color(0.22f, 0.19f, 0.45f), DeviceColor = Pixel.Night, RestInk = new Color(0.72f, 0.65f, 0.9f, 0.6f), PadColor = new Color(0.33f, 0.3f, 0.6f);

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
    const float BoardWidth = 15f, ArrowsLeft = 15.3f, ArrowsRight = 18.3f, MouseLeft = 18.8f, MouseWidth = 2.7f; // in keys
    const float SmallestKey = 26f, CaseEdge = 7f; // the case, around the keys

    /// <summary>The colour of every key that does something, by its name on the board. A gamepad's start with "pad ".</summary>
    static readonly Dictionary<string, Color> lit = new Dictionary<string, Color>();
    static readonly Dictionary<string, Color> actionColors = new Dictionary<string, Color>();
    static readonly List<Callout> onBoard = new List<Callout>(), onPad = new List<Callout>();

    // ------------------------------------------------------------------ from the briefing to labels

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
            case "Arrows": return "Up";
            default: return key;
        }
    }

    static readonly string[] WasdKeys = { "W", "A", "S", "D" }, ArrowKeys = { "Up", "Left", "Down", "Right" };
    static readonly Regex NameParts = new Regex(@"\s*[,/·]\s*");

    /// <summary>
    /// Turns "Hold [Q]" into a label for Q. Keys next to each other share one, unless the action has as many names as there are
    /// keys: "Barrier, Freeze" with "[Q] [E]" makes two. So do keys with "or" between them. last: where text without a key goes,
    /// like "Let go".
    /// </summary>
    static void AddCallouts(string action, string keys, bool pad, ref Callout last)
    {
        var names = new List<string>();
        string before = "", after = "", between = "";
        bool or = false, plus = false, range = false;
        foreach (Match m in KeyParts.Matches(keys))
        {
            if (m.Groups["key"].Success)
            {
                string key = m.Groups["key"].Value;
                if (names.Count > 0) { or |= between == "or"; plus |= between == "+"; range |= between == "to"; }
                if (key == "Arrows" && !pad) names.AddRange(ArrowKeys);
                else names.Add(KeyName(key, pad));
                after = between = "";
            }
            else if (names.Count == 0) before = m.Value.Trim().ToLower();
            else after = between = m.Value.Trim().ToLower();
        }
        if (names.Count == 0)
        {
            if (last != null && before != "") last.Lines.Add((before, action, ""));
            return;
        }
        if (plus)
        {
            // Two at once: it goes with the second one.
            if (!pad) for (int i = 0; i < names.Count; i++) names[i] = layout.Now(names[i]) ?? names[i];
            string with = names[0].StartsWith("pad ") ? names[0].Substring(4) : names[0].Replace("Right ", "").Replace("Left ", "");
            last = Label(names.GetRange(names.Count - 1, 1), pad, with + " +", action, "");
            return;
        }
        if (range) for (int n = 2; n <= 9; n++) names.Insert(names.Count - 1, n.ToString()); // "[1] to [0]"
        bool cluster = range || !pad && names.Count == 4 && (Same(names, WasdKeys) || Same(names, ArrowKeys));
        var each = NameParts.Split(action);
        if (!pad) for (int i = 0; i < names.Count; i++) names[i] = layout.Now(names[i]) ?? names[i]; // where they are now
        bool named = names.Count > 1 && !cluster && !or && each.Length == names.Count;
        if (named || or || pad && names.Count > 1)
        {
            // "[Mouse] or [W] [A] [S] [D]": the ones after "or" may still belong together.
            if (or && names.Count > 2)
            {
                foreach (string part in Regex.Split(keys, @"\s+or\s+")) AddCallouts(action, part, pad, ref last);
                return;
            }
            for (int i = 0; i < names.Count; i++)
                last = Label(names.GetRange(i, 1), pad, before, named ? char.ToUpper(each[i][0]) + each[i].Substring(1) : action, or ? "" : after);
        }
        else last = Label(names, pad, before, action, after);
    }

    static bool Same(List<string> a, string[] b)
    {
        foreach (string key in b) if (!a.Contains(key)) return false;
        return a.Count == b.Length;
    }

    /// <summary>The label for these keys, with another line on it.</summary>
    static Callout Label(List<string> keys, bool pad, string before, string name, string after)
    {
        if (!actionColors.TryGetValue(name, out var c)) actionColors[name] = c = ActionColors[actionColors.Count % ActionColors.Length];
        foreach (string key in keys) if (!lit.ContainsKey(key)) lit[key] = c;
        // A long name takes two lines.
        int split = name.Length < (pad ? 25 : 33) ? name.Length : Middle(name);
        var line = (before, name.Substring(0, split), split < name.Length ? "" : after);
        var rest = ("", name.Substring(split).Trim(), after);
        void Add(Callout to) { to.Lines.Add(line); if (split < name.Length) to.Lines.Add(rest); }
        foreach (var other in pad ? onPad : onBoard)
        {
            if (!Same(keys, other.Keys)) continue;
            if (!other.Lines.Contains(line)) Add(other);
            return other;
        }
        var label = new Callout { Keys = keys.ToArray(), Pad = pad, Color = lit[keys[0]] };
        Add(label);
        (pad ? onPad : onBoard).Add(label);
        return label;
    }

    /// <summary>Where to break a name in two: near its middle, and rather after a comma.</summary>
    static int Middle(string name)
    {
        int best = name.Length;
        float least = float.MaxValue;
        for (int i = 1; i < name.Length - 1; i++)
        {
            float cost = Mathf.Abs(i - name.Length / 2f) - (",;:".IndexOf(name[i - 1]) >= 0 ? 6f : 0f);
            if (name[i] == ' ' && cost < least) { least = cost; best = i; }
        }
        return best;
    }

    // ------------------------------------------------------------------ the whole thing

    static string laidOut = ""; // what the labels were last placed for
    static Keymap layout = new Keymap();
    static float keySize, boardTop;
    static bool showMouse, showNumbers;

    // ------------------------------------------------------------------ the two tabs

    static bool padTab, padWas; // which one is open, and what was in their hands before

    /// <summary>
    /// Called every frame: the tab goes along with what they press. It stays where they put it themselves until they press
    /// something again, and moving the mouse isn't that, or they'd never get to read the other one.
    /// </summary>
    static void FollowTabs()
    {
        int turn = Controls.TabPressed();
        if (turn != 0) padTab = turn == 2 ? !padTab : turn > 0;
        else if (Controls.OnPad != padWas || Controls.AnyWentDown()) padTab = Controls.OnPad;
        padWas = Controls.OnPad;
    }

    /// <summary>KEYBOARD and CONTROLLER, at the right end of the heading, and before them what turns them.</summary>
    static void DrawTabs(Rect r, bool live)
    {
        const float wide = 142f, high = 36f;
        for (int i = 0; i < 2; i++)
        {
            var tab = new Rect(r.xMax - wide * (2 - i) + 4f * i, r.y - 4f, wide - 4f, high);
            bool hot = false, open = padTab == (i == 1);
            if (live && UI.Click(tab, out hot)) padTab = i == 1;
            UI.Fill(tab, open ? Pixel.Gold : hot ? Pixel.Plum : Pixel.Night);
            UI.Pixels(tab, i == 0 ? "Keyboard" : "Controller", 28, open ? Pixel.Ink : hot ? Color.white : Pixel.Mist);
        }
        string turn = Controls.OnPad ? "[LB] [RB]" : "[Tab]";
        DrawKeys(new Rect(r.xMax - wide * 2f - (Controls.OnPad ? 94f : 58f), r.y - 4f, 100f, high), turn, 22);
    }

    /// <summary>live: the tabs can be clicked.</summary>
    static void DrawControls(Rect r, Briefing info, Keymap keys, bool live)
    {
        DrawTabs(r, live);
        if (Event.current.type != EventType.Repaint) return; // there's nothing else to click
        int me = LocalPlayer;

        // Finding places for the labels takes a moment, so only when something has changed.
        bool list = info.Moves.Length > 0;
        var moves = r;
        if (list)
        {
            float high = MovesHigh(info);
            moves = new Rect(r.x, r.yMax - high, r.width, high);
            r.height -= high + 12f;
        }
        string now = $"{r} {me} {keys} {padTab} {info.SticksLeft}";
        foreach (var b in info.Controls) now += $"|{b.Action}|{b.Keys}|{b.Pad}|{b.Only}";
        if (now != laidOut)
        {
            laidOut = now;
            layout = keys;
            sticksLeft = info.SticksLeft;
            ReadControls(info, me);
            if (padTab) PlacePadLabels(new Rect(r.x, r.y + 46f, r.width, r.height - 46f));
            else PlaceLabels(r);
        }

        Heading(r, "CONTROLS", Pixel.Gold);
        bool busy = System.Array.Exists(info.Controls, b => b.Keys.Contains("[Up]")); // the arrows have work of their own here
        if (padTab) DrawPad();
        else DrawKeyboard(r);
        string note = padTab ? Controls.Pads == 0 ? "No controller plugged in" : "" : NetSession.Watching || busy ? "" : "The arrow keys and Enter work too";
        if (note != "") UI.Pixels(new Rect(r.x, r.yMax - NoteHigh, r.width, NoteHigh), note, 24, Pixel.Mist, TextAnchor.LowerLeft);
        if (list) DrawMoves(moves, info, keys);
    }

    const float NoteHigh = 24f, MoveLine = 35f;
    static float MovesHigh(Briefing info) => 40f + (info.Moves.Length + 1) / 2 * MoveLine;

    /// <summary>What to press one after the other, in two columns, down the first and then down the second.</summary>
    static void DrawMoves(Rect r, Briefing info, Keymap keys)
    {
        UI.Fill(new Rect(r.x - 28f, r.y - 10f, r.width + 62f, 4f), Pixel.Ink);
        Heading(r, "MOVELIST", Pixel.Gold);
        int half = (info.Moves.Length + 1) / 2;
        var name = new float[2]; // as wide as the longest in that column
        for (int i = 0; i < info.Moves.Length; i++) name[i / half] = Mathf.Max(name[i / half], UI.MeasurePixels(info.Moves[i].Action, 26) + 14f);
        float first = (r.width - 20f + name[0] - name[1]) / 2f; // so that the keys get as much room in both
        for (int i = 0; i < info.Moves.Length; i++)
        {
            var move = info.Moves[i];
            var row = i < half ? new Rect(r.x, r.y + 40f + i * MoveLine, first, MoveLine) : new Rect(r.x + first + 20f, r.y + 40f + (i - half) * MoveLine, r.width - first - 20f, MoveLine);
            UI.Pixels(row, move.Action, 26, Color.white, TextAnchor.MiddleLeft);
            DrawKeys(new Rect(row.x + name[i / half], row.y, row.width - name[i / half], row.height), padTab ? move.Pad : keys.Say(move.Keys), 24);
        }
    }

    static void ReadControls(Briefing info, int me)
    {
        lit.Clear();
        actionColors.Clear();
        onBoard.Clear();
        onPad.Clear();
        Callout last = null, lastPad = null;
        foreach (var b in info.Controls)
        {
            if (b.Only >= 0 && b.Only != me) continue;
            AddCallouts(b.Action, b.Keys, false, ref last);
            AddCallouts(b.Action, b.Pad, true, ref lastPad);
        }
    }

    // ------------------------------------------------------------------ labels

    static int labelText = 22;
    static float labelLine = 18f;
    const float FirstLabel = 11f, LabelGap = 5f; // how far from the picture, and from row to row

    static void Measure(Callout label)
    {
        float wide = 0f;
        foreach (var line in label.Lines) wide = Mathf.Max(wide, LineWidth(line));
        label.Size = new Vector2(wide + 18f, label.Lines.Count * labelLine + 7f);
    }

    static float LineWidth((string Before, string Name, string After) line) =>
        Quiet(line.Before) + UI.MeasurePixels(line.Name, labelText) + Quiet(line.After);
    static float Quiet(string text) => text == "" ? 0f : UI.MeasurePixels(text, labelText) + 6f;

    static void DrawLabel(Callout label)
    {
        var box = label.Box;
        UI.Fill(box, label.Color);
        UI.Fill(Pixel.Grow(box, -2f), DeviceColor);
        float y = box.y + (box.height - label.Lines.Count * labelLine) / 2f;
        foreach (var line in label.Lines)
        {
            float x = box.center.x - LineWidth(line) / 2f;
            void Say(string text, bool loud)
            {
                if (text == "") return;
                UI.Pixels(new Rect(x, y, 20f, labelLine), text, labelText, loud ? Color.white : Pixel.Mist, TextAnchor.MiddleLeft);
                x += UI.MeasurePixels(text, labelText) + 6f;
            }
            Say(line.Before, false);
            Say(line.Name, true);
            Say(line.After, false);
            y += labelLine;
        }
    }

    /// <summary>A line straight across or straight down.</summary>
    static void Lead(Vector2 a, Vector2 b, Color c)
    {
        const float thick = 2f;
        UI.Fill(new Rect(Mathf.Min(a.x, b.x) - thick / 2f, Mathf.Min(a.y, b.y) - thick / 2f, Mathf.Abs(a.x - b.x) + thick, Mathf.Abs(a.y - b.y) + thick), c);
    }

    /// <summary>The keyboard gets as big as it can while its labels still fit.</summary>
    static void PlaceLabels(Rect r)
    {
        showNumbers = System.Array.Exists(Board[0], key => lit.ContainsKey(key.Name));
        showMouse = System.Array.Exists(OnMouse, lit.ContainsKey);
        if (!PlaceLabels(r, 22)) PlaceLabels(r, 19);
    }

    /// <summary>The same with this size of text. Returns whether it all fits.</summary>
    static bool PlaceLabels(Rect r, int text)
    {
        labelText = text;
        labelLine = text * 0.82f;
        foreach (var label in onBoard) Measure(label);
        float top = r.y + 42f, bottom = r.yMax - NoteHigh - 10f;
        float across = showMouse ? MouseLeft + MouseWidth : ArrowsRight, rows = showNumbers ? 5f : 4f;
        for (keySize = Mathf.Min(40f, (r.width - CaseEdge * 2f) / across); ; )
        {
            float board = rows * keySize + CaseEdge * 2f - 2f;
            boardTop = 0f; // for now: the lines move along once it's known
            foreach (var label in onBoard) { label.Size.x = 0f; Measure(label); FindRoutes(label, r); }
            Callouts.Place(onBoard, r.x, r.xMax);
            EvenArrows(r);
            float above = Settle(true), below = Settle(false);
            float over = above + board + below - (bottom - top);
            if (over > 0f && keySize > SmallestKey) { keySize = Mathf.Max(SmallestKey, keySize - Mathf.Clamp(over / rows, 1f, 4f)); continue; }
            // What's left over goes round it.
            float spare = Mathf.Max(0f, bottom - top - above - board - below);
            boardTop = top + above + spare * 0.45f;
            foreach (var label in onBoard)
            {
                float y = label.Way.Up ? boardTop - label.Away - label.Size.y : boardTop + board + label.Away;
                label.Box = new Rect(label.Left, y, label.Size.x, label.Size.y);
                foreach (var line in label.Way.Lines) for (int i = 0; i < line.Length; i++) line[i].y += boardTop;
            }
            return over <= 0f && !onBoard.Exists(label => onBoard.Exists(other => other != label && Behind(label, other)));
        }
    }

    /// <summary>
    /// When left, down and right each have a label of their own: left's and right's go under them, as far from the middle as each
    /// other, and down's under those, with its line between them.
    /// </summary>
    static void EvenArrows(Rect r)
    {
        Callout Of(string key) => onBoard.Find(label => label.Keys.Length == 1 && label.Keys[0] == key);
        Callout left = Of("Left"), down = Of("Down"), right = Of("Right");
        if (left == null || down == null || right == null) return;
        const float gap = 7f;
        float middle = BoardLeft(r) - 1.5f + (ArrowsLeft + 1.5f) * keySize;
        if (middle + gap + right.Size.x > r.xMax || Mathf.Min(left.Size.x, right.Size.x) + gap < keySize + 4f) return;
        foreach (var label in new[] { left, down, right })
        {
            var way = label.Routes.Find(w => !w.Up); // the best ones come first: out of the middle of the key
            if (way == null) return;
            label.Way = way;
            label.Row = label == down ? 1 : 0;
        }
        left.Left = middle - gap - left.Size.x;
        right.Left = middle + gap;
        down.Left = middle - down.Size.x / 2f;
    }

    /// <summary>Whether a line of this label passes behind the other label.</summary>
    static bool Behind(Callout label, Callout other)
    {
        if (label.Way.Up != other.Way.Up || label.Away <= other.Away) return false;
        return label.Way.Lines.Exists(line => line[line.Length - 1].x > other.Box.x && line[line.Length - 1].x < other.Box.xMax);
    }

    /// <summary>
    /// Moves the labels on one side as close to the keyboard as they go, past the ones in rows before theirs. Returns how far
    /// the last one reaches.
    /// </summary>
    static float Settle(bool up)
    {
        float reach = 0f;
        for (int row = 0; row < Callouts.Rows; row++)
            foreach (var label in onBoard)
            {
                if (label.Way.Up != up || label.Row != row) continue;
                label.Away = FirstLabel;
                foreach (var other in onBoard)
                    if (other.Way.Up == up && other.Row < row && other.Left < label.Left + label.Size.x + 6f && label.Left < other.Left + other.Size.x + 6f)
                        label.Away = Mathf.Max(label.Away, other.Away + other.Size.y + LabelGap);
                reach = Mathf.Max(reach, label.Away + label.Size.y);
            }
        return reach;
    }

    // ------------------------------------------------------------------ lines out of the keyboard

    static float BoardLeft(Rect r) => r.center.x - (showMouse ? MouseLeft + MouseWidth : ArrowsRight) * keySize / 2f;

    /// <summary>Where a key is, in keys from the top left: its row on the board (see Board), its left side and its width.</summary>
    static bool FindKey(string name, out int row, out float x, out float width)
    {
        for (row = 0; row < Board.Length; row++)
        {
            x = 0f;
            foreach (var key in Board[row])
            {
                width = key.Width;
                if (key.Name == name) return true;
                x += width;
            }
        }
        row = name == "Up" ? 3 : 4;
        width = 1f;
        x = ArrowsLeft + (name == "Left" ? 0f : name == "Right" ? 2f : 1f);
        return System.Array.IndexOf(Compass, name) >= 0;
    }

    /// <summary>All the ways lines can go from a label's keys. Straight up or down if they can, over keys that do nothing; never across one that does something.</summary>
    static void FindRoutes(Callout label, Rect r)
    {
        label.Routes.Clear();
        var keys = label.Keys;
        void Single(string key, float cost)
        {
            foreach (var (up, line, extra) in Ways(key, r))
            {
                var way = new Route { Up = up, Cost = cost + extra };
                way.Lines.Add(line);
                label.Routes.Add(way);
            }
        }
        if (keys.Length == 2)
        {
            // A line from both, if there's a label wide enough to catch them.
            var second = Ways(keys[1], r);
            foreach (var (up, line, extra) in Ways(keys[0], r))
                foreach (var (up2, line2, extra2) in second)
                {
                    if (up != up2 || Mathf.Abs(line[line.Length - 1].x - line2[line2.Length - 1].x) > keySize * 3.2f) continue;
                    var way = new Route { Up = up, Cost = (extra + extra2) / 2f };
                    way.Lines.Add(line);
                    way.Lines.Add(line2);
                    label.Routes.Add(way);
                }
            foreach (string key in keys) Single(key, 1.5f);
        }
        else if (keys.Length == 4) { Single(keys[0], 0f); Single(keys[2], 0.3f); } // the top and the bottom one
        else if (keys.Length > 4) { Single(keys[2], 0.2f); Single(keys[4], 0f); Single(keys[6], 0.2f); }
        else Single(keys[0], 0f);
        label.Routes.Sort((a, b) => a.Cost.CompareTo(b.Cost));
        int ups = 0, downs = 0;
        label.Routes.RemoveAll(way => (way.Up ? ++ups : ++downs) > 10); // the best few are plenty
    }

    static List<(bool Up, Vector2[] Line, float Cost)> Ways(string key, Rect r)
    {
        var ways = new List<(bool, Vector2[], float)>();
        float u = keySize, x0 = BoardLeft(r) - 1.5f, y0 = boardTop + CaseEdge;
        int first = showNumbers ? 0 : 1;
        float above = boardTop, below = boardTop + (Board.Length - first) * u + CaseEdge * 2f - 2f;
        if (System.Array.IndexOf(OnMouse, key) >= 0)
        {
            var mouse = MouseRect(r);
            void Out(float at, bool up) => ways.Add((up, new[] { new Vector2(mouse.x + mouse.width * at, up ? mouse.y + 20f : mouse.yMax - 20f), new Vector2(mouse.x + mouse.width * at, up ? above : below) }, 0f));
            if (key == "Mouse") { Out(0.5f, false); Out(0.35f, false); Out(0.65f, false); }
            else if (key == "Wheel" || key == "Middle click") Out(0.5f, true);
            else if (key == "Mouse 4" || key == "Mouse 5")
            {
                // Past the side of it, from the two under the thumb.
                bool up = key == "Mouse 5";
                float x = mouse.x - 5f;
                ways.Add((up, new[] { new Vector2(x, ThumbButton(mouse, up).center.y), new Vector2(x, up ? above : below) }, 0f));
            }
            else { float side = key == "Click" ? 0f : 0.5f; Out(side + 0.25f, true); Out(side + 0.17f, true); Out(side + 0.33f, true); }
            return ways;
        }
        if (!FindKey(key, out int row, out float left, out float width)) return ways;
        for (int side = 0; side < 2; side++)
        {
            bool up = side == 0;
            int edge = up ? first : Board.Length - 1, step = up ? -1 : 1;
            float Lane(int after) => y0 + (after - first + (up ? 0f : 1f)) * u - 1.5f; // the gap past a row
            float middle = left + width / 2f, startY = Lane(row) + (up ? 2f : -2f);
            if (row == edge)
            {
                // Straight out of it, somewhere along its width.
                int spots = width > 4f ? 5 : 3;
                for (int i = 0; i < spots; i++)
                {
                    float t = (i + 1f) / (spots + 1f), at = left + width * t;
                    ways.Add((up, new[] { new Vector2(x0 + at * u, startY), new Vector2(x0 + at * u, up ? above : below) }, Mathf.Abs(t - 0.5f)));
                }
                continue;
            }
            // Straight, over whatever isn't used.
            foreach (float t in KeyStarts)
            {
                float at = left + width * t, cost = Mathf.Abs(t - 0.5f) + (row == 0 ? 12f : 0f);
                bool free = true;
                for (int next = row + step; free && next != edge + step; next += step)
                {
                    if (!KeyAt(next, at, out string name, out float off)) continue;
                    free = !lit.ContainsKey(name);
                    cost += off < 0.25f ? 0.8f : 0.4f; // rather not through its letter
                }
                if (free) ways.Add((up, new[] { new Vector2(x0 + at * u, startY), new Vector2(x0 + at * u, up ? above : below) }, cost));
            }
            // If there's no other way: through the gaps of the rows in between. There's a choice of two at every one of them.
            void Go(int next, float at, List<Vector2> line, float cost)
            {
                if (next == edge + step)
                {
                    line.Add(new Vector2(x0 + at * u, up ? above : below));
                    ways.Add((up, line.ToArray(), cost));
                    return;
                }
                foreach (float gap in Gaps(next, at))
                {
                    var more = new List<Vector2>(line);
                    bool start = more.Count == 0;
                    if (start && gap > left + 0.1f && gap < left + width - 0.1f) more.Add(new Vector2(x0 + gap * u, startY)); // right out of the key
                    else
                    {
                        if (start) more.Add(new Vector2(x0 + at * u, startY));
                        if (gap != at) { more.Add(new Vector2(x0 + at * u, Lane(next - step))); more.Add(new Vector2(x0 + gap * u, Lane(next - step))); }
                    }
                    Go(next + step, gap, more, cost + Mathf.Abs(gap - at) * (start ? 0.4f : 1.2f) + 0.7f);
                }
            }
            // A number has the whole board under it: its line only goes there if there is no other way.
            Go(row + step, middle, new List<Vector2>(), Callouts.Bend + (row == 0 ? 12f : 0f));
        }
        return ways;
    }

    /// <summary>Where along a key a line can start.</summary>
    static readonly float[] KeyStarts = { 0.5f, 0.35f, 0.65f, 0.22f, 0.78f, 0.1f, 0.9f };

    /// <summary>The key at x in a row, and how far from its middle that is.</summary>
    static bool KeyAt(int row, float x, out string name, out float off)
    {
        name = null;
        off = 0f;
        float at = 0f;
        if (x > ArrowsLeft)
        {
            if (row < 3) return false;
            int k = Mathf.Clamp((int)(x - ArrowsLeft), 0, 2);
            if (row == 3 && k != 1) return false;
            name = row == 3 ? "Up" : k == 0 ? "Left" : k == 1 ? "Down" : "Right";
            off = Mathf.Abs(x - ArrowsLeft - k - 0.5f);
            return true;
        }
        foreach (var key in Board[row])
        {
            if (x < at + key.Width) { name = key.Name; off = Mathf.Abs(x - at - key.Width / 2f); return true; }
            at += key.Width;
        }
        return false;
    }

    /// <summary>The two gaps between keys that are nearest to x, in a row. Over the arrows it's all clear.</summary>
    static IEnumerable<float> Gaps(int row, float x)
    {
        if (x > ArrowsLeft && row < 4 && (row < 3 || Mathf.Abs(x - ArrowsLeft - 1.5f) > 0.6f)) { yield return x; yield break; }
        float at = 0f, best = 0f, second = -99f;
        foreach (var key in Board[row])
        {
            at += key.Width;
            if (Mathf.Abs(at - x) < Mathf.Abs(best - x)) { second = best; best = at; }
            else if (Mathf.Abs(at - x) < Mathf.Abs(second - x)) second = at;
        }
        yield return best;
        yield return second;
    }

    // ------------------------------------------------------------------ keyboard and mouse

    static Rect MouseRect(Rect r)
    {
        float board = (showNumbers ? 5f : 4f) * keySize + CaseEdge * 2f - 2f, wide = MouseWidth * keySize, high = Mathf.Min(board, wide * 1.55f);
        return new Rect(BoardLeft(r) + MouseLeft * keySize, boardTop + board - high, wide, high);
    }

    static void DrawKeyboard(Rect r)
    {
        int first = showNumbers ? 0 : 1, rows = Board.Length - first;
        float u = keySize, x = BoardLeft(r), y = boardTop + CaseEdge, bottom = y + rows * u;
        UI.Fill(new Rect(x - CaseEdge, boardTop, ArrowsRight * u + CaseEdge * 2f - 2f, rows * u + CaseEdge * 2f - 2f), DeviceColor);
        for (int i = first; i < Board.Length; i++)
        {
            float at = 0f;
            foreach (var (name, print, width) in Board[i])
            {
                DrawKey(new Rect(x + at * u, y + (i - first) * u, width * u, u), name, print == "" ? name : print);
                at += width;
            }
        }
        float ax = x + ArrowsLeft * u;
        DrawKey(new Rect(ax + u, bottom - u * 2f, u, u), "Up", "");
        DrawKey(new Rect(ax, bottom - u, u, u), "Left", "");
        DrawKey(new Rect(ax + u, bottom - u, u, u), "Down", "");
        DrawKey(new Rect(ax + u * 2f, bottom - u, u, u), "Right", "");
        foreach (var label in onBoard)
            foreach (var line in label.Way.Lines)
            {
                for (int i = 1; i < line.Length; i++) Lead(line[i - 1], line[i], label.Color);
                var exit = line[line.Length - 1];
                Lead(exit, new Vector2(exit.x, label.Way.Up ? label.Box.yMax : label.Box.y), label.Color);
            }
        if (showMouse) DrawMouse(MouseRect(r));
        foreach (var label in onBoard) DrawLabel(label);
    }

    /// <summary>One key.</summary>
    static void DrawKey(Rect cell, string name, string print)
    {
        bool on = lit.TryGetValue(name, out var c);
        float lip = on ? 4f : 2f;
        var key = new Rect(cell.x, cell.y, cell.width - 3f, cell.height - 3f);
        var edge = !on ? Make.Shade(RestColor, 0.6f) : Make.Shade(c, 0.5f);
        UI.Fill(key, edge);
        key.height -= lip;
        UI.Fill(key, on ? c : RestColor);
        var ink = on ? Pixel.Ink : RestInk;
        int turn = System.Array.IndexOf(Compass, name);
        if (turn >= 0) Pixel.Arrow(key.center, cell.height * 0.4f, turn, ink);
        else UI.Pixels(key, print, Mathf.RoundToInt(cell.height * (print.Length > 1 ? 0.55f : 0.68f)), ink);
    }

    /// <summary>Clockwise from the top.</summary>
    static readonly string[] Compass = { "Up", "Right", "Down", "Left" };

    /// <summary>Arrows out from the middle: this is something you move.</summary>
    static void Arrows(Vector2 centre, float reach, float size, Color c)
    {
        for (int k = 0; k < 4; k++) Pixel.Arrow(centre + new Vector2(k == 1 ? reach : k == 3 ? -reach : 0f, k == 0 ? -reach : k == 2 ? reach : 0f), size, k, c);
    }

    static readonly string[] OnMouse = { "Mouse", "Click", "Right click", "Wheel", "Middle click", "Mouse 4", "Mouse 5" };

    /// <summary>The buttons on the left side of the mouse: 5 is the one in front.</summary>
    static Rect ThumbButton(Rect mouse, bool front) => new Rect(mouse.x - 6f, mouse.y + mouse.height * (front ? 0.45f : 0.58f), 8f, mouse.height * 0.11f);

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
        UI.Fill(Pixel.Grow(wheel, 3f), DeviceColor);
        UI.Fill(wheel, lit.ContainsKey("Wheel") ? Of("Wheel") : lit.ContainsKey("Middle click") ? Of("Middle click") : PadColor);
        for (int i = 4; i < 6; i++) if (lit.ContainsKey("Mouse " + i)) UI.Fill(ThumbButton(r, i == 5), Of("Mouse " + i)); // most games don't need to know about these
        if (lit.ContainsKey("Mouse")) Arrows(new Vector2(r.center.x, r.y + split + (r.height - split) * 0.46f), r.width * 0.2f, r.width * 0.17f, Pixel.Ink);
    }

    /// <summary>The part of an upright pill that shows through a window, given from the pill's corner.</summary>
    static void Pill(Rect r, Rect window, Color c)
    {
        GUI.BeginClip(new Rect(r.x + window.x, r.y + window.y, window.width, window.height));
        float radius = r.width / 2f;
        var middle = new Vector2(radius - window.x, radius - window.y);
        Pixel.Disc(middle, radius, c);
        Pixel.Disc(middle + new Vector2(0f, r.height - r.width), radius, c);
        UI.Fill(new Rect(-window.x, middle.y, r.width, r.height - r.width), c);
        GUI.EndClip();
    }

    // ------------------------------------------------------------------ gamepad

    const float PadTriggers = 0.23f; // how far those stick out over the gamepad, for a width of 1
    static Rect padBody;

    static Vector2 OnPadBody(float x, float y) => new Vector2(padBody.x + x * padBody.width / 100f, padBody.y + y * padBody.width / 100f); // in hundredths of its width, from the top left

    /// <summary>Briefing.SticksLeft of the game that is shown.</summary>
    static bool sticksLeft;
    static bool OnLeft(string key) => key == "pad LT" || key == "pad LB" || key == (sticksLeft ? "pad Right stick" : "pad X") || key == "pad Left stick" || key == "pad D-pad up" || key == "pad D-pad";

    /// <summary>Where the line to a button starts, in hundredths of the gamepad's width. The lines of one side are all at another height.</summary>
    static Vector2 PadAnchor(string key)
    {
        switch (key)
        {
            case "pad LT": return new Vector2(18f, -16.5f);
            case "pad LB": return new Vector2(16f, -4f);
            case "pad X": return sticksLeft ? new Vector2(68.2f, 19f) : new Vector2(68.2f, 7.4f); // over the top of the left stick
            case "pad Left stick": return new Vector2(18f, 19f);
            case "pad D-pad up": return new Vector2(35.5f, 29.5f);
            case "pad D-pad": return new Vector2(32f, 34f);
            case "pad RT": return new Vector2(82f, -16.5f);
            case "pad RB": return new Vector2(84f, -4f);
            case "pad Y": return new Vector2(78f, 10.7f);
            case "pad B": return new Vector2(86f, 19f);
            case "pad A": return new Vector2(78f, 27.3f);
            default: return new Vector2(sticksLeft ? 62.5f : 66f, 34.5f); // the right stick
        }
    }

    /// <summary>
    /// Where it leaves for its label from there. With SticksLeft two of them go down first: X between A and the right stick, and
    /// the right stick under the D-pad.
    /// </summary>
    static Vector2 PadExit(string key) => !sticksLeft ? PadAnchor(key) : key == "pad X" ? new Vector2(71.2f, 46f) : key == "pad Right stick" ? new Vector2(62.5f, 45.5f) : PadAnchor(key);

    /// <summary>The gamepad in the middle of this, as big as the labels on both sides of it let it be.</summary>
    static void PlacePadLabels(Rect padArea)
    {
        const float tall = Pixel.PadHeight + PadTriggers, away = 40f;
        labelText = 22;
        labelLine = labelText * 0.82f;
        float widest = 0f;
        foreach (var label in onPad) { Measure(label); widest = Mathf.Max(widest, label.Size.x); }
        float wide = Mathf.Min(Mathf.Clamp(padArea.width - (widest + away) * 2f, 226f, 340f), padArea.height / tall);
        padBody = new Rect(padArea.center.x - wide / 2f, padArea.y + (padArea.height - wide * tall) / 2f + wide * PadTriggers, wide, wide * Pixel.PadHeight);
        onPad.Sort((a, b) => PadExit(a.Keys[0]).y.CompareTo(PadExit(b.Keys[0]).y));
        for (int side = 0; side < 2; side++)
        {
            var labels = onPad.FindAll(l => OnLeft(l.Keys[0]) == (side == 0));
            float[] wanted = new float[labels.Count], heights = new float[labels.Count];
            for (int i = 0; i < labels.Count; i++) { wanted[i] = OnPadBody(0f, PadExit(labels[i].Keys[0]).y).y; heights[i] = labels[i].Size.y; }
            var middles = Callouts.Stack(wanted, heights, padArea.y, padArea.yMax);
            for (int i = 0; i < labels.Count; i++)
            {
                var size = labels[i].Size;
                labels[i].Box = new Rect(side == 0 ? padBody.x - away - size.x : padBody.xMax + away, middles[i] - size.y / 2f, size.x, size.y);
                // The line bends on its way, each at its own distance so that none cross.
                bool rises = middles[i] < wanted[i];
                int turn = 0;
                for (int k = 0; k < labels.Count; k++) if (middles[k] < wanted[k] == rises && (rises ? k < i : k > i)) turn++;
                labels[i].Left = side == 0 ? padBody.x - 8f - turn * 6f : padBody.xMax + 8f + turn * 6f;
            }
        }
    }

    static void DrawPad()
    {
        float s = padBody.width / 100f;
        // Behind it, the triggers over the bumpers.
        for (int side = 0; side < 2; side++)
        {
            string hand = side == 0 ? "L" : "R";
            float x = side == 0 ? 13f : 63f;
            Shoulder(new Rect(OnPadBody(x + 2.5f, -22f), new Vector2(19f, 11f) * s), hand + "T");
            Shoulder(new Rect(OnPadBody(x, -9.8f), new Vector2(24f, 16f) * s), hand + "B");
        }
        Pixel.PadBody(padBody, PadColor);
        foreach (var label in onPad)
        {
            Vector2 anchor = PadAnchor(label.Keys[0]), exit = PadExit(label.Keys[0]), from = OnPadBody(anchor.x, anchor.y);
            if (exit != anchor)
            {
                // Sideways out of the button, and down past what is in the way
                var side = new Vector2(OnPadBody(exit.x, 0f).x, from.y);
                Lead(from, side, label.Color);
                Lead(side, from = OnPadBody(exit.x, exit.y), label.Color);
            }
            Vector2 turn = new Vector2(label.Left, from.y), level = new Vector2(label.Left, label.Box.center.y);
            if (Mathf.Abs(level.y - turn.y) < label.Box.height / 2f - 7f) level.y = turn.y; // it gets there without a bend
            if (label.Keys[0] == "pad X" && exit == anchor) Lead(OnPadBody(68.2f, 16f), from, label.Color);
            Lead(from, turn, label.Color);
            Lead(turn, level, label.Color);
            Lead(level, new Vector2(OnLeft(label.Keys[0]) ? label.Box.xMax : label.Box.x, level.y), label.Color);
        }

        Stick(OnPadBody(23.5f, 19f), 8.6f * s, "Left stick");
        Stick(OnPadBody(62.5f, 34f), 8.6f * s, "Right stick");
        Vector2 cross = OnPadBody(37.5f, 34f), face = OnPadBody(76.5f, 19f);
        float arm = 6.8f * s, thick = 4.6f * s;
        UI.Fill(new Rect(cross.x - arm, cross.y - thick / 2f, arm * 2f, thick), DeviceColor);
        UI.Fill(new Rect(cross.x - thick / 2f, cross.y - arm, thick, arm * 2f), DeviceColor);
        if (lit.TryGetValue("pad D-pad up", out var up)) UI.Fill(new Rect(cross.x - thick / 2f, cross.y - arm, thick, arm - thick / 2f), up);
        if (lit.TryGetValue("pad D-pad", out var sideways)) UI.Fill(new Rect(cross.x - arm, cross.y - thick / 2f, arm * 2f, thick), sideways);
        Pixel.Disc(OnPadBody(43f, 18f), 1.9f * s, DeviceColor);
        Pixel.Disc(OnPadBody(57f, 18f), 1.9f * s, DeviceColor);
        for (int k = 0; k < 4; k++)
        {
            string name = k == 0 ? "Y" : k == 1 ? "B" : k == 2 ? "A" : "X";
            var at = face + new Vector2(k == 1 ? 1f : k == 3 ? -1f : 0f, k == 0 ? -1f : k == 2 ? 1f : 0f) * 8.3f * s;
            bool on = lit.TryGetValue("pad " + name, out var c);
            Pixel.Disc(at, 5.2f * s, on ? c : DeviceColor, 3f);
            UI.Pixels(new Rect(at.x - 20f, at.y - 20f, 40f, 40f), name, Mathf.RoundToInt(9f * s), on ? Pixel.Ink : RestInk);
        }
        foreach (var label in onPad) DrawLabel(label);

        void Shoulder(Rect at, string name)
        {
            bool on = lit.TryGetValue("pad " + name, out var c);
            UI.Fill(at, on ? c : RestColor);
            UI.Pixels(new Rect(at.x, at.y, at.width, 10.5f * s), name, Mathf.RoundToInt(9f * s), on ? Pixel.Ink : RestInk);
        }
        void Stick(Vector2 at, float radius, string name)
        {
            bool on = lit.TryGetValue("pad " + name, out var c);
            Pixel.Disc(at, radius, DeviceColor);
            Pixel.Disc(at, radius * 0.82f, on ? c : RestColor);
            if (on) Arrows(at, radius * 0.5f, radius * 0.45f, Pixel.Ink);
        }
    }
}
