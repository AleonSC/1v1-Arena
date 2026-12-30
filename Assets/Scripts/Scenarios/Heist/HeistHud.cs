using System.Collections.Generic;
using Robbery.Sim;
using UnityEngine;
using static Robbery.HeistPanel;

namespace Robbery
{
    /// <summary>
    /// What each of the two sees over their own view: the alarm panel from the guard's office along the bottom, and signs of the same
    /// steel over the view. Drawn from the state alone, so it's the same on both machines. HeistPanel has the parts.
    /// </summary>
    public sealed class HeistHud
    {
        /// <summary>A sign that hangs from the top for a moment.</summary>
        struct Notice { public string What, More; public Color Hue; public float Left; }
        /// <summary>The windows on the panel, in rows of three. Power is the only one that's lit when all is well.</summary>
        enum Lamp { Camera, Glass, Lasers, Doors, Grilles, Power }
        static readonly string[] LampNames = { "Camera", "Glass", "Lasers", "Doors", "Grilles", "Power" };

        /// <summary>How tall the panel is, and how wide what's on it. On a narrower screen all of it shrinks.</summary>
        const float High = 208f, Wide = 1920f;
        /// <summary>Below the score.</summary>
        const float Under = 94f;
        const float Fresh = 2.4f; // how long the lockdown is news

        readonly HeistView view;
        readonly float[] ringing = new float[LampNames.Length];
        readonly List<Rect> signs = new List<Rect>(); // over places in the building, this frame
        Notice alert, news; // the guard's, the thief's
        float lastTime, flash, zap;

        public HeistHud(HeistView view) => this.view = view;

        /// <summary>The museum has its names in capitals, as they are on its walls.</summary>
        static string Plain(string name) => name == Museum.LootNames[Museum.Star] ? "The Star" : name[0] + name.Substring(1).ToLowerInvariant();
        static string Room(Vector2 at) => Plain(Museum.RoomNames[Museum.RoomAt(at)]);
        static string LootName(int n) => Plain(Museum.LootNames[n]);

        public void React(HeistState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What);
            switch (m.Kind)
            {
                case Happening.Spotted: Ring(Lamp.Camera); Alert("Camera alarm", Room(m.At)); break; // the thief has the needle
                case Happening.CaseAlarm: Ring(Lamp.Glass); Alert("Glass alarm", Room(m.At)); News("Glass alarm", "The case is ringing", Red); break;
                case Happening.LaserTrip: Ring(Lamp.Lasers); Alert("Laser alarm", Room(m.At)); News("Laser alarm", "Duck or slide under them", Red); break;
                case Happening.ExitForced: Ring(Lamp.Doors); Alert("Door alarm", Plain(Museum.Exits[n].Name)); break;
                case Happening.DartHit: Alert("Hit!", Room(m.At), Green); break;
                case Happening.Taken: News("+$" + HeistSim.Worth(n) + "M", LootName(n), Amber); break;
                case Happening.PickedUp: News("Got it back", LootName(n), Amber); break;
                case Happening.Dropped: Alert("Loot dropped", LootName(n) + ", " + Room(m.At).ToLowerInvariant(), Amber); News("Loot dropped", LootName(n), Red); break;
                case Happening.Recovered: Alert("Back in its case", LootName(n), Green); News("Loot lost", "The guard put it back", Red); break;
                case Happening.Blackout: Alert("Power cut", "You only have your torch", Red); News("Power cut", "No cameras, lasers or grilles", Green); break;
                case Happening.GrilleDrop: Alert("Grilles down", Plain(Museum.RoomNames[n]), Amber); News("Grilles coming down", "Slide under them", Red); break;
                case Happening.Flashbang: flash = 1f; break;
            }
        }

        void Ring(Lamp which) => ringing[(int)which] = Rules.AlertTime;
        void Alert(string what, string more, Color? hue = null) => alert = new Notice { What = what, More = more, Hue = hue ?? Red, Left = 3.2f };
        void News(string what, string more, Color hue) => news = new Notice { What = what, More = more, Hue = hue, Left = 2.6f };

