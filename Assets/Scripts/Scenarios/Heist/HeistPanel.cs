using System;
using System.Collections.Generic;
using UnityEngine;

namespace Robbery
{
    /// <summary>What Heist's HUD is made of: the alarm panel from the guard's office. Painted steel, windows with a bulb behind them, push buttons and a clock in red bars.</summary>
    public static class HeistPanel
    {
        public static readonly Color Cream = new Color(0.94f, 0.9f, 0.8f), Ink = new Color(0.133f, 0.145f, 0.122f), Unlit = new Color(0.224f, 0.267f, 0.247f), Faded = new Color(0.765f, 0.796f, 0.749f), Hole = new Color(0.08f, 0.1f, 0.095f),
            Red = new Color(1f, 0.318f, 0.212f), Amber = new Color(1f, 0.71f, 0.18f), Green = new Color(0.208f, 0.84f, 0.498f), White = new Color(0.914f, 0.875f, 0.765f);

        // ---------------------------------------------------------------- pictures, made once

        enum Shape { Steel, Plate, Ring, Bar, Dot, Cone, Arrow, Chevron, Dial, DialEnd, Needle, Screw, Icon, Digit }
        static readonly Dictionary<(Shape, int), Texture2D> made = new Dictionary<(Shape, int), Texture2D>();

        /// <summary>at: x from the left and y from the top, in dots.</summary>
        static Texture2D New(Shape shape, int kind, int w, int h, Func<float, float, Color> at)
        {
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = at(x + 0.5f, h - y - 0.5f);
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(px);
            t.Apply();
            return made[(shape, kind)] = t;
        }
        static bool Has(Shape shape, int kind, out Texture2D t) => made.TryGetValue((shape, kind), out t) && t != null;
        /// <summary>White, for whoever draws it to say in which colour. at: how far inside it a spot is, in dots.</summary>
        static Texture2D Mask(Shape shape, int kind, int w, int h, Func<Vector2, float> at) =>
            Has(shape, kind, out var t) ? t : New(shape, kind, w, h, (x, y) => new Color(1f, 1f, 1f, Mathf.Clamp01(at(new Vector2(x, y)) + 0.5f)));

        /// <summary>How far a spot is from a line between two others.</summary>
        static float Off(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 way = b - a, to = p - a;
            return (to - way * Mathf.Clamp01(Vector2.Dot(to, way) / Mathf.Max(way.sqrMagnitude, 1e-6f))).magnitude;
        }
        /// <summary>How deep inside a shape with straight sides, or below 0 how far outside.</summary>
        static float Inside(Vector2 p, params Vector2[] shape)
        {
            float best = 1e9f;
            bool inside = false;
            for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++)
            {
                Vector2 a = shape[i], b = shape[j];
                best = Mathf.Min(best, Off(p, a, b));
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside ? best : -best;
        }

        static readonly Dictionary<Shape, GUIStyle> slices = new Dictionary<Shape, GUIStyle>();
        const int Round = 12;
        /// <summary>A sheet with round corners, lit from above, with a bright edge on top and a dark one below.</summary>
        static GUIStyle Sheet(Shape shape, Color top, Color middle, Color bottom, float shine)
        {
            if (slices.TryGetValue(shape, out var s) && s.normal.background != null) return s;
            const int w = 48, h = 160;
            s = new GUIStyle { border = new RectOffset(Round + 2, Round + 2, Round + 2, Round + 2) };
            s.normal.background = New(shape, 0, w, h, (x, y) =>
            {
                var from = new Vector2(x - Mathf.Clamp(x, Round, w - Round), y - Mathf.Clamp(y, Round, h - Round));
                float k = y / h, deep = Round - from.magnitude, down = from.y / Mathf.Max(from.magnitude, 1f); // -1 on the upper edge, 1 on the lower
                var c = k < 0.5f ? Color.Lerp(top, middle, k * 2f) : Color.Lerp(middle, bottom, k * 2f - 1f);
                if (down < 0f) c = Color.Lerp(c, Color.white, -down * shine * Mathf.Clamp01(2.5f - deep));
                else c = Color.Lerp(c, Color.black, down * 0.3f * Mathf.Clamp01(3f - deep));
                c.a = Mathf.Clamp01(deep + 0.5f);
                return c;
            });
            return slices[shape] = s;
        }

        static void Put(Rect r, Texture t, Color c, bool flip = false)
        {
            if (c.a <= 0.003f || r.width <= 0f || r.height <= 0f) return;
            var was = GUI.color; GUI.color = c;
            GUI.DrawTextureWithTexCoords(r, t, flip ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f));
            GUI.color = was;
        }

