using System.Collections.Generic;
using UnityEngine;

namespace Sector
{
    /// <summary>The lettering of Double Time.</summary>
    public static class SectorType
    {
        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        static Font font;

        static GUIStyle Style(int size, TextAnchor align)
        {
            if (font == null) { font = Resources.Load<Font>("Fonts/Tektur-ExtraBold"); styles.Clear(); }
            int key = size * 16 + (int)align;
            if (styles.TryGetValue(key, out var s)) return s;
            s = new GUIStyle { font = font, fontSize = size, alignment = align, clipping = TextClipping.Overflow, wordWrap = false, richText = false };
            s.normal.textColor = Color.white;
            return styles[key] = s;
        }

        public static float Wide(string text, int size) => Style(size, TextAnchor.MiddleCenter).CalcSize(new GUIContent(text)).x;

        /// <param name="line">How far the edge round the letters goes, and in which colour.</param>
        public static void Write(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, float line = 3f, Color? edge = null)
        {
            var s = Style(size, align);
            var old = GUI.color;
            var e = edge ?? SectorLook.Ink; e.a = 0.92f * c.a;
            GUI.color = e;
            if (line > 0f) for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; GUI.Label(new Rect(r.x + Mathf.Cos(a) * line, r.y + Mathf.Sin(a) * line, r.width, r.height), text, s); }
            GUI.color = c;
            GUI.Label(r, text, s);
            GUI.color = old;
        }

        /// <summary>Everything from here on is turned round a spot and made larger. Set GUI.matrix to what it gives afterwards.</summary>
        public static Matrix4x4 Turn(Vector2 at, float degrees, float size)
        {
            var was = GUI.matrix;
            GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, degrees), new Vector3(size, size, 1f)) * Matrix4x4.TRS(-at, Quaternion.identity, Vector3.one);
            return was;
        }
    }
}
