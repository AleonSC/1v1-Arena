using Fold.Sim;
using UnityEngine;

namespace Fold
{
    /// <summary>What's written over the picture: the sheet with the settings and the test glide, power and points, and the scores.</summary>
    public sealed class FoldHud
    {
        static readonly Color Ink = new Color(0.055f, 0.045f, 0.075f, 0.86f), White = new Color(1f, 0.98f, 0.94f), Gold = new Color(1f, 0.76f, 0.30f), Pale = new Color(0.80f, 0.76f, 0.80f),
            Good = new Color(0.52f, 0.90f, 0.52f), Bad = new Color(1f, 0.45f, 0.36f);
        /// <summary>The panel of one player, before it is made smaller for a narrow window.</summary>
        const float Wide = 920f, High = 436f, RowTop = 62f, RowHigh = 48f, PipLeft = 128f, PipWide = 252f;

        static readonly string[] labels = { "PAPER", "WINGS", "NOSE", "FLAPS", "TILT", "FINS" };
        static readonly string[] does =
        {
            "Light paper floats, but every gust throws it about. Card cuts through the wind.",
            "Narrow is fast and straight. Wide glides farther, but needs its weight just right.",
            "Weight in front keeps the nose down. Too much, and it dives.",
            "The back edge of the wings. Bent up, it lifts the nose.",
            "Wings that point up a little right themselves. Flat ones tip over.",
            "Bent-up wing tips hold it on course. They slow it down a bit.",
        };
        static readonly string[] rows = { "DISTANCE", "AIR TIME", "LANDING", "TRICKS" };

        readonly int viewer;
        readonly Trial[] trials = new Trial[2];
        readonly float[] fresh = new float[2], shown = new float[2], popLeft = new float[2], ready = new float[2], empty = new float[2], count = new float[Score.Rows + 1];
        readonly string[] pop = { "", "" }, popMore = { "", "" };
        readonly Color[] popColor = { Color.white, Color.white };
        const float PopFor = 1.9f;
        float titleLeft, titleFor;
        string title = "", note = "";

        public FoldHud(int viewer) => this.viewer = viewer;

        // ---------------------------------------------------------------- words

        static string Name(in Design d) => (d.Paper == 0 ? "TISSUE " : d.Paper == 1 ? "NOTEBOOK " : "CARD ") + (d.Wings < 3 ? "DART" : d.Wings < 6 ? "ARROW" : "GLIDER");

        static string Value(in Design d, int row) => row switch
        {
            0 => d.Paper == 0 ? "Tissue" : d.Paper == 1 ? "Notebook" : "Card",
            1 => d.Wings == 0 ? "Needle" : d.Wings < 3 ? "Narrow" : d.Wings < 6 ? "Medium" : d.Wings < 8 ? "Wide" : "Widest",
            2 => $"{Mathf.RoundToInt((0.10f + 0.40f * d.Heavy) * 100f)}% of it",
            3 => d.Flaps == 1 ? "Flat" : d.Flaps < 1 ? "2.5\u00b0 down" : $"{d.FlapAngle:0.#}\u00b0 up",
            4 => d.Tilt == 1 ? "Flat" : d.Tilt < 1 ? "5\u00b0 down" : $"{d.WingTilt:0}\u00b0 up",
            _ => d.Fins == 0 ? "None" : $"{d.Fins * 8} mm",
        };

        static string Says(Verdict v) => v switch
        {
            Verdict.Good => "Flies well. Fine tuning only.",
            Verdict.Fair => "Flies. There is more in it.",
            Verdict.Short => "Comes down early. Try wider wings.",
            Verdict.Stalls => "Stalls. More nose, or flaps lower.",
            Verdict.Dives => "Dives. Less nose, or flaps higher.",
            Verdict.Tips => "Tips over. More tilt.",
            Verdict.Circles => "Flies in circles. More fins or tilt.",
            Verdict.Tumbles => "Tumbles. More nose.",
            _ => "Flying...",
        };

        static Color Of(Verdict v) => v == Verdict.Good ? Good : v == Verdict.Fair ? Gold : v == Verdict.None ? Pale : Bad;

        // ---------------------------------------------------------------- where things are

