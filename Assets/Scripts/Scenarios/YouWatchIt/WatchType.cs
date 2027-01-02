using System.Collections.Generic;
using UnityEngine;

namespace Watch
{
    /// <summary>How You Watch It writes and draws on the screen: an old typewriter, and bits of paper that lie a little askew.</summary>
    public static class WatchType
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

        public static float Wide(string text, int size) => Style(size).CalcSize(new GUIContent(text)).x;

        /// <summary>From the left end of r, halfway down it.</summary>
        public static void Write(Rect r, string text, int size, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.Label(r, text, Style(size));
            GUI.color = old;
        }

        public static void Picture(Rect r, Texture t, Color c)
        {
            if (t == null) return;
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, t);
            GUI.color = old;
        }

        /// <summary>Everything from here on is turned round a spot. Back() with what it gives, afterwards.</summary>
        public static Matrix4x4 Turn(Vector2 at, float degrees)
        {
            var was = GUI.matrix;
            GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, degrees), Vector3.one) * Matrix4x4.TRS(-at, Quaternion.identity, Vector3.one);
            return was;
        }

        public static void Back(Matrix4x4 was) => GUI.matrix = was;
    }
}
