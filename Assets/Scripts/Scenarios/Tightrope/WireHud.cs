using UnityEngine;
using Wire.Sim;

namespace Wire
{
    /// <summary>What each of the two sees over their own picture: how far they lean, which key brings them back, and the news. Drawn from the state alone, so it's the same on both machines.</summary>
    public sealed class WireHud
    {
        static readonly Color Green = new Color(0.52f, 0.92f, 0.55f), Yellow = new Color(1f, 0.80f, 0.28f), Red = new Color(1f, 0.30f, 0.22f), Pale = new Color(0.80f, 0.93f, 1f), Ink = new Color(0.05f, 0.07f, 0.08f, 0.62f);

        sealed class Own { public string News = ""; public Color Color; public float Left, Full = 1f, Hint, Lean; }

        readonly WireView view;
        readonly Own[] own = { new Own(), new Own() };
        float lastTime;

        public WireHud(WireView view) => this.view = view;

        void News(int who, string what, Color c, float seconds = 0.9f) { var o = own[who]; o.News = what; o.Color = c; o.Left = o.Full = seconds; }

        public void React(WireState s, Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Hit: News(1 - m.Who, "HIT!", Yellow); News(m.Who, "OUCH!", Red); break;
                case Happening.Clash: News(0, "CLASH!", Pale); News(1, "CLASH!", Pale); break;
                case Happening.Block: News(m.Who, "BLOCKED!", Green); News(1 - m.Who, "BLOCKED", UI.Muted, 0.7f); break;
                case Happening.Whiff: if (s.Gap > Rules.Reach) News(m.Who, "TOO FAR", UI.Muted, 0.7f); break;
                case Happening.Gust: News(0, "THE WIND IS RISING", Pale, 2.6f); News(1, "THE WIND IS RISING", Pale, 2.6f); break;
            }
        }

