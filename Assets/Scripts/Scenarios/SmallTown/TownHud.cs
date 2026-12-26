using Tiny.Sim;
using UnityEngine;

namespace Tiny
{
    /// <summary>What's written over the picture, for each of them in their part of the screen.</summary>
    public sealed class TownHud
    {
        public delegate bool Finder(int player, Vector3 at, out Vector2 where);

        static readonly Color Gold = new Color(1f, 0.82f, 0.32f), Red = new Color(1f, 0.32f, 0.27f), Green = new Color(0.45f, 1f, 0.55f), Ink = new Color(0.05f, 0.06f, 0.09f, 0.78f);
        static readonly string[] names = { "car", "van", "fire engine", "bench", "stall", "tree", "tree", "bush", "lamp post", "figure", "bin", "table", "bed", "crate" };
        /// <summary>From how far away the tiny one is told where a gem is.</summary>
        const float GemSense = 22f;

        struct News { public string What; public Color Color; public float Left; }

        readonly Finder find;
        News small, big;
        Vector2 heardAt;
        float heardLeft, lastTime, gemPop, roofless;

        public TownHud(Finder find) { this.find = find; }

        void Tell(bool giant, string what, Color c, float seconds = 1.8f) { var n = new News { What = what, Color = c, Left = seconds }; if (giant) big = n; else small = n; }

        public void React(TownState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What);
            switch (m.Kind)
            {
                case Happening.Gem:
                    gemPop = 1f;
                    int left = Rules.Needed - n;
                    Tell(false, left <= 0 ? "" : left == 1 ? "ONE MORE" : left + " TO GO", Gold);
                    Tell(true, "THEY'VE GOT " + n + (n == 1 ? " GEM" : " GEMS") + (left > 0 ? "  ·  somewhere round there" : ""), Gold, 2.4f);
                    break;
                case Happening.Spotted: Tell(false, "SPOTTED", Red, 1.4f); Tell(true, "THERE!", Green, 1.4f); break;
                case Happening.Rattle: Tell(false, "THE THUMP GAVE YOU AWAY", Red); Tell(true, "SOMETHING SQUEAKED", Green); break;
                case Happening.Thump: if (s.Runner.Rattled <= 0f) Tell(true, "NOT A SOUND", UI.Muted, 1.2f); break;
                case Happening.Knock: Tell(true, "THE ROOF'S IN THE WAY", UI.Muted, 1.2f); break;
                case Happening.Ow: Tell(true, "OW! THAT WAS SHARP", Red); Tell(false, "THEY HURT THEIR HAND", Green); break;
                case Happening.Broke: if (n >= 0 && n < Town.Things.Length && Town.Of(Town.Things[n].What).Shelter && Town.Within(s.Runner.At, Town.Things[n], 0.6f)) Tell(false, "THE " + names[(int)Town.Things[n].What].ToUpperInvariant() + " SAVED YOU", Gold); break;
                case Happening.Windup: Tell(false, s.Runner.Decoys > 0 ? "DECOY OFF  ·  one left" : "DECOY OFF  ·  that was the last", Color.white); break;
                case Happening.RoofUp: if (n >= 0 && Town.HouseAt(s.Runner.At) == n) { Tell(false, "THE ROOF!", Red); roofless = 1f; } break;
                case Happening.Derailed: Tell(true, "DERAILED", Gold, 1.4f); break;
                case Happening.Bumped: Tell(false, "MIND THE TRAIN", Red, 1.2f); break;
            }
        }

