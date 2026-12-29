using Lair.Sim;
using UnityEngine;

namespace Lair
{
    /// <summary>
    /// What each of the two sees over their own picture: subtitles, the charge of the laser, warnings and a lot of big words.
    /// Drawn from the state alone, so it's the same on both machines.
    /// </summary>
    public sealed class LairHud
    {
        static readonly Color Ray = new Color(1f, 0.24f, 0.36f), Good = new Color(0.45f, 0.95f, 0.55f), Amber = new Color(1f, 0.74f, 0.25f), Cctv = new Color(0.62f, 1f, 0.72f), Dim = new Color(0f, 0f, 0f, 0.55f);
        static readonly string[] TrapNames = { "HENCHMEN", "SHARKS", "LASER", "TRAPDOOR", "PRESS" };
        static readonly string[] Caught = { "OOF!", "CHOMP!", "HOT HOT HOT!", "WRONG FLOOR!", "SQUASHED!" };

        sealed class Own { public string Big = ""; public Color Color; public float Left, Full = 1f; }

        readonly LairView view;
        readonly Own[] own = { new Own(), new Own() };
        int quip = -1, lost;
        float lastTime;

        public LairHud(LairView view) => this.view = view;

        void News(int who, string what, Color c, float seconds = 1f) { var o = own[who]; o.Big = what; o.Color = c; o.Left = o.Full = seconds; }

        public void React(LairState s, Moment m)
        {
            int hero = s.HeroIs, villain = 1 - hero;
            switch (m.Kind)
            {
                case Happening.Caught:
                    News(hero, Caught[Mathf.Clamp(m.What, 0, 4)], Ray, 1.1f);
                    News(villain, "GOTCHA!", Good, 1.1f);
                    break;
                case Happening.Knock: News(hero, "POW!", Amber, 0.6f); break;
                case Happening.Tube: if (m.Floor + 1 < Plan.Floors) News(hero, Plan.Names[m.Floor + 1].ToUpper(), Color.white, 2f); break;
                case Happening.Quip: quip = m.What; lost = (lost + 1 + m.What) % Speech.Lost.Length; break;
            }
        }

        static bool Arrows(int p) => p == 1 && !Controls.SoloMachine;
        static string Key(int p) => Controls.OnPad(p) ? "A" : Controls.Say(Arrows(p) ? "ENTER" : "SPACE");