        static float Small => Mathf.Min(1f, (UI.W * 0.5f - 24f) / Wide);
        static Rect Place(int p, float x, float y, float w, float h)
        {
            float k = Small, left = UI.W * (p == 0 ? 0.25f : 0.75f) - Wide * 0.5f * k, top = UI.H - 22f - High * k;
            return new Rect(left + x * k, top + y * k, w * k, h * k);
        }
        static int Px(float size) => Mathf.Max(8, Mathf.RoundToInt(size * Small));
        static Rect Row(int p, int row) => Place(p, 14f, RowTop + row * RowHigh, 520f, RowHigh - 4f);
        static Rect Pip(int p, int row, int i) { float w = PipWide / Design.Steps(row); return Place(p, 14f + PipLeft + i * w, RowTop + row * RowHigh, w, RowHigh - 4f); }
        static Rect Button(int p) => Place(p, 552f, 372f, 350f, 50f);

        /// <summary>What is at a spot given as Controls.Pointer does: a row, one of its settings (both from 1), or the button.</summary>
        public void At(Game game, int p, Vector2 pointer, out int row, out int set, out bool done)
        {
            row = set = 0;
            var at = new Vector2(UI.W * 0.5f + pointer.x * UI.H, UI.H * 0.5f - pointer.y * UI.H);
            done = game.Phase == Phase.Fold && Button(p).Contains(at);
            if (game.Phase != Phase.Fold || game.Seats[p].Done) return;
            for (int r = 0; r < Design.Knobs; r++)
            {
                if (!Row(p, r).Contains(at)) continue;
                row = r + 1;
                for (int i = 0; i < Design.Steps(r); i++) if (Pip(p, r, i).Contains(at)) set = i + 1;
            }
        }

        bool Mine(int p) => viewer < 0 || viewer == p;

        // ---------------------------------------------------------------- what happens

        void Pop(int p, string what, string more, Color c) { pop[p] = what; popMore[p] = more; popColor[p] = c; popLeft[p] = PopFor; }
        void Title(string what, string more, float seconds) { title = what; note = more; titleLeft = titleFor = seconds; }

        public void React(Game game, Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Changed: fresh[m.Who] = 1f; break;
                case Happening.Done: ready[m.Who] = 1f; break;
                case Happening.Opened:
                    if ((int)m.What == (int)Phase.Air) Title("THROW!", "Aim, hold, let go", 1.5f);
                    popLeft[0] = popLeft[1] = 0f;
                    for (int i = 0; i < count.Length; i++) count[i] = 0f;
                    break;
                case Happening.Thrown: Pop(m.Who, m.What > 0.97f ? "FULL POWER" : m.What > 0.6f ? "GOOD THROW" : "SOFT THROW", "", White); break;
                case Happening.Bumped: Pop(m.Who, "BUMP!", "The nose is crumpled", Bad); break;
                case Happening.Breathless: empty[m.Who] = 1f; break;
                case Happening.Loop: Pop(m.Who, "LOOP", m.What <= Rules.MostLoops ? "+" + Rules.Loop : "", Gold); break;
                case Happening.Roll: Pop(m.Who, "BARREL ROLL", "+" + Rules.Roll, Gold); break;
                case Happening.Shave: Pop(m.Who, "CLOSE SHAVE", "+" + Rules.Shave, Gold); break;
                case Happening.Landed:
                    var s = game.Score(m.Who);
                    if (s.Ring) Pop(m.Who, "IN THE RING!", "+" + s.Landing, Gold);
                    else if (s.Mark > 0) Pop(m.Who, "MARKED ROOF!", "+" + s.Landing, Gold);
                    else switch (game.Planes[m.Who].Ground)
                    {
                        case Ground.Roof: Pop(m.Who, "ON A ROOF", "+" + s.Landing, White); break;
                        case Ground.Water: Pop(m.Who, "SPLASH", "All the way to the harbour", White); break;
                        case Ground.Balcony: Pop(m.Who, "OOPS", "It never left the balcony", Bad); break;
                        default: Pop(m.Who, "TOUCHDOWN", "On the street", White); break;
                    }
                    break;
            }
        }

        public void Update(Game game, float dt)
        {
            titleLeft -= dt;
            for (int p = 0; p < 2; p++)
            {
                popLeft[p] -= dt;
                fresh[p] = Mathf.MoveTowards(fresh[p], 0f, dt * 3f);
                ready[p] = Mathf.MoveTowards(ready[p], 0f, dt * 3f);
                empty[p] = Mathf.MoveTowards(empty[p], 0f, dt * 2.5f);
                if (game.Phase == Phase.Fold)
                {
                    // Every change is flown at once, a little of it in each frame.
                    if (trials[p] == null || trials[p].Craft != game.Crafts[p]) trials[p] = new Trial(game.Crafts[p]);
                    trials[p].Run(Mathf.CeilToInt(dt * 2000f));
                }
                int total = game.Score(p).Total;
                shown[p] = game.Phase == Phase.Air ? Mathf.MoveTowards(shown[p], total, dt * Mathf.Max(60f, Mathf.Abs(total - shown[p]) * 4f)) : 0f;
            }
            int counted = game.Counted;
            for (int i = 0; i < count.Length; i++) count[i] = i < counted ? Mathf.MoveTowards(count[i], 1f, dt * 1.6f) : 0f;
        }

