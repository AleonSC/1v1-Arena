using System.Collections;
using System.Collections.Generic;
using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The menu on the TV: who plays, to how many, and which games. Both players choose at the same time, each with a frame in
/// their own colour, and every game shows who has picked it: a red 1 and a blue 2, or whichever two of the four sit at this TV.
/// Gold means both have. START only works once they've picked exactly the same games. Against the bot there's nobody to agree with.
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

    readonly List<(Rect r, int who)> tvSpots = new List<(Rect, int)>();
    readonly Rect[] tvOn = new Rect[Party.Most];         // what each player's frame is round
    readonly float[] tvHold = new float[Party.Most];     // until a held key moves it again
    readonly float[] pictureTime = new float[ScenarioTypes.Length];
    readonly Rect[] tvTiles = new Rect[ScenarioTypes.Length]; // where each game is
    int tvPress;                                // players who pressed Action since the last drawing
    float tvShow, diceTime;
    Vector2 tvMouse;
    readonly List<(Rect r, int on, bool game)> tvFrames = new List<(Rect, int, bool)>(); // drawn last, over everything
    int tvNameSize;                             // the largest that every game's name fits its tile in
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
            else if (phase != Phase.Result && game != null)
            {
                // The window before the next round opens from black: nobody sees that this takes a moment. A round they walked out of doesn't count.
                if (phase == Phase.Briefing || phase == Phase.MatchOver) film.Keep(game); else film.Drop();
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
        if (tvShow < 0.7f || over != Over.None)
        {
            tvPress = 0;
            if (over == Over.Info && Controls.InfoPressed(-1)) Show(Over.None);
            return;
        }
        for (int p = 0; p < Party.Most; p++)
        {
            if (!Mine(p)) continue;
            int who = Devices(p);
            if (Controls.LocalPressed(who, Controls.Action)) tvPress |= 1 << p;
            int game = Controls.InfoPressed(who) ? System.Array.IndexOf(tvTiles, tvOn[p]) : -1;
            if (game >= 0) { Explain(game); return; }
            for (int way = Controls.Up; way <= Controls.Right; way++)
            {
                if (Controls.LocalPressed(who, way)) { tvHold[p] = 0.36f; TvMove(p, way); }
                else if (Controls.LocalHeld(who, way) && (tvHold[p] -= dt) <= 0f) { tvHold[p] = 0.10f; TvMove(p, way); }
            }
        }
    }

    /// <summary>To the nearest thing that way.</summary>
    void TvMove(int p, int way)
    {
        Vector2 to = way == Controls.Up ? Vector2.down : way == Controls.Down ? Vector2.up : way == Controls.Left ? Vector2.left : Vector2.right; // y runs down here
        Rect from = tvOn[p], best = from;
        float least = float.MaxValue;
        foreach (var (r, who) in tvSpots)
        {
            if ((who >> p & 1) == 0 || r == from) continue;
            Vector2 off = r.center - from.center;
            float ahead = Vector2.Dot(off, to);
            float edge = to.x != 0f ? (to.x > 0f ? r.xMin - from.xMax : from.xMin - r.xMax) : to.y > 0f ? r.yMin - from.yMax : from.yMin - r.yMax;
            if (edge < -2f || ahead <= 0f) continue;
            float aside = to.x != 0f ? Mathf.Max(0f, Mathf.Max(r.yMin - from.yMax, from.yMin - r.yMax)) : Mathf.Max(0f, Mathf.Max(r.xMin - from.xMax, from.xMin - r.xMax));
            if (to.x != 0f && aside > 1f) continue; // left and right stay in their row
            float cost = edge + aside * 3f + Mathf.Abs(to.x != 0f ? off.y : off.x) * 0.3f;
            if (cost < least) { least = cost; best = r; }
        }
        if (best == from) return;
        tvOn[p] = best;
        Sfx.PlayLocal(Sound.Click, 0.35f, p == 0 ? 1.2f : 1.5f);
    }

    /// <summary>Something on the TV that can be pressed. who: which players may, one bit each. on: whose frames are round it. Returns who pressed it.</summary>
    int TvHit(Rect r, int who, out int on)
    {
        on = 0;
        var e = Event.current;
        int pressed = 0;
        bool over_ = r.Contains(e.mousePosition) && over == Over.None;
        if (e.type == EventType.Repaint)
        {
            tvSpots.Add((r, who));
            if (over_ && (who >> Me & 1) != 0 && (e.mousePosition - tvMouse).sqrMagnitude > 4f) tvOn[Me] = r;
        }
        for (int p = 0; p < Party.Most; p++)
        {
            if ((who >> p & 1) == 0 || !Mine(p)) continue;
            if (tvOn[p] == r) on |= 1 << p;
            if (e.type == EventType.Layout && (tvPress >> p & 1) != 0 && tvOn[p] == r) { tvPress &= ~(1 << p); pressed |= 1 << p; }
        }
        if (e.type == EventType.MouseDown && over_ && tvShow >= 0.7f)
        {
            int p = e.button == 0 ? Me : e.button == 1 && rival == Rival.Friend ? 1 : -1; // two hands on one mouse: the right button is player 2's
            if (p >= 0 && (who >> p & 1) != 0) { pressed |= 1 << p; tvOn[p] = r; e.Use(); }
        }
        if (pressed != 0) Sfx.PlayLocal(Sound.Click);
        return pressed;
    }

    /// <summary>What each player is on: white, then their own colour, one outside the other if there are more. Over a game an arrow hops as well.</summary>
    void DrawFrames()
    {
        foreach (var (r, on, game) in tvFrames)
        {
            Pixel.Ring(r, 0f, Pixel.Line, Color.white);
            float off = Pixel.Line;
            for (int k = 0; k < Party.Most; k++)
            {
                if ((on >> k & 1) == 0) continue;
                Pixel.Ring(r, off, 8f, Pixel.Team[k]);
                off += 8f;
            }
            if (!game) continue;
            float top = r.y + (Pixel.Tick(0.7f) ? 9f : 18f);
            for (int pass = 0; pass < 2; pass++)
                for (int row = 0; row < 4; row++) // it gets narrower downwards, a step at a time
                {
                    float half = 16f - 4f * row, edge = pass == 0 ? 4f : 0f;
                    UI.Fill(new Rect(r.center.x - half - edge, top + row * 7f - edge, (half + edge) * 2f, 7f + edge * 2f), pass == 0 ? Pixel.Ink : Color.white);
                }
        }
    }

    /// <summary>back: what it's filled with, if anything.</summary>
    int TvButton(Rect r, string label, int size, Color back, Color ink, int who = Everyone)
    {
        int pressed = TvHit(r, who, out int on);
        if (on != 0) tvFrames.Add((r, on, false));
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
        bool repaint = Event.current.type == EventType.Repaint;
        if (repaint)
        {
            tvSpots.Clear();
            if (rival != Rival.Bot && diceTime > 1e4f) diceTime = 0f;
        }

        TvTop(new Rect(44, 39, TvWide - 91, 57));
        TvPlayers(new Rect(38, 131, TvWide - 76, 54));
        TvGames(new Rect(29, 218, TvWide - 58, 640));
        TvHint(new Rect(29, 864, TvWide - 58, 30));
        TvBottom(new Rect(52, 906, TvWide - 104, 132));

        if (!repaint) return;
        DrawFrames();
        tvPress = 0;
        tvMouse = Event.current.mousePosition;
        for (int p = 0; p < Party.Most; p++) // a frame that has lost what it was round goes to the first game
        {
            bool there = false;
            foreach (var (r, who) in tvSpots) there |= r == tvOn[p] && (who >> p & 1) != 0;
            if (!there) tvOn[p] = tvFirst;
        }
        // Lines like a TV's, but for the corners, where the glass is round, and the moment it takes to come on.
        const float Corner = 34f;
        GUI.DrawTextureWithTexCoords(new Rect(Corner, 0, TvWide - Corner * 2f, TvHigh), tvLines, new Rect(0, 0, 1, TvHigh / 4f));
        for (int side = 0; side < 2; side++) GUI.DrawTextureWithTexCoords(new Rect(side * (TvWide - Corner), Corner, Corner, TvHigh - Corner * 2f), tvLines, new Rect(0, 0, 1, (TvHigh - Corner * 2f) / 4f));
        float roll = Time.unscaledTime * 0.13f % 1.3f - 0.15f;
        UI.Fill(new Rect(0, Mathf.Clamp(roll * TvHigh, 0f, TvHigh - 70f), TvWide, 70), new Color(1f, 1f, 1f, 0.018f));
        if (tvShow < 1f) UI.Fill(new Rect(-30, -30, TvWide + 60, TvHigh + 60), new Color(0.75f, 0.8f, 1f, 0.5f * (1f - tvShow)));
    }

    Rect tvFirst;

    void TvTop(Rect r)
    {
        Pixel.Title(new Rect(r.x, r.y - 6f, 500f, r.height), "1v1 ARENA", 54, TextAnchor.MiddleLeft);

        var tabs = new Rect(r.x + 549f, r.y, r.width - 549f, r.height);
        Pixel.Window(tabs);
        float x = tabs.x + 5f, wide = (tabs.width - 10f) / 4f;
        bool Tab(string label, bool on, bool works = true)
        {
            bool hit = TvChoice(new Rect(x, tabs.y + 5f, wide, tabs.height - 10f), label, on, works) != 0;
            x += wide;
            return hit;
        }
        bool guests = rival == Rival.Online && party.Count > 1; // nobody hangs up on them by accident
        if (Tab("2 PLAYERS", rival == Rival.Friend, !guests)) Choose(Rival.Friend);
        if (Tab("VS BOT", rival == Rival.Bot, !guests)) Choose(Rival.Bot);
        if (Tab("ONLINE", rival == Rival.Online)) Show(Over.Phone);
        if (Tab("SETTINGS", false)) Show(Over.Settings);
    }

    void Choose(Rival who)
    {
        if (Hosting) ReturnToMenu("");
        firstSeen = true;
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
            UI.Pixels(words, $"{(p == Me && rival != Rival.Friend ? "You: " : "")}{Ballot.Count(ballot.Picks[p])} picked", 36, Color.white, TextAnchor.MiddleLeft);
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
            if (Small("NONE", 82f)) { ballot.Set(p, 0ul); SavePicks(p); }
            if (Small("ALL", 66f)) { ballot.Set(p, ballot.All); SavePicks(p); }
        }
    }

    /// <summary>A tile per game, after one that picks them all.</summary>
    void TvGames(Rect r)
    {
        const float across = 6f, down = 14f, rim = 4f, label = 33f;
        int count = ScenarioTypes.Length, columns = 8, rows;
        float wide, high;
        do // as large as they can be
        {
            columns++;
            rows = (count + columns) / columns;
            wide = (r.width - across * (columns - 1)) / columns;
            high = rim + (wide - rim * 2f) * 0.75f + label;
        }
        while (high * rows + down * (rows - 1) > r.height);
        Rect Cell(int i) => new Rect(r.x + i % columns * (wide + across), r.y + i / columns * (high + down), wide, high);
        Rect Picture(Rect tile) => new Rect(tile.x + rim, tile.y + rim, tile.width - rim * 2f, tile.height - rim - label);
        Rect Under(Rect tile) => new Rect(tile.x, tile.yMax - label, tile.width, label);
        bool repaint = Event.current.type == EventType.Repaint;
        int mine = 0;
        for (int p = 0; p < Party.Most; p++) if (Mine(p) && (p == ballot.Red || p == ballot.Blue)) mine |= 1 << p;
        if (tvNameSize == 0)
        {
            tvNameSize = 26;
            foreach (var type in ScenarioTypes) tvNameSize = Mathf.Min(tvNameSize, Mathf.FloorToInt(26f * (wide - 8f) / UI.MeasurePixels(GameName(type), 26)));
        }

        var first = Cell(0);
        tvFirst = first;
        int hit = TvHit(first, mine, out int on);
        for (int p = 0; p < Party.Most; p++)
            if ((hit >> p & 1) != 0) { ballot.Set(p, ballot.Picks[p] == ballot.All ? 0ul : ballot.All); SavePicks(p); }
        if (repaint)
        {
            diceTime += Time.unscaledDeltaTime;
            if (on != 0) tvFrames.Add((first, on, true));
            UI.Fill(new Rect(first.x, first.y + 6f, first.width, first.height), Pixel.Ink);
            UI.Fill(first, Pixel.Night);
            Cover(Picture(first), null, diceTime);
            UI.Pixels(Under(first), "All games", tvNameSize, Color.white);
        }

        for (int i = 0; i < count; i++)
        {
            var type = ScenarioTypes[i];
            var tile = Cell(i + 1);
            var picture = Picture(tile);
            var bang = new Rect(picture.xMax - 32f, picture.yMax - 32f, 28f, 28f);
            bool ask = TvAsk(Pixel.Grow(bang, 4f), out bool lit_); // before the tile, which is under it
            if (ask) Explain(i);
            hit = TvHit(tile, mine, out on);
            for (int p = 0; p < Party.Most; p++) if ((hit >> p & 1) != 0) { ballot.Flip(p, i); SavePicks(p); }
            if (!repaint) continue;
            tvTiles[i] = tile;
            bool one = ballot.Has(ballot.Red, i), two = ballot.Has(ballot.Blue, i), both = one && (two || !ballot.Two), any = one || two;
            if (on != 0) tvFrames.Add((tile, on, true));
            // Gold: it's on. Blue, with a number that blinks: the other player hasn't said yes.
            UI.Fill(new Rect(tile.x, tile.y + 6f, tile.width, tile.height), Pixel.Ink);
            UI.Fill(tile, both ? Pixel.Gold : any ? Pixel.Blue : Pixel.Night);
            if (on != 0 || both) pictureTime[i] += Time.unscaledDeltaTime * (on != 0 ? 1f : 0.35f);
            Cover(picture, type, pictureTime[i]);
            if (!any && on == 0) UI.Fill(picture, new Color(0.06f, 0.04f, 0.20f, 0.25f));
            UI.Pixels(Under(tile), GameName(type), tvNameSize, both ? Pixel.Ink : Color.white);
            Pixel.Ring(bang, 0f, 3f, lit_ ? Color.white : Pixel.Ink);
            UI.Fill(bang, lit_ ? Pixel.Gold : Pixel.Navy);
            Pixel.Bang(bang.center, 20f, lit_ ? Pixel.Ink : Pixel.Gold);
            if (!both && !Pixel.Tick(0.8f)) continue;
            const float size = 32f, off = 8f;
            void Vote(float x, int p)
            {
                var at = new Rect(x, tile.y + off, size, size);
                Pixel.Ring(at, 0f, 4f, Color.white);
                Pixel.Badge(at, p, 18);
            }
            if (one) Vote(tile.x + off, ballot.Red);
            if (two) Vote(tile.xMax - off - size, ballot.Blue);
        }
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
        string Key(int p) => Controls.WalksOnPad(Devices(p)) ? "Y" : Devices(p) == 1 ? "Right Shift" : "Q";
        string keys = rival == Rival.Friend ? $"{UI.Colored(Key(0), Tint(0))} / {UI.Colored(Key(1), Tint(1))}" : UI.Colored(Key(Me), Pixel.Gold);
        Pixel.Say(r, $"Click {UI.Colored("!", Pixel.Gold)} or press {keys} to see how a game works", 28, Color.white);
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
        Controls.Alone = rival != Rival.Friend; // the keys it shows are those for the match they're setting up
        try
        {
            var bar = DrawGameCard(about: explained);
            if (Pixel.Button(bar, "BACK", 56)) Show(Over.None);
        }
        finally { Controls.Alone = false; }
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
        int n = Ballot.Count(ballot.Both);
        string says = why ?? (ballot.Two ? "You both agree!" : "Ready!"), more_ = null;
        if (why == null) more_ = $"{(n == ScenarioTypes.Length ? "All games" : n == 1 ? OnlyGame() : n + " games")}: {Den.Sim.Catalogue.Money(Den.Sim.Savings.Prize(n, ScenarioTypes.Length))} to win";
        else if (ballot.Two && ballot.Apart != 0) more_ = "Blinking games have one vote";
        float room = says_.width - 48f;
        var line1 = new Rect(says_.x + 24, says_.y + (more_ == null ? 38 : 14), room, 56);
        UI.Pixels(line1, says, Mathf.Min(47, Mathf.FloorToInt(47f * room / UI.MeasurePixels(says, 47))), Color.white, TextAnchor.MiddleLeft);
        if (more_ != null) UI.Pixels(new Rect(says_.x + 24, says_.y + 70, room, 46), more_, 35, Pixel.Gold, TextAnchor.MiddleLeft);

        var go = new Rect(says_.xMax + 31, r.y, 290f, r.height);
        int hit = TvHit(go, Everyone, out int on);
        if (on != 0) tvFrames.Add((go, on, false));
        UI.Fill(go, why != null ? Pixel.Plum : Pixel.Tick(1f) ? Pixel.Gold : Color.Lerp(Pixel.Gold, Color.white, 0.45f));
        Pixel.Edge(go);
        UI.Blocks(go, "START", 42, why == null ? Pixel.Ink : Pixel.Mist);
        if (hit != 0) TryStart();
    }

    string OnlyGame()
    {
        for (int i = 0; i < ScenarioTypes.Length; i++) if ((ballot.Both >> i & 1ul) != 0) return GameName(ScenarioTypes[i]);
        return "";
    }
}
