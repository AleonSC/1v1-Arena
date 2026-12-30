using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fold
{
    /// <summary>
    /// What Updraft writes and draws over its picture with: warm letters with a soft shadow, thin lines, and the evening getting darker
    /// towards the bottom. No panels. All of it is measured like the rest of the UI, and only while a frame is painted.
    /// </summary>
    public static class FoldPens
    {
        public static readonly Color Warm = new Color(1f, 0.957f, 0.886f), Soft = new Color(0.957f, 0.851f, 0.776f), Gold = new Color(1f, 0.816f, 0.416f), Plum = new Color(0.353f, 0.141f, 0.251f),
            Night = new Color(0.133f, 0.047f, 0.149f), Good = new Color(0.659f, 0.941f, 0.651f), Bad = new Color(1f, 0.60f, 0.52f);

        /// <summary>A player's colour, light enough to read.</summary>
        public static Color Light(int p) => Color.Lerp(Make.PlayerColors[p], Warm, 0.55f);

        // ---------------------------------------------------------------- pictures, made once

        enum Shape { Dusk, Dot, Line, Arrow, ArrowRound, Up, Gust, GustRound }
        static readonly Dictionary<(Shape, int), Texture2D> made = new Dictionary<(Shape, int), Texture2D>();

        static Texture2D Get(Shape shape, int kind = 0) => made.TryGetValue((shape, kind), out var t) && t != null ? t : Draw(shape, kind);

        // 128 dots, of which it takes 80 from its tip to its ends; 64 dots; 160 x 112, twice as fine as it is drawn.
        static readonly Vector2[] pointer = { new Vector2(64f, 24f), new Vector2(92f, 104f), new Vector2(64f, 86f), new Vector2(36f, 104f) };
        static readonly Vector2 upLeft = new Vector2(12f, 46f), upTip = new Vector2(32f, 20f), upRight = new Vector2(52f, 46f);
        const int GustWide = 160, GustHigh = 112, GustSteps = 24;
        const float GustStraight = 46f, GustRound = 13f, GustLong = GustStraight + GustRound * 1.5f * Mathf.PI;

        static Texture2D Draw(Shape shape, int kind)
        {
            switch (shape)
            {
                case Shape.Dusk: return New(shape, kind, 4, 256, (x, y) => { float k = y / 256f; return k < 0.45f ? 0.72f * k / 0.45f : Mathf.Lerp(0.72f, 1f, (k - 0.45f) / 0.55f); });
                case Shape.Dot: return New(shape, kind, 64, 64, (x, y) => 31.5f - new Vector2(x - 32f, y - 32f).magnitude);
                // One for each width, in halves, so that the soft edge is always as wide as a dot of the screen.
                case Shape.Line: return New(shape, kind, 4, 64, (x, y) => { float full = kind * 0.5f + 1f, k = y / 64f * full; return Mathf.Min(k, full - k); });
                case Shape.Arrow: return New(shape, kind, 128, 128, (x, y) => 2f - Outside(new Vector2(x, y), pointer));
                case Shape.ArrowRound: return New(shape, kind, 128, 128, (x, y) => 6.5f - Outside(new Vector2(x, y), pointer));
                case Shape.Up: return New(shape, kind, 64, 64, (x, y) => { var p = new Vector2(x, y); return 6f - Mathf.Min(Off(p, upLeft, upTip), Off(p, upTip, upRight)); });
                case Shape.GustRound: return New(shape, kind, GustWide, GustHigh, (x, y) => (8.5f - Curl(x, y).x) * 2f);
                default: return New(shape, kind, GustWide, GustHigh, (x, y) => { var c = Curl(x, y); return Mathf.Min((5.5f - c.x) * 2f, kind >= GustSteps ? 1f : (GustLong * kind / GustSteps - c.y) * 2f); });
            }
        }

        static Vector2[] curl;
        /// <summary>How far a dot is from the way a gust curls, and how far along it that is.</summary>
        static Vector2 Curl(float x, float y)
        {
            if (curl == null)
            {
                curl = new Vector2[GustWide * GustHigh];
                var way = new Vector2[14];
                way[0] = new Vector2(10f, 42f);
                for (int i = 1; i < way.Length; i++) { float a = (90f - 270f * (i - 1) / (way.Length - 2f)) * Mathf.Deg2Rad; way[i] = new Vector2(10f + GustStraight + Mathf.Cos(a) * GustRound, 29f + Mathf.Sin(a) * GustRound); }
                for (int n = 0; n < curl.Length; n++)
                {
                    var p = new Vector2(n % GustWide + 0.5f, n / GustWide + 0.5f) * 0.5f;
                    var best = new Vector2(1e9f, 0f);
                    float gone = 0f;
                    for (int i = 1; i < way.Length; i++)
                    {
                        Vector2 a = way[i - 1], to = way[i] - a;
                        float length = to.magnitude, k = Mathf.Clamp01(Vector2.Dot(p - a, to) / (length * length)), off = (p - a - to * k).magnitude;
                        if (off < best.x) best = new Vector2(off, gone + k * length);
                        gone += length;
                    }
                    curl[n] = best;
                }
            }
            return curl[(int)y * GustWide + (int)x];
        }

        /// <summary>White where it's to be seen: whoever draws it says in which colour. at: x from the left, y from the top, in dots.</summary>
        static Texture2D New(Shape shape, int kind, int w, int h, Func<float, float, float> at)
        {
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(at(x + 0.5f, h - y - 0.5f))));
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(px);
            t.Apply();
            return made[(shape, kind)] = t;
        }

        /// <summary>How far a spot is from a line between two others.</summary>
        public static float Off(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 way = b - a, to = p - a;
            return (to - way * Mathf.Clamp01(Vector2.Dot(to, way) / Mathf.Max(way.sqrMagnitude, 1e-6f))).magnitude;
        }

        /// <summary>How far a spot is from the edge of a shape: less than 0 inside it.</summary>
        public static float Outside(Vector2 p, Vector2[] shape)
        {
            float best = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++)
            {
                Vector2 a = shape[i], b = shape[j];
                best = Mathf.Min(best, Off(p, a, b));
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside ? -best : best;
        }

        static void Put(Rect r, Texture t, Rect part, Color c)
        {
            if (c.a <= 0.003f) return;
            var was = GUI.color;
            GUI.color = c;
            GUI.DrawTextureWithTexCoords(r, t, part);
            GUI.color = was;
        }
        static readonly Rect whole = new Rect(0f, 0f, 1f, 1f);

        /// <summary>Draws something turned clockwise around a spot.</summary>
        static void Turned(Vector2 at, float angle, Rect r, Texture t, Color c)
        {
            var was = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, at * UI.Scale); // it wants real pixels
            Put(r, t, whole, c);
            GUI.matrix = was;
        }

        // ---------------------------------------------------------------- drawing

        /// <summary>It gets darker from `high` above the bottom of the picture downwards, so that light letters can be read there.</summary>
        public static void Dusk(float high, float dark)
        {
            var t = Get(Shape.Dusk);
            Put(new Rect(0f, UI.H - high, UI.W, high), t, whole, UI.Alpha(Night, dark));
        }

        /// <summary>A bar with round ends.</summary>
        public static void Bar(Rect r, Color c)
        {
            if (r.width <= 0f) return;
            var dot = Get(Shape.Dot);
            float end = Mathf.Min(r.height, r.width) * 0.5f;
            Put(new Rect(r.x, r.y, end, r.height), dot, new Rect(0f, 0f, 0.5f, 1f), c);
            Put(new Rect(r.x + end, r.y, r.width - 2f * end, r.height), Texture2D.whiteTexture, whole, c);
            Put(new Rect(r.xMax - end, r.y, end, r.height), dot, new Rect(0.5f, 0f, 0.5f, 1f), c);
        }

        public static void Dot(Vector2 at, float r, Color c) => Put(new Rect(at.x - r, at.y - r, 2f * r, 2f * r), Get(Shape.Dot), whole, c);

        public static void Line(Vector2 a, Vector2 b, float wide, Color c)
        {
            float length = (b - a).magnitude;
            if (length < 0.01f) return;
            int kind = Mathf.Max(2, Mathf.RoundToInt(wide * 2f));
            float full = kind * 0.5f + 1f;
            Turned(a, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg, new Rect(a.x, a.y - full * 0.5f, length, full), Get(Shape.Line, kind), c);
        }

        /// <summary>A pointer with a notch in its back. angle: 0 is up, to the right from there. high: from its tip to its ends. edge: a line around it.</summary>
        public static void Arrow(Vector2 at, float high, float angle, Color c, Color edge = default)
        {
            float size = high * 128f / 80f;
            var r = new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size);
            if (edge.a > 0f) Turned(at, angle, r, Get(Shape.ArrowRound), edge);
            Turned(at, angle, r, Get(Shape.Arrow), c);
        }

        /// <summary>A small sign that points up, or somewhere else.</summary>
        public static void Point(Vector2 at, float wide, float angle, Color c)
        {
            float size = wide * 64f / 52f;
            Turned(at, angle, new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size), Get(Shape.Up), c);
        }

        /// <summary>A breath of wind that curls up at its end. full: how much of it there is, 0 to 1. Or what is behind it, a little wider.</summary>
        public static void Gust(Vector2 at, float k, float full, Color c, bool behind = false) =>
            Put(new Rect(at.x - 40f * k, at.y - 28f * k, 80f * k, 56f * k), behind ? Get(Shape.GustRound) : Get(Shape.Gust, Mathf.Clamp(Mathf.CeilToInt(full * GustSteps), 1, GustSteps)), whole, c);

        // ---------------------------------------------------------------- letters

        /// <summary>One line. shade: how dark it is behind it; 0 for what stands on something dark already.</summary>
        public static void Write(Rect r, string text, float size, Color c, TextAnchor align = TextAnchor.MiddleLeft, float shade = 1f)
        {
            if (c.a <= 0.003f || string.IsNullOrEmpty(text)) return;
            int px = Mathf.Max(8, Mathf.RoundToInt(size));
            if (shade > 0f)
            {
                float round = 1.2f + size * 0.035f;
                var dark = new Color(0.18f, 0.05f, 0.16f, 0.17f * shade * c.a);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    UI.Note(new Rect(r.x + Mathf.Cos(a) * round, r.y + Mathf.Sin(a) * round + round * 0.5f, r.width, r.height), text, px, dark, align);
                }
            }
            UI.Note(r, text, px, c, align);
        }

        /// <summary>That size, or as much smaller as it has to be to stay within a width.</summary>
        public static float Fits(string text, float width, float size)
        {
            float wide = UI.MeasureNote(text, Mathf.Max(8, Mathf.RoundToInt(size)));
            return wide <= width ? size : Mathf.Max(9f, size * width / wide);
        }

        /// <summary>A word with room between its letters, around a spot.</summary>
        public static void Wide(Vector2 mid, string text, float size, Color c, float gap = 0.12f)
        {
            int px = Mathf.Max(8, Mathf.RoundToInt(size));
            float room = size * gap, all = -room, high = size * 1.6f;
            // What a letter takes up is measured next to another one: by itself there would be some room around it.
            float pair = UI.MeasureNote("II", px), one = UI.MeasureNote("I", px), rim = 2f * one - pair;
            foreach (char l in text) all += UI.MeasureNote(l == ' ' ? "i" : l.ToString(), px) - rim + room;
            float x = mid.x - all * 0.5f;
            foreach (char l in text)
            {
                float wide = UI.MeasureNote(l == ' ' ? "i" : l.ToString(), px) - rim;
                if (l != ' ') Write(new Rect(x - size, mid.y - high * 0.5f, wide + 2f * size, high), l.ToString(), size, c, TextAnchor.MiddleCenter);
                x += wide + room;
            }
        }
    }
}
