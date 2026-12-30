using System.Collections.Generic;
using UnityEngine;

namespace Robed
{
    /// <summary>The lettering of Dress Code: square letters for what is called out, narrow ones for everything smaller.</summary>
    public static class DressType
    {
        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        static Font plain, square;

        static GUIStyle Style(int size, TextAnchor align, bool big)
        {
            if (plain == null) { plain = Resources.Load<Font>("Fonts/SairaCondensed-SemiBold"); square = Resources.Load<Font>("Fonts/Tektur-ExtraBold"); styles.Clear(); }
            int key = size * 32 + (int)align * 2 + (big ? 1 : 0);
            if (styles.TryGetValue(key, out var s)) return s;
            s = new GUIStyle { font = big ? square : plain, fontSize = size, alignment = align, clipping = TextClipping.Overflow, wordWrap = false, richText = false };
            s.normal.textColor = Color.white;
            return styles[key] = s;
        }

        public static float Wide(string text, int size, bool big = false) => Style(size, TextAnchor.MiddleCenter, big).CalcSize(new GUIContent(text)).x;

        /// <param name="big">In the square letters.</param>
        /// <param name="shade">How dark what lies behind the letters is, so that they can be read on anything.</param>
        public static void Write(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, bool big = false, float shade = 0.75f)
        {
            var s = Style(size, align, big);
            var old = GUI.color;
            if (shade > 0f)
            {
                GUI.color = new Color(0.01f, 0.02f, 0.05f, shade * c.a);
                GUI.Label(new Rect(r.x + 1.5f, r.y + 2.5f, r.width, r.height), text, s);
                GUI.color = new Color(0.01f, 0.02f, 0.05f, shade * 0.4f * c.a);
                GUI.Label(new Rect(r.x - 1.5f, r.y + 1f, r.width, r.height), text, s);
            }
            GUI.color = c;
            GUI.Label(r, text, s);
            GUI.color = old;
        }
    }
}