        /// <summary>The same, turned clockwise round a spot.</summary>
        static void Turned(Vector2 at, float angle, Rect r, Texture t, Color c)
        {
            var was = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, was.MultiplyPoint3x4(at)); // it wants real pixels
            Put(r, t, c);
            GUI.matrix = was;
        }

        static void Sheet(Rect r, GUIStyle s, Color tint)
        {
            if (Event.current.type != EventType.Repaint) return;
            var was = GUI.color; GUI.color = tint;
            s.Draw(r, false, false, false, false);
            GUI.color = was;
        }
        static Color Dim(float dim, float a) => new Color(dim, dim, dim, a);

        // ---------------------------------------------------------------- what it's built of

        /// <summary>dim: 1, or less when there's no light on it.</summary>
        public static void Steel(Rect r, float a = 1f, float dim = 1f)
        {
            UI.Glow(new Rect(r.x - 30f, r.y - 24f, r.width + 60f, r.height + 60f), new Color(0f, 0f, 0f, 0.35f * a));
            Sheet(r, Sheet(Shape.Steel, new Color(0.4f, 0.475f, 0.44f), new Color(0.325f, 0.392f, 0.365f), new Color(0.255f, 0.31f, 0.286f), 0.35f), Dim(dim, a));
        }

        /// <summary>An engraved cream plate.</summary>
        public static void Plate(Rect r, float a = 1f)
        {
            UI.Panel(new Rect(r.x - 1f, r.y + 3f, r.width + 2f, r.height + 1f), new Color(0f, 0f, 0f, 0.4f * a), true);
            Sheet(r, Sheet(Shape.Plate, new Color(0.945f, 0.91f, 0.81f), new Color(0.905f, 0.865f, 0.74f), new Color(0.86f, 0.81f, 0.66f), 0.8f), new Color(1f, 1f, 1f, a));
        }

        /// <summary>A dark hollow in the steel.</summary>
        public static void Well(Rect r)
        {
            UI.Panel(new Rect(r.x, r.y + 1.5f, r.width, r.height), new Color(1f, 1f, 1f, 0.22f), true);
            UI.Panel(r, Hole, true);
        }

        public static void Screw(Vector2 at, float turn, float dim)
        {
            UI.Circle(at + new Vector2(0f, 1.5f), 9.5f, new Color(0f, 0f, 0f, 0.4f));
            UI.Circle(at, 9f, new Color(0.66f * dim, 0.71f * dim, 0.675f * dim));
            UI.Circle(at - new Vector2(1.5f, 1.5f), 5.5f, new Color(1f, 1f, 1f, 0.25f * dim));
            Turned(at, turn, new Rect(at.x - 7f, at.y - 2f, 14f, 4f), Mask(Shape.Bar, 0, 56, 16, p => 5f - Off(p, new Vector2(7f, 8f), new Vector2(49f, 8f))), new Color(0.2f, 0.24f, 0.22f));
        }

        /// <summary>A window with a bulb behind it. on: 0 to 1. glow: how far its light goes.</summary>
        public static void Lit(Rect r, string text, int size, Color c, float on = 1f, float a = 1f, float glow = 26f)
        {
            on = Mathf.Clamp01(on);
            if (on > 0f && glow > 0f) UI.Glow(new Rect(r.x - glow, r.y - glow, r.width + glow * 2f, r.height + glow * 2f), UI.Alpha(c, 0.6f * on * a));
            UI.Panel(r, UI.Alpha(Color.Lerp(Unlit, c, on), a), true);
            if (on > 0f)
            {
                var pale = Color.Lerp(c, Color.white, 0.62f);
                UI.Glow(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, r.height - 2f), UI.Alpha(pale, 0.9f * on * a));
                UI.Fill(new Rect(r.x + 5f, r.y + 1f, r.width - 10f, 1.5f), new Color(1f, 1f, 1f, 0.45f * on * a));
            }
            else UI.Fill(new Rect(r.x + 4f, r.y, r.width - 8f, 2f), new Color(0f, 0f, 0f, 0.3f * a));
            if (text != null) Write(r, text, size, UI.Alpha(on > 0.4f ? On(c) : Faded, a));
        }

        /// <summary>What can be read on a window that's lit in that colour.</summary>
        public static Color On(Color c) => new Color(c.r * 0.16f, c.g * 0.13f, c.b * 0.08f);

        /// <summary>A small round bulb.</summary>
        public static void Bulb(Vector2 at, float radius, bool on)
        {
            if (on) UI.Glow(at, radius * 2.1f, new Color(1f, 0.96f, 0.84f, 0.65f));
            UI.Circle(at, radius, on ? White : Unlit);
            if (on) UI.Glow(at, radius, Color.white);
        }

        /// <summary>A line that gets smaller if it has to, to stay inside r.</summary>
        public static void Write(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter) => UI.Sign(r, text, Fit(text, r.width - 4f, size), c, align);
        static int Fit(string text, float width, int size)
        {
            float wide = UI.MeasureSign(text, size);
            return wide <= width ? size : Mathf.Max(9, Mathf.FloorToInt(size * width / wide));
        }

        // ---------------------------------------------------------------- the clock

        const string Bars = "abcdefg";
        static readonly string[] Lights = { "abcdef", "bc", "abged", "abgcd", "fgbc", "afgcd", "afgedc", "abc", "abcdefg", "abcdfg" };
        static readonly float[][] Outline =
        {
            new float[] { 10, 5, 46, 5, 38, 14, 18, 14 }, new float[] { 50, 9, 50, 46, 45, 50, 41, 45, 41, 18 }, new float[] { 50, 91, 50, 54, 45, 50, 41, 55, 41, 82 }, new float[] { 10, 95, 46, 95, 38, 86, 18, 86 },
            new float[] { 6, 91, 6, 54, 11, 50, 15, 55, 15, 82 }, new float[] { 6, 9, 6, 46, 11, 50, 15, 45, 15, 18 }, new float[] { 15, 50, 20, 45, 36, 45, 41, 50, 36, 55, 20, 55 },
        };
        /// <summary>One digit in lit bars; 10: all that aren't, which goes under it.</summary>
        static Texture2D Digit(int n)
        {
            if (Has(Shape.Digit, n, out var t)) return t;
            const float k = 1.6f; // dots for each of the numbers above
            var bars = new List<Vector2[]>();
            for (int i = 0; i < Bars.Length; i++)
            {
                if (n < 10 && Lights[n].IndexOf(Bars[i]) < 0) continue;
                var o = Outline[i];
                var shape = new Vector2[o.Length / 2];
                for (int j = 0; j < shape.Length; j++) shape[j] = new Vector2(o[j * 2], o[j * 2 + 1]) * k;
                bars.Add(shape);
            }
            return Mask(Shape.Digit, n, Mathf.RoundToInt(56 * k), Mathf.RoundToInt(100 * k), p => { float best = -9f; foreach (var b in bars) best = Mathf.Max(best, Inside(p, b)); return best; });
        }

        /// <summary>A number, or minutes and seconds, `high` tall, round the middle of a place. off: the bars that aren't lit.</summary>
        public static void Digits(Vector2 mid, float high, string text, Color on, Color off)
        {
            float k = high / 100f, wide = -4f;
            foreach (char c in text) wide += c == ':' ? 20f : 60f;
            float x = mid.x - wide * k / 2f, y = mid.y - high / 2f;
            foreach (char c in text)
            {
                if (c == ':')
                {
                    for (int i = 0; i < 2; i++) UI.Circle(new Vector2(x + 8f * k, y + (33f + i * 34f) * k), 5.5f * k, on);
                    x += 20f * k;
                    continue;
                }
                var r = new Rect(x, y, 56f * k, high);
                Put(r, Digit(10), off);
                Put(r, Digit(c - '0'), on);
                x += 60f * k;
            }
        }

        // ---------------------------------------------------------------- push buttons

        public enum Icon { Slide, Smoke, Power, Sneak, Dart, Lunge, Grilles, Cameras }
        /// <summary>The strokes of each, on 48 by 48: a circle (middle and radius), or a line from spot to spot.</summary>
        static readonly float[][][] Strokes =
        {
            new[] { new float[] { 35, 13, 5 }, new float[] { 31, 20, 20, 30, 5, 38 }, new float[] { 20, 30, 35, 38 }, new float[] { 27, 23, 39, 27 } },
            new[] { new float[] { 19, 28, 33, 28, 33, 44, 19, 44, 19, 28 }, new float[] { 23, 28, 23, 23, 29, 23 }, new float[] { 16, 13, 7 }, new float[] { 28, 10, 8 }, new float[] { 38, 16, 5 } },
            new[] { new float[] { 27, 4, 11, 27, 22, 27, 19, 44, 37, 19, 25, 19, 27, 4 } },
            new[] { new float[] { 31, 11, 5 }, new float[] { 27, 17, 18, 27, 30, 32, 24, 43 }, new float[] { 18, 27, 10, 36, 5, 43 }, new float[] { 24, 20, 36, 26 } },
            new[] { new float[] { 12, 24, 32, 24 }, new float[] { 32, 18, 45, 24, 32, 30, 32, 18 }, new float[] { 6, 16, 12, 24, 6, 32 }, new float[] { 13, 16, 19, 24, 13, 32 } },
            new[] { new float[] { 36, 11, 5 }, new float[] { 31, 17, 20, 26, 5, 23 }, new float[] { 20, 26, 27, 35, 20, 44 }, new float[] { 27, 20, 43, 26 } },
            new[] { new float[] { 6, 6, 42, 6 }, new float[] { 12, 6, 12, 42 }, new float[] { 20, 6, 20, 42 }, new float[] { 28, 6, 28, 42 }, new float[] { 36, 6, 36, 42 }, new float[] { 8, 18, 40, 18 }, new float[] { 8, 30, 40, 30 } },
            new[] { new float[] { 5, 17, 33, 8, 38, 21, 10, 30, 5, 17 }, new float[] { 20, 27, 20, 40, 6, 40 }, new float[] { 38, 10, 45, 13, 42, 21 } },
        };
        static Texture2D Drawn(Icon icon)
        {
            const float k = 128f / 48f;
            return Mask(Shape.Icon, (int)icon, 128, 128, p =>
            {
                p /= k;
                float best = 1e9f;
                foreach (var s in Strokes[(int)icon])
                    if (s.Length == 3) best = Mathf.Min(best, Mathf.Abs((p - new Vector2(s[0], s[1])).magnitude - s[2]));
                    else for (int i = 2; i < s.Length; i += 2) best = Mathf.Min(best, Off(p, new Vector2(s[i - 2], s[i - 1]), new Vector2(s[i], s[i + 1])));
                return (1.9f - best) * k;
            });
        }

        /// <summary>A push button in a dark frame, with its name and key below. It fills up with light until it's ready. left: how many, or -1.</summary>
        public static void Button(Rect r, Icon icon, string name, string key, float ready, int left, bool pressed, float dim)
        {
            Well(r);
            var face = new Rect(r.x + 6f, r.y + 6f, r.width - 12f, r.height - 12f);
            ready = Mathf.Clamp01(ready);
            bool can = ready >= 0.999f;
            var c = pressed ? Amber : new Color(0.937f, 0.898f, 0.784f);
            if (can)
            {
                UI.Glow(new Rect(r.x - 14f, r.y - 14f, r.width + 28f, r.height + 28f), UI.Alpha(pressed ? Amber : new Color(1f, 0.91f, 0.67f), 0.35f));
                UI.Panel(face, c, true);
                UI.Glow(face, new Color(1f, 1f, 0.95f, 0.7f));
            }
            else
            {
                UI.Panel(face, Unlit, true);
                if (ready > 0.03f) { float up = face.height * ready; UI.Panel(new Rect(face.x, face.yMax - up, face.width, up), new Color(0.72f, 0.69f, 0.6f), true); }
            }
            UI.Fill(new Rect(face.x + 4f, face.yMax - 5f, face.width - 8f, 4f), new Color(0f, 0f, 0f, 0.16f));
            float size = Mathf.Min(face.width, face.height) * 0.68f;
            var mid = face.center;
            if (pressed) mid.y += 2f;
            Put(new Rect(mid.x - size / 2f, mid.y - size / 2f, size, size), Drawn(icon), can ? Ink : ready <= 0f ? new Color(0.5f, 0.55f, 0.52f) : new Color(0.16f, 0.18f, 0.16f));
            if (left > 0) UI.Sign(new Rect(face.xMax - 34f, face.y + 1f, 28f, 30f), left.ToString(), 28, Ink, TextAnchor.MiddleRight);
            Write(new Rect(r.x - 6f, r.yMax + 3f, r.width + 12f, 28f), name, 26, Dimmed(Cream, dim));
            Write(new Rect(r.x - 6f, r.yMax + 29f, r.width + 12f, 24f), key, 21, Dimmed(new Color(0.86f, 0.885f, 0.835f), dim));
        }
        public static Color Dimmed(Color c, float dim) => new Color(c.r * dim, c.g * dim, c.b * dim, c.a);

        // ---------------------------------------------------------------- over the view

        /// <summary>Which way something is: 0 up, 1 right, 2 down, 3 left.</summary>
        public static void Arrow(Vector2 at, float size, int way, Color c)
        {
            var t = Mask(Shape.Arrow, 0, 96, 96, p => 6.5f - Mathf.Min(Off(p, new Vector2(14f, 48f), new Vector2(80f, 48f)), Mathf.Min(Off(p, new Vector2(80f, 48f), new Vector2(54f, 22f)), Off(p, new Vector2(80f, 48f), new Vector2(54f, 74f)))));
            var r = new Rect(at.x - size / 2f, at.y - size / 2f, size, size);
            if (way == 1 || way == 3) Put(r, t, c, way == 3); else Turned(at, way == 0 ? -90f : 90f, r, t, c);
        }

        /// <summary>How much of something is done, as a ring round a place.</summary>
        public static void Ring(Vector2 mid, float radius, float done, Color c)
        {
            float wide = radius * 0.17f, side = radius + wide * 0.5f + 1f;
            var ring = Mask(Shape.Ring, 0, 256, 256, p => { float k = 128f / side; return wide * 0.5f * k - Mathf.Abs((p - new Vector2(128f, 128f)).magnitude - radius * k); });
            Put(new Rect(mid.x - side, mid.y - side, side * 2f, side * 2f), ring, new Color(0.08f, 0.1f, 0.095f, 0.7f));
            for (float a = 0f, end = Mathf.Clamp01(done) * 360f; a <= end; a += 4f) UI.Circle(mid + new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), -Mathf.Cos(a * Mathf.Deg2Rad)) * radius, wide * 0.5f, c);
        }

        /// <summary>A needle that creeps up to the red part. at: 0 to 1.</summary>
        public static void Dial(Rect r, float at)
        {
            const float w = 480f, h = 208f, far = 168f, red = 26f;
            Plate(r);
            var foot = new Vector2(w / 2f, h - 18f);
            float Turn(Vector2 p) => Mathf.Atan2(p.x - foot.x, foot.y - p.y) * Mathf.Rad2Deg; // 0 is straight up
            float Arc(Vector2 p, float from, float to, float half) { float a = Mathf.Clamp(Turn(p), from, to) * Mathf.Deg2Rad; return half - (p - foot - new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * far).magnitude; }
            Put(r, Mask(Shape.Dial, 0, (int)w, (int)h, p => Arc(p, -66f, red, 3f)), Ink);
            Put(r, Mask(Shape.DialEnd, 0, (int)w, (int)h, p => Arc(p, red, 66f, 7f)), new Color(0.886f, 0.227f, 0.122f));
            float k = r.width / w;
            var pin = new Vector2(r.x + foot.x * k, r.y + foot.y * k);
            Turned(pin, Mathf.Lerp(-60f, 60f, at), new Rect(pin.x - 4f, pin.y - far * k * 0.93f, 8f, far * k * 0.93f), Mask(Shape.Needle, 0, 16, 128, p => 4.6f - Off(p, new Vector2(8f, 5f), new Vector2(8f, 140f))), new Color(0.886f, 0.227f, 0.122f));
            UI.Circle(pin, 7f, Ink);
        }

        // ---------------------------------------------------------------- on the map

        /// <summary>What a security camera looks out over. turn: degrees clockwise from the top.</summary>
        public static void Cone(Vector2 at, float turn, float far, float half, Color c)
        {
            float tan = Mathf.Tan(half * Mathf.Deg2Rad);
            var t = Mask(Shape.Cone, 0, 128, 128, p =>
            {
                Vector2 q = p - new Vector2(64f, 128f);
                float side = (-q.y * tan - Mathf.Abs(q.x)) * Mathf.Cos(half * Mathf.Deg2Rad);
                return Mathf.Min(side, 126f - q.magnitude);
            });
            Turned(at, turn, new Rect(at.x - far / 2f, at.y - far, far, far), t, c);
        }

        /// <summary>Whoever's map it is, and which way they face.</summary>
        public static void Me(Vector2 at, float turn, float size, Color c)
        {
            Vector2 tip = new Vector2(64f, 14f), right = new Vector2(100f, 104f), notch = new Vector2(64f, 86f), left = new Vector2(28f, 104f);
            var r = new Rect(at.x - size / 2f, at.y - size / 2f, size, size);
            Turned(at, turn, r, Mask(Shape.Chevron, 0, 128, 128, p => Inside(p, tip, right, notch, left) + 11f), Color.white);
            Turned(at, turn, r, Mask(Shape.Chevron, 1, 128, 128, p => Inside(p, tip, right, notch, left)), c);
        }

        /// <summary>Something that isn't there any more.</summary>
        public static void Cross(Vector2 at, float size, Color c) =>
            Put(new Rect(at.x - size / 2f, at.y - size / 2f, size, size), Mask(Shape.Dot, 0, 64, 64, p => 5.5f - Mathf.Min(Off(p, new Vector2(9f, 9f), new Vector2(55f, 55f)), Off(p, new Vector2(55f, 9f), new Vector2(9f, 55f)))), c);
    }
}
