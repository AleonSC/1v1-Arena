using Ships.Sim;
using UnityEngine;

namespace Ships
{
    /// <summary>What each of the two sees over their own view. Drawn from the state alone, so it's the same on both machines.</summary>
    public sealed class ShipHud
    {
        static readonly Color Water = new Color(0.30f, 0.74f, 0.92f), Red = new Color(1f, 0.32f, 0.24f), Green = new Color(0.5f, 0.92f, 0.52f), Gold = new Color(1f, 0.8f, 0.36f),
            Ink = new Color(0.05f, 0.06f, 0.075f, 0.74f), Rail = new Color(1f, 1f, 1f, 0.22f);

        sealed class Own { public string News = ""; public Color NewsColor; public float NewsLeft, Hurt, Hit, Fresh; }

        readonly ShipView view;
        readonly Own[] own = { new Own(), new Own() };
        float lastTime;

        public ShipHud(ShipView view) => this.view = view;

        void News(int who, string what, Color c, float seconds = 2f) { own[who].News = what; own[who].NewsColor = c; own[who].NewsLeft = seconds; }

        static string Where(Hole h) => h.Side == 0f ? "IN THE STERN" : h.Y < 0.1f ? "BELOW THE WATERLINE" : h.Side < 0f ? "ON THE LEFT" : "ON THE RIGHT";

        public void React(ShipState s, Moment m)
        {
            int who = Mathf.Min(m.Who, 1), other = 1 - who;
            switch (m.Kind)
            {
                case Happening.Holed:
                    own[who].Hurt = own[who].Fresh = 1f;
                    own[other].Hit = own[other].Fresh = 1f;
                    var h = s.Ships[who].Holes[Mathf.Min(m.What, Rules.MostHoles - 1)];
                    bool wider = h.Size > 1.05f;
                    News(who, wider ? "A HOLE GOT BIGGER" : "HOLED " + Where(h), Red, 2.4f);
                    News(other, wider ? "HIT  ·  same hole, twice the leak" : h.Y < 0.1f ? "HIT BELOW THE WATERLINE" : "HIT", Green, 1.6f);
                    break;
                case Happening.Ripped: News(who, "SAIL TORN  ·  you're slower", Red, 1.8f); News(other, "THROUGH THEIR SAIL", Green, 1.4f); break;
                case Happening.Splash: News(who, "MISSED", UI.Muted, 0.9f); break;
                case Happening.OnRock: News(who, "HIT A ROCK", UI.Muted, 1f); break;
                case Happening.Floored: News(who, "KNOCKED DOWN", Red, 1.4f); break;
                case Happening.Aground: News(who, "YOU HIT A ROCK", Red, 2.4f); break;
                case Happening.Rammed: News(who, "RAMMED", Red, 2f); break;
                case Happening.Squall: News(0, "THE SQUALL  ·  waves come over the side", Gold, 4f); News(1, "THE SQUALL  ·  waves come over the side", Gold, 4f); break;
            }
        }