        public void Draw(LairState s)
        {
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
                lastTime = now;
                foreach (var o in own) o.Left -= dt;
            }
            int shown = 0;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                shown++;
                var v = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                var eye = view.Eye(p);
                if (eye.Spying) Monitor(s, v);
                if (eye.Film) Letterbox(v);
                if (s.Outcome != 0) { Ending(s, v); continue; }
                if (s.Time <= 0f) { Credits(s, v); continue; }
                if (p == s.HeroIs) Hero(s, v, p); else Villain(s, v, p);
                Big(v, own[p], p == s.HeroIs ? 236f : 210f);
            }
            if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3f, 0f, 6f, UI.H), new Color(0.02f, 0.02f, 0.03f, 1f));
        }

        static void Big(Rect v, Own o, float y)
        {
            if (o.Left <= 0f) return;
            float t = 1f - o.Left / o.Full, pop = t < 0.12f ? 1.4f - 0.4f * t / 0.12f : 1f;
            UI.Title(new Rect(v.x, y - 16f * t, v.width, 100f), o.Big, Mathf.RoundToInt(58f * pop), UI.Alpha(o.Color, Mathf.Clamp01(o.Left / o.Full * 3f)));
        }

        // ---------------------------------------------------------------- the film

        const float Bar = 104f;

        static void Letterbox(Rect v)
        {
            UI.Fill(new Rect(v.x, 0f, v.width, Bar), Color.black);
            UI.Fill(new Rect(v.x, UI.H - Bar, v.width, Bar), Color.black);
        }

        /// <summary>Under the first look at the mountain, while the countdown runs.</summary>
        static void Credits(LairState s, Rect v)
        {
            string Who(int p) => UI.Colored(Make.PlayerName(p).ToUpper(), Make.PlayerColors[p]);
            float y = UI.H - Bar - 168f;
            UI.Text(new Rect(v.x, y, v.width, 40f), $"{Who(s.HeroIs)}  as  THE HERO", 30, Color.white, TextAnchor.MiddleCenter, true, 2);
            UI.Text(new Rect(v.x, y + 44f, v.width, 40f), $"{Who(1 - s.HeroIs)}  as  THE VILLAIN", 30, Color.white, TextAnchor.MiddleCenter, true, 2);
            UI.Text(new Rect(v.x, y + 92f, v.width, 34f), "and Fluffy as herself", 22, UI.Muted, TextAnchor.MiddleCenter, false, 2);
        }

        /// <summary>What he has said so far of the sentence he is in, broken over lines.</summary>
        static string Said(LairState s)
        {
            var line = s.Line;
            int n = Mathf.Clamp(Mathf.CeilToInt(line.Text.Length * Mathf.Clamp01(s.Villain.Into / (line.Long * 0.9f))), 0, line.Text.Length);
            // The rest is there but can't be seen, so that no word jumps to the next line halfway.
            return line.Text.Substring(0, n) + (n < line.Text.Length ? "<color=#00000000>" + line.Text.Substring(n) + "</color>" : "");
        }

        static void Subtitle(Rect v, string text, float bottom, int size, Color c)
        {
            float wide = Mathf.Min(v.width - 60f, 1180f), high = UI.TextHeight(UI.StripTags(text), wide, size, true);
            var r = new Rect(v.center.x - wide / 2f, bottom - high, wide, high);
            // An outline of its own: UI.Text's would show what he hasn't said yet.
            for (int i = 0; i < 8; i++) UI.Text(new Rect(r.x + Mathf.Cos(i * Mathf.PI / 4f) * 3f, r.y + Mathf.Sin(i * Mathf.PI / 4f) * 3f, wide, high), text, size, new Color(0f, 0f, 0f, 0.7f), TextAnchor.MiddleCenter, true, 0);
            UI.Text(r, text, size, c, TextAnchor.MiddleCenter, true, 0);
        }

        /// <summary>How far the laser is charged, a piece to a sentence.</summary>
        static void Charge(LairState s, Rect r)
        {
            float full = s.Charge, all = 0f, done = 0f;
            bool on = s.Villain.Talking;
            var words = Speech.All[s.Villain.Speech];
            foreach (var w in words) all += w.Long;
            UI.Panel(new Rect(r.x - 5f, r.y - 5f, r.width + 10f, r.height + 10f), new Color(0f, 0f, 0f, 0.6f));
            UI.Fill(r, new Color(0.2f, 0.09f, 0.13f, 0.9f));
            var c = Color.Lerp(Ray, Color.white, on ? 0.35f * UI.Pulse(16f) : 0f);
            UI.Fill(new Rect(r.x, r.y, r.width * full, r.height), on ? c : UI.Alpha(Ray, 0.75f));
            for (int i = 0; i < words.Length - 1; i++) { done += words[i].Long; UI.Fill(new Rect(r.x + r.width * done / all - 1f, r.y, 2f, r.height), new Color(0f, 0f, 0f, 0.55f)); }
            if (on) UI.Glow(new Vector2(r.x + r.width * full, r.center.y), 34f, UI.Alpha(Ray, 0.8f));
            UI.Text(r, $"DOOM RAY  {Mathf.FloorToInt(full * 100f)}%", 18, Color.white, TextAnchor.MiddleCenter, true, 2);
        }

        static void Cap(Rect r, string key, Color c, bool down = false)
        {
            UI.Panel(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), new Color(0f, 0f, 0f, 0.55f));
            UI.Panel(r, down ? c : Color.white);
            UI.Text(r, key, UI.Fits(key, r.width - 8f, Mathf.RoundToInt(r.height * 0.48f)), UI.Ink, TextAnchor.MiddleCenter, true, 0);
        }

        /// <summary>A key with an arrow on it, or the letter that does the same.</summary>
        static void Way(Rect r, int p, int x, int y, Color c)
        {
            string key = Controls.OnPad(p) ? null : Arrows(p) ? Controls.Moved(x < 0 ? "Left" : x > 0 ? "Right" : y > 0 ? "Up" : "Down") : Controls.Say(x < 0 ? "A" : x > 0 ? "D" : y > 0 ? "W" : "S");
            if (key != null) { Cap(r, key, c); return; }
            Cap(r, "", c);
            float n = r.height * 0.24f;
            for (int i = 0; i <= 8; i++)
            {
                // Drawn: not every font has one.
                float k = i / 8f, half = n * k;
                var at = r.center + new Vector2(x, -y) * (n * (0.7f - 1.4f * k));
                UI.Fill(x != 0 ? new Rect(at.x - 1.2f, at.y - half, 2.4f, half * 2f) : new Rect(at.x - half, at.y - 1.2f, half * 2f, 2.4f), UI.Ink);
            }
        }

        // ---------------------------------------------------------------- the hero's

        Vector2 On(Rect v, int p, Vector3 at)
        {
            var q = view.Camera(p).WorldToViewportPoint(at);
            return new Vector2(v.x + q.x * v.width, (1f - q.y) * v.height);
        }

        void Hero(LairState s, Rect v, int p)
        {
            var h = s.Hero;
            bool narrow = v.width < 1100f, cool = h.Doing == Doing.Cool;
            float wide = Mathf.Min(520f, v.width - 220f);
            Charge(s, new Rect(v.center.x - wide / 2f, 158f, wide, 26f));
            Tower(s, new Vector2(v.x + 30f, 330f));

            // The speakers are all over the building.
            if (s.Villain.Lost > 0f) Subtitle(v, Speech.Lost[lost], UI.H - 54f, narrow ? 27 : 31, UI.Accent);
            else if (s.Villain.Talk > Rules.Lead) Subtitle(v, Said(s), UI.H - 54f, narrow ? 27 : 31, Color.white);

            if (h.Doing == Doing.Hot) UI.Vignette(v, new Color(1f, 0.35f, 0.05f, 0.45f + 0.2f * UI.Pulse(20f)));
            if (!h.Busy) Beam(s, v, p);

            var head = On(v, p, view.Where.HeroHead + Vector3.up * 0.25f);
            if (cool && h.Since > 0.32f) Bubble(v, new Vector2(head.x + h.Facing * 40f, head.y + 30f), narrow);
            else if (h.Chance > 0f && !h.Busy)
            {
                // A ring that closes, and the button in it.
                float k = Mathf.Clamp01(h.Chance / Rules.Chance), beat = 5f * UI.Pulse(13f);
                string key = Key(p);
                float w = key.Length > 1 ? 104f : 58f;
                var at = new Vector2(Mathf.Clamp(head.x, v.x + 210f, v.xMax - 210f), Mathf.Clamp(head.y - 84f, 300f, UI.H - 260f));
                UI.Glow(at, 150f, UI.Alpha(UI.Accent, 0.28f));
                Cap(new Rect(at.x - w / 2f - beat, at.y - 27f - beat, w + beat * 2f, 54f + beat * 2f), key, UI.Accent);
                UI.Bar(new Rect(at.x - 90f, at.y + 44f, 180f, 12f), k, UI.Accent);
                UI.Text(new Rect(at.x - 260f, at.y - 88f, 520f, 44f), "SAY SOMETHING COOL!", 30, UI.Accent, TextAnchor.MiddleCenter, true, 3);
            }
            if (h.Floor == 0 && s.Time < 4.5f) UI.Text(new Rect(v.x, 236f, v.width, 60f), "THE BIG RED BUTTON IS ON THE TOP FLOOR", narrow ? 28 : 36, UI.Alpha(Color.white, Mathf.Clamp01(4.5f - s.Time)), TextAnchor.MiddleCenter, true, 3);
        }

        /// <summary>The building, with a dot for whoever is in it.</summary>
        static void Tower(LairState s, Vector2 at)
        {
            const float wide = 92f, high = 40f;
            UI.Panel(new Rect(at.x - 10f, at.y - 10f, wide + 20f, high * Plan.Floors + 20f), Dim);
            for (int f = 0; f < Plan.Floors; f++)
            {
                var r = new Rect(at.x, at.y + (Plan.Floors - 1 - f) * high + 3f, wide, high - 6f);
                UI.Fill(r, f == s.Hero.Heading ? new Color(1f, 1f, 1f, 0.26f) : new Color(1f, 1f, 1f, 0.09f));
                if (f == Plan.Floors - 1) UI.Circle(new Vector2(at.x + wide * (Plan.Button + Plan.Tube) / (2f * Plan.Tube), r.yMax - 7f), 6f, Ray);
            }
            float x = Mathf.Clamp01((s.Hero.X + Plan.Tube) / (2f * Plan.Tube)), y = Mathf.Clamp(s.Height, 0f, Plan.Pitch * Plan.Floors);
            var dot = new Vector2(at.x + wide * x, at.y + high * (Plan.Floors - y / Plan.Pitch) - 12f);
            UI.Circle(dot, 9f, Color.black); UI.Circle(dot, 7f, Make.PlayerColors[s.HeroIs]);
        }

        /// <summary>There's a laser warming up nearby: under it or over it?</summary>
        static void Beam(LairState s, Rect v, int p)
        {
            for (int i = s.Hero.Floor * Plan.PerFloor, k = 0; k < Plan.PerFloor; i++, k++)
            {
                var t = s.Traps[i];
                if (Plan.Kind(i) != Trap.Laser || (t.Phase != Phase.Warn && t.Phase != Phase.Strike) || Mathf.Abs(s.Hero.X - Plan.At(i)) > Plan.Reach + 1.5f) continue;
                float y = t.High ? UI.H - 330f : UI.H - 330f + 8f;
                UI.Title(new Rect(v.x, y, v.width, 84f), t.High ? "SLIDE!" : "JUMP!", 62, Color.Lerp(Ray, Color.white, UI.Pulse(22f)));
                Way(new Rect(v.center.x + 172f, y + 14f, 56f, 56f), p, 0, t.High ? -1 : 1, Amber);
            }
        }

        void Bubble(Rect v, Vector2 at, bool narrow)
        {
            if (quip < 0) return;
            string text = Speech.Quips[Mathf.Clamp(quip / 3, 0, 4)][quip % 3];
            int size = narrow ? 30 : 38;
            float wide = Mathf.Min(UI.Measure(text, size, true) + 8f, v.width - 130f), high = UI.TextHeight(text, wide, size, true);
            var r = new Rect(Mathf.Clamp(at.x - wide / 2f, v.x + 34f, v.xMax - 34f - wide) - 24f, Mathf.Max(216f, at.y - high - 190f), wide + 48f, high + 36f);
            UI.Fang(new Rect(Mathf.Clamp(at.x - 20f, r.x + 26f, r.xMax - 66f), r.yMax - 4f, 40f, 34f), Color.white);
            UI.Panel(r, Color.white);
            UI.Text(new Rect(r.x + 20f, r.y + 16f, r.width - 40f, high + 4f), text, size, UI.Ink, TextAnchor.MiddleCenter, true, 0);
        }

        // ---------------------------------------------------------------- the villain's

        void Monitor(LairState s, Rect v)
        {
            // A cheap security camera: lines, a corner of dark, and a stripe that rolls through.
            for (float y = 0f; y < UI.H; y += 6f) UI.Fill(new Rect(v.x, y, v.width, 2f), new Color(0f, 0.05f, 0.02f, 0.2f));
            float roll = Time.unscaledTime * 170f % (UI.H + 300f) - 150f;
            UI.Fill(new Rect(v.x, roll, v.width, 70f), new Color(0.8f, 1f, 0.85f, 0.035f));
            UI.Vignette(v, new Color(0f, 0.04f, 0.02f, 0.6f));
            int floor = s.Hero.Heading;
            UI.Text(new Rect(v.x + 30f, 150f, 500f, 36f), $"CAM {floor}  {Plan.Names[Mathf.Clamp(floor, 0, Plan.Floors - 1)].ToUpper()}", 26, Cctv, TextAnchor.MiddleLeft, true, 2);
            if (Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f) UI.Circle(new Vector2(v.xMax - 106f, 169f), 9f, Ray);
            UI.Text(new Rect(v.xMax - 92f, 150f, 70f, 36f), "REC", 26, Cctv, TextAnchor.MiddleLeft, true, 2);
        }

        void Villain(LairState s, Rect v, int p)
        {
            var w = s.Villain;
            bool narrow = v.width < 1100f;
            float wide = Mathf.Min(640f, v.width - 120f);
            if (w.Lost > 0f)
            {
                Subtitle(v, Speech.Lost[lost], UI.H - Bar - 24f, narrow ? 40 : 50, UI.Accent);
                UI.Text(new Rect(v.x, UI.H - Bar + 14f, v.width, 34f), "THE HERO GOT THE LAST WORD: YOU LOST YOUR PLACE", narrow ? 20 : 24, Ray, TextAnchor.MiddleCenter, true, 2);
                Charge(s, new Rect(v.center.x - wide / 2f, UI.H - 46f, wide, 26f));
                return;
            }
            if (w.Talking)
            {
                if (w.Talk > Rules.Lead) Subtitle(v, Said(s), UI.H - Bar - 26f, narrow ? 40 : 50, Color.white);
                Charge(s, new Rect(v.center.x - wide / 2f, UI.H - 64f, wide, 30f));
                // All he hears of the outside world.
                int floor = Mathf.Clamp(s.Hero.Heading, 0, Plan.Floors - 1);
                bool near = floor >= Plan.Floors - 1;
                var c = near ? Color.Lerp(Ray, Color.white, UI.Pulse(14f)) : floor >= 3 ? Amber : UI.Muted;
                UI.Text(new Rect(v.x, 148f, v.width, 40f), near ? "INTRUDER: THIS FLOOR!" : "INTRUDER: " + Plan.Names[floor].ToUpper(), near ? 32 : 26, c, TextAnchor.MiddleCenter, true, 2);
                return;
            }

            // The traps on the floor the hero is on, and which one he has his hand on.
            int first = Mathf.Clamp(s.Hero.Heading, 0, Plan.Floors - 1) * Plan.PerFloor;
            float card = Mathf.Min(236f, (v.width - 72f) / 3f), gap = 12f, x = v.center.x - (card * 3f + gap * 2f) / 2f, y = UI.H - 262f;
            for (int k = 0; k < Plan.PerFloor; k++) Card(s, first + k, new Rect(x + k * (card + gap), y, card, 96f), k == w.Hand);
            Way(new Rect(x - 4f, y - 54f, 42f, 42f), p, -1, 0, UI.Accent); Way(new Rect(x + card * 3f + gap * 2f - 38f, y - 54f, 42f, 42f), p, 1, 0, UI.Accent);
            int trap = first + w.Hand;
            var at = view.Where.Hero; at.x = Plan.At(trap); at.y = trap / Plan.PerFloor * Plan.Pitch; at.z = 0f;
            bool ready = s.Traps[trap].Phase == Phase.Ready;
            Vector2 a = On(v, p, at + new Vector3(-1.5f, 3.4f, 0f)), b = On(v, p, at + new Vector3(1.5f, -0.1f, 0f));
            if (b.x > a.x && b.y > a.y) Brackets(new Rect(a.x, a.y, b.x - a.x, b.y - a.y), ready ? UI.Accent : UI.Alpha(UI.Muted, 0.5f));

            bool laser = Plan.Kind(trap) == Trap.Laser;
            float mid = v.center.x, ky = y - 58f;
            if (laser)
            {
                Way(new Rect(mid - 128f, ky, 46f, 46f), p, 0, 1, Amber); UI.Text(new Rect(mid - 76f, ky, 80f, 46f), "HIGH", 24, Color.white, TextAnchor.MiddleLeft, true, 2);
                Way(new Rect(mid + 14f, ky, 46f, 46f), p, 0, -1, Amber); UI.Text(new Rect(mid + 66f, ky, 80f, 46f), "LOW", 24, Color.white, TextAnchor.MiddleLeft, true, 2);
            }
            else { Way(new Rect(mid - 76f, ky, 46f, 46f), p, 0, 1, Amber); UI.Text(new Rect(mid - 24f, ky, 130f, 46f), "SPRING IT", 24, Color.white, TextAnchor.MiddleLeft, true, 2); }

            Charge(s, new Rect(v.center.x - wide / 2f, UI.H - 142f, wide, 28f));
            string key = Key(p), rest = s.Charge > 0f ? "to go on with your speech" : "to start your speech";
            float kw = key.Length > 1 ? 104f : 46f;
            int size = narrow ? 24 : 28;
            float hold = UI.Measure("Hold", size, true), long_ = UI.Measure(rest, size, true), left = mid - (hold + kw + long_ + 28f) / 2f, py = UI.H - 98f;
            UI.Text(new Rect(left, py, hold + 6f, 46f), "Hold", size, Color.white, TextAnchor.MiddleLeft, true, 2);
            Cap(new Rect(left + hold + 14f, py, kw, 46f), key, UI.Accent);
            UI.Text(new Rect(left + hold + kw + 28f, py, long_ + 10f, 46f), rest, size, Color.white, TextAnchor.MiddleLeft, true, 2);
        }

        static void Brackets(Rect r, Color c)
        {
            float a = Mathf.Min(34f, r.width * 0.25f);
            foreach (float x in new[] { r.x, r.xMax - a }) { UI.Fill(new Rect(x, r.y, a, 5f), c); UI.Fill(new Rect(x, r.yMax - 5f, a, 5f), c); }
            foreach (float x in new[] { r.x, r.xMax - 5f }) { UI.Fill(new Rect(x, r.y, 5f, a), c); UI.Fill(new Rect(x, r.yMax - a, 5f, a), c); }
        }

        static void Card(LairState s, int i, Rect r, bool picked)
        {
            var kind = Plan.Kind(i);
            var t = s.Traps[i];
            bool ready = t.Phase == Phase.Ready, busy = t.Phase == Phase.Warn || t.Phase == Phase.Strike;
            if (picked) UI.Panel(new Rect(r.x - 5f, r.y - 5f, r.width + 10f, r.height + 10f), UI.Accent);
            UI.Panel(r, picked ? UI.Raised : UI.Dark);
            UI.Text(new Rect(r.x, r.y + 12f, r.width, 40f), TrapNames[(int)kind], r.width < 215f ? 23 : 27, ready ? Color.white : UI.Muted, TextAnchor.MiddleCenter, true, 1);
            var under = new Rect(r.x + 18f, r.y + 62f, r.width - 36f, 14f);
            if (ready) UI.Text(new Rect(r.x, r.y + 50f, r.width, 34f), "READY", 20, Good, TextAnchor.MiddleCenter, true, 1);
            else if (busy) UI.Text(new Rect(r.x, r.y + 50f, r.width, 34f), "GO GO GO", 20, Ray, TextAnchor.MiddleCenter, true, 1);
            else UI.Bar(under, Mathf.Clamp01(t.Since / Rules.Rest(kind)), UI.Muted);
        }

        // ---------------------------------------------------------------- how it ends

        static void Ending(LairState s, Rect v)
        {
            float t = s.Over;
            string big = "", small = "";
            var c = UI.Accent;
            if (s.Outcome == 1 && !s.Late)
            {
                if (t < 0.35f) return;
                int left = Mathf.CeilToInt((1f - s.Charge) * 40f);
                big = "STOPPED AT 0:01"; small = left > 12 ? "It said 0:" + Mathf.Min(59, left).ToString("00") + " a moment ago. They always stop at 0:01." : "They always stop at 0:01";
            }
            else if (s.Outcome == 1) { big = "HERE COMES THE CAVALRY"; small = "Next time, a shorter speech"; }
            else if (t < LairEye.Shot2 + 1.3f) { if (t < 0.2f) return; big = "\"FIRE!\""; c = Ray; }
            else { big = "THE MOON HAS SEEN BETTER DAYS"; small = "The speech is over. So is the moon."; c = Ray; }
            bool narrow = v.width < 1100f;
            UI.Title(new Rect(v.x, 158f, v.width, 90f), big, narrow ? 40 : 62, c);
            if (small != "") UI.Text(new Rect(v.x, UI.H - Bar + 30f, v.width, 44f), small, narrow ? 24 : 30, Color.white, TextAnchor.MiddleCenter, true, 2);
        }
    }
}
