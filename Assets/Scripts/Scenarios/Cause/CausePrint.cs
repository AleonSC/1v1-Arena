using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrafficStop
{
    /// <summary>
    /// What Probable Cause writes and draws over the picture with: slabs cut out of the poster, all leaning the same way, in the inks
    /// at the top of Cause.cginc and nothing else. No soft edges, no shades.
    /// </summary>
    public static class CausePrint
    {
        public static readonly Color Ink = new Color(0.043f, 0.047f, 0.102f), Night = new Color(0.082f, 0.102f, 0.220f), Dusk = new Color(0.137f, 0.169f, 0.361f),
            Pale = new Color(0.663f, 0.706f, 0.902f), PaleDark = new Color(0.361f, 0.412f, 0.690f), Cream = new Color(1f, 0.941f, 0.812f), Yellow = new Color(1f, 0.761f, 0.102f),
            Red = new Color(0.898f, 0.196f, 0.176f), RedDark = new Color(0.416f, 0.075f, 0.157f), RedPale = new Color(1f, 0.416f, 0.345f),
            Blue = new Color(0.184f, 0.420f, 1f), BlueDark = new Color(0.090f, 0.188f, 0.494f), BluePale = new Color(0.435f, 0.612f, 1f);

        /// <summary>How far a slab's upper edge is to the right of its lower one, for every unit it is tall.</summary>
        public const float Lean = 0.22f;
        /// <summary>Between two slabs in a row.</summary>
        const float Gap = 6f;

        /// <summary>A player's own ink.</summary>
        public static Color Of(int player) => player == 0 ? Red : Blue;
        /// <summary>What can be read on a slab of that colour.</summary>
        public static Color On(Color c) => c.g > 0.65f ? Ink : Cream;

        // ---------------------------------------------------------------- shapes, white, made once

        enum Shape { Corner, Edge, Up, Right, Heart, Ring, Tear }
        static readonly Dictionary<Shape, Texture2D> made = new Dictionary<Shape, Texture2D>();

        /// <summary>at: x from the left, y from the bottom, both 0 to 1.</summary>
        static Texture2D Mask(Shape shape, int w, int h, Func<float, float, float> at)
        {
            if (made.TryGetValue(shape, out var t) && t != null) return t;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(at((x + 0.5f) / w, (y + 0.5f) / h))));
            t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(px);
            t.Apply();
            return made[shape] = t;
        }

        /// <summary>The same number for the same place every time, 0 to 1.</summary>
        static float Luck(int x) { float n = Mathf.Sin(x * 12.9898f + 4.1f) * 4375.85f; return n - Mathf.Floor(n); }

        const int EdgeLong = 2048;
        /// <summary>The lower right half of a rect, torn along the cut.</summary>
        static Texture2D Corner => Mask(Shape.Corner, 64, 128, (x, y) => (x - y + (Luck(Mathf.FloorToInt(y * 40f)) - 0.5f) * 0.14f) * 48f + 0.5f);
        /// <summary>A strip of grit, for along an edge.</summary>
        static Texture2D Edge => Mask(Shape.Edge, EdgeLong, 1, (x, y) => { int k = Mathf.FloorToInt(x * EdgeLong / 3f); return Luck(k) * 0.6f + Luck(k / 4 + 900) * 0.4f > 0.5f ? 1f : 0f; });
        /// <summary>The same for as tall as the view: finer, and not as even.</summary>
        static Texture2D Tear => Mask(Shape.Tear, 512, 1024, (x, y) => (x - y + (Luck(Mathf.FloorToInt(y * 230f) + 70) - 0.5f) * 0.035f + (Luck(Mathf.FloorToInt(y * 62f) + 400) - 0.5f) * 0.05f) * 300f + 0.5f);
        static float ArrowAt(float x, float y)
        {
            float off = Mathf.Abs(x - 0.5f), head = Mathf.Min((1f - y) * 0.95f - off, y - 0.45f), stem = Mathf.Min(0.2f - off, Mathf.Min(y - 0.03f, 0.6f - y));
            return Mathf.Max(head, stem) * 128f + 0.5f;
        }
        static Texture2D ArrowUp => Mask(Shape.Up, 128, 128, ArrowAt);
        static Texture2D ArrowRight => Mask(Shape.Right, 128, 128, (x, y) => ArrowAt(y, x));
        /// <summary>Two rounds on the upper sides of a square that stands on its corner.</summary>
        static Texture2D HeartShape => Mask(Shape.Heart, 256, 256, (x, y) =>
        {
            const float size = 1.25f;
            float px = Mathf.Abs(x - 0.5f) * size, py = (y - 0.5f) * size + 0.55f, far;
            if (px + py > 1f) far = new Vector2(px - 0.25f, py - 0.75f).magnitude - 0.35355f;
            else
            {
                float along = 0.5f * Mathf.Max(px + py, 0f);
                far = Mathf.Min(new Vector2(px, py - 1f).magnitude, new Vector2(px - along, py - along).magnitude) * (px > py ? 1f : -1f);
            }
            return 0.5f - far * 256f / size;
        });
        static Texture2D RingShape => Mask(Shape.Ring, 512, 512, (x, y) => (0.018f - Mathf.Abs(new Vector2(x - 0.5f, y - 0.5f).magnitude - 0.48f)) * 512f + 0.5f);

        static void Tex(Rect r, Texture2D t, Color c, Rect part)
        {
            if (c.a <= 0f || r.width <= 0f || r.height <= 0f) return;
            var was = GUI.color; GUI.color = c;
            GUI.DrawTextureWithTexCoords(r, t, part);
            GUI.color = was;
        }

        // ---------------------------------------------------------------- slabs

        /// <summary>A slab, as wide as r with its slant. lean: below 0 it leans the other way.</summary>
        public static void Slab(Rect r, Color c, float lean = Lean)
        {
            float cut = Mathf.Min(r.height * Mathf.Abs(lean), r.width * 0.5f);
            bool right = lean >= 0f;
            Tex(new Rect(r.x, r.y, cut, r.height), Corner, c, right ? new Rect(0f, 0f, 1f, 1f) : new Rect(0f, 1f, 1f, -1f));
            UI.Fill(new Rect(r.x + cut, r.y, r.width - cut * 2f, r.height), c);
            Tex(new Rect(r.xMax - cut, r.y, cut, r.height), Corner, c, right ? new Rect(1f, 1f, -1f, -1f) : new Rect(1f, 0f, -1f, 1f));
            if (r.height < 40f) return;
            // Grit above and below, not the same on any two.
            float along = Mathf.Min(1f, (r.width - cut) / EdgeLong), from = (1f - along) * Luck(Mathf.RoundToInt(r.y));
            Tex(new Rect(right ? r.x + cut : r.x, r.y - 2f, r.width - cut, 2f), Edge, c, new Rect(from, 0f, along, 1f));
            Tex(new Rect(right ? r.x : r.x + cut, r.yMax, r.width - cut, 2f), Edge, c, new Rect(1f - along - from, 0f, along, 1f));
        }

        /// <summary>A line of the poster's lettering. It gets smaller if it has to, to stay inside r.</summary>
        public static void Write(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter) => UI.Heavy(r, text, Fit(text, r.width, size), c, align);
        public static int Fit(string text, float width, int size)
        {
            float wide = UI.MeasureHeavy(text, size);
            return wide <= width ? size : Mathf.Max(9, Mathf.FloorToInt(size * width / wide));
        }

        public static float Wide(string text, int size, float high) => UI.MeasureHeavy(text, size) + high * (Lean + 0.55f);

        /// <summary>A slab with something on it, as wide as that needs. Returns where the next one goes.</summary>
        public static float Tag(float x, float y, float high, string text, int size, Color c, Color ink)
        {
            float wide = Wide(text, size, high);
            Slab(new Rect(x, y, wide, high), c);
            UI.Heavy(new Rect(x, y, wide, high), text, size, ink, TextAnchor.MiddleCenter);
            return x + wide - high * Lean + Gap;
        }

        /// <summary>A few of them next to each other, round `middle`. Those without words are left out.</summary>
        public static void Row(float middle, float y, float high, int size, float most, params (string text, Color c)[] all)
        {
            float wide = 0f;
            foreach (var t in all) if (!string.IsNullOrEmpty(t.text)) wide += Wide(t.text, size, high) - high * Lean + Gap;
            if (wide <= 0f) return;
            wide += high * Lean - Gap;
            if (wide > most && size > 12) { Row(middle, y, high, Mathf.Min(size - 1, Mathf.FloorToInt(size * most / wide)), most, all); return; }
            float x = middle - wide / 2f;
            foreach (var t in all) if (!string.IsNullOrEmpty(t.text)) x = Tag(x, y, high, t.text, size, t.c, UI.Alpha(On(t.c), t.c.a));
        }

        /// <summary>A key as wide as its name, or an arrow if there is none: way as in Arrow. Returns how wide it is.</summary>
        public static float Key(float x, float y, float high, string name, int way = 0, bool dim = false)
        {
            int size = Mathf.RoundToInt(high * (name != null && name.Length > 2 ? 0.44f : 0.55f));
            float wide = name == null ? high * 1.15f : Mathf.Max(high * 1.15f, Wide(name, size, high));
            var r = new Rect(x, y, wide, high);
            Slab(r, dim ? PaleDark : Yellow);
            if (name == null) Arrow(r.center, high * 0.62f, way, Ink); else UI.Heavy(r, name, size, Ink);
            return wide;
        }

        /// <summary>How much of something there is, in small slabs one after the other. The last one that's lit is as tall as what's left over.</summary>
        public static void Cells(Rect r, int n, float t, Color on, Color off, float lean = Lean)
        {
            float cut = r.height * Mathf.Abs(lean), step = (r.width - cut) / n, wide = step * 0.76f + cut, lit = Mathf.Clamp01(t) * n;
            for (int i = 0; i < n; i++)
            {
                var one = new Rect(r.x + i * step, r.y, wide, r.height);
                float part = Mathf.Clamp01(lit - i);
                Slab(one, part >= 0.99f ? on : Color.Lerp(off, on, part * 0.6f), lean);
            }
        }

        /// <summary>What's left of a time, as a band that gets shorter.</summary>
        public static void Band(Rect r, float t, Color c)
        {
            UI.Fill(r, Ink);
            UI.Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(t), r.height), c);
        }

        // ---------------------------------------------------------------- the rest

        /// <summary>It points up (0), right (1), down (2) or left (3).</summary>
        public static void Arrow(Vector2 mid, float size, int way, Color c)
        {
            bool upright = way % 2 == 0;
            Rect part = way == 2 ? new Rect(0f, 1f, 1f, -1f) : way == 3 ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f);
            Tex(new Rect(mid.x - size / 2f, mid.y - size / 2f, size, size), upright ? ArrowUp : ArrowRight, c, part);
        }

        public static void Heart(Vector2 mid, float size, Color c) => Tex(new Rect(mid.x - size / 2f, mid.y - size / 2f, size, size), HeartShape, c, new Rect(0f, 0f, 1f, 1f));
        public static void Ring(Vector2 mid, float radius, Color c) => Tex(new Rect(mid.x - radius, mid.y - radius, radius * 2f, radius * 2f), RingShape, c, new Rect(0f, 0f, 1f, 1f));

        /// <summary>An eye. open: 0 to 1.</summary>
        public static void Eye(Vector2 mid, float half, float open, Color c, Color pupil)
        {
            float high = Mathf.Max(half * 0.12f, half * 0.6f * open);
            UI.Circle(new Rect(mid.x - half, mid.y - high, half * 2f, high * 2f), c);
            if (open > 0.4f) UI.Circle(mid, half * 0.38f, pupil);
        }

        /// <summary>Two corners of the view cut away, top left and bottom right. t: how much of it.</summary>
        public static void Wedges(Rect v, Color c, float t)
        {
            if (t <= 0f) return;
            float wide = v.width * 0.32f * t, high = v.height * Mathf.Min(1f, 0.4f + t);
            Tex(new Rect(v.x, v.y, wide, high), Tear, c, new Rect(1f, 1f, -1f, -1f));
            Tex(new Rect(v.xMax - wide, v.yMax - high, wide, high), Tear, c, new Rect(0f, 0f, 1f, 1f));
        }

        /// <summary>A rect cut from one corner to another: what's below a line that rises to the right; or above it.</summary>
        public static void Rise(Rect r, Color c) => Tex(r, Corner, c, new Rect(0f, 0f, 1f, 1f));
        public static void Fall(Rect r, Color c) => Tex(r, Corner, c, new Rect(1f, 1f, -1f, -1f));

        /// <summary>The corners of a square round what's looked at.</summary>
        public static void Brackets(Vector2 mid, float half, Color c)
        {
            const float arm = 30f, thick = 9f;
            for (int k = 0; k < 4; k++)
            {
                bool right = k % 2 == 1, low = k > 1;
                UI.Fill(new Rect(right ? mid.x + half - arm : mid.x - half, low ? mid.y + half - thick : mid.y - half, arm, thick), c);
                UI.Fill(new Rect(right ? mid.x + half - thick : mid.x - half, low ? mid.y + half - arm : mid.y - half, thick, arm), c);
            }
        }

        /// <summary>One package, wrapped and taped.</summary>
        public static void Package(Rect r)
        {
            Slab(r, Yellow);
            Slab(new Rect(r.center.x - r.width * 0.15f, r.y, r.width * 0.3f, r.height), Cream);
        }
    }
}
