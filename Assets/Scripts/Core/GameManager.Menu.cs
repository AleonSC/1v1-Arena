using System;
using UnityEngine;

/// <summary>
/// The start menu. Left: who you play against, with Online and Settings as pages in the same column.
/// Right: what the match is played to, and a picture for every game to put it in the rotation or leave it out.
/// Works with mouse, keyboard or gamepad.
/// </summary>
public partial class GameManager
{
    enum Page { Main, Online, Settings }
    Page page;

    string joinAddress;
    string menuMessage = ""; // why we're back here (connection lost, ...), shown on the Online page
    static int difficulty = 1;
    static readonly string[] Difficulties = { "EASY", "MEDIUM", "HARD" };

    readonly float[] pictureTime = new float[ScenarioTypes.Length];
    float diceTime;

    const float ColumnWidth = 520f, ColumnGap = 100f, Gap = 20f;

    /// <summary>Move around the menus without a mouse. Called from Update.</summary>
    void MenuKeys()
    {
        if (Controls.EscapePressed())
        {
            if (UI.Typing) UI.StopTyping();
            else if (page != Page.Main) Open(Page.Main);
            return;
        }
        if (!UI.Typing) FocusKeys();
    }

    /// <summary>Arrows, W A S D or a gamepad to move the focus, Action to press what it's on.</summary>
    static void FocusKeys()
    {
        if (Controls.LocalPressed(-1, Controls.Up)) UI.MoveFocus(0, -1);
        else if (Controls.LocalPressed(-1, Controls.Down)) UI.MoveFocus(0, 1);
        else if (Controls.LocalPressed(-1, Controls.Left)) UI.MoveFocus(-1, 0);
        else if (Controls.LocalPressed(-1, Controls.Right)) UI.MoveFocus(1, 0);
        else if (Controls.LocalPressed(-1, Controls.Action)) UI.Submit();
    }

    void Open(Page next)
    {
        page = next;
        menuMessage = "";
        UI.StopTyping();
        UI.FocusFirst();
    }

    void DrawMenu()
    {
        var size = UI.Fit(1760f); // narrow windows shrink the menu instead of overlapping
        float w = size.x, h = size.y, content = Mathf.Min(w - 120f, 1760f);
        float x = (w - content) / 2f, top = (h - UI.H) / 2f;

        DrawBackdrop(w, h, x + ColumnWidth + ColumnGap / 2f);

        // Title: two lines of the same width.
        string versus = $"{UI.Colored("1", Make.PlayerColors[0])}v{UI.Colored("1", Make.PlayerColors[1])}";
        UI.Text(new Rect(x, top + 45, ColumnWidth, 240), versus, 250, Color.white, TextAnchor.MiddleCenter, true, 5);
        UI.Text(new Rect(x, top + 255, ColumnWidth, 120), "ARENA", 117, Color.white, TextAnchor.MiddleCenter, true, 4);
        UI.Text(new Rect(x, top + 382, ColumnWidth, 36), CanPlay ? MatchSummary() : "Pick at least one game to play", 25, CanPlay ? Color.white : UI.Danger, TextAnchor.MiddleCenter, true, 1);

        var column = new Rect(x, top + 450, ColumnWidth, 560);
        switch (page)
        {
            case Page.Main: DrawMainPage(column); break;
            case Page.Online: DrawOnlinePage(column); break;
            case Page.Settings:
                DrawSettings(new Rect(column.x - 20f, column.y, column.width, column.height)); // clear of the slash
                BackButton(column, 70);
                break;
        }
        var right = new Rect(x + ColumnWidth + ColumnGap, top + 70, content - ColumnWidth - ColumnGap, 940);
        DrawMatchBar(new Rect(right.x, right.y, right.width, 60));
        DrawGames(new Rect(right.x, right.y + 80, right.width, right.height - 80));
    }

    /// <summary>A row of buttons in the left column, `down` from its top. They're set in or out to follow the slash.</summary>
    static Rect Row(Rect column, float down, float height)
    {
        const float middle = 90f; // the column's top is this far above the middle of the screen, where the slash is at `split`
        return new Rect(column.x + 25f + (middle - down - height / 2f) * UI.Lean, column.y + down, column.width - 20f, height);
    }

