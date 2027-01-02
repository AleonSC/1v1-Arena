using Pointed.Sim;
using UnityEngine;

namespace Pointed
{
    /// <summary>What is written over the picture, in the same big dots and colours: for the seeker an ordinary puzzle, for the one who hides what they have on and what they are after.</summary>
    public sealed class PointHud
    {
        static Color C(int ink, float a = 1f) { Color c = PointInks.Of(ink); c.a = a; return c; }
        static readonly Color dark = C(Hue.Dark), paper = C(Hue.White), gold = C(Hue.Yellow), shade = C(Hue.Black, 0.88f);

        string news = "";
        float newsLeft, popped, ended, clock, refused;
        int nearest = Match.Nobody;
        Color newsInk;

        public void Reset() { news = ""; newsLeft = popped = ended = refused = 0f; nearest = Match.Nobody; }

        void Tell(string what, Color ink, float lasts = 2.4f) { news = what; newsInk = ink; newsLeft = lasts; }

        /// <param name="hides">For the eyes of the one who hides.</param>
        public void Happen(Match g, in Sim.Event e, bool hides)
        {
            switch (e.Kind)
            {
                case Ev.Ticket:
                    popped = 1f;
                    int left = Rules.Needed - g.Got;
                    if (left <= 0) break;
                    if (hides) Tell(left == 1 ? "One more!" : left + " to go. They saw roughly where", gold);
                    else Tell("A ticket is gone, somewhere in the ring", gold, 3f);
                    break;
                case Ev.Miss: Tell(hides ? "They got the wrong one" : "Not them", hides ? C(Hue.Lime) : paper, 1.8f); break;
                case Ev.Copy: if (hides) Tell("Copied", paper, 1.2f); break;
                case Ev.No: if (hides) { refused = 0.5f; if (g.Copied == Match.Nobody) Tell("Copy somebody first", paper, 1.6f); } break;
                case Ev.Off: if (hides) Tell("You look like yourself again", C(Hue.Coral), 2f); break;
                case Ev.Hurry: if (e.N == 10) Tell(hides ? "10 seconds left!" : "10 seconds, then you win", gold); break;
            }
        }

        public void Tick(Match g, bool hides, float dt)
        {
            clock += dt;
            newsLeft -= dt; popped = Mathf.MoveTowards(popped, 0f, dt * 2.5f); refused = Mathf.MoveTowards(refused, 0f, dt);
            ended = g.Over ? ended + dt : 0f;
            nearest = hides && !g.Over && g.Wear <= 0f ? g.Nearest() : Match.Nobody;
        }

        // ---------------------------------------------------------------- pieces

        float u; // a dot
        Rect Area(float x, float y, float w, float h) => new Rect(x * u, y * u, w * u, h * u);
        void Fill(float x, float y, float w, float h, Color c) => UI.Fill(Area(x, y, w, h), c);
        /// <summary>One line. y: its middle, high: how high capitals are, in dots.</summary>
        void Write(string what, float x, float y, int high, Color c, TextAnchor how = TextAnchor.MiddleLeft, bool line = false)
        {
            int size = Mathf.RoundToInt(high * 1.62f * u);
            var r = how == TextAnchor.MiddleCenter ? Area(x - 300f, y - 12f, 600f, 24f) : how == TextAnchor.MiddleRight ? Area(x - 600f, y - 12f, 600f, 24f) : Area(x, y - 12f, 600f, 24f);
            if (line) for (int i = 0; i < 4; i++) UI.Pixels(new Rect(r.x + (i == 0 ? u : i == 1 ? -u : 0f), r.y + (i == 2 ? u : i == 3 ? -u : 0f), r.width, r.height), what, size, C(Hue.Black, c.a), how);
            UI.Pixels(r, what, size, c, how);
        }
        float Wide(string what, int high) => UI.MeasurePixels(what, Mathf.RoundToInt(high * 1.62f * u)) / u;

        static string Bare(string keys) => keys.Replace("[", "").Replace("]", "");

        /// <summary>A key and what it does, on a plate. x: its left end. Says how wide it is.</summary>
        float Move(string key, string says, float x, float y, bool draw, bool dim = false)
        {
            const int high = 8;
            float k = Wide(key, high) + 6f, w = k + Wide(says, high) + 13f;
            if (!draw) return w;
            float a = dim ? 0.45f : 1f;
            Fill(x, y, w, 17f, C(Hue.Dark, 0.9f));
            Fill(x + 3f, y + 2f, k, 13f, C(Hue.White, a));
            Write(key, x + 3f + k / 2f, y + 8.5f, high, dark, TextAnchor.MiddleCenter);
            Write(says, x + k + 8f, y + 8.5f, high, C(Hue.White, a));
            return w;
        }

