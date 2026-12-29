using Gods.Sim;
using UnityEngine;

namespace Gods
{
    /// <summary>
    /// What is written over it all, in the menus' blocky letters. In each player's own part of the screen: how far both planets are,
    /// their faith, what is wrong with the land they look at, and what each button would do to it.
    /// </summary>
    public sealed class GodsHud
    {
        static readonly Color Bad = new Color(1f, 0.42f, 0.34f), Fine = new Color(0.52f, 0.92f, 0.46f), Dry = new Color(1f, 0.78f, 0.34f), Wet = new Color(0.50f, 0.74f, 1f), Icy = new Color(0.80f, 0.94f, 1f), Folly = new Color(0.78f, 0.96f, 0.36f), Paper = new Color(0.94f, 0.90f, 0.76f);
        // The windows are as brown and worn as the hallway
        static readonly Color Back = new Color(0.085f, 0.066f, 0.032f, 0.86f), Rim = new Color(0.62f, 0.52f, 0.30f), Dull = new Color(0.72f, 0.64f, 0.44f), Hole = new Color(0.03f, 0.022f, 0.01f), Part = new Color(0.23f, 0.18f, 0.10f), Gold = new Color(1f, 0.80f, 0.34f), Busy = new Color(0.36f, 0.25f, 0.08f, 0.92f);
        static readonly Color[] Whose = { new Color(0.98f, 0.52f, 0.42f), new Color(0.50f, 0.75f, 0.92f) };
        static readonly string[] ages = { "HUTS", "HOUSES", "CHIMNEYS", "A ROCKET" };

        readonly float[] work = new float[2], faith = new float[2], full = new float[2];
        readonly string[] names = new string[2];
        int seed = int.MinValue;
        float told;

        public void Reset() { told = 0f; for (int p = 0; p < 2; p++) work[p] = faith[p] = full[p] = 0f; }

        public void Tick(Creation c, bool open, float dt)
        {
            if (seed != c.Seed) { seed = c.Seed; for (int p = 0; p < 2; p++) names[p] = Words.Planet(seed, p).ToUpper(); }
            if (open) told += dt;
            for (int p = 0; p < 2; p++)
            {
                work[p] = Mathf.Lerp(work[p], c.G[p].Work, 1f - Mathf.Exp(-dt * 6f));
                faith[p] = Mathf.Lerp(faith[p], c.G[p].Faith, 1f - Mathf.Exp(-dt * 12f));
            }
        }

        // ---------------------------------------------------------------- small helpers

        /// <summary>Where something is on the screen. False if it is behind the eye.</summary>
        static bool Spot(Camera eye, Vector3 world, float left, out Vector2 at)
        {
            var p = eye.WorldToScreenPoint(world);
            at = new Vector2(p.x / UI.Scale - left, (Screen.height - p.y) / UI.Scale);
            return p.z > 0.1f;
        }

        static string Key(int player, string first, string second, string pad) => Controls.OnPad(player) ? pad : Controls.Say(Controls.SoloMachine || player == 0 ? first : second);
        static string Use(int p) => Key(p, "CLICK", "ENTER", "RT");
        static string Cool(int p) => Key(p, "R CLICK", "O", "LT");
        static string Speak(int p) => Key(p, "SPACE", "R SHIFT", "A");
        static string Spin(int p) => Key(p, "WASD", "ARROWS", "L STICK");

        /// <summary>A line on a dark strip, just as long as it is.</summary>
        static void Say(float x, float y, string text, int size, Color c, float back = 0.72f)
        {
            float wide = UI.MeasurePixels(text, size) + size * 0.9f, high = size * 1.12f;
            UI.Fill(new Rect(Mathf.Round(x - wide / 2f), y, Mathf.Round(wide), high), new Color(0.05f, 0.04f, 0.02f, back * c.a));
            UI.Pixels(new Rect(x - wide / 2f, y, wide, high), text, size, c);
        }

        /// <summary>A brown window with a thin line round it.</summary>
        static void Window(Rect r, Color back, Color line)
        {
            UI.Fill(r, back);
            Pixel.Ring(Pixel.Grow(r, -6f), 0f, 3f, line);
        }

