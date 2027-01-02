using System.Collections.Generic;
using Standing.Sim;
using UnityEngine;

namespace Standing
{
    using Street = Standing.Sim.Street; // another game has one too

    /// <summary>
    /// What is written over the picture: the list to choose a kit from, and in the fight their health, what is in their hands and pockets,
    /// where they aim, and where it hurts from.
    /// </summary>
    public sealed class StandingHud
    {
        static readonly Color ink = new Color(0.914f, 0.875f, 0.804f), dim = new Color(0.70f, 0.65f, 0.56f), slab = new Color(0.12f, 0.10f, 0.08f, 0.93f), line = new Color(0.29f, 0.25f, 0.20f);
        static readonly Color red = new Color(0.784f, 0.27f, 0.17f), rust = new Color(0.56f, 0.2f, 0.125f), khaki = new Color(0.75f, 0.66f, 0.455f), dark = new Color(0.07f, 0.055f, 0.04f), alarm = new Color(1f, 0.49f, 0.37f);

        struct Ache { public Vector3 From; public float Left; public bool Heard; }

        const int Done = 13;
        static readonly int[][] rows = { new[] { 0, 1, 2 }, new[] { 3, 4, 5 }, new[] { 6, 7, 8, 9 }, new[] { 10, 11, 12 }, new[] { Done } };
        static readonly string[] pictures = { "ar", "smg", "sniper", "pistol", "shotgun", "crossbow", "flash", "smoke", "frag", "hook", "decoy", "shield", "medkit" };
        readonly Texture2D[] icons = new Texture2D[pictures.Length];

        readonly Dictionary<string, string[]> broken = new Dictionary<string, string[]>();
        readonly List<Ache> aches = new List<Ache>();
        readonly List<PointerEvent> clicks = new List<PointerEvent>();
        int focus = Done;
        string says = "";
        float saysFor, hit, hitKind, pain, gap = 10f, pinned, clock;
        bool big;
        /// <summary>Their health as the bar still shows it: what was just lost stays there a moment.</summary>
        float lost = Rules.Hp;
        Vector2 mouse;

        public void Reset()
        {
            aches.Clear(); saysFor = hit = pain = pinned = 0f; lost = Rules.Hp; focus = Done;
        }

        void Say(string what, bool loud = false) { says = what; big = loud; saysFor = loud ? 1.6f : 1.9f; }

        // ---------------------------------------------------------------- choosing

        /// <summary>How much of the screen the list takes up.</summary>
        public static float Broad(float w) => Mathf.Min(920f, w * 0.56f);

        static Rect Spot(int n, float w)
        {
            const float left = 40f, gap = 10f, high = 158f;
            float wide = Broad(w) - 90f;
            if (n == Done) return new Rect(left, 902f, Mathf.Min(330f, wide), 70f);
            int row = n < 3 ? 0 : n < 6 ? 1 : n < 10 ? 2 : 3, column = n < 6 ? n % 3 : (n - 6) % 4, many = n < 6 ? 3 : 4;
            float one = (wide - gap * (many - 1)) / many;
            return new Rect(left + column * (one + gap), new[] { 144f, 346f, 548f, 716f }[row], one, high);
        }

        static bool Has(in Kit k, int n) => n < 3 ? k.Main == n : n < 6 ? k.Side == n - 3 : k.A == n - 6 || k.B == n - 6;

