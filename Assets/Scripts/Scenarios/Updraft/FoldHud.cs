using System.Collections.Generic;
using Fold.Sim;
using UnityEngine;
using static Fold.FoldPens;

namespace Fold
{
    /// <summary>
    /// What's written over the picture: the plane with its settings and the test glide, power, points and the way there is to go, and
    /// the scores. There are no panels: only letters, lines and the evening (see FoldPens). Tools/FoldFrames draws it without Unity.
    /// </summary>
    public sealed class FoldHud
    {
        // Where the settings stand: three to the left of the plane, three to the right. Going down the left side first is also the
        // way the keys go through them. Then how far out, and how far back, on the wing their line ends.
        static readonly int[] order = { (int)Knob.Paper, (int)Knob.Wings, (int)Knob.Flaps, (int)Knob.Nose, (int)Knob.Tilt, (int)Knob.Fins };
        static readonly Vector2[] spots = { new Vector2(0.20f, 0.62f), new Vector2(0.66f, 0.50f), new Vector2(0.03f, 0.05f), new Vector2(0.42f, 0.91f), new Vector2(0.50f, 0.06f), new Vector2(0.96f, 0.50f) };

        static readonly string[] labels = { "Paper", "Wings", "Nose", "Flaps", "Tilt", "Fins" };
        static readonly string[] does =
        {
            "Light paper floats. Card cuts through the gusts.",
            "Narrow is fast and straight. Wide glides farther.",
            "Weight in front keeps the nose down. Too much, and it dives.",
            "Bent up, they lift the nose.",
            "Wings that point up right themselves. Flat ones tip over.",
            "They hold it on course, and slow it down a bit.",
        };
        static readonly string[] rows = { "Distance", "Air time", "Landing", "Tricks" };

        readonly int viewer;
        readonly FoldSketch sketch;
        Trial trial;
        readonly float[] shown = new float[2], popLeft = new float[2], ready = new float[2], empty = new float[2], count = new float[Score.Rows + 1];
        readonly string[] pop = { "", "" }, popMore = { "", "" };
        readonly Color[] popColor = { Color.white, Color.white };
        const float PopFor = 1.9f;
        float titleLeft, titleFor, fresh, reach = Least;
        string title = "", note = "";

        public FoldHud(int viewer) { this.viewer = viewer; sketch = new FoldSketch(Make.PlayerColors[viewer]); }
        public void Destroy() => sketch.Destroy();

        // ---------------------------------------------------------------- words

        static string Name(in Design d) => (d.Paper == 0 ? "Tissue " : d.Paper == 1 ? "Notebook " : "Card ") + (d.Wings < 3 ? "dart" : d.Wings < 6 ? "arrow" : "glider");

        static string Value(in Design d, int row) => row switch
        {
            0 => d.Paper == 0 ? "Tissue" : d.Paper == 1 ? "Notebook" : "Card",
            1 => d.Wings == 0 ? "Needle" : d.Wings < 3 ? "Narrow" : d.Wings < 6 ? "Medium" : d.Wings < 8 ? "Wide" : "Widest",
            2 => $"{Mathf.RoundToInt((0.10f + 0.40f * d.Heavy) * 100f)}%",
            3 => d.Flaps == 1 ? "Flat" : d.Flaps < 1 ? "2.5\u00b0 down" : $"{d.FlapAngle:0.#}\u00b0 up",
            4 => d.Tilt == 1 ? "Flat" : d.Tilt < 1 ? "5\u00b0 down" : $"{d.WingTilt:0}\u00b0 up",
            _ => d.Fins == 0 ? "None" : $"{d.Fins * 8} mm",
        };

        static (string, string) Says(Verdict v) => v switch
        {
            Verdict.Good => ("Flies well", "Fine tuning only"),
            Verdict.Fair => ("Flies", "There is more in it"),
            Verdict.Short => ("Comes down early", "Try wider wings"),
            Verdict.Stalls => ("Stalls", "More nose, or flaps lower"),
            Verdict.Dives => ("Dives", "Less nose, or flaps higher"),
            Verdict.Tips => ("Tips over", "More tilt"),
            Verdict.Circles => ("Flies in circles", "More fins or tilt"),
            Verdict.Tumbles => ("Tumbles", "More nose"),
            _ => ("Flying...", ""),
        };

        static Color Of(Verdict v) => v == Verdict.Good ? Good : v == Verdict.Fair ? Gold : v == Verdict.None ? Soft : Bad;

        // ---------------------------------------------------------------- where things are

