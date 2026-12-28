using System.Collections.Generic;
using Bmx.Sim;
using UnityEngine;

namespace Bmx
{
    /// <summary>What's scribbled over the picture: both scores, the combo that's still open, how long the flight lasts, and where the gold spot is.</summary>
    public sealed class BmxHud
    {
        static readonly Color Pen = BmxLook.Pen, Red = BmxLook.RedPen, Paper = BmxLook.Paper, Marker = new Color(1f, 0.88f, 0.10f, 0.85f), Mint = new Color(0.45f, 0.93f, 0.55f, 0.8f), Rose = new Color(1f, 0.55f, 0.55f, 0.85f);
        static Color Own(int p) => p == 0 ? BmxLook.RedPen : BmxLook.BluePen;

        sealed class Line { public string Text; public int Much; public bool Gold; public float Age; }

        readonly List<Line>[] lines = { new List<Line>(), new List<Line>() };
        readonly string[] said = new string[2];
        readonly Color[] saidColor = new Color[2];
        readonly float[] pop = new float[2], shown = new float[2], bump = new float[2], combo = new float[2];
        float spot = 9f, time, over;
        Spot named = Spot.None;

        public static string Name(Spot s) => s switch
        {
            Spot.Box => "the box", Spot.Spine => "the spine", Spot.Volcano => "the volcano", Spot.Rolls => "the rolls", Spot.Rainbow => "the rainbow", Spot.Rails => "the rails",
            Spot.North => "orange wall", Spot.South => "pink wall", Spot.East => "green wall", Spot.West => "purple wall", _ => "",
        };

        static string Name(in Moment m)
        {
            string often = m.Turns > 2 ? m.Turns + "x " : m.Turns == 2 ? "double " : "";
            switch (m.Kind)
            {
                case Kind.Backflip: return "backflip";
                case Kind.Frontflip: return "frontflip";
                case Kind.DoubleFlip: return (Mathf.Abs(m.Flips) > 2 ? "triple " : "double ") + (m.Flips > 0 ? "backflip" : "frontflip");
                case Kind.Bars: return often + "barspin";
                case Kind.Whip: return often + "tailwhip";
                case Kind.Super: return "superman";
                case Kind.Grind: return "grind";
                case Kind.Rainbow: return "rainbow grind";
                case Kind.Air: return "big air";
                default: return m.Turns * 180 + " spin";
            }
        }

        public void Reset()
        {
            for (int p = 0; p < 2; p++) { lines[p].Clear(); said[p] = null; pop[p] = shown[p] = bump[p] = combo[p] = 0f; }
            spot = 9f;
        }

        void Say(int who, string what, Color c, float how = 1.1f) { said[who] = what; saidColor[who] = c; pop[who] = how; }

        public void Happen(Game game, in Moment m)
        {
            switch (m.What)
            {
                case Happening.Launch: if (game.R[m.Who].Combo == false) lines[m.Who].Clear(); break;
                case Happening.Trick:
                    if (game.R[m.Who].Times <= 1 && lines[m.Who].Count > 0 && lines[m.Who][0].Age > 3f && !game.R[m.Who].Combo) lines[m.Who].Clear();
                    lines[m.Who].Insert(0, new Line { Text = Name(m), Much = m.Much, Gold = m.Gold });
                    if (lines[m.Who].Count > 6) lines[m.Who].RemoveAt(6);
                    combo[m.Who] = 1f;
                    break;
                case Happening.Sloppy: Say(m.Who, "sloppy...", Red, 0.8f); break;
                case Happening.Bank:
                    lines[m.Who].Clear();
                    bump[m.Who] = 1f;
                    Say(m.Who, (m.Much >= 6000 ? "Unreal! +" : m.Much >= 2500 ? "Huge! +" : "+") + Points(m.Much), m.Much >= 2500 ? Red : Pen, m.Much >= 2500 ? 1.7f : 1.1f);
                    break;
                case Happening.Crash:
                    lines[m.Who].Clear();
                    Say(m.Who, m.Much > 0 ? "Ouch! -" + Points(m.Much) : "Ouch!", Red, 1.4f);
                    break;
                case Happening.Knock:
                    Say(m.Who, m.Much > 0 ? "Mine! +" + Points(m.Much) : "Out of the way!", Pen, 1.4f);
                    if (m.Much > 0) bump[m.Who] = 1f;
                    Say(1 - m.Who, "Hey!!", Red, 1.4f);
                    break;
                case Happening.Hot: spot = 0f; named = (Spot)m.Much; break;
                case Happening.Time:
                    for (int p = 0; p < 2; p++) if (game.R[p].Combo || game.R[p].State == State.Air) Say(p, "Last one. Land it!", Red, 2f);
                    break;
            }
        }

