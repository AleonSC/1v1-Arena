using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bull
{
    /// <summary>
    /// What BullHud draws with: plates with a double line round them as on the cards between two scenes of a silent film, brass dials, keys
    /// and arrows. The shapes are worked out when they are first needed. Everything goes through GUI.matrix, so it can be turned and made larger.
    /// </summary>
    public static class BullPaper
    {
        public static readonly Color Ink = Hex(0x23190f), Ivory = Hex(0xf3e8cd), Gold = Hex(0xf3c55a), Brass = Hex(0xb98a3c), Red = Hex(0xd8432f), Paper = Hex(0xf1e6cc), Dark = Hex(0x15110d), Trough = Hex(0x5a4a35), Faint = Hex(0xa89c84), Bronze = Hex(0x5a3d14), RedWord = Hex(0xff9a88), BlueWord = Hex(0x9ad6ff);
        static Color Hex(int v) => new Color((v >> 16) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);
        public static Color Thin(Color c, float a) { c.a *= a; return c; }

        /// <summary>Everything from here on is turned round a spot, clockwise, and made larger. Put back what it gives afterwards.</summary>
        public static Matrix4x4 Turn(Vector2 at, float degrees, float size = 1f)
        {
            var was = GUI.matrix;
            if (degrees != 0f || size != 1f) GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, degrees), new Vector3(size, size, 1f)) * Matrix4x4.TRS(-at, Quaternion.identity, Vector3.one);
            return was;
        }

        // ---------------------------------------------------------------- shapes, from how far a dot is outside of them

        static Texture2D white, disc, bar, arrow, needle, tick, spike, head;
        static readonly Texture2D[] corners = new Texture2D[4];

        /// <summary>far: x and y in dots from the middle, y down. Less than 0 is inside.</summary>
        static Texture2D Shape(int wide, int high, Func<float, float, float> far)
        {
            var px = new Color32[wide * high];
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++) px[(high - 1 - y) * wide + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(0.5f - far(x + 0.5f - wide * 0.5f, y + 0.5f - high * 0.5f))));
            var t = new Texture2D(wide, high, TextureFormat.RGBA32, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        /// <summary>A shape with straight sides: x and y, one corner after the other.</summary>
        static Func<float, float, float> Sides(params float[] p) => (x, y) =>
        {
            float near = 1e9f; bool inside = false;
            for (int i = 0, n = p.Length / 2, j = n - 1; i < n; j = i++)
            {
                float ax = p[j * 2], ay = p[j * 2 + 1], bx = p[i * 2], by = p[i * 2 + 1];
                near = Mathf.Min(near, Line(x, y, ax, ay, bx, by));
                if (ay > y != by > y && x < (bx - ax) * (y - ay) / (by - ay) + ax) inside = !inside;
            }
            return inside ? -near : near;
        };
        static float Line(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / Mathf.Max(0.0001f, dx * dx + dy * dy));
            dx = x - ax - dx * t; dy = y - ay - dy * t;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        static void Ready()
        {
            if (white != null) return;
            white = Shape(8, 8, (x, y) => -9f);
            disc = Shape(256, 256, (x, y) => Mathf.Sqrt(x * x + y * y) - 126.5f);
            for (int i = 0; i < 4; i++) { float cx = i % 2 == 0 ? 32f : -32f, cy = i < 2 ? 32f : -32f; corners[i] = Shape(64, 64, (x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - 63.5f); }
            bar = Shape(16, 64, (x, y) => Mathf.Abs(y) - 30f); // soft above and below
            arrow = Shape(128, 128, Sides(0f, -58f, 53f, 5f, 21f, 5f, 21f, 58f, -21f, 58f, -21f, 5f, -53f, 5f));
            needle = Shape(32, 128, Sides(-13f, 63f, 0f, -62f, 13f, 63f));
            tick = Shape(128, 128, (x, y) => Mathf.Min(Line(x, y, -40f, 4f, -12f, 36f), Line(x, y, -12f, 36f, 42f, -34f)) - 9f);
            spike = Shape(48, 128, Sides(-21f, 62f, 0f, -62f, 21f, 62f));
            head = Shape(96, 96, Sides(-28f, -44f, 46f, 0f, -28f, 44f));
        }

        static void Put(Texture2D t, Rect r, Color c) { if (c.a > 0.003f) UI.Image(r, t, c); }
        static void Put(Texture2D t, Vector2 mid, float wide, float high, Color c, float turn = 0f, Vector2? round = null)
        {
            var was = Turn(round ?? mid, turn);
            Put(t, new Rect(mid.x - wide * 0.5f, mid.y - high * 0.5f, wide, high), c);
            GUI.matrix = was;
        }

        public static void Fill(Rect r, Color c) { Ready(); Put(white, r, c); }
        public static void Disc(Vector2 mid, float radius, Color c) { Ready(); Put(disc, mid, radius * 2.024f, radius * 2.024f, c); }
        /// <summary>turn: 0 up, 90 to the right.</summary>
        public static void Arrow(Vector2 mid, float size, float turn, Color c) { Ready(); Put(arrow, mid, size, size, c, turn); }
        public static void Tick(Vector2 mid, float size, Color c) { Ready(); Put(tick, mid, size, size, c); }
        /// <summary>From its middle outwards, as the hand of a clock.</summary>
        public static void Hand(Vector2 mid, float length, float wide, float turn, Color c) { Ready(); Put(needle, new Vector2(mid.x, mid.y - length * 0.5f), wide, length, c, turn, mid); }
        public static void Spike(Vector2 mid, float from, float to, float wide, float turn, Color c) { Ready(); Put(spike, new Vector2(mid.x, mid.y - (from + to) * 0.5f), wide, to - from, c, turn, mid); }
        /// <summary>The point of an arrow that goes round. way: 1 with the clock.</summary>
        public static void Point(Vector2 mid, float radius, float size, float turn, int way, Color c)
        {
            Ready();
            var was = Turn(mid, turn);
            Put(head, new Vector2(mid.x, mid.y - radius), size, size, c, way > 0 ? 0f : 180f);
            GUI.matrix = was;
        }

        public static void Round(Rect r, float radius, Color c)
        {
            Ready();
            radius = Mathf.Min(radius, Mathf.Min(r.width, r.height) * 0.5f);
            for (int i = 0; i < 4; i++) Put(corners[i], new Rect(i % 2 == 0 ? r.x : r.xMax - radius, i < 2 ? r.y : r.yMax - radius, radius, radius), c);
            Put(white, new Rect(r.x + radius, r.y, r.width - radius * 2f, r.height), c);
            Put(white, new Rect(r.x, r.y + radius, radius, r.height - radius * 2f), c);
            Put(white, new Rect(r.xMax - radius, r.y + radius, radius, r.height - radius * 2f), c);
        }
        static Rect Grown(Rect r, float by) => new Rect(r.x - by, r.y - by, r.width + by * 2f, r.height + by * 2f);

        /// <summary>A dark card with two lines round it.</summary>
        public static void Plate(Rect r, Color line)
        {
            Round(Grown(r, 7f), 26f, Dark); Round(r, 20f, line); Round(Grown(r, -3f), 17f, Dark);
            Round(Grown(r, -8f), 12f, Color.Lerp(Dark, line, 0.65f)); Round(Grown(r, -9.8f), 10.5f, Dark);
        }
        public static void Slip(Rect r) { Round(Grown(r, 6f), 21f, Dark); Round(r, 16f, Paper); Round(Grown(r, -3f), 13f, Dark); }

        /// <summary>Part of a ring, in degrees with the clock from the top. Better not see-through: it is put together from pieces.</summary>
        public static void Arc(Vector2 mid, float radius, float wide, float from, float to, Color c)
        {
            if (to < from) (from, to) = (to, from);
            if (to - from < 0.2f) return;
            Ready();
            int n = Mathf.CeilToInt((to - from) / Mathf.Lerp(9f, 5f, Mathf.Clamp01(radius / 160f)));
            float step = (to - from) / n, along = 2f * (radius + wide * 0.5f) * Mathf.Tan(step * 0.5f * Mathf.Deg2Rad) + 0.6f, high = wide * 64f / 60f;
            for (int i = 0; i < n; i++) Put(bar, new Vector2(mid.x, mid.y - radius), along, high, c, from + (i + 0.5f) * step, mid);
        }
        public static void Ring(Vector2 mid, float radius, float wide, Color c) => Arc(mid, radius, wide, 0f, 360f, c);
        public static void Dial(Vector2 mid, float radius) { Disc(mid, radius, Paper); Disc(mid, radius - 3f, Dark); }

        /// <summary>A key, or a gamepad's button. down: somebody has a finger on it.</summary>
        public static void Key(string cap, Vector2 mid, float high, bool lit, bool down = false)
        {
            int size = Mathf.RoundToInt(high * (cap.Length > 1 ? 0.52f : 0.74f));
            float wide = Mathf.Max(high, Wide(cap, size, true) + high * 0.55f), sink = down ? 5f : 0f;
            var r = new Rect(mid.x - wide * 0.5f, mid.y - high * 0.5f + sink, wide, high);
            Round(new Rect(r.x, r.y + 7f - sink, wide, high), 15f, Hex(0x6b4a1c)); Round(r, 15f, Ink); Round(Grown(r, -2.5f), 12.5f, lit ? Gold : Ivory);
            Round(Grown(r, -6.5f), 9f, Color.Lerp(lit ? Gold : Ivory, Ink, 0.55f)); Round(Grown(r, -8f), 7.5f, lit ? Gold : Ivory);
            Write(cap, new Vector2(mid.x, r.center.y + high * 0.02f), size, Ink, 0, true);
        }

        // ---------------------------------------------------------------- lettering

        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        static readonly Dictionary<string, GUIContent> said = new Dictionary<string, GUIContent>();
        static Font large, small;

        static GUIStyle Style(int size, TextAnchor how, bool plain)
        {
            int key = (size * 16 + (int)how) * 2 + (plain ? 1 : 0);
            if (styles.TryGetValue(key, out var s) && s.font != null) return s;
            if (large == null) { large = Resources.Load<Font>("Fonts/ElsieSwashCaps-Black"); small = Resources.Load<Font>("Fonts/IMFellEnglishSC-Regular"); }
            s = new GUIStyle { font = plain ? small : large, fontSize = size, alignment = how, clipping = TextClipping.Overflow, wordWrap = false, richText = false };
            s.normal.textColor = Color.white;
            return styles[key] = s;
        }
        static GUIContent Say(string text)
        {
            if (said.TryGetValue(text, out var c)) return c;
            if (said.Count > 500) said.Clear();
            return said[text] = new GUIContent(text);
        }

        /// <summary>plain: in small capitals, for whatever isn't shouted.</summary>
        public static float Wide(string text, int size, bool plain = false) => Style(size, TextAnchor.MiddleCenter, plain).CalcSize(Say(text)).x;
        public static int Fits(string text, float width, int size, bool plain = false) { while (size > 11 && Wide(text, size, plain) > width) size--; return size; }

        /// <summary>One line, its middle there. side: -1 it begins there, 1 it ends there.</summary>
        public static void Write(string text, Vector2 mid, int size, Color c, int side = 0, bool plain = false)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.Label(new Rect(mid.x - (side < 0 ? 0f : side > 0 ? 900f : 450f), mid.y - size, 900f, size * 2f), Say(text), Style(size, side < 0 ? TextAnchor.MiddleLeft : side > 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter, plain));
            GUI.color = old;
        }
    }
}
