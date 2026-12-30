using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The boombox's tapes: an album with one for every song there is (Den/Soundtracks.cs). Whoever has won a round of a game has its music;
/// the others are there too, dark, and say which game still has to be won. What's on is the same for everybody in the room.
/// </summary>
public partial class GameManager
{
    int tapist, tapeAt;        // whose hand is on the album, and which one it's on
    float tapeHold, tapeSaid;  // until a key that's held goes on; and when something was last said about it
    string tapeSays = "";
    Vector2 tapeMouse;

    const string SongKey = "denSong", SongOff = "off";

    /// <summary>What's on in our own room, the way we left it. There used to be only the two mixtapes, by number.</summary>
    static int OwnTape()
    {
        string song = PlayerPrefs.GetString(SongKey, "");
        if (song == SongOff) return DenTune.Count;
        if (song != "") return Mathf.Max(0, Soundtracks.Find(song));
        int was = PlayerPrefs.GetInt("denTape", 0);
        return was == 0 || was == 1 ? was : DenTune.Count;
    }

    static System.Type GameOf(Tape t) => t.Game == null ? null : System.Array.Find(ScenarioTypes, g => g.Name == t.Game);
    /// <summary>The song's name, or the game's where it has none.</summary>
    static string NameOf(Tape t) => t.Title ?? GameByName(t.Game);
    bool HasTape(int n) => TapeBook.Has(profile.Record, Soundtracks.List[n].Game);

    /// <summary>Says which games' music somebody has just won.</summary>
    void NewTapes(Profile of)
    {
        var got = TapeBook.New(of.Before, of.Record, Soundtracks.Games);
        if (got.Count > 3) Toast(got.Count + " soundtracks", "New tapes for the boombox", Pixel.Gold);
        else foreach (string game in got) Toast(GameByName(game), "A new tape for the boombox", Pixel.Gold);
    }

    void OpenTapes(int p)
    {
        tapist = p;
        if (TapeOn < DenTune.Count) tapeAt = TapeOn;
        tapeSaid = -9f;
        Show(Over.Tapes);
        Sfx.PlayLocal(Sound.Empty, 0.5f, 1.3f);
    }

    void CloseTapes()
    {
        Show(Over.None);
        Sfx.PlayLocal(Sound.Click, 0.5f, 0.7f);
    }

    /// <summary>number: a tape, or DenTune.Count for none. All that goes to the others is how often each of us has pressed the button.</summary>
    void PutOn(int number)
    {
        tapes[tapist] += TapeBook.Presses(TapeOn, number, DenTune.Count + 1);
        if (!visiting) PlayerPrefs.SetString(SongKey, number < DenTune.Count ? Soundtracks.List[number].Key : SongOff);
        Sfx.PlayLocal(Sound.Bolt, 0.4f, 1.5f);
    }

    /// <summary>Puts it on, or takes it off again if it's on. One they don't have says how to get it.</summary>
    void TakeTape(int number)
    {
        tapeAt = number;
        tapeSaid = -9f;
        if (number == TapeOn) { PutOn(DenTune.Count); return; }
        if (HasTape(number)) { PutOn(number); return; }
        tapeSays = $"Not yet: win a round of {GameByName(Soundtracks.List[number].Game)} first. Beating the bot counts.";
        tapeSaid = Time.unscaledTime;
        Sfx.PlayLocal(Sound.Bump, 0.5f);
    }

    void TapeKeys(float dt)
    {
        if (!Mine(tapist) || !party.Guests[tapist].Here || homeward[tapist]) { Show(Over.None); return; } // they've gone home
        if (BackPressed()) { CloseTapes(); return; }
        if (Controls.LocalPressed(Controls.Action)) { TakeTape(tapeAt); return; }
        int x = (Controls.LocalHeld(Controls.Right) ? 1 : 0) - (Controls.LocalHeld(Controls.Left) ? 1 : 0), y = (Controls.LocalHeld(Controls.Down) ? 1 : 0) - (Controls.LocalHeld(Controls.Up) ? 1 : 0);
        if (Controls.LocalPressed(Controls.Left) || Controls.LocalPressed(Controls.Right) || Controls.LocalPressed(Controls.Up) || Controls.LocalPressed(Controls.Down)) tapeHold = 0.4f;
        else if (x == 0 && y == 0) { tapeHold = 0.4f; return; }
        else if ((tapeHold -= dt) <= 0f) tapeHold = 0.16f;
        else return;
        ToTape(TapeBook.Next(tapeAt, x, y, DenTune.Count));
    }