        public void Draw(HeistState s)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                alert.Left -= dt; news.Left -= dt;
                for (int i = 0; i < ringing.Length; i++) ringing[i] -= dt;
                flash = Mathf.MoveTowards(flash, 0f, dt * 1.6f);
                zap = Mathf.MoveTowards(zap, s.Stun > 0f ? 1f : 0f, dt * 6f);
            }
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var v = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                bool thief = p == s.Thief;
                signs.Clear();
                if (thief) DrawThief(s, v); else DrawGuard(s, v);
                Panel(s, v, thief);
                if (s.Outcome == 0) Role(v, p, thief ? "The thief" : "The guard", thief ? (s.Locked ? "Get out through a green exit" : "Steal $" + Rules.Need + "M, then get out") : s.Locked ? "Don't let them reach an exit" : "Catch the thief");
            }
        }

        /// <summary>In the top left corner, with a stripe in the player's colour.</summary>
        static void Role(Rect v, int p, string what, string job)
        {
            var side = TextAnchor.MiddleLeft;
            var r = new Rect(v.x + 28f, 20f, Mathf.Max(UI.MeasureSign(what, 38), UI.MeasureSign(job, 25)) + 50f, 86f);
            Plate(r);
            UI.Panel(new Rect(r.x + 11f, r.y + 13f, 8f, r.height - 26f), Make.PlayerColors[p], true);
            UI.Sign(new Rect(r.x + 32f, r.y + 7f, 400f, 42f), what, 38, Ink, side);
            UI.Sign(new Rect(r.x + 32f, r.y + 47f, 400f, 30f), job, 25, Ink, side);
        }

        // ---------------------------------------------------------------- the thief

        void DrawThief(HeistState s, Rect v)
        {
            Vector2 mid = new Vector2(v.center.x, UI.H / 2f), to = s.GuardAt - s.At;
            float near = to.magnitude, fear = Mathf.InverseLerp(12f, 2.5f, near);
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

            if (Ending(s, v, s.Outcome == 1 ? "Clean getaway" : s.Outcome == 2 ? "Busted" : "The police are here", s.Outcome == 1 ? "$" + s.Worth + "M richer" : s.Outcome == 2 ? "Out of flashbangs" : "Too slow", s.Outcome == 1)) return;
            Dot(mid);

            // From the top: the lockdown or a camera making up its mind, and what has just happened.
            float y = Under;
            if (s.Locked && s.Lockdown < Fresh) y = Lockdown(s, mid, y, "Get out through a green exit");
            else if (s.Seen > 0.02f) y = Watched(mid, y, s.Seen);
            else if (s.Locked) y = Lockdown(s, mid, y, null);
            y = Hang(mid, y, news);
            if (s.Rush > 0f) y = Hang(mid, y, "Run!", null, Red, 60, Mathf.Clamp01(s.Rush * 2f), 0.6f + 0.4f * UI.Pulse(12f));
            if (s.Locked) { KeepClear(mid, y); Exits(s, v, view.Thief.Cam, s.At, true); }

            string hold = Controls.Say("Hold click", "Hold RT");
            if (s.Cutting >= 0) { HeistPanel.Ring(mid, 50f, s.Cut[s.Cutting], Amber); Note(mid, Priced(s.Cutting)); }
            else if (s.Forcing >= 0) { HeistPanel.Ring(mid, 50f, s.Forced[s.Forcing], Green); Note(mid, "Forcing the door"); }
            else if (s.Reach >= 0) Note(mid, Priced(s.Reach), hold, "to cut the glass");
            else if (s.Locked && AtExit(s)) Note(mid, null, hold, "to force the door");
        }

        static string Priced(int loot) => LootName(loot) + ", $" + HeistSim.Worth(loot) + "M";

        static bool AtExit(HeistState s)
        {
            for (int i = 0; i < Museum.Exits.Length; i++) if (HeistState.Has(s.Usable, i) && (Museum.Exits[i].At - s.At).magnitude < Rules.ExitReach) return true;
            return false;
        }

        // ---------------------------------------------------------------- the guard

        void DrawGuard(HeistState s, Rect v)
        {
            var mid = new Vector2(v.center.x, UI.H / 2f);
            if (s.Outcome == 0 && s.Locked) UI.Vignette(v, new Color(0.7f, 0.02f, 0f, 0.14f + 0.12f * UI.Pulse(7.8f)));
            float blind = Mathf.Max(s.Dazed > 0f ? Mathf.Pow(Mathf.Clamp01(s.Dazed / Rules.DazedTime), 0.7f) : 0f, flash);
            if (blind > 0f)
            {
                UI.Fill(v, new Color(1f, 1f, 1f, Mathf.Clamp01(blind * 1.15f)));
                if (s.Outcome == 0) UI.Sign(new Rect(v.x, mid.y - 60f, v.width, 120f), "Flashbang", 100, UI.Alpha(Ink, blind), TextAnchor.MiddleCenter);
            }
            if (Ending(s, v, s.Outcome == 1 ? "They got away" : s.Outcome == 2 ? "Gotcha" : "The police are here", s.Outcome == 1 ? "$" + s.Worth + "M gone" : s.Outcome == 2 ? "Thief in custody" : "Nobody is leaving", s.Outcome != 1)) return;

            var cam = view.Guard.Cam;
            float y = Under;
            if (s.OnScreens) y = Screens(s, v, mid, y);
            else
            {
                Dot(mid);
                float near = (s.At - s.GuardAt).magnitude;
                if (s.DartWait <= 0f && s.Dazed <= 0f) { UI.Fill(new Rect(mid.x - 26f, mid.y - 1f, 14f, 2f), new Color(1f, 1f, 1f, 0.6f)); UI.Fill(new Rect(mid.x + 12f, mid.y - 1f, 14f, 2f), new Color(1f, 1f, 1f, 0.6f)); }
                if (near < Rules.FireGrabReach && s.Dazed <= 0f && Mathf.Abs(Mathf.DeltaAngle(s.GuardYaw, HeistSim.Bearing(s.At - s.GuardAt))) < 50f && s.Safe <= 0f) Note(mid, null, Controls.Say("Click", "RT"), "to grab them");
            }
            if (s.Locked && s.Lockdown < Fresh) y = Lockdown(s, mid, y, "Don't let them reach an exit");
            else if (s.Locked && !s.OnScreens) y = Lockdown(s, mid, y, null);
            KeepClear(mid, Hang(mid, y, alert));
            if (s.Alert > 0f && !s.OnScreens) Marker(v, cam, HeistSim.Up(s.AlertAt, 1.3f), "!", Metres(s.AlertAt - s.GuardAt), Red, Mathf.Clamp01(s.Alert), 0.55f + 0.45f * UI.Pulse(9f));
            if (s.Locked && !s.OnScreens) Exits(s, v, cam, s.GuardAt, false); // from a camera they'd be anywhere: the map has them
        }

        /// <summary>Looking through a security camera. Returns where the next sign goes.</summary>
        float Screens(HeistState s, Rect v, Vector2 mid, float top)
        {
            float floor = UI.H - High * Fit(v), roll = Time.unscaledTime * 90f % floor;
            for (float y = 0f; y < floor; y += 6f) UI.Fill(new Rect(v.x, y, v.width, 2f), new Color(0f, 0f, 0f, 0.16f));
            UI.Fill(new Rect(v.x, roll, v.width, 70f), new Color(1f, 1f, 1f, 0.025f));

            if (HeistState.Has(s.InView, s.Screen))
            {
                var cam = view.Guard.Cam;
                Vector3 low = cam.WorldToViewportPoint(HeistSim.Up(s.At, 0f)), high = cam.WorldToViewportPoint(HeistSim.Up(s.At, s.Tall + 0.1f));
                if (low.z > 0f && high.z > 0f)
                {
                    float tall = Mathf.Max(60f, (high.y - low.y) * UI.H), wide = tall * 0.55f + 20f;
                    var box = new Rect(v.x + low.x * v.width - wide / 2f, (1f - high.y) * UI.H - 8f, wide, tall + 16f);
                    Brackets(box, Red);
                    // Below them, unless the panel is in the way.
                    Lit(new Rect(box.center.x - 74f, box.yMax + 56f < floor ? box.yMax + 12f : box.y - 52f, 148f, 40f), "Intruder", 30, Red);
                }
            }

            const float size = 50f, gap = 7f;
            int all = Museum.Watchers.Length;
            float across = all * (size + gap) - gap;
            var r = new Rect(mid.x - across / 2f - 16f, top, across + 32f, size + 56f);
            Steel(r);
            for (int i = 0; i < all; i++) Lit(new Rect(r.x + 16f + i * (size + gap), top + 14f, size, size), (i + 1).ToString(), 32, Amber, i == s.Screen ? 1f : 0f, 1f, 14f);
            Write(new Rect(r.x, top + size + 18f, r.width, 34f), $"Camera {s.Screen + 1}, {Plain(Museum.RoomNames[Museum.Watchers[s.Screen].Room]).ToLowerInvariant()}", 27, Cream);

            string hint = Controls.Say("Click", "RT") + ": next camera      " + Controls.Say("R", "X") + ": drop the grilles round this room";
            float longest = UI.MeasureSign(hint, 25) + 44f;
            var plate = new Rect(mid.x - longest / 2f, floor - 62f, longest, 42f);
            Plate(plate);
            UI.Sign(plate, hint, 25, Ink);
            return r.yMax + 8f;
        }

        // ---------------------------------------------------------------- signs over the view

        /// <summary>A lit window in a steel frame, and a line under it. Returns where the next one goes.</summary>
        static float Hang(Vector2 mid, float y, string what, string more, Color hue, int size, float a, float on = 1f)
        {
            float high = Mathf.Round(size * 1.22f), wide = Mathf.Max(size * 4f, Mathf.Max(UI.MeasureSign(what, size) + size, more == null ? 0f : UI.MeasureSign(more, 27) + 20f)) + 24f;
            var r = new Rect(mid.x - wide / 2f, y, wide, high + (more == null ? 24f : 52f));
            Steel(r, a);
            Lit(new Rect(r.x + 12f, y + 12f, wide - 24f, high), what, size, hue, on, a);
            if (more != null) Write(new Rect(r.x + 8f, y + high + 14f, wide - 16f, 34f), more, 27, UI.Alpha(Cream, a));
            return r.yMax + 8f;
        }
        static float Hang(Vector2 mid, float y, Notice n) => n.Left <= 0f ? y : Hang(mid, y, n.What, n.More, n.Hue, 48, Mathf.Clamp01(n.Left * 3f));

        /// <summary>more: null once it isn't news any more, which makes it smaller.</summary>
        static float Lockdown(HeistState s, Vector2 mid, float y, string more)
        {
            if (more != null) return Hang(mid, y, "Lockdown", more, Red, s.OnScreens && y > Under ? 48 : 84, 1f, 0.7f + 0.3f * UI.Pulse(11f));
            if (s.Clock >= 10f) return Hang(mid, y, "Lockdown", null, Red, 34, 1f, 0.7f + 0.3f * UI.Pulse(7.8f));
            // The last seconds, one by one.
            var r = new Rect(mid.x - 95f, y, 190f, 134f);
            Steel(r);
            Well(new Rect(r.x + 12f, y + 12f, 166f, 110f));
            Digits(r.center, 90f, Mathf.CeilToInt(s.Clock).ToString(), Color.Lerp(BarOff, BarOn, 0.45f + 0.55f * (s.Clock % 1f)), Color.clear);
            return r.yMax + 8f;
        }
        static readonly Color BarOn = new Color(1f, 0.29f, 0.18f), BarOff = new Color(0.2f, 0.067f, 0.047f);

        /// <summary>A camera making up its mind, or one that has.</summary>
        static float Watched(Vector2 mid, float y, float seen)
        {
            if (seen >= 1f) return Hang(mid, y, "Camera alarm", "You're on camera", Red, 48, 1f, 0.75f + 0.25f * UI.Pulse(9f));
            var r = new Rect(mid.x - 134f, y, 268f, 154f);
            Steel(r);
            Dial(new Rect(r.x + 14f, y + 12f, 240f, 104f), seen);
            Write(new Rect(r.x, y + 117f, r.width, 34f), "A camera is looking", 27, Cream);
            return r.yMax + 8f;
        }

        /// <summary>A plate under the crosshair: what's there, and what to press for it.</summary>
        static void Note(Vector2 mid, string what, string key = null, string does = null)
        {
            const int big = 31, small = 26;
            float wide = what == null ? 0f : UI.MeasureSign(what, big), chip = 0f, line = 0f;
            if (key != null) { chip = UI.MeasureSign(key, small) + 16f; line = chip + 10f + UI.MeasureSign(does, small); }
            wide = Mathf.Max(wide, line) + 44f;
            var r = new Rect(mid.x - wide / 2f, mid.y + 78f, wide, (what == null ? 0f : 40f) + (key == null ? 0f : 38f) + 12f);
            Plate(r);
            float y = r.y + 6f;
            if (what != null) { UI.Sign(new Rect(r.x, y, wide, 40f), what, big, Ink); y += 40f; }
            if (key == null) return;
            float x = mid.x - line / 2f;
            var k = new Rect(x, y + 2f, chip, 33f);
            UI.Panel(k, Ink, true);
            UI.Sign(k, key, small, Cream);
            UI.Sign(new Rect(k.xMax + 10f, k.y, line, k.height), does, small, Ink, TextAnchor.MiddleLeft);
        }

        /// <summary>Just the four corners of a frame.</summary>
        static void Brackets(Rect r, Color c)
        {
            const float thick = 5f;
            float a = Mathf.Min(36f, r.width * 0.25f);
            for (int k = 0; k < 4; k++)
            {
                float x = k % 2 == 0 ? r.x : r.xMax, y = k < 2 ? r.y : r.yMax;
                UI.Fill(new Rect(k % 2 == 0 ? x : x - a, k < 2 ? y : y - thick, a, thick), c);
                UI.Fill(new Rect(k % 2 == 0 ? x : x - thick, k < 2 ? y + thick : y - a, thick, a - thick), c);
            }
        }

        static void Dot(Vector2 mid)
        {
            UI.Circle(mid, 5f, new Color(0f, 0f, 0f, 0.4f));
            UI.Circle(mid, 3.4f, new Color(1f, 1f, 1f, 0.9f));
        }

        static bool Ending(HeistState s, Rect v, string what, string more, bool good)
        {
            if (s.Outcome == 0) return false;
            UI.Vignette(v, good ? new Color(0f, 0.12f, 0.08f, 0.8f) : new Color(0.25f, 0f, 0f, 0.9f));
            Hang(new Vector2(v.center.x, 0f), 140f, what, more, good ? Green : Red, 96, 1f);
            return true;
        }

        static string Metres(Vector2 way) => Mathf.RoundToInt(way.magnitude) + " m";

        /// <summary>What hangs from the top, down to y: signs over places in the building go below it.</summary>
        void KeepClear(Vector2 mid, float y) { if (y > Under) signs.Add(new Rect(mid.x - 210f, 0f, 420f, y - 6f)); }

        void Exits(HeistState s, Rect v, Camera cam, Vector2 from, bool thief)
        {
            for (int i = 0; i < Museum.Exits.Length; i++)
            {
                if (!HeistState.Has(s.Usable, i)) continue;
                var e = Museum.Exits[i];
                if ((e.At - from).magnitude < Rules.ExitReach) continue; // right in front of them
                bool forced = s.Forced[i] > 0.12f;
                Marker(v, cam, HeistSim.Up(e.At, 2.3f), "Exit", Plain(e.Name) + ", " + Metres(e.At - from), thief ? Green : forced ? Red : Amber, 1f, !thief && forced ? 0.5f + 0.5f * UI.Pulse(12f) : 1f);
            }
        }

        /// <summary>A sign over a place in the building, kept at the edge of the view when it's off to a side.</summary>
        void Marker(Rect v, Camera cam, Vector3 world, string sign, string more, Color c, float a, float on)
        {
            var at = cam.WorldToViewportPoint(world);
            var off = new Vector2(at.x - 0.5f, at.y - 0.5f);
            if (at.z < 0f) off = -off;
            // Within an oval, away from the corners' own business.
            float reach = Mathf.Sqrt(off.x * off.x / 0.17f + off.y * off.y / 0.042f);
            bool outside = at.z < 0f || reach > 1f;
            if (outside) off /= Mathf.Max(reach, 1e-3f);
            var p = new Vector2(v.x + (0.5f + off.x) * v.width, (0.5f - off.y) * UI.H);

            float arrow = outside ? 40f : 0f, lit = (sign.Length < 2 ? 56f : 92f) + arrow, wide = Mathf.Max(lit, UI.MeasureSign(more, 23) + 4f) + 20f;
            var r = new Rect(Mathf.Clamp(p.x - wide / 2f, v.x + 20f, v.xMax - wide - 20f), p.y - 48f, wide, 96f);
            // Two that are on the same side: one below the other.
            for (int k = 0; k < signs.Count; k++) if (signs[k].Overlaps(r)) { r.y = signs[k].yMax + 6f; k = -1; }
            signs.Add(r);
            Steel(r, a);
            var window = new Rect(r.x + 10f, r.y + 10f, wide - 20f, 50f);
            Lit(window, null, 0, c, on, a, 20f);
            var ink = UI.Alpha(On(c), a);
            int way = Mathf.Abs(off.x) * v.width > Mathf.Abs(off.y) * UI.H ? (off.x > 0f ? 1 : 3) : off.y > 0f ? 0 : 2;
            float text = UI.MeasureSign(sign, 42), x = window.center.x - (text + arrow) / 2f;
            if (outside && way == 3) { Arrow(new Vector2(x + 15f, window.center.y), 34f, way, ink); x += arrow; }
            UI.Sign(new Rect(x, window.y, text, window.height), sign, 42, ink);
            if (outside && way != 3) Arrow(new Vector2(x + text + 23f, window.center.y), 34f, way, ink);
            Write(new Rect(r.x + 4f, window.yMax + 1f, wide - 8f, 32f), more, 23, UI.Alpha(Cream, a));
        }

        // ---------------------------------------------------------------- the panel

        static float Fit(Rect v) => Mathf.Min(1f, v.width / Wide);

        void Panel(HeistState s, Rect v, bool thief)
        {
            // Everything on it is laid out on 1920 by 1080, with its foot on the lower edge.
            float k = Fit(v), power = s.Dark > 0f ? 0f : 1f, dim = s.Dark > 0f ? 0.55f : 1f;
            Steel(new Rect(v.x - 20f, UI.H - High * k, v.width + 40f, High * k + 16f), 1f, dim);
            var was = GUI.matrix;
            GUI.matrix = was * Matrix4x4.TRS(new Vector3(v.center.x - Wide * k / 2f, UI.H * (1f - k), 0f), Quaternion.identity, new Vector3(k, k, 1f));
            const float top = UI.H - High;

            Steel(new Rect(28f, 744f, 426f, 356f), 1f, dim);
            Well(new Rect(46f, 762f, 390f, 300f));
            Plan(s, new Rect(58.5f, 772f, 365f, 280f), thief);
            Screw(new Vector2(41f, 757f), 35f, dim); Screw(new Vector2(441f, 757f), 100f, dim);
            Screw(new Vector2(1899f, top + 18f), 20f, dim); Screw(new Vector2(1899f, 1061f), 75f, dim);

            // The clock runs on a battery.
            var label = Dimmed(Cream, dim);
            var clock = new Rect(478f, 896f, 236f, 106f);
            Well(clock);
            int left = Mathf.CeilToInt(Mathf.Max(0f, s.Clock));
            float lit = s.Clock < 10f && s.Outcome == 0 ? 0.45f + 0.55f * (s.Clock % 1f) : 1f;
            Digits(clock.center, 78f, $"{left / 60}:{left % 60:00}", Color.Lerp(BarOff, BarOn, lit), BarOff);
            Write(new Rect(478f, 1010f, 236f, 32f), "Until the police", 25, label);

            // What the building has noticed.
            for (int i = 0; i < LampNames.Length; i++)
            {
                var r = new Rect(742f + i % 3 * 126f, 896f + i / 3 * 70f, 118f, 62f);
                var (c, on) = LampOf(s, (Lamp)i, thief);
                Lit(r, LampNames[i], 27, c, on * power);
            }
            Write(new Rect(742f, 1034f, 370f, 32f), "Alarms", 25, label);

            // A window for each million.
            int worth = s.Worth;
            var money = !thief ? Red : worth >= Rules.Need ? Green : Amber;
            for (int i = 0; i < Rules.Need; i++) Lit(new Rect(1140f + i * 64f, 896f, 56f, 56f), "$" + (i + 1) + "M", 25, money, i < worth ? power : 0f, 1f, 20f);
            Write(new Rect(1140f, 956f, 248f, 32f), (thief ? "Taken" : "Stolen") + (worth > Rules.Need ? ": $" + worth + "M" : ""), 25, label);
            if (thief)
            {
                string bangs = s.Flashbangs == 0 ? "Last chance" : "Flashbangs";
                float wide = Rules.Flashbangs * 40f + UI.MeasureSign(bangs, 25), x = 1264f - wide / 2f;
                for (int i = 0; i < Rules.Flashbangs; i++) Bulb(new Vector2(x + 15f + i * 40f, 1016f), 15f, i < s.Flashbangs);
                UI.Sign(new Rect(x + Rules.Flashbangs * 40f, 1000f, 200f, 32f), bangs, 25, s.Flashbangs == 0 ? Color.Lerp(Red, Color.white, 0.4f) : label, TextAnchor.MiddleLeft);
            }
            else
            {
                int there = 0;
                for (int i = 0; i < Museum.Cases.Length; i++) if (HeistState.Has(s.OnShow & ~s.Gone, i)) there++;
                Write(new Rect(1140f, 1000f, 248f, 32f), there + " still on show", 25, label);
            }

            if (thief)
            {
                Tool(0, Icon.Slide, "Slide", Controls.Say("Space", "A"), 1f - s.SlideWait / Rules.SlideWait, -1, s.Slide > 0f);
                Tool(1, Icon.Smoke, "Smoke", Controls.Say("R", "X"), s.Smokes > 0 ? 1f : 0f, s.Smokes);
                Tool(2, Icon.Power, "Cut power", Controls.Say("Right click", "LT"), s.Blackout ? 1f : 0f, s.Blackout ? 1 : 0);
                Tool(3, Icon.Sneak, "Sneak", Controls.Say("C", "B"), 1f, -1, s.Duck > 0.5f && s.Slide <= 0f);
            }
            else
            {
                Tool(0, Icon.Dart, "Dart", Controls.Say("Click", "RT"), 1f - s.DartWait / Rules.DartWait, -1);
                Tool(1, Icon.Lunge, "Lunge", Controls.Say("Space", "A"), 1f - s.LungeWait / Rules.LungeWait, -1);
                Tool(2, Icon.Grilles, "Grilles", Controls.Say("R", "X"), power * (1f - s.LockWait / Rules.LockWait), -1);
                Tool(3, Icon.Cameras, "Cameras", Controls.Say("Right click", "LT"), power, -1, s.OnScreens);
            }
            GUI.matrix = was;

            void Tool(int i, Icon icon, string name, string key, float ready, int many, bool pressed = false) => Button(new Rect(1412f + i * 120f, 890f, 112f, 106f), icon, name, key, ready, many, pressed, dim);
        }

        /// <summary>Which colour it is and how bright, 0 to 1. Only what the player can know anyway.</summary>
        (Color, float) LampOf(HeistState s, Lamp which, bool thief)
        {
            if (which == Lamp.Power) return (White, 1f);
            if (s.Locked) return (Red, 0.65f + 0.35f * UI.Pulse(7.8f));
            bool on = ringing[(int)which] > 0f;
            if (which == Lamp.Camera && s.SeenBy >= 0) on = true;
            if (which == Lamp.Grilles) for (int i = 0; i < Museum.Doors; i++) if (s.Shut[i] > 0.2f) on = true;
            if (on) return (Red, 0.7f + 0.3f * UI.Pulse(9f));
            return (Amber, thief && which == Lamp.Camera && s.Seen > 0.02f ? 1f : 0f);
        }

        // ---------------------------------------------------------------- the floor plan

        const int Dots = 12; // to the metre
        static Texture2D plan;

        /// <summary>The museum from above, drawn once from the same boxes people bump into. Its floor is clear.</summary>
        static Texture2D PlanPicture()
        {
            if (plan != null) return plan;
            int w = Mathf.RoundToInt(Museum.East * 2f + 1f) * Dots, h = Mathf.RoundToInt(Museum.North * 2f + 1f) * Dots;
            var px = new Color32[w * h];
            Color32 floor = UI.Alpha(Cream, 0f), wall = Cream, thing = UI.Alpha(Cream, 0.27f);
            for (int i = 0; i < px.Length; i++) px[i] = floor;
            foreach (var s in Museum.Solids) Stamp(s, thing);
            foreach (var s in Museum.Walls) if (s.Low <= 0f) Stamp(s, wall);
            plan = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Floor plan", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            plan.SetPixels32(px);
            plan.Apply(true, true);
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
            Vector2 Spot(Vector2 p) => new Vector2(r.x + (p.x + Museum.East + 0.5f) / (Museum.East * 2f + 1f) * r.width, r.yMax - (p.y + Museum.North + 0.5f) / (Museum.North * 2f + 1f) * r.height);
            float metre = r.width / (Museum.East * 2f + 1f);
            bool alarm = !thief && s.Alert > 0f;

            // Each room has a light of its own.
            int here = !thief && s.OnScreens ? Museum.Watchers[s.Screen].Room : Museum.RoomAt(thief ? s.At : s.GuardAt), there = alarm ? Museum.RoomAt(s.AlertAt) : -1;
            for (int i = 0; i < Museum.Rooms; i++)
            {
                var c = s.Locked ? new Color(0.33f, 0.137f, 0.11f) : i == here ? new Color(0.302f, 0.38f, 0.345f) : new Color(0.15f, 0.196f, 0.18f);
                if (s.Locked && i == here) c = new Color(0.45f, 0.2f, 0.16f);
                if (i == there) c = Color.Lerp(c, new Color(0.7f, 0.17f, 0.1f), Mathf.Clamp01(s.Alert) * (0.6f + 0.4f * UI.Pulse(9f)));
                if (s.Dark > 0f) c = Dimmed(c, 0.5f);
                float Edge(int n, float end) => n == 0 ? -end : n == 1 ? -Museum.Inner : n == 2 ? Museum.Inner : end;
                Vector2 a = Spot(new Vector2(Edge(i % 3, Museum.East), Edge(i / 3 + 1, Museum.North))), b = Spot(new Vector2(Edge(i % 3 + 1, Museum.East), Edge(i / 3, Museum.North)));
                UI.Fill(Rect.MinMaxRect(a.x, a.y, b.x, b.y), c);
            }

            if (s.Dark <= 0f)
                for (int i = 0; i < Museum.Watchers.Length; i++)
                    Cone(Spot(Museum.Watchers[i].At), s.WatcherYaw[i], 5.6f * metre, Rules.WatcherHalfAngle, s.SeenBy == i ? UI.Alpha(Red, 0.65f) : new Color(0.66f, 0.77f, 0.84f, 0.24f));
            UI.Image(r, PlanPicture(), Color.white);
            if (thief || s.Dark <= 0f)
                for (int i = 0; i < Museum.Watchers.Length; i++) UI.Circle(Spot(Museum.Watchers[i].At), 4.2f, s.SeenBy == i ? Red : new Color(0.66f, 0.77f, 0.84f));

            for (int i = 0; i < Museum.Doors; i++)
            {
                if (s.Shut[i] < 0.2f) continue;
                var d = Museum.AllDoors[i];
                var c = Spot(d.At);
                float a = Museum.DoorHalf * 2f * metre;
                UI.Fill(d.Across ? new Rect(c.x - 3f, c.y - a / 2f, 6f, a) : new Rect(c.x - a / 2f, c.y - 3f, a, 6f), Red);
            }
            for (int i = 0; i < Museum.Cases.Length; i++)
            {
                if (!HeistState.Has(s.OnShow, i)) continue;
                var c = Spot(Museum.Cases[i]);
                float size = i == Museum.Star ? 8f : 6f;
                if (HeistState.Has(s.Gone, i)) Cross(c, size * 2.4f, new Color(0.62f, 0.66f, 0.63f)); else UI.Circle(c, size, Amber);
            }
            if (s.Fallen >= 0) UI.Circle(Spot(s.FallenAt), 6f + 2.5f * UI.Pulse(8f), Amber);
            for (int i = 0; s.Locked && i < Museum.Exits.Length; i++)
                if (HeistState.Has(s.Usable, i)) { var c = Spot(Museum.Exits[i].At); float half = 8f + 2f * UI.Pulse(6f); UI.Glow(c, 24f, UI.Alpha(Green, 0.6f)); UI.Panel(new Rect(c.x - half, c.y - half, half * 2f, half * 2f), Green, true); }
            if (alarm)
            {
                var c = Spot(s.AlertAt);
                float a = Mathf.Clamp01(s.Alert);
                UI.Circle(c, 14f + 8f * UI.Pulse(9f), UI.Alpha(Red, 0.4f * a));
                UI.Circle(c, 11f, UI.Alpha(Red, a));
                UI.Sign(new Rect(c.x - 20f, c.y - 14f, 40f, 28f), "!", 22, new Color(1f, 1f, 1f, a));
            }
            Me(Spot(thief ? s.At : s.GuardAt), thief ? s.Yaw : s.GuardYaw, 38f, Make.PlayerColors[thief ? s.Thief : 1 - s.Thief]);
        }
    }
}