        public void Draw(WireState s)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                for (int i = 0; i < 2; i++)
                {
                    var o = own[i];
                    o.Left -= dt;
                    o.Lean = s.Walkers[i].Lean;
                    o.Hint = Mathf.MoveTowards(o.Hint, s.Outcome == 0 && s.Walkers[i].Up && Mathf.Abs(o.Lean) > Rules.Steady + 2f ? 1f : 0f, dt * 7f);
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
            if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3f, 0f, 6f, UI.H), new Color(0.03f, 0.05f, 0.06f, 1f));
        }

        void Draw(WireState s, Rect v, int p)
        {
            var w = s.Walkers[p];
            var o = own[p];
            if (s.Outcome != 0) { Ending(s, v, p); return; }
            float danger = w.Up ? Mathf.InverseLerp(15f, 38f, Mathf.Abs(w.Lean)) : 0f;
            if (danger > 0f) UI.Vignette(v, UI.Alpha(new Color(0.75f, 0.05f, 0.02f), danger * (0.45f + 0.3f * UI.Pulse(9f))));
            if (w.Up) { Gauge(v, w, p); Breeze(s, v, p); }
            if (o.Left > 0f)
            {
                float t = 1f - o.Left / o.Full, pop = t < 0.12f ? 1.35f - 0.35f * t / 0.12f : 1f;
                UI.Text(new Rect(v.x, 184f - 20f * t, v.width, 90f), o.News, Mathf.RoundToInt((o.Full > 2f ? 44 : 58) * pop), UI.Alpha(o.Color, Mathf.Clamp01(o.Left / o.Full * 3f)), TextAnchor.MiddleCenter, true, 4);
            }
        }

        const float Radius = 210f, Spread = 62f; // of the arc, and how many degrees of it stand for a fall

        /// <summary>A bow under the walker with a bead on it. Green is safe, red is nearly off; the key that brings them back shows on its side.</summary>
        void Gauge(Rect v, Walker w, int p)
        {
            var mid = new Vector2(v.center.x, UI.H - 90f + Radius);
            Vector2 On(float lean, float r)
            {
                float a = Mathf.Clamp(lean / Rules.FallAt, -1f, 1f) * Spread * 0.5f * Mathf.Deg2Rad * 1.35f;
                return mid + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * r;
            }
            Color Of(float lean) { float k = Mathf.Abs(lean) / Rules.FallAt; return k < 0.3f ? Green : k < 0.62f ? Color.Lerp(Green, Yellow, (k - 0.3f) / 0.32f) : Color.Lerp(Yellow, Red, (k - 0.62f) / 0.2f); }

            const int dots = 34;
            for (int k = -dots; k <= dots; k++) UI.Circle(On(Rules.FallAt * k / dots, Radius), 9f, Ink);
            for (int k = -dots; k <= dots; k++)
            {
                float lean = Rules.FallAt * k / dots;
                bool under = lean * w.Lean > 0f && Mathf.Abs(lean) < Mathf.Abs(w.Lean);
                UI.Circle(On(lean, Radius), under ? 5.5f : 3.6f, UI.Alpha(Of(lean), under ? 1f : 0.55f));
            }
            UI.Circle(On(0f, Radius + 17f), 3f, UI.Alpha(Color.white, 0.8f));
            var bead = On(w.Lean, Radius);
            var c = Of(w.Lean);
            UI.Circle(bead, 17f, new Color(0f, 0f, 0f, 0.55f));
            UI.Circle(bead, 14f, Color.white);
            UI.Circle(bead, 10f, c);

            float hint = own[p].Hint;
            if (hint <= 0f) return;
            // Leaning right, press left.
            bool left = w.Lean > 0f, pressed = w.Effort * w.Lean < 0f;
            var key = new Rect(v.center.x + (left ? -1f : 1f) * 212f - 34f, UI.H - 140f, 68f, 68f);
            float urge = Mathf.InverseLerp(10f, 30f, Mathf.Abs(w.Lean)), beat = pressed ? 0f : urge * 7f * UI.Pulse(14f);
            key = new Rect(key.x - beat, key.y - beat, key.width + beat * 2f, key.height + beat * 2f);
            UI.Panel(new Rect(key.x - 4f, key.y - 4f, key.width + 8f, key.height + 8f), new Color(0f, 0f, 0f, 0.5f * hint));
            UI.Panel(key, UI.Alpha(pressed ? Green : Color.Lerp(Color.white, Red, urge), hint));
            string name = Controls.OnPad(p) ? null : p == 1 && !Controls.SoloMachine ? Controls.Moved(left ? "Left" : "Right") : Controls.Say(left ? "A" : "D");
            if (name == null) Arrow(key, left, UI.Alpha(UI.Ink, hint));
            else UI.Text(key, name, UI.Fits(name, 60f, 40), UI.Alpha(UI.Ink, hint), TextAnchor.MiddleCenter, true, 0);
        }

        /// <summary>An arrow on a key, or for a stick. Drawn: not every font has one.</summary>
        static void Arrow(Rect key, bool left, Color c)
        {
            for (int i = 0; i < 9; i++)
            {
                float x = key.center.x + (left ? -1f : 1f) * (18f - i * 2.6f), h = 3f + i * 3.4f;
                UI.Fill(new Rect(x - 1.5f, key.center.y - h / 2f, 3f, h), c);
            }
            UI.Fill(new Rect(key.center.x - (left ? 6f : 18f), key.center.y - 4.5f, 24f, 9f), c);
        }

        /// <summary>Once it's strong enough to matter: which way the wind pushes, as this player sees it.</summary>
        static void Breeze(WireState s, Rect v, int p)
        {
            float strong = Mathf.InverseLerp(9f, 60f, Mathf.Abs(s.Wind));
            if (strong <= 0f) return;
            bool right = s.Wind * WireSim.Way(p) > 0f;
            float x = v.center.x, y = 168f, slide = Time.unscaledTime * (30f + 70f * strong) % 26f;
            UI.Text(new Rect(x - 60f, y - 14f, 120f, 28f), "WIND", 18, UI.Alpha(Pale, 0.35f + 0.6f * strong), TextAnchor.MiddleCenter, true, 1);
            for (int i = 0; i < 4; i++)
            {
                float d = 48f + i * 26f + slide, a = Mathf.Clamp01((160f - d) / 30f) * Mathf.Clamp01((d - 44f) / 14f) * (0.3f + 0.7f * strong);
                for (int k = 0; k < 6; k++)
                    for (int up = -1; up <= 1; up += 2) UI.Circle(new Vector2(x + (right ? 1f : -1f) * (d - k * 1.7f), y + up * k * 2.1f), 1.9f, UI.Alpha(Pale, a));
            }
        }

        static void Ending(WireState s, Rect v, int p)
        {
            bool won = s.Outcome == p + 1, draw = s.Outcome == 3, fell = !s.Walkers[p].Up;
            string big = draw ? "DRAW" : won ? "STILL STANDING" : fell ? "OFF YOU GO" : "PUSHED BACK";
            string why = draw ? (fell ? "You both went over" : "Neither of you gave way") : won ? (s.Walkers[1 - p].Up ? "You drove them back" : "They lost their balance") : fell ? "You lost your balance" : "They came further along the rope";
            UI.Text(new Rect(v.x, 170f, v.width, 100f), big, v.width < 1000f ? 60 : 80, won ? Yellow : draw ? Color.white : Red, TextAnchor.MiddleCenter, true, 4);
            UI.Text(new Rect(v.x, 262f, v.width, 44f), why, 30, Color.white, TextAnchor.MiddleCenter, true, 2);
        }
    }
}