        public void Draw(Game game, FoldView view)
        {
            if (game.Phase == Phase.Fold)
            {
                Forecast(game, new Vector2(UI.W * 0.5f, 214f), true);
                for (int p = 0; p < 2; p++) Panel(game, p);
            }
            else if (game.Phase == Phase.Air)
            {
                if (viewer < 0) { Flight(game, view, 0, new Rect(0f, 0f, UI.W * 0.5f, UI.H)); Flight(game, view, 1, new Rect(UI.W * 0.5f, 0f, UI.W * 0.5f, UI.H)); UI.Fill(new Rect(UI.W * 0.5f - 2f, 0f, 4f, UI.H), new Color(0f, 0f, 0f, 0.85f)); }
                else Flight(game, view, view.Watched, new Rect(0f, 0f, UI.W, UI.H));
                Points(game);
            }
            else Tally(game);
            Banner();
        }

        // ---------------------------------------------------------------- folding

        void Panel(Game game, int p)
        {
            ref var s = ref game.Seats[p];
            var c = Make.PlayerColors[p];
            var all = Place(p, 0f, 0f, Wide, High);
            UI.Panel(all, Ink);
            UI.Panel(Place(p, p == 0 ? 0f : Wide - 9f, 0f, 9f, High), c);
            UI.Text(Place(p, 26f, 8f, 510f, 48f), Name(s.Design), Px(32f), Color.Lerp(c, White, 0.35f), TextAnchor.MiddleLeft, true, 0);
            for (int r = 0; r < Design.Knobs; r++)
            {
                bool on = r == s.Row && !s.Done;
                var row = Row(p, r);
                if (on) { UI.Panel(row, UI.Alpha(c, 0.26f)); UI.Panel(Place(p, 14f, RowTop + r * RowHigh, 5f, RowHigh - 4f), c); }
                UI.Text(Place(p, 32f, RowTop + r * RowHigh, 110f, RowHigh - 4f), labels[r], Px(22f), on ? White : Pale, TextAnchor.MiddleLeft, true, 0);
                int steps = Design.Steps(r), at = s.Design[r];
                for (int i = 0; i < steps; i++)
                {
                    var pip = Pip(p, r, i);
                    float gap = 3f * Small, high = pip.height * (i == at ? 0.74f : 0.36f);
                    var box = new Rect(pip.x + gap, pip.center.y - high * 0.5f, pip.width - gap * 2f, high);
                    if (i == at) UI.Panel(box, on ? Color.Lerp(White, c, 0.15f + 0.5f * fresh[p]) : UI.Alpha(Color.Lerp(c, White, 0.25f), 0.95f), true);
                    else UI.Panel(box, new Color(1f, 1f, 1f, on ? 0.22f : 0.13f), true);
                }
                UI.Text(Place(p, 14f + PipLeft + PipWide + 12f, RowTop + r * RowHigh, 136f, RowHigh - 4f), Value(s.Design, r), Px(20f), on ? White : Pale, TextAnchor.MiddleLeft, on, 0);
            }
            string words = s.Done ? "Waiting for the other plane." : does[s.Row];
            UI.Text(Place(p, 30f, RowTop + Design.Knobs * RowHigh + 6f, 500f, 60f), words, Px(20f), UI.Alpha(White, 0.92f), TextAnchor.MiddleLeft, false, 0);

            Chart(game, p);

            var button = Button(p);
            float beat = ready[p] * 6f;
            if (s.Done) UI.Glow(new Rect(button.x - 60f, button.y - 40f, button.width + 120f, button.height + 80f), UI.Alpha(c, 0.35f + 0.4f * ready[p]));
            UI.Panel(new Rect(button.x - beat, button.y - beat, button.width + 2f * beat, button.height + 2f * beat), s.Done ? c : new Color(1f, 1f, 1f, 0.12f));
            string key = !Mine(p) ? "" : Controls.Say(p, "SPACE", "ENTER", "A");
            string label = s.Done ? Mine(p) ? $"READY  \u00b7  {key} to change it" : "READY" : Mine(p) ? $"{key}  \u00b7  done folding" : "Folding...";
            UI.Text(button, label, Px(23f), s.Done ? White : Pale, TextAnchor.MiddleCenter, true, s.Done ? 2 : 0);
        }