        /// <summary>Everything is laid out on 1920 by 1080. A narrower window makes it smaller, at the bottom; a wider one leaves room at the sides.</summary>
        static float K => Mathf.Min(1f, UI.W / 1920f);
        static Vector2 At(float x, float y) => new Vector2(UI.W * 0.5f + (x - 960f) * K, UI.H - (1080f - y) * K);
        static Rect Box(float x, float y, float w, float h) { var at = At(x, y); return new Rect(at.x, at.y, w * K, h * K); }
        /// <summary>A line of letters around this height. x: where it begins, its middle or its end.</summary>
        static void Text(float x, float y, string text, float size, Color c, TextAnchor align = TextAnchor.MiddleLeft, float shade = 1f)
        {
            float left = align == TextAnchor.MiddleLeft ? x : align == TextAnchor.MiddleRight ? x - 900f : x - 450f;
            Write(Box(left, y - size, 900f, size * 2f), text, size * K, c, align, shade);
        }

        /// <summary>The plane is on the side of the player who folds it.</summary>
        float Middle => viewer == 0 ? 640f : 1280f;
        const float NoseY = 634f, RowY = 690f, RowHigh = 124f, Aside = 292f, PipsWide = 180f;
        static int Side(int row) => System.Array.IndexOf(order, row) < 3 ? -1 : 1;
        static float RowMid(int row) => RowY + System.Array.IndexOf(order, row) % 3 * RowHigh;
        /// <summary>The left end of its row of steps.</summary>
        float PipsLeft(int row) => Side(row) > 0 ? Middle + Aside + 14f : Middle - Aside - 14f - PipsWide;
        Rect Row(int row) => Box(PipsLeft(row) - 40f, RowMid(row) - 40f, PipsWide + 80f, 112f);
        Rect Pip(int row, int i) { float w = PipsWide / Design.Steps(row); return Box(PipsLeft(row) + i * w, RowMid(row) + 34f, w, 38f); }
        Rect Less(int row) => Box(PipsLeft(row) - 40f, RowMid(row) + 30f, 38f, 44f);
        Rect More(int row) => Box(PipsLeft(row) + PipsWide + 2f, RowMid(row) + 30f, 38f, 44f);
        Rect Button { get { const float wide = 250f; return Box(viewer == 0 ? 1880f - wide : 40f, 952f, wide, 60f); } }

        /// <summary>The setting that comes after this one, or before it, as they stand on the screen.</summary>
        public static int Next(int row, int way) => order[Mathf.Clamp(System.Array.IndexOf(order, row) + way, 0, order.Length - 1)];

        /// <summary>What is at a spot given as Controls.Pointer does: a row, one of its settings (both from 1), or the button.</summary>
        public void At(Game game, int p, Vector2 pointer, out int row, out int set, out bool done)
        {
            row = set = 0;
            done = false;
            if (p != viewer || game.Phase != Phase.Fold) return;
            var at = new Vector2(UI.W * 0.5f + pointer.x * UI.H, UI.H * 0.5f - pointer.y * UI.H);
            done = Button.Contains(at);
            if (done || game.Seats[p].Done) return;
            for (int r = 0; r < Design.Knobs; r++)
            {
                if (!Row(r).Contains(at)) continue;
                row = r + 1;
                int now = game.Seats[p].Design[r], steps = Design.Steps(r);
                for (int i = 0; i < steps; i++) if (Pip(r, i).Contains(at)) set = i + 1;
                if (Less(r).Contains(at)) set = Mathf.Max(0, now - 1) + 1;
                if (More(r).Contains(at)) set = Mathf.Min(steps - 1, now + 1) + 1;
            }
        }

        bool Mine(int p) => viewer == p && !NetSession.Watching;

        // ---------------------------------------------------------------- what happens

        void Pop(int p, string what, string more, Color c) { pop[p] = what; popMore[p] = more; popColor[p] = c; popLeft[p] = PopFor; }
        void Title(string what, string more, float seconds) { title = what; note = more; titleLeft = titleFor = seconds; }

        public void React(Game game, Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Changed: if (m.Who == viewer) fresh = 1f; break;
                case Happening.Done: ready[m.Who] = 1f; break;
                case Happening.Opened:
                    if ((int)m.What == (int)Phase.Air) Title("THROW", "Aim, hold, let go", 1.5f);
                    popLeft[0] = popLeft[1] = 0f;
                    for (int i = 0; i < count.Length; i++) count[i] = 0f;
                    break;
                case Happening.Thrown: Pop(m.Who, m.What > 0.97f ? "FULL POWER" : m.What > 0.6f ? "GOOD THROW" : "SOFT THROW", "", Warm); break;
                case Happening.Bumped: Pop(m.Who, "BUMP!", "The nose is crumpled", Bad); break;
                case Happening.Breathless: empty[m.Who] = 1f; break;
                case Happening.Loop: Pop(m.Who, "LOOP", m.What <= Rules.MostLoops ? "+" + Rules.Loop : "", Warm); break;
                case Happening.Roll: Pop(m.Who, "BARREL ROLL", "+" + Rules.Roll, Warm); break;
                case Happening.Shave: Pop(m.Who, "CLOSE SHAVE", "+" + Rules.Shave, Warm); break;
                case Happening.Landed:
                    var s = game.Score(m.Who);
                    if (s.Ring) Pop(m.Who, "IN THE RING!", "+" + s.Landing, Gold);
                    else if (s.Mark > 0) Pop(m.Who, "MARKED ROOF!", "+" + s.Landing, Gold);
                    else switch (game.Planes[m.Who].Ground)
                    {
                        case Ground.Roof: Pop(m.Who, "ON A ROOF", "+" + s.Landing, Warm); break;
                        case Ground.Water: Pop(m.Who, "SPLASH", "All the way to the harbour", Warm); break;
                        case Ground.Balcony: Pop(m.Who, "OOPS", "It never left the balcony", Bad); break;
                        default: Pop(m.Who, "TOUCHDOWN", "On the street", Warm); break;
                    }
                    break;
            }
        }