        static string Points(int v) => v.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        public void Update(Game game, float dt)
        {
            time += dt; spot += dt; over = game.Over ? over + dt : 0f;
            for (int p = 0; p < 2; p++)
            {
                pop[p] = Mathf.MoveTowards(pop[p], 0f, dt); bump[p] = Mathf.MoveTowards(bump[p], 0f, dt * 2f); combo[p] = Mathf.MoveTowards(combo[p], 0f, dt * 4f);
                shown[p] = Mathf.MoveTowards(shown[p], game.R[p].Score, dt * Mathf.Max(400f, Mathf.Abs(game.R[p].Score - shown[p]) * 6f));
                foreach (var l in lines[p]) l.Age += dt;
            }
        }

        static void Hand(float x, float y, float w, float h, string what, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter) => UI.Hand(new Rect(x, y, w, h), what, size, c, UI.Alpha(Paper, 0.95f), align, Mathf.Clamp(size * 0.09f, 3f, 6f));

        public void Draw(Game game, BmxView view, bool open)
        {
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                GUI.BeginGroup(r); // so that nothing of one player's reaches into the other's half
                Page(game, view.Eye(p), p, r.width, open);
                GUI.EndGroup();
            }
            if (GameManager.LocalPlayer < 0) Rings();
            if (open) Scores(game);
        }

        /// <summary>Two pages next to each other, held together by a wire.</summary>
        static void Rings()
        {
            float mid = UI.W / 2f;
            UI.Fill(new Rect(mid - 19f, 0f, 38f, UI.H), new Color(0.90f, 0.89f, 0.85f));
            UI.Fill(new Rect(mid - 1f, 0f, 2f, UI.H), new Color(0.60f, 0.59f, 0.57f));
            for (float y = 18f; y < UI.H; y += 45f)
            {
                for (int k = -1; k <= 1; k += 2) UI.Circle(new Vector2(mid + k * 11f, y), 6f, new Color(0.30f, 0.30f, 0.34f));
                UI.Fill(new Rect(mid - 11f, y - 4f, 22f, 3f), new Color(0.72f, 0.74f, 0.80f));
                UI.Fill(new Rect(mid - 11f, y + 1f, 22f, 3f), new Color(0.52f, 0.54f, 0.60f));
            }
        }

        void Scores(Game game)
        {
            float mid = UI.W / 2f;
            const float y = 142f, wide = 230f, high = 62f;
            for (int p = 0; p < 2; p++)
            {
                float x = p == 0 ? mid - wide - 26f : mid + 26f;
                string what = Points(Mathf.RoundToInt(shown[p]));
                int size = Mathf.RoundToInt(50f * (1f + 0.22f * bump[p]));
                Hand(x, y, wide, high, what, size, Own(p));
                UI.Image(new Rect(x + 34f, y + high - 12f, wide - 68f, 20f), BmxMarks.Under, Own(p));
                if (game.Leader == p) UI.Image(new Rect(x - 4f, y - 14f, wide + 8f, high + 34f), BmxMarks.Loop, UI.Alpha(Own(p), 0.85f)); // whoever is ahead is ringed
            }
            if (game.Sudden && !game.Over) Hand(mid - 400f, y + high + 20f, 800f, 52f, "Level! Next points win", 44, UI.Alpha(Red, 0.6f + 0.4f * UI.Pulse(8f)));
            else if (game.Hot != Spot.None && !game.Over)
            {
                float a = game.HotLeft < 3f ? 0.4f + 0.6f * UI.Pulse(12f) : 1f;
                string what = Name(game.Hot) + " x2";
                float w = UI.MeasureHand(what, 38) + 56f;
                UI.Fill(new Rect(mid - w / 2f, y + high + 24f, w, 46f), UI.Alpha(Paper, 0.9f));
                UI.Image(new Rect(mid - w / 2f, y + high + 24f, w, 46f), BmxMarks.Swipe, UI.Alpha(Marker, Marker.a * a));
                Hand(mid - w / 2f, y + high + 22f, w, 48f, what, 38, Pen);
            }
        }

