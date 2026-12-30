using System;
using Cubes.Sim;
using UnityEngine;

namespace Cubes
{
    /// <summary>What Cube Rage writes over its picture with: the cube's own black plastic, and stickers on it.</summary>
    public static class CubeInk
    {
        public static readonly Color Plastic = new Color(0.075f, 0.08f, 0.095f, 0.94f), Rim = new Color(0.25f, 0.265f, 0.31f, 0.94f), Empty = new Color(0.19f, 0.2f, 0.235f),
            White = new Color(1f, 0.985f, 0.95f), Dark = new Color(0.09f, 0.09f, 0.11f), Pale = new Color(0.72f, 0.75f, 0.82f), Gold = new Color(1f, 0.82f, 0.2f), Green = new Color(0.16f, 0.72f, 0.34f);

        // ---------------------------------------------------------------- pictures

        static Texture2D sticker, fist;

        /// <summary>Made once. at: how light and how solid a spot is, x from the left and y from the top, 0 to 1.</summary>
        static Texture2D Made(ref Texture2D t, int size, Func<float, float, Vector2> at)
        {
            if (t != null) return t;
            t = new Texture2D(size, size, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector2 v = at((x + 0.5f) / size, 1f - (y + 0.5f) / size);
                    byte light = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(v.x));
                    px[y * size + x] = new Color32(light, light, light, (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(v.y)));
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        /// <summary>How far outside a box with round corners a spot is.</summary>
        static float Box(float x, float y, float left, float top, float right, float bottom, float round)
        {
            float dx = Mathf.Abs(x - (left + right) / 2f) - (right - left) / 2f + round, dy = Mathf.Abs(y - (top + bottom) / 2f) - (bottom - top) / 2f + round;
            return new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0f) - round;
        }

        /// <summary>One sticker, a bit lighter above.</summary>
        public static void Sticker(Rect r, Color c) => UI.Image(r, Made(ref sticker, 64, (x, y) =>
        {
            float off = Box(x, y, 0f, 0f, 1f, 1f, 0.2f);
            return new Vector2(Mathf.Lerp(1f, 0.86f, y) - (off > -0.045f ? 0.1f : 0f), 0.5f - off * 64f);
        }), c);

        /// <summary>A fist, from the front: four knuckles and a thumb across them.</summary>
        public static void Fist(Rect r, Color c) => UI.Image(r, Made(ref fist, 128, (x, y) =>
        {
            const float gap = 0.018f;
            float hand = 9f;
            for (int k = 0; k < 4; k++)
            {
                float left = 0.08f + 0.205f * k, top = k == 0 ? 0.2f : k == 3 ? 0.18f : 0.13f;
                hand = Mathf.Min(hand, Box(x, y, left + gap, top, left + 0.205f - gap, 0.62f, 0.085f));
            }
            float palm = Box(x, y, 0.1f, 0.56f, 0.88f, 0.92f, 0.13f), thumb = Box(x, y, 0.2f, 0.5f, 0.97f, 0.69f, 0.09f);
            // A line round the thumb.
            float rest = Mathf.Max(Mathf.Min(hand, palm), 0.04f - thumb);
            return new Vector2(1f, 0.5f - Mathf.Min(rest, thumb) * 128f);
        }), c);

        /// <summary>A plate of black plastic.</summary>
        public static void Plate(Rect r, float alpha = 1f) => Plate(r, Rim, alpha);
        public static void Plate(Rect r, Color rim, float alpha = 1f)
        {
            UI.Panel(new Rect(r.x, r.y + 4f, r.width, r.height), new Color(0f, 0f, 0f, 0.3f * alpha));
            UI.Panel(r, UI.Alpha(rim, rim.a * alpha));
            UI.Panel(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), UI.Alpha(Plastic, alpha));
        }

