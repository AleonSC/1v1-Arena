using System.Collections.Generic;
using Ships.Sim;
using UnityEngine;

namespace Ships
{
    /// <summary>
    /// What each of the two sees over their own view: black flags. The two at the top have the ships on them, and fill with sea as those do.
    /// Drawn from the state alone, so it's the same on both machines. The look comes from Mockups/BroadsideHud, and so do the measures (see ShipPens.U).
    /// </summary>
    public sealed class ShipHud
    {
        const float U = ShipPens.U;

        enum Sign { None, Skull, Cutlass }
        sealed class Own { public string News = ""; public Sign Sign; public float NewsLeft, NewsAge, Hurt, Hit; }

        readonly ShipView view;
        readonly Own[] own = { new Own(), new Own() };
        readonly List<(string Keys, string What)> hints = new List<(string, string)>();
        float lastTime, over;

        public ShipHud(ShipView view) => this.view = view;

        void News(int who, string what, Sign sign, float seconds = 2f) { var o = own[who]; o.News = what; o.Sign = sign; o.NewsLeft = seconds; o.NewsAge = 0f; }

        static string Where(Hole h) => h.Side == 0f ? "in the stern" : h.Y < 0.1f ? "below the waterline" : h.Side < 0f ? "on the left" : "on the right";

        public void React(ShipState s, Moment m)
        {
            int who = Mathf.Min(m.Who, 1), other = 1 - who;
            switch (m.Kind)
            {
                case Happening.Holed:
                    own[who].Hurt = 1f;
                    own[other].Hit = 1f;
                    var h = s.Ships[who].Holes[Mathf.Min(m.What, Rules.MostHoles - 1)];
                    bool wider = h.Size > 1.05f;
                    News(who, wider ? "A hole got bigger" : "Holed " + Where(h), Sign.Skull, 2.4f);
                    News(other, wider ? "Same hole, twice the leak" : h.Y < 0.1f ? "Hit below the waterline" : "Hit", Sign.Cutlass, 1.6f);
                    break;
                case Happening.Ripped: News(who, "Sail torn: you're slower", Sign.Skull, 1.8f); News(other, "Through their sail", Sign.Cutlass, 1.4f); break;
                case Happening.Splash: News(who, "Missed", Sign.None, 0.9f); break;
                case Happening.OnRock: News(who, "Hit a rock", Sign.None, 1f); break;
                case Happening.Floored: News(who, "Knocked down", Sign.Skull, 1.4f); break;
                case Happening.Aground: News(who, "You ran into a rock", Sign.Skull, 2.4f); break;
                case Happening.Rammed: News(who, "Rammed", Sign.Skull, 2f); break;
            }
        }