        void Page(Game game, Camera eye, int p, float w, bool open)
        {
            ref var r = ref game.R[p];
            float cx = w / 2f, big = w < 1200f ? 0.82f : 1f;
            if (!open) return;
            if (game.Over && game.Winner >= 0) { Mark(game.Winner == p, cx); return; }
            Where(game, eye, p, w);
            Combo(r, p, w);

            if (pop[p] > 0f && !string.IsNullOrEmpty(said[p])) Hand(cx - 460f, UI.H * 0.29f, 920f, 100f, said[p], Mathf.RoundToInt(90f * big * (1f + 0.25f * Mathf.Clamp01(pop[p] - 0.9f))), UI.Alpha(saidColor[p], Mathf.Clamp01(pop[p] / 0.3f)));
            else if (spot < 2.6f && named != Spot.None)
            {
                float a = Mathf.Clamp01(spot * 5f) * Mathf.Clamp01((2.6f - spot) * 2f);
                string what = Name(named) + "!";
                int size = Mathf.RoundToInt(78f * big);
                float wide = UI.MeasureHand(what, size) + 70f;
                UI.Image(new Rect(cx - wide / 2f, UI.H * 0.29f + 8f, wide, 80f * big), BmxMarks.Swipe, UI.Alpha(Marker, Marker.a * a));
                Hand(cx - 460f, UI.H * 0.29f, 920f, 90f * big, what, size, UI.Alpha(Pen, a));
                Hand(cx - 460f, UI.H * 0.29f + 88f * big, 920f, 44f, "tricks there count double", 36, UI.Alpha(Pen, a));
            }
            if (game.Left > Rules.Seconds - 7f && r.State == State.Ride && !r.Combo)
            {
                float a = Mathf.Clamp01(game.Left - (Rules.Seconds - 7f));
                Hand(cx - 460f, UI.H - 122f, 920f, 40f, "It pedals by itself. Crouch on the way up,", 34, UI.Alpha(Pen, a));
                Hand(cx - 460f, UI.H - 84f, 920f, 40f, "let go at the top, do tricks, land!", 34, UI.Alpha(Pen, a));
            }
        }

        /// <summary>The teacher has seen it.</summary>
        void Mark(bool won, float cx)
        {
            float enter = Mathf.SmoothStep(1.6f, 1f, Mathf.Clamp01((over - 0.35f) * 4f)), a = Mathf.Clamp01((over - 0.35f) * 5f);
            if (a <= 0f) return;
            if (won) UI.Image(new Rect(cx - 210f * enter, UI.H * 0.44f - 165f * enter, 420f * enter, 330f * enter), BmxMarks.Loop, UI.Alpha(Red, a));
            Hand(cx - 460f, UI.H * 0.44f - 150f, 920f, 300f, won ? "A+" : "See me.", Mathf.RoundToInt((won ? 230f : 130f) * enter), UI.Alpha(Red, a));
            if (!won) UI.Image(new Rect(cx - 190f, UI.H * 0.44f + 62f, 380f, 34f), BmxMarks.Under, UI.Alpha(Red, a));
        }

