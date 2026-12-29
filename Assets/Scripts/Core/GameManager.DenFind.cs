using Den.Sim;
using UnityEngine;

/// <summary>
/// Finding a game in the list on the TV: a box to type in, and a button for the order. Which games fit, and in what order, is in
/// Den/Sim/GameList.cs. With a gamepad there's nothing to type on, so there up and down go through the letters, and only through
/// those that a name can go on with.
///
/// Both are above the list and stay where they are, however wide it is: a frame that loses its place goes back to the list.
/// </summary>
public partial class GameManager
{
    static readonly Rect FindArea = new Rect(39f, 211f, 330f, 50f), ClearArea = new Rect(389f, 211f, 50f, 50f), SortArea = new Rect(459f, 211f, 232f, 50f);

    static GameSort gameSort;       // the order of the list, which is kept
    GameList games;                 // made the first time it's needed
    int[] tvList = new int[0];      // the games in the list, from top to bottom
    ulong tvListed;                 // the same, a bit each
    string tvSearch = "";
    readonly int[] tvLost = { -1, -1, -1, -1 }; // the game each player was on until somebody's search took it away. -1: none, or they've moved since
    bool tvAway = true;             // the menu isn't on: the next time it begins without a search
    int tvTypist, tvSpeller = -1;   // who types, or did last, and who spells with a gamepad now
    float tvTyped;                  // until when the key that opened the box doesn't count in it

    /// <summary>The game in a row of the list. -1: the row is for all of them.</summary>
    int GameAt(int row) => row > 0 && row <= tvList.Length ? tvList[row - 1] : -1;

    /// <summary>Somebody types in the box, and not in a window over the TV.</summary>
    bool Looking => over == Over.None && UI.Typing;

    /// <summary>
    /// Makes the list again, from the top: they look for something else, or want another order. Not when a game is picked, or it would jump away
    /// from under them. Whoever was on a game stays on it, or gets back to it once it's there again.
    /// </summary>
    void ListGames()
    {
        games ??= new GameList(System.Array.ConvertAll(ScenarioTypes, GameName), System.Array.ConvertAll(ScenarioTypes, GameArt.Tagline));
        var was = tvList;
        tvList = games.Show(tvSearch, gameSort, i => gameSort == GameSort.Picked ? (ballot.Has(ballot.Red, i) ? 1 : 0) + (ballot.Has(ballot.Blue, i) ? 1 : 0) : WinsOf(i));
        tvListed = 0ul;
        foreach (int i in tvList) tvListed |= 1ul << i;
        for (int p = 0; p < Party.Most; p++)
        {
            if (tvRow[p] > 0 && tvRow[p] <= was.Length) tvLost[p] = was[tvRow[p] - 1];
            if (tvRow[p] >= 0) tvRow[p] = System.Array.IndexOf(tvList, tvLost[p]) + 1;
            tvLast[p] = tvRow[p] >= 0 ? tvRow[p] : FirstFound;
        }
        tvScroll = tvScrollTo = 0f;
    }

    /// <summary>The row that somebody goes to who has looked for a game.</summary>
    int FirstFound => tvSearch != "" && tvList.Length > 0 ? 1 : 0;

    /// <summary>Rounds of it that whoever plays at this machine has won.</summary>
    int WinsOf(int game)
    {
        int n = 0;
        for (int slot = 0; slot < (rival == Rival.Friend ? 2 : 1); slot++) n += profiles[slot].Record.Of(Need.Win, ScenarioTypes[game].Name);
        return n;
    }

    /// <summary>Every frame in the room: the menu begins with all the games, and with the one they were on last.</summary>
    void FindStep(bool on)
    {
        if (!on && !tvAway && over == Over.None) UI.StopTyping();
        if (!on || over != Over.None) tvSpeller = -1;
        if (on && tvAway)
        {
            tvSearch = "";
            ListGames();
            Reveal(Mathf.Max(0, tvRow[Me]));
            tvScroll = tvScrollTo;
        }
        tvAway = !on;
    }

    void Search(string what)
    {
        tvSearch = what;
        ListGames();
    }

    /// <summary>They're done with the box: on to what it has found.</summary>
    void Found(int p)
    {
        UI.StopTyping();
        tvSpeller = -1;
        Point(p, default, FirstFound);
    }

    void ForgetSearch(int p)
    {
        UI.StopTyping();
        tvSpeller = -1;
        Search("");
        if (tvRow[p] < 0) Point(p, FindArea, -1);
    }

    // ------------------------------------------------------------------ with a gamepad

    /// <summary>It starts with the first letter there is, or goes on with what's there already.</summary>
    void StartSpelling(int p)
    {
        string so = tvSearch.ToUpperInvariant();
        bool goes = so != "" && games.Letters(so.Substring(0, so.Length - 1)).IndexOf(so[so.Length - 1]) >= 0;
        tvSpeller = p;
        Search(goes ? so : games.Letters("").Substring(0, 1));
    }

    /// <summary>Up and down change the last letter, right adds one, and left takes it away again. What it finds is there at once.</summary>
    void Spell(int way)
    {
        string rest = tvSearch.Substring(0, Mathf.Max(0, tvSearch.Length - 1)), now = tvSearch;
        if (way == Controls.Left) now = rest;
        else if (way == Controls.Right)
        {
            string next = games.Letters(tvSearch);
            if (next != "" && tvSearch.Length < GameList.Longest) now += next[0];
        }
        else
        {
            string all = games.Letters(rest);
            int at = all.IndexOf(tvSearch[tvSearch.Length - 1]);
            now = rest + all[(at + (way == Controls.Down ? 1 : all.Length - 1)) % all.Length];
        }
        if (now == tvSearch) { Sfx.PlayLocal(Sound.Bump, 0.3f); return; }
        Sfx.PlayLocal(Sound.Click, 0.35f, 1.3f);
        if (now == "") tvSpeller = -1;
        Search(now);
    }

