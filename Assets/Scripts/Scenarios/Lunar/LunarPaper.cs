using System.Collections.Generic;
using UnityEngine;

namespace Lunar
{
    /// <summary>What the HUD of Moon Race is made of: masking tape, paper plates, cardboard and a felt pen. Drawn from nothing, once.</summary>
    public static class LunarPaper
    {
        public static readonly Color Ink = Hex(0x241c16), Red = Hex(0xc4241a), Blue = Hex(0x1558b8), Track = Hex(0xd9d2c2), Green = Hex(0x3c9d5d), Pink = Hex(0xd8418a), Orange = Hex(0xf0941e), Faint = new Color(0.14f, 0.11f, 0.09f, 0.55f);
        static Color Hex(int v) => new Color((v >> 16) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);

        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        static readonly Dictionary<string, GUIContent> said = new Dictionary<string, GUIContent>();
        static Font marker, pen;
        static Texture2D tape, plate, board, oval, blank, page;

        // ---------------------------------------------------------------- the things themselves

        static float Any(int x, int y) { uint n = unchecked((uint)(x * 374761393 + y * 668265263)); n = unchecked((n ^ n >> 13) * 1274126177u); return ((n ^ n >> 16) & 0xffff) / 65535f; }
        static float Soft(float x, int row) { int i = Mathf.FloorToInt(x); float u = x - i; u = u * u * (3f - 2f * u); return Mathf.Lerp(Any(i, row), Any(i + 1, row), u); }

        static Texture2D New(int w, int h, System.Func<int, int, Color> of)
        {
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = of(x, y);
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        static Color Shade(Color c, float k, float a = 1f) => new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), a);

        /// <summary>Torn off at both ends.</summary>
        static Texture2D TapeTex => tape != null ? tape : tape = New(256, 64, (x, y) =>
        {
            float left = 2f + 7f * Soft(y / 7f, 1) + 3f * Any(y / 3, 2), right = 253f - 7f * Soft(y / 6f, 3) - 3f * Any(y / 3, 4), edge = 1f + 1.2f * Soft(x / 19f, 5), top = 62f - 1.2f * Soft(x / 23f, 6);
            float a = Mathf.Clamp01(Mathf.Min(Mathf.Min(x - left, right - x), Mathf.Min(y - edge, top - y)) + 0.5f);
            return Shade(Hex(0xecdcae), 0.955f + 0.05f * Soft(x / 2.3f, 7) + 0.03f * Soft(y / 2f, 8) + 0.03f * Soft(x / 40f, 9) - (y < 5 ? 0.05f : 0f), 0.965f * a);
        });
        /// <summary>A plate, and its shadow.</summary>
        static Texture2D PlateTex => plate != null ? plate : plate = New(272, 272, (x, y) =>
        {
            float dx = x - 135.5f, dy = y - 135.5f, r = Mathf.Sqrt(dx * dx + dy * dy), turn = Mathf.Atan2(dy, dx), under = Mathf.Sqrt(dx * dx + (dy + 7f) * (dy + 7f));
            var shadow = new Color(0f, 0f, 0f, 0.42f * Mathf.Clamp01((135f - under) / 13f));
            float ribs = r > 104f ? 0.055f * Mathf.Clamp01(Mathf.Sin(turn * 60f) * 1.6f) * Mathf.Clamp01((r - 104f) / 6f) : 0f, rim = 0.05f * Mathf.Clamp01(1f - Mathf.Abs(r - 101f) / 5f), light = 0.03f * (dy - dx) / 130f;
            var c = Shade(r > 101f ? Hex(0xf4f0e6) : Hex(0xfaf7ef), 1f - ribs - rim + light);
            float on = Mathf.Clamp01(126f - r);
            return new Color(Mathf.Lerp(shadow.r, c.r, on), Mathf.Lerp(shadow.g, c.g, on), Mathf.Lerp(shadow.b, c.b, on), Mathf.Lerp(shadow.a, 1f, on));
        });
        /// <summary>A strip of cardboard, its waves going up.</summary>
        static Texture2D BoardTex => board != null ? board : board = New(96, 256, (x, y) =>
        {
            float a = Mathf.Clamp01(Mathf.Min(Mathf.Min(x - 1f, 94f - x), Mathf.Min(y - 1f, 254f - y)));
            return Shade(Hex(0xc9a06a), 0.97f + 0.045f * Mathf.Sin(x * 1.15f) + 0.05f * Soft(x / 9f + y / 31f, 11) + 0.03f * Any(x, y / 9), 0.97f * a);
        });
        /// <summary>A ring round a word, with a pen that slips.</summary>
        static Texture2D OvalTex => oval != null ? oval : oval = New(256, 96, (x, y) =>
        {
            float dx = (x - 127.5f) / 118f, dy = (y - 47.5f) / 40f, turn = Mathf.Atan2(dy, dx), r = Mathf.Sqrt(dx * dx + dy * dy), one = 0.95f + 0.045f * Mathf.Sin(turn * 2f + 0.6f), two = 0.93f + 0.05f * Mathf.Sin(turn * 3f + 2f);
            float px = 58f, a = Mathf.Clamp01(2.4f - Mathf.Abs(r - one) * px), b = turn > 0.2f && turn < 2.4f ? Mathf.Clamp01(1.9f - Mathf.Abs(r - two) * px) : 0f;
            return new Color(1f, 1f, 1f, Mathf.Max(a, b));
        });
        static Texture2D Blank => blank != null ? blank : blank = New(4, 4, (x, y) => Color.white);
        /// <summary>Out of an exercise book.</summary>
        static Texture2D PageTex => page != null ? page : page = New(320, 256, (x, y) =>
        {
            float torn = 3f + 4f * Soft(x / 6f, 21), a = Mathf.Clamp01(Mathf.Min(Mathf.Min(x - 1f, 318f - x), Mathf.Min(y - 1f, 255f - torn - y)));
            var c = Shade(Hex(0xfaf7ee), 0.98f + 0.02f * Soft(x / 30f + y / 41f, 22));
            if (y % 20 == 10) c = Color.Lerp(c, Hex(0x8fb4dc), 0.55f);
            if (x == 26 || x == 27) c = Color.Lerp(c, Hex(0xe07a72), 0.7f);
            c.a = a;
            return c;
        });