        /// <summary>What isn't theirs yet: the tricks, times how many, and the line that runs out while they ride on.</summary>
        void Combo(in Rider r, int p, float w)
        {
            float cx = w / 2f, y = UI.H - 150f;
            if (r.State == State.Air && r.AirLong > 0.7f)
            {
                // How much of the flight is left
                const float wide = 320f, high = 34f;
                float left = 1f - Mathf.Clamp01(r.AirTime / r.AirLong);
                bool late = r.AirLong - r.AirTime < 0.4f, busy = r.Trick != Trick.None || Mathf.Abs(r.SpinV) > 200f || Mathf.Abs(r.FlipV) > 200f;
                var at = new Rect(cx - wide / 2f, y + 88f, wide, high);
                UI.Fill(new Rect(at.x + 5f, at.y + 4f, wide - 10f, high - 8f), UI.Alpha(Paper, 0.9f));
                GUI.BeginGroup(new Rect(at.x + 7f, at.y, (wide - 14f) * left, high));
                UI.Fill(new Rect(0f, 6f, wide, high - 12f), late ? busy ? Rose : Mint : new Color(0.62f, 0.78f, 1f, 0.55f));
                UI.Image(new Rect(0f, 5f, wide, high - 10f), BmxMarks.Hatch, late && busy ? Red : Pen);
                GUI.EndGroup();
                UI.Image(at, BmxMarks.Box, Pen);
            }
            if (!r.Combo) return;
            string sum = Points(Mathf.RoundToInt(r.Pot)), times = r.Times > 1 ? "x" + r.Times : "";
            int size = Mathf.RoundToInt(74f * (1f + 0.25f * combo[p]));
            float a = UI.MeasureHand(sum, 74), b = times == "" ? 0f : UI.MeasureHand(times, 74) + 26f, all = a + b;
            Hand(cx - all / 2f - 60f, y - 10f, a + 120f, 84f, sum, size, Pen);
            if (times != "") Hand(cx + all / 2f - b - 47f, y - 10f, b + 120f, 84f, times, size, Red);
            if (r.Linking && r.State == State.Ride)
            {
                // Rubbed out from both ends
                float left = Mathf.Clamp01(r.LinkLeft / Rules.Link), wide = all + 60f;
                GUI.BeginGroup(new Rect(cx - wide / 2f * left, y + 66f, wide * left, 24f));
                UI.Image(new Rect(-wide / 2f * (1f - left), 0f, wide, 24f), BmxMarks.Under, new Color(0.10f, 0.55f, 0.25f));
                GUI.EndGroup();
            }
            for (int i = 0; i < lines[p].Count; i++)
            {
                var l = lines[p][i];
                float fade = 1f - i * 0.13f, enter = Mathf.Clamp01(l.Age * 8f), at = y - 52f - i * 40f - 10f * (1f - enter);
                string what = l.Text + "  " + Points(l.Much) + (l.Gold ? "  x2" : "");
                int big = i == 0 ? 42 : 36;
                if (l.Gold) { float wide = UI.MeasureHand(what, big) + 40f; UI.Image(new Rect(cx - wide / 2f, at + 4f, wide, 36f), BmxMarks.Swipe, UI.Alpha(Marker, Marker.a * fade * enter)); }
                Hand(cx - 400f, at, 800f, 44f, what, big, UI.Alpha(Pen, fade * enter));
            }
        }

