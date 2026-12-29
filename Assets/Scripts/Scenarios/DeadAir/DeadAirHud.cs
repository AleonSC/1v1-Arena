using Derelict.Sim;
using UnityEngine;

namespace Derelict
{
    /// <summary>What each of the two sees over their own view. Drawn from the state alone, so it's the same on both machines.</summary>
    public sealed class DeadAirHud
    {
        static readonly Color Gold = new Color(1f, 0.8f, 0.32f), Red = new Color(1f, 0.26f, 0.18f), Green = new Color(0.35f, 1f, 0.55f), Blue = new Color(0.55f, 0.82f, 1f), Ink = new Color(0.03f, 0.035f, 0.05f, 0.82f);

        string news = "";
        Color newsColor;
        float newsLeft, lastTime, bump;

        public void React(DeadAirState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What), here = s.Room;
            switch (m.Kind)
            {
                case Happening.Klaxon:
                    int room = n - Ship.Gaps;
                    if (room != here && Joined(s, room, here)) News("AIRLOCK OPENING NEXT DOOR", Red);
                    break;
                case Happening.LightsOut: if (n == here) News("LIGHTS OUT", Blue); break;
                case Happening.Blackout: News("BLACKOUT  ·  every door is open", Green); break;
                case Happening.Crushed: News("CAUGHT IN THE DOOR", Red); bump = 1f; break;
                case Happening.Forced: News("IT'S JAMMED OPEN", Green); break;
                case Happening.WrongRoom: News("NOBODY HERE  ·  signal " + Signal(s, n) + " m away", Gold); break;
                case Happening.Patched: News("SUIT PATCHED", Green); break;
                case Happening.Decoy: News("BEACON DOWN  ·  they see that, not you", Gold); break;
            }
        }

        void News(string what, Color c) { news = what; newsColor = c; newsLeft = 3f; }

        /// <summary>As the dead terminal has it: to the nearest 10 metres.</summary>
        static int Signal(DeadAirState s, int booth) => Mathf.RoundToInt((Ship.AllBooths[booth].Middle - Ship.AllBooths[s.Lair].Middle).magnitude / 10f) * 10;

        static bool Joined(DeadAirState s, int a, int b)
        {
            for (int i = 0; i < Ship.Gaps; i++) { var g = Ship.AllGaps[i]; if (s.Shut[i] < 0.5f && (g.A == a && g.B == b || g.A == b && g.B == a)) return true; }
            return false;
        }