        /// <summary>The test glide in still air: the way it went, and what it says about the plane.</summary>
        void Chart(Game game, int p)
        {
            var t = trials[p];
            const float left = 552f, top = 14f, wide = 350f, high = 196f, far = 380f;
            UI.Panel(Place(p, left, top, wide, high), new Color(0.98f, 0.88f, 0.78f, 0.10f));
            UI.Text(Place(p, left + 14f, top + 4f, 300f, 28f), "TEST GLIDE, NO WIND", Px(17f), Pale, TextAnchor.MiddleLeft, true, 0);
            float x0 = left + 12f, y0 = top + 38f, w = wide - 24f, h = high - 66f;
            for (int k = 1; k <= 3; k++)
            {
                float x = x0 + w * k * 100f / far;
                UI.Fill(Place(p, x - 1f, y0, 2f, h), new Color(1f, 1f, 1f, 0.10f));
                UI.Text(Place(p, x - 40f, y0 + h + 1f, 80f, 24f), k * 100 + " m", Px(15f), UI.Alpha(Pale, 0.8f), TextAnchor.MiddleCenter, false, 0);
            }
            UI.Fill(Place(p, x0, y0 + h, w, 2f), new Color(1f, 1f, 1f, 0.3f));
            if (t == null) return;
            var path = t.Path;
            var c = Color.Lerp(Make.PlayerColors[p], White, 0.25f);
            Vector2 Spot(Vector2 v) => new Vector2(x0 + Mathf.Clamp(v.x / far, -0.02f, 1f) * w, y0 + Mathf.Clamp01(-v.y / Trial.From) * h);
            float since = 0f;
            for (int i = 1; i < path.Count; i++)
            {
                Vector2 a = Spot(path[i - 1]), b = Spot(path[i]);
                float length = (b - a).magnitude;
                since += length;
                if (since < 3.2f && i < path.Count - 1) continue;
                since = 0f;
                var dot = Place(p, b.x - 2.6f, b.y - 2.6f, 5.2f, 5.2f);
                UI.Circle(dot, c);
            }
            if (path.Count > 0) { var end = Spot(path[path.Count - 1]); UI.Circle(Place(p, end.x - 6f, end.y - 6f, 12f, 12f), White); }

            var verdict = t.Done ? t.Verdict : Verdict.None;
            UI.Text(Place(p, left, 212f, wide, 34f), Says(verdict), Px(20f), Of(verdict), TextAnchor.MiddleCenter, true, 0);
            Meter(p, 248f, "GLIDE", t.Done ? $"{t.Glide:0.0} : 1" : "...", t.Done ? t.Glide / 6.2f : 0f);
            Meter(p, 288f, "SPEED", t.Done ? $"{t.Speed:0} m/s" : "...", t.Done ? t.Speed / 20f : 0f);
            Meter(p, 328f, "STEADY", t.Done ? $"{Mathf.RoundToInt(t.Steady * 100f)}%" : "...", t.Done ? t.Steady : 0f);
        }

        void Meter(int p, float y, string name, string value, float k)
        {
            UI.Text(Place(p, 552f, y, 90f, 34f), name, Px(17f), Pale, TextAnchor.MiddleLeft, true, 0);
            UI.Panel(Place(p, 640f, y + 9f, 170f, 16f), new Color(1f, 1f, 1f, 0.12f), true);
            if (k > 0.02f) UI.Panel(Place(p, 640f, y + 9f, 170f * Mathf.Clamp01(k), 16f), Color.Lerp(Bad, Good, Mathf.Clamp01(k * 1.3f - 0.2f)), true);
            UI.Text(Place(p, 816f, y, 90f, 34f), value, Px(18f), White, TextAnchor.MiddleRight, true, 0);
        }

        /// <summary>Which way the wind blows, seen from the balcony, and how hard.</summary>
        void Forecast(Game game, Vector2 mid, bool words)
        {
            var w = game.Wind;
            float hard = w.Speed, wide = words ? 430f : 0f;
            if (words) UI.Panel(new Rect(mid.x - wide * 0.5f, mid.y - 42f, wide, 84f), Ink);
            var centre = words ? new Vector2(mid.x - wide * 0.5f + 48f, mid.y) : mid;
            Arrow(centre, 30f, Mathf.Atan2(w.Way.x, w.Way.z) * Mathf.Rad2Deg, Mathf.InverseLerp(Rules.Calm, Rules.Breeze, hard));
            if (!words) return;
            string from = w.Way.z > 0.75f ? "from behind you" : w.Way.z < -0.75f ? "in your face" : w.Way.x > 0f ? "from the left" : "from the right";
            string name = hard < 0.8f ? "LIGHT AIR" : hard < 1.6f ? "LIGHT BREEZE" : "FRESH BREEZE";
            UI.Text(new Rect(mid.x - wide * 0.5f + 96f, mid.y - 36f, wide - 110f, 38f), $"{name}  {hard:0.0} m/s", 25, White, TextAnchor.MiddleLeft, true, 0);
            UI.Text(new Rect(mid.x - wide * 0.5f + 96f, mid.y + 1f, wide - 110f, 32f), $"{from}, {(w.Rough < 0.35f ? "steady" : w.Rough < 0.7f ? "some gusts" : "gusty")}", 21, Pale, TextAnchor.MiddleLeft, false, 0);
        }

