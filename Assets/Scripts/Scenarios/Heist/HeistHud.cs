using Robbery.Sim;
using UnityEngine;

namespace Robbery
{
    /// <summary>What each of the two sees over their own view. Drawn from the state alone, so it's the same on both machines.</summary>
    public sealed class HeistHud
    {
        static readonly Color Gold = new Color(1f, 0.8f, 0.32f), Red = new Color(1f, 0.24f, 0.18f), Green = new Color(0.35f, 1f, 0.55f), Blue = new Color(0.5f, 0.78f, 1f), Ink = new Color(0.03f, 0.035f, 0.05f, 0.82f);

        readonly HeistView view;
        string alert = "", news = "";
        float alertLeft, newsLeft, lastTime, flash, zap;
        Color newsColor;

        public HeistHud(HeistView view) => this.view = view;

        static string Room(Vector2 at) => Museum.RoomNames[Museum.RoomAt(at)];

        public void React(HeistState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What);
            switch (m.Kind)
            {
                case Happening.Spotted: Alert("CAMERA SEES THEM", m.At); News("A CAMERA HAS SEEN YOU", Red); break;
                case Happening.CaseAlarm: Alert("GLASS ALARM", m.At); News("THE CASE ALARM IS RINGING", Red); break;
                case Happening.LaserTrip: Alert("LASER TRIPPED", m.At); News("LASER TRIPPED  ·  duck or slide under them", Red); break;
                case Happening.ExitForced: Alert("SOMEONE IS AT THE DOOR", m.At, Museum.Exits[n].Name); break;
                case Happening.DartHit: Alert("HIT!", m.At); break;
                case Happening.Taken: News(Museum.LootNames[n] + "  +$" + HeistSim.Worth(n) + "M", Gold); break;
                case Happening.PickedUp: News("GOT IT BACK", Gold); break;
                case Happening.Dropped: Alert("THEY DROPPED THE " + Museum.LootNames[n], m.At); News("YOU DROPPED THE " + Museum.LootNames[n], Red); break;
                case Happening.Recovered: Alert(Museum.LootNames[n] + " IS BACK IN ITS CASE", m.At); News("THE GUARD PUT IT BACK", Red); break;
                case Happening.Blackout: News("POWER CUT  ·  no cameras, lasers or grilles", Green); alert = "POWER CUT  ·  you only have your torch"; alertLeft = 3f; break;
                case Happening.GrilleDrop: News("GRILLES COMING DOWN  ·  slide under!", Red); alert = "GRILLES DOWN  ·  " + Museum.RoomNames[n]; alertLeft = 2.5f; break;
                case Happening.Flashbang: flash = 1f; break;
            }
        }

        void Alert(string what, Vector2 at, string where = null) { alert = what + "  ·  " + (where ?? Room(at)); alertLeft = 3.5f; }
        void News(string what, Color c) { news = what; newsColor = c; newsLeft = 2.6f; }