        /// <summary>At the lower right, one next to the other.</summary>
        void Moves(params (string Key, string Says, bool Dim)[] all)
        {
            float x = UI.W / u - 8f;
            for (int i = all.Length - 1; i >= 0; i--)
            {
                string key = Bare(all[i].Key);
                x -= Move(key, all[i].Says, 0f, 0f, false);
                Move(key, all[i].Says, x, UI.H / u - 25f, true, all[i].Dim);
                x -= 5f;
            }
        }

        void Clock(Match g, float x, bool middle)
        {
            int s = Mathf.CeilToInt(g.Left - 0.001f);
            string t = s / 60 + ":" + (s % 60).ToString("00");
            float w = Wide("0:00", 15) + 14f;
            if (middle) x -= w / 2f;
            bool late = g.Left < 10f && !g.Over && Mathf.Repeat(g.Left, 1f) > 0.6f;
            float y = middle ? 31f : 8f; // under the arena's scoreboard
            Fill(x, y, w, 24f, late ? C(Hue.Red) : dark);
            Write(t, x + w / 2f, y + 12f, 15, paper, TextAnchor.MiddleCenter);
        }

        /// <summary>Top right: how many tickets are gone.</summary>
        void Got(string says)
        {
            float w = Wide(says, 9) + 30f, x = UI.W / u - 8f - w, grow = Mathf.Round(3f * popped);
            Fill(x, 8f, w, 20f, dark);
            Fill(x + 6f - grow, 14f - grow, 13f + grow * 2f, 8f + grow * 2f, C(Hue.Orange)); Fill(x + 8f - grow, 16f - grow, 9f + grow * 2f, 4f + grow * 2f, gold);
            Write(says, x + 24f, 18f, 9, paper);
        }

        Vector2 Dots(Vector3 seen) => new Vector2(UI.W / u / 2f + seen.x * UI.H / u, UI.H / u / 2f - seen.y * UI.H / u);

        // ---------------------------------------------------------------- both sides

        /// <param name="hands">Null: somebody who only watches, over the seeker's shoulder.</param>
        /// <param name="open">It has begun.</param>
        public void Draw(Match g, PointView view, Hands hands, bool open)
        {
            if (view.Lens == null) return;
            u = UI.H / (view.Lens.Tall > 0f ? view.Lens.Tall : PointLens.Rows);
            if (view.Hides) DrawHider(g, view, open); else DrawSeeker(g, view, hands, open);
            if (newsLeft > 0f && news != "" && !g.Over)
            {
                float w = Wide(news, 10) + 16f, a = Mathf.Clamp01(newsLeft * 4f), x = UI.W / u / 2f;
                Fill(x - w / 2f, 61f, w, 20f, C(Hue.Black, 0.88f * a));
                Write(news, x, 71f, 10, UI.Alpha(newsInk, a), TextAnchor.MiddleCenter);
            }
            if (g.Over && ended > 0.35f) Ending(g, view.Hides, hands == null);
        }

        void Ending(Match g, bool hides, bool watching)
        {
            string big = g.End == End.Found ? hides ? "They found you" : "There you are!" : g.End == End.Away ? hides ? "You got away!" : "They got away" : hides ? "Time is up" : "Time is up!";
            string small = g.End == End.Found ? hides ? $"with {g.Got} of {Rules.Needed} tickets" : $"with {Mathf.CeilToInt(g.Left)} seconds left" : g.End == End.Away ? $"with {Rules.Needed} tickets" : hides ? $"You had {g.Got} of {Rules.Needed} tickets" : watching ? "The seeker wins" : $"They only had {g.Got} of {Rules.Needed} tickets";
            float x = UI.W / u / 2f, y = UI.H / u * 0.72f, w = Mathf.Max(Wide(big, 26), Wide(small, 10)) + 44f, k = Mathf.Clamp01((ended - 0.35f) * 7f);
            Fill(x - w / 2f, y - 26f * k, w, 58f * k, shade);
            if (k < 1f) return;
            Write(big, x, y - 6f, 26, gold, TextAnchor.MiddleCenter);
            Write(small, x, y + 20f, 10, paper, TextAnchor.MiddleCenter);
        }

        // ---------------------------------------------------------------- the seeker