    static bool CanPlay => rotation.Count > 0;

    /// <summary>"All games · first to 10".</summary>
    static string MatchSummary()
    {
        string games = $"{rotation.Count} of {ScenarioTypes.Length} games";
        if (rotation.Count == ScenarioTypes.Length) games = "All games";
        else if (rotation.Count == 1) foreach (var only in rotation) games = GameName(only);
        return $"{UI.Colored(games, UI.Accent)}  ·  first to {winScore}";
    }

    /// <summary>What it takes to win the match.</summary>
    static void DrawMatchBar(Rect r)
    {
        UI.Text(new Rect(r.x + 60f, r.y, r.width - 480f, r.height), "GAMES IN THE ROTATION", 24, Color.white, TextAnchor.MiddleLeft, true, 1);
        float wins = winScore;
        if (!Stepper(new Rect(r.xMax - 390f, r.y, 390f, r.height), "First to", winScore.ToString(), 1f, MaxWinScore, 1f, ref wins, 170f)) return;
        winScore = Mathf.RoundToInt(wins);
        SaveSettings();
    }

    // ------------------------------------------------------------------ left column

    void DrawMainPage(Rect r)
    {
        string p1 = UI.Colored("WASD + Space", Tint(0)), p2 = UI.Colored("Arrows + Enter", Tint(1));
        if (ModeButton(Row(r, 0, 110), "2 PLAYERS", $"{p1}{UI.Colored("  vs  ", UI.Muted)}{p2}", 0, CanPlay)) StartMatch();
        if (ModeButton(Row(r, 126, 110), "VS BOT", "You against the computer", 1, CanPlay))
        {
            Bot.Active = true;
            Bot.Skill = difficulty / 2f;
            Bot.Clear();
            StartMatch();
        }
        var row = Row(r, 248, 46);
        float third = (row.width - 16f) / 3f;
        for (int i = 0; i < Difficulties.Length; i++)
            if (UI.Button(new Rect(row.x + i * (third + 8f), row.y, third, row.height), Difficulties[i], UI.Accent, difficulty == i, 20))
            {
                difficulty = i;
                SaveSettings();
            }
        if (ModeButton(Row(r, 310, 110), "ONLINE", "Host or join a friend", 2)) Open(Page.Online);

        row = Row(r, 450, 60);
        float half = (row.width - 16f) / 2f;
        if (UI.Button(new Rect(row.x, row.y, half, row.height), "SETTINGS", UI.Accent, false, 24)) Open(Page.Settings);
        if (UI.Button(new Rect(row.x + half + 16f, row.y, half, row.height), "QUIT", UI.Danger, false, 24)) Quit();
        UI.Text(new Rect(r.x, r.yMax - 38, r.width, 30), "Esc pauses a game", 20, UI.Muted, TextAnchor.MiddleCenter, false, 1);
    }

    void DrawOnlinePage(Rect r)
    {
        if (ModeButton(Row(r, 0, 110), "HOST", "Your games and score count", 2, CanPlay))
        {
            menuMessage = "";
            var net = NetSession.StartHost();
            if (!net.Status.StartsWith("Hosting")) { ReturnToMenu(net.Status); return; }
            hostAddresses = NetSession.LocalAddresses();
            phase = Phase.Lobby;
        }
        var row = Row(r, 138, 34);
        UI.Text(row, "OR JOIN A FRIEND", 22, Color.white, TextAnchor.MiddleLeft, true, 1);
        row = Row(r, 180, 70);
        // Enter joins, unless it's the same key press that opened the field.
        var e = Event.current;
        bool join = UI.Typing && e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
        joinAddress = UI.TextField(new Rect(row.x, row.y, row.width - 148, row.height), joinAddress, "Tailscale IP or PC name");
        join |= UI.Button(new Rect(row.xMax - 140, row.y, 140, row.height), "JOIN", Make.PlayerColors[1], false, 28);
        if (join && joinAddress.Trim().Length > 0)
        {
            PlayerPrefs.SetString("joinAddress", joinAddress.Trim());
            menuMessage = "";
            UI.StopTyping();
            NetSession.StartClient(joinAddress);
            phase = Phase.Connecting;
        }
        if (!string.IsNullOrEmpty(menuMessage)) UI.Text(Row(r, 266, 140), menuMessage, 22, new Color(1f, 0.62f, 0.56f), TextAnchor.UpperLeft, true, 1);
        BackButton(r, 110);
    }