        public void Draw(TownState s, float over)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                small.Left -= dt; big.Left -= dt; gemPop = Mathf.MoveTowards(gemPop, 0f, dt * 2.5f); roofless = Mathf.MoveTowards(roofless, 0f, dt);
            }
            int shown = 0;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                shown++;
                var v = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                bool giant = p == s.Big, right = part.Value.x > 0f, mouse = p == 0 || Controls.SoloMachine;
                if (!Ending(s, v, giant, over))
                {
                    if (giant) DrawBig(s, v, p, right, mouse); else DrawSmall(s, v, p, right, mouse);
                    var news = giant ? big : small;
                    if (news.Left > 0f && news.What != "") UI.Text(new Rect(v.x, 196f, v.width, 46f), news.What, v.width < 1000f ? 26 : 30, UI.Alpha(news.Color, Mathf.Clamp01(news.Left * 2f)), TextAnchor.MiddleCenter, true, 2);
                }
                Role(v, p, right, giant ? "THE GIANT" : "THE TINY ONE", giant ? "Squash the little thief" : "Get " + Rules.Needed + " gems, and stay out of sight");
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

        static void Dot(Vector2 mid) { UI.Circle(mid, 4f, new Color(0f, 0f, 0f, 0.35f)); UI.Circle(mid, 2.6f, new Color(1f, 1f, 1f, 0.75f)); }
        static void Prompt(Vector2 mid, float down, string key, string what) => UI.Text(new Rect(mid.x - 400f, mid.y + down, 800f, 40f), UI.Colored(key, Gold) + "  " + what, 26, Color.white, TextAnchor.MiddleCenter, true, 2);

        /// <summary>One little stone for each that's needed.</summary>
        void Stones(TownState s, Rect v, float y)
        {
            float gap = Mathf.Min(44f, (v.width - 60f) / Rules.Needed), x = v.center.x - gap * (Rules.Needed - 1) / 2f;
            for (int i = 0; i < Rules.Needed; i++)
            {
                bool got = i < s.Runner.Gems;
                float size = got ? 13f + (i == s.Runner.Gems - 1 ? 9f * gemPop : 0f) : 10f;
                Gem(new Vector2(x + i * gap, y), size + 3f, new Color(0f, 0f, 0f, 0.45f));
                Gem(new Vector2(x + i * gap, y), size, got ? Gold : new Color(1f, 1f, 1f, 0.22f));
            }
        }

        static void Gem(Vector2 c, float r, Color color)
        {
            UI.Triangle(new Rect(c.x - r * 0.8f, c.y - r, r * 1.6f, r), color);
            UI.Triangle(new Rect(c.x - r * 0.8f, c.y + r, r * 1.6f, -r), color);
        }

        /// <summary>An eye that opens the nearer they are to being noticed.</summary>
        static void Eye(Vector2 c, float open, Color color)
        {
            const float wide = 46f;
            if (open < 0.08f) // shut, with its lashes down
            {
                for (int i = -12; i <= 12; i++) UI.Circle(new Vector2(c.x + i / 12f * wide * 0.8f, c.y + 9f * (1f - i * i / 144f)), 2f, color);
                for (int i = -2; i <= 2; i++) for (int k = 1; k < 4; k++) UI.Circle(new Vector2(c.x + i * 14f + i * k * 1.1f, c.y + 9f * (1f - i * i * 0.13f) + k * 3f), 1.6f, color);
                return;
            }
            float high = Mathf.Lerp(3f, 24f, open);
            for (int i = -12; i <= 12; i++)
            {
                float t = i / 12f, h = high * (1f - t * t);
                UI.Circle(new Vector2(c.x + t * wide, c.y - h), 2.6f, color);
                UI.Circle(new Vector2(c.x + t * wide, c.y + h), 2.6f, color);
            }
            if (open < 0.15f) return;
            UI.Circle(c, Mathf.Min(high * 0.72f, 15f), color);
            UI.Circle(c, Mathf.Min(high * 0.34f, 7f), new Color(0.05f, 0.05f, 0.07f, color.a));
        }

        // ---------------------------------------------------------------- the tiny one

        void DrawSmall(TownState s, Rect v, int p, bool right, bool mouse)
        {
            var r = s.Runner;
            var g = s.Giant;
            var mid = new Vector2(v.center.x, UI.H / 2f);
            bool caught = r.Shown > 0f || r.Rattled > 0f;
            float near = 0f;
            if (g.Doing != Strike.None && !g.Landed)
            {
                // Is this one for them?
                float far = (r.At - g.Target).magnitude;
                near = r.Sunk > 0.5f ? 0f : Mathf.Clamp01(1.4f - far / 7f);
            }
            if (near > 0f) UI.Vignette(v, new Color(0.45f, 0f, 0f, 0.75f * near * (0.6f + 0.4f * UI.Pulse(22f))));
            else if (caught) UI.Vignette(v, new Color(1f, 0.25f, 0.2f, 0.28f + 0.14f * UI.Pulse(9f)));

            Dot(mid);
            Stones(s, v, UI.H - 62f);

            // How noticed they are, and why not.
            var c = caught ? Color.Lerp(Red, Color.white, 0.35f * UI.Pulse(12f)) : Color.Lerp(Color.white, Red, r.Seen);
            Eye(new Vector2(mid.x, 268f), caught ? 1f : r.Seen, UI.Alpha(c, caught || r.Exposed || r.Seen > 0.02f ? 0.95f : 0.4f));
            string where = near > 0.45f ? "" : r.InCrack || r.Sunk > 0.5f ? UI.Colored("IN A CRACK", Green) + "  ·  no hand gets in here" : r.Riding >= 0 ? UI.Colored("ON THE TRAIN", Gold) + "  ·  it goes all the way round"
                : s.Indoors(r.At) ? UI.Colored("INDOORS", Green) + "  ·  as long as the roof is on" : r.Posing ? UI.Colored("ONE OF THE FIGURES", Green) + "  ·  don't move" : Under(s) ? UI.Colored("UNDER COVER", Green) + "  ·  good for one slap"
                : r.Exposed ? UI.Colored("THEY COULD SEE YOU", Red) : "";
            if (where != "") UI.Text(new Rect(v.x, 298f, v.width, 34f), where, 22, UI.Alpha(Color.white, 0.88f), TextAnchor.MiddleCenter, true, 2);

            if (near > 0.45f) UI.Text(new Rect(v.x, mid.y - 210f, v.width, 70f), "RUN!", 58, Color.Lerp(Red, Color.white, 0.4f * UI.Pulse(20f)), TextAnchor.MiddleCenter, true, 3);
            else if (roofless > 0f && s.Outcome == 0) UI.Text(new Rect(v.x, mid.y - 200f, v.width, 60f), "GET OUT OR GET UNDER SOMETHING", 34, UI.Alpha(Red, roofless * 2f), TextAnchor.MiddleCenter, true, 3);

            if (r.Digging >= 0)
            {
                UI.Bar(new Rect(mid.x - 130f, mid.y + 90f, 260f, 22f), r.Dug, Gold);
                UI.Text(new Rect(mid.x - 300f, mid.y + 114f, 600f, 34f), "PULLING IT LOOSE", 22, Color.white, TextAnchor.MiddleCenter, true, 2);
            }
            else if (r.Riding >= 0) Prompt(mid, 74f, mouse ? "CLICK" : "ENTER", Town.HouseAt(r.At) >= 0 ? "not in the tunnel" : "jump off");
            else if (s.Boardable >= 0) Prompt(mid, 74f, mouse ? "CLICK" : "ENTER", "climb aboard");
            else if (r.InCrack && r.Gems < 2) Prompt(mid, 74f, mouse ? "SPACE" : "R SHIFT", "hop out");

            for (int i = 0; i < s.Gems.Length; i++)
            {
                if (s.Got[i] || i == r.Digging) continue;
                var at = s.GemAt(i);
                float far = (new Vector2(at.x, at.z) - r.At).magnitude;
                if (far < GemSense) Point(p, v, at + Vector3.up * 0.7f, Gold, far, i);
            }

            Tools(v, right,
                ("DIVE", mouse ? "SPACE" : "R SHIFT", 1f - r.DiveRest / Rules.DiveWait, "", r.Diving),
                ("SNEAK", mouse ? "C" : "H", 1f, "", r.Duck),
                ("DECOY", mouse ? "CLICK" : "ENTER", r.Decoys > 0 && s.Decoy.Left <= 0f ? 1f : 0f, "× " + r.Decoys, s.Decoy.Left > 0f));
        }

        static bool Under(TownState s) => Town.Under(s.Runner.At, s.Broken) >= 0;

        /// <summary>A small stone over the place, with how far it is.</summary>
        void Point(int player, Rect v, Vector3 at, Color c, float far, int which)
        {
            if (!find(player, at, out var q) || q.x < 0.03f || q.x > 0.97f || q.y < 0.16f || q.y > 0.88f) return;
            var p = new Vector2(v.x + q.x * v.width, q.y * UI.H);
            float a = Mathf.Lerp(0.95f, 0.25f, far / GemSense);
            Gem(p, 9f, new Color(0f, 0f, 0f, 0.4f * a));
            Gem(p, 7f, UI.Alpha(c, a));
            UI.Text(new Rect(p.x - 60f, p.y - 36f, 120f, 26f), Mathf.CeilToInt(far) + " m", 17, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, true, 1);
        }

        // ---------------------------------------------------------------- the giant

        /// <summary>Where on the screen a place is. If it's out of view, false, and where: at the edge it's nearest to.</summary>
        bool InView(int player, Rect v, Vector3 at, out Vector2 where)
        {
            bool ahead = find(player, at, out var q), seen = ahead && q.x > 0.03f && q.x < 0.97f && q.y > 0.08f && q.y < 0.92f;
            if (!seen) { if (!ahead) q = new Vector2(1f - q.x, 0.8f); q = new Vector2(Mathf.Clamp(q.x, 0.06f, 0.94f), Mathf.Clamp(q.y, 0.2f, 0.8f)); }
            where = new Vector2(v.x + q.x * v.width, q.y * UI.H);
            return seen;
        }

        void DrawBig(TownState s, Rect v, int p, bool right, bool mouse)
        {
            var r = s.Runner;
            var g = s.Giant;
            var mid = new Vector2(v.center.x, UI.H / 2f);
            if (g.Hurt > 0f) { UI.Vignette(v, new Color(0.7f, 0f, 0f, 0.55f * Mathf.Clamp01(g.Hurt))); UI.Text(new Rect(v.x, mid.y + 110f, v.width, 56f), "OW!", 54, Color.Lerp(Red, Color.white, 0.4f * UI.Pulse(14f)), TextAnchor.MiddleCenter, true, 3); }

            // Where they are, for as long as the giant knows.
            bool plain = r.Shown > 0f, rattled = r.Rattled > 0f;
            if (plain || rattled)
            {
                bool seen = InView(p, v, new Vector3(r.At.x, 1.6f, r.At.y), out var c);
                float hop = 7f * UI.Pulse(9f), a = Mathf.Clamp01(Mathf.Max(r.Shown, r.Rattled) * 3f);
                var tint = UI.Alpha(plain ? Red : Gold, a);
                UI.Triangle(new Rect(c.x - 13f, c.y - 12f - hop, 26f, -20f), UI.Alpha(Color.black, 0.5f * a));
                UI.Triangle(new Rect(c.x - 11f, c.y - 14f - hop, 22f, -17f), tint);
                if (seen && !plain) for (int k = 0; k < 20; k++) { float b = k * 0.314f, w = 26f + 14f * UI.Pulse(5f); UI.Circle(c + new Vector2(Mathf.Sin(b), Mathf.Cos(b)) * w, 2.2f, tint); }
            }
            // Roughly where a gem went is a ring on the table (TownView.Marks); from here it's only which way to look for it.
            else if (s.Hint.Left > 0f && !InView(p, v, new Vector3(s.Hint.At.x, 0f, s.Hint.At.y), out var c))
            {
                float a = Mathf.Clamp01(s.Hint.Left);
                var way = (c - mid).normalized;
                c += way * 6f * UI.Pulse(9f);
                Gem(c, 17f, UI.Alpha(Color.black, 0.5f * a));
                Gem(c, 14f, UI.Alpha(Gold, a));
                for (int k = 0; k < 7; k++) UI.Circle(c + way * (27f - 2.2f * Mathf.Abs(k - 3)) + new Vector2(-way.y, way.x) * (k - 3) * 5f, 2.6f, UI.Alpha(Gold, a)); // this way
            }

            Dot(mid);
            // What they have and what's left, for the giant's nerves.
            UI.Text(new Rect(v.x, UI.H - 96f, v.width, 40f), "GEMS TAKEN  " + UI.Colored(r.Gems + " / " + Rules.Needed, r.Gems >= Rules.Needed - 2 ? Red : Gold), 26, Color.white, TextAnchor.MiddleCenter, true, 2);
            if (g.Doing == Strike.None && g.Hurt <= 0f)
            {
                if (g.Roof >= 0 && g.Lift >= 1f) UI.Text(new Rect(v.x, 246f, v.width, 36f), UI.Colored(Town.Houses[g.Roof].Name.ToUpperInvariant(), Gold) + "  ·  poke in it, or let go to put the roof back", 22, UI.Alpha(Color.white, 0.88f), TextAnchor.MiddleCenter, true, 2);
                else if (s.Liftable >= 0) Prompt(mid, 74f, mouse ? "HOLD R CLICK" : "HOLD O", "lift the roof");
                else if (s.Time < 14f && g.Roof < 0) UI.Text(new Rect(v.x, 246f, v.width, 36f), "Look for something that moves", 22, UI.Alpha(Color.white, 0.85f), TextAnchor.MiddleCenter, true, 2);
            }
            float busy = g.Doing == Strike.None ? 1f : Mathf.Clamp01(Mathf.Max(0f, g.T) / (Rules.Windup(g.Doing) + Rules.Rest(g.Doing)));
            Tools(v, right,
                (s.Fits ? "SLAP" : "POKE", mouse ? "CLICK" : "ENTER", g.Hurt > 0f ? 0f : busy, "", g.Doing == Strike.Palm || g.Doing == Strike.Finger),
                ("THUMP", mouse ? "SPACE" : "R SHIFT", 1f - g.FistRest / Rules.FistWait, "", g.Doing == Strike.Fist),
                ("ROOF", mouse ? "R CLICK" : "O", 1f, "", g.Roof >= 0));
        }

        // ---------------------------------------------------------------- for both

        static bool Ending(TownState s, Rect v, bool giant, float over)
        {
            if (s.Outcome == 0) return false;
            bool good = giant == (s.Outcome != 2);
            if (s.Outcome == 1 && !giant && over < TownView.Dark) UI.Fill(v, new Color(0.02f, 0.01f, 0.01f, Mathf.Clamp01(over * 14f)));
            string what = s.Outcome == 1 ? (giant ? "GOT THEM" : "SQUASHED") : s.Outcome == 2 ? (giant ? "ROBBED BLIND" : "FILTHY RICH") : giant ? "NOT ENOUGH" : "TOO SLOW";
            string more = s.Outcome == 1 ? (giant ? "Somebody should wipe the table" : "Flat as a stamp") : s.Outcome == 2 ? (giant ? "By somebody the size of an ant" : "Now to get off this table") : s.Runner.Gems + " of " + Rules.Needed + " gems";
            UI.Vignette(v, good ? new Color(0f, 0.10f, 0.08f, 0.55f) : new Color(0.25f, 0f, 0f, 0.7f));
            if (s.Outcome == 1 && over < 0.25f) return true;
            UI.Text(new Rect(v.x, 180f, v.width, 100f), what, v.width < 1000f ? 54 : 80, good ? Gold : Red, TextAnchor.MiddleCenter, true, 4);
            UI.Text(new Rect(v.x, 272f, v.width, 44f), more, 30, Color.white, TextAnchor.MiddleCenter, true, 2);
            return true;
        }

        /// <summary>What they can do, and how long until they can do it again. ready: 0 to 1.</summary>
        static void Tools(Rect v, bool right, params (string name, string key, float ready, string note, bool on)[] all)
        {
            const float size = 92f, gap = 12f;
            float x = right ? v.x + 30f : v.xMax - 30f - all.Length * (size + gap) + gap, y = UI.H - 130f;
            if (v.width < 1000f) y -= 90f; // clear of the stones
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
    }
}