        /// <summary>angle: 0 is up, which is ahead; to the right from there.</summary>
        static void Arrow(Vector2 at, float r, float angle, float hard)
        {
            UI.Circle(at, r + 4f, new Color(1f, 1f, 1f, 0.14f));
            UI.Circle(at, r, new Color(0.05f, 0.05f, 0.08f, 0.75f));
            var old = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, at * UI.Scale); // it wants real pixels
            var c = Color.Lerp(Color.Lerp(White, Gold, 0.4f), Bad, hard * 0.5f);
            UI.Fill(new Rect(at.x - 3.5f, at.y - r * 0.15f, 7f, r * 0.85f), c);
            UI.Triangle(new Rect(at.x - r * 0.45f, at.y - r * 0.82f, r * 0.9f, r * 0.72f), c);
            GUI.matrix = old;
        }

        // ---------------------------------------------------------------- in the air

        /// <summary>Over the picture of player p's plane.</summary>
        void Flight(Game game, FoldView view, int p, Rect v)
        {
            var cam = view.Eye(p);
            ref var s = ref game.Seats[p];
            ref var plane = ref game.Planes[p];
            float k = Mathf.Min(1f, v.width / 1100f), mid = v.center.x;
            if (cam != null) Signs(game, cam, v, plane.State == State.Hand ? Game.Hand(p) : plane.Body.At, k);
            int Size(float size) => Mathf.RoundToInt(size * k);

            var turn = cam != null ? cam.transform.eulerAngles.y : 0f;
            var air = game.Wind.Feel(plane.State == State.Hand ? Game.Hand(p) : plane.Body.At, game.WindTime).Move;
            float blow = new Vector2(air.x, air.z).magnitude / Rules.Big;
            var dial = new Vector2(v.xMax - 78f * k, v.yMax - 96f * k);
            Arrow(dial, 38f * k, Mathf.Atan2(air.x, air.z) * Mathf.Rad2Deg - turn, Mathf.InverseLerp(0.4f, 3.5f, blow));
            UI.Text(new Rect(dial.x - 80f, dial.y + 40f * k, 160f, 30f), $"{blow:0.0} m/s", Size(20f), White, TextAnchor.MiddleCenter, true, 2);
            if (air.y > 2.2f) UI.Text(new Rect(dial.x - 260f * k, dial.y - 92f * k, 330f * k, 34f), "RISING AIR", Size(24f), Color.Lerp(Gold, White, UI.Pulse(8f)), TextAnchor.MiddleRight, true, 2);

            if (plane.State == State.Hand && !s.Toss.Done)
            {
                bool mine = Mine(p);
                float power = s.Winding ? Game.Power(s.Held) : 0f, wide = 520f * k, y = v.yMax - 150f * k;
                bool tired = s.Winding && s.Held > Rules.Steady;
                var bar = new Rect(mid - wide * 0.5f + (tired ? 5f * Mathf.Sin(Time.unscaledTime * 60f) : 0f), y, wide, 34f * k);
                UI.Panel(new Rect(bar.x - 6f, bar.y - 6f, bar.width + 12f, bar.height + 12f), Ink);
                if (power > 0.01f) UI.Panel(new Rect(bar.x, bar.y, bar.width * power, bar.height), tired ? Bad : Color.Lerp(Make.PlayerColors[p], Gold, power * power), true);
                for (int i = 1; i < 4; i++) UI.Fill(new Rect(bar.x + bar.width * i / 4f - 1f, bar.y, 2f, bar.height), new Color(1f, 1f, 1f, 0.25f));
                string key = Controls.Say(p, viewer >= 0 ? "CLICK or SPACE" : "SPACE", "ENTER", "A");
                string text = !mine ? $"{Make.PlayerName(p)} is aiming" : tired ? "Your hand is shaking. LET GO!" : s.Winding ? power > 0.97f ? "FULL POWER. Let go!" : "Let go to throw" : $"Hold {key} to wind up";
                UI.Text(new Rect(mid - 400f * k, y - 56f * k, 800f * k, 44f * k), text, Size(30f), tired ? Bad : White, TextAnchor.MiddleCenter, true, 2);
                string aim = !mine ? "" : Controls.Say(p, viewer >= 0 ? "Aim with the mouse or W A S D" : "Aim with W A S D", "Aim with the arrow keys", "Aim with the left stick");
                UI.Text(new Rect(mid - 400f * k, y + 46f * k, 800f * k, 34f * k), aim, Size(22f), White, TextAnchor.MiddleCenter, true, 1);
            }
            else
            {
                float y = v.yMax - 122f * k, x = v.x + 34f * k;
                UI.Text(new Rect(x, y - 24f * k, 420f * k, 80f * k), $"{Mathf.RoundToInt(plane.Distance)} m", Size(66f), White, TextAnchor.MiddleLeft, true, 4);
                string more = plane.State == State.Down ? $"{plane.Time:0.0} s in the air" : $"{plane.Time:0.0} s   \u00b7   {Mathf.Max(0, Mathf.RoundToInt(plane.Body.At.y))} m up   \u00b7   {Mathf.RoundToInt(plane.Body.Vel.magnitude / Rules.Big)} m/s";
                UI.Text(new Rect(x, y + 50f * k, 560f * k, 36f * k), more, Size(24f), White, TextAnchor.MiddleLeft, true, 2);
                if (plane.State == State.Fly) Gusts(game, p, mid, v.yMax - 98f * k, k);
                if (viewer >= 0 && !NetSession.Watching)
                {
                    bool own = p == viewer;
                    string look = Controls.Say(viewer, "SPACE", "ENTER", "A"), hint = own ? game.Thrown(1 - viewer) ? look + "  \u00b7  watch your rival's plane" : "Your rival hasn't thrown yet" : look + "  \u00b7  back to your own plane";
                    UI.Text(new Rect(mid - 400f, v.yMax - 60f, 800f, 36f), hint, 22, UI.Alpha(White, 0.85f), TextAnchor.MiddleCenter, true, 2);
                }
            }
            if (viewer >= 0 && p != viewer) UI.Text(new Rect(v.x, 196f, v.width, 44f), $"{Make.PlayerName(p).ToUpper()}'S PLANE", 30, Color.Lerp(Make.PlayerColors[p], White, 0.3f), TextAnchor.MiddleCenter, true, 3);

            if (popLeft[p] <= 0f) return;
            float t = PopFor - popLeft[p], a = Mathf.Clamp01(popLeft[p] / 0.4f) * Mathf.Clamp01(t / 0.08f), big = Mathf.Lerp(1.5f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.2f), 3f)), up = v.height * 0.30f - 16f * t;
            UI.Text(new Rect(v.x, up - 60f, v.width, 120f), pop[p], Mathf.RoundToInt(64f * big * k), UI.Alpha(popColor[p], a), TextAnchor.MiddleCenter, true, 5);
            if (popMore[p] != "") UI.Text(new Rect(v.x, up + 44f * k, v.width, 50f), popMore[p], Size(popMore[p][0] == '+' ? 46f : 28f), UI.Alpha(White, a), TextAnchor.MiddleCenter, true, 3);
        }

        /// <summary>The gusts they have left, and how far along the next one is.</summary>
        void Gusts(Game game, int p, float mid, float y, float k)
        {
            ref var s = ref game.Seats[p];
            float has = s.Breath.Now(game.Tick), wide = 74f * k, high = 16f * k, gap = 10f * k, all = Rules.Gusts * wide + (Rules.Gusts - 1) * gap;
            float x = mid - all * 0.5f + empty[p] * 7f * k * Mathf.Sin(Time.unscaledTime * 55f);
            var c = Color.Lerp(Make.PlayerColors[p], White, 0.45f);
            UI.Panel(new Rect(x - 9f * k, y - 9f * k, all + 18f * k, high + 18f * k), Color.Lerp(Ink, Bad, 0.6f * empty[p]), true);
            for (int i = 0; i < Rules.Gusts; i++)
            {
                var box = new Rect(x + i * (wide + gap), y, wide, high);
                float full = Mathf.Clamp01(has - i);
                UI.Panel(box, new Color(1f, 1f, 1f, 0.14f), true);
                if (full > 0.06f) UI.Panel(new Rect(box.x, box.y, box.width * full, box.height), full >= 1f ? c : UI.Alpha(c, 0.4f), true);
            }
            // Until they have got the hang of it.
            if (!Mine(p) || NetSession.Watching || s.Breath.Blown > 2) return;
            string keys = Controls.Say(p, viewer >= 0 ? "W A S D or CLICK" : "W A S D", "ARROW KEYS", "LEFT STICK");
            UI.Text(new Rect(mid - 400f * k, y - 54f * k, 800f * k, 40f * k), $"{keys}  \u00b7  blow a gust at it", Mathf.RoundToInt(27f * k), White, TextAnchor.MiddleCenter, true, 2);
        }

        /// <summary>Signs over the marked roofs with what they are worth, and arrows where warm air goes up.</summary>
        void Signs(Game game, Camera cam, Rect v, Vector3 from, float k)
        {
            bool On(Vector3 at, out Vector2 spot)
            {
                var p = cam.WorldToViewportPoint(at);
                spot = new Vector2(v.x + p.x * v.width, v.y + (1f - p.y) * v.height);
                // Not under the game's own score and clock.
                return p.z > 6f && p.x > 0.03f && p.x < 0.97f && p.y > 0.05f && p.y < 0.97f && !(spot.y < 215f && Mathf.Abs(spot.x - UI.W * 0.5f) < 330f);
            }
            foreach (var b in game.City.Blocks)
            {
                if (!b.Hot || !On(new Vector3(b.Middle.x, b.Top + 14f, b.Middle.y), out var at)) continue;
                float far = Vector2.Distance(new Vector2(from.x, from.z), b.Middle), a = Mathf.InverseLerp(300f, 150f, far) * 0.9f;
                if (a <= 0f) continue;
                float rise = Mathf.Repeat(Time.unscaledTime * 0.9f, 1f);
                for (int i = 0; i < 2; i++) UI.Triangle(new Rect(at.x - 9f * k, at.y - (i * 15f + rise * 15f) * k, 18f * k, 11f * k), UI.Alpha(new Color(1f, 0.62f, 0.25f), a * (i == 0 ? 1f - rise * 0.3f : 1f - rise)));
            }
            for (int m = 0; m < 3; m++)
            {
                var b = game.City.Blocks[game.City.Marks[m]];
                if (!On(new Vector3(b.Middle.x, b.Top + 5f, b.Middle.y), out var at)) continue;
                var r = new Rect(at.x - 46f * k, at.y - 70f * k, 92f * k, 46f * k);
                UI.Panel(r, new Color(0.08f, 0.05f, 0.04f, 0.82f));
                UI.Panel(new Rect(r.x, r.yMax - 5f * k, r.width, 5f * k), Gold);
                UI.Triangle(new Rect(at.x - 9f * k, r.yMax + 13f * k, 18f * k, -13f * k), Gold);
                UI.Text(r, "" + Rules.Marked[m], Mathf.RoundToInt(28f * k), Gold, TextAnchor.MiddleCenter, true, 0);
            }
        }

        /// <summary>What both have so far, in the top corners.</summary>
        void Points(Game game)
        {
            float room = UI.W * 0.5f - 340f - 30f, y = room < 250f ? 100f : 24f, wide = Mathf.Clamp(room < 250f ? UI.W * 0.5f - 130f : room, 200f, 330f);
            for (int p = 0; p < 2; p++)
            {
                var r = new Rect(p == 0 ? 30f : UI.W - 30f - wide, y, wide, 66f);
                var c = Make.PlayerColors[p];
                UI.Panel(r, Ink);
                UI.Panel(new Rect(p == 0 ? r.x : r.xMax - 8f, r.y, 8f, r.height), c);
                var state = game.Planes[p].State;
                string what = state == State.Hand ? "aiming" : state == State.Fly ? "in the air" : "landed";
                UI.Text(new Rect(r.x + 22f, r.y, wide - 44f, r.height), $"{Mathf.RoundToInt(shown[p])}", 44, White, p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, true, 0);
                UI.Text(new Rect(r.x + 22f, r.y, wide - 44f, r.height), what, 21, Pale, p == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, false, 0);
            }
        }

        // ---------------------------------------------------------------- the scores

        void Tally(Game game)
        {
            Score one = game.Score(0), two = game.Score(1);
            float wide = Mathf.Min(1240f, UI.W - 60f), high = 420f, k = Mathf.Min(1f, wide / 1100f);
            var r = new Rect((UI.W - wide) * 0.5f, UI.H - high - 26f, wide, high);
            UI.Panel(r, Ink);
            UI.Panel(new Rect(r.x, r.y, 9f, high), Make.PlayerColors[0]); UI.Panel(new Rect(r.xMax - 9f, r.y, 9f, high), Make.PlayerColors[1]);
            int Size(float size) => Mathf.RoundToInt(size * k);
            float mid = r.center.x, label = 210f * k, room = wide * 0.5f - label * 0.5f - 150f * k;
            int most = 1;
            for (int i = 0; i < Score.Rows; i++) most = Mathf.Max(most, Mathf.Max(one[i], two[i]));
            for (int p = 0; p < 2; p++)
            {
                float side = p == 0 ? -1f : 1f;
                var align = p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
                UI.Text(new Rect(p == 0 ? r.x + 30f : r.xMax - 430f, r.y + 10f, 400f, 44f), Make.PlayerName(p).ToUpper(), Size(27f), Color.Lerp(Make.PlayerColors[p], White, 0.3f), align, true, 0);
                UI.Text(new Rect(p == 0 ? mid - 400f * k - 20f : mid + 20f, r.y + 10f, 400f * k, 44f), Name(game.Seats[p].Design), Size(22f), Pale, p == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, false, 0);
            }
            float y = r.y + 62f;
            for (int i = 0; i < Score.Rows; i++, y += 58f)
            {
                float t = count[i], e = 1f - Mathf.Pow(1f - t, 3f);
                UI.Text(new Rect(mid - label * 0.5f, y, label, 50f), rows[i], Size(24f), t > 0f ? White : UI.Alpha(Pale, 0.4f), TextAnchor.MiddleCenter, true, 0);
                if (t <= 0f) continue;
                for (int p = 0; p < 2; p++)
                {
                    int v = p == 0 ? one[i] : two[i], other = p == 0 ? two[i] : one[i];
                    float bar = room * v / most * e, from = mid + (p == 0 ? -1f : 1f) * label * 0.5f;
                    var c = Make.PlayerColors[p];
                    UI.Panel(new Rect(p == 0 ? from - bar : from, y + 9f, bar, 32f), UI.Alpha(c, v >= other ? 0.95f : 0.45f), true);
                    UI.Text(new Rect(p == 0 ? r.x + 30f : r.xMax - 30f - 130f * k, y, 130f * k, 50f), "" + Mathf.RoundToInt(v * e), Size(34f), v >= other ? White : Pale, p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, true, 0);
                }
            }
            // The sum of what has been read out so far.
            UI.Fill(new Rect(r.x + 30f, y + 4f, wide - 60f, 2f), new Color(1f, 1f, 1f, 0.22f));
            bool won = count[Score.Rows] > 0f;
            for (int p = 0; p < 2; p++)
            {
                float sum = 0f;
                for (int i = 0; i < Score.Rows; i++) sum += (p == 0 ? one[i] : two[i]) * (1f - Mathf.Pow(1f - count[i], 3f));
                bool best = won && game.Winner == p;
                var box = new Rect(p == 0 ? r.x + 30f : mid + 60f * k, y + 8f, wide * 0.5f - 30f - 60f * k, 92f);
                if (best) UI.Glow(new Rect(box.x - 60f, box.y - 50f, box.width + 120f, box.height + 100f), UI.Alpha(Gold, 0.35f + 0.2f * UI.Pulse(6f)));
                float big = best ? 72f + 14f * (1f - count[Score.Rows]) : 60f;
                UI.Text(box, "" + Mathf.RoundToInt(sum), Size(big), best ? Gold : won ? Pale : White, p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, true, best ? 4 : 0);
                if (best) UI.Text(box, "WINNER", Size(34f), Gold, p == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true, 2);
            }
            if (!won || game.Winner < 0) UI.Text(new Rect(mid - 60f * k, y + 8f, 120f * k, 92f), "TOTAL", Size(24f), Pale, TextAnchor.MiddleCenter, true, 0);
        }

        void Banner()
        {
            if (titleLeft <= 0f) return;
            float t = titleFor - titleLeft, a = Mathf.Clamp01(titleLeft / 0.35f) * Mathf.Clamp01(t / 0.08f), size = Mathf.Lerp(1.6f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.18f), 3f)), k = Mathf.Min(1f, UI.W / 1500f), y = UI.H * 0.36f;
            UI.Glow(new Rect(UI.W * 0.5f - 700f * k, y - 170f, 1400f * k, 340f), UI.Alpha(Gold, 0.25f * a));
            UI.Text(new Rect(0f, y - 120f, UI.W, 240f), title, Mathf.RoundToInt(140f * size * k), UI.Alpha(White, a), TextAnchor.MiddleCenter, true, 6);
            UI.Text(new Rect(0f, y + 84f * k, UI.W, 50f), note, Mathf.RoundToInt(36f * k), UI.Alpha(White, 0.95f * a), TextAnchor.MiddleCenter, true, 3);
        }
    }
}