    /// <summary>Everything that can be set, 440 high. Also in the pause menu.</summary>
    static void DrawSettings(Rect r)
    {
        const float row = 60f;
        UI.Panel(new Rect(r.x, r.y, r.width, 440), new Color(UI.Mid.r, UI.Mid.g, UI.Mid.b, 0.5f));
        var line = new Rect(r.x + 26, r.y + 12, r.width - 52, row);
        bool changed = false;

        Heading(ref line, "SOUND");
        float master = Sfx.Master, effects = Sfx.Volume, music = Sfx.MusicVolume;
        if (VolumeRow(ref line, "Master", ref master, Sfx.Muted)) { Sfx.Master = master; Sfx.Muted = false; Sfx.Preview(false); changed = true; }
        if (VolumeRow(ref line, "Effects", ref effects, Sfx.Muted)) { Sfx.Volume = effects; Sfx.Preview(false); changed = true; }
        if (VolumeRow(ref line, "Music", ref music, Sfx.Muted)) { Sfx.Music = music; Sfx.MusicOff = false; Sfx.Preview(true); changed = true; }
        if (Toggle(ref line, "Mute everything", Sfx.Muted)) { Sfx.Muted = !Sfx.Muted; changed = true; }

        line.y += 4;
        Heading(ref line, "GAME");
        float mouse = Mathf.InverseLerp(MouseSlowest, MouseFastest, Controls.MouseSensitivity);
        if (SliderRow(ref line, "Mouse speed", ref mouse, $"{Controls.MouseSensitivity * 100f:0}", UI.Accent, 1f / 19f))
        {
            Controls.MouseSensitivity = Mathf.Round(Mathf.Lerp(MouseSlowest, MouseFastest, mouse) * 100f) / 100f;
            changed = true;
        }
        if (Toggle(ref line, "Glow effects", PostFx.On)) { PostFx.On = !PostFx.On; changed = true; }
        if (changed) SaveSettings();
    }

    const float MouseSlowest = 0.02f, MouseFastest = 0.4f;

    static void Heading(ref Rect line, string text)
    {
        UI.Text(new Rect(line.x, line.y, line.width, 30), text, 18, UI.Accent, TextAnchor.MiddleLeft, true, 0);
        line.y += 32;
    }

    /// <summary>A "label  −  value  +" row. min and max are counted in steps.</summary>
    static bool Stepper(Rect r, string label, string shown, float min, float max, float step, ref float value, float labelWidth = 240f)
    {
        UI.Text(new Rect(r.x, r.y, labelWidth, r.height), label, 26, Color.white, labelWidth < 240f ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true, 0);
        float n = Mathf.Round(value / step), before = n;
        if (UI.Button(new Rect(r.xMax - 210, r.y, 60, r.height), "−", UI.Accent, false, 32, true)) n--;
        UI.Text(new Rect(r.xMax - 150, r.y, 90, r.height), shown, 30, Color.white, TextAnchor.MiddleCenter, true, 0);
        if (UI.Button(new Rect(r.xMax - 60, r.y, 60, r.height), "+", UI.Accent, false, 32, true)) n++;
        n = (int)Mathf.Clamp(n, min, max);
        if (n == before) return false;
        value = n * step;
        return true;
    }

    static bool VolumeRow(ref Rect line, string label, ref float volume, bool muted) =>
        SliderRow(ref line, label, ref volume, volume < 0.005f ? "Off" : $"{volume * 100f:0}%", muted ? UI.Muted : UI.Accent, 0.1f);