        public void Update(Game game, float dt)
        {
            titleLeft -= dt;
            fresh = Mathf.MoveTowards(fresh, 0f, dt * 3f);
            if (game.Phase == Phase.Fold)
            {
                // Every change is flown at once, a little of it in each frame.
                if (trial == null || trial.Craft != game.Crafts[viewer]) trial = new Trial(game.Crafts[viewer]);
                trial.Run(Mathf.CeilToInt(dt * 2000f));
                reach = Least;
            }
            else reach = Mathf.Lerp(reach, Reach(game), 1f - Mathf.Exp(-3f * dt));
            for (int p = 0; p < 2; p++)
            {
                popLeft[p] -= dt;
                ready[p] = Mathf.MoveTowards(ready[p], 0f, dt * 3f);
                empty[p] = Mathf.MoveTowards(empty[p], 0f, dt * 2.5f);
                int total = game.Score(p).Total;
                shown[p] = game.Phase == Phase.Air ? Mathf.MoveTowards(shown[p], total, dt * Mathf.Max(60f, Mathf.Abs(total - shown[p]) * 4f)) : 0f;
            }
            int counted = game.Counted;
            for (int i = 0; i < count.Length; i++) count[i] = i < counted ? Mathf.MoveTowards(count[i], 1f, dt * 1.6f) : 0f;
        }

        public void Draw(Game game, FoldView view)
        {
            if (Event.current.type != EventType.Repaint) return; // there's nothing to press in here that Updraft.cs doesn't look after
            if (game.Phase == Phase.Fold)
            {
                Dusk(620f * K, 0.94f);
                Forecast(game);
                Folding(game);
                Glide();
                Rival(game);
            }
            else if (game.Phase == Phase.Air)
            {
                Dusk(330f * K, 0.82f);
                Flight(game, view, view.Watched);
                Points(game, view.Watched);
            }
            else Tally(game);
            Banner();
        }

        // ---------------------------------------------------------------- folding

        /// <summary>The plane from above. Each setting stands beside it, with a thin line to the part that it changes.</summary>
        void Folding(Game game)
        {
            ref var s = ref game.Seats[viewer];
            float mid = Middle;
            var nose = At(mid, NoseY);
            sketch.Set(game.Crafts[viewer], s.Row);
            sketch.Draw(nose, K * (1f + 0.025f * Mathf.Sin(fresh * Mathf.PI)), Gold, s.Done ? 0f : 0.72f + 0.16f * Mathf.Sin(Time.unscaledTime * 5f) + 0.12f * fresh);
            // The one they are at comes last, on top of the others.
            for (int i = 0; i < Design.Knobs; i++) if (i != s.Row) Setting(s, i, nose, false);
            Setting(s, s.Row, nose, !s.Done);
            Text(mid, 1044f, s.Done ? "Waiting for the other plane." : does[s.Row], 26f, Warm, TextAnchor.MiddleCenter, 0.6f);

            // The button.
            var c = Make.PlayerColors[viewer];
            var b = Button;
            string key = Mine(viewer) ? Controls.Say("Space", "A") + ": " : "", label = s.Done ? "Ready!" : key == "" ? "Folding" : key + "done";
            float size = Fits(label, 206f * K, 28f * K), wide = UI.MeasureNote(label, Mathf.RoundToInt(size)) + 44f * K, beat = ready[viewer] * 5f;
            var pill = new Rect(viewer == 0 ? b.xMax - wide : b.x, b.y, wide, b.height);
            if (s.Done) UI.Glow(new Rect(pill.x - 60f, pill.y - 45f, pill.width + 120f, pill.height + 90f), UI.Alpha(c, 0.35f + 0.4f * ready[viewer]));
            Bar(new Rect(pill.x - beat, pill.y - beat, pill.width + 2f * beat, pill.height + 2f * beat), s.Done ? c : Warm);
            Write(pill, label, size, s.Done ? Color.white : Plum, TextAnchor.MiddleCenter, 0f);
            if (s.Done && key != "") Text(viewer == 0 ? 1880f : 40f, 1044f, key + "change it", 26f, Soft, viewer == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, 0.6f);
        }

