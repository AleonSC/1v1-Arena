using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moon
{
    /// <summary>
    /// What Moonshadow writes and draws over the picture with: ink, moons and lacquer, all in squares as large as the picture's own
    /// dots, in the lettering of the menus (see Core/Pixel.cs).
    /// </summary>
    public static class MoonInk
    {
        /// <summary>A dot of the picture, in what the UI measures in: 216 of them from top to bottom.</summary>
        public const float Dot = 5f;
        public static readonly Color Back = new Color(0.055f, 0.063f, 0.141f, 0.88f), Line = new Color(0.47f, 0.5f, 0.67f), Moonlit = new Color(0.72f, 0.82f, 1f), Gold = new Color(1f, 0.78f, 0.4f),
            Blood = new Color(0.93f, 0.25f, 0.2f), Sick = new Color(0.55f, 0.8f, 0.25f), Steel = new Color(0.86f, 0.9f, 0.96f), Dim = new Color(0.55f, 0.58f, 0.72f);

        public static float Snap(float x) => Mathf.Round(x / Dot) * Dot;

        // ---------------------------------------------------------------- pictures out of dots

        enum Shape { Stroke, Sheet, Moon, Blade, Temper, Rim, Edges }
        static readonly Dictionary<(Shape, int, int, int), Texture2D> made = new Dictionary<(Shape, int, int, int), Texture2D>();
        static readonly Color32 on = new Color32(255, 255, 255, 255);

        /// <summary>Made once, white where it's to be seen: whoever draws it says in which colour. at: x from the left, y from the top; 0 to 1.</summary>
        static Texture2D Dots(Shape shape, int w, int h, int kind, Func<int, int, float> at)
        {
            if (made.TryGetValue((shape, w, h, kind), out var t) && t != null) return t;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { var c = on; c.a = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(at(x, h - 1 - y))); px[y * w + x] = c; }
            t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(px);
            t.Apply();
            return made[(shape, w, h, kind)] = t;
        }

        /// <summary>The same number for the same place every time, 0 to 1.</summary>
        static float Luck(int x, int y)
        {
            uint n = unchecked((uint)(x * 374761393 + y * 668265263));
            n = unchecked((n ^ n >> 13) * 1274126177u);
            return ((n ^ n >> 16) & 0xffff) / 65535f;
        }

        /// <summary>The part of a picture from one side to the other, both 0 to 1, where that part is in r.</summary>
        static void Part(Rect r, Texture2D t, float from, float to, Color c)
        {
            if (to <= from || c.a <= 0f) return;
            var was = GUI.color;
            GUI.color = c;
            GUI.DrawTextureWithTexCoords(new Rect(r.x + r.width * from, r.y, r.width * (to - from), r.height), t, new Rect(from, 0f, to - from, 1f));
            GUI.color = was;
        }

        /// <summary>One pull of a wide brush from left to right: ragged where it was put down, dry where it was lifted. shown: how far it has come.</summary>
        public static void Stroke(Rect r, Color c, float shown = 1f)
        {
            // Not one for every width there is.
            int w = Mathf.Max(24, Mathf.CeilToInt(r.width / Dot / 8f) * 8), h = Mathf.Max(3, Mathf.RoundToInt(r.height / Dot));
            var t = Dots(Shape.Stroke, w, h, 0, (x, y) =>
            {
                float off = (y + 0.5f) / h * 2f - 1f, round = off * off * off * off;
                if (x < round * 7f + Luck(y, 1) * 4f) return 0f;
                float left = w - 1 - x - round * 9f - Luck(y / 2, 2) * 8f;
                if (left < 0f) return 0f;
                if ((y == 0 || y == h - 1) && Luck(x / 6, y + 3) < 0.35f) return 0f;
                float dry = Mathf.InverseLerp(w * 0.3f, 0f, left);
                return Luck(x / 9, y * 7 + 11) < dry * 0.62f ? 0f : 1f;
            });
            Part(new Rect(Snap(r.center.x - w * Dot / 2f), Snap(r.y), w * Dot, h * Dot), t, 0f, Mathf.Floor(Mathf.Clamp01(shown) * w) / w, c);
        }

        /// <summary>Ink all the way down the left of a view, as far as `right`, where the brush ran dry.</summary>
        public static void Sheet(Rect v, float right, Color c)
        {
            const int dry = 26;
            float edge = Snap(right);
            UI.Fill(new Rect(v.x, v.y, edge - v.x, v.height), c);
            int h = Mathf.RoundToInt(v.height / Dot);
            var t = Dots(Shape.Sheet, dry, h, 0, (x, y) => x < 3f + Luck(y / 3, 5) * 9f + Luck(y, 6) * 6f + (Luck(y / 7, 8) < 0.2f ? 8f : 0f) && Luck(x / 5, y * 3 + 1) > x / (float)dry * 0.8f ? 1f : 0f);
            Part(new Rect(edge, v.y, dry * Dot, v.height), t, 0f, 1f, c);
        }

        // Where the moon is darker: how far from its middle, and how large. For a radius of 1.
        static readonly Vector3[] seas = { new Vector3(-0.32f, -0.34f, 0.27f), new Vector3(0.26f, -0.12f, 0.2f), new Vector3(-0.1f, 0.4f, 0.24f), new Vector3(0.5f, 0.42f, 0.13f), new Vector3(0.36f, -0.58f, 0.11f), new Vector3(-0.62f, 0.14f, 0.12f) };

        /// <summary>A moon. full: 0 for a new one, 1 for a full one; it gets there in eight steps, from the right.</summary>
        public static void Moon(Vector2 at, float radius, float full, Color c, float dark = 0.82f)
        {
            int n = Mathf.Max(3, Mathf.RoundToInt(radius * 2f / Dot)), phase = Mathf.Clamp(Mathf.RoundToInt(full * 8f), 0, 8);
            float wide = n * Dot;
            var r = new Rect(Snap(at.x - wide / 2f), Snap(at.y - wide / 2f), wide, wide);
            var disc = Dots(Shape.Moon, n, n, 8, (x, y) => Lit(n, 8, x, y) ? 1f : 0f);
            Part(Pixel.Grow(r, Dot), disc, 0f, 1f, UI.Alpha(Pixel.Ink, c.a));
            Part(r, disc, 0f, 1f, UI.Alpha(Color.Lerp(c, Pixel.Ink, dark), c.a));
            if (phase == 0) return;
            Part(r, Dots(Shape.Moon, n, n, phase, (x, y) => Lit(n, phase, x, y) ? 1f : 0f), 0f, 1f, c);
            if (n < 9) return;
            Part(r, Dots(Shape.Moon, n, n, 10 + phase, (x, y) =>
            {
                if (!Lit(n, phase, x, y)) return 0f;
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                foreach (var s in seas) if ((u - s.x) * (u - s.x) + (v - s.y) * (v - s.y) < s.z * s.z) return 1f;
                return 0f;
            }), 0f, 1f, UI.Alpha(Color.Lerp(c, Pixel.Ink, 0.3f), c.a * 0.55f));
        }

        static bool Lit(int n, int phase, int x, int y)
        {
            float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f, out_ = 1f - v * v;
            if (u * u > out_ + 0.6f / n) return false;
            return phase >= 8 || u > (1f - phase / 4f) * Mathf.Sqrt(Mathf.Max(0f, out_));
        }

        // ---------------------------------------------------------------- lacquer and steel

        /// <summary>A plate of lacquer with its corners cut off: lighter above, a line of one dot, ink round that.</summary>
        public static void Box(Rect r, Color back, Color line)
        {
            Notched(new Rect(r.x + Dot, r.y + Dot, r.width, r.height), new Color(0f, 0f, 0f, 0.4f * back.a));
            Notched(Pixel.Grow(r, Dot), UI.Alpha(Pixel.Ink, back.a));
            var i = Pixel.Grow(r, -Dot);
            UI.Fill(i, back);
            UI.Fill(new Rect(i.x, i.y, i.width, Snap(i.height * 0.4f)), new Color(1f, 1f, 1f, 0.045f));
            UI.Fill(new Rect(i.x, r.y, i.width, Dot), line); UI.Fill(new Rect(i.x, i.yMax, i.width, Dot), line);
            UI.Fill(new Rect(r.x, i.y, Dot, i.height), line); UI.Fill(new Rect(i.xMax, i.y, Dot, i.height), line);
            foreach (var c in new[] { new Vector2(i.x, i.y), new Vector2(i.xMax - Dot, i.y), new Vector2(i.x, i.yMax - Dot), new Vector2(i.xMax - Dot, i.yMax - Dot) }) UI.Fill(new Rect(c.x, c.y, Dot, Dot), line);
        }

        static void Notched(Rect r, Color c)
        {
            UI.Fill(new Rect(r.x + Dot, r.y, r.width - Dot * 2f, Dot), c); UI.Fill(new Rect(r.x + Dot, r.yMax - Dot, r.width - Dot * 2f, Dot), c);
            UI.Fill(new Rect(r.x, r.y + Dot, r.width, r.height - Dot * 2f), c);
        }

        /// <summary>Brass on the corners of a plate.</summary>
        public static void Corners(Rect r, Color c)
        {
            const float arm = Dot * 4f;
            for (int k = 0; k < 4; k++)
            {
                bool right = k % 2 == 1, low = k > 1;
                UI.Fill(new Rect(right ? r.xMax - arm - Dot : r.x + Dot, low ? r.yMax - Dot : r.y, arm, Dot), c);
                UI.Fill(new Rect(right ? r.xMax - Dot : r.x, low ? r.yMax - arm - Dot : r.y + Dot, Dot, arm), c);
            }
        }

        // A blade that points right. Its back is above and bends up a little; its edge is below and rounds off to the point.
        static bool Steel_(int w, int h, int x, int y)
        {
            int tall = h - 1, up = x > w * 0.55f ? 0 : 1, left = w - 1 - x;
            float low = tall - 1f;
            if (left < tall * 2) low = (tall - 1f) * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(1f - (left + 0.5f) / (tall * 2f), 2f)));
            return x >= 0 && left >= 0 && y >= up && y <= up + low;
        }

        /// <summary>How much there is of something, as a drawn blade: what's gone is bare dark steel. was: how much there was a moment ago.</summary>
        public static void Blade(Rect r, float t, Color c, float was)
        {
            int w = Mathf.RoundToInt(r.width / Dot), h = Mathf.RoundToInt(r.height / Dot) + 1;
            r = new Rect(Snap(r.x), Snap(r.y), w * Dot, h * Dot);
            var steel = Dots(Shape.Blade, w, h, 0, (x, y) => Steel_(w, h, x, y) ? 1f : 0f);
            // One dot more on every side.
            Part(Pixel.Grow(r, Dot), Dots(Shape.Rim, w + 2, h + 2, 0, (x, y) => { for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++) if (Steel_(w, h, x - 1 + i, y - 1 + k)) return 1f; return 0f; }), 0f, 1f, Pixel.Ink);
            Part(r, steel, 0f, 1f, new Color(0.17f, 0.19f, 0.31f));
            float To(float v) => v <= 0f ? 0f : Mathf.Max(1f, Mathf.Round(Mathf.Clamp01(v) * w)) / w;
            float now = To(t);
            if (was > t) Part(r, steel, now, To(was), new Color(1f, 0.92f, 0.78f));
            Part(r, steel, 0f, now, c);
            // The line of its temper, in waves, and light along its back.
            Part(r, Dots(Shape.Temper, w, h, 0, (x, y) => Steel_(w, h, x, y) && !Steel_(w, h, x, y - 1) ? 1f : 0f), 0f, 1f, new Color(1f, 1f, 1f, 0.45f));
            Part(r, Dots(Shape.Temper, w, h, 1, (x, y) => Steel_(w, h, x, y) && !Steel_(w, h, x, y + (x / 3 % 3 == 0 ? 2 : 1)) ? 1f : 0f), 0f, 1f, new Color(0f, 0f, 0f, 0.3f));
        }

        /// <summary>How much of something there is: lighter above, darker below.</summary>
        public static void Bar(Rect r, float t, Color c, float was = 0f)
        {
            UI.Fill(r, new Color(0.02f, 0.02f, 0.05f, 0.9f));
            if (was > t) UI.Fill(new Rect(r.x, r.y, Snap(r.width * Mathf.Clamp01(was)), r.height), new Color(1f, 0.92f, 0.78f));
            if (t <= 0f) return;
            float wide = Mathf.Max(Dot, Snap(r.width * Mathf.Clamp01(t)));
            UI.Fill(new Rect(r.x, r.y, wide, r.height), c);
            if (r.height < Dot * 3f) return;
            UI.Fill(new Rect(r.x, r.y, wide, Dot), Color.Lerp(c, Color.white, 0.45f));
            UI.Fill(new Rect(r.x, r.yMax - Dot, wide, Dot), Color.Lerp(c, Color.black, 0.4f));
        }

        /// <summary>One square on the grid of the picture. size: in dots.</summary>
        public static void Spot(Vector2 at, int size, Color c) { float s = size * Dot; UI.Fill(new Rect(Snap(at.x - s / 2f), Snap(at.y - s / 2f), s, s), c); }

        /// <summary>A bow of squares, at so many degrees clockwise from up.</summary>
        public static void Bow(Vector2 middle, float radius, float to, float half, int size, Color c)
        {
            float step = size * Dot / radius * Mathf.Rad2Deg;
            for (float a = -half; a <= half + 0.01f; a += step)
            {
                float r = (to + a) * Mathf.Deg2Rad;
                Spot(middle + new Vector2(Mathf.Sin(r), -Mathf.Cos(r)) * radius, size, c);
            }
        }

        static readonly int[] weave = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        /// <summary>A colour that comes in from the edges, one dot thicker than the next.</summary>
        public static void Edges(Rect v, Color c)
        {
            int w = Mathf.CeilToInt(v.width / Dot), h = Mathf.CeilToInt(v.height / Dot);
            Part(new Rect(v.x, v.y, w * Dot, h * Dot), Dots(Shape.Edges, w, h, 0, (x, y) =>
            {
                float u = Mathf.Abs((x + 0.5f) / w * 2f - 1f), k = Mathf.Abs((y + 0.5f) / h * 2f - 1f);
                float much = Mathf.InverseLerp(0.76f, 1.14f, Mathf.Pow(Mathf.Pow(u, 5f) + Mathf.Pow(k, 5f), 0.2f)) * 1.25f;
                return (Mathf.Floor(much * 4f) + (much * 4f % 1f > (weave[y % 4 * 4 + x % 4] + 0.5f) / 16f ? 1f : 0f)) / 4f;
            }), 0f, 1f, c);
        }

        // ---------------------------------------------------------------- lettering

        const float Cap = 1.3f;

        /// <summary>A key or a button, from "[E]" or "E". Returns how wide it is.</summary>
        public static float Key(float x, float middle, string name, int size, bool down = false, float alpha = 1f)
        {
            string label = Plain(name);
            var r = new Rect(x, middle - size * Cap / 2f, KeyWidth(name, size), size * Cap);
            if (down) { r.y += 4f; r.height -= 4f; }
            Pixel.Key(r, label, size, UI.Alpha(Moonlit, alpha), Pixel.Ink);
            return r.width;
        }

        static string Plain(string name) => name.Replace("[", "").Replace("]", "");
        public static float KeyWidth(string name, int size) => Pixel.KeyWidth(Plain(name), size);

        /// <summary>The largest size up to `size` that a key fits in: one that was moved can have a long name.</summary>
        public static int KeySize(string name, int size, float width) => Mathf.Min(size, Mathf.FloorToInt(size * width / KeyWidth(name, size)));

        /// <summary>A key and what it does, on a stroke of ink round `middle`.</summary>
        public static void Hint(Vector2 middle, string before, string key, string after, int size, Color c, Color ink, bool down = false)
        {
            const float gap = 12f;
            float a = before.Length > 0 ? UI.MeasurePixels(before, size) + gap : 0f, k = KeyWidth(key, size), b = after.Length > 0 ? UI.MeasurePixels(after, size) + gap : 0f;
            float x = middle.x - (a + k + b) / 2f;
            Stroke(new Rect(x - 50f, middle.y - size * 0.95f, a + k + b + 100f, size * 1.9f), ink);
            if (a > 0f) Pixel.Say(new Rect(x, middle.y - size, a, size * 2f), before, size, c, TextAnchor.MiddleLeft);
            Key(x + a, middle.y, key, size, down);
            if (b > 0f) Pixel.Say(new Rect(x + a + k + gap, middle.y - size, b, size * 2f), after, size, c, TextAnchor.MiddleLeft);
        }

        /// <summary>Block capitals with a dark edge.</summary>
        public static void Write(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter)
        {
            float by = Mathf.Max(2f, size / 8f);
            for (int k = 0; k < 4; k++) UI.Blocks(new Rect(r.x + (k == 0 ? by : k == 1 ? -by : 0f), r.y + (k == 2 ? by : k == 3 ? -by : 0f), r.width, r.height), text, size, UI.Alpha(Pixel.Ink, c.a), align);
            UI.Blocks(r, text, size, c, align);
        }

        /// <summary>A headline in the middle of a view, on ink. age: for how many seconds it has been there.</summary>
        public static void Shout(Rect r, string text, int size, Color c, float age = 9f)
        {
            size = Pixel.Fitting(text, r.width - 160f, size);
            float wide = text.Length * size + size * 3.4f, tall = size * 1.9f;
            var under = new Rect(r.center.x - wide / 2f, r.center.y - tall / 2f, wide, tall);
            Stroke(under, new Color(0.03f, 0.03f, 0.09f, 0.8f), age / 0.12f);
            Stroke(new Rect(under.x + size, under.yMax - Dot * 2f, wide - size * 2f, Dot * 3f), UI.Alpha(Color.Lerp(c, Pixel.Ink, 0.25f), 0.9f), (age - 0.05f) / 0.14f);
            if (age > 0.04f) Pixel.Title(r, text, age < 0.1f ? size + Mathf.Max(2, size / 6) : size, c, Color.Lerp(c, Pixel.Ink, 0.6f));
        }
    }
}
