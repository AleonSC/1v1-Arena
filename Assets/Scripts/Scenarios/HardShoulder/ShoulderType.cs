using System.Collections.Generic;
using UnityEngine;

namespace Shoulder
{
    /// <summary>The lettering of Hard Shoulder, and that of its subtitles.</summary>
    public static class ShoulderType
    {
        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        static Font plain, big, far;

        /// <param name="kind">0: plain. 1: large words. 2: the Chinese of the subtitles, which has only the letters they need. 3: slanted.</param>
        static GUIStyle Style(int size, TextAnchor align, int kind)
        {
            if (plain == null)
            {
                plain = Resources.Load<Font>("Fonts/BarlowCondensed-SemiBold"); big = Resources.Load<Font>("Fonts/Anton-Regular"); far = Resources.Load<Font>("Fonts/NotoSansTC-Subtitles");
                styles.Clear();
            }
            int key = (size * 16 + (int)align) * 4 + kind;
            if (styles.TryGetValue(key, out var s)) return s;
            s = new GUIStyle { font = kind == 1 ? big : kind == 2 ? far : plain, fontSize = size, alignment = align, clipping = TextClipping.Overflow, wordWrap = false, richText = false, fontStyle = kind == 3 ? FontStyle.Italic : FontStyle.Normal };
            s.normal.textColor = Color.white;
            return styles[key] = s;
        }

        public static float Wide(string text, int size, int kind = 0) => Style(size, TextAnchor.MiddleCenter, kind).CalcSize(new GUIContent(text)).x;

        /// <param name="line">How far the black edge round the letters goes.</param>
        public static void Write(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, int kind = 0, float line = 0f)
        {
            if (c.a <= 0.002f) return;
            var s = Style(size, align, kind);
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.85f * c.a);
            if (line > 0f) for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; GUI.Label(new Rect(r.x + Mathf.Cos(a) * line, r.y + Mathf.Sin(a) * line, r.width, r.height), text, s); }
            GUI.color = c;
            GUI.Label(r, text, s);
            GUI.color = old;
        }

        /// <summary>The lower part of a picture, up to where it is full.</summary>
        public static void Filled(Rect r, Texture2D picture, Color c, float full)
        {
            full = Mathf.Clamp01(full);
            if (full <= 0f || picture == null) return;
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTextureWithTexCoords(new Rect(r.x, r.y + r.height * (1f - full), r.width, r.height * full), picture, new Rect(0f, 0f, 1f, full));
            GUI.color = old;
        }
    }
}
