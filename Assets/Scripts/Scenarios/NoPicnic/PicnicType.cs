using System.Collections.Generic;
using UnityEngine;

namespace Picnic
{
    /// <summary>The lettering of No Picnic: fat letters for numbers and headings, plain ones for the rest.</summary>
    public static class PicnicType
    {
        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        static Font fat, plain;

        static GUIStyle Style(int size, bool big, TextAnchor align, bool wraps)
        {
            if (fat == null) { fat = Resources.Load<Font>("Fonts/Chango-Regular"); plain = Resources.Load<Font>("Fonts/Outfit-SemiBold"); styles.Clear(); }
            int key = size * 64 + (int)align * 4 + (big ? 2 : 0) + (wraps ? 1 : 0);
            if (styles.TryGetValue(key, out var s)) return s;
            s = new GUIStyle { font = big ? fat : plain, fontSize = size, alignment = align, clipping = TextClipping.Overflow, wordWrap = wraps, richText = false };
            s.normal.textColor = Color.white;
            return styles[key] = s;
        }

        public static float Wide(string text, int size, bool big) => Style(size, big, TextAnchor.UpperLeft, false).CalcSize(new GUIContent(text)).x;
        public static float High(string text, float width, int size) => Style(size, false, TextAnchor.UpperLeft, true).CalcHeight(new GUIContent(text), width);

        /// <param name="edge">So much ink round it.</param>
        public static void Write(Rect r, string text, int size, bool big, Color c, TextAnchor align = TextAnchor.MiddleCenter, float edge = 0f, bool wraps = false)
        {
            var style = Style(size, big, align, wraps);
            var old = GUI.color;
            if (edge > 0f)
            {
                GUI.color = UI.Alpha(PicnicLook.Ink, c.a);
                for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f; GUI.Label(new Rect(r.x + Mathf.Cos(a) * edge, r.y + Mathf.Sin(a) * edge, r.width, r.height), text, style); }
            }
            GUI.color = c;
            GUI.Label(r, text, style);
            GUI.color = old;
        }
    }
}