    void ToTape(int to)
    {
        if (to == tapeAt) return;
        bool page = to / TapeBook.Spread != tapeAt / TapeBook.Spread;
        tapeAt = to;
        tapeSaid = -9f;
        Sfx.PlayLocal(page ? Sound.Empty : Sound.Click, page ? 0.5f : 0.3f, page ? 1.6f : 1.3f);
    }

    void DrawTapes()
    {
        const float page = 640f, high = 850f, across = 200f, down = 158f;
        var screen = UI.Fit(2f * page + 120f);
        float w = screen.x, h = screen.y, x = w / 2f - page, y = Mathf.Max(84f, h / 2f - high / 2f - 14f);
        Rect left = new Rect(x, y, page, high), right = new Rect(left.xMax, y, page, high);
        UI.Fill(new Rect(left.x - 14f, y - 10f, page * 2f + 28f, high + 20f), Pixel.Hue(0x2f4a7c)); // the cover sticks out
        for (int i = 3; i >= 1; i--) UI.Fill(new Rect(left.x - i * 2f, y + i * 2f, page * 2f + i * 4f, high), Pixel.Hue(i % 2 == 0 ? 0x1d1a18u : 0x3a3530u));
        UI.Fill(left, Sheet); UI.Fill(right, Sheet);
        for (int i = 0; i < 10; i++) { UI.Fill(new Rect(right.x - 40f + i * 4f, y, 4f, high), new Color(0f, 0f, 0f, 0.030f * i)); UI.Fill(new Rect(right.x + 36f - i * 4f, y, 4f, high), new Color(0f, 0f, 0f, 0.030f * i)); }

        int count = DenTune.Count, have = 0, on = TapeOn;
        for (int i = 0; i < count; i++) if (HasTape(i)) have++;
        tapeAt = Mathf.Clamp(tapeAt, 0, count - 1);
        int spread = tapeAt / TapeBook.Spread, first = spread * TapeBook.Spread;
        var mouse = Event.current.mousePosition;
        bool moved = Event.current.type == EventType.Repaint && (mouse - tapeMouse).sqrMagnitude > 1f;
        if (Event.current.type == EventType.Repaint) tapeMouse = mouse;
        for (int k = 0; k < TapeBook.Spread && first + k < count; k++)
        {
            int number = first + k, spot = k % TapeBook.Page;
            var cell = new Rect((k < TapeBook.Page ? left : right).x + 20f + spot % TapeBook.Across * across, y + 16f + spot / TapeBook.Across * down, across, down);
            if (moved && cell.Contains(mouse) && number != tapeAt) { tapeAt = number; tapeSaid = -9f; Sfx.PlayLocal(Sound.Click, 0.2f, 1.4f); }
            if (UI.Hit(cell, out _)) { TakeTape(number); break; }
            DrawTape(cell, Soundtracks.List[number], HasTape(number), number == tapeAt, number == on);
        }
        for (int side = 0; side < 2; side++)
        {
            if (side == 0 ? spread == 0 : spread + 1 >= TapeBook.Spreads(count)) continue;
            var corner = side == 0 ? new Rect(left.x + 10f, left.yMax - 46f, 60f, 40f) : new Rect(right.xMax - 70f, right.yMax - 46f, 60f, 40f);
            if (UI.Hit(corner, out bool hot)) ToTape(Mathf.Clamp((spread + (side == 0 ? -1 : 1)) * TapeBook.Spread, 0, count - 1));
            Pixel.Arrow(corner.center, 24f, side == 0 ? 3 : 1, hot || Pixel.Tick(1.2f) ? Pixel.Gold : Pixel.Hue(0xb9ad94));
        }
        Pixel.Say(new Rect(left.x, y - 64f, page * 2f, 48f), have == count ? $"All {count} tapes" : $"{have} of {count} tapes  ·  {UI.Colored(count - have + " missing", Pixel.Rose)}", 42, Color.white, TextAnchor.MiddleLeft);

        var t = Soundtracks.List[tapeAt];
        bool mine = HasTape(tapeAt), playing = tapeAt == on, padded = Controls.OnPad;
        string game = t.Game == null ? "" : GameByName(t.Game), says = NameOf(t).StartsWith(game) ? NameOf(t) : $"{t.Title}, from {game}", press = padded ? "A" : ActKey + " or click";
        if (Time.unscaledTime - tapeSaid < 4f) says = UI.Colored(tapeSays, Pixel.Gold);
        else if (playing) says += music.Plays(tapeAt) ? UI.Colored("  ·  playing", Pixel.Gold) : "  ·  winding it back...";
        else if (!mine) says += UI.Colored("  ·  win a round of it to get this tape", Pixel.Rose);
        string does = playing ? "turn it off" : mine ? "play it" : "";
        Pixel.Say(new Rect(0f, Mathf.Min(left.yMax + 14f, h - 90f), w, 44f), says, 37, Color.white);
        Pixel.Say(new Rect(0f, Mathf.Min(left.yMax + 58f, h - 46f), w, 40f), (does == "" ? "" : press + ": " + does + "  ·  ") + (padded ? "B" : "Esc") + ": close it", 32, Pixel.Pale);
        UI.Fit(1f);
        if (Pixel.Button(MenuButton, "CLOSE")) CloseTapes();
    }

