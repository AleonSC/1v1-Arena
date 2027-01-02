using System.Collections.Generic;
using UnityEngine;

namespace Showroom
{
    /// <summary>What the brass of Floor Model is drawn with: its letters, its plates and the strings of little squares round the picture.</summary>
    public static class ShowType
    {
        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        static Font font;
        static Texture2D brass, across;

        static GUIStyle Style(int size, TextAnchor align)
        {
            if (font == null) { font = Resources.Load<Font>("Fonts/Limelight-Regular"); styles.Clear(); }
            int key = size * 16 + (int)align;
            if (styles.TryGetValue(key, out var s)) return s;
            s = new GUIStyle { font = font, fontSize = size, alignment = align, clipping = TextClipping.Overflow, wordWrap = false, richText = false };
            s.normal.textColor = Color.white;
            return styles[key] = s;
        }

        public static float Wide(string text, int size) => Style(size, TextAnchor.MiddleCenter).CalcSize(new GUIContent(text)).x;

        public static void Write(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.Label(r, text, Style(size, align));
            GUI.color = old;
        }

        static Texture2D New(int w, int h, TextureWrapMode wrap, FilterMode filter, System.Func<int, int, Color> of)
        {
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = of(x, y);
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = wrap, filterMode = filter, hideFlags = HideFlags.DontSave };
            t.SetPixels32(px); t.Apply(false);
            return t;
        }

        /// <summary>A sheet of polished brass.</summary>
        public static void Brass(Rect r, float alpha = 1f)
        {
            if (brass == null) brass = New(64, 32, TextureWrapMode.Clamp, FilterMode.Bilinear, (x, y) => ShowHud.Polish(Mathf.Clamp01(x / 63f * 0.72f + (1f - y / 31f) * 0.28f)));
            UI.Image(r, brass, new Color(1f, 1f, 1f, alpha));
        }

        /// <summary>Little squares, two rows of them, 8 long and 5 wide.</summary>
        public static void Squares(Rect r, bool up)
        {
            if (across == null)
            {
                Color gold = ShowHud.Line, none = new Color(gold.r, gold.g, gold.b, 0f);
                across = New(2, 2, TextureWrapMode.Repeat, FilterMode.Point, (x, y) => (x + y) % 2 == 0 ? gold : none);
            }
            GUI.DrawTextureWithTexCoords(r, across, up ? new Rect(0f, 0f, 1f, r.height / 16f) : new Rect(0f, 0f, r.width / 16f, 1f));
        }
    }
}