        /// <summary>Once every picture while kits are chosen. Returns 1 if they picked something, 2 if they are ready or not any more.</summary>
        public int Choose(Hands hands, StandingView view)
        {
            int press = -1, way = (Controls.LocalPressed(Controls.Right) ? 1 : 0) - (Controls.LocalPressed(Controls.Left) ? 1 : 0), down = (Controls.LocalPressed(Controls.Down) ? 1 : 0) - (Controls.LocalPressed(Controls.Up) ? 1 : 0);
            if (way != 0 || down != 0) Walk(way, down);
            if (Controls.LocalPressed(Controls.Action)) press = focus;
            if (!Controls.OnPad && Controls.LocalPointer(out var at, clicks))
            {
                Vector2 On(Vector2 v) => new Vector2(UI.W * 0.5f + v.x * UI.H, UI.H * 0.5f - v.y * UI.H);
                var now = On(at);
                if ((now - mouse).sqrMagnitude > 1f) for (int n = 0; n <= Done; n++) if (Spot(n, UI.W).Contains(now)) focus = n;
                mouse = now;
                foreach (var c in clicks) if (c.Down) for (int n = 0; n <= Done; n++) if (Spot(n, UI.W).Contains(On(c.Pos))) press = focus = n;
            }
            if (press < 0) return 0;
            if (press == Done) { hands.Ready = !hands.Ready; return 2; }
            view.Shows = press;
            var k = hands.Kit;
            if (press < 3) k.Main = press; else if (press < 6) k.Side = press - 3; else k = k.With(press - 6);
            hands.Kit = k; hands.Ready = false;
            return 1;
        }

        void Walk(int way, int down)
        {
            int r = System.Array.FindIndex(rows, x => System.Array.IndexOf(x, focus) >= 0), c = System.Array.IndexOf(rows[r], focus);
            if (down != 0)
            {
                int to = Mathf.Clamp(r + down, 0, rows.Length - 1);
                if (to == r) return;
                if (rows[to].Length > 1 && rows[r].Length > 1) c = Mathf.RoundToInt((c + 0.5f) * (to < 2 ? 3f : 4f) / (r < 2 ? 3f : 4f) - 0.5f);
                r = to; c = Mathf.Clamp(c, 0, rows[r].Length - 1);
            }
            else c = Mathf.Clamp(c + way, 0, rows[r].Length - 1);
            focus = rows[r][c];
        }

        string[] Lines(string text, float wide, int size)
        {
            string key = text + (int)wide;
            if (broken.TryGetValue(key, out var all)) return all;
            var lines = new List<string>();
            string now = "";
            foreach (string word in text.Split(' '))
            {
                string more = now == "" ? word : now + " " + word;
                if (now != "" && StandingType.Wide(more, size) > wide) { lines.Add(now); now = word; } else now = more;
            }
            lines.Add(now);
            return broken[key] = lines.ToArray();
        }

        void DrawList(Duel g, Hands hands, int me, float w)
        {
            float wide = Broad(w);
            UI.Fill(new Rect(0f, 0f, wide - 60f, 1080f), new Color(0.07f, 0.055f, 0.04f, 0.95f));
            for (int i = 0; i < 12; i++) UI.Fill(new Rect(wide - 60f + i * 5f, 0f, 5f, 1080f), new Color(0.07f, 0.055f, 0.04f, 0.95f * (1f - (i + 0.5f) / 12f)));
            StandingType.Write(new Rect(40f, 26f, wide, 74f), "Choose your kit", 62, ink, TextAnchor.MiddleLeft, true);
            foreach (var (y, what) in new[] { (108f, "Main gun"), (310f, "Sidearm"), (512f, "Two gadgets") }) StandingType.Write(new Rect(40f, y, wide, 34f), what, 27, ink, TextAnchor.MiddleLeft);
            for (int n = 0; n < Done; n++)
            {
                var r = Spot(n, w);
                bool on = Has(hands.Kit, n), here = focus == n;
                UI.Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), here ? khaki : on ? red : line);
                UI.Fill(r, on ? new Color(0.25f, 0.142f, 0.094f) : new Color(0.115f, 0.096f, 0.077f));
                UI.Glow(new Rect(r.x + 4f, r.y + 6f, r.width - 8f, 84f), on ? new Color(1f, 0.7f, 0.42f, 0.3f) : new Color(0.85f, 0.79f, 0.68f, here ? 0.22f : 0.13f)); // light behind it, so that dark guns stand out
                if (on) UI.Fill(new Rect(r.x, r.y, r.width, 5f), red);
                string name = n < 6 ? Gun(n).Name : Rules.Gadgets[n - 6].Name, say = n < 6 ? Gun(n).Say : Rules.Gadgets[n - 6].Say;
                var lines = Lines(say, r.width - 18f, 19);
                float up = lines.Length > 2 ? 19f : 0f, tall = 80f - up, high = Mathf.Min(tall, (r.width - 16f) / 2.2f); // on a narrow screen
                Icon(new Rect(r.center.x - high * 1.1f, r.y + 8f + (tall - high) / 2f, high * 2.2f, high), n, on || here ? 1f : 0.72f);
                int size = 25;
                while (size > 17 && StandingType.Wide(name, size) > r.width - 18f) size--;
                StandingType.Write(new Rect(r.x + 10f, r.y + 86f - up, r.width - 20f, 28f), name, size, ink, TextAnchor.MiddleLeft, false, 0f);
                for (int i = 0; i < lines.Length && i < 3; i++) StandingType.Write(new Rect(r.x + 10f, r.y + 113f - up + i * 20f, r.width - 20f, 20f), lines[i], 19, on ? new Color(0.85f, 0.78f, 0.68f) : dim, TextAnchor.MiddleLeft, false, 0f);
            }