        public void Draw(ShipState s)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                foreach (var o in own)
                {
                    o.NewsLeft -= dt;
                    o.Hurt = Mathf.MoveTowards(o.Hurt, 0f, dt * 1.1f);
                    o.Hit = Mathf.MoveTowards(o.Hit, 0f, dt * 2.4f);
                    o.Fresh = Mathf.MoveTowards(o.Fresh, 0f, dt * 0.9f);
                }
            }
            int shown = 0;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                shown++;
                Draw(s, new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H), p);
            }
            if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3f, 0f, 6f, UI.H), new Color(0.02f, 0.02f, 0.03f, 1f));
        }

        void Draw(ShipState s, Rect v, int p)
        {
            Ship me = s.Ships[p], foe = s.Ships[1 - p];
            var o = own[p];
            if (s.Outcome != 0) { Ending(s, v, p); return; }
            float full = Mathf.InverseLerp(0.7f, 1f, me.Flood);
            if (full > 0f) UI.Vignette(v, new Color(0.02f, 0.13f, 0.2f, full * (0.45f + 0.35f * UI.Pulse(5f))));
            if (o.Hurt > 0f) UI.Vignette(v, new Color(0.6f, 0.03f, 0.01f, 0.6f * o.Hurt));

            bool gun = Hull.IsGun(me.Post);
            Foe(s, v, p, gun);
            if (gun) AtGun(s, v, p, o);
            else UI.Circle(new Vector2(v.center.x, UI.H / 2f), 2.4f, new Color(1f, 1f, 1f, 0.55f));
            if (o.NewsLeft > 0f) UI.Text(new Rect(v.x, 236f, v.width, 46f), o.News, 28, UI.Alpha(o.NewsColor, Mathf.Clamp01(o.NewsLeft * 3f)), TextAnchor.MiddleCenter, true, 2);

            float wide = v.width < 1000f ? 262f : 300f;
            Tank(new Rect(v.x + 26f, UI.H - 162f, wide, 98f), me, "YOUR SHIP", Make.PlayerColors[p], Lasts(s, me), o.Hurt);
            Tank(new Rect(v.xMax - 26f - wide, UI.H - 162f, wide, 98f), foe, Make.PlayerName(1 - p).ToUpperInvariant() + "'S SHIP", Make.PlayerColors[1 - p], -1f, o.Hit);
            Helm(new Vector2(v.center.x, UI.H - 112f), me);
            Prompt(s, v, p, me);
        }

        // ---------------------------------------------------------------- the two ships

        /// <summary>Seconds until a ship is full if nobody does anything about it.</summary>
        static float Lasts(ShipState s, Ship ship)
        {
            float squall = s.Squall, rate = Rules.SquallSlop * squall;
            for (int i = 0; i < ship.HoleCount; i++) rate += Rules.Leak * ship.Holes[i].Flow * (1f + Rules.SquallLeak * squall);
            return rate < 1e-4f ? -1f : (1f - ship.Flood) / rate;
        }

        static void Tank(Rect r, Ship ship, string name, Color color, float lasts, float flash)
        {
            UI.Panel(r, Color.Lerp(Ink, new Color(0.5f, 0.12f, 0.08f, 0.85f), flash * 0.7f));
            UI.Text(new Rect(r.x + 16f, r.y + 8f, r.width - 32f, 26f), name, 18, color, TextAnchor.MiddleLeft, true, 1);
            bool bad = ship.Flood > 0.7f;
            var water = bad ? Color.Lerp(Water, Red, 0.35f + 0.65f * UI.Pulse(7f)) : Water;
            UI.Text(new Rect(r.x + 16f, r.y + 8f, r.width - 32f, 26f), Mathf.RoundToInt(Mathf.Clamp01(ship.Flood) * 100f) + "%", 22, water, TextAnchor.MiddleRight, true, 1);
            UI.Bar(new Rect(r.x + 16f, r.y + 38f, r.width - 32f, 18f), Mathf.Clamp01(ship.Flood), water);
            // A dot for every hole: larger for larger ones, brighter while water comes through.
            float x = r.x + 24f;
            for (int i = 0; i < ship.HoleCount; i++)
            {
                var h = ship.Holes[i];
                float size = 4.2f + 1.6f * h.Size;
                UI.Circle(new Vector2(x, r.y + 77f), size + 1.6f, new Color(0f, 0f, 0f, 0.6f));
                UI.Circle(new Vector2(x, r.y + 77f), size, Color.Lerp(new Color(0.42f, 0.5f, 0.55f), Water, Mathf.Clamp01(h.Flow / Mathf.Max(0.1f, h.Size))));
                x += 17f;
            }
            string note = ship.HoleCount == 0 ? "no holes" : lasts > 0f && lasts < 240f && ship.HoleCount <= 6 ? "full in " + Mathf.CeilToInt(lasts) + " s" : "";
            UI.Text(new Rect(r.x + 16f, r.y + 62f, r.width - 32f, 28f), note, 16, lasts > 0f && lasts < 15f ? Red : UI.Muted, ship.HoleCount == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, true, 1);
        }

        /// <summary>Rudder and sail, in small: they stay as they are when nobody is at the wheel, so they're always worth a look.</summary>
        static void Helm(Vector2 at, Ship ship)
        {
            bool there = ship.Post == Post.Wheel;
            float a = there ? 1f : 0.55f;
            var r = new Rect(at.x - 128f, at.y - 34f, 256f, 82f);
            UI.Panel(r, UI.Alpha(Ink, there ? 0.8f : 0.5f));
            var track = new Rect(at.x - 104f, at.y + 6f, 168f, 6f);
            float mid = track.center.x;
            UI.Fill(track, UI.Alpha(Color.white, 0.22f * a));
            UI.Fill(new Rect(mid - 1.5f, track.y - 7f, 3f, 20f), UI.Alpha(Color.white, 0.5f * a));
            float to = mid + ship.Rudder * track.width * 0.5f;
            UI.Fill(new Rect(Mathf.Min(mid, to), track.y, Mathf.Abs(to - mid), 6f), UI.Alpha(Gold, a));
            UI.Circle(new Vector2(to, track.center.y), 9f, UI.Alpha(Gold, a));
            UI.Text(new Rect(track.x - 6f, at.y - 30f, 180f, 24f), ship.Rudder == 0f ? "STRAIGHT" : ship.Rudder < 0f ? "TURNING LEFT" : "TURNING RIGHT", 15, UI.Alpha(UI.Muted, a), TextAnchor.MiddleCenter, true, 1);
            var sail = new Rect(at.x + 88f, at.y - 24f, 18f, 52f);
            UI.Fill(sail, UI.Alpha(Color.white, 0.16f * a));
            float set = ship.Sail * sail.height;
            UI.Fill(new Rect(sail.x, sail.y, sail.width, set), UI.Alpha(new Color(0.94f, 0.9f, 0.8f), a));
            UI.Fill(new Rect(sail.x - 4f, sail.y + ship.SailWant * sail.height - 1.5f, sail.width + 8f, 3f), UI.Alpha(Gold, a));
            UI.Text(new Rect(sail.center.x - 40f, at.y + 27f, 80f, 20f), "SAIL", 13, UI.Alpha(UI.Muted, a), TextAnchor.MiddleCenter, true, 1);
            UI.Text(new Rect(track.x - 6f, at.y + 18f, 180f, 24f), Mathf.RoundToInt(ship.Speed * 1.94f) + " KNOTS", 15, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, true, 1);
        }

        void Prompt(ShipState s, Rect v, int p, Ship me)
        {
            if (me.Floored > 0f || me.Bound != Post.Deck) return;
            bool first = p == 0 || Controls.SoloMachine;
            string use = Controls.Say(first ? "[Space]" : "[Right Shift]"), fire = Controls.Say(first ? "[Click]" : "[Enter]"), swap = Controls.Say(first ? "[E]" : "[O]") + " wheel", what;
            if (me.GunsNext)
            {
                int to = ShipSim.GunFor(me, s.Ships[1 - p]) - Post.PortAft;
                swap = Controls.Say(first ? "[E]" : "[O]") + (to < 2 ? " left guns" : " right guns") + (me.Guns[to].Ready || me.Post == Post.Deck ? "" : " (not loaded)"); // on deck the line is long enough
            }
            var near = me.Post == Post.Deck ? Hull.Near(me.Spot) : Post.Deck;
            bool wet = me.Post == Post.Deck && me.Wading > 0.01f;
            if (me.Post == Post.Wheel) what = Controls.Say(first ? "[A] [D] steer   [W] [S] sail   " : "[Arrows] steer, sail   ") + swap + "   " + use + " let go";
            else if (Hull.IsGun(me.Post)) what = (me.Manned.Ready ? fire + " fire   " : "spam " + fire + " to load faster   ") + swap + "   " + use + " let go";
            else if (near == Post.Wheel) what = use + " take the wheel   " + swap;
            else if (near != Post.Deck) what = use + " man this gun" + (me.Guns[near - Post.PortAft].Ready ? "" : " (not loaded)") + "   " + swap;
            else what = swap;
            if (wet) what = (me.Dip > 0f ? "let go to throw" : "hold " + fire + " to bail") + "   " + what;
            UI.Text(new Rect(v.x, UI.H - 212f, v.width, 34f), what, 21, Color.white, TextAnchor.MiddleCenter, true, 1);
            if (me.Dip <= 0f && !(me.Toss > 0f)) return;
            var r = new Rect(v.center.x - 70f, UI.H - 238f, 140f, 12f);
            UI.Bar(r, me.Dip, Water);
        }

        // ---------------------------------------------------------------- the other ship

        static bool On(Camera cam, Rect v, Vector3 world, out Vector2 at)
        {
            var q = cam.WorldToViewportPoint(world);
            at = new Vector2(v.x + q.x * v.width, (1f - q.y) * UI.H);
            return q.z > 0f;
        }

        /// <summary>Where the other ship is: over it while it's in view, and at the edge of the view when it isn't.</summary>
        void Foe(ShipState s, Rect v, int p, bool gun)
        {
            var cam = view.Camera(p);
            var foe = s.Ships[1 - p];
            float far = (foe.At - s.Ships[p].At).magnitude;
            var color = Make.PlayerColors[1 - p];
            bool ahead = On(cam, v, s.Lies[1 - p].Out(new Vector3(0f, 9.6f, 0.8f)), out var at);
            string metres = Mathf.RoundToInt(far) + " m";
            if (ahead && at.x > v.x + 40f && at.x < v.xMax - 40f)
            {
                if (gun) return; // the ladder says how far it is
                at.y = Mathf.Clamp(at.y, 300f, UI.H * 0.6f);
                UI.Text(new Rect(at.x - 80f, at.y - 30f, 160f, 26f), metres, 18, UI.Alpha(color, 0.95f), TextAnchor.MiddleCenter, true, 1);
                return;
            }
            var to = foe.At - s.Ships[p].At;
            float off = Mathf.DeltaAngle(cam.transform.eulerAngles.y, Geo.YawOf(to));
            float x = off < 0f ? v.x + 44f : v.xMax - 44f;
            UI.Text(new Rect(x - 60f, UI.H * 0.5f - 26f, 120f, 34f), off < 0f ? "◄" : "►", 30, UI.Alpha(color, 0.9f), TextAnchor.MiddleCenter, true, 2);
            UI.Text(new Rect(x - 60f, UI.H * 0.5f + 6f, 120f, 26f), metres, 17, Color.white, TextAnchor.MiddleCenter, true, 1);
        }

        /// <summary>
        /// A ladder of distances under the aim: the shot passes through every rung on its way down. The bright one is as far off
        /// as the other ship is now.
        /// </summary>
        void AtGun(ShipState s, Rect v, int p, Own o)
        {
            var me = s.Ships[p];
            var g = me.Manned;
            var cam = view.Camera(p);
            ShipSim.Bore(me, me.Post - Post.PortAft, s.Lies[p], out var muzzle, out var way);
            var flat = new Vector2(way.x, way.z);
            float level = flat.magnitude, sea = 0f, foe = (s.Ships[1 - p].At - Geo.Flat(muzzle)).magnitude;
            flat /= level;
            Vector3 Pass(float far)
            {
                float t = far / (level * Rules.ShotSpeed);
                return muzzle + way * (Rules.ShotSpeed * t) + Vector3.down * (0.5f * Rules.Gravity * t * t);
            }
            float ready = g.Ready ? 1f : 0.45f;
            var last = Vector2.zero;
            bool any = false;
            for (int far = 15; far <= 120; far += 5)
            {
                var q = Pass(far);
                if (q.y < sea - 1.5f) break;
                if (!On(cam, v, q, out var at)) continue;
                if (any) for (int k = 1; k <= 2; k++) UI.Circle(Vector2.Lerp(last, at, k / 2f), 1.3f, UI.Alpha(Color.white, 0.35f * ready));
                last = at; any = true;
                if (far % 20 != 0 || Mathf.Abs(far - foe) < 7f) continue;
                UI.Fill(new Rect(at.x - 11f, at.y - 1f, 22f, 2f), UI.Alpha(Color.white, 0.75f * ready));
                UI.Text(new Rect(at.x + 15f, at.y - 11f, 60f, 22f), far.ToString(), 14, UI.Alpha(Color.white, 0.7f * ready), TextAnchor.MiddleLeft, true, 1);
            }
            var mark = Pass(foe);
            if (mark.y > sea - 6f && On(cam, v, mark, out var here))
            {
                bool wet = mark.y < sea - 0.4f;
                var c = !g.Ready ? UI.Muted : wet ? Gold : Red;
                for (int k = -1; k <= 1; k += 2)
                {
                    UI.Fill(new Rect(here.x + (k < 0 ? -34f : 14f), here.y - 1.5f, 20f, 3f), c);
                    UI.Fill(new Rect(here.x + k * 34f - (k < 0 ? 0f : 3f), here.y - 7f, 3f, 14f), c);
                }
                UI.Circle(here, 2.6f, c);
                UI.Text(new Rect(here.x + 42f, here.y - 14f, 200f, 28f), Mathf.RoundToInt(foe) + " m" + (wet ? "  ·  aim higher" : ""), 19, c, TextAnchor.MiddleLeft, true, 1);
            }
            if (o.Hit > 0f) UI.HitMarker(new Vector2(v.center.x, UI.H / 2f), o.Hit, 0f);
            if (g.Ready) return;
            var r = new Rect(v.center.x - 90f, UI.H / 2f + 196f, 180f, 12f);
            UI.Bar(r, g.Load, Gold);
            UI.Text(new Rect(r.x, r.y + 14f, r.width, 24f), "LOADING", 15, UI.Muted, TextAnchor.MiddleCenter, true, 1);
        }

        static void Ending(ShipState s, Rect v, int p)
        {
            bool won = s.Outcome == p + 1, draw = s.Outcome == 3;
            Ship me = s.Ships[p], foe = s.Ships[1 - p];
            UI.Vignette(v, won ? new Color(0.03f, 0.08f, 0.06f, 0.55f) : new Color(0.02f, 0.05f, 0.09f, 0.85f));
            string why = draw ? (me.Afloat ? "Just as much water in both ships" : "Both ships went down") : won ? (foe.Afloat ? "Less water in your ship" : "They went down with their ship") : me.Afloat ? "More water in your ship" : "The sea has your ship";
            UI.Text(new Rect(v.x, 180f, v.width, 100f), draw ? "NOBODY'S SEA" : won ? (foe.Afloat ? "STILL AFLOAT" : "SUNK THEM") : me.Afloat ? "OUTLASTED" : "SUNK", v.width < 1000f ? 60 : 80, won ? Gold : draw ? Color.white : Red, TextAnchor.MiddleCenter, true, 4);
            UI.Text(new Rect(v.x, 272f, v.width, 44f), why, 30, Color.white, TextAnchor.MiddleCenter, true, 2);
        }
    }
}
