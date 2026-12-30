using System.Collections;
using System.Collections.Generic;
using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The menu on the TV: who plays, to how many, and which games. The games are a list that scrolls (GameManager.DenFind.cs searches and
/// sorts it), and next to it opens a window with shots of the one that's pointed at. Both players choose at the same time, each with a frame in
/// their own colour, and every game shows who has picked it: a red 1 and a blue 2, or whichever two of the four sit at this TV.
/// Gold means both have. The bars on its picture say how complex it is (Den/Sim/GameFacts.cs), and the heart is for favorites. Once they've picked exactly the same games they can say that they're
/// ready, and when both have, it starts (GameManager.DenReady.cs). Against the bot there's nobody to agree with.
/// The ! on a game explains it, in the window that comes before its rounds.
///
/// It is drawn on the glass, wherever that is on the screen, on a picture of 1440 by 1080. It looks like a 16-bit cartridge:
/// the glass itself shows the sunset (DenScreen.shader), and over it go blue windows and pixel lettering (Pixel), and the
/// games' pixel pictures, which Art/Den/tv.py makes. Until somebody plugs in, the glass shows a round of one of the games: see TuneTvs and Highlights.
/// </summary>
public partial class GameManager
{
    const float TvWide = 1440f, TvHigh = 1080f;
    const int Everyone = (1 << Party.Most) - 1;

    readonly List<(Rect r, int who, int row)> tvSpots = new List<(Rect, int, int)>();
    readonly Rect[] tvOn = new Rect[Party.Most];         // what each player's frame is round
    readonly float[] tvHold = new float[Party.Most];     // until a held key moves it again
    readonly float[] pictureTime = new float[ScenarioTypes.Length];
    readonly int[] tvRow = new int[Party.Most];   // which row of the list each player is on: 0 is all games, then one for each. -1: they're elsewhere
    readonly int[] tvLast = new int[Party.Most];  // and which they were on last
    int tvLead;                                 // who moved last: the shots are of the game they're on
    float tvScroll, tvScrollTo;                 // how far down the list is, and where it's going
    float tvOpen;                               // 1: the window with the shots is there
    float tvWheel;                              // until when the list moves under a mouse that lies still
    bool tvDrag;                                // somebody has hold of the scroll bar
    int tvShown = -1, tvLoaded = -1;            // the game whose shots are in the window, and the one that tvShots and tvReel are of
    float tvSince;                              // since when
    Texture2D tvShots, tvReel;                  // both null: it was never played here, so its menu picture has to do
    Rect tvGo;                                  // where START is, or READY
    int tvPress;                                // players who pressed Action since the last drawing
    float tvShow, diceTime;
    Vector2 tvMouse;
    readonly List<(Rect r, int on)> tvFrames = new List<(Rect, int)>(); // drawn last, over everything
    static Texture2D tvLines, tvCovers;
    static string[] tvCoverNames;
    const int CoverFrames = 12;
    const float CoverRate = 8f;                 // frames a second
    readonly int[] tvGame = { -1, -1 };         // what each TV shows while its menu isn't on
    readonly int[] tvTheirs = { -1, -1 };       // what's being played at it
    readonly Texture2D[] tvTape = new Texture2D[2]; // the highlights of that game, or null: its pixel picture
    readonly float[] tvFrom = new float[2], tvStay = new float[2]; // since when, and for how much longer
    readonly Highlights film = new Highlights();

    // ------------------------------------------------------------------ before anybody plugs in

    /// <summary>Films every round for the TVs, for as long as the game runs.</summary>
    IEnumerator Film()
    {
        var late = new WaitForEndOfFrame(); // by then all of it is on the screen, with what's written over it
        string game = null;
        while (true)
        {
            yield return late;
            if (phase == Phase.Playing && hudScenario != null && !Wild)
            {
                game = hudScenario.GetType().Name;
                if (Time.timeScale > 0f) film.Shoot();
            }
            else if (phase != Phase.Result && !BetweenBouts && game != null) // all the rounds of a game are one film
            {
                // The window before the next round opens from black: nobody sees that this takes a moment. A round they walked out of doesn't count.
                if (phase == Phase.Briefing || phase == Phase.MatchOver || Touring) film.Keep(game); else film.Drop();
                game = null;
            }
        }
    }

    /// <summary>A TV without its menu shows the game that's being played at it, or else a random one, and then another.</summary>
    void TuneTvs(float dt)
    {
        TvPictures();
        for (int tv = 0; tv < tvGame.Length; tv++)
        {
            int host = party.Playing(tv), game = host >= 0 ? party.Guests[host].Game : -1;
            bool theirs = game >= 0 && game != tvTheirs[tv];
            tvTheirs[tv] = game;
            if (theirs || game < 0 && (tvStay[tv] -= dt) <= 0f) TurnTo(tv, game);
            if (tvGame[tv] < 0) continue; // there's nothing to show
            float t = Time.unscaledTime - tvFrom[tv];
            if (tvTape[tv] != null) den.Tune(tv, tvTape[tv], Highlights.At(tvTape[tv], t));
            else den.Tune(tv, tvCovers, CoverAt(CoverOf(ScenarioTypes[tvGame[tv]]), (int)(t * CoverRate) % CoverFrames));
        }
    }

    /// <summary>Back in the room: there may be new highlights, also of what was on.</summary>
    void SwitchTvsOn()
    {
        for (int tv = 0; tv < tvGame.Length; tv++)
        {
            if (tvTape[tv] != null) Destroy(tvTape[tv]);
            tvTape[tv] = null;
            tvGame[tv] = tvTheirs[tv] = -1;
            tvStay[tv] = 0f;
        }
        tvAway = true;
        ForgetShots();
    }

    /// <summary>Changes the channel. -1: to a random game that there are highlights of. Until there are any, its pixel picture has to do.</summary>
    void TurnTo(int tv, int game)
    {
        int was = tvGame[tv];
        Texture2D tape = game >= 0 ? Highlights.Load(ScenarioTypes[game].Name) : null;
        if (game < 0)
        {
            var all = new List<int>();
            for (int i = 0; i < ScenarioTypes.Length; i++) if (System.Array.IndexOf(tvGame, i) < 0) all.Add(i); // not what's on already
            int picture = -1;
            while (all.Count > 0 && tape == null)
            {
                int k = Random.Range(0, all.Count);
                game = all[k];
                all.RemoveAt(k);
                tape = Highlights.Load(ScenarioTypes[game].Name);
                if (picture < 0 && CoverOf(ScenarioTypes[game]) >= 0) picture = game;
            }
            if (tape == null) game = tvTape[tv] != null ? was : picture; // the only ones there are: once more
        }
        if (tape == null && game == was) tape = tvTape[tv];
        if (tape == null && (game < 0 || CoverOf(ScenarioTypes[game]) < 0)) { tvStay[tv] = 5f; return; }
        if (tvTape[tv] != null && tvTape[tv] != tape) Destroy(tvTape[tv]);
        tvTape[tv] = tape;
        tvGame[tv] = game;
        tvFrom[tv] = Time.unscaledTime;
        tvStay[tv] = tape == null ? Random.Range(12f, 18f) : Highlights.Long(tape) * Mathf.Ceil(8f / Highlights.Long(tape)); // to the end, and short ones again
        if (was >= 0) den.Snow(tv);
    }

    // ------------------------------------------------------------------ the menu

    /// <summary>Called every frame in the room.</summary>
    void TvStep(float dt)
    {
        bool on = shot == DenRoom.Shot.Tv && den.Arrived;
        tvShow = Mathf.MoveTowards(tvShow, on ? 1f : 0f, dt * (on ? 4f : 30f));
        FindStep(on);
        if (tvShow < 0.7f || over != Over.None)
        {
            tvPress = 0;
            tvDrag = false;
            if (over == Over.Info && Controls.InfoPressed()) Show(Over.None);
            return;
        }
        ListStep(dt);
        if (Looking) // the keys are for what they type
        {
            for (int p = 0; p < Party.Most; p++) tvHold[p] = 0.36f;
            tvPress = 0;
            return;
        }
        for (int p = 0; p < Party.Most; p++)
        {
            if (!Mine(p)) continue;
            if (Controls.LocalPressed(Controls.Action))
            {
                if (p == tvSpeller) { Found(p); continue; }
                if (tvRow[p] >= 0 && !InList(RowAt(tvRow[p]), out _)) { tvLead = p; Reveal(tvRow[p]); } // nobody picks what they can't see
                else tvPress |= 1 << p;
            }
            int game = Controls.InfoPressed() ? GameAt(tvRow[p]) : -1;
            if (game >= 0) { Explain(game); return; }
            if (p == Me && GameAt(tvRow[p]) >= 0 && Controls.FavoritePressed()) FlipFavorite(GameAt(tvRow[p]));
            for (int way = Controls.Up; way <= Controls.Right; way++)
            {
                if (Controls.LocalPressed(way)) { tvHold[p] = 0.36f; TvMove(p, way); }
                else if (Controls.LocalHeld(way) && (tvHold[p] -= dt) <= 0f) { tvHold[p] = 0.10f; TvMove(p, way); }
            }
        }
    }

    /// <summary>To the nearest thing that way, or the next letter for whoever spells. In the list up and down go by row; left is back to its top, and right to START, or it would be a long way.</summary>
    void TvMove(int p, int way)
    {
        if (p == tvSpeller) { Spell(way); return; }
        int row = tvRow[p];
        tvWheel = 0f;
        if (row >= 0)
        {
            int next = way == Controls.Up ? row - 1 : way == Controls.Down ? row + 1 : way == Controls.Left ? 0 : -1;
            if (way == Controls.Right) { Point(p, tvGo, -1); return; }
            if (next == row) return;
            if (next >= 0 && next < Rows) { Point(p, default, next); return; }
            if (next < 0) { Point(p, HeartsArea, -1); return; } // the rows are wide, and the genre may be nearer to their middle
        }
        Vector2 to = way == Controls.Up ? Vector2.down : way == Controls.Down ? Vector2.up : way == Controls.Left ? Vector2.left : Vector2.right; // y runs down here
        Rect from = tvOn[p], best = from;
        int to_ = -1;
        float least = float.MaxValue;
        foreach (var (r, who, at) in tvSpots)
        {
            if ((who >> p & 1) == 0 || r == from) continue;
            Vector2 off = r.center - from.center;
            float ahead = Vector2.Dot(off, to);
            float edge = to.x != 0f ? (to.x > 0f ? r.xMin - from.xMax : from.xMin - r.xMax) : to.y > 0f ? r.yMin - from.yMax : from.yMin - r.yMax;
            if (edge < -2f || ahead <= 0f) continue;
            float aside = to.x != 0f ? Mathf.Max(0f, Mathf.Max(r.yMin - from.yMax, from.yMin - r.yMax)) : Mathf.Max(0f, Mathf.Max(r.xMin - from.xMax, from.xMin - r.xMax));
            if (to.x != 0f && aside > 1f) continue; // left and right stay in their row
            float cost = edge + aside * 3f + Mathf.Abs(to.x != 0f ? off.y : off.x) * 0.3f;
            if (cost < least) { least = cost; best = r; to_ = at; }
        }
        if (best != from) Point(p, best, to_ < 0 ? -1 : tvLast[p]); // back to where they were in the list
    }

    /// <summary>A key takes a player there. Where a row is follows from its number.</summary>
    void Point(int p, Rect r, int row)
    {
        tvOn[p] = r;
        tvRow[p] = row;
        tvLead = p;
        tvLost[p] = -1;
        if (row >= 0) { tvLast[p] = row; Reveal(row); }
        Sfx.PlayLocal(Sound.Click, 0.35f, p == 0 ? 1.2f : 1.5f);
    }

    /// <summary>Something on the TV that can be pressed. who: which players may, one bit each. on: whose frames are round it. Returns who pressed it. row: which one of the list it is.</summary>
    int TvHit(Rect r, int who, out int on, int row = -1)
    {
        on = 0;
        var e = Event.current;
        int pressed = 0;
        bool over_ = r.Contains(e.mousePosition) && over == Over.None;
        void Hover(int p)
        {
            tvOn[p] = r;
            tvRow[p] = row;
            tvLead = p;
            tvLost[p] = -1;
            if (row >= 0) tvLast[p] = row;
        }
        if (e.type == EventType.Repaint)
        {
            tvSpots.Add((r, who, row));
            if (over_ && !tvDrag && (who >> Me & 1) != 0 && ((e.mousePosition - tvMouse).sqrMagnitude > 4f || Time.unscaledTime < tvWheel)) Hover(Me);
        }
        for (int p = 0; p < Party.Most; p++)
        {
            if ((who >> p & 1) == 0 || !Mine(p)) continue;
            if (tvOn[p] == r) on |= 1 << p;
            if (e.type == EventType.Layout && (tvPress >> p & 1) != 0 && tvOn[p] == r) { tvPress &= ~(1 << p); pressed |= 1 << p; }
        }
        if (e.type == EventType.MouseDown && over_ && tvShow >= 0.7f)
        {
            int p = e.button == 0 ? Me : -1;
            if (p >= 0 && (who >> p & 1) != 0) { pressed |= 1 << p; Hover(p); e.Use(); }
        }
        if (pressed != 0) Sfx.PlayLocal(Sound.Click);
        return pressed;
    }

    /// <summary>What each player is on: white, then their own colour, one outside the other if there are more.</summary>
    void DrawFrames()
    {
        foreach (var (r, on) in tvFrames)
        {
            Pixel.Ring(r, 0f, Pixel.Line, Color.white);
            float off = Pixel.Line;
            for (int k = 0; k < Party.Most; k++)
            {
                if ((on >> k & 1) == 0) continue;
                Pixel.Ring(r, off, 8f, Pixel.Team[k]);
                off += 8f;
            }
        }
    }

    /// <summary>back: what it's filled with, if anything.</summary>
    int TvButton(Rect r, string label, int size, Color back, Color ink, int who = Everyone)
    {
        int pressed = TvHit(r, who, out int on);
        if (on != 0) tvFrames.Add((r, on));
        if (back.a > 0f) UI.Fill(r, back);
        UI.Pixels(r, label, size, ink);
        return pressed;
    }

    /// <summary>One of a few to choose from, in a window: gold if it's this one.</summary>
    int TvChoice(Rect r, string label, bool chosen, bool works = true) =>
        TvButton(r, label, 36, chosen ? Pixel.Gold : Color.clear, chosen ? Pixel.Ink : works ? Color.white : UI.Alpha(Pixel.Mist, 0.45f), works ? Everyone : 0);

    /// <summary>
    /// A game's pixel picture, t seconds in. Null: the dice. There are twelve of 60 by 45 for each, two games to a row, in the order of
    /// CoverNames.txt. A game that has none yet shows the ordinary one.
    /// </summary>
    static void Cover(Rect r, System.Type game, float t)
    {
        TvPictures();
        int n = CoverOf(game);
        if (n < 0)
        {
            if (game == null) GameArt.Dice(r, (int)(t / 3f), t % 3f);
            else GameArt.Draw(game, r, t);
            return;
        }
        int frame = (int)(t * CoverRate) % (game == null ? CoverFrames * 2 : CoverFrames);
        if (frame >= CoverFrames) frame = 0; // the dice lie still for a while
        GUI.DrawTextureWithTexCoords(r, tvCovers, CoverAt(n, frame));
    }

    /// <summary>Which of the pixel pictures is this game's, or -1. Null: the dice.</summary>
    static int CoverOf(System.Type game) => tvCovers == null || tvCoverNames == null ? -1 : System.Array.IndexOf(tvCoverNames, game == null ? "Dice" : game.Name);

    /// <summary>Where one frame of it is in tvCovers.</summary>
    static Rect CoverAt(int n, int frame)
    {
        const float W = 60f, H = 45f, In = 0.05f; // In: so that nothing of the next one shows
        float x = (n % 2 * CoverFrames + frame) * W, y = tvCovers.height - (n / 2 + 1) * H;
        return new Rect((x + In) / tvCovers.width, (y + In) / tvCovers.height, (W - In * 2f) / tvCovers.width, (H - In * 2f) / tvCovers.height);
    }

    static void TvPictures()
    {
        if (tvLines != null) return;
        tvLines = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
        tvLines.SetPixels(new[] { new Color(0, 0, 0, 0.22f), new Color(0, 0, 0, 0.10f), new Color(0, 0, 0, 0f), new Color(0, 0, 0, 0.10f) }); // from the bottom up
        tvLines.Apply();
        tvCovers = Resources.Load<Texture2D>("Den/Tv/Covers");
        var names = Resources.Load<TextAsset>("Den/Tv/CoverNames");
        if (names != null) tvCoverNames = names.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
    }

    void DrawTv()
    {
        if (tvShow <= 0f) return;
        // The picture sits a bit inside the glass, whose edge is round.
        Rect glass = den.Glass;
        float s = Mathf.Min(glass.width / TvWide, glass.height / TvHigh) * 0.965f;
        Vector2 mid = glass.center;
        GUI.matrix = Matrix4x4.TRS(new Vector3(mid.x - TvWide * s / 2f, mid.y - TvHigh * s / 2f, 0f), Quaternion.identity, new Vector3(s, s, 1f));
        TvPictures();
        tvFrames.Clear();
        for (int p = 0; p < Party.Most; p++) if (tvRow[p] >= 0) tvOn[p] = InList(RowAt(tvRow[p]), out Rect seen) ? seen : default; // the list has moved
        bool repaint = Event.current.type == EventType.Repaint;
        if (repaint)
        {
            tvSpots.Clear();
            if (rival != Rival.Bot && diceTime > 1e4f) diceTime = 0f;
        }

        TvTop(new Rect(44, 39, TvWide - 91, 57));
        TvPlayers(new Rect(38, 131, TvWide - 76, 54));
        TvFind();
        TvGames();
        TvShots();
        TvHint(new Rect(29, 864, TvWide - 58, 30));
        TvBottom(new Rect(52, 906, TvWide - 104, 132));

        if (!repaint) return;
        DrawFrames();
        tvPress = 0;
        tvMouse = Event.current.mousePosition;
        for (int p = 0; p < Party.Most; p++) // a frame that has lost what it was round goes back to the list
        {
            bool there = tvRow[p] >= 0;
            foreach (var (r, who, _) in tvSpots) there |= r == tvOn[p] && (who >> p & 1) != 0;
            if (!there) tvRow[p] = tvLast[p];
        }
        // Lines like a TV's, but for the corners, where the glass is round, and the moment it takes to come on.
        const float Corner = 34f;
        GUI.DrawTextureWithTexCoords(new Rect(Corner, 0, TvWide - Corner * 2f, TvHigh), tvLines, new Rect(0, 0, 1, TvHigh / 4f));
        for (int side = 0; side < 2; side++) GUI.DrawTextureWithTexCoords(new Rect(side * (TvWide - Corner), Corner, Corner, TvHigh - Corner * 2f), tvLines, new Rect(0, 0, 1, (TvHigh - Corner * 2f) / 4f));
        float roll = Time.unscaledTime * 0.13f % 1.3f - 0.15f;
        UI.Fill(new Rect(0, Mathf.Clamp(roll * TvHigh, 0f, TvHigh - 70f), TvWide, 70), new Color(1f, 1f, 1f, 0.018f));
        if (tvShow < 1f) UI.Fill(new Rect(-30, -30, TvWide + 60, TvHigh + 60), new Color(0.75f, 0.8f, 1f, 0.5f * (1f - tvShow)));
    }

    void TvTop(Rect r)
    {
        Pixel.Title(new Rect(r.x, r.y - 6f, 500f, r.height), "1v1 ARENA", 54, TextAnchor.MiddleLeft);

        var tabs = new Rect(r.x + 549f, r.y, r.width - 549f, r.height);
        Pixel.Window(tabs);
        float x = tabs.x + 5f, wide = (tabs.width - 10f) / 3f;
        bool Tab(string label, bool on, bool works = true)
        {
            bool hit = TvChoice(new Rect(x, tabs.y + 5f, wide, tabs.height - 10f), label, on, works) != 0;
            x += wide;
            return hit;
        }
        bool guests = rival == Rival.Online && party.Count > 1; // nobody hangs up on them by accident
        if (Tab("VS BOT", rival == Rival.Bot, !guests)) Choose(Rival.Bot);
        if (Tab("ONLINE", rival == Rival.Online)) Show(Over.Phone);
        if (Tab("SETTINGS", false)) Show(Over.Settings);
    }

    void Choose(Rival who)
    {
        if (Hosting) ReturnToMenu("");
        Invite(who);
    }

    /// <summary>Who has picked how many, with buttons to do it faster. Against the bot, how good that is.</summary>
    void TvPlayers(Rect r)
    {
        const float gap = 34f;
        float half = (r.width - gap) / 2f;
        for (int k = 0; k < 2; k++)
        {
            int p = k == 0 ? ballot.Red : ballot.Blue;
            var side = new Rect(r.x + k * (half + gap), r.y, half, r.height);
            Pixel.Window(side);
            var words = new Rect(side.x + 18, side.y, 200, side.height);
            if (p < 0)
            {
                bool bot = rival == Rival.Bot;
                UI.Pixels(words, bot ? "THE BOT" : rival == Rival.Online && party.Count > 1 ? "Free controller" : "Nobody else here yet", 36, bot ? Color.white : Pixel.Mist, TextAnchor.MiddleLeft);
                if (!bot) continue;
                float each = (side.width - 160f - 5f) / Difficulties.Length;
                for (int i = 0; i < Difficulties.Length; i++)
                {
                    if (TvChoice(new Rect(side.x + 160 + i * each, side.y + 5, each, side.height - 10), Difficulties[i], difficulty == i) == 0 || difficulty == i) continue;
                    difficulty = i;
                    NewBot(); // the better it plays, the more it has to wear
                    SaveSettings();
                }
                continue;
            }
            Pixel.Badge(new Rect(side.x, side.y, side.height, side.height), p, 26);
            words.x += side.height;
            UI.Pixels(words, $"{(p == Me ? "You: " : "")}{ballot.Picks[p].Count} picked", 36, Color.white, TextAnchor.MiddleLeft);
            if (!Mine(p)) continue;
            int only = 1 << p;
            float x = side.xMax - 6f;
            bool Small(string label, float wide)
            {
                x -= wide;
                bool hit = TvButton(new Rect(x, side.y + 6, wide, side.height - 12), label, 32, Color.white, Pixel.Navy, only) != 0;
                x -= 10f;
                return hit;
            }
            if (ballot.Two && Small("SAME AS " + (ballot.Other(p) + 1), 146f)) { ballot.Copy(p); SavePicks(p); }
            if (Small("NONE", 82f)) { ballot.Set(p, default); SavePicks(p); }
            if (Small("ALL", 66f)) { ballot.Set(p, ballot.All); SavePicks(p); }
        }
    }

    // ------------------------------------------------------------------ the games

    static readonly Rect ShotsArea = new Rect(29f, 218f, TvWide - 58f, 640f); // the shots are on the right of it, as high as the list and what's above that
    static readonly Rect ListArea = new Rect(29f, 354f, TvWide - 58f, 504f);  // the list and its scroll bar, and room for the shots
    const float RowHigh = 80f, RowStep = 92f, BarWide = 18f, BarGap = 14f, NarrowList = 640f;
    int Rows => tvList.Length + 1;
    float ScrollMost => Mathf.Max(0f, Rows * RowStep - (RowStep - RowHigh) + 6f - ListArea.height); // 6: the dark edge below the last
    float ListWide => Mathf.Lerp(ListArea.width - BarGap - BarWide, NarrowList, Mathf.SmoothStep(0f, 1f, tvOpen));

    Rect RowAt(int row) => new Rect(ListArea.x, ListArea.y + row * RowStep - tvScroll, ListWide, RowHigh);

    /// <summary>seen: what there is to see of a row. False if that's too little to do anything with.</summary>
    static bool InList(Rect row, out Rect seen)
    {
        seen = Rect.MinMaxRect(row.xMin, Mathf.Max(row.yMin, ListArea.yMin), row.xMax, Mathf.Min(row.yMax, ListArea.yMax));
        return seen.height >= RowHigh * 0.3f;
    }

    /// <summary>Scrolls just far enough to show a row and the ones next to it.</summary>
    void Reveal(int row)
    {
        float top = row * RowStep;
        tvScrollTo = Mathf.Clamp(Mathf.Clamp(tvScrollTo, top + RowHigh + RowStep - ListArea.height, top - RowStep), 0f, ScrollMost);
    }

    /// <summary>The list glides, and the window next to it opens as soon as somebody is on a game.</summary>
    void ListStep(float dt)
    {
        tvScroll = Mathf.Abs(tvScrollTo - tvScroll) < 0.5f ? tvScrollTo : Mathf.Lerp(tvScroll, tvScrollTo, 1f - Mathf.Exp(-18f * dt));
        int game = GameAt(tvRow[tvLead]);
        if ((Looking || tvSpeller >= 0) && tvRow[tvLead] < 0 && FirstFound > 0) game = tvList[0]; // what they're about to find
        tvOpen = Mathf.MoveTowards(tvOpen, game >= 0 ? 1f : 0f, dt * 6f);
        if (game >= 0 && game != tvShown) { tvShown = game; tvSince = Time.unscaledTime; }
        // Not while they only run past it: unpacking a picture takes a moment.
        if (tvShown < 0 || tvLoaded == tvShown || Time.unscaledTime - tvSince < 0.12f) return;
        ForgetShots();
        string name = ScenarioTypes[tvShown].Name;
        tvShots = Highlights.LoadShots(name);
        if (tvShots == null) tvReel = Highlights.Load(name);
        tvLoaded = tvShown;
        tvSince = Time.unscaledTime;
    }

    void ForgetShots()
    {
        if (tvShots != null) Destroy(tvShots);
        if (tvReel != null) Destroy(tvReel);
        tvShots = tvReel = null;
        tvLoaded = -1;
    }

    /// <summary>A row per game, after one that picks them all, or all that they've narrowed it down to.</summary>
    void TvGames()
    {
        const float rim = 4f, vote = 40f;
        var e = Event.current;
        bool repaint = e.type == EventType.Repaint;
        if (e.type == EventType.ScrollWheel && over == Over.None && ListArea.Contains(e.mousePosition))
        {
            tvScrollTo = Mathf.Clamp(tvScrollTo + Mathf.Clamp(e.delta.y, -3f, 3f) * RowStep * 0.5f, 0f, ScrollMost);
            tvWheel = Time.unscaledTime + 0.4f;
            e.Use();
        }
        int mine = 0;
        for (int p = 0; p < Party.Most; p++) if (Mine(p) && (p == ballot.Red || p == ballot.Blue)) mine |= 1 << p;

        for (int row = 0; row < Rows; row++)
        {
            var bar = RowAt(row);
            if (bar.yMax + 6f <= ListArea.y || bar.y >= ListArea.yMax) continue;
            int i = GameAt(row);
            var type = i < 0 ? null : ScenarioTypes[i];
            var bang = new Rect(bar.xMax - 58f, bar.center.y - 20f, 40f, 40f);
            var heart = new Rect(bang.x - 50f, bang.y, 40f, 40f);
            bool there = InList(bar, out Rect seen), ask = false, like = false;
            int on = 0;
            if (there)
            {
                if (i >= 0 && InList(bang, out _) && TvAsk(Pixel.Grow(bang, 5f), out ask)) Explain(i); // before the row, which is under it
                if (i >= 0 && InList(heart, out _) && TvAsk(Pixel.Grow(heart, 5f), out like)) FlipFavorite(i);
                int hit = TvHit(seen, mine, out on, row);
                for (int p = 0; p < Party.Most; p++)
                {
                    if ((hit >> p & 1) == 0) continue;
                    if (tvListed.Empty) { ShowAll(p); break; }
                    var had = ballot.Picks[p];
                    if (i >= 0) ballot.Flip(p, i); else ballot.Set(p, tvListed.Without(had).Empty ? had.Without(tvListed) : had | tvListed);
                    SavePicks(p);
                }
            }
            if (!repaint) continue;
            if (on != 0) tvFrames.Add((seen, on));

            GUI.BeginClip(new Rect(ListArea.x, ListArea.y, bar.width, ListArea.height)); // from here on it's all inside of this
            bar.position -= ListArea.position;
            bang.position -= ListArea.position;
            heart.position -= ListArea.position;
            bool one = i >= 0 && ballot.Has(ballot.Red, i), two = i >= 0 && ballot.Has(ballot.Blue, i), both = one && (two || !ballot.Two), any = one || two;
            // Gold: it's on. Blue, with a number that blinks: the other player hasn't said yes.
            UI.Fill(new Rect(bar.x, bar.y + 6f, bar.width, bar.height), Pixel.Ink);
            UI.Fill(bar, both ? Pixel.Gold : any ? Pixel.Blue : Pixel.Night);
            var picture = new Rect(bar.x + rim, bar.y + rim, (bar.height - rim * 2f) / 0.75f, bar.height - rim * 2f);
            if (i < 0) diceTime += Time.unscaledDeltaTime;
            else if (on != 0 || both) pictureTime[i] += Time.unscaledDeltaTime * (on != 0 ? 1f : 0.35f);
            Cover(picture, type, i < 0 ? diceTime : pictureTime[i]);
            if (i >= 0 && !any && on == 0) UI.Fill(picture, new Color(0.06f, 0.04f, 0.20f, 0.25f));
            int tier = i < 0 ? -1 : GameFacts.TierOf(type.Name);
            if (tier >= 0) Pixel.Bars(new Rect(picture.x + 3f, picture.yMax - 31f, 28f, 28f), tier);
            var name = new Rect(picture.xMax + 22f, bar.y, bar.width, bar.height);
            string called = i >= 0 ? GameName(type) : ListName();
            float room = NarrowList - (name.x - bar.x) - 226f; // up to the votes, also while the list is wide: the lettering doesn't change
            int size = i < 0 ? 44 : Mathf.Min(44, Mathf.FloorToInt(44f * room / UI.MeasurePixels(called, 44)));
            UI.Pixels(name, called, size, both ? Pixel.Ink : Color.white, TextAnchor.MiddleLeft);
            if (i >= 0)
            {
                Pixel.Ring(bang, 0f, 3f, ask ? Color.white : Pixel.Ink);
                UI.Fill(bang, ask ? Pixel.Gold : Pixel.Navy);
                Pixel.Bang(bang.center, 26f, ask ? Pixel.Ink : Pixel.Gold);
                bool liked = IsFavorite(i);
                Pixel.Suit(heart.center, 36f, 0, like ? Color.white : both ? Pixel.Ink : Pixel.Mist); // its edge
                Pixel.Suit(heart.center, 26f, 0, liked ? Pixel.Red : both ? Pixel.Gold : any ? Pixel.Blue : Pixel.Night); // empty until it's a favorite
                void Vote(float x, int p)
                {
                    var at = new Rect(x, bar.center.y - vote / 2f, vote, vote);
                    Pixel.Ring(at, 0f, 4f, Color.white);
                    Pixel.Badge(at, p, 22);
                }
                if (both || Pixel.Tick(0.8f))
                {
                    if (one) Vote(heart.x - 104f, ballot.Red);
                    if (two) Vote(heart.x - 52f, ballot.Blue);
                }
            }
            GUI.EndClip();
        }
        ScrollBar(new Rect(ListArea.x + ListWide + BarGap, ListArea.y, BarWide, ListArea.height));
        if (!repaint) return;

        // Somebody whose row has scrolled away: which way it is.
        for (int p = 0; p < Party.Most; p++)
        {
            if (!Mine(p) || tvRow[p] < 0 || InList(RowAt(tvRow[p]), out _)) continue;
            bool up = RowAt(tvRow[p]).center.y < ListArea.center.y;
            var tag = new Rect(ListArea.x + ListWide - 250f + p * 110f, up ? ListArea.y + 4f : ListArea.yMax - 40f, 90f, 36f);
            Pixel.Ring(tag, 0f, 4f, Color.white);
            UI.Fill(tag, Pixel.Team[p]);
            UI.Blocks(new Rect(tag.x, tag.y, 50f, tag.height), (p + 1).ToString(), 20, Color.white);
            Pixel.Arrow(new Vector2(tag.xMax - 28f, tag.center.y), 24f, up ? 0 : 2, Color.white);
        }
    }

    /// <summary>Where they are in the list. The games that are on are marked next to it: gold, or white and blinking if only one player wants it.</summary>
    void ScrollBar(Rect r)
    {
        var e = Event.current;
        float all = ListArea.height + ScrollMost, high = r.height * ListArea.height / all;
        if (e.rawType == EventType.MouseUp) tvDrag = false;
        bool grab = e.type == EventType.MouseDown && e.button == 0 && over == Over.None && tvShow >= 0.7f && Pixel.Grow(r, 6f).Contains(e.mousePosition);
        if (grab) tvDrag = true;
        if (grab || tvDrag && e.type == EventType.MouseDrag)
        {
            tvScrollTo = Mathf.Clamp((e.mousePosition.y - r.y - high / 2f) / r.height * all, 0f, ScrollMost);
            e.Use();
        }
        if (e.type != EventType.Repaint) return;
        UI.Fill(Pixel.Grow(r, 4f), Pixel.Ink);
        UI.Fill(r, Pixel.Night);
        UI.Fill(new Rect(r.x, r.y + r.height * tvScroll / all, r.width, high), tvDrag ? Color.white : Pixel.Mist);
        for (int row = 1; row < Rows; row++)
        {
            int i = GameAt(row);
            bool one = ballot.Has(ballot.Red, i), two = ballot.Has(ballot.Blue, i), both = one && (two || !ballot.Two);
            if (both || (one || two) && Pixel.Tick(0.8f)) UI.Fill(new Rect(r.x + 5f, r.y + r.height * ((row + 0.5f) * RowStep - 9f) / all, r.width - 10f, 4f), both ? Pixel.Gold : Color.white);
        }
    }

    /// <summary>
    /// The window next to the list: the name of the game they're on, one shot large and all four small. The shots are from the latest round of it
    /// that was played here. If there's only what the TVs show of it, bits of that; if it was never played, its menu picture at four moments.
    /// </summary>
    void TvShots()
    {
        if (Event.current.type != EventType.Repaint || tvShown < 0) return;
        const int count = Highlights.Shots;
        const float pad = 12f, stay = 2.4f, shape = (float)Highlights.ShotHigh / Highlights.ShotWide;
        var r = ShotsArea;
        r.xMin += ListWide + BarGap + BarWide + 26f;
        if (r.width < 30f) return;
        Pixel.Window(r);
        if (tvOpen < 1f) return;
        var type = ScenarioTypes[tvShown];
        string name = GameName(type).ToUpperInvariant();
        float wide = r.width - pad * 2f, x = r.x + pad, t = Time.unscaledTime - tvSince;
        Pixel.Title(new Rect(x, r.y + 8f, wide, 48f), name, Pixel.Fitting(name, wide - 20f, 34));

        void Shot(Rect at, int k, float into)
        {
            UI.Fill(at, Pixel.Night);
            if (tvLoaded != tvShown) return; // in a moment
            if (tvShots != null)
            {
                float near = 0.98f - 0.05f * into / stay; // it slowly comes closer
                GUI.DrawTextureWithTexCoords(at, tvShots, new Rect(k % 2 * 0.5f + (1f - near) * 0.25f, (1 - k / 2) * 0.5f + (1f - near) * 0.25f, near * 0.5f, near * 0.5f));
            }
            else if (tvReel != null)
            {
                var part = Highlights.At(tvReel, Highlights.Long(tvReel) * k / count + into);
                float cut = part.height * (1f - shape / 0.75f); // the TVs are less wide
                GUI.DrawTextureWithTexCoords(at, tvReel, new Rect(part.x, part.y + cut / 2f, part.width, part.height - cut));
            }
            else GameArt.Draw(type, at, k * 1.7f + into);
        }

        int now = (int)(t / stay) % count;
        var large = new Rect(x, r.y + 62f, wide, Mathf.Round(wide * shape));
        Shot(large, now, t % stay);
        int tier = GameFacts.TierOf(type.Name);
        if (tier >= 0) // what kind of game it is, and how complex, along the bottom of the shot
        {
            const float foot = 44f;
            var facts = new Rect(large.x, large.yMax - foot, wide, foot);
            string much = GameFacts.Tiers[tier];
            float across = UI.MeasurePixels(much, 34);
            UI.Fill(facts, UI.Alpha(Pixel.Ink, 0.75f));
            UI.Pixels(new Rect(facts.x + 14f, facts.y, wide, foot), GameFacts.Genres[(int)GameFacts.GenreOf(type.Name)], 34, Color.white, TextAnchor.MiddleLeft);
            UI.Pixels(new Rect(facts.xMax - 14f - across, facts.y, across, foot), much, 34, Pixel.Gold, TextAnchor.MiddleRight);
            Pixel.Bars(new Rect(facts.xMax - 22f - across - 36f, facts.y + 4f, 36f, 36f), tier);
        }
        Pixel.Ring(large, 0f, 4f, Pixel.Ink);
        float each = (wide - pad * (count - 1)) / count, below = large.yMax + pad + 2f;
        for (int k = 0; k < count; k++)
        {
            var small = new Rect(x + k * (each + pad), below, each, Mathf.Round(each * shape));
            Shot(small, k, 0f);
            if (k != now) UI.Fill(small, UI.Alpha(Pixel.Ink, 0.35f));
            Pixel.Ring(small, 0f, 4f, k == now ? Pixel.Gold : Pixel.Ink);
        }
        below += Mathf.Round(each * shape) + 4f;
        string line = GameArt.Tagline(type);
        UI.Pixels(new Rect(x, below, wide, r.yMax - below), line, Mathf.Min(38, Mathf.FloorToInt(38f * wide / UI.MeasurePixels(line, 38))), Color.white);
    }

    // ------------------------------------------------------------------ what a game is about

    Scenario explained; // only for its words: it is never switched on, so it has no world and does nothing

    /// <summary>The ! on a game. Only for the mouse: keys have a button of their own, or there would be twice as much to walk past.</summary>
    bool TvAsk(Rect r, out bool lit)
    {
        var e = Event.current;
        lit = over == Over.None && r.Contains(e.mousePosition);
        if (!lit || e.type != EventType.MouseDown || e.button > 1 || tvShow < 0.7f) return false;
        e.Use();
        Sfx.PlayLocal(Sound.Click);
        return true;
    }

    void TvHint(Rect r)
    {
        if (FindHint() is string find) { Pixel.Say(r, find, 28, Color.white); return; }
        string keys = UI.Colored(Controls.OnPad ? "Y" : "Q", Pixel.Gold);
        bool click = !Controls.OnPad;
        Pixel.Say(r, $"{(click ? $"Click {UI.Colored("!", Pixel.Gold)} or press" : "Press")} {keys} to see how a game works. {UI.Colored(Controls.OnPad ? "X" : "F", Pixel.Gold)} makes it a favorite", 28, Color.white);
    }

    void Explain(int game)
    {
        if (explained != null) Destroy(explained.gameObject);
        var type = ScenarioTypes[game];
        var go = new GameObject("Info: " + type.Name);
        go.SetActive(false);
        explained = (Scenario)go.AddComponent(type);
        Show(Over.Info);
    }

    /// <summary>Called every frame: however the window was closed, what it was about goes too.</summary>
    void ForgetInfo()
    {
        if (explained == null || InDen && over == Over.Info) return;
        Destroy(explained.gameObject);
        explained = null;
    }

    void DrawInfo()
    {
        if (explained == null) return;
        var bar = DrawGameCard(about: explained);
        if (Pixel.Button(bar, "BACK", 56)) Show(Over.None);
        UI.Fit(1f); // back to full size
    }

    // ------------------------------------------------------------------ the match

    void TvBottom(Rect r)
    {
        // First to how many.
        const float left = 294f, line = 58f;
        var goal = new Rect(r.x, r.y, left, line);
        Pixel.Window(goal);
        UI.Pixels(new Rect(goal.x + 16, goal.y, 120, line), "First to", 36, Color.white, TextAnchor.MiddleLeft);
        bool ours = Mine(ballot.Red); // it's up to the first player
        int first = ours ? Everyone : 0, wins = winScore, to = FirstTo(ballot.Red);
        var sign = ours ? Color.white : UI.Alpha(Pixel.Mist, 0.45f);
        Rect less = new Rect(goal.x + 134, goal.y + 5, 50, line - 10), more = new Rect(goal.xMax - 55, goal.y + 5, 50, line - 10);
        if (TvButton(less, "", 26, Color.clear, sign, first) != 0) wins -= WinScoreStep;
        if (TvButton(more, "", 26, Color.clear, sign, first) != 0) wins += WinScoreStep;
        UI.Blocks(less, "-", 26, sign);
        UI.Blocks(more, "+", 26, sign);
        UI.Blocks(new Rect(less.xMax, goal.y, more.x - less.xMax, line), to.ToString(), 26, Pixel.Gold);
        wins = Mathf.Clamp(wins, MinWinScore, MaxWinScore);
        if (wins != winScore) { winScore = wins; SaveSettings(); }
        var rise = new Rect(r.x, r.yMax - line, 94f, line);
        Pixel.Window(rise);
        int up = TvButton(rise, "GET UP", 36, Color.clear, Color.white);
        for (int p = 0; p < Party.Most; p++) if ((up >> p & 1) != 0) party.Guests[p].StandUp();

        // Whether the Handoff may turn up: up to the first player as well.
        var wild = new Rect(rise.xMax + 20f, rise.y, left - rise.width - 20f, line);
        Pixel.Window(wild);
        if (TvButton(wild, "", 36, Color.clear, sign, first) != 0) { wildcards = !wildcards; SaveSettings(); }
        bool may = Wildcards(ballot.Red);
        UI.Pixels(new Rect(wild.x + 10, wild.y, 110, line), "Handoff", 36, Color.white, TextAnchor.MiddleLeft);
        UI.Pixels(new Rect(wild.xMax - 60, wild.y, 50, line), may ? "ON" : "OFF", 36, may ? Pixel.Gold : Pixel.Mist, TextAnchor.MiddleRight);

        // Do they agree?
        string why = WhyNot();
        var says_ = new Rect(goal.xMax + 31, r.y, r.width - left - 290f - 62f, r.height);
        Pixel.Window(says_);
        int n = ballot.Both.Count;
        string says = why ?? (ballot.Two ? WhoIsReady() : "Ready!"), more_ = null;
        if (why == null) more_ = $"{(n == ScenarioTypes.Length ? "All games" : n == 1 ? OnlyGame() : n + " games")}: {Den.Sim.Catalogue.Money(Den.Sim.Savings.Prize(n, ScenarioTypes.Length, to))} to win";
        else if (ballot.Two && !ballot.Apart.Empty) more_ = "Blinking games have one vote";
        float room = says_.width - 48f;
        var line1 = new Rect(says_.x + 24, says_.y + (more_ == null ? 38 : 14), room, 56);
        UI.Pixels(line1, says, Mathf.Min(47, Mathf.FloorToInt(47f * room / UI.MeasurePixels(says, 47))), Color.white, TextAnchor.MiddleLeft);
        if (more_ != null) UI.Pixels(new Rect(says_.x + 24, says_.y + 70, room, 46), more_, 35, Pixel.Gold, TextAnchor.MiddleLeft);

        var go = new Rect(says_.xMax + 31, r.y, 290f, r.height);
        tvGo = go;
        TvReady(go, why == null);
    }

    string OnlyGame()
    {
        for (int i = 0; i < ScenarioTypes.Length; i++) if (ballot.Both.Has(i)) return GameName(ScenarioTypes[i]);
        return "";
    }
}