        public static Color Thin(Color c, float a) { c.a *= a; return c; }

        /// <summary>Everything from here on is turned round a spot, clockwise. Put back what it gives afterwards.</summary>
        public static Matrix4x4 Turn(Vector2 at, float degrees, float size = 1f)
        {
            var was = GUI.matrix;
            if (degrees != 0f || size != 1f) GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, degrees), new Vector3(size, size, 1f)) * Matrix4x4.TRS(-at, Quaternion.identity, Vector3.one);
            return was;
        }

        static void Put(Texture2D what, Rect r, Color c, float turn)
        {
            var was = Turn(r.center, turn);
            UI.Image(r, what, c);
            GUI.matrix = was;
        }

        public static void Tape(Rect r, float turn = 0f, float a = 1f) { Put(TapeTex, new Rect(r.x + 3f, r.y + 5f, r.width, r.height), new Color(0f, 0f, 0f, 0.28f * a), turn); Put(TapeTex, r, new Color(1f, 1f, 1f, a), turn); }
        public static void Board(Rect r, float turn = 0f) { Put(BoardTex, new Rect(r.x + 5f, r.y + 7f, r.width, r.height), new Color(0f, 0f, 0f, 0.3f), turn); Put(BoardTex, r, Color.white, turn); }
        public static void Page(Rect r, float turn = 0f, float a = 1f) { Put(PageTex, new Rect(r.x + 6f, r.y + 9f, r.width, r.height), new Color(0f, 0f, 0f, 0.35f * a), turn); Put(PageTex, r, new Color(1f, 1f, 1f, a), turn); }
        public static void Oval(Rect r, Color c, float turn = 0f) => Put(OvalTex, r, c, turn);
        public static void Line(Vector2 a, Vector2 b, float wide, Color c)
        {
            var d = b - a;
            Put(Blank, new Rect((a.x + b.x) * 0.5f - d.magnitude * 0.5f, (a.y + b.y) * 0.5f - wide * 0.5f, d.magnitude, wide), c, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        /// <summary>A paper plate with a scale of felt pen on it. part: how much of that is filled in.</summary>
        public static void Dial(Vector2 mid, float radius, float part, Color c, string name, string value, Color ink)
        {
            float big = radius * 136f / 126f;
            UI.Image(new Rect(mid.x - big, mid.y - big, big * 2f, big * 2f), PlateTex, Color.white);
            const int marks = 34;
            for (int i = 0; i < marks; i++)
            {
                // From the bottom left, over the top, to the bottom right
                float a = Mathf.Lerp(-212f, 32f, i / (marks - 1f)) * Mathf.Deg2Rad;
                bool on = (i + 0.5f) / marks < part;
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Line(mid + way * (radius * 0.60f), mid + way * (radius * 0.755f), radius * 0.062f, on ? c : Track);
            }
            Write(name, mid + new Vector2(0f, -radius * 0.21f), Fits(name, radius * 0.92f, Mathf.RoundToInt(radius * 0.29f), false), Ink, false);
            Write(value, mid + new Vector2(0f, radius * 0.12f), Fits(value, radius * 1.10f, Mathf.RoundToInt(radius * 0.31f)), ink);
        }

        // ---------------------------------------------------------------- the pen

        static GUIStyle Style(int size, TextAnchor how, bool thick)
        {
            int key = size * 32 + (int)how * 2 + (thick ? 1 : 0);
            if (styles.TryGetValue(key, out var s) && s.font != null) return s;
            if (marker == null) marker = Resources.Load<Font>("Fonts/PermanentMarker-Regular");
            if (pen == null) pen = Resources.Load<Font>("Fonts/GochiHand-Regular");
            s = new GUIStyle { font = thick ? marker : pen, fontSize = size, alignment = how, clipping = TextClipping.Overflow, wordWrap = false, richText = false };
            s.normal.textColor = Color.white;
            return styles[key] = s;
        }
        static GUIContent Say(string text)
        {
            if (said.TryGetValue(text, out var c)) return c;
            if (said.Count > 400) said.Clear();
            return said[text] = new GUIContent(text);
        }

        public static float Wide(string text, int size, bool thick = true) => Style(size, TextAnchor.MiddleCenter, thick).CalcSize(Say(text)).x;
        public static int Fits(string text, float width, int size, bool thick = true) { while (size > 11 && Wide(text, size, thick) > width) size--; return size; }

        /// <summary>One line, its middle there. thick: the felt pen. side: -1 it begins there, 1 it ends there.</summary>
        public static void Write(string text, Vector2 mid, int size, Color c, bool thick = true, int side = 0, float turn = 0f)
        {
            var was = Turn(mid, turn);
            var old = GUI.color;
            GUI.color = c;
            GUI.Label(new Rect(mid.x - (side < 0 ? 0f : side > 0 ? 900f : 450f), mid.y - size, 900f, size * 2f), Say(text), Style(size, side < 0 ? TextAnchor.MiddleLeft : side > 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter, thick));
            GUI.color = old;
            GUI.matrix = was;
        }

        // What Controls.Say gives, "Hold [E] Dig", in pieces: every second one is a key
        static readonly Dictionary<string, string[]> pieces = new Dictionary<string, string[]>();
        static string[] Pieces(string text)
        {
            if (pieces.TryGetValue(text, out var p)) return p;
            if (pieces.Count > 100) pieces.Clear();
            p = text.Split('[', ']');
            for (int i = 0; i < p.Length; i++) p[i] = p[i].Trim();
            return pieces[text] = p;
        }

        public static float KeysWide(string text, int size)
        {
            var p = Pieces(text);
            float wide = 0f;
            for (int i = 0; i < p.Length; i++) if (p[i] != "") wide += Wide(p[i], size, i % 2 == 1) + (wide > 0f ? size * 0.42f : 0f);
            return wide;
        }

        /// <summary>One line, its middle there: what's between brackets is a key, in red felt pen.</summary>
        public static void Keys(string text, Vector2 mid, int size, float a = 1f)
        {
            var p = Pieces(text);
            float x = mid.x - KeysWide(text, size) * 0.5f;
            for (int i = 0; i < p.Length; i++)
            {
                if (p[i] == "") continue;
                Write(p[i], new Vector2(x, mid.y), size, Thin(i % 2 == 1 ? Red : Ink, a), i % 2 == 1, -1);
                x += Wide(p[i], size, i % 2 == 1) + size * 0.42f;
            }
        }
    }
}