        static void Bracket(Vector2 at, float size, float thick, Color c)
        {
            float arm = size * 0.55f;
            for (int k = 0; k < 4; k++)
            {
                float sx = k % 2 == 0 ? -1f : 1f, sy = k < 2 ? -1f : 1f;
                UI.Fill(new Rect(at.x + sx * size - (sx > 0 ? arm : 0f), at.y + sy * size - (sy > 0 ? thick : 0f), arm, thick), c);
                UI.Fill(new Rect(at.x + sx * size - (sx > 0 ? thick : 0f), at.y + sy * size - (sy > 0 ? arm : 0f), thick, arm), c);
            }
        }

        // ---------------------------------------------------------------- all of it

        public void Draw(Creation c, GodsView view, bool open)
        {
            float w = UI.W;
            if (c.Over && view.Tour.enabled) { End(c, w); return; }
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * w, 0f, part.Value.width * w, UI.H);
                GUI.BeginGroup(r); // so that nothing of one player's reaches into the other's half
                if (open) Own(c, view, p, r.width, r.x);
                GUI.EndGroup();
                if (part.Value.x > 0f) UI.Fill(new Rect(r.x - 3f, 0f, 6f, UI.H), Color.black);
            }
        }

        void Own(Creation c, GodsView view, int p, float w, float left)
        {
            float hurt = Mathf.Clamp01(1f - view.SinceHit[p] / 0.6f);
            if (hurt > 0f) UI.Vignette(new Rect(0f, 0f, w, UI.H), new Color(0.9f, 0.25f, 0.05f, 0.4f * hurt));
            Ideas(c, view, p, w, left);
            Rocks(c, view, p, w, left);
            Aim(c, view, p, w);
            Planet(c, view, p, p, new Rect(24f, 150f, 300f, 0f));
            Planet(c, view, p, 1 - p, new Rect(w - 324f, 150f, 300f, 0f));
            Do(c, view, p, w);
            Loud(c, view, p, w);
            if (view.SinceSaid[p] < 3.2f && view.Said[p].Length > 0) Say(w / 2f, UI.H - 200f, view.Said[p], 28, UI.Alpha(Paper, Mathf.Clamp01((3.2f - view.SinceSaid[p]) * 3f)), 0.6f);
        }

        /// <summary>How far one of the planets is, and for one's own how much faith there is to spend.</summary>
        void Planet(Creation c, GodsView view, int p, int planet, Rect r)
        {
            var g = c.G[planet];
            bool own = p == planet;
            r.height = own ? 130f : 94f;
            Window(r, Back, Rim);
            var tone = Whose[planet];
            UI.Pixels(new Rect(r.x + 14f, r.y + 7f, r.width - 28f, 28f), names[planet], 28, tone, TextAnchor.MiddleLeft);
            // Quarters for the ages: how far it is from one to the next is their people's business
            var bar = new Rect(r.x + 14f, r.y + 38f, r.width - 28f, 14f);
            UI.Fill(bar, Hole);
            for (int a = 0; a < 4; a++)
            {
                float from = Rules.Ages[a], to = a < 3 ? Rules.Ages[a + 1] : 100f, wide = (bar.width - 9f) / 4f;
                var part = new Rect(bar.x + a * (wide + 3f), bar.y, wide, bar.height);
                UI.Fill(part, Part);
                float k = Mathf.InverseLerp(from, to, work[planet]);
                if (k > 0f) UI.Fill(new Rect(part.x, part.y, Mathf.Ceil(part.width * k / 3f) * 3f, part.height), a == 3 ? Gold : tone);
            }
            string says = g.Count > 0f ? "LIFT-OFF IN " + Mathf.CeilToInt(g.Count) : g.Folk <= 0f ? "NOBODY LEFT" : ages[g.Age] + (g.Age < 3 ? "" : "  " + Mathf.FloorToInt(Mathf.InverseLerp(Rules.Ages[3], 100f, g.Work) * 100f) + "%");
            bool alarm = g.Count > 0f && Pixel.Tick(0.4f) || view.SinceAge[planet] < 2f && Pixel.Tick(0.25f);
            UI.Pixels(new Rect(r.x + 14f, r.y + 57f, r.width - 28f, 28f), says, 28, alarm ? Color.white : g.Count > 0f ? Gold : Dull, TextAnchor.MiddleLeft);
            UI.Pixels(new Rect(r.x + 14f, r.y + 57f, r.width - 28f, 28f), Mathf.RoundToInt(g.Folk * 10f) + (g.Age < 3 && g.Count <= 0f ? " SOULS" : ""), 28, g.Folk < 1.5f ? Bad : Dull, TextAnchor.MiddleRight);
            if (!own) return;
            bool poor = view.SinceDeny[p] < 0.6f && Pixel.Tick(0.15f);
            var line = new Rect(r.x + 14f, r.y + 92f, r.width - 28f, 28f);
            UI.Pixels(new Rect(line.x, line.y, 80f, line.height), "FAITH", 28, poor ? Bad : Paper, TextAnchor.MiddleLeft);
            var pot = new Rect(line.x + 72f, line.y + 7f, line.width - 124f, 14f);
            UI.Fill(pot, poor ? Bad : Hole);
            UI.Fill(new Rect(pot.x, pot.y, Mathf.Ceil(pot.width * Mathf.Clamp01(faith[p] / 100f) / 3f) * 3f, pot.height), Gold);
            UI.Pixels(new Rect(line.xMax - 46f, line.y, 46f, line.height), Mathf.FloorToInt(c.G[p].Faith).ToString(), 28, poor ? Bad : Paper, TextAnchor.MiddleRight);
        }

        /// <summary>What they look at, and what it lacks.</summary>
        void Aim(Creation c, GodsView view, int p, float w)
        {
            var g = c.G[p];
            var mid = new Vector2(w / 2f, UI.H / 2f);
            int rock = c.Catchable(p);
            if (rock >= 0)
            {
                float beat = Pixel.Tick(0.16f) ? 46f : 38f;
                Bracket(mid, beat, 6f, Color.white);
                Say(mid.x, mid.y + 60f, "[" + Use(p) + "] CATCH IT", 37, Pixel.Tick(0.2f) ? Color.white : Gold, 0.8f);
                return;
            }
            UI.Fill(new Rect(mid.x - 5f, mid.y - 5f, 10f, 10f), new Color(0f, 0f, 0f, 0.55f));
            UI.Fill(new Rect(mid.x - 3f, mid.y - 3f, 6f, 6f), Color.white);
            if (g.On.Planet < 0) return;
            bool own = g.On.Planet == p;
            if (g.Act == Act.Ice || g.Act == Act.Good || g.Act == Act.Bad)
            {
                float k = Mathf.Clamp01(g.Done / (g.Act == Act.Ice ? Rules.Breath : Rules.Whisper));
                var bar = new Rect(mid.x - 90f, mid.y + 44f, 180f, 15f);
                UI.Fill(Pixel.Grow(bar, 3f), Hole);
                UI.Fill(new Rect(bar.x, bar.y, Mathf.Ceil(bar.width * k / 6f) * 6f, bar.height), g.Act == Act.Ice ? Icy : g.Act == Act.Good ? Gold : Folly);
                return;
            }
            if (g.On.Lot >= Globe.Lots) return;
            var l = c.G[g.On.Planet].Lots[g.On.Lot];
            string says; Color tone;
            if (l.Frozen) { says = own ? "FROZEN: MELT IT" : "FROZEN"; tone = Icy; }
            else if (l.Silly) { says = own ? "A BAD IDEA" : "BUSY WITH A BAD IDEA"; tone = Folly; }
            else if (l.Wet < -Rules.Green) { says = l.Harsh ? own ? "DUST: RAIN!" : "DUST" : own ? "TOO DRY" : "DRY"; tone = Dry; }
            else if (l.Wet > Rules.Green) { says = l.Harsh ? own ? "SWAMP: SUN!" : "SWAMP" : own ? "TOO WET" : "WET"; tone = Wet; }
            else { says = l.Folk > 0f ? "THEY LIKE IT HERE" : "GOOD LAND"; tone = Fine; }
            if (own || l.Folk > 0f) Say(mid.x, mid.y + 40f, says + (l.Folk > 0f && !own ? "  " + Mathf.RoundToInt(l.Folk * 10f) + " SOULS" : ""), 28, tone, 0.6f);
            if (!own) return;
            // How wet it is, from dust to swamp. The middle is where people do well
            var gauge = new Rect(mid.x - 90f, mid.y + 78f, 180f, 9f);
            UI.Fill(Pixel.Grow(gauge, 3f), new Color(0.05f, 0.04f, 0.02f, 0.7f));
            const int parts = 15;
            for (int i = 0; i < parts; i++) UI.Fill(new Rect(gauge.x + i * 12f, gauge.y, 12f, gauge.height), GodsWorld.Tone(-1f + (i + 0.5f) * 2f / parts));
            float at = gauge.x + Mathf.Round((l.Wet + 1f) * 0.5f * gauge.width / 3f) * 3f;
            UI.Fill(new Rect(at - 5f, gauge.y - 7f, 10f, gauge.height + 14f), Hole);
            UI.Fill(new Rect(at - 2f, gauge.y - 4f, 4f, gauge.height + 8f), Color.white);
        }

        /// <summary>The three things their hands can do to what they look at.</summary>
        void Do(Creation c, GodsView view, int p, float w)
        {
            var g = c.G[p];
            bool own = g.On.Planet == p, theirs = g.On.Planet == 1 - p;
            float y = UI.H - 142f;
            if (own || theirs)
            {
                float wide = (Mathf.Min(w, 1100f) - 48f - 24f) / 3f, x = w / 2f - (wide * 3f + 24f) / 2f;
                void One(int n, string key, string what, float costs, Act act, bool slow)
                {
                    var r = new Rect(x + n * (wide + 12f), y, wide, 74f);
                    bool can = g.Faith >= costs, now = g.Act == act && act != Act.None, no = view.SinceDeny[p] < 0.5f && view.Denied[p] == (act == Act.None ? 0 : (int)act) && Pixel.Tick(0.15f);
                    Window(r, no ? new Color(0.45f, 0.08f, 0.04f, 0.92f) : now ? Busy : Back, now ? Gold : can ? Rim : Part);
                    UI.Pixels(new Rect(r.x + 14f, r.y + 5f, r.width - 28f, 32f), what, 28, can ? Paper : Dull, TextAnchor.MiddleLeft);
                    if (costs > 0f) UI.Pixels(new Rect(r.x + 14f, r.y + 5f, r.width - 28f, 32f), costs.ToString("0"), 28, can ? Gold : Bad, TextAnchor.MiddleRight);
                    UI.Pixels(new Rect(r.x + 14f, r.y + 38f, r.width - 28f, 28f), (slow ? "HOLD " : "") + key, 28, Dull, TextAnchor.MiddleLeft);
                }
                if (own) { One(0, Use(p), "SUN", 0f, Act.Sun, true); One(1, Cool(p), "RAIN", 0f, Act.Rain, true); One(2, Speak(p), "GOOD IDEA", Rules.GoodCosts, Act.Good, true); }
                else { One(0, Use(p), g.Ember > 0 ? "THROW IT BACK" : "METEOR", c.MeteorCost(p), Act.None, false); One(1, Cool(p), "ICE AGE", Rules.IceCosts, Act.Ice, true); One(2, Speak(p), "BAD IDEA", Rules.BadCosts, Act.Bad, true); }
            }
            string hint = told < 9f ? "[" + Spin(p) + "] TURN YOUR PLANET" : told < 18f ? "KEEP IT GREEN: SUN AND RAIN" : told < 27f && !theirs ? "LOOK UP TO GET AT THEIRS" : null;
            if (hint != null) Say(w / 2f, UI.H - 244f, hint, 28, Gold, 0.6f);
        }

        /// <summary>What nobody should miss.</summary>
        void Loud(Creation c, GodsView view, int p, float w)
        {
            float mine = c.G[p].Count, other = c.G[1 - p].Count;
            if (other > 0f)
            {
                bool stuck = c.G[1 - p].Stuck, seen = c.G[p].On.Planet == 1 - p;
                Say(w / 2f, 262f, stuck ? "THEIR ROCKET IS STUCK" : "THEY LEAVE IN " + Mathf.CeilToInt(other), 56, Pixel.Tick(0.4f) ? Color.white : Bad, 0.8f);
                Say(w / 2f, 332f, c.G[p].Faith < c.MeteorCost(p) ? "NOT ENOUGH FAITH FOR A METEOR" : seen ? "HIT IT" : "LOOK UP, AND HIT IT", 28, Paper, 0.8f);
            }
            else if (mine > 0f) Say(w / 2f, 262f, c.G[p].Stuck ? "YOUR ROCKET IS STUCK" : "YOU LEAVE IN " + Mathf.CeilToInt(mine), 56, c.G[p].Stuck ? Bad : Pixel.Tick(0.4f) ? Color.white : Gold, 0.8f);
            else if (view.SinceAge[p] < 2.6f && c.G[p].Age > 0) Say(w / 2f, 262f, c.G[p].Age == 3 ? "THEY BUILD A ROCKET" : "THEY HAVE " + ages[c.G[p].Age], 37, UI.Alpha(Gold, Mathf.Clamp01((2.6f - view.SinceAge[p]) * 3f)), 0.7f);
            if (c.G[p].Ember > 0 && !(mine > 0f || other > 0f)) Say(w / 2f, 262f, "CAUGHT IT! THROW IT BACK", 37, Pixel.Tick(0.3f) ? Color.white : Gold, 0.8f);
        }

        /// <summary>Meteors on their way here: a frame round each, or an arrow if it can't be seen.</summary>
        void Rocks(Creation c, GodsView view, int p, float w, float left)
        {
            for (int k = 0; k < Creation.Rocks; k++)
            {
                var r = c.R[k];
                if (r.Free || r.From == p) continue;
                bool blink = Pixel.Tick(0.2f);
                Color tone = blink ? Color.white : Bad;
                bool can = r.Age >= Rules.CatchFrom * r.Flight;
                if (Spot(view.Eye(p), r.At, left, out var at) && at.x > 40f && at.x < w - 40f && at.y > 110f && at.y < UI.H - 150f) { Bracket(at, can ? 34f : 24f, 4f, tone); continue; }
                Vector3 own = view.Eye(p).transform.InverseTransformPoint(r.At);
                var way = new Vector2(own.x, -own.y).normalized;
                var edge = new Vector2(w / 2f + way.x * Mathf.Min(w * 0.36f, 440f), UI.H / 2f + way.y * 300f);
                bool flat = Mathf.Abs(way.x) > Mathf.Abs(way.y);
                Pixel.Arrow(edge, 54f, flat ? way.x > 0f ? 1 : 3 : way.y > 0f ? 2 : 0, tone);
                if (k % 2 == 0 || c.R[k - 1].Free) Say(edge.x, edge.y + 40f, "METEOR", 28, tone, 0.7f);
            }
        }

        /// <summary>Whatever has got into them, over their heads.</summary>
        static void Ideas(Creation c, GodsView view, int p, float w, float left)
        {
            int planet = c.G[p].On.Planet >= 0 ? c.G[p].On.Planet : p, shown = 0;
            var g = c.G[planet];
            Vector3 eye = view.Eye(p).transform.position;
            for (int i = 0; i < Globe.Lots && shown < 3; i++)
            {
                if (!g.Lots[i].Silly || g.Lots[i].Folk <= 0f) continue;
                Vector3 way = view.Turn(planet) * Globe.At[i], at = Table.Planet(planet) + way * (Table.Radius * 1.17f);
                if (Vector3.Dot(way, (eye - at).normalized) < 0.25f || !Spot(view.Eye(p), at, left, out var s) || s.x < 60f || s.x > w - 60f || s.y < 240f || s.y > UI.H - 220f) continue;
                Say(s.x, s.y - 16f, Words.Ideas[Mathf.Clamp(g.Lots[i].Which, 0, Words.Ideas.Length - 1)], 28, Folly, 0.72f);
                shown++;
            }
        }

        // ---------------------------------------------------------------- the end

        void End(Creation c, float w)
        {
            float t = c.Since;
            if (t > GodsTour.Third) return; // no words for that
            string first, second = null;
            if (c.Launched) { first = c.Winner < 0 ? "BOTH HAVE LEFT" : names[c.Winner] + " HAS LEFT"; if (t > 1.4f && c.Winner >= 0) second = names[1 - c.Winner] + " IS STILL HERE"; }
            else
            {
                first = "TIME IS UP";
                if (t > 1.0f) second = names[0] + " " + Mathf.FloorToInt(c.G[0].Work) + "%   " + names[1] + " " + Mathf.FloorToInt(c.G[1].Work) + "%";
            }
            var tone = c.Winner < 0 ? Paper : Whose[c.Winner];
            Say(w / 2f, 852f, first, 56, tone, 0.75f);
            if (second != null) Say(w / 2f, 928f, second, 37, Paper, 0.75f);
        }
    }
}