        public void Draw(ShipState s)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                over = s.Outcome != 0 ? over + dt : 0f;
                foreach (var o in own)
                {
                    o.NewsLeft -= dt;
                    o.NewsAge += dt;
                    o.Hurt = Mathf.MoveTowards(o.Hurt, 0f, dt * 1.1f);
                    o.Hit = Mathf.MoveTowards(o.Hit, 0f, dt * 2.4f);
                }
            }
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                Draw(s, new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H), p);
            }
        }

        void Draw(ShipState s, Rect v, int p)
        {
            var me = s.Ships[p];
            var o = own[p];
            if (s.Outcome != 0) { Ending(s, v, p); return; }
            float full = Mathf.InverseLerp(0.7f, 1f, me.Flood);
            if (full > 0f) UI.Vignette(v, new Color(0.02f, 0.13f, 0.2f, full * (0.45f + 0.35f * UI.Pulse(5f))));
            if (o.Hurt > 0f) UI.Vignette(v, new Color(0.6f, 0.03f, 0.01f, 0.6f * o.Hurt));

            bool gun = Hull.IsGun(me.Post);
            Foe(s, v, p, gun);
            if (gun) AtGun(s, v, p, o);
            else UI.Circle(new Vector2(v.center.x, UI.H / 2f), 2.4f, UI.Alpha(ShipPens.Bone, 0.6f));

            Flags(s, v, p);
            if (!GameManager.Paused) Clock(s, v); // the pause window needs the room
            Helm(v.center.x, me);
            Prompt(s, v, p, me);
            Say(v, o);
        }

        // ---------------------------------------------------------------- the two ships

        /// <summary>Seconds until a ship is full if nobody does anything about it.</summary>
        static float Lasts(ShipState s, Ship ship)
        {
            float squall = s.Squall, rate = Rules.SquallSlop * squall;
            for (int i = 0; i < ship.HoleCount; i++) rate += Rules.Leak * ship.Holes[i].Flow * (1f + Rules.SquallLeak * squall);
            return rate < 1e-4f ? -1f : (1f - ship.Flood) / rate;
        }

        /// <summary>On either side of the score, everyone's under their own points.</summary>
        void Flags(ShipState s, Rect v, int p)
        {
            for (int who = 0; who < 2; who++)
                Flag(s, v, who, who == p && !NetSession.Watching ? "Your ship" : Make.PlayerName(who) + "'s ship", who == p && s.Outcome == 0 ? Lasts(s, s.Ships[who]) : -1f, who == p ? own[p].Hurt : own[p].Hit);
        }

        /// <summary>A ship on a torn flag. The sea on it stands as high as the water in the ship.</summary>
        static void Flag(ShipState s, Rect v, int who, string name, float lasts, float flash)
        {
            const float Wide = 512f, Score = 326f; // the score is 620 wide
            var ship = s.Ships[who];
            bool right = who == 1;
            float u = U * Mathf.Min(1f, (v.width / 2f - Score - 8f) / (Wide * U)), wide = Wide * u, flood = Mathf.Clamp01(ship.Flood);
            float x = ShipPens.Pixels(right ? v.center.x + Score : v.center.x - Score - wide), top = -6f * u;
            float bad = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.62f, flood));
            var cloth = new Rect(x - 12f * u, top, 536f * u, 176f * u);
            ShipPens.Put("Flag", cloth, Color.white, right);

            float mid = right ? x + wide - 330f * u : x + 330f * u, line = 112f * u, way = right ? -1f : 1f;
            var boat = new Rect(mid - 160f * u, line - 88f * u, 320f * u, 112f * u);
            ShipPens.Put("Ship", boat, Color.white, right);
            ShipPens.Put("Pennant", boat, Pixel.TeamInk[who], right);

            // The sea: its waves, which are 16 high, and under them the rest of it in the shape of the flag.
            var water = Color.Lerp(ShipPens.Sea, ShipPens.RedSea, bad);
            float level = ShipPens.Pixels((Mathf.Lerp(122f, 36f, flood) + Mathf.Sin(Time.unscaledTime * 1.7f + who) * 1.2f) * u), crest = ShipPens.Pixels(8f * u), below = level + crest;
            water.a = 0.64f + (flood > 0.7f ? 0.22f * UI.Pulse(7f) : 0f);
            var waves = new Rect(x, level - crest, wide, crest * 2f);
            var roll = new Rect(Mathf.Repeat(Time.unscaledTime * 0.35f, 1f) * -way, 0f, wide / (64f * u), 1f);
            ShipPens.Part("Wave", waves, roll, water);
            float deep = (cloth.yMax - below) / cloth.height;
            ShipPens.Part("FlagShape", new Rect(cloth.x, below, cloth.width, cloth.yMax - below), right ? new Rect(1f, 0f, -1f, deep) : new Rect(0f, 0f, 1f, deep), water);
            ShipPens.Part("Foam", waves, roll, Color.Lerp(ShipPens.Foam, ShipPens.RedFoam, bad));

            for (int i = 0; i < ship.HoleCount; i++)
            {
                var h = ship.Holes[i];
                float size = 18.7f * u * (0.75f + 0.25f * h.Size) * (i == ship.HoleCount - 1 ? 1f + 0.8f * flash : 1f);
                var at = new Vector2(mid + way * h.Z * 15.5f * u, line - Mathf.Clamp(h.Y, -1f, 1.2f) * 13.5f * u);
                ShipPens.Put("Hole", at, size * 1.32f, Color.Lerp(ShipPens.Blood, Color.white, bad * 0.85f));
                ShipPens.Put("Hole", at, size, ShipPens.Cloth);
            }
            if (flash > 0f) ShipPens.Put("FlagShape", cloth, UI.Alpha(ShipPens.Blood, 0.45f * flash), right);

            float edge = right ? x + wide - 24f * u : x + 24f * u;
            int align = right ? 1 : -1;
            ShipPens.Write(edge, 27f * u, name, 24f * u, Pixel.TeamInk[who], align, 2.6f * u);
            ShipPens.Write(edge, 80f * u, Mathf.RoundToInt(flood * 100f) + "%", 60f * u, Color.Lerp(ShipPens.Bone, ShipPens.Blush, bad), align, 3.4f * u);
            if (lasts > 0f && lasts < 240f) ShipPens.Write(edge, 107f * u, "Full in " + Mathf.CeilToInt(lasts) + " s", 24f * u, lasts < 15f && !Pixel.Tick(0.5f) ? ShipPens.Alarm : ShipPens.Bone, align, 3.4f * u);
        }

        static void Clock(ShipState s, Rect v)
        {
            int left = Mathf.CeilToInt(s.Clock);
            bool squall = s.Squall > 0f;
            ShipPens.Rag(new Rect(v.center.x - 84f * U, 74f * U, 168f * U, 54f * U));
            ShipPens.Write(v.center.x, 118f * U, $"{left / 60}:{left % 60:00}", 46f * U, left <= 10 && Pixel.Tick(0.5f) ? Color.white : squall ? ShipPens.Alarm : ShipPens.Bone);
            if (!squall) return;
            float wide = 272f * U * Mathf.SmoothStep(0f, 1f, (Rules.Seconds - Rules.SquallAt - s.Clock) / 0.3f);
            ShipPens.Rag(new Rect(v.center.x - wide / 2f, 138f * U, wide, 34f * U));
            if (wide > 260f * U) ShipPens.Write(v.center.x, 163f * U, "Squall: waves come in", 24f * U, ShipPens.Blush);
        }

        /// <summary>What has just happened. The cloth is pulled open.</summary>
        static void Say(Rect v, Own o)
        {
            if (o.NewsLeft <= 0f) return;
            float size = 42f * U, sign = o.Sign == Sign.None ? 0f : 62f * U, text = ShipPens.Measure(o.News, size), wide = text + sign + 64f * U;
            float open = Mathf.SmoothStep(0f, 1f, Mathf.Min(o.NewsAge / 0.14f, o.NewsLeft / 0.12f)), y = 212f * U, x = v.center.x - wide / 2f;
            ShipPens.Rag(new Rect(v.center.x - wide * open / 2f, y - 34f * U, wide * open, 64f * U));
            if (open < 0.95f) return;
            if (o.Sign == Sign.Skull) ShipPens.Put("Skull", new Vector2(x + 48f * U, y - 1f * U), 48f * U, ShipPens.Blood);
            if (o.Sign == Sign.Cutlass) ShipPens.Put("Cutlass", new Vector2(x + 48f * U, y), 48f * U, Color.white);
            ShipPens.Write(x + 32f * U + sign, y + 13f * U, o.News, size, o.Sign == Sign.Skull ? ShipPens.Alarm : ShipPens.Bone, -1);
        }

        // ---------------------------------------------------------------- one's own hands

        /// <summary>
        /// Speed, guns, rudder and sail, which all stay as they are when nobody is there. The skull slides along its rope to the side the ship
        /// turns to; the red line under the sail is where it's going. Two guns on either side of it, as on the ship.
        /// </summary>
        static void Helm(float mid, Ship ship)
        {
            float X(float x) => mid + x * U;
            const float Rope = 818f * U, Foot = 871f * U, Small = 23f * U;
            ShipPens.Put("Helm", new Rect(X(-304f), 764f * U, 608f * U, 144f * U), Color.white);

            ShipPens.Write(X(-246f), 831f * U, Mathf.RoundToInt(ship.Speed * 1.94f).ToString(), 40f * U, ShipPens.Bone);
            ShipPens.Write(X(-246f), Foot, "Knots", Small, ShipPens.Dim);

            float to = X(ship.Rudder * 84f);
            UI.Fill(new Rect(Mathf.Min(mid, to), Rope - 3.5f * U, Mathf.Abs(to - mid), 7f * U), ShipPens.Blood);
            UI.Circle(new Vector2(to, Rope), 17f * U, ShipPens.Cloth); // or the rope shows through its eyes
            ShipPens.Put("Skull", new Vector2(to, Rope), 60f * U, ShipPens.Bone, ship.Rudder * 28f);
            ShipPens.Write(mid, Foot, ship.Rudder == 0f ? "Straight" : ship.Rudder < 0f ? "Turning left" : "Turning right", Small, ShipPens.Dim);

            for (int i = 0; i < ship.Guns.Length; i++)
            {
                bool here = ship.Post - Post.PortAft == i;
                var g = ship.Guns[i];
                var at = new Vector2(X((i < 2 ? -1f : 1f) * (i % 2 == 0 ? 136f : 176f)), Rope);
                UI.Circle(at, (here ? 17f : 16f) * U, ShipPens.Bone);
                UI.Circle(at, (here ? 13f : 14f) * U, ShipPens.Cloth);
                if (g.Ready) UI.Circle(at, 9.5f * U, ShipPens.Bone);
                else if (g.Load > 0.01f) ShipPens.Ring(at, 7.5f * U, 6f * U, g.Load, ShipPens.Blood);
                if (here) UI.Fang(new Rect(at.x - 8f * U, at.y - 30f * U, 16f * U, 10f * U), ShipPens.Blood);
            }
            ShipPens.Write(X(-156f), Foot, "Guns", Small, ShipPens.Dim);
            ShipPens.Write(X(156f), Foot, "Guns", Small, ShipPens.Dim);

            // The sail's lower edge is at the bottom of its picture, however little of it is out.
            const float Yard = 793f * U;
            float set = 48f * Mathf.Clamp01(ship.Sail);
            ShipPens.Part("Sail", new Rect(X(222f), Yard, 48f * U, (set + 8f) * U), new Rect(0f, 0f, 1f, (set + 8f) / 64f), ShipPens.Bone);
            UI.Fill(new Rect(X(219.5f), Yard - 5f * U, 53f * U, 5f * U), ShipPens.Bone);
            UI.Fill(new Rect(X(216f), Yard + (48f * ship.SailWant + 1f) * U, 60f * U, 3.4f * U), ShipPens.Blood);
            ShipPens.Write(X(246f), Foot, "Sail", Small, ShipPens.Dim);
        }

        void Prompt(ShipState s, Rect v, int p, Ship me)
        {
            if (me.Floored > 0f || me.Bound != Post.Deck) return;
            string use = Controls.Say("[Space]", "[A]"), fire = Controls.Say("[Click]", "[RT]"), swap = "Wheel";
            if (me.GunsNext)
            {
                int to = ShipSim.GunFor(me, s.Ships[1 - p]) - Post.PortAft;
                swap = (to < 2 ? "Left guns" : "Right guns") + (me.Guns[to].Ready ? "" : " (not loaded)");
            }
            var near = me.Post == Post.Deck ? Hull.Near(me.Spot) : Post.Deck;
            hints.Clear();
            if (me.Post == Post.Deck && me.Wading > 0.01f) hints.Add((fire, me.Dip > 0f ? "Let go to throw" : "Hold to bail"));
            if (Hull.IsGun(me.Post)) hints.Add((fire, me.Manned.Ready ? "Fire" : "Spam to load faster"));
            if (me.Post == Post.Wheel)
            {
                if (Controls.OnPad) hints.Add(("[Left stick]", "Steer, sail"));
                else { hints.Add((Controls.Say("[A] [D]"), "Steer")); hints.Add((Controls.Say("[W] [S]"), "Sail")); }
            }
            if (near == Post.Wheel) hints.Add((use, "Take the wheel"));
            else if (near != Post.Deck) hints.Add((use, "Man this gun" + (me.Guns[near - Post.PortAft].Ready ? "" : " (not loaded)")));
            hints.Add((Controls.Say("[E]", "[LT]"), swap));
            if (me.Post != Post.Deck) hints.Add((use, "Let go"));

            const float Gap = 28f, Ends = 30f;
            float Wide(float k) { float w = Gap * k * (hints.Count - 1); foreach (var h in hints) w += ShipPens.HintWidth(h.Keys, h.What, k); return w; }
            float k = U, wide = Wide(k), room = v.width - (Ends * 2f + 20f) * U;
            if (wide > room) { k *= room / wide; wide = Wide(k); } // keys that were moved can have long names
            float x = v.center.x - wide / 2f, y = 732f * U;
            ShipPens.Rag(new Rect(x - Ends * U, y - 28f * U, wide + Ends * 2f * U, 54f * U));
            foreach (var h in hints)
            {
                ShipPens.Hint(x, y, h.Keys, h.What, k);
                x += ShipPens.HintWidth(h.Keys, h.What, k) + Gap * k;
            }

            if (me.Dip <= 0f && !(me.Toss > 0f)) return;
            ShipPens.Rag(new Rect(v.center.x - 112f * U, 640f * U, 224f * U, 38f * U));
            var r = new Rect(v.center.x - 96f * U, 650f * U, 192f * U, 16f * U);
            UI.Panel(r, ShipPens.Bone, true);
            UI.Panel(Pixel.Grow(r, -2.6f * U), ShipPens.Cloth, true);
            r = Pixel.Grow(r, -4.4f * U);
            r.width *= Mathf.Clamp01(me.Dip);
            UI.Fill(r, ShipPens.Sea);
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
            var to = foe.At - s.Ships[p].At;
            var color = Pixel.TeamInk[1 - p];
            bool ahead = On(cam, v, s.Lies[1 - p].Out(new Vector3(0f, 9.6f, 0.8f)), out var at);
            string metres = Mathf.RoundToInt(to.magnitude) + " m";
            if (ahead && at.x > v.x + 40f && at.x < v.xMax - 40f)
            {
                if (gun) return; // the rungs say how far it is
                at.y = Mathf.Clamp(at.y, 356f, UI.H * 0.6f);
                UI.Fang(new Rect(at.x - 15f, at.y - 20f, 30f, 20f), ShipPens.Cloth);
                UI.Fang(new Rect(at.x - 10f, at.y - 18f, 20f, 14f), color);
                ShipPens.Write(at.x, at.y - 28f, metres, 30f * U, color, 0, 3f * U);
                return;
            }
            bool left = Mathf.DeltaAngle(cam.transform.eulerAngles.y, Geo.YawOf(to)) < 0f;
            var tip = new Vector2(left ? v.x + 48f : v.xMax - 48f, UI.H * 0.5f - 20f);
            var was = GUI.matrix;
            GUIUtility.RotateAroundPivot(left ? -90f : 90f, tip * UI.Scale); // it wants real pixels
            UI.Triangle(new Rect(tip.x - 25f, tip.y - 23f, 50f, 42f), ShipPens.Cloth);
            UI.Triangle(new Rect(tip.x - 17f, tip.y - 14f, 34f, 28f), color);
            GUI.matrix = was;
            ShipPens.Write(left ? v.x + 24f : v.xMax - 24f, tip.y + 62f, metres, 28f * U, ShipPens.Bone, left ? -1 : 1, 3f * U);
        }

        /// <summary>
        /// Rungs of distances under the aim: the shot passes through every one on its way down. The ring is as far off as the other ship
        /// is now, and red when the shot would get there. While the gun is loaded a fuse burns round it.
        /// </summary>
        void AtGun(ShipState s, Rect v, int p, Own o)
        {
            var me = s.Ships[p];
            var g = me.Manned;
            var cam = view.Camera(p);
            ShipSim.Bore(me, me.Post - Post.PortAft, s.Lies[p], out var muzzle, out var way);
            var flat = new Vector2(way.x, way.z);
            float level = flat.magnitude, sea = 0f, foe = (s.Ships[1 - p].At - Geo.Flat(muzzle)).magnitude;
            Vector3 Pass(float far)
            {
                float t = far / (level * Rules.ShotSpeed);
                return muzzle + way * (Rules.ShotSpeed * t) + Vector3.down * (0.5f * Rules.Gravity * t * t);
            }
            var mark = Pass(foe);
            bool there = On(cam, v, mark, out var here) && mark.y > sea - 6f;
            for (int far = 20; far <= 120; far += 20)
            {
                var q = Pass(far);
                if (q.y < sea - 1.5f) break;
                if (!On(cam, v, q, out var at) || there && Mathf.Abs(at.y - here.y) < 44f * U) continue; // not under the ring
                float k = (1.1f - far * 0.004f) * U;
                ShipPens.Put("Rung", new Rect(at.x - 24f * k, at.y - 12f * k, 48f * k, 24f * k), UI.Alpha(Color.white, g.Ready ? 1f : 0.6f));
                ShipPens.Write(at.x + 26f * U, at.y + 8f * U, far.ToString(), 24f * U, UI.Alpha(ShipPens.Bone, g.Ready ? 1f : 0.6f), -1, 3f * U);
            }
            if (!there) here = new Vector2(v.center.x, UI.H / 2f);
            float words = here.x + 46f * U, foot = here.y + 11f * U;
            if (!g.Ready)
            {
                ShipPens.Put("Fuse", here, 80f * U, Color.white);
                var end = ShipPens.Ring(here, 30f * U, 7f * U, g.Load, ShipPens.Blood);
                ShipPens.Put("Spark", end, (44f + 8f * UI.Pulse(23f)) * U, Color.white);
                ShipPens.Write(words, foot, there ? Mathf.RoundToInt(foe) + " m, loading" : "Loading", 32f * U, ShipPens.Bone, -1, 3f * U);
            }
            else
            {
                bool wet = !there || mark.y < sea - 0.4f; // far too low, and the ring waits in the middle
                ShipPens.Put("Aim", here, 80f * U, wet ? ShipPens.Bone : ShipPens.Blood);
                ShipPens.Write(words, foot, Mathf.RoundToInt(foe) + " m" + (wet ? ", aim higher" : ""), 32f * U, wet ? ShipPens.Bone : ShipPens.Alarm, -1, 3f * U);
            }
            if (o.Hit > 0f) UI.HitMarker(new Vector2(v.center.x, UI.H / 2f), o.Hit, 0f);
        }

        // ---------------------------------------------------------------- when it's over

        void Ending(ShipState s, Rect v, int p)
        {
            bool won = s.Outcome == p + 1, draw = s.Outcome == 3;
            Ship me = s.Ships[p], foe = s.Ships[1 - p];
            UI.Vignette(v, won ? new Color(0.03f, 0.08f, 0.06f, 0.55f) : new Color(0.02f, 0.05f, 0.09f, 0.85f));
            Flags(s, v, p);
            string why = draw ? (me.Afloat ? "Just as much water in both ships" : "Both ships went down") : won ? (foe.Afloat ? "Less water in your ship" : "They went down with their ship") : me.Afloat ? "More water in your ship" : "The sea has your ship";
            string big = draw ? "Nobody's sea" : won ? (foe.Afloat ? "Still afloat" : "Sunk them") : me.Afloat ? "Outlasted" : "Sunk";

            // It drops in. The arena's own stripe comes from 430 on, and only what is below the words may be under that.
            float down = Mathf.SmoothStep(0f, 1f, over / 0.35f), u = Mathf.Min(0.92f * U, (v.width - 40f) / 940f), x = v.center.x - 470f * u, y = 188f - (1f - down) * 80f;
            ShipPens.Put("Board", new Rect(x - 14f * u, y - 8f * u, 968f * u, 324f * u), UI.Alpha(Color.white, down));
            var c = won || draw ? ShipPens.Bone : ShipPens.Alarm;
            ShipPens.Put("Emblem", new Rect(x + 40f * u, y - 2f * u, 258f * u, 258f * u), UI.Alpha(won || draw ? Color.white : new Color(1f, 0.42f, 0.36f), down));
            float size = 138f * u, room = 560f * u;
            size *= Mathf.Min(1f, room / ShipPens.Measure(big, size));
            ShipPens.Write(x + 606f * u, y + 130f * u, big, size, UI.Alpha(c, down));
            UI.Fill(new Rect(x + 326f * u, y + 158f * u, 560f * u, 5f * u), UI.Alpha(ShipPens.Blood, down));
            ShipPens.Write(x + 606f * u, y + 202f * u, why, 38f * u, UI.Alpha(ShipPens.Blush, down));
        }
    }
}