        void Setting(in Seat s, int row, Vector2 nose, bool on)
        {
            int side = Side(row), steps = Design.Steps(row), at = s.Design[row];
            float y = RowMid(row), left = PipsLeft(row);
            var align = side > 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            Vector2 spot = sketch.On(spots[row].x, spots[row].y), end = nose + new Vector2(side * spot.x, spot.y) * K, start = At(Middle + side * Aside, y), bend = At(Middle + side * (Aside - 26f), y);
            var c = on ? Gold : new Color(Warm.r, Warm.g, Warm.b, 0.62f);
            float line = (on ? 3f : 2f) * K, dark = 5f * K;
            Line(start, bend, dark, UI.Alpha(Plum, 0.5f)); Line(bend, end, dark, UI.Alpha(Plum, 0.5f));
            Line(start, bend, line, c); Line(bend, end, line, c);
            float dot = (on ? 7f : 5f) * K;
            Dot(end, dot + 2f * K, Plum); Dot(end, dot, on ? Gold : Warm);

            float edge = side > 0 ? left : left + PipsWide;
            Text(edge, y - 19f, labels[row], 28f, on ? Gold : Soft, align, 0.5f);
            Text(edge, y + 17f, Value(s.Design, row), on ? 42f + 4f * fresh : 42f, Warm, align, 0.5f);
            float w = PipsWide / steps;
            for (int i = 0; i < steps; i++)
            {
                float high = i == at ? on ? 13f + 5f * fresh : 12f : 6f;
                Bar(Box(left + i * w + 2f, y + 52f - high * 0.5f, w - 4f, high), i == at ? on ? Gold : Warm : UI.Alpha(Warm, 0.30f));
            }
            if (!on) return;
            if (at > 0) Point(At(left - 19f, y + 52f), 20f * K, -90f, Gold);
            if (at < steps - 1) Point(At(left + PipsWide + 19f, y + 52f), 20f * K, 90f, Gold);
        }

        /// <summary>The test glide in still air: the way it went, and what it says about the plane.</summary>
        void Glide()
        {
            var t = trial;
            if (t == null) return;
            const float wide = 360f, top = 742f, high = 112f, far = 380f;
            float left = viewer == 0 ? 1290f : 270f;
            var path = t.Path;
            Text(left, 694f, "Test glide", 28f, Soft);
            Text(left + wide, 700f, $"{Mathf.RoundToInt(path[path.Count - 1].x)} m", 52f, t.Done ? Warm : UI.Alpha(Warm, 0.6f), TextAnchor.MiddleRight);
            for (int k = 1; k <= 3; k++) Line(At(left + wide * k * 100f / far, top + high + 3f), At(left + wide * k * 100f / far, top + high + 13f), 2f * K, UI.Alpha(Warm, 0.45f));
            Line(At(left, top + high + 8f), At(left + wide, top + high + 8f), 2f * K, UI.Alpha(Warm, 0.45f));
            Vector2 Spot(Vector2 v) => At(left + Mathf.Clamp(v.x / far, -0.02f, 1f) * wide, top + Mathf.Clamp(-v.y / Trial.From, -0.15f, 1f) * high);
            var c = Color.Lerp(Make.PlayerColors[viewer], Warm, 0.12f);
            Vector2 last = Spot(path[0]);
            for (int i = 1; i < path.Count; i++)
            {
                var to = Spot(path[i]);
                if ((to - last).sqrMagnitude < 25f * K * K && i < path.Count - 1) continue;
                Line(last, to, 5f * K, c); Dot(to, 2.4f * K, c);
                last = to;
            }
            Dot(last, 9f * K, Warm);

            var verdict = t.Done ? t.Verdict : Verdict.None;
            var (says, more) = Says(verdict);
            Text(left, 898f, says, 40f, Of(verdict), TextAnchor.MiddleLeft, 0.5f);
            Text(left, 936f, more, 26f, Warm, TextAnchor.MiddleLeft, 0.5f);
            Meter(left, "Glide", t.Done ? $"{t.Glide:0.0} : 1" : "...");
            Meter(left + 128f, "Speed", t.Done ? $"{t.Speed:0} m/s" : "...");
            Meter(left + 256f, "Steady", t.Done ? $"{Mathf.RoundToInt(t.Steady * 100f)}%" : "...");
        }

        static void Meter(float x, string name, string value)
        {
            Text(x, 984f, name, 24f, Soft, TextAnchor.MiddleLeft, 0.4f);
            Text(x, 1016f, value, 30f, Warm, TextAnchor.MiddleLeft, 0.4f);
        }