    // ------------------------------------------------------------------ on the TV

    void TvFind()
    {
        var e = Event.current;
        bool works = over == Over.None && tvShow >= 0.7f, click = e.type == EventType.MouseDown;
        // The box takes the mouse itself: that also puts the cursor where they click.
        if (works && click && e.button < 2 && FindArea.Contains(e.mousePosition))
        {
            int p = e.button == 1 && rival == Rival.Friend ? 1 : Me;
            tvTypist = tvLead = p;
            tvSpeller = -1;
            tvOn[p] = FindArea;
            tvRow[p] = -1;
        }
        int go = TvHit(FindArea, click ? 0 : Everyone, out int on);
        if (on != 0) tvFrames.Add((FindArea, on));
        for (int p = 0; p < Party.Most && works; p++)
        {
            if ((go >> p & 1) == 0) continue;
            if (Controls.OnPadAs(Devices(p))) { StartSpelling(p); break; }
            tvTypist = p;
            tvTyped = Time.unscaledTime + 0.25f;
            UI.StartTyping();
        }
        if (works && UI.Typing && e.type == EventType.KeyDown)
        {
            bool enter = e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.character == '\n', space = e.keyCode == KeyCode.Space || e.character == ' ';
            if ((enter || space) && Time.unscaledTime < tvTyped || space && tvSearch == "") e.Use();
            else if (enter || e.keyCode == KeyCode.Tab || e.keyCode == KeyCode.DownArrow) { e.Use(); Found(tvTypist); }
        }
        if (works && tvSpeller < 0)
        {
            string now = UI.TextField(FindArea, tvSearch, "Search", GameList.Longest);
            if (now != tvSearch) Search(now);
        }
        else TvSpelling(FindArea);

        if (tvSearch != "")
        {
            int gone = TvButton(ClearArea, "", 36, Pixel.Night, Color.white);
            Pixel.Ring(ClearArea, 0f, Pixel.Line, Pixel.Mist);
            UI.Blocks(ClearArea, "X", 22, Color.white);
            for (int p = 0; p < Party.Most; p++) if ((gone >> p & 1) != 0) { ForgetSearch(p); break; }
        }

        Pixel.Window(SortArea);
        if (TvButton(SortArea, "", 36, Color.clear, Color.white) != 0)
        {
            gameSort = (GameSort)(((int)gameSort + 1) % GameList.Sorts.Length);
            SaveSettings();
            ListGames();
        }
        UI.Pixels(new Rect(SortArea.x + 12, SortArea.y, 70, SortArea.height), "Sort", 36, Color.white, TextAnchor.MiddleLeft);
        UI.Pixels(new Rect(SortArea.xMax - 152, SortArea.y, 140, SortArea.height), GameList.Sorts[(int)gameSort], 36, Pixel.Gold, TextAnchor.MiddleRight);
    }

    /// <summary>The box while nobody can type in it: with a gamepad, or behind a window. The letter they're on is gold.</summary>
    void TvSpelling(Rect r)
    {
        if (Event.current.type != EventType.Repaint) return;
        const int size = 37;
        bool spells = tvSpeller >= 0 && tvSearch != "";
        UI.Fill(r, Pixel.Ink);
        Pixel.Ring(r, 0f, Pixel.Line, spells ? Pixel.Gold : Pixel.Mist);
        var line = new Rect(r.x + 24f, r.y, r.width - 48f, r.height);
        if (tvSearch == "") UI.Pixels(line, "Search", size, UI.Alpha(Pixel.Mist, 0.6f), TextAnchor.MiddleLeft);
        if (!spells) { UI.Pixels(line, tvSearch, size, Color.white, TextAnchor.MiddleLeft); return; }
        string rest = tvSearch.Substring(0, tvSearch.Length - 1), last = tvSearch.Substring(rest.Length);
        UI.Pixels(line, rest, size, Color.white, TextAnchor.MiddleLeft);
        var on = new Rect(line.x + (rest == "" ? 0f : UI.MeasurePixels(rest, size)) + 2f, r.center.y - 13f, 24f, 26f);
        UI.Fill(on, Pixel.Gold);
        UI.Pixels(on, last, size, Pixel.Ink);
        Pixel.Arrow(new Vector2(on.center.x, on.y - 6f), 14f, 0, Pixel.Gold);
        Pixel.Arrow(new Vector2(on.center.x, on.yMax + 6f), 14f, 2, Pixel.Gold);
    }

    /// <summary>What the keys do meanwhile, in place of the line below the list. Null: nobody is looking for anything.</summary>
    string FindHint()
    {
        string Key(string name) => UI.Colored(name, Pixel.Gold);
        if (tvSpeller >= 0) return $"{Key("Up / down")} other letter   {Key("Right")} next   {Key("Left")} back   {Key(Controls.OnPadAs(Devices(tvSpeller)) ? "A" : Devices(tvSpeller) == 1 ? "Enter" : "Space")} done";
        return Looking ? $"Type a name, then press {Key("Enter")}" : null;
    }
}
