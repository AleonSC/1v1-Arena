using System.Collections.Generic;
using UnityEngine;

namespace Quiet
{
    /// <summary>The lettering of Quiet Please: an old typewriter.</summary>
    public static class QuietType
    {
        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        static Font font;

        static GUIStyle Style(int size)
        {
            if (font == null) { font = Resources.Load<Font>("Fonts/SpecialElite-Regular"); styles.Clear(); }
            if (styles.TryGetValue(size, out var s)) return s;
            s = new GUIStyle { font = font, fontSize = size, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow, wordWrap = false, richText = false };
            s.normal.textColor = Color.white;
            return styles[size] = s;
        }

        /// <summary>Spaces at the end count too.</summary>
        public static float Wide(string text, int size) => Style(size).CalcSize(new GUIContent(text + ".")).x - Style(size).CalcSize(new GUIContent(".")).x;

        public static void Write(Rect r, string text, int size, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.Label(r, text, Style(size));
            GUI.color = old;
        }
    }
}