        /// <summary>What they are up to over there. What they fold is not for the other one to read.</summary>
        void Rival(Game game)
        {
            int p = 1 - viewer;
            float x = viewer == 0 ? 1880f : 40f;
            var align = viewer == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            bool done = game.Seats[p].Done;
            Text(x, 696f, Make.PlayerName(p), 32f + 5f * ready[p], Light(p), align);
            Text(x, 734f, done ? "ready" : "still folding", 28f, done ? Good : Warm, align);
        }

        /// <summary>Which way the wind blows, seen from the balcony, and how hard.</summary>
        void Forecast(Game game)
        {
            var w = game.Wind;
            float hard = w.Speed;
            string from = w.Way.z > 0.75f ? "from behind you" : w.Way.z < -0.75f ? "in your face" : w.Way.x > 0f ? "from the left" : "from the right";
            string name = hard < 0.8f ? "Light air" : hard < 1.6f ? "Light breeze" : "Fresh breeze", more = $"{hard:0.0} m/s {from}, {(w.Rough < 0.35f ? "steady" : w.Rough < 0.7f ? "some gusts" : "gusty")}";
            float wide = Mathf.Max(UI.MeasureNote(name, 36), UI.MeasureNote(more, 27)), left = UI.W * 0.5f - (wide + 88f) * 0.5f;
            Arrow(new Vector2(left + 32f, 197f), 54f, Mathf.Atan2(w.Way.x, w.Way.z) * Mathf.Rad2Deg, Warm, new Color(0.28f, 0.08f, 0.22f, 0.30f));
            Write(new Rect(left + 88f, 158f, wide + 20f, 44f), name, 36f, Warm);
            Write(new Rect(left + 88f, 198f, wide + 20f, 36f), more, 27f, Warm);
        }

        // ---------------------------------------------------------------- in the air

