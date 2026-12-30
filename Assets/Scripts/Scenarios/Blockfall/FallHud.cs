using Fall.Sim;
using UnityEngine;

namespace Fall
{
    /// <summary>What each of the two sees over their own view. Drawn from the state alone, so it's the same on both machines.</summary>
    public sealed class FallHud
    {
        /// <summary>Where on a player's part of the screen a spot of the pit is: see FallView.Seen.</summary>
        public delegate bool Finder(int player, Vector3 at, out Vector2 where);

        static readonly Color Red = new Color(1f, 0.30f, 0.22f), Green = new Color(0.55f, 0.95f, 0.6f), Ink = new Color(0.05f, 0.06f, 0.08f, 0.76f), Pale = new Color(1f, 1f, 1f, 0.65f);
        static Color Gold => FallScene.GoldColor;

        sealed class Own { public string News = ""; public Color NewsColor; public float NewsLeft, Hurt, Hit, Close, Turn = 999f; }

        readonly Finder find;
        readonly FallDanger danger;
        readonly Own[] own = { new Own(), new Own() };
        float lastTime, over, level, rows;

        public FallHud(Finder find, FallDanger danger) { this.find = find; this.danger = danger; }

        void News(int who, string what, Color c, float seconds = 1.8f) { own[who].News = what; own[who].NewsColor = c; own[who].NewsLeft = seconds; }
        void Both(string what, Color c, float seconds) { for (int i = 0; i < 2; i++) News(i, what, c, seconds); }

        static readonly string[] many = { "", "ROW CLEARED", "DOUBLE", "TRIPLE", "TETRIS" };

        public void React(FallState s, Moment m)
        {
            int who = Mathf.Min(m.Who, 1), other = 1 - who;
            switch (m.Kind)
            {
                case Happening.Level: level = 1f; Both("LEVEL " + m.What + "  ·  FASTER", FallScene.Lamp(m.What), 2.2f); break;
                case Happening.Cleared: rows = 1f; Both(m.What < many.Length ? many[Mathf.Max(1, m.What)] : m.What + " ROWS", Color.white, 1.5f); break;
                case Happening.Shoved: own[who].Hurt = 1f; own[other].Hit = 1f; News(who, "SHOVED!", Red, 0.9f); break;
                case Happening.Close: own[who].Close = 1f; News(who, "CLOSE!", Gold, 0.9f); break;
                case Happening.Gold: Both("A GOLD BLOCK  ·  grab it to drop a piece on them", Gold, 2.6f); break;
                case Happening.Taken: News(who, "YOU HAVE A PIECE", Gold, 1.6f); News(other, "THEY HAVE A PIECE  ·  keep moving", Red, 2.2f); break;
                case Happening.Squashed: Both("THE GOLD BLOCK GOT CRUSHED", UI.Muted, 1.6f); break;
                case Happening.Called: News(other, "INCOMING!", Red, 1.4f); break;
                case Happening.Roof: News(who, "NO HIDING", Red, 1.4f); break;
            }
        }

        // ---------------------------------------------------------------- every frame