        void DrawSeeker(Match g, PointView view, Hands hands, bool open)
        {
            var lens = view.Lens;
            if (g.Hinted > 0f && !g.Over) { Edge(view, g.Hint); Ring(view, g.Hint, Rules.HintWide, Mathf.Clamp01(g.Hinted)); }
            if (g.Over)
            {
                // The ring that everybody draws round them
                var s = Dots(lens.On(new Vector3(view.Found.x, 0.9f, view.Found.y)));
                float a = Mathf.Clamp01(ended * 2.5f) * 2f * Mathf.PI, rx = 1.25f * view.Zoom + 5f, ry = 1.6f * view.Zoom + 5f;
                for (float t = 0f; t < a; t += 0.03f) Fill(Mathf.Round(s.x + Mathf.Sin(t) * rx) - 1f, Mathf.Round(s.y - Mathf.Cos(t) * ry) - 1f, 3f, 3f, gold);
            }

            // Whom they look for
            Fill(6f, 6f, 68f, 102f, dark); Fill(8f, 8f, 64f, 98f, paper);
            if (view.Eye.Cards[0] != null) UI.Image(Area(12f, 12f, 56f, 74f), view.Eye.Cards[0], Color.white);
            Write("Find me!", 40f, 96f, 9, dark, TextAnchor.MiddleCenter);
            Clock(g, UI.W / u / 2f, true);
            Got(g.Got + " of " + Rules.Needed + " gone");
            if (hands != null && !g.Over) Moves((Controls.Say("[WASD]", "[Left stick]"), "Move", false), (Controls.Say("[Right click]", "[LT]"), "Zoom (Hold)", false), (Controls.Say("[Click]", "[RT]"), "Point out", g.Glass > 0f || g.Stab > 0f));

            // The cursor
            if (g.Over) return;
            Vector2 c = hands != null ? new Vector2(hands.Cursor.x, hands.Cursor.y) : (Vector2)lens.On(new Vector3(view.Pointer.x, 0.9f, view.Pointer.y));
            if (hands == null || open) Cursor(g, Dots(c));
        }

        void Ring(PointView view, Vector2 mid, float wide, float a)
        {
            var s = Dots(view.Lens.On(new Vector3(mid.x, 0f, mid.y)));
            int n = Mathf.RoundToInt(wide * view.Zoom * 4f);
            for (int pass = 0; pass < 2; pass++) // black round it, so that it shows on any crowd
                for (int i = 0; i < n; i++)
                {
                    if ((i + Mathf.FloorToInt(clock * 14f)) % 12 > 7) continue;
                    float t = i * 2f * Mathf.PI / n, x = Mathf.Round(s.x + Mathf.Cos(t) * wide * view.Zoom), y = Mathf.Round(s.y + Mathf.Sin(t) * wide * view.Zoom / 2f);
                    if (pass == 0) Fill(x - 1f, y - 1f, 4f, 4f, C(Hue.Black, a)); else Fill(x, y, 2f, 2f, C(Hue.Yellow, a));
                }
        }

        /// <summary>The ring is outside the picture: that way.</summary>
        void Edge(PointView view, Vector2 mid)
        {
            Vector2 s = Dots(view.Lens.On(new Vector3(mid.x, 0f, mid.y))), size = new Vector2(UI.W / u, UI.H / u), at = new Vector2(Mathf.Clamp(s.x, 18f, size.x - 18f), Mathf.Clamp(s.y, 34f, size.y - 40f)), way = s - at;
            if (way.sqrMagnitude < 400f || Mathf.Repeat(clock, 0.5f) > 0.36f) return;
            if (at.x < 86f && at.y < 120f) at.x = 92f; // not over the picture of whom they look for
            way = way.normalized;
            var side = new Vector2(-way.y, way.x);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < 12; i++)
                    for (int j = -i; j <= i; j++)
                    {
                        var p = at + way * (6f - i) + side * (j * 0.8f);
                        if (pass == 0) Fill(Mathf.Round(p.x) - 1f, Mathf.Round(p.y) - 1f, 3f, 3f, C(Hue.Black)); else Fill(Mathf.Round(p.x), Mathf.Round(p.y), 1f, 1f, gold);
                    }
        }

        void Cursor(Match g, Vector2 at)
        {
            float x = Mathf.Round(at.x), y = Mathf.Round(at.y);
            if (g.Glass <= 0f) { UI.Image(Area(x, y + (g.Stab > 0f ? 2f : 0f), HallShape.ArrowWide, HallShape.ArrowHigh), PointInks.Cursor, Color.white); return; }
            float f = g.Glass / Rules.Hourglass;
            Fill(x - 1f, y - 1f, 13f, 19f, C(Hue.Black));
            for (int j = 0; j < 15; j++) { float w = Mathf.Round(1f + Mathf.Abs(j - 7) * 1.2f); w += 1f - w % 2f; Fill(x + 5.5f - w / 2f, y + 1f + j, w, 1f, paper); }
            for (int j = 0; j < 7; j++)
            {
                float w = 7f - j; w += 1f - w % 2f;
                if (j > 7f - f * 7f) Fill(x + 5.5f - w / 2f, y + 1f + j, w, 1f, C(Hue.Amber));
                if (j < (1f - f) * 7f) Fill(x + 5.5f - w / 2f, y + 15f - j, w, 1f, C(Hue.Amber));
            }
        }

        // ---------------------------------------------------------------- the one who hides

