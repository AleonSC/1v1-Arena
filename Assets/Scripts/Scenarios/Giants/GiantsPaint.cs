using System.Collections.Generic;
using UnityEngine;

namespace Giants
{
    /// <summary>What the HUD of Loose Ball is drawn with: dark plates like the big sign's, and narrow letters. Made from nothing, once.</summary>
    public static class GiantsPaint
    {
        public static readonly Color Amber = Hex(0xffc864), Hot = Hex(0xff6a22), White = Hex(0xfff6e4), Faint = new Color(1f, 0.96f, 0.89f, 0.62f), Plate = new Color(0.035f, 0.055f, 0.065f, 0.84f);
        static Color Hex(int v) => new Color((v >> 16) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);

        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        static readonly Dictionary<string, GUIContent> said = new Dictionary<string, GUIContent>();
        static Font font;
        static Texture2D corner, disc, blank;

        static Texture2D New(int w, int h, System.Func<int, int, float> of)
        {
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(of(x, y)));
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }
        /// <summary>A plate whose ends lean, as if it were in a hurry.</summary>
        static Texture2D Corner => corner != null ? corner : corner = New(32, 64, (x, y) => (x - 2f - y * 0.42f) * 0.9f);
        static Texture2D Disc => disc != null ? disc : disc = New(64, 64, (x, y) => 31f - Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f)));
        static Texture2D Blank => blank != null ? blank : blank = New(2, 2, (x, y) => 1f);

        public static Color Thin(Color c, float a) { c.a *= a; return c; }

        static Matrix4x4 Turn(Vector2 at, float degrees)
        {
            var was = GUI.matrix;
            GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, degrees), Vector3.one) * Matrix4x4.TRS(-at, Quaternion.identity, Vector3.one);
            return was;
        }

        public static void Leaning(Rect r, Color c)
        {
            float end = r.height * 0.5f;
            UI.Image(new Rect(r.x, r.y, end, r.height), Corner, c);
            UI.Image(new Rect(r.x + end, r.y, r.width - end * 2f, r.height), Blank, c);
            var mid = new Vector2(r.xMax - end * 0.5f, r.y + r.height * 0.5f);
            var was = Turn(mid, 180f);
            UI.Image(new Rect(mid.x - end * 0.5f, r.y, end, r.height), Corner, c);
            GUI.matrix = was;
        }
        public static void Flat(Rect r, Color c) => UI.Image(r, Blank, c);
        public static void Round(Vector2 at, float radius, Color c) => UI.Image(new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), Disc, c);
        /// <summary>A ring of short strokes, as far round as part says.</summary>
        public static void Ring(Vector2 at, float radius, float wide, float part, Color c, Color rest)
        {
            const int n = 40;
            for (int i = 0; i < n; i++)
            {
                var was = Turn(at, (i + 0.5f) * 360f / n);
                UI.Image(new Rect(at.x - radius * Mathf.PI / n * 0.92f, at.y - radius, radius * 2f * Mathf.PI / n * 0.92f, wide), Blank, (i + 0.5f) / n <= part ? c : rest);
                GUI.matrix = was;
            }
        }

        static GUIStyle Style(int size, TextAnchor how)
        {
            int key = size * 16 + (int)how;
            if (styles.TryGetValue(key, out var s) && s.font != null) return s;
            if (font == null) font = Resources.Load<Font>("Fonts/BarlowCondensed-SemiBold");
            s = new GUIStyle { font = font, fontSize = size, alignment = how, clipping = TextClipping.Overflow, wordWrap = false, richText = false };
            s.normal.textColor = Color.white;
            return styles[key] = s;
        }
        static GUIContent Say(string text)
        {
            if (said.TryGetValue(text, out var c)) return c;
            if (said.Count > 400) said.Clear();
            return said[text] = new GUIContent(text);
        }

        public static float Wide(string text, int size) => Style(size, TextAnchor.MiddleCenter).CalcSize(Say(text)).x;

        /// <summary>One line, its middle there. side: -1 it begins there, 1 it ends there. dark: with a shadow, over the picture.</summary>
        public static void Write(string text, Vector2 mid, int size, Color c, int side = 0, bool dark = false)
        {
            var old = GUI.color;
            var style = Style(size, side < 0 ? TextAnchor.MiddleLeft : side > 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter);
            var r = new Rect(mid.x - (side < 0 ? 0f : side > 0 ? 1200f : 600f), mid.y - size, 1200f, size * 2f);
            if (dark)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.55f * c.a);
                float by = Mathf.Max(2f, size * 0.045f);
                GUI.Label(new Rect(r.x + by, r.y + by, r.width, r.height), Say(text), style); GUI.Label(new Rect(r.x - by * 0.6f, r.y + by * 0.4f, r.width, r.height), Say(text), style);
            }
            GUI.color = c;
            GUI.Label(r, Say(text), style);
            GUI.color = old;
        }

        /// <summary>What Controls.Say gives, "[Space]", as a key. It begins at x. Returns how wide it is.</summary>
        public static float Key(string key, float x, float y, int size, float a = 1f)
        {
            key = key.Trim('[', ']').Replace("] [", " ");
            float wide = Mathf.Max(size * 1.5f, Wide(key, size) + size * 0.8f);
            Flat(new Rect(x, y - size * 0.72f + 3f, wide, size * 1.44f), new Color(0f, 0f, 0f, 0.5f * a));
            Flat(new Rect(x, y - size * 0.72f, wide, size * 1.44f), Thin(White, a));
            Write(key, new Vector2(x + wide * 0.5f, y), size, new Color(0.05f, 0.07f, 0.08f, a));
            return wide;
        }
        public static float KeyWide(string key, int size) => Mathf.Max(size * 1.5f, Wide(key.Trim('[', ']').Replace("] [", " "), size) + size * 0.8f);
    }
}