        /// <summary>Over the picture of player p's plane.</summary>
        void Flight(Game game, FoldView view, int p)
        {
            var cam = view.Eye(p);
            ref var s = ref game.Seats[p];
            ref var plane = ref game.Planes[p];
            float k = K, mid = UI.W * 0.5f;
            var at = plane.State == State.Hand ? Game.Hand(p) : plane.Body.At;
            if (cam != null) Signs(game, cam, at, k);

            var turn = cam != null ? cam.transform.eulerAngles.y : 0f;
            var air = game.Wind.Feel(at, game.WindTime).Move;
            float blow = new Vector2(air.x, air.z).magnitude / Rules.Big;
            var dial = new Vector2(UI.W - 120f * k, UI.H - 246f * k);
            Arrow(dial, 72f * k, Mathf.Atan2(air.x, air.z) * Mathf.Rad2Deg - turn, Color.Lerp(Warm, Bad, 0.6f * Mathf.InverseLerp(0.4f, 3.5f, blow)), new Color(0.28f, 0.08f, 0.22f, 0.30f));
            Write(new Rect(dial.x - 120f, dial.y + 42f * k, 240f, 48f * k), $"{blow:0.0} m/s", 32f * k, Warm, TextAnchor.MiddleCenter);
            if (air.y > 2.2f) Write(new Rect(dial.x - 120f, dial.y - 92f * k, 240f, 44f * k), "Rising air", 30f * k, Color.Lerp(Gold, Warm, UI.Pulse(8f)), TextAnchor.MiddleCenter);

            if (plane.State == State.Hand && !s.Toss.Done) Aiming(p, s, mid, k);
            else
            {
                Way(game, p);
                if (plane.State == State.Fly) Gusts(game, p, mid, UI.H - 262f * k, k);
            }
            if (p != viewer) Write(new Rect(0f, 156f, UI.W, 50f), Make.PlayerName(p) + "'s plane", 34f, Warm, TextAnchor.MiddleCenter);

            if (popLeft[p] <= 0f) return;
            float t = PopFor - popLeft[p], a = Mathf.Clamp01(popLeft[p] / 0.4f) * Mathf.Clamp01(t / 0.08f), big = Mathf.Lerp(1.4f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.2f), 3f)), up = UI.H * 0.27f - 16f * t;
            Wide(new Vector2(mid, up), pop[p], 84f * big * k, UI.Alpha(popColor[p], a));
            if (popMore[p] != "") Write(new Rect(0f, up + 36f * k, UI.W, 80f * k), popMore[p], (popMore[p][0] == '+' ? 58f : 36f) * k, UI.Alpha(Warm, a), TextAnchor.MiddleCenter);
        }

        void Aiming(int p, in Seat s, float mid, float k)
        {
            bool mine = Mine(p), tired = s.Winding && s.Held > Rules.Steady;
            float power = s.Winding ? Game.Power(s.Held) : 0f, wide = 560f * k, y = UI.H - 142f * k;
            var bar = new Rect(mid - wide * 0.5f + (tired ? 5f * Mathf.Sin(Time.unscaledTime * 60f) : 0f), y, wide, 24f * k);
            Bar(new Rect(bar.x - 5f * k, bar.y - 5f * k, bar.width + 10f * k, bar.height + 10f * k), UI.Alpha(Night, 0.55f));
            Bar(bar, UI.Alpha(Warm, 0.22f));
            if (power > 0.01f) Bar(new Rect(bar.x, bar.y, Mathf.Max(bar.height, bar.width * power), bar.height), tired ? Bad : Color.Lerp(Make.PlayerColors[p], Gold, power * power));
            for (int i = 1; i < 4; i++) UI.Fill(new Rect(bar.x + bar.width * i / 4f - 1f, bar.y, 2f, bar.height), UI.Alpha(Night, 0.35f));
            string key = Controls.Say("Click or Space", "A");
            string text = !mine ? $"{Make.PlayerName(p)} is aiming" : tired ? "Your hand is shaking. Let go!" : s.Winding ? power > 0.97f ? "Full power. Let go!" : "Let go to throw" : $"Hold {key} to wind up";
            Write(new Rect(0f, y - 70f * k, UI.W, 56f * k), text, 38f * k, tired ? Bad : Warm, TextAnchor.MiddleCenter);
            if (mine) Write(new Rect(0f, y + 40f * k, UI.W, 44f * k), Controls.Say("Aim with the mouse or W A S D", "Aim with the left stick"), 27f * k, Warm, TextAnchor.MiddleCenter);
        }

        /// <summary>How far the line along the bottom goes at least, in metres.</summary>
        const float Least = 400f;
        static float Off(Game game, int m) { var b = game.City.Blocks[game.City.Marks[m]]; return Vector2.Distance(b.Middle, new Vector2(Game.Hand(0).x, Game.Hand(0).z)); }
        static float Reach(Game game)
        {
            float far = Mathf.Max(Least, Mathf.Max(game.Planes[0].Distance, game.Planes[1].Distance) * 1.08f);
            for (int m = 0; m < 3; m++) far = Mathf.Max(far, Off(game, m) + 20f);
            return far;
        }

        /// <summary>How far both planes are, on one line. The marked roofs stand on it too. p: the one that is watched.</summary>
        void Way(Game game, int p)
        {
            float k = K, x0 = 120f * k, x1 = UI.W - 120f * k, y = UI.H - 80f * k;
            ref var plane = ref game.Planes[p];
            int o = 1 - p;
            float X(float metres) => Mathf.Lerp(x0, x1, metres / reach);
            float here = X(plane.Distance), there = X(game.Planes[o].Distance);
            bool other = game.Planes[o].State != State.Hand;
            Bar(new Rect(x0, y - 2f * k, x1 - x0, 4f * k), UI.Alpha(Warm, 0.35f));
            Bar(new Rect(x0, y - 4f * k, here - x0, 8f * k), Make.PlayerColors[p]);

            // How far, above its plane, and next to that for how long and how high up.
            string far = $"{Mathf.RoundToInt(plane.Distance)} m", more = plane.State == State.Down ? $"{plane.Time:0.0} s" : $"{plane.Time:0.0} s   {Mathf.Max(0, Mathf.RoundToInt(plane.Body.At.y))} m up";
            float size = 66f * k, wide = UI.MeasureNote(far, Mathf.RoundToInt(size)), beside = 230f * k, middle = Mathf.Clamp(here, x0 + wide * 0.5f, x1 - wide * 0.5f);
            bool right = middle + wide * 0.5f + beside < UI.W - 30f * k;
            float from = right ? middle - wide * 0.5f : middle - wide * 0.5f - beside, to = right ? middle + wide * 0.5f + beside : middle + wide * 0.5f;
            Write(new Rect(middle - 400f, y - 112f * k, 800f, 90f * k), far, size, Warm, TextAnchor.MiddleCenter);
            Write(new Rect(right ? middle + wide * 0.5f + 22f * k : middle - wide * 0.5f - 22f * k - 500f, y - 82f * k, 500f, 48f * k), more, 30f * k, Warm, right ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);

            // The other plane's goes below the line where there's no room above it.
            bool below = there > from - 70f * k && there < to + 50f * k;
            for (int m = 0; m < 3; m++)
            {
                float at = X(Off(game, m));
                Line(new Vector2(at, y - 13f * k), new Vector2(at, y + 13f * k), 5f * k, Gold);
                if (other && below && Mathf.Abs(at - there) < 100f * k) continue;
                Write(new Rect(at - 100f, y + 16f * k, 200f, 40f * k), "+" + Rules.Marked[m], 28f * k, Gold, TextAnchor.MiddleCenter);
            }
            if (other)
            {
                Arrow(new Vector2(there, y), 40f * k, 90f, Make.PlayerColors[o], Warm);
                Write(new Rect(Mathf.Clamp(there, x0 + 20f * k, x1 - 20f * k) - 100f, below ? y + 16f * k : y - 64f * k, 200f, 40f * k), $"{Mathf.RoundToInt(game.Planes[o].Distance)} m", 28f * k, Light(o), TextAnchor.MiddleCenter);
            }
            Arrow(new Vector2(here, y), 56f * k, 90f, Make.PlayerColors[p], Warm);
        }

        /// <summary>The gusts they have left, right under the plane that they move, and how far along the next one is.</summary>
        void Gusts(Game game, int p, float mid, float y, float k)
        {
            ref var s = ref game.Seats[p];
            float has = s.Breath.Now(game.Tick), step = 86f * k;
            mid += empty[p] * 7f * k * Mathf.Sin(Time.unscaledTime * 55f);
            for (int i = 0; i < Rules.Gusts; i++)
            {
                var at = new Vector2(mid + (i - (Rules.Gusts - 1) * 0.5f) * step, y);
                float full = Mathf.Clamp01(has - i);
                Gust(at, k, 1f, Color.Lerp(UI.Alpha(Night, 0.45f), UI.Alpha(Bad, 0.7f), empty[p]), true);
                if (full < 1f) Gust(at, k, 1f, UI.Alpha(Warm, 0.30f));
                if (full > 0.04f) Gust(at, k, full, full >= 1f ? Warm : Gold);
            }
            // Until they have got the hang of it.
            if (!Mine(p) || s.Breath.Blown > 2) return;
            Write(new Rect(0f, y - 78f * k, UI.W, 46f * k), Controls.Say("W A S D or Click", "Left stick") + ": blow a gust at it", 32f * k, Warm, TextAnchor.MiddleCenter);
        }

        /// <summary>What the marked roofs are worth, over them, and signs where warm air goes up.</summary>
        void Signs(Game game, Camera cam, Vector3 from, float k)
        {
            bool On(Vector3 at, out Vector2 spot)
            {
                var p = cam.WorldToViewportPoint(at);
                spot = new Vector2(p.x * UI.W, (1f - p.y) * UI.H);
                // Not under the game's own score and clock, nor under the gusts or the line at the bottom.
                if (spot.y > UI.H - 370f * k && Mathf.Abs(spot.x - UI.W * 0.5f) < 300f * k) return false;
                return p.z > 6f && p.x > 0.03f && p.x < 0.97f && p.y > 0.05f && p.y < 0.97f && spot.y < UI.H - 190f * k && !(spot.y < 215f && Mathf.Abs(spot.x - UI.W * 0.5f) < 330f);
            }
            foreach (var b in game.City.Blocks)
            {
                if (!b.Hot || !On(new Vector3(b.Middle.x, b.Top + 14f, b.Middle.y), out var at)) continue;
                float far = Vector2.Distance(new Vector2(from.x, from.z), b.Middle), a = Mathf.InverseLerp(300f, 150f, far) * 0.95f;
                if (a <= 0f) continue;
                float rise = Mathf.Repeat(Time.unscaledTime * 0.9f, 1f);
                for (int i = 0; i < 3; i++)
                {
                    // They come up out of nothing, and go the same way.
                    float up = (i + rise) / 3f, there = a * Mathf.Sin(up * Mathf.PI);
                    var spot = new Vector2(at.x, at.y + (22f - 66f * up) * k);
                    Point(spot + Vector2.up * 2f, 38f * k, 0f, new Color(0.28f, 0.08f, 0.22f, 0.35f * there));
                    Point(spot, 36f * k, 0f, UI.Alpha(Warm, there));
                }
            }
            for (int m = 0; m < 3; m++)
            {
                var b = game.City.Blocks[game.City.Marks[m]];
                if (!On(new Vector3(b.Middle.x, b.Top + 5f, b.Middle.y), out var at)) continue;
                Line(at - Vector2.up * 30f * k, at, 3f * k, Warm); Dot(at, 6f * k, Warm);
                Write(new Rect(at.x - 120f, at.y - 74f * k, 240f, 46f * k), "" + Rules.Marked[m], 34f * k, Warm, TextAnchor.MiddleCenter);
            }
        }

        /// <summary>What both have so far, in the top corners.</summary>
        void Points(Game game, int watched)
        {
            // In a narrow window, below the game's own score.
            float room = UI.W * 0.5f - 340f - 44f, y = room < 200f ? 96f : 26f;
            for (int p = 0; p < 2; p++)
            {
                var align = p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
                void Say(float top, float high, string text, float size, Color c) => Write(new Rect(p == 0 ? 44f : UI.W - 44f - 600f, top, 600f, high), text, size, c, align);
                string points = "" + Mathf.RoundToInt(shown[p]);
                float wide = Mathf.Max(60f, UI.MeasureNote(points, 80));
                Say(y, 92f, points, 80f, Warm);
                Bar(new Rect(p == 0 ? 46f : UI.W - 46f - wide, y + 94f, wide, 8f), Make.PlayerColors[p]);
                var state = game.Planes[p].State;
                float next = y + 112f;
                if (state != State.Fly) { Say(next, 34f, state == State.Hand ? "aiming" : "landed", 27f, Warm); next += 36f; }
                // How to see the other plane, under the points of the one it would be. Not before their own is on its way.
                if (NetSession.Watching || p == watched || !game.Thrown(viewer) || !game.Thrown(p)) continue;
                Say(next, 34f, Controls.Say("Space", "A") + (p == viewer ? ": back to yours" : ": watch"), 27f, Warm);
            }
        }

        // ---------------------------------------------------------------- the scores

        void Tally(Game game)
        {
            Dusk(660f * K, 0.95f);
            Score one = game.Score(0), two = game.Score(1);
            int most = 1;
            for (int i = 0; i < Score.Rows; i++) most = Mathf.Max(most, Mathf.Max(one[i], two[i]));
            for (int p = 0; p < 2; p++) Text(960f + (p == 0 ? -104f : 104f), 640f, Name(game.Seats[p].Design), 28f, Light(p), p == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, 0.6f);
            for (int i = 0; i < Score.Rows; i++)
            {
                float t = count[i], e = 1f - Mathf.Pow(1f - t, 3f), y = 700f + i * 58f;
                Text(960f, y, rows[i], 32f, t > 0f ? Warm : UI.Alpha(Warm, 0.35f), TextAnchor.MiddleCenter, 0.5f);
                if (t <= 0f) continue;
                for (int p = 0; p < 2; p++)
                {
                    int v = p == 0 ? one[i] : two[i], other = p == 0 ? two[i] : one[i];
                    float side = p == 0 ? -1f : 1f, bar = v == 0 ? 0f : Mathf.Max(14f, 380f * v / most * e), from = 960f + side * 104f;
                    Bar(Box(p == 0 ? from - bar : from, y - 7f, bar, 14f), UI.Alpha(Make.PlayerColors[p], v >= other ? 1f : 0.5f));
                    Text(from + side * (bar + 18f), y, "" + Mathf.RoundToInt(v * e), 38f, UI.Alpha(Warm, v >= other ? 1f : 0.8f), p == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, 0.4f);
                }
            }
            // The sum of what has been read out so far.
            bool won = count[Score.Rows] > 0f;
            float pops = won ? 1f - count[Score.Rows] : 0f;
            Text(960f, 990f, "to", 32f, Soft, TextAnchor.MiddleCenter, 0.4f);
            for (int p = 0; p < 2; p++)
            {
                float sum = 0f, side = p == 0 ? -1f : 1f;
                for (int i = 0; i < Score.Rows; i++) sum += (p == 0 ? one[i] : two[i]) * (1f - Mathf.Pow(1f - count[i], 3f));
                bool best = won && game.Winner == p;
                var align = p == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                float size = best ? 124f + 20f * pops : 84f;
                string total = "" + Mathf.RoundToInt(sum);
                if (best) { var at = At(960f + side * 220f, 990f); UI.Glow(at, 230f * K, UI.Alpha(Gold, 0.16f + 0.06f * UI.Pulse(5f))); }
                Text(960f + side * 104f, best ? 986f : 992f, total, size, best ? Gold : won ? UI.Alpha(Warm, 0.85f) : Warm, align, 0.4f);
                float name = 960f + side * (136f + UI.MeasureNote(total, Mathf.RoundToInt(size * K)) / K);
                Text(name, best ? 966f : 992f, Make.PlayerName(p), best ? 40f : 32f, Light(p), align, 0.4f);
                if (best) Text(name, 1012f, "wins the round", 32f, Warm, align, 0.4f);
            }
        }

        void Banner()
        {
            if (titleLeft <= 0f) return;
            float t = titleFor - titleLeft, a = Mathf.Clamp01(titleLeft / 0.35f) * Mathf.Clamp01(t / 0.08f), size = Mathf.Lerp(1.5f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.18f), 3f)), k = Mathf.Min(1f, UI.W / 1500f), y = UI.H * 0.36f;
            UI.Glow(new Rect(UI.W * 0.5f - 700f * k, y - 170f, 1400f * k, 340f), UI.Alpha(Gold, 0.25f * a));
            Wide(new Vector2(UI.W * 0.5f, y), title, 160f * size * k, UI.Alpha(Warm, a));
            Write(new Rect(0f, y + 84f * k, UI.W, 60f * k), note, 42f * k, UI.Alpha(Warm, a), TextAnchor.MiddleCenter);
        }
    }
}