        public void Draw(FallState s)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                level = Mathf.MoveTowards(level, 0f, dt * 0.7f); rows = Mathf.MoveTowards(rows, 0f, dt);
                over = s.Going ? 0f : over + dt;
                foreach (var o in own)
                {
                    o.NewsLeft -= dt;
                    o.Hurt = Mathf.MoveTowards(o.Hurt, 0f, dt * 1.8f);
                    o.Hit = Mathf.MoveTowards(o.Hit, 0f, dt * 3.4f);
                    o.Close = Mathf.MoveTowards(o.Close, 0f, dt * 1.5f);
                }
            }
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                Draw(s, new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H), p);
            }
        }

        void Draw(FallState s, Rect v, int p)
        {
            Runner me = s.Runners[p], foe = s.Runners[1 - p];
            var o = own[p];
            if (!s.Going) { Ending(s, v, p, me); return; }
            if (o.Hurt > 0f) UI.Vignette(v, new Color(0.6f, 0.08f, 0.04f, 0.5f * o.Hurt));
            if (o.Close > 0f) UI.Vignette(v, new Color(1f, 0.8f, 0.3f, 0.4f * o.Close));
            if (me.Pressed) UI.Vignette(v, new Color(0f, 0f, 0f, 0.7f));

            Speed(s, v);
            if (s.HasGold && me.Holds < 0) Mark(s, v, p, s.Gold + Vector3.up * 1.6f, "GOLD", Gold);
            if (foe.Holds >= 0) Mark(s, v, p, foe.At + Vector3.up * 2.6f, "ARMED", Red);
            Overhead(s, v, p, me);
            Middle(s, v, p, me, foe, o);
            if (o.NewsLeft > 0f) UI.Text(new Rect(v.x, 232f, v.width, 46f), o.News, 30, UI.Alpha(o.NewsColor, Mathf.Clamp01(o.NewsLeft * 3f)), TextAnchor.MiddleCenter, true, 2);
            Map(s, new Rect(v.x + 26f, UI.H - 262f, 208f, 208f), p, me, foe, o);
            Moves(new Rect(v.xMax - 26f - 300f, UI.H - 142f, 300f, 88f), p, me);
        }

        // ---------------------------------------------------------------- how fast it goes

        void Speed(FallState s, Rect v)
        {
            var lamp = FallScene.Lamp(s.Level);
            var r = new Rect(v.center.x - 122f, 148f, 244f, 58f); // below the round's clock
            UI.Panel(r, Color.Lerp(Ink, new Color(lamp.r * 0.6f, lamp.g * 0.6f, lamp.b * 0.6f, 0.9f), level));
            UI.Text(new Rect(r.x + 14f, r.y + 4f, 130f, 34f), "LEVEL " + s.Level, 24, Color.Lerp(lamp, Color.white, 0.25f), TextAnchor.MiddleLeft, true, 1);
            UI.Text(new Rect(r.xMax - 104f, r.y + 4f, 90f, 34f), Clock(s.Time), 22, Color.white, TextAnchor.MiddleRight, true, 1);
            UI.Bar(new Rect(r.x + 14f, r.y + 41f, r.width - 28f, 7f), Mathf.Repeat(s.Time, Rules.LevelTime) / Rules.LevelTime, lamp);
            if (s.Lines > 0) UI.Text(new Rect(r.x, r.yMax + 2f, r.width, 24f), s.Lines == 1 ? "1 row" : s.Lines + " rows", 17, Color.Lerp(UI.Muted, Color.white, rows), TextAnchor.MiddleCenter, true, 1);
        }

        static string Clock(float t) => Mathf.FloorToInt(t / 60f) + ":" + Mathf.FloorToInt(t % 60f).ToString("00");

        // ---------------------------------------------------------------- what is about to happen to you

        void Overhead(FallState s, Rect v, int p, Runner me)
        {
            float left = danger.Above(me.At, s.Pit, Rules.Beat(s.Level), s.Beat, out var what);
            if (what == null || left > 2.4f) return;
            float haste = Mathf.Clamp01((2.4f - left) / 1.7f), beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (10f + 22f * haste));
            var c = what.Slam ? Red : Color.Lerp(Gold, Red, haste);
            UI.Glow(new Rect(v.x - v.width * 0.1f, -260f, v.width * 1.2f, 420f), UI.Alpha(c, (0.25f + 0.45f * haste) * (0.55f + 0.45f * beat)));
            var mid = new Vector2(v.center.x, 316f);
            float size = 22f + 12f * haste * beat;
            for (int i = -1; i <= 1; i++) UI.Fang(new Rect(mid.x + i * 42f - size * 0.5f, mid.y - size * 0.5f, size, size), c);
            UI.Text(new Rect(v.x, 336f, v.width, 34f), haste > 0.55f ? "MOVE!" : "OVERHEAD", 24, c, TextAnchor.MiddleCenter, true, 2);
            UI.Bar(new Rect(v.center.x - 80f, 374f, 160f, 8f), left / 2.4f, c);
        }

        void Middle(FallState s, Rect v, int p, Runner me, Runner foe, Own o)
        {
            var mid = new Vector2(v.center.x, UI.H / 2f);
            string hit = Controls.Say("[Click]", "[RT]"), aim = Controls.Say("[Right click]", "[LT]");
            var to = foe.Chest - me.Eye;
            bool close = !foe.Dead && to.magnitude < Rules.ShoveReach + 0.3f && Vector3.Dot(to.normalized, me.Look) > 0.8f;
            if (close) UI.Circle(mid, 15f, UI.Alpha(Red, 0.3f));
            UI.Circle(mid, close ? 3.6f : 2.6f, close ? Red : Pale);
            if (o.Hit > 0f) UI.HitMarker(mid, o.Hit, 0f);

            string say = "";
            var color = Color.white;
            if (me.Sealed) { say = "WALLED IN  ·  " + hit + " kick a block to bits"; color = Color.Lerp(Red, Color.white, 0.5f * UI.Pulse(8f)); }
            else if (me.Roof > Rules.Hide - Rules.Warn) { say = "THE ROOF IS GIVING WAY  ·  get out"; color = Color.Lerp(Red, Gold, UI.Pulse(9f)); }
            else if (me.Aiming) { say = "Let go of " + aim + " to drop it there"; color = Gold; }
            else if (me.Holds >= 0) { say = "Hold " + aim + " to aim your piece"; color = Gold; }
            else if (close && me.ShoveWait <= 0f) say = hit + " shove";
            if (say != "")
            {
                int size = 23;
                float wide = UI.Measure(say, size, true) + 36f;
                UI.Panel(new Rect(v.center.x - wide * 0.5f, UI.H - 211f, wide, 40f), Ink);
                UI.Text(new Rect(v.x, UI.H - 208f, v.width, 34f), say, size, color, TextAnchor.MiddleCenter, true, 1);
            }
            foreach (var c in s.Cracks)
            {
                // How far a block has been kicked in, over it.
                var at = new Vector3(Pit.Middle(c.Cell % Pit.Wide), (c.Cell / (Pit.Wide * Pit.Wide) + 0.5f) * Rules.Cell, Pit.Middle(c.Cell / Pit.Wide % Pit.Wide));
                if ((at - me.Eye).magnitude > 3.4f || !find(p, at, out var q) || q.x < 0f || q.x > 1f || q.y < 0f || q.y > 1f) continue;
                for (int i = 0; i < Rules.Kicks; i++) UI.Circle(new Vector2(v.x + q.x * v.width + (i - (Rules.Kicks - 1) * 0.5f) * 22f, q.y * UI.H), 7f, i < c.Kicks ? Red : new Color(0f, 0f, 0f, 0.55f));
            }
        }

        // ---------------------------------------------------------------- the pit from above

        /// <summary>
        /// Heights in shades, and what is about to be hit in the colour of what is coming. Up is roughly where the player looks: it
        /// goes by quarters, and only turns once they have turned well past it.
        /// </summary>
        void Map(FallState s, Rect r, int p, Runner me, Runner foe, Own o)
        {
            if (Mathf.Abs(Geo.Wrap(me.Yaw - o.Turn)) > 58f || o.Turn > 360f) o.Turn = Mathf.Round(me.Yaw / 90f) * 90f;
            int turn = Mathf.RoundToInt(Mathf.Repeat(o.Turn, 360f) / 90f) % 4;
            UI.Panel(new Rect(r.x - 8f, r.y - 8f, r.width + 16f, r.height + 16f), Ink);
            float each = r.width / Pit.Wide, feet = me.At.y / Rules.Cell;
            // Seen from above with +z up, x runs to the right; every quarter turns that round.
            Vector2 Place(float x, float z)
            {
                float a = x / Rules.Half, b = z / Rules.Half;
                for (int i = 0; i < turn; i++) { float k = a; a = -b; b = k; }
                return new Vector2(r.center.x + a * r.width * 0.5f, r.center.y - b * r.height * 0.5f);
            }
            for (int c = 0; c < s.Pit.Top.Length; c++)
            {
                var at = Place(Pit.Middle(c % Pit.Wide), Pit.Middle(c / Pit.Wide));
                float up = s.Pit.Top[c] - feet, k = Mathf.Clamp01(0.32f + up * 0.13f);
                var color = Color.Lerp(new Color(0.10f, 0.12f, 0.16f), new Color(0.66f, 0.70f, 0.76f), k);
                float left = danger.Left[c];
                if (danger.By[c] != null && left < 6f && !danger.Over[c]) color = Color.Lerp(color, left < 1.4f ? Color.Lerp(Red, Color.white, 0.35f * UI.Pulse(20f)) : danger.By[c].Slam && danger.By[c].Owner >= 0 ? FallScene.Teams[danger.By[c].Owner] : FallScene.Of(danger.By[c].Color), Mathf.Clamp01(1.15f - left / 6f));
                UI.Fill(new Rect(at.x - each * 0.5f + 1f, at.y - each * 0.5f + 1f, each - 2f, each - 2f), color);
            }
            if (s.HasGold) { var g = Place(s.Gold.x, s.Gold.z); UI.Circle(g, 8f + 2f * UI.Pulse(6f), new Color(0f, 0f, 0f, 0.6f)); UI.Circle(g, 6f + 2f * UI.Pulse(6f), Gold); }
            Dot(foe, 1 - p); Dot(me, p);
            void Dot(Runner d, int who)
            {
                if (d.Dead) return;
                var at = Place(d.At.x, d.At.z);
                float yaw = (d.Yaw - turn * 90f) * Mathf.Deg2Rad;
                var nose = at + new Vector2(Mathf.Sin(yaw), -Mathf.Cos(yaw)) * 11f;
                UI.Circle(nose, 4.5f, Color.white);
                UI.Circle(at, 9.5f, Color.white);
                UI.Circle(at, 7.5f, FallScene.Teams[who]);
            }
        }

        // ---------------------------------------------------------------- what you can do

        void Moves(Rect r, int p, Runner me)
        {
            UI.Panel(r, Ink);
            float dash = 1f - Mathf.Clamp01(me.DashWait / Rules.DashEvery), shove = 1f - Mathf.Clamp01(me.ShoveWait / Rules.ShoveEvery);
            Line(r.y + 12f, "DASH", Controls.Say("C", "B"), dash, FallScene.Teams[p]);
            Line(r.y + 48f, "SHOVE", Controls.Say("Click", "RT"), shove, new Color(0.85f, 0.87f, 0.9f));
            void Line(float y, string name, string key, float t, Color c)
            {
                bool ready = t >= 0.999f;
                UI.Text(new Rect(r.x + 14f, y, 74f, 26f), name, 17, ready ? Color.white : UI.Muted, TextAnchor.MiddleLeft, true, 1);
                UI.Text(new Rect(r.x + 88f, y, 72f, 26f), key, UI.Fits(key, 72f, 17), ready ? Gold : UI.Muted, TextAnchor.MiddleCenter, true, 1);
                UI.Bar(new Rect(r.x + 170f, y + 7f, r.width - 184f, 12f), t, ready ? c : Color.Lerp(c, Ink, 0.45f));
            }
            if (me.Holds < 0) return;
            // The piece they hold, over it.
            var box = new Rect(r.x, r.y - 104f, r.width, 94f);
            UI.Panel(box, Color.Lerp(Ink, new Color(0.45f, 0.33f, 0.05f, 0.9f), 0.4f + 0.3f * UI.Pulse(5f)));
            var shape = Shapes.All[me.Holds][0];
            const float cell = 22f;
            foreach (var pose in Shapes.All[me.Holds]) if (pose.Deep == 1 && pose.High <= 2) { shape = pose; break; }
            var color = FallScene.Of(me.Holds + 1);
            for (int i = 0; i < 4; i++)
            {
                var at = new Vector2(box.x + 66f + (shape.X[i] - shape.Wide * 0.5f) * cell, box.center.y + (shape.High * 0.5f - shape.Y[i] - 1f) * cell);
                UI.Fill(new Rect(at.x + 1f, at.y + 1f, cell - 2f, cell - 2f), color);
                UI.Fill(new Rect(at.x + 1f, at.y + 1f, cell - 2f, 4f), Color.Lerp(color, Color.white, 0.5f));
            }
            var says = new Rect(box.x + 126f, box.y + 14f, box.width - 138f, 34f);
            string drop = Controls.Say("Hold R click", "Hold LT");
            UI.Text(says, "YOUR PIECE", 18, Gold, TextAnchor.MiddleCenter, true, 1);
            UI.Text(new Rect(says.x, says.yMax, says.width, says.height), drop, UI.Fits(drop, says.width, 17), Color.white, TextAnchor.MiddleCenter, true, 1);
        }

        void Mark(FallState s, Rect v, int p, Vector3 at, string name, Color c)
        {
            float far = (at - s.Runners[p].Eye).magnitude;
            bool ahead = find(p, at, out var q);
            float off = Geo.Wrap(Geo.YawOf(Geo.Flat(at - s.Runners[p].At)) - s.Runners[p].Yaw);
            bool inside = ahead && q.x > 0.05f && q.x < 0.95f;
            var here = inside ? new Vector2(v.x + q.x * v.width, Mathf.Clamp(q.y * UI.H, 410f, UI.H - 290f)) : new Vector2(off < 0f ? v.x + 50f : v.xMax - 50f, UI.H * 0.5f);
            float a = inside ? Mathf.Clamp01((far - 2.4f) * 0.8f) : 0.95f;
            if (a <= 0f) return;
            UI.Text(new Rect(here.x - 80f, here.y - 26f, 160f, 26f), inside ? name : off < 0f ? "<" : ">", inside ? 19 : 30, UI.Alpha(c, a), TextAnchor.MiddleCenter, true, 1);
            UI.Text(new Rect(here.x - 60f, here.y - 2f, 120f, 22f), inside ? Mathf.RoundToInt(far) + " m" : name, 15, UI.Alpha(inside ? Color.white : c, a), TextAnchor.MiddleCenter, true, 1);
        }

        // ---------------------------------------------------------------- the end

        void Ending(FallState s, Rect v, int p, Runner me)
        {
            bool won = s.Outcome == p + 1, draw = s.Outcome == 3;
            // Whoever is under a block sees nothing, and then the pit from outside.
            if (me.Dead) UI.Fill(v, new Color(0.01f, 0.01f, 0.015f, Mathf.Clamp01(1.9f - over * 2.4f)));
            if (over < 0.45f) return;
            float a = Mathf.Clamp01((over - 0.45f) * 4f);
            UI.Vignette(v, won ? new Color(0.02f, 0.08f, 0.10f, 0.5f * a) : new Color(0.03f, 0.03f, 0.04f, 0.8f * a));
            UI.Text(new Rect(v.x, 180f, v.width, 100f), draw ? "BOTH FLATTENED" : won ? "LAST ONE STANDING" : "FLATTENED", 80, UI.Alpha(won ? Gold : draw ? Color.white : Red, a), TextAnchor.MiddleCenter, true, 4);
            string rowsSaid = s.Lines == 1 ? "1 row" : s.Lines + " rows";
            UI.Text(new Rect(v.x, 272f, v.width, 44f), Clock(s.Time) + "  ·  level " + s.Level + "  ·  " + rowsSaid + " cleared", 28, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, true, 2);
        }
    }
}