        void DrawHider(Match g, PointView view, bool open)
        {
            float w = UI.W / u, h = UI.H / u;
            var lens = view.Lens;
            Clock(g, 8f, false);
            Got(g.Got + " / " + Rules.Needed);
            if (!g.Over) Tickets(g, view, w, h);

            // Somebody to copy
            if (nearest < view.All.Length)
            {
                var f = view.All[nearest];
                var s = lens.On(new Vector3(f.At.x, 2f * f.Size + 0.22f, f.At.y));
                var p = Dots(s);
                string key = Bare(Controls.Say("[E]", "[LT]"));
                float wide = Move(key, "Copy", 0f, 0f, false);
                if (s.z > 0f && p.x > 0f && p.x < w) Move(key, "Copy", Mathf.Round(Mathf.Clamp(p.x - wide / 2f, 8f, w - 8f - wide)), Mathf.Round(Mathf.Clamp(p.y - 17f, 84f, h - 90f)), true);
            }
            if (g.Work > 0f && !g.Over)
            {
                float x = w / 2f - 32f, y = h * 0.6f;
                Fill(x - 2f, y - 2f, 68f, 9f, dark); Fill(x, y, Mathf.Round(64f * Mathf.Clamp01(g.Work / Rules.TicketTime)), 5f, gold);
            }

            if (g.Over) return;
            // What they have copied: green while it's on, yellow when it's ready
            float shake = refused > 0f ? Mathf.Round(Mathf.Sin(refused * 50f) * 2f) : 0f, sx = 8f + shake, sy = h - 62f;
            bool on = g.Wear > 0f, some = g.Copied != Match.Nobody;
            Fill(sx, sy, 48f, 56f, C(on ? Hue.Lime : some && g.Wait <= 0f ? Hue.Yellow : Hue.Slate3)); Fill(sx + 2f, sy + 2f, 44f, 52f, C(Hue.Night));
            if (some && view.Eye.Cards[1] != null) UI.Image(Area(sx + 2f, sy + 2f, 44f, 52f), view.Eye.Cards[1], Color.white);
            float gone = on ? 1f - g.Wear / Rules.WearTime : g.Wait / Rules.WearWait;
            if (gone > 0f) Fill(sx + 2f, sy + 2f, 44f, Mathf.Round(52f * gone), C(Hue.Black, 0.8f));
            Write(on ? "Wearing it: " + Mathf.CeilToInt(g.Wear) : g.Wait > 0f ? "Ready in " + Mathf.CeilToInt(g.Wait) : some ? "Ready to wear" : "No look yet", 62f, h - 14f, 9, on ? C(Hue.Lime) : paper, TextAnchor.MiddleLeft, true);

            Moves((Controls.Say("[Left Shift]", "[A]"), "Run (Hold)", false), (Controls.Say("[E]", "[LT]"), "Copy a look", on), (Controls.Say("[Q]", "[Y]"), "Wear it", on || !some || g.Wait > 0f));
        }

        /// <summary>Where the nearest tickets are, through whoever is in the way.</summary>
        void Tickets(Match g, PointView view, float w, float h)
        {
            int a = -1, b = -1;
            for (int i = 0; i < g.Gone.Length; i++)
            {
                if (g.Gone[i]) continue;
                float d = Off(g, i);
                if (a < 0 || d < Off(g, a)) { b = a; a = i; } else if (b < 0 || d < Off(g, b)) b = i;
            }
            for (int k = 0; k < 2; k++)
            {
                int i = k == 0 ? a : b;
                if (i < 0) continue;
                var t = g.Crowd.Tickets[i];
                float far = Mathf.Sqrt(Off(g, i));
                var s = view.Lens.On(new Vector3(t.x, 2.9f, t.y));
                var p = Dots(s);
                if (s.z < 0f || p.x < 14f || p.x > w - 14f)
                {
                    // To the side of the picture that it is on
                    var way = t - g.At;
                    float yaw = Mathf.DeltaAngle(view.Yaw, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg);
                    p = new Vector2(yaw < 0f ? 14f : w - 14f, h * 0.44f + k * 30f);
                }
                p.y = Mathf.Clamp(p.y, 92f, h * 0.55f + k * 30f);
                float x = Mathf.Round(p.x), y = Mathf.Round(p.y);
                Fill(x - 8f, y - 6f, 16f, 11f, C(Hue.Black)); Fill(x - 7f, y - 5f, 14f, 9f, C(Hue.Orange)); Fill(x - 5f, y - 3f, 10f, 5f, gold);
                if (far > 2f) Write(Mathf.RoundToInt(far) + "m", x, y + 12f, 8, paper, TextAnchor.MiddleCenter, true);
            }
        }
        static float Off(Match g, int i) => (g.Crowd.Tickets[i] - g.At).sqrMagnitude;
    }
}