        /// <summary>The colour that can be read on another.</summary>
        static Color On(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f > 0.6f ? Dark : White;

        // ---------------------------------------------------------------- pieces

        /// <summary>A piece with its colours next to each other, or the hole it leaves. since: how long ago that changed.</summary>
        public static void Piece(Rect r, int n, bool there, float since)
        {
            var on = Puzzle.On[n];
            float each = r.width / on.Length, news = Mathf.Clamp01(1f - since / 0.45f);
            if (there && news > 0f)
            {
                float by = news * news * 5f;
                r = new Rect(r.x - by, r.y - by, r.width + by * 2f, r.height + by * 2f); each = r.width / on.Length;
            }
            for (int k = 0; k < on.Length; k++)
            {
                var c = there ? Color.Lerp(CubeLook.Stickers[on[k]], White, news) : Color.Lerp(Empty, UI.Danger, news);
                Sticker(new Rect(r.x + k * each + 0.5f, r.y, each - 1f, r.height), c);
            }
        }

        // ---------------------------------------------------------------- lettering

        /// <summary>A word with a sticker for every letter. They drop in one after the other. tile: how wide one is. age: seconds since the first.</summary>
        public static void Word(Vector2 middle, string text, float tile, Color[] colors, float age, float alpha)
        {
            float wide = 0f;
            foreach (char c in text) wide += c == ' ' ? tile * 0.45f : tile;
            float x = middle.x - wide / 2f;
            int n = 0;
            foreach (char c in text)
            {
                if (c == ' ') { x += tile * 0.45f; continue; }
                float t = Mathf.Clamp01((age - n * 0.022f) / 0.13f), a = alpha * Mathf.Clamp01(t * 3f), size = tile * Mathf.Lerp(1.7f, 1f, 1f - (1f - t) * (1f - t));
                var at = new Vector2(x + tile / 2f, middle.y + (n % 2 == 0 ? -1f : 1f) * tile * 0.035f);
                var color = colors[n % colors.Length];
                n++; x += tile;
                if (a <= 0f) continue;
                var r = new Rect(at.x - size / 2f, at.y - size / 2f, size, size);
                UI.Panel(r, UI.Alpha(Plastic, a));
                float edge = size * 0.07f;
                Sticker(new Rect(r.x + edge, r.y + edge, size - edge * 2f, size - edge * 2f), UI.Alpha(color, a));
                UI.Title(r, c.ToString(), Mathf.RoundToInt(size * 0.62f), UI.Alpha(On(color), a));
            }
        }

        /// <summary>
        /// A line with keys, "[Space] Hold on", as wide as it comes out; it's returned. Something like {7} is the colours of piece 7.
        /// Only measures if alpha is 0.
        /// </summary>
        public static float Line(float x, float middle, string text, int size, Color c, float alpha)
        {
            float from = x, high = size * 1.42f;
            int i = 0;
            while (i < text.Length)
            {
                char close = text[i] == '[' ? ']' : text[i] == '{' ? '}' : ' ';
                int end = close == ' ' ? -1 : text.IndexOf(close, i + 1);
                if (end > 0 && close == ']')
                {
                    string key = text.Substring(i + 1, end - i - 1).ToUpperInvariant();
                    float wide = Mathf.Max(high, UI.MeasureNote(key, size) + size * 0.7f);
                    var r = new Rect(x, middle - high / 2f, wide, high);
                    if (alpha > 0f)
                    {
                        UI.Panel(new Rect(r.x, r.y + 3f, r.width, r.height), new Color(0.5f, 0.51f, 0.55f, alpha), true);
                        UI.Panel(new Rect(r.x, r.y, r.width, r.height - 1f), UI.Alpha(White, alpha), true);
                        UI.Note(r, key, size, UI.Alpha(Dark, alpha), TextAnchor.MiddleCenter);
                    }
                    x += wide;
                    i = end + 1;
                }
                else if (end > 0)
                {
                    foreach (int face in Puzzle.On[int.Parse(text.Substring(i + 1, end - i - 1))])
                    {
                        if (alpha > 0f) Sticker(new Rect(x, middle - size * 0.5f, size, size), UI.Alpha(CubeLook.Stickers[face], alpha));
                        x += size + 3f;
                    }
                    i = end + 1;
                }
                else
                {
                    int next = text.IndexOfAny(marks, i + 1);
                    string plain = text.Substring(i, (next < 0 ? text.Length : next) - i);
                    // A blank at the end of a line has no width of its own.
                    string word = plain.Trim();
                    float gap = size * 0.28f;
                    if (plain[0] == ' ') x += gap * (plain.Length - plain.TrimStart().Length);
                    if (word.Length > 0)
                    {
                        float wide = UI.MeasureNote(word, size);
                        if (alpha > 0f) UI.Note(new Rect(x, middle - high / 2f, wide + 8f, high), word, size, UI.Alpha(c, alpha));
                        x += wide;
                        if (plain[plain.Length - 1] == ' ') x += gap * (plain.Length - plain.TrimEnd().Length);
                    }
                    i = next < 0 ? text.Length : next;
                }
            }
            return x - from;
        }
        static readonly char[] marks = { '[', '{' };

        /// <summary>The same on a plate of its own round a spot, and no wider than `most`.</summary>
        public static Rect Sign(Vector2 middle, string text, int size, Color c, float most, float alpha, Color? rim = null)
        {
            float wide = Line(0f, 0f, text, size, c, 0f);
            if (wide + size * 1.6f > most) { size = Mathf.Max(10, Mathf.FloorToInt(size * most / (wide + size * 1.6f))); wide = Line(0f, 0f, text, size, c, 0f); }
            var r = new Rect(middle.x - wide / 2f - size * 0.8f, middle.y - size * 1.05f, wide + size * 1.6f, size * 2.1f);
            Plate(r, rim ?? Rim, alpha);
            Line(r.x + size * 0.8f, middle.y, text, size, c, alpha);
            return r;
        }
    }
}