        public void Draw(DeadAirState s)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint) { lastTime = now; newsLeft -= dt; bump = Mathf.MoveTowards(bump, 0f, dt * 2f); }
            int shown = 0;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                shown++;
                var v = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                bool intruder = p == s.Intruder, right = part.Value.x > 0f;
                if (intruder) DrawIntruder(s, v, p, right); else DrawOperator(s, v, p, right);
                Role(v, p, right, intruder ? "THE INTRUDER" : "THE OPERATOR", intruder ? "Find the control room they're in" : "Kill them before they find you");
            }
            if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3f, 0f, 6f, UI.H), new Color(0.02f, 0.02f, 0.03f, 1f));
        }

        /// <summary>In the outer top corner, clear of the scoreboard in split screen.</summary>
        static void Role(Rect v, int p, bool right, string what, string job)
        {
            var side = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            float x = right ? v.xMax - 430f : v.x + 30f;
            UI.Text(new Rect(x, 22f, 400f, 44f), what, 30, Make.PlayerColors[p], side, true, 2);
            UI.Text(new Rect(x, 62f, 400f, 34f), job, 22, UI.Muted, side, false, 1);
        }

        // ---------------------------------------------------------------- the intruder

        void DrawIntruder(DeadAirState s, Rect v, int p, bool right)
        {
            var mid = new Vector2(v.center.x, UI.H / 2f);
            bool mouse = p == 0 || Controls.SoloMachine;
            int room = s.Room;
            float choke = s.Choking, hurt = Mathf.Clamp01(1f - s.Hurt * 1.6f), wind = s.Drag.magnitude;
            if (s.Outcome == 0)
            {
                if (choke > 0f) UI.Vignette(v, new Color(0.02f, 0.05f, 0.12f, choke * (0.75f + 0.25f * UI.Pulse(5f))));
                if (hurt > 0f) UI.Vignette(v, new Color(0.7f, 0.05f, 0.02f, 0.6f * hurt));
                if (s.Health < 35f) UI.Vignette(v, new Color(0.5f, 0f, 0f, 0.25f + 0.2f * UI.Pulse(6f)));
                if (bump > 0f) UI.Fill(v, new Color(1f, 0.1f, 0.05f, 0.18f * bump));
            }
            if (Ending(s, v, s.Outcome == 1 ? "FOUND THEM" : s.Outcome == 2 ? "LOST IN SPACE" : s.Outcome == 3 ? "DEAD ABOARD" : "TOO SLOW", s.Outcome == 1 ? "There's nowhere left to hide" : s.Outcome == 2 ? "Out of the airlock" : s.Outcome == 3 ? "The ship got you" : "The ship has docked", s.Outcome == 1)) return;

            UI.Circle(mid, 4f, new Color(0f, 0f, 0f, 0.35f));
            UI.Circle(mid, 2.6f, new Color(1f, 1f, 1f, 0.75f));

            // The two things that call for running.
            bool blowing = s.Klaxon[room] > 0f || s.Outer[room] > 0f;
            if (blowing)
            {
                UI.Text(new Rect(v.x, 180f, v.width, 60f), s.Klaxon[room] > 0f ? "AIRLOCK OPENING" : "HOLD ON", 44 + Mathf.RoundToInt(4f * UI.Pulse(14f)), Color.Lerp(Red, Color.white, 0.4f * UI.Pulse(14f)), TextAnchor.MiddleCenter, true, 3);
                if (s.Klaxon[room] > 0f) UI.Text(new Rect(v.x, 236f, v.width, 34f), "Get out, or lock your boots", 24, Color.white, TextAnchor.MiddleCenter, true, 2);
            }
            else if (choke > 0.15f) UI.Text(new Rect(v.x, 190f, v.width, 60f), "NO AIR", 44, UI.Alpha(Blue, 0.6f + 0.4f * UI.Pulse(7f)), TextAnchor.MiddleCenter, true, 3);
            else if (s.Steaming(room)) UI.Text(new Rect(v.x, 190f, v.width, 60f), "STEAM  ·  GET OUT", 40, UI.Alpha(Red, 0.6f + 0.4f * UI.Pulse(9f)), TextAnchor.MiddleCenter, true, 3);
            if (newsLeft > 0f) UI.Text(new Rect(v.x, 262f, v.width, 46f), news, 28, UI.Alpha(newsColor, Mathf.Clamp01(newsLeft * 2f)), TextAnchor.MiddleCenter, true, 2);
            if (wind > 2f && !s.Boots) UI.Text(new Rect(v.x, mid.y + 104f, v.width, 40f), UI.Colored(Controls.Say(mouse ? "HOLD SPACE" : "HOLD R SHIFT"), s.Spent ? UI.Muted : Gold) + (s.Spent ? "  boots are charging" : "  lock your boots"), 28, Color.white, TextAnchor.MiddleCenter, true, 2);

            int what = s.Working >= 0 ? s.Working : s.Reach;
            if (what >= 0)
            {
                bool hatch = what >= Ship.Gaps && what < Ship.Gaps + Ship.Booths, locker = what >= Ship.Gaps + Ship.Booths;
                string job = hatch ? "CONTROL ROOM " + (what - Ship.Gaps + 1) : locker ? "EMERGENCY LOCKER" : Ship.AllGaps[what].Vent ? "VENT" : "DOOR";
                if (s.Working >= 0)
                {
                    UI.Bar(new Rect(mid.x - 170f, mid.y + 150f, 340f, 24f), s.Progress, hatch ? Gold : locker ? Green : Blue);
                    UI.Text(new Rect(mid.x - 400f, mid.y + 178f, 800f, 34f), (hatch ? "CRANKING OPEN  ·  " : locker ? "PATCHING UP  ·  " : "FORCING  ·  ") + job, 24, Color.white, TextAnchor.MiddleCenter, true, 2);
                }
                else if (locker && s.Health >= Rules.Health) UI.Text(new Rect(mid.x - 400f, mid.y + 62f, 800f, 40f), "Emergency locker  ·  you're not hurt", 24, UI.Muted, TextAnchor.MiddleCenter, true, 2);
                else UI.Text(new Rect(mid.x - 400f, mid.y + 62f, 800f, 40f), UI.Colored(Controls.Say(mouse ? "HOLD CLICK" : "HOLD ENTER"), Gold) + (hatch ? "  crank open " : locker ? "  patch your suit" : "  force the ") + (locker ? "" : job.ToLowerInvariant()), 26, Color.white, TextAnchor.MiddleCenter, true, 2);
            }

            // Their own business, over the deck plan.
            const float wide = 324f, tall = 176f;
            float x = right ? v.xMax - wide - 30f : v.x + 30f, top = UI.H - tall - 30f;
            Plan(s, new Rect(x, top, wide, tall));
            UI.Text(new Rect(x + 2f, top - 34f, wide, 30f), Ship.AllRooms[room].Name, 22, Color.white, TextAnchor.MiddleLeft, true, 1);
            float air = s.Air[room];
            Gauge(new Rect(x, top - 76f, wide, 30f), "SUIT", s.Health / Rules.Health, s.Health < 35f ? Red : s.Health < 70f ? Gold : Green);
            Gauge(new Rect(x, top - 114f, wide, 30f), "AIR", air, air < Rules.ThinAir ? UI.Alpha(Blue, 0.55f + 0.45f * UI.Pulse(9f)) : Blue);

            Tools(v, right,
                ("BOOTS", Controls.Say(mouse ? "SPACE" : "R SHIFT"), s.Spent ? s.Grip * 0.99f : s.Grip, s.Boots ? "LOCKED" : s.Spent ? "CHARGING" : "", s.Boots),
                ("BEACON", Controls.Say(mouse ? "R" : "U"), s.Decoys > 0 && s.Decoy <= 0f ? 1f : 0f, "× " + s.Decoys, s.Decoy > 0f),
                ("CRAWL", Controls.Say(mouse ? "C" : "H"), 1f, "", s.Duck > 0.5f));
        }

        static void Gauge(Rect r, string name, float full, Color c)
        {
            UI.Text(new Rect(r.x + 2f, r.y, 70f, r.height), name, 19, UI.Muted, TextAnchor.MiddleLeft, true, 1);
            UI.Bar(new Rect(r.x + 66f, r.y + 6f, r.width - 66f, r.height - 12f), Mathf.Clamp01(full), c);
        }

        // ---------------------------------------------------------------- the operator

        void DrawOperator(DeadAirState s, Rect v, int p, bool right)
        {
            bool mouse = p == 0 || Controls.SoloMachine, close = s.Cranked[s.Lair] > 0f && s.Outcome == 0;
            if (close) UI.Vignette(v, new Color(0.7f, 0.03f, 0f, 0.3f + 0.35f * UI.Pulse(9f)));
            if (Ending(s, v, s.Outcome == 1 ? "THEY FOUND YOU" : s.Outcome == 2 ? "OUT OF THE AIRLOCK" : s.Outcome == 3 ? "INTRUDER DEAD" : "YOU HELD OUT", s.Outcome == 1 ? "The dot was right behind you" : s.Outcome == 2 ? "One dot fewer" : s.Outcome == 3 ? "The ship did the work" : "The ship has docked", s.Outcome != 1)) return;
            if (close) UI.Text(new Rect(v.x, UI.H - 214f, v.width, 60f), s.Working == Ship.Gaps + s.Lair ? "THEY'RE OPENING YOUR HATCH" : "THAT WAS YOUR HATCH", 40 + Mathf.RoundToInt(4f * UI.Pulse(12f)), Color.Lerp(Red, Color.white, 0.4f * UI.Pulse(12f)), TextAnchor.MiddleCenter, true, 3);

            // What the buttons do: once a hand is on the mouse, the screen says the rest.
            float a = s.Time < 20f ? 1f : 0.55f;
            var keys = new[] { (Controls.Say(mouse ? "CLICK" : "ENTER"), "switch"), (Controls.Say(mouse ? "R" : "U"), "sweep now"), (Controls.Say(mouse ? "R CLICK" : "O"), "lights out") };
            float each = Mathf.Min(270f, (v.width - 60f) / keys.Length), from = v.center.x - each * keys.Length / 2f;
            for (int i = 0; i < keys.Length; i++)
                UI.Text(new Rect(from + i * each, UI.H - 62f, each, 40f), UI.Colored(keys[i].Item1, Gold) + "  " + keys[i].Item2, 22, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, true, 2);
        }

        // ---------------------------------------------------------------- for both

        static bool Ending(DeadAirState s, Rect v, string what, string more, bool good)
        {
            if (s.Outcome == 0) return false;
            UI.Vignette(v, good ? new Color(0f, 0.12f, 0.08f, 0.7f) : new Color(0.25f, 0f, 0f, 0.8f));
            UI.Text(new Rect(v.x, 180f, v.width, 100f), what, v.width < 1000f ? 60 : 80, good ? Gold : Red, TextAnchor.MiddleCenter, true, 4);
            UI.Text(new Rect(v.x, 272f, v.width, 44f), more, 30, Color.white, TextAnchor.MiddleCenter, true, 2);
            return true;
        }

        /// <summary>What they can do, and how long until they can do it again. ready: 0 to 1.</summary>
        static void Tools(Rect v, bool right, params (string name, string key, float ready, string note, bool on)[] all)
        {
            const float size = 92f, gap = 12f;
            float x = right ? v.x + 30f : v.xMax - 30f - all.Length * (size + gap) + gap, y = UI.H - 130f;
            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                var r = new Rect(x + i * (size + gap), y, size, size);
                bool can = t.ready >= 0.999f;
                UI.Panel(r, Ink);
                float up = Mathf.Clamp01(t.ready);
                if (up > 0f) UI.Fill(new Rect(r.x + 4f, r.y + 4f + (size - 8f) * (1f - up), size - 8f, (size - 8f) * up), t.on ? new Color(0.35f, 1f, 0.55f, 0.35f) : can ? new Color(1f, 0.8f, 0.32f, 0.22f) : new Color(1f, 1f, 1f, 0.09f));
                UI.Text(new Rect(r.x, r.y + (t.note == "" ? 30f : 14f), size, 34f), t.name, 17, can || t.on ? Color.white : UI.Muted, TextAnchor.MiddleCenter, true, 1);
                if (t.note != "") UI.Text(new Rect(r.x, r.y + 48f, size, 28f), t.note, t.note.Length > 4 ? 14 : 24, t.on ? Green : can ? Gold : Red, TextAnchor.MiddleCenter, true, 1);
                UI.Text(new Rect(r.x - 20f, r.yMax + 2f, size + 40f, 24f), t.key, 15, UI.Muted, TextAnchor.MiddleCenter, true, 1);
            }
        }

        // ---------------------------------------------------------------- the deck plan

        const int Dots = 8; // to the metre
        const float Wide = 49f, Deep = 26.6f; // metres across the picture
        static Texture2D plan;

        /// <summary>The ship from above, drawn once from the same boxes people bump into.</summary>
        static Texture2D PlanPicture()
        {
            if (plan != null) return plan;
            int w = Mathf.RoundToInt(Wide * Dots), h = Mathf.RoundToInt(Deep * Dots);
            var px = new Color32[w * h];
            Color32 none = new Color(0.05f, 0.06f, 0.08f, 0.55f), floor = new Color(0.13f, 0.16f, 0.2f, 0.9f), wall = new Color(0.72f, 0.78f, 0.86f, 0.95f), thing = new Color(0.25f, 0.29f, 0.35f, 0.95f);
            for (int i = 0; i < px.Length; i++) px[i] = none;
            foreach (var r in Ship.AllRooms) Stamp(r.Middle, (r.High - r.Low) / 2f, false, floor);
            foreach (var o in Ship.AllBooths) Stamp(o.Middle, (o.High - o.Low) / 2f, false, floor);
            foreach (var s in Ship.Solids) Stamp(s.At, s.Half, s.Round, thing);
            foreach (var s in Ship.Walls) if (s.Low <= 0f) Stamp(s.At, s.Half, false, wall);
            plan = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Deck plan", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            plan.SetPixels32(px);
            plan.Apply(false, true);
            return plan;

            void Stamp(Vector2 at, Vector2 half, bool round, Color32 c)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt((at.x - half.x + Wide / 2f) * Dots)), x1 = Mathf.Min(w - 1, Mathf.CeilToInt((at.x + half.x + Wide / 2f) * Dots) - 1);
                int y0 = Mathf.Max(0, Mathf.FloorToInt((at.y - half.y + Deep / 2f) * Dots)), y1 = Mathf.Min(h - 1, Mathf.CeilToInt((at.y + half.y + Deep / 2f) * Dots) - 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        if (!round || new Vector2((x + 0.5f) / Dots - Wide / 2f - at.x, (y + 0.5f) / Dots - Deep / 2f - at.y).magnitude <= half.x) px[y * w + x] = c;
            }
        }

        static void Plan(DeadAirState s, Rect r)
        {
            UI.Image(r, PlanPicture(), Color.white);
            Vector2 Spot(Vector2 p) => new Vector2(r.x + (p.x / Wide + 0.5f) * r.width, r.yMax - (p.y / Deep + 0.5f) * r.height);
            // The control rooms: where they still might be, and how far it was from those where they weren't.
            for (int i = 0; i < Ship.Booths; i++)
            {
                var c = Spot(Ship.AllBooths[i].Middle);
                if (!DeadAirState.Has(s.Opened, i)) { UI.Circle(c, 4.5f + 1.5f * UI.Pulse(3f), Gold); continue; }
                UI.Text(new Rect(c.x - 30f, c.y - 11f, 60f, 22f), Signal(s, i) + "m", 15, Green, TextAnchor.MiddleCenter, true, 2);
            }
            for (int i = 0; i < Ship.Lockers; i++) if (!DeadAirState.Has(s.Used, i)) { var c = Spot(Ship.AllLockers[i].At); UI.Fill(new Rect(c.x - 5f, c.y - 1.5f, 10f, 3f), Green); UI.Fill(new Rect(c.x - 1.5f, c.y - 5f, 3f, 10f), Green); }
            if (s.Decoy > 0f) UI.Circle(Spot(s.DecoyAt), 3f + 2f * UI.Pulse(9f), new Color(1f, 0.55f, 0.2f));
            Vector2 me = Spot(s.At), way = ShipSim.Heading(s.Yaw);
            var mine = Make.PlayerColors[s.Intruder];
            for (int k = 1; k < 4; k++) UI.Circle(me + new Vector2(way.x, -way.y) * (3f + k * 4f), 4f - k * 0.8f, mine);
            UI.Circle(me, 6.5f, Color.white);
            UI.Circle(me, 5f, mine);
        }
    }
}