            var go = Spot(Done, w);
            bool ready = hands.Ready;
            UI.Fill(new Rect(go.x - 3f, go.y - 3f, go.width + 6f, go.height + 6f), focus == Done ? khaki : line);
            UI.Fill(go, ready ? new Color(0.27f, 0.29f, 0.16f) : focus == Done ? red : rust);
            StandingType.Write(go, ready ? "Ready" : "I'm ready", 34, ink);
            string rival = g.Ready[1 - me] ? "Your rival is ready" : "Your rival is still choosing";
            StandingType.Write(new Rect(go.xMax + 26f, go.y, wide, go.height), rival, 26, g.Ready[1 - me] ? khaki : dim, TextAnchor.MiddleLeft);
            StandingType.Write(new Rect(40f, 990f, wide, 34f), $"{Controls.Say("[W] [A] [S] [D]", "[Left stick]")} choose   {Controls.Say("[Space]", "[A]")} pick".Replace("[", "").Replace("]", "") + (Controls.OnPad ? "" : "   or click"), 22, dim, TextAnchor.MiddleLeft);

            int left = Mathf.Max(0, Mathf.CeilToInt(g.Left));
            float x = w - 260f;
            StandingType.Write(new Rect(x, 30f, 220f, 80f), left.ToString(), 72, left <= 5 ? alarm : ink, TextAnchor.MiddleCenter, true);
            StandingType.Write(new Rect(x, 104f, 220f, 34f), "seconds left", 25, dim);
        }

        static Gun Gun(int n) => Rules.Guns[n];

        void Icon(Rect r, int n, float alpha)
        {
            if (icons[n] == null) icons[n] = Resources.Load<Texture2D>("LastTwoStanding/Icons/" + pictures[n]);
            if (icons[n] != null) UI.Image(r, icons[n], alpha);
        }

        // ---------------------------------------------------------------- what happens

        public void Happen(Duel g, in Standing.Sim.Event e, StandingView view)
        {
            int me = view.Me;
            bool mine = e.Who == me, watching = NetSession.Watching;
            switch (e.Kind)
            {
                case Ev.Count: Reset(); Say("Get ready", true); break;
                case Ev.Go: Say("Fight", true); break;
                case Ev.Flare: Say("Flare up. You both see each other now"); break;
                case Ev.Last: Say("Level. The next hit wins"); break;
                case Ev.End: Say(e.N == 2 ? "Both down" : watching ? StandingLook.Names[e.N] + " is the last one standing" : e.N == me ? "You're the last one standing" : "You're down", true); saysFor = 9f; break;
                case Ev.Shot:
                    if (!mine && !(view.Camera.WorldToViewportPoint(e.At) is var v && v.z > 0f && Mathf.Abs(v.x - 0.5f) < 0.5f && Mathf.Abs(v.y - 0.5f) < 0.5f)) { Duel.Shot(e.N, out var gun, out _, out _, out _); if (Rules.Guns[(int)gun].Loud > 0f) Hurts(e.At, true); }
                    break;
                case Ev.Hurt:
                    if (mine) { pain = 1f; Hurts(e.At, false); }
                    else { hit = 0.28f; hitKind = (e.N & 4) != 0 ? 1f : 0f; }
                    break;
                case Ev.Down: if (!mine) { hit = 0.45f; hitKind = 2f; } break;
                case Ev.Pick: if (mine) Say("Bolt back"); break;
                case Ev.NoHook: if (mine) Say(e.N == 1 ? "Too far for the hook" : "Nothing to hook there"); break;
                case Ev.Pop: if (e.N == 0) Say(mine ? "Decoy shot. They're marked" : "That was a decoy. You're marked"); break;
                case Ev.Broke: if (mine) Say("Shield broken"); break;
                case Ev.Dry: if (mine) Say("Out of ammo. Use your fists"); break;
                case Ev.Healthy: if (mine) Say("You're not hurt"); break;
                case Ev.Healed: if (mine) Say("Patched up"); break;
                case Ev.Stopped: if (mine) Say(e.N == 1 ? "Hit. Start the medkit again" : "Medkit put away"); break;
            }
        }

        void Hurts(Vector3 from, bool heard) { if (aches.Count > 7) aches.RemoveAt(0); aches.Add(new Ache { From = from, Heard = heard, Left = heard ? 0.65f : 1.1f }); }

        public void Update(Duel g, StandingView view, float dt)
        {
            clock += dt;
            saysFor -= dt; hit -= dt; pain = Mathf.Max(0f, pain - dt * 1.7f);
            for (int i = aches.Count - 1; i >= 0; i--) { var a = aches[i]; a.Left -= dt; if (a.Left > 0f) aches[i] = a; else aches.RemoveAt(i); }
            var p = g.P[view.Me];
            lost = lost < p.Hp ? p.Hp : Mathf.MoveTowards(lost, p.Hp, pain > 0.55f ? 0f : dt * 55f);
            float to = p.Dead ? 0f : p.Pinned;
            pinned = Mathf.Lerp(pinned, to, Mathf.Min(1f, dt * (to > pinned ? 22f : 7f)));
            float px = p.Slot == 2 ? 9f : Mathf.Max(4f, Mathf.Tan(Duel.Spread(p)) / Mathf.Tan(view.Camera.fieldOfView * Mathf.Deg2Rad / 2f) * 540f);
            gap = Mathf.Lerp(gap, px, Mathf.Min(1f, dt * 18f));
        }

        // ---------------------------------------------------------------- the fight

        /// <param name="hands">Of whoever sits here, or null for somebody who only watches.</param>
        public void Draw(Duel g, StandingView view, Hands hands, bool open)
        {
            float w = UI.W;
            const float h = 1080f;
            var all = new Rect(0f, 0f, w, h);
            UI.Vignette(all, new Color(0.05f, 0.03f, 0.02f, 0.55f));
            int me = view.Me;
            if (g.Phase == Phase.Kit)
            {
                if (hands != null) DrawList(g, hands, me, w);
                else if (open) StandingType.Write(new Rect(0f, 860f, w, 90f), "They choose their kits", 58, ink, TextAnchor.MiddleCenter, true);
                return;
            }

            var p = g.P[me]; var foe = g.P[1 - me];
            var middle = new Vector2(w / 2f, h / 2f);
            if (pinned > 0.03f) { UI.Vignette(all, new Color(0.03f, 0.02f, 0.015f, Mathf.Min(1f, pinned * 1.25f))); UI.Vignette(all, new Color(0.03f, 0.02f, 0.015f, Mathf.Clamp01(pinned * 1.6f - 0.5f))); }
            float ache = Mathf.Max(pain * 0.75f, p.Dead ? 0.45f : p.Hp < 35f ? 0.3f + 0.1f * Mathf.Sin(clock * 6f) : 0f);
            if (ache > 0f) { UI.Vignette(all, new Color(0.32f, 0.02f, 0.01f, ache * 0.75f)); UI.Spatter(all, new Color(0.34f, 0.02f, 0.01f, Mathf.Min(0.85f, ache))); }
            if (view.Scoped) Scope(all);
            bool fights = !p.Dead && g.Phase != Phase.Over;
            if (fights && hands != null) Cross(g, p, view, middle, w);
            foreach (var a in aches)
            {
                var d = a.From - p.At;
                float turn = Mathf.DeltaAngle(view.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                if (!a.Heard) UI.HurtArc(middle, turn, a.Left);
                else for (int k = -5; k <= 5; k++) { float t = (turn + k * 2.6f) * Mathf.Deg2Rad; UI.Circle(middle + new Vector2(Mathf.Sin(t), -Mathf.Cos(t)) * 176f, 3.4f - Mathf.Abs(k) * 0.4f, UI.Alpha(ink, Mathf.Min(0.7f, a.Left))); }
            }
            UI.HitMarker(middle, hit, hitKind);
            if (foe.Mark > 0f && !foe.Dead && !p.Dead) Marked(view, foe, (foe.At - p.At).magnitude, w, h);
            if (p.Blind > 0f) UI.Fill(all, new Color(1f, 0.98f, 0.94f, Mathf.Clamp01(p.Blind / 0.8f)));

            Top(g, w);
            if (saysFor > 0f && says != "")
            {
                float a = Mathf.Clamp01(saysFor / 0.25f);
                if (big)
                {
                    Band(w, 196f, 128f, a * 0.72f, StandingType.Wide(says, 88, true) / 2f + 60f);
                    StandingType.Write(new Rect(0f, 200f, w, 120f), says, 88, UI.Alpha(ink, a), TextAnchor.MiddleCenter, true);
                }
                else
                {
                    Band(w, 250f, 46f, a * 0.6f, StandingType.Wide(says, 33) / 2f + 30f);
                    StandingType.Write(new Rect(0f, 250f, w, 44f), says, 33, UI.Alpha(ink, a));
                }
            }
            if (g.Phase == Phase.Count) StandingType.Write(new Rect(0f, 330f, w, 140f), Mathf.Max(1, Mathf.CeilToInt(g.Left)).ToString(), 120, ink, TextAnchor.MiddleCenter, true);
            if (hands == null) StandingType.Write(new Rect(0f, h - 66f, w, 40f), "Watching " + StandingLook.Names[me], 28, ink);
            Health(p, h, lost);
            Pockets(p, w, h);
        }

        static void Top(Duel g, float w)
        {
            float flare = Rules.Flare - g.Time, left = Rules.Seconds - g.Time;
            bool up = flare <= 0f;
            string what = up ? g.Last ? "Next hit wins" : "Most health wins in" : "Flare in";
            var r = new Rect(w / 2f - 120f, 74f, 240f, 78f);
            Band(w, r.y - 6f, 84f, 0.24f, 90f);
            StandingType.Write(new Rect(r.x, r.y, r.width, 26f), what, 25, UI.Alpha(ink, 0.85f));
            float share = g.Last ? 1f : Mathf.Clamp01(up ? left / (Rules.Seconds - Rules.Flare) : flare / Rules.Flare); // what is left, from the middle out
            UI.Fill(new Rect(w / 2f - 90f, r.y + 75f, 180f, 3f), UI.Alpha(ink, 0.22f));
            UI.Fill(new Rect(w / 2f - 90f * share, r.y + 75f, 180f * share, 3f), up ? red : khaki);
            if (!g.Last) StandingType.Write(new Rect(r.x, r.y + 24f, r.width, 46f), Mathf.CeilToInt(Mathf.Max(0f, up ? left : flare)).ToString(), 42, up && left < 10f ? alarm : ink, TextAnchor.MiddleCenter, true);
        }

        void Cross(Duel g, Soldier p, StandingView view, Vector2 at, float w)
        {
            if (!view.Scoped)
            {
                var c = UI.Alpha(ink, p.Act != Act.None && p.Act < Act.Slide ? 0.35f : 1f);
                var edge = new Color(0f, 0f, 0f, 0.45f * c.a);
                void Bar(float x, float y, float wide, float high) { UI.Fill(new Rect(x - 1f, y - 1f, wide + 2f, high + 2f), edge); UI.Fill(new Rect(x, y, wide, high), c); }
                if (p.Gun.Pellets > 1) for (int i = 0; i < 40; i++) { float a = i * Mathf.PI / 20f; UI.Circle(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * gap, 1.6f, c); }
                else
                {
                    Bar(at.x - 1.25f, at.y - gap - 11f, 2.5f, 11f); Bar(at.x - 1.25f, at.y + gap, 2.5f, 11f);
                    Bar(at.x - gap - 11f, at.y - 1.25f, 11f, 2.5f); Bar(at.x + gap, at.y - 1.25f, 11f, 2.5f);
                }
                Bar(at.x - 1.25f, at.y - 1.25f, 2.5f, 2.5f);
                if (p.Slot < 2 && p.Free && g.Phase == Phase.Live) // something is in front of the barrel that isn't in front of the camera
                {
                    Vector3 to = g.Aimed(p), d = to - p.Eye;
                    float far = d.magnitude, free = Street.Ray(p.Eye, d / Mathf.Max(0.01f, far), far);
                    if (free < far - 0.5f)
                    {
                        var v = view.Camera.WorldToViewportPoint(p.Eye + d / far * free);
                        if (v.z > 0f) for (int i = -4; i <= 4; i++) { UI.Circle(new Vector2(v.x * w + i * 2f, (1f - v.y) * 1080f + i * 2f), 2.2f, red); UI.Circle(new Vector2(v.x * w + i * 2f, (1f - v.y) * 1080f - i * 2f), 2.2f, red); }
                    }
                }
            }
            if (p.Healing == 0) return;
            float t = Mathf.Clamp01(p.HealFor / Rules.HealFor);
            var r = new Rect(at.x - 170f, at.y + 150f, 340f, 16f);
            StandingType.Write(new Rect(r.x, r.y - 42f, r.width, 36f), "Bandaging", 29, ink);
            UI.Fill(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), slab);
            UI.Fill(new Rect(r.x, r.y, r.width * t, r.height), khaki);
        }

        static void Marked(StandingView view, Soldier foe, float far, float w, float h)
        {
            var v = view.Camera.WorldToViewportPoint(foe.At + Vector3.up * 2.15f);
            float x = v.x * 2f - 1f, y = v.y * 2f - 1f;
            if (v.z < 0f) { x = -x; y = -0.9f; }
            float k = Mathf.Max(Mathf.Abs(x) / 0.9f, Mathf.Abs(y) / 0.8f, 1f);
            var at = new Vector2((x / k + 1f) / 2f * w, (1f - y / k) / 2f * h);
            for (int i = -8; i <= 8; i++) UI.Fill(new Rect(at.x - (8 - Mathf.Abs(i)), at.y + i, (8 - Mathf.Abs(i)) * 2f + 1f, 1f), red);
            StandingType.Write(new Rect(at.x - 60f, at.y + 12f, 120f, 30f), Mathf.RoundToInt(far) + " m", 25, new Color(1f, 0.69f, 0.6f));
        }

        /// <summary>Dark behind what is written in the middle, fading out all round. half: from the middle to the end of the writing.</summary>
        static void Band(float w, float y, float high, float dark, float half)
        {
            var c = new Color(0.04f, 0.03f, 0.022f, dark);
            for (int i = 0; i < 2; i++) UI.Glow(new Rect(w / 2f - half * 1.7f, y - high * 0.45f, half * 3.4f, high * 1.9f), c);
        }

        /// <summary>The tube of the scope, with marks along its hairs.</summary>
        static void Scope(Rect all)
        {
            UI.Scope(all);
            var c = new Color(0.02f, 0.016f, 0.012f, 0.9f);
            var at = all.center;
            for (int i = 1; i <= 6; i++)
                foreach (int side in new[] { -1, 1 })
                {
                    float far = i * 58f * side, l = i % 2 == 0 ? 11f : 6f;
                    UI.Fill(new Rect(at.x + far - 1f, at.y - l, 2f, l * 2f), c);
                    if (side > 0) UI.Fill(new Rect(at.x - l, at.y + far - 1f, l * 2f, 2f), c);
                }
            UI.Circle(at, 3.2f, red);
        }

        /// <summary>At the bottom left: how much, in ten pieces. What was just lost glows a moment longer.</summary>
        static void Health(Soldier p, float h, float lost)
        {
            bool low = p.Hp < 35f;
            const int pieces = 10;
            const float wide = 340f, gap = 4f, one = (wide - gap * (pieces - 1)) / pieces, high = 16f;
            string hp = Mathf.CeilToInt(p.Hp).ToString();
            StandingType.Write(new Rect(48f, h - 148f, wide, 74f), hp, 70, low ? alarm : ink, TextAnchor.MiddleLeft, true);
            if (p.Hp < Rules.Hp && !p.Dead) StandingType.Write(new Rect(48f, h - 122f, wide, 40f), $"Speed {Mathf.RoundToInt(p.Fit * 100f)}%", 28, low ? alarm : dim, TextAnchor.MiddleRight);
            UI.Fill(new Rect(44f, h - 73f, wide + 8f, high + 8f), new Color(0.04f, 0.03f, 0.022f, 0.6f));
            for (int i = 0; i < pieces; i++)
            {
                var r = new Rect(48f + i * (one + gap), h - 69f, one, high);
                float full = Mathf.Clamp01(p.Hp / Rules.Hp * pieces - i), was = Mathf.Clamp01(lost / Rules.Hp * pieces - i);
                UI.Fill(r, UI.Alpha(ink, 0.13f));
                if (was > full) UI.Fill(new Rect(r.x, r.y, r.width * was, r.height), khaki);
                if (full > 0f) UI.Fill(new Rect(r.x, r.y, r.width * full, r.height), low ? red : ink);
            }
        }

        /// <summary>At the bottom right: ammunition, and everything they carry with its key.</summary>
        void Pockets(Soldier p, float w, float h)
        {
            const float wide = 124f, high = 74f, gap = 9f;
            float x = w - 48f - wide * 5f - gap * 4f - 14f, y = h - 132f;
            if (p.Slot > 1) StandingType.Write(new Rect(w - 348f, y - 54f, 300f, 40f), "Fists", 34, ink, TextAnchor.MiddleRight);
            if (p.Slot < 2)
            {
                var gun = p.Gun;
                bool few = p.Mag[p.Slot] <= gun.Mag * 0.25f;
                var r = new Rect(w - 48f - 300f, y - 92f, 300f, 78f);
                string spare = p.Spare[p.Slot].ToString();
                float past = StandingType.Wide(spare, 36);
                StandingType.Write(new Rect(r.x, r.y + 10f, r.width, r.height), spare, 36, dim, TextAnchor.MiddleRight);
                StandingType.Write(new Rect(r.x, r.y, r.width - past - 14f, r.height), p.Mag[p.Slot].ToString(), 78, few ? alarm : ink, TextAnchor.MiddleRight, true);
                int most = Mathf.Max(1, gun.Mag);
                float pip = Mathf.Min(15f, 240f / most), left = r.xMax - pip * most;
                if (p.Load <= 0f) for (int i = 0; i < most; i++) UI.Fill(new Rect(left + i * pip + 2f, r.yMax - 1f, pip - 2f, 9f), most - i <= p.Mag[p.Slot] ? few ? alarm : ink : UI.Alpha(ink, 0.16f)); // one for each round
                StandingType.Write(new Rect(r.x - 320f, r.y + 24f, 320f + r.width - past - 34f - StandingType.Wide(p.Mag[p.Slot].ToString(), 78, true), 40f), p.Load > 0f ? "Reloading" : gun.Name, 27, p.Load > 0f ? khaki : dim, TextAnchor.MiddleRight);
                if (p.Load > 0f) { UI.Fill(new Rect(r.xMax - 200f, r.yMax, 200f, 6f), slab); UI.Fill(new Rect(r.xMax - 200f, r.yMax, 200f * (1f - p.Load / gun.Reload), 6f), khaki); }
            }
            string[] keys = { Controls.Say("1", ""), Controls.Say("2", "Y"), Controls.Say("3", ""), Controls.Say("Q", "LB"), Controls.Say("E", "RB") };
            for (int i = 0; i < 5; i++)
            {
                var r = new Rect(x + i * (wide + gap) + (i > 2 ? 14f : 0f), y, wide, high);
                bool on, there;
                string count;
                int icon;
                if (i < 3)
                {
                    on = p.Slot == i; there = p.Loaded(i) && !(i == 0 && p.Shield);
                    count = i < 2 ? (p.Mag[i] + p.Spare[i]).ToString() : "";
                    icon = i < 2 ? (int)p.InSlot(i) : -1;
                }
                else
                {
                    var q = p.Pouch[i - 3];
                    on = p.Holding == i - 2 || p.Healing == i - 2 || p.Shield && q.Id == GadgetId.Shield; there = q.Left > 0;
                    count = q.Id == GadgetId.Shield ? Mathf.CeilToInt(q.Hp / Rules.ShieldHp * 100f) + "%" : q.Left.ToString();
                    icon = 6 + q.Kind;
                }
                UI.Fill(r, on ? new Color(0.27f, 0.155f, 0.1f, 0.94f) : new Color(0.07f, 0.058f, 0.045f, 0.68f));
                if (on) { UI.Fill(new Rect(r.x, r.y - 4f, r.width, 4f), khaki); UI.Glow(new Rect(r.x, r.y, r.width, r.height), new Color(1f, 0.72f, 0.42f, 0.2f)); }
                else if (there) UI.Glow(new Rect(r.x + 6f, r.y, r.width - 12f, r.height), new Color(0.85f, 0.8f, 0.7f, 0.1f)); // so that dark guns stand out
                float seen = there ? on ? 1f : 0.8f : 0.25f;
                if (icon >= 0) Icon(new Rect(r.x + 4f, r.y + 8f, r.width - 28f, (r.width - 28f) / 2.2f), icon, seen);
                else StandingType.Write(r, "Fists", 27, UI.Alpha(ink, seen), TextAnchor.MiddleCenter, false, 0f);
                if (count != "") StandingType.Write(new Rect(r.x, r.y + 46f, r.width - 7f, 26f), count, 24, there ? ink : alarm, TextAnchor.MiddleRight, false, 0f);
                if (keys[i] == "") continue; // one button for all three
                float key = Mathf.Max(34f, StandingType.Wide(keys[i], 23) + 14f);
                var k = new Rect(r.center.x - key / 2f, r.yMax + 9f, key, 31f);
                UI.Fill(k, on ? khaki : UI.Alpha(ink, there ? 0.86f : 0.35f));
                StandingType.Write(k, keys[i], 23, dark, TextAnchor.MiddleCenter, false, 0f);
            }
        }
    }
}