    /// <summary>One in its case, with the game's picture on the card. One that isn't there yet is dark.</summary>
    static void DrawTape(Rect cell, Tape t, bool mine, bool chosen, bool on)
    {
        const float wide = 146f, tall = 108f, spine = 12f;
        var r = new Rect(cell.center.x - wide / 2f, cell.y + 8f, wide, tall);
        var type = GameOf(t);
        if (chosen) Pixel.Ring(r, 5f, 5f, Pixel.Gold);
        UI.Fill(new Rect(r.x + 4f, r.y + 5f, r.width, r.height), new Color(0f, 0f, 0f, 0.45f));
        UI.Fill(r, mine ? Pixel.Hue(0xcfd6de) : Pixel.Hue(0x3a3633)); // the case
        var card = new Rect(r.x + spine, r.y + 4f, r.width - spine - 4f, r.height - 8f);
        float now = Time.unscaledTime;
        if (type != null) Cover(card, type, chosen || on ? now : 0f);
        else
        {
            bool b = t.Title.EndsWith("B");
            UI.Fill(card, Paper);
            for (int i = 1; i < 5; i++) UI.Fill(new Rect(card.x + 8f, card.y + i * 20f, card.width - 16f, 2f), Pixel.Hue(0xb9c4d8));
            UI.Comic(card, b ? "B" : "A", 64, b ? Pixel.Hue(0x1d6be0) : Pixel.Hue(0xd8322c));
        }
        UI.Fill(new Rect(r.x + 3f, r.y + 4f, spine - 5f, r.height - 8f), mine ? on ? Pixel.Gold : Pixel.Hue(0x3b6fb5) : Pixel.Hue(0x2b2724));
        if (mine) UI.Fill(new Rect(card.x, card.y, card.width, 5f), new Color(1f, 1f, 1f, 0.28f)); // the light on it
        else { UI.Fill(card, new Color(0.10f, 0.09f, 0.09f, 0.84f)); UI.Pixels(card, "?", 70, Pixel.Hue(0x8d836e)); }
        if (on) // it plays
        {
            var bars = new Rect(card.xMax - 40f, card.yMax - 34f, 36f, 30f);
            UI.Fill(bars, new Color(0f, 0f, 0f, 0.7f));
            for (int i = 0; i < 4; i++) { float up = 4f + 20f * Mathf.Abs(Mathf.Sin(now * (3.1f + i * 1.3f) + i)); UI.Fill(new Rect(bars.x + 4f + i * 8f, bars.yMax - 3f - up, 5f, up), Pixel.Gold); }
        }
        string name = NameOf(t);
        int size = 21;
        while (size > 13 && UI.MeasureNote(name, size) > cell.width - 8f) size--;
        UI.Note(new Rect(cell.x, r.yMax + 7f, cell.width, 28f), name, size, chosen ? Pixel.Gold : mine ? Pixel.Hue(0xe9e2d0) : Pixel.Hue(0x857c6b), TextAnchor.MiddleCenter);
    }
}