        public void Draw(HeistState s)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                alertLeft -= dt; newsLeft -= dt;
                flash = Mathf.MoveTowards(flash, 0f, dt * 1.6f);
                zap = Mathf.MoveTowards(zap, s.Stun > 0f ? 1f : 0f, dt * 6f);
            }
            int shown = 0;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                shown++;
                var v = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                bool thief = p == s.Thief, right = part.Value.x > 0f;
                if (thief) DrawThief(s, v, p, right); else DrawGuard(s, v, p, right);
                Role(v, p, right, thief ? "THE THIEF" : "THE GUARD", thief ? (s.Locked ? "Get out through a green exit" : "Steal $" + Rules.Need + "M, then get out") : s.Locked ? "Don't let them reach an exit" : "Catch the thief");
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

        // ---------------------------------------------------------------- the thief

        void DrawThief(HeistState s, Rect v, int p, bool right)
        {
            Vector2 mid = new Vector2(v.center.x, UI.H / 2f), to = s.GuardAt - s.At;
            float near = to.magnitude, fear = Mathf.InverseLerp(12f, 2.5f, near);
            bool mouse = p == 0 || Controls.SoloMachine;
            if (s.Outcome == 0)
            {
                float beat = Mathf.Pow(UI.Pulse(5f + 6f * fear), 3f);
                UI.Vignette(v, new Color(0.45f, 0f, 0.02f, fear * (0.22f + 0.4f * beat)));
                if (s.Locked) UI.Vignette(v, new Color(0.7f, 0.02f, 0f, 0.16f + 0.14f * UI.Pulse(7.8f)));
                if (zap > 0f) UI.Vignette(v, new Color(0.4f, 0.75f, 1f, 0.75f * zap * (0.6f + 0.4f * UI.Pulse(40f))));
                // Which side the boots are coming from.
                if (near < 10f && s.GuardGoing.magnitude > 1f) UI.HurtArc(mid, Mathf.DeltaAngle(s.Yaw, HeistSim.Bearing(to)), Mathf.InverseLerp(10f, 3f, near) * 0.7f);
            }
            if (flash > 0f) UI.Fill(v, new Color(1f, 1f, 1f, flash * 0.35f));

            if (Ending(s, v, s.Outcome == 1 ? "CLEAN GETAWAY" : s.Outcome == 2 ? "BUSTED" : "THE POLICE ARE HERE", s.Outcome == 1 ? "$" + s.Worth + "M richer" : s.Outcome == 2 ? "Out of flashbangs" : "Too slow", s.Outcome == 1)) return;
            Dot(mid);
            Lockdown(s, v, "LOCKDOWN  ·  GET OUT");
            if (s.Locked) Exits(s, v, view.Thief.Cam, s.At, true);

            // A camera making up its mind.
            if (s.Seen > 0.02f)
            {
                var bar = new Rect(mid.x - 110f, 200f, 220f, 18f);
                UI.Bar(bar, s.Seen, Color.Lerp(Gold, Red, s.Seen));
                UI.Text(new Rect(mid.x - 220f, 219f, 440f, 28f), s.Seen >= 1f ? "ON CAMERA" : "A CAMERA IS LOOKING", 20, s.Seen >= 1f ? Red : Gold, TextAnchor.MiddleCenter, true, 1);
            }
            News(v, mid);

            string hold = Controls.Say(mouse ? "HOLD CLICK" : "HOLD ENTER");
            if (s.Cutting >= 0) Work(mid, "CUTTING  ·  " + Museum.LootNames[s.Cutting], s.Cut[s.Cutting], Gold);
            else if (s.Forcing >= 0) Work(mid, "FORCING THE DOOR", s.Forced[s.Forcing], Green);
            else if (s.Reach >= 0) Prompt(mid, hold, "cut the glass  ·  " + Museum.LootNames[s.Reach] + "  $" + HeistSim.Worth(s.Reach) + "M");
            else if (s.Locked && AtExit(s)) Prompt(mid, hold, "force the door");
            if (s.Rush > 0f) UI.Text(new Rect(v.x, mid.y - 210f, v.width, 70f), "RUN!", 50 + Mathf.RoundToInt(6f * UI.Pulse(12f)), UI.Alpha(Red, Mathf.Clamp01(s.Rush)), TextAnchor.MiddleCenter, true, 3);

            // The bag.
            float x = right ? v.xMax - 330f : v.x + 30f;
            Plan(s, new Rect(x, UI.H - 262f, 300f, 229f), true);
            float take = x + 4f, top = UI.H - 262f;
            int worth = s.Worth;
            UI.Text(new Rect(take, top - 116f, 220f, 30f), "THE TAKE", 20, UI.Muted, TextAnchor.MiddleLeft, true, 1);
            UI.Text(new Rect(take, top - 92f, 220f, 52f), "$" + worth + "M", 46, worth >= Rules.Need ? Green : Gold, TextAnchor.MiddleLeft, true, 2);
            for (int i = 0; i < Rules.Need; i++)
            {
                var r = new Rect(take + i * 42f, top - 32f, 36f, 12f);
                UI.Fill(r, i < worth ? (worth >= Rules.Need ? Green : Gold) : new Color(1f, 1f, 1f, 0.16f));
            }
            for (int i = 0; i < Rules.Flashbangs; i++)
            {
                var c = new Vector2(x + 210f + i * 34f, top - 62f);
                UI.Circle(c, 11f, i < s.Flashbangs ? new Color(1f, 1f, 1f, 0.95f) : new Color(1f, 1f, 1f, 0.14f));
                if (i < s.Flashbangs) UI.Glow(c, 26f, new Color(1f, 1f, 1f, 0.25f));
            }
            UI.Text(new Rect(x + 140f, top - 116f, 176f, 30f), s.Flashbangs == 0 ? "LAST CHANCE" : "FLASHBANGS", 18, s.Flashbangs == 0 ? Red : UI.Muted, TextAnchor.MiddleCenter, true, 1);

            Tools(v, right,
                ("SLIDE", Controls.Say(mouse ? "SPACE" : "R SHIFT"), 1f - s.SlideWait / Rules.SlideWait, -1),
                ("SMOKE", Controls.Say(mouse ? "R" : "U"), s.Smokes > 0 ? 1f : 0f, s.Smokes),
                ("POWER", Controls.Say(mouse ? "R CLICK" : "O"), s.Blackout ? 1f : 0f, s.Blackout ? 1 : 0),
                ("SNEAK", Controls.Say(mouse ? "C" : "H"), s.Duck > 0.5f && s.Slide <= 0f ? 1f : 0.999f, -1));
        }

        static bool AtExit(HeistState s)
        {
            for (int i = 0; i < Museum.Exits.Length; i++) if (HeistState.Has(s.Usable, i) && (Museum.Exits[i].At - s.At).magnitude < Rules.ExitReach) return true;
            return false;
        }

        // ---------------------------------------------------------------- the guard

        void DrawGuard(HeistState s, Rect v, int p, bool right)
        {
            var mid = new Vector2(v.center.x, UI.H / 2f);
            bool mouse = p == 0 || Controls.SoloMachine;
            if (s.Outcome == 0 && s.Locked) UI.Vignette(v, new Color(0.7f, 0.02f, 0f, 0.14f + 0.12f * UI.Pulse(7.8f)));
            float blind = Mathf.Max(s.Dazed > 0f ? Mathf.Pow(Mathf.Clamp01(s.Dazed / Rules.DazedTime), 0.7f) : 0f, flash);
            if (blind > 0f)
            {
                UI.Fill(v, new Color(1f, 1f, 1f, Mathf.Clamp01(blind * 1.15f)));
                if (s.Outcome == 0) UI.Text(new Rect(v.x, mid.y - 40f, v.width, 80f), "FLASHBANG", 54, new Color(0.1f, 0.1f, 0.12f, blind), TextAnchor.MiddleCenter, true, 0);
            }
            if (Ending(s, v, s.Outcome == 1 ? "THEY GOT AWAY" : s.Outcome == 2 ? "GOTCHA" : "THE POLICE ARE HERE", s.Outcome == 1 ? "$" + s.Worth + "M gone" : s.Outcome == 2 ? "Thief in custody" : "Nobody is leaving", s.Outcome != 1)) return;

            var cam = view.Guard.Cam;
            if (s.OnScreens) Screens(s, v, mid, mouse);
            else
            {
                Dot(mid);
                float near = (s.At - s.GuardAt).magnitude;
                if (s.DartWait <= 0f && s.Dazed <= 0f) { UI.Fill(new Rect(mid.x - 26f, mid.y - 1f, 14f, 2f), new Color(1f, 1f, 1f, 0.45f)); UI.Fill(new Rect(mid.x + 12f, mid.y - 1f, 14f, 2f), new Color(1f, 1f, 1f, 0.45f)); }
                if (near < Rules.FireGrabReach && s.Dazed <= 0f && Mathf.Abs(Mathf.DeltaAngle(s.GuardYaw, HeistSim.Bearing(s.At - s.GuardAt))) < 50f && s.Safe <= 0f) Prompt(mid, Controls.Say(mouse ? "CLICK" : "ENTER"), "grab them");
            }
            Lockdown(s, v, "LOCKDOWN  ·  STOP THEM");
            if (s.Locked) Exits(s, v, cam, s.GuardAt, false);
            if (s.Alert > 0f && !s.OnScreens) Marker(v, cam, HeistSim.Up(s.AlertAt, 1.3f), "!", Mathf.RoundToInt((s.AlertAt - s.GuardAt).magnitude) + " m", UI.Alpha(Red, Mathf.Clamp01(s.Alert) * (0.65f + 0.35f * UI.Pulse(9f))), 30f);
            if (alertLeft > 0f)
            {
                float a = Mathf.Clamp01(alertLeft * 2f);
                var r = new Rect(mid.x - 330f, 252f, 660f, 50f);
                UI.Panel(r, new Color(0.35f, 0.03f, 0.03f, 0.8f * a));
                UI.Text(r, alert, 26, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, true, 1);
            }

            float x = right ? v.xMax - 330f : v.x + 30f;
            Plan(s, new Rect(x, UI.H - 262f, 300f, 229f), false);
            float take = x + 4f, top = UI.H - 262f;
            UI.Text(new Rect(take, top - 92f, 220f, 30f), "STOLEN", 20, UI.Muted, TextAnchor.MiddleLeft, true, 1);
            UI.Text(new Rect(take, top - 68f, 240f, 52f), "$" + s.Worth + "M / " + Rules.Need, 42, s.Worth >= Rules.Need ? Red : Color.white, TextAnchor.MiddleLeft, true, 2);
            Tools(v, right,
                ("DART", Controls.Say(mouse ? "CLICK" : "ENTER"), 1f - s.DartWait / Rules.DartWait, -1),
                ("LUNGE", Controls.Say(mouse ? "SPACE" : "R SHIFT"), 1f - s.LungeWait / Rules.LungeWait, -1),
                ("GRILLES", Controls.Say(mouse ? "R" : "U"), s.Dark > 0f ? 0f : 1f - s.LockWait / Rules.LockWait, -1),
                ("SCREENS", Controls.Say(mouse ? "R CLICK" : "O"), s.Dark > 0f ? 0f : 1f, -1));
        }

        /// <summary>Looking through a security camera.</summary>
        void Screens(HeistState s, Rect v, Vector2 mid, bool mouse)
        {
            float roll = Time.unscaledTime * 90f % UI.H;
            for (float y = 0f; y < UI.H; y += 6f) UI.Fill(new Rect(v.x, y, v.width, 2f), new Color(0f, 0f, 0f, 0.16f));
            UI.Fill(new Rect(v.x, roll, v.width, 70f), new Color(1f, 1f, 1f, 0.025f));
            Brackets(new Rect(v.x + 60f, 150f, v.width - 120f, UI.H - 450f), new Color(1f, 1f, 1f, 0.7f));
            UI.Text(new Rect(v.x + 80f, 164f, 700f, 40f), $"CAM {s.Screen + 1}  ·  {Museum.RoomNames[Museum.Watchers[s.Screen].Room]}", 30, Color.white, TextAnchor.MiddleLeft, true, 1);
            if (Time.unscaledTime % 1f < 0.6f) UI.Circle(new Vector2(v.xMax - 176f, 184f), 9f, Red);
            UI.Text(new Rect(v.xMax - 160f, 164f, 90f, 40f), "LIVE", 26, Color.white, TextAnchor.MiddleLeft, true, 1);
            UI.Text(new Rect(v.x, UI.H - 340f, v.width, 34f), (Controls.Say(mouse ? "CLICK next camera  ·  R" : "ENTER next camera  ·  U")) + " drop the grilles round this room  ·  turn it with your view", 22, UI.Muted, TextAnchor.MiddleCenter, true, 1);
            if (!HeistState.Has(s.InView, s.Screen)) return;
            var cam = view.Guard.Cam;
            Vector3 low = cam.WorldToViewportPoint(HeistSim.Up(s.At, 0f)), high = cam.WorldToViewportPoint(HeistSim.Up(s.At, s.Tall + 0.1f));
            if (low.z <= 0f || high.z <= 0f) return;
            float tall = Mathf.Max(60f, (high.y - low.y) * UI.H), wide = tall * 0.55f + 20f;
            var box = new Rect(v.x + low.x * v.width - wide / 2f, (1f - high.y) * UI.H - 8f, wide, tall + 16f);
            Brackets(box, Red);
            UI.Text(new Rect(box.center.x - 120f, box.yMax + 6f, 240f, 28f), "INTRUDER", 20, Red, TextAnchor.MiddleCenter, true, 1);
        }

        // ---------------------------------------------------------------- for both

        /// <summary>Just the four corners of a frame.</summary>
        static void Brackets(Rect r, Color c)
        {
            float a = Mathf.Min(40f, r.width * 0.25f);
            for (int k = 0; k < 4; k++)
            {
                float x = k % 2 == 0 ? r.x : r.xMax, y = k < 2 ? r.y : r.yMax;
                UI.Fill(new Rect(k % 2 == 0 ? x : x - a, k < 2 ? y : y - 3f, a, 3f), c);
                UI.Fill(new Rect(k % 2 == 0 ? x : x - 3f, k < 2 ? y : y - a, 3f, a), c);
            }
        }

        static void Dot(Vector2 mid)
        {
            UI.Circle(mid, 4f, new Color(0f, 0f, 0f, 0.35f));
            UI.Circle(mid, 2.6f, new Color(1f, 1f, 1f, 0.75f));
        }

        static void Lockdown(HeistState s, Rect v, string text)
        {
            if (!s.Locked) return;
            bool fresh = s.Lockdown < 2.4f;
            int size = fresh ? 60 + Mathf.RoundToInt(8f * UI.Pulse(11f)) : 30;
            UI.Text(new Rect(v.x, fresh ? 310f : 126f, v.width, 80f), text, size, Color.Lerp(Red, Color.white, 0.25f * UI.Pulse(8f)), TextAnchor.MiddleCenter, true, fresh ? 4 : 2);
            if (s.Clock < 10f) UI.Text(new Rect(v.x, 330f, v.width, 130f), Mathf.CeilToInt(s.Clock).ToString(), 110, UI.Alpha(Red, 0.35f + 0.5f * (s.Clock % 1f)), TextAnchor.MiddleCenter, true, 3);
        }

        void News(Rect v, Vector2 mid)
        {
            if (newsLeft <= 0f) return;
            float a = Mathf.Clamp01(newsLeft * 2f);
            UI.Text(new Rect(v.x, 252f, v.width, 50f), news, 30, UI.Alpha(newsColor, a), TextAnchor.MiddleCenter, true, 2);
        }

        static void Prompt(Vector2 mid, string key, string what)
        {
            UI.Text(new Rect(mid.x - 400f, mid.y + 62f, 800f, 40f), UI.Colored(key, Gold) + "  " + what, 26, Color.white, TextAnchor.MiddleCenter, true, 2);
        }

        static void Work(Vector2 mid, string what, float done, Color c)
        {
            UI.Bar(new Rect(mid.x - 170f, mid.y + 150f, 340f, 24f), done, c);
            UI.Text(new Rect(mid.x - 400f, mid.y + 178f, 800f, 34f), what, 24, Color.white, TextAnchor.MiddleCenter, true, 2);
        }

        static bool Ending(HeistState s, Rect v, string what, string more, bool good)
        {
            if (s.Outcome == 0) return false;
            UI.Vignette(v, good ? new Color(0f, 0.12f, 0.08f, 0.8f) : new Color(0.25f, 0f, 0f, 0.9f));
            UI.Text(new Rect(v.x, 180f, v.width, 100f), what, v.width < 1000f ? 60 : 80, good ? Gold : Red, TextAnchor.MiddleCenter, true, 4);
            UI.Text(new Rect(v.x, 272f, v.width, 44f), more, 30, Color.white, TextAnchor.MiddleCenter, true, 2);
            return true;
        }

        void Exits(HeistState s, Rect v, Camera cam, Vector2 from, bool thief)
        {
            for (int i = 0; i < Museum.Exits.Length; i++)
            {
                if (!HeistState.Has(s.Usable, i)) continue;
                var e = Museum.Exits[i];
                bool forced = s.Forced[i] > 0.12f;
                Marker(v, cam, HeistSim.Up(e.At, 2.3f), "EXIT", Mathf.RoundToInt((e.At - from).magnitude) + " m", thief ? Green : forced ? UI.Alpha(Red, 0.6f + 0.4f * UI.Pulse(12f)) : Gold, 24f);
            }
        }

        /// <summary>A sign over a place in the building, kept at the edge of the view when it's off to a side.</summary>
        static void Marker(Rect v, Camera cam, Vector3 world, string sign, string more, Color c, float size)
        {
            var at = cam.WorldToViewportPoint(world);
            var off = new Vector2(at.x - 0.5f, at.y - 0.5f);
            if (at.z < 0f) off = -off;
            // Within an oval, away from the corners' own business.
            float reach = Mathf.Sqrt(off.x * off.x / 0.17f + off.y * off.y / 0.042f);
            bool outside = at.z < 0f || reach > 1f;
            if (outside) off /= Mathf.Max(reach, 1e-3f);
            var p = new Vector2(v.x + (0.5f + off.x) * v.width, (0.5f - off.y) * UI.H);
            UI.Glow(p, size * 2.2f, UI.Alpha(c, c.a * 0.3f));
            var box = new Rect(p.x - size * 1.5f, p.y - size * 0.75f, size * 3f, size * 1.5f);
            if (sign.Length < 2) UI.Circle(p, size * 0.8f, Ink); else UI.Panel(box, Ink);
            UI.Text(box, sign, Mathf.RoundToInt(size), c, TextAnchor.MiddleCenter, true, 1);
            UI.Text(new Rect(p.x - 80f, box.yMax, 160f, 26f), more, 18, UI.Alpha(Color.white, c.a), TextAnchor.MiddleCenter, true, 1);
            if (!outside) return;
            var way = new Vector2(off.x * v.width, -off.y * UI.H).normalized;
            for (int k = 0; k < 3; k++) UI.Circle(p + way * (size * 1.9f + k * 9f), 5f - k * 1.3f, c);
        }

        /// <summary>What they can do, and how long until they can do it again. ready: 0 to 1; left: how many, or -1.</summary>
        static void Tools(Rect v, bool right, params (string name, string key, float ready, int left)[] all)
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
                if (up > 0f) UI.Fill(new Rect(r.x + 4f, r.y + 4f + (size - 8f) * (1f - up), size - 8f, (size - 8f) * up), can ? new Color(1f, 0.8f, 0.32f, 0.22f) : new Color(1f, 1f, 1f, 0.09f));
                UI.Text(new Rect(r.x, r.y + 14f, size, 34f), t.name, 17, can ? Color.white : UI.Muted, TextAnchor.MiddleCenter, true, 1);
                UI.Text(new Rect(r.x, r.y + 48f, size, 28f), t.left >= 0 ? "× " + t.left : can ? "READY" : "", t.left >= 0 ? 24 : 14, can ? Gold : Red, TextAnchor.MiddleCenter, true, 1);
                UI.Text(new Rect(r.x - 20f, r.yMax + 2f, size + 40f, 24f), t.key, 15, UI.Muted, TextAnchor.MiddleCenter, true, 1);
            }
        }

        // ---------------------------------------------------------------- the floor plan

        const int Dots = 8; // to the metre
        static Texture2D plan;

        /// <summary>The museum from above, drawn once from the same boxes people bump into.</summary>
        static Texture2D PlanPicture()
        {
            if (plan != null) return plan;
            int w = Mathf.RoundToInt(Museum.East * 2f + 1f) * Dots, h = Mathf.RoundToInt(Museum.North * 2f + 1f) * Dots;
            var px = new Color32[w * h];
            Color32 floor = new Color(0.07f, 0.09f, 0.12f, 0.86f), wall = new Color(0.72f, 0.78f, 0.86f, 0.95f), thing = new Color(0.25f, 0.29f, 0.35f, 0.95f);
            for (int i = 0; i < px.Length; i++) px[i] = floor;
            foreach (var s in Museum.Solids) Stamp(s, thing);
            foreach (var s in Museum.Walls) if (s.Low <= 0f) Stamp(s, wall);
            plan = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Floor plan", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            plan.SetPixels32(px);
            plan.Apply(false, true);
            return plan;

            void Stamp(Solid s, Color32 c)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt((s.At.x - s.Half.x + Museum.East + 0.5f) * Dots)), x1 = Mathf.Min(w - 1, Mathf.CeilToInt((s.At.x + s.Half.x + Museum.East + 0.5f) * Dots) - 1);
                int y0 = Mathf.Max(0, Mathf.FloorToInt((s.At.y - s.Half.y + Museum.North + 0.5f) * Dots)), y1 = Mathf.Min(h - 1, Mathf.CeilToInt((s.At.y + s.Half.y + Museum.North + 0.5f) * Dots) - 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        if (s.Round && new Vector2((x + 0.5f) / Dots - Museum.East - 0.5f - s.At.x, (y + 0.5f) / Dots - Museum.North - 0.5f - s.At.y).magnitude > s.Half.x) continue;
                        px[y * w + x] = c;
                    }
            }
        }

        static void Plan(HeistState s, Rect r, bool thief)
        {
            UI.Image(r, PlanPicture(), Color.white);
            Vector2 Spot(Vector2 p) => new Vector2(r.x + (p.x + Museum.East + 0.5f) / (Museum.East * 2f + 1f) * r.width, r.yMax - (p.y + Museum.North + 0.5f) / (Museum.North * 2f + 1f) * r.height);

            float metre = r.width / (Museum.East * 2f + 1f);
            for (int i = 0; i < Museum.Doors; i++)
            {
                if (s.Shut[i] < 0.2f) continue;
                var d = Museum.AllDoors[i];
                var c = Spot(d.At);
                float a = Museum.DoorHalf * 2f * metre;
                UI.Fill(d.Across ? new Rect(c.x - 2f, c.y - a / 2f, 4f, a) : new Rect(c.x - a / 2f, c.y - 2f, a, 4f), Red);
            }
            for (int i = 0; i < Museum.Cases.Length; i++)
            {
                if (!HeistState.Has(s.OnShow, i)) continue;
                var c = Spot(Museum.Cases[i]);
                bool gone = HeistState.Has(s.Gone, i);
                UI.Circle(c, i == Museum.Star ? 7f : 5f, gone ? new Color(1f, 1f, 1f, 0.2f) : Gold);
            }
            if (s.Fallen >= 0) UI.Circle(Spot(s.FallenAt), 5f + 2f * UI.Pulse(8f), Gold);
            for (int i = 0; s.Locked && i < Museum.Exits.Length; i++)
                if (HeistState.Has(s.Usable, i)) { var c = Spot(Museum.Exits[i].At); UI.Glow(c, 20f, UI.Alpha(Green, 0.6f)); UI.Circle(c, 6f + 2f * UI.Pulse(6f), Green); }
            if (thief || s.Dark <= 0f)
                for (int i = 0; i < Museum.Watchers.Length; i++)
                {
                    // Dots fanning out over what each camera can see.
                    var c = Museum.Watchers[i].At;
                    var hue = s.SeenBy == i ? Red : UI.Alpha(Blue, 0.75f);
                    for (int k = -1; k <= 1; k += 2)
                        for (int far = 1; far < 5 && s.Dark <= 0f; far++) UI.Circle(Spot(c + HeistSim.Heading(s.WatcherYaw[i] + k * Rules.WatcherHalfAngle) * far * 1.3f), 1.5f, UI.Alpha(hue, 0.6f));
                    UI.Circle(Spot(c), 3.4f, hue);
                }
            if (!thief && s.Alert > 0f) { var c = Spot(s.AlertAt); UI.Glow(c, 30f, UI.Alpha(Red, 0.7f * Mathf.Clamp01(s.Alert))); UI.Circle(c, 5f + 4f * UI.Pulse(9f), UI.Alpha(Red, Mathf.Clamp01(s.Alert))); }

            Vector2 me = Spot(thief ? s.At : s.GuardAt), way = HeistSim.Heading(thief ? s.Yaw : s.GuardYaw);
            var mine = Make.PlayerColors[thief ? s.Thief : 1 - s.Thief];
            for (int k = 1; k < 4; k++) UI.Circle(me + new Vector2(way.x, -way.y) * (4f + k * 4f), 4f - k * 0.8f, mine);
            UI.Circle(me, 7f, Color.white);
            UI.Circle(me, 5.4f, mine);
        }
    }
}
