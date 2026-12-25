using System.Collections.Generic;
using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The menu on the TV: who plays, to how many, and which games. Both players choose at the same time, each with a frame in
/// their own colour, and every game shows who has picked it: a red 1 and a blue 2, or whichever two of the four sit at this TV.
/// Gold means both have. START only works once they've picked exactly the same games. Against the bot there's nobody to agree with.
///
/// It is drawn on the glass, wherever that is on the screen, on a picture of 1440 by 1080.
/// </summary>
public partial class GameManager
{
    const float TvWide = 1440f, TvHigh = 1080f;
    const int Everyone = (1 << Party.Most) - 1;

    readonly List<(Rect r, int who)> tvSpots = new List<(Rect, int)>();
    readonly Rect[] tvOn = new Rect[Party.Most];         // what each player's frame is round
    readonly float[] tvHold = new float[Party.Most];     // until a held key moves it again
    readonly float[] pictureTime = new float[ScenarioTypes.Length];
    int tvPress;                                // players who pressed Action since the last drawing
    float tvShow, diceTime;
    Vector2 tvMouse;
    static Texture2D tvLines;

    /// <summary>Called every frame in the room.</summary>
    void TvStep(float dt)
    {
        bool on = shot == DenRoom.Shot.Tv && den.Arrived;
        tvShow = Mathf.MoveTowards(tvShow, on ? 1f : 0f, dt * (on ? 4f : 30f));
        if (tvShow < 0.7f || over != Over.None) { tvPress = 0; return; }
        for (int p = 0; p < Party.Most; p++)
        {
            if (!Mine(p)) continue;
            int who = Devices(p);
            if (Controls.LocalPressed(who, Controls.Action)) tvPress |= 1 << p;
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

    static readonly Color TvInk = new Color(0.03f, 0.03f, 0.10f), TvCard = new Color(0.09f, 0.10f, 0.24f), TvDim = new Color(0.62f, 0.66f, 0.86f);

    /// <summary>The players' frames round something: one inside the other if they're both on it.</summary>
    void Frames(Rect r, int on)
    {
        float beat = 2f * UI.Pulse(7f);
        for (int k = 0, out_ = on == 3 ? 12 : 7; k < Party.Most; k++)
        {
            if ((on >> k & 1) == 0) continue;
            float b = out_ + beat;
            UI.Panel(new Rect(r.x - b, r.y - b, r.width + b * 2, r.height + b * 2), Color.Lerp(Make.GuestColors[k], Color.white, 0.25f));
            out_ -= 6;
        }
        if (on != 0) UI.Panel(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), TvInk);
    }

    int TvButton(Rect r, string label, int size, bool selected = false, int who = Everyone, bool works = true)
    {
        int pressed = TvHit(r, who, out int on);
        Frames(r, on);
        UI.Panel(r, selected ? UI.Accent : on != 0 ? new Color(0.20f, 0.22f, 0.46f) : TvCard);
        UI.Text(r, label, size, !works ? UI.Alpha(TvDim, 0.5f) : selected ? UI.Ink : Color.white, TextAnchor.MiddleCenter, true, 0);
        return pressed;
    }

    /// <summary>A player's sign: a disc in their colour with their number.</summary>
    static void Disc(Vector2 at, float size, int p, bool on)
    {
        if (!on)
        {
            UI.Circle(at, size, new Color(0f, 0f, 0f, 0.35f));
            return;
        }
        UI.Circle(at, size + 3f, new Color(0f, 0f, 0f, 0.75f));
        UI.Circle(at, size, Color.white);
        UI.Circle(at, size - 3f, Make.GuestColors[p]);
        UI.Text(new Rect(at.x - size, at.y - size, size * 2, size * 2), (p + 1).ToString(), Mathf.RoundToInt(size * 1.25f), Color.white, TextAnchor.MiddleCenter, true, 0);
    }

    void DrawTv()
    {
        if (tvShow <= 0f) return;
        // The picture sits a bit inside the glass, whose edge is round.
        Rect glass = den.Glass;
        float s = Mathf.Min(glass.width / TvWide, glass.height / TvHigh) * 0.965f;
        Vector2 mid = glass.center;
        GUI.matrix = Matrix4x4.TRS(new Vector3(mid.x - TvWide * s / 2f, mid.y - TvHigh * s / 2f, 0f), Quaternion.identity, new Vector3(s, s, 1f));
        bool repaint = Event.current.type == EventType.Repaint;
        if (repaint)
        {
            tvSpots.Clear();
            if (rival != Rival.Bot && diceTime > 1e4f) diceTime = 0f;
        }

        TvTop(new Rect(40, 34, TvWide - 80, 84));
        TvPlayers(new Rect(40, 140, TvWide - 80, 76));
        TvGames(new Rect(40, 236, TvWide - 80, 648));
        TvBottom(new Rect(40, 908, TvWide - 80, 138));

        if (!repaint) return;
        tvPress = 0;
        tvMouse = Event.current.mousePosition;
        for (int p = 0; p < Party.Most; p++) // a frame that has lost what it was round goes to the first game
        {
            bool there = false;
            foreach (var (r, who) in tvSpots) there |= r == tvOn[p] && (who >> p & 1) != 0;
            if (!there) tvOn[p] = tvFirst;
        }
        // Lines like a TV's, but for the corners, where the glass is round, and the moment it takes to come on.
        if (tvLines == null)
        {
            tvLines = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            tvLines.SetPixels(new[] { new Color(0, 0, 0, 0.22f), new Color(0, 0, 0, 0.10f), new Color(0, 0, 0, 0f), new Color(0, 0, 0, 0.10f) });
            tvLines.Apply();
        }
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
        string versus = $"{UI.Colored("1", Tint(0))}v{UI.Colored("1", Tint(1))} ARENA";
        UI.Text(new Rect(r.x, r.y, 420, r.height), versus, 60, Color.white, TextAnchor.MiddleLeft, true, 3);
        float x = r.x + 430f, wide = (r.width - 430f - 36f) / 4f;
        bool Tab(string label, bool on, bool works = true)
        {
            bool hit = TvButton(new Rect(x, r.y + 8, wide, r.height - 16), label, 28, on, works ? Everyone : 0, works) != 0;
            x += wide + 12f;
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
        float half = (r.width - 20f) / 2f;
        for (int k = 0; k < 2; k++)
        {
            int p = k == 0 ? ballot.Red : ballot.Blue;
            var side = new Rect(r.x + k * (half + 20f), r.y, half, r.height);
            bool empty = p < 0;
            UI.Panel(side, UI.Alpha(empty ? TvCard : Make.Shade(Make.GuestColors[p], 0.42f), 0.85f));
            if (empty)
            {
                bool bot = rival == Rival.Bot;
                if (!bot) { UI.Text(side, rival == Rival.Online && party.Count > 1 ? "Free controller" : "Nobody else here yet", 24, TvDim, TextAnchor.MiddleCenter, true, 0); continue; }
                UI.Text(new Rect(side.x + 20, side.y, 120, side.height), "THE BOT", 24, Color.white, TextAnchor.MiddleLeft, true, 0);
                for (int i = 0; i < Difficulties.Length; i++)
                {
                    if (TvButton(new Rect(side.x + 146 + i * 172, side.y + 10, 162, side.height - 20), Difficulties[i], 24, difficulty == i) == 0 || difficulty == i) continue;
                    difficulty = i;
                    NewBot(); // the better it plays, the more it has to wear
                    SaveSettings();
                }
                continue;
            }
            Disc(new Vector2(side.x + 40, side.center.y), 24, p, true);
            int n = Ballot.Count(ballot.Picks[p]);
            string who = p == Me && rival != Rival.Friend ? "YOU" : "PLAYER " + (p + 1);
            UI.Text(new Rect(side.x + 76, side.y, 280, side.height), $"{who}  {UI.Colored(n.ToString(), UI.Accent)}", 27, Color.white, TextAnchor.MiddleLeft, true, 0);
            if (!Mine(p)) continue;
            int only = 1 << p;
            float x = side.xMax - 12f;
            bool Small(string label, float wide)
            {
                x -= wide;
                bool hit = TvButton(new Rect(x, side.y + 12, wide, side.height - 24), label, 22, false, only) != 0;
                x -= 10f;
                return hit;
            }
            if (ballot.Two && Small("SAME AS " + (ballot.Other(p) + 1), 158f)) { ballot.Copy(p); SavePicks(p); }
            if (Small("NONE", 92f)) { ballot.Set(p, 0ul); SavePicks(p); }
            if (Small("ALL", 76f)) { ballot.Set(p, ballot.All); SavePicks(p); }
        }
    }

    /// <summary>A tile per game, after one that picks them all.</summary>
    void TvGames(Rect r)
    {
        int columns = ScenarioTypes.Length < 35 ? 7 : 8;
        const float gap = 14f, label = 30f;
        int count = ScenarioTypes.Length, rows = (count + columns) / columns;
        float wide = (r.width - gap * (columns - 1)) / columns, high = (r.height - gap * (rows - 1)) / rows;
        Rect Cell(int i) => new Rect(r.x + i % columns * (wide + gap), r.y + i / columns * (high + gap), wide, high);
        bool repaint = Event.current.type == EventType.Repaint;
        int mine = 0;
        for (int p = 0; p < Party.Most; p++) if (Mine(p) && (p == ballot.Red || p == ballot.Blue)) mine |= 1 << p;

        var first = Cell(0);
        tvFirst = first;
        int hit = TvHit(first, mine, out int on);
        for (int p = 0; p < Party.Most; p++)
            if ((hit >> p & 1) != 0) { ballot.Set(p, ballot.Picks[p] == ballot.All ? 0ul : ballot.All); SavePicks(p); }
        Frames(first, on);
        UI.Panel(first, TvCard);
        if (repaint)
        {
            diceTime += Time.unscaledDeltaTime;
            GameArt.Dice(new Rect(first.x + 6, first.y + 6, first.width - 12, first.height - label - 8), (int)(diceTime / 3f), diceTime % 3f);
        }
        UI.Text(new Rect(first.x, first.yMax - label - 2, first.width, label), "All games", 21, Color.white, TextAnchor.MiddleCenter, true, 0);

        for (int i = 0; i < count; i++)
        {
            var type = ScenarioTypes[i];
            var tile = Cell(i + 1);
            hit = TvHit(tile, mine, out on);
            for (int p = 0; p < Party.Most; p++) if ((hit >> p & 1) != 0) { ballot.Flip(p, i); SavePicks(p); }
            if (!repaint) continue;
            bool one = ballot.Has(ballot.Red, i), two = ballot.Has(ballot.Blue, i), both = one && (two || !ballot.Two), any = one || two;
            Frames(tile, on);
            // Gold: it's on. One colour, blinking: the other player hasn't said yes.
            var edge = both ? UI.Accent : any ? UI.Alpha(Make.GuestColors[one ? ballot.Red : ballot.Blue], 0.45f + 0.55f * UI.Pulse(5f)) : TvCard;
            UI.Panel(tile, TvInk);
            UI.Panel(tile, edge);
            var picture = new Rect(tile.x + 5, tile.y + 5, tile.width - 10, tile.height - 10);
            if (on != 0 || both) pictureTime[i] += Time.unscaledDeltaTime * (on != 0 ? 1f : 0.35f);
            GameArt.Draw(type, picture, pictureTime[i]);
            if (!both) UI.Fill(picture, UI.Alpha(TvInk, any ? 0.35f : 0.68f));
            var strip = new Rect(picture.x, picture.yMax - label, picture.width, label);
            UI.Fill(strip, new Color(0.02f, 0.02f, 0.06f, 0.82f));
            string name = GameName(type);
            UI.Text(strip, name, Mathf.Min(20, Mathf.FloorToInt(20f * (strip.width - 4f) / UI.Measure(name, 20, true))), any ? Color.white : TvDim, TextAnchor.MiddleCenter, true, 0);
            Disc(new Vector2(picture.x + 25, picture.y + 25), 19, ballot.Red, one);
            if (ballot.Two) Disc(new Vector2(picture.xMax - 25, picture.y + 25), 19, ballot.Blue, two);
        }
    }

    void TvBottom(Rect r)
    {
        // First to how many.
        UI.Text(new Rect(r.x, r.y, 130, 62), "First to", 27, Color.white, TextAnchor.MiddleLeft, true, 0);
        bool ours = Mine(ballot.Red); // it's up to the first player
        int first = ours ? Everyone : 0, wins = winScore, to = FirstTo(ballot.Red);
        if (TvButton(new Rect(r.x + 134, r.y, 58, 62), "−", 34, false, first, ours) != 0) wins--;
        UI.Text(new Rect(r.x + 192, r.y, 74, 62), to.ToString(), 36, UI.Accent, TextAnchor.MiddleCenter, true, 0);
        if (TvButton(new Rect(r.x + 266, r.y, 58, 62), "+", 34, false, first, ours) != 0) wins++;
        wins = Mathf.Clamp(wins, 1, MaxWinScore);
        if (wins != winScore) { winScore = wins; SaveSettings(); }
        int up = TvButton(new Rect(r.x, r.y + 76, 324, 58), "GET UP", 25);
        for (int p = 0; p < Party.Most; p++) if ((up >> p & 1) != 0) party.Guests[p].StandUp();

        // Do they agree?
        string why = WhyNot();
        var says_ = new Rect(r.x + 350, r.y, 570, r.height - 4);
        UI.Panel(says_, UI.Alpha(why == null ? new Color(0.10f, 0.30f, 0.16f) : TvInk, 0.85f));
        int n = Ballot.Count(ballot.Both);
        if (why == null)
        {
            string games = n == ScenarioTypes.Length ? "All games" : n == 1 ? OnlyGame() : n + " games";
            UI.Text(new Rect(says_.x, says_.y + 18, says_.width, 54), ballot.Two ? "You both agree!" : "Ready!", 38, Color.white, TextAnchor.MiddleCenter, true, 0);
            UI.Text(new Rect(says_.x, says_.y + 74, says_.width, 40), $"{UI.Colored(games, UI.Accent)}, first to {to}", 26, Color.white, TextAnchor.MiddleCenter, true, 0);
        }
        else
        {
            bool apart = ballot.Two && ballot.Apart != 0;
            UI.Text(new Rect(says_.x + 14, says_.y + (apart ? 16 : 40), says_.width - 28, 54), why, 29, Color.white, TextAnchor.MiddleCenter, true, 0);
            if (apart) UI.Text(new Rect(says_.x, says_.y + 74, says_.width, 40), "Blinking games have one vote", 23, TvDim, TextAnchor.MiddleCenter, true, 0);
        }

        var go = new Rect(says_.xMax + 26, r.y, r.xMax - says_.xMax - 26, r.height - 4);
        int hit = TvHit(go, Everyone, out int on);
        Frames(go, on);
        UI.Panel(go, why == null ? Color.Lerp(UI.Accent, Color.white, 0.3f * UI.Pulse(5f)) : TvCard);
        UI.Text(go, "START", 66, why == null ? UI.Ink : UI.Alpha(TvDim, 0.45f), TextAnchor.MiddleCenter, true, 0);
        if (hit != 0) TryStart();
    }

    string OnlyGame()
    {
        for (int i = 0; i < ScenarioTypes.Length; i++) if ((ballot.Both >> i & 1ul) != 0) return GameName(ScenarioTypes[i]);
        return "";
    }
}