    /// <summary>A label, a slider and its value. keyStep: how far one press of a key moves it.</summary>
    static bool SliderRow(ref Rect line, string label, ref float value, string shown, Color color, float keyStep)
    {
        const float height = 48f;
        UI.Text(new Rect(line.x, line.y, 170, height), label, 25, Color.white, TextAnchor.MiddleLeft, true, 0);
        bool changed = UI.Slider(new Rect(line.x + 170, line.y, line.width - 250, height), ref value, color, keyStep);
        UI.Text(new Rect(line.xMax - 74, line.y, 74, height), shown, 24, Color.white, TextAnchor.MiddleRight, true, 0);
        line.y += height + 6f;
        return changed;
    }

    static bool Toggle(ref Rect line, string label, bool on)
    {
        const float height = 48f;
        UI.Text(new Rect(line.x, line.y, 260, height), label, 25, Color.white, TextAnchor.MiddleLeft, true, 0);
        bool clicked = UI.Button(new Rect(line.xMax - 110, line.y + 2, 110, height - 4), on ? "ON" : "OFF", UI.Accent, on, 22, true);
        line.y += height + 6f;
        return clicked;
    }

    /// <summary>up: how far its top is from the bottom of the column.</summary>
    void BackButton(Rect r, float up)
    {
        if (UI.Button(Row(r, r.height - up, 60), "BACK", UI.Accent, false, 24)) Open(Page.Main);
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    static Color Tint(int player) => Color.Lerp(Make.PlayerColors[player], Color.white, 0.35f);

    /// <summary>A big button with a picture of who's playing. icon: 0 = two players, 1 = bot, 2 = online. Dark and dead unless `works`.</summary>
    static bool ModeButton(Rect r, string title, string subtitle, int icon, bool works = true)
    {
        bool hot = false, clicked = works && UI.Hit(r, out hot);
        if (hot) r = UI.Lift(r, 10f, UI.Danger);
        UI.Slab(r, hot ? UI.Accent : UI.Ink);
        UI.Slab(new Rect(r.x, r.y, 152, r.height), Color.white);

        var mid = new Vector2(r.x + 76, r.center.y);
        float lean = hot ? 4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) : 0f; // squaring up
        float apart = icon == 2 ? 36f : 27f - lean;
        if (icon == 2)
            for (int i = 0; i < 3; i++) // the connection
                UI.Circle(mid + new Vector2((i - 1) * 11f, 0), 3f, UI.Alpha(UI.Ink, hot ? 0.3f + 0.7f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f - i * 0.9f)) : 1f));
        Face(mid - new Vector2(apart, 0), icon == 2 ? 19f : 24f, Make.PlayerColors[0], 1f, false);
        Face(mid + new Vector2(apart, 0), icon == 2 ? 19f : 24f, Make.PlayerColors[1], -1f, icon == 1);

        UI.Title(new Rect(r.x + 174, r.y + 19, r.width - 190, 44), title, 36, hot ? UI.Ink : Color.white, TextAnchor.MiddleLeft);
        if (hot) UI.Note(new Rect(r.x + 174, r.y + 63, r.width - 190, 28), UI.StripTags(subtitle), 19, UI.Ink);
        else UI.Note(new Rect(r.x + 174, r.y + 63, r.width - 190, 28), subtitle, 19, subtitle.StartsWith("<") ? Color.white : UI.Muted);
        if (!works) UI.Slab(r, UI.Alpha(UI.Ink, 0.7f));
        return clicked;
    }

    static void Face(Vector2 at, float size, Color color, float looks, bool robot)
    {
        var ink = new Color(0.06f, 0.06f, 0.1f);
        if (robot)
        {
            UI.Fill(new Rect(at.x - 2, at.y - size - 9, 4, 12), color);
            UI.Circle(new Vector2(at.x, at.y - size - 10), 4.5f, UI.Accent);
            UI.Panel(new Rect(at.x - size, at.y - size, size * 2, size * 2), color);
            UI.Fill(new Rect(at.x - size * 0.68f, at.y - size * 0.45f, size * 1.36f, size * 0.62f), ink);
        }
        else UI.Circle(at, size, color);
        for (int i = -1; i <= 1; i += 2)
            UI.Circle(at + new Vector2(looks * size * 0.22f + i * size * 0.32f, -size * 0.14f), size * 0.15f, robot ? UI.Accent : ink);
    }

    // ------------------------------------------------------------------ the games

    /// <summary>
    /// A tile per scenario that puts it in the rotation or leaves it out, after an "All games" tile that does the lot. In
    /// however many columns make the pictures biggest; "All games" is as wide as it takes to leave no holes.
    /// Online, the host's pick counts.
    /// </summary>
    void DrawGames(Rect r)
    {
        int count = ScenarioTypes.Length, columns = 1;
        float best = 0f;
        Vector2 cell = Vector2.zero;
        for (int c = 1; c <= count + 1; c++)
        {
            int rows = (count + c) / c; // count + 1 tiles, rounded up
            var size = new Vector2((r.width - Gap * (c - 1)) / c, (r.height - Gap * (rows - 1)) / rows);
            float scale = Mathf.Min((size.x - Pad * 2f) / GameArt.Width, (size.y - Pad - LabelHeight) / GameArt.Height);
            if (scale > best) { best = scale; columns = c; cell = size; }
        }
        int wide = (count + columns) / columns * columns - count; // cells that "All games" covers

        float text = Mathf.Min(1f, cell.x / 270f); // narrow tiles get smaller labels

        // The picture that's playing moves on to the next game in the rotation every few seconds.
        const float turn = 3f;
        int picked = rotation.Count;
        bool all = picked == count, repaint = Event.current.type == EventType.Repaint;
        if (repaint && picked > 1) diceTime += Time.unscaledDeltaTime;
        int turns = (int)(diceTime / turn), skip = picked > 0 ? turns % picked : 0;

        var first = new Rect(r.x, r.y, cell.x * wide + Gap * (wide - 1), cell.y);
        if (Tile(first, "All Games", all ? "Click to clear" : "Click to add them all", text, all, false, out var picture, out bool hot)) PickAll(!all);
        if (repaint)
        {
            GameArt.Dice(picture, turns, picked > 1 ? diceTime % turn : turn);
            FinishPicture(picture, all, all || hot);
        }

        for (int i = 0; i < count; i++)
        {
            var type = ScenarioTypes[i];
            int at = i + wide;
            bool on = rotation.Contains(type), playing = on && skip-- == 0;
            var tile = new Rect(r.x + at % columns * (cell.x + Gap), r.y + at / columns * (cell.y + Gap), cell.x, cell.y);
            if (Tile(tile, GameName(type), GameArt.Tagline(type), text, false, playing, out picture, out hot)) Pick(type);
            if (!repaint) continue;
            if (hot || playing) pictureTime[i] += Time.unscaledDeltaTime;
            GameArt.Draw(type, picture, pictureTime[i]);
            FinishPicture(picture, false, on || hot);
            if (!on) UI.Panel(tile, UI.Alpha(TileColor, hot ? 0.25f : 0.6f));
            CheckBox(new Vector2(picture.xMax - 24f, picture.y + 24f), on);
        }
    }

    const float LabelHeight = 70f, Pad = 8f;
    static readonly Color TileColor = new Color(0.11f, 0.125f, 0.175f, 1f);

    /// <summary>The card and text for a game: yellow when picked, outlined when pointed at or (faintly) when it's the one playing.</summary>
    static bool Tile(Rect r, string title, string tagline, float text, bool picked, bool playing, out Rect picture, out bool hot)
    {
        bool clicked = UI.Hit(r, out hot);
        if (hot || playing) UI.Panel(new Rect(r.x - 5, r.y - 5, r.width + 10, r.height + 10), hot ? Color.white : UI.Alpha(UI.Accent, 0.55f));
        UI.Panel(r, picked ? UI.Accent : TileColor);
        UI.Text(new Rect(r.x + 6, r.yMax - LabelHeight + 5, r.width - 12, 34), title, Mathf.RoundToInt(26 * text), picked ? Color.black : Color.white, TextAnchor.MiddleCenter, true, 0);
        UI.Text(new Rect(r.x + 3, r.yMax - LabelHeight + 37, r.width - 6, 26), tagline, Mathf.RoundToInt(18 * text), picked ? new Color(0, 0, 0, 0.7f) : UI.Muted, TextAnchor.MiddleCenter, true, 0);
        picture = new Rect(r.x + Pad, r.y + Pad, r.width - Pad * 2f, r.height - Pad - LabelHeight);
        return clicked;
    }

    /// <summary>Dim a picture that isn't in play, and round its corners.</summary>
    static void FinishPicture(Rect r, bool picked, bool inPlay)
    {
        if (!inPlay) UI.Fill(r, new Color(0.05f, 0.05f, 0.09f, 0.45f));
        UI.Corners(r, picked ? UI.Accent : TileColor);
    }

    /// <summary>In the rotation or not.</summary>
    static void CheckBox(Vector2 at, bool on)
    {
        UI.Circle(at, 17f, new Color(0f, 0f, 0f, 0.6f));
        UI.Circle(at, 14f, on ? UI.Accent : UI.Mid);
        if (on) UI.Tick(at, 19f, Color.black);
    }

    void Pick(Type game)
    {
        if (!rotation.Remove(game)) rotation.Add(game);
        RotationChanged();
    }

    void PickAll(bool on)
    {
        rotation.Clear();
        if (on) rotation.UnionWith(ScenarioTypes);
        RotationChanged();
    }

    void RotationChanged()
    {
        deck.Clear(); // it was dealt from the old rotation
        SaveSettings();
    }

    /// <summary>"SumoRing" → "Sumo Ring".</summary>
    static string GameName(Type type) => System.Text.RegularExpressions.Regex.Replace(type.Name, "(?<=[a-z])(?=[A-Z])", " ");

    // ------------------------------------------------------------------ backdrop

    /// <summary>Red corner against blue corner, meeting in a bright slash around x = split.</summary>
    static void DrawBackdrop(float w, float h, float split)
    {
        float lean = h * UI.Lean / 2f; // the slash runs from split + lean at the top to split - lean at the bottom
        float t = Time.unscaledTime;
        Color red = Make.PlayerColors[0], blue = Make.PlayerColors[1];

        UI.Fill(new Rect(0, 0, w, h), new Color(0.045f, 0.085f, 0.17f, 1f));
        UI.Glow(new Vector2(split + 260, h * 0.5f), h * 0.85f, UI.Alpha(blue, 0.26f + 0.04f * Mathf.Sin(t * 0.9f)));

        // Painted back to front: the glowing edge first, then the red side over its left half.
        for (int i = 3; i >= 0; i--)
        {
            float reach = i == 0 ? 4f : i * 9f;
            var c = i == 0 ? new Color(1f, 0.95f, 0.88f, 1f) : UI.Alpha(blue, 0.16f);
            UI.Fill(new Rect(0, 0, split - lean + reach, h), c);
            UI.Slant(new Rect(split - lean + reach, 0, lean * 2f, h), c);
        }
        var redSide = new Color(0.17f, 0.05f, 0.065f, 1f);
        UI.Fill(new Rect(0, 0, split - lean - 4f, h), redSide);
        UI.Slant(new Rect(split - lean - 4f, 0, lean * 2f, h), redSide);
        UI.Glow(new Vector2(split - lean * 2f - 230, h * 0.5f), 400f, UI.Alpha(red, 0.22f + 0.04f * Mathf.Sin(t * 0.9f + 2f)));

        // Sparks fly off the slash.
        for (int i = 0; i < 28; i++)
        {
            float age = (t * (0.16f + 0.14f * (i * 0.3247f % 1f)) + i * 0.7549f) % 1f, along = i * 0.6180339f % 1f, side = i % 2 == 0 ? -1f : 1f;
            float px = split + lean * (1f - 2f * along) + side * age * (60f + 90f * (i * 0.5698f % 1f)), py = along * h - age * 80f;
            UI.Circle(new Vector2(px, py), 2f + 2.5f * (1f - age), UI.Alpha(Color.Lerp(Color.white, i % 2 == 0 ? red : blue, 0.3f + age), 0.9f * (1f - age)));
        }
        UI.Vignette(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.7f));
    }
}