        /// <summary>An arrow to the gold spot when it's out of the picture, and a mark over the rival.</summary>
        static void Where(Game game, Camera eye, int p, float w)
        {
            float left = eye.rect.x * UI.W;
            if (game.Hot != Spot.None)
            {
                var to = Park.Middle(game.Hot) + Vector3.up * 1.5f;
                var local = eye.transform.InverseTransformPoint(to);
                float x = eye.WorldToScreenPoint(to).x / UI.Scale - left;
                if (local.z < 0.5f || x < 40f || x > w - 40f)
                {
                    bool right = local.x > 0f;
                    float nudge = 10f * UI.Pulse(7f), ax = right ? w - 128f + nudge : 128f - nudge, y = UI.H * 0.46f;
                    UI.Image(new Rect(ax - 62f, y - 38f, 124f, 76f), BmxMarks.Swipe, Marker);
                    var arrow = new Rect(right ? ax - 56f : ax + 56f, y - 34f, right ? 112f : -112f, 68f); // the other way round it points left
                    UI.Image(arrow, BmxMarks.Arrow, Pen);
                }
            }
            ref var o = ref game.R[1 - p];
            var at = eye.WorldToScreenPoint(o.Pos + Vector3.up * 2.15f);
            if (at.z < 4f) return;
            var mark = new Vector2(at.x / UI.Scale - left, (Screen.height - at.y) / UI.Scale);
            if (mark.x < 20f || mark.x > w - 20f || mark.y < 270f || mark.y > UI.H - 220f) return;
            int worth = o.Worth;
            if (worth > 0) Hand(mark.x - 110f, mark.y - 58f, 220f, 38f, Points(worth), 34, Own(1 - p)); // worth ramming
            Hand(mark.x - 24f, mark.y - 30f, 48f, 34f, "v", 36, Own(1 - p));
        }
    }

    /// <summary>Marks made by hand: a line under something, a ring round it, and so on. White, to be tinted.</summary>
    public static class BmxMarks
    {
        static Texture2D under, loop, box, swipe, hatch, arrow;

        public static Texture2D Under => under != null ? under : under = Pen(256, 24, 2.1f, t => new Vector2(0.03f + 0.94f * t, 0.72f - 0.10f * Mathf.Sin(t * 5f)), t => new Vector2(0.95f - 0.85f * t, 0.28f + 0.10f * Mathf.Sin(t * 6f + 1f)));
        public static Texture2D Loop => loop != null ? loop : loop = Pen(256, 128, 2.2f, t => { float a = 0.9f + t * 7.1f; return new Vector2(0.5f + (0.445f + 0.025f * t) * Mathf.Sin(a), 0.5f + (0.37f + 0.075f * t) * Mathf.Cos(a)); });
        public static Texture2D Box => box != null ? box : box = Pen(256, 28, 1.7f, t => new Vector2(0.01f + 0.98f * t, 0.88f - 0.05f * Mathf.Sin(t * 9f)), t => new Vector2(0.01f + 0.98f * t, 0.12f + 0.05f * Mathf.Sin(t * 8f)), t => new Vector2(0.018f, t), t => new Vector2(0.982f, 1f - t));
        public static Texture2D Arrow => arrow != null ? arrow : arrow = Pen(128, 80, 3.4f, t => new Vector2(0.06f + 0.86f * t, 0.5f + 0.09f * Mathf.Sin(t * 6f) * (1f - t)), t => new Vector2(0.92f - 0.30f * t, 0.5f + 0.36f * t), t => new Vector2(0.92f - 0.27f * t, 0.5f - 0.38f * t));
        public static Texture2D Hatch => hatch != null ? hatch : hatch = Fill(256, 24, (x, y) => { float d = Mathf.Abs(Mathf.Repeat(x * 34f + y * 1.3f + 0.12f * Mathf.Sin(x * 60f), 1f) - 0.5f) * 7.5f; return Mathf.Clamp01(2f - d) * 0.8f; });
        /// <summary>One stroke of a highlighter, darker where it starts and ends.</summary>
        public static Texture2D Swipe => swipe != null ? swipe : swipe = Fill(256, 48, (x, y) =>
        {
            float ragged = 0.010f + 0.012f * Mathf.Sin(y * 23f) + 0.008f * Mathf.Sin(y * 61f), top = 0.10f + 0.03f * Mathf.Sin(x * 9f), end = Mathf.Min(x - ragged, 1f - x - ragged) * 256f, side = Mathf.Min(y - top, 1f - y - 0.16f + top) * 48f;
            return Mathf.Clamp01(Mathf.Min(end, side)) * (0.86f + 0.14f * Mathf.Clamp01(1f - end / 9f) - 0.10f * Mathf.Sin(y * 40f) * Mathf.Sin(y * 40f));
        });

        static Texture2D Fill(int w, int h, System.Func<float, float, float> alpha)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var c = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) c[y * w + x] = new Color(1f, 1f, 1f, alpha((x + 0.5f) / w, (y + 0.5f) / h));
            t.SetPixels(c);
            t.Apply();
            return t;
        }

        /// <summary>Strokes of a pen, from 0 to 1 along each.</summary>
        static Texture2D Pen(int w, int h, float thick, params System.Func<float, Vector2>[] strokes)
        {
            const int n = 28;
            var p = new List<Vector2[]>();
            foreach (var f in strokes) { var one = new Vector2[n + 1]; for (int i = 0; i <= n; i++) one[i] = Vector2.Scale(f(i / (float)n), new Vector2(w, h)); p.Add(one); }
            return Fill(w, h, (x, y) =>
            {
                var at = new Vector2(x * w, y * h);
                float best = 99f;
                foreach (var one in p) for (int i = 1; i <= n; i++)
                {
                    Vector2 a = one[i - 1], d = one[i] - a;
                    float k = Mathf.Clamp01(Vector2.Dot(at - a, d) / Mathf.Max(1e-4f, d.sqrMagnitude));
                    best = Mathf.Min(best, (at - a - d * k).magnitude);
                }
                return Mathf.Clamp01(thick * 0.5f + 0.5f - best + 0.12f * Mathf.Sin(x * 47f));
            });
        }
    }
}
