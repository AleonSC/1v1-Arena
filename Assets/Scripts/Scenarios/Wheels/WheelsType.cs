using System.Collections.Generic;
using UnityEngine;

namespace Wheels
{
    /// <summary>Fat letters as in a throw-up, a quick tag, and a marker pen.</summary>
    public enum Pen { Fat, Tag, Marker }

    /// <summary>The lettering of Small Wheels.</summary>
    public static class WheelsType
    {
        static readonly string[] files = { "Chango-Regular", "SedgwickAveDisplay-Regular", "PermanentMarker-Regular" };
        static readonly Font[] fonts = new Font[3];
        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();

        static GUIStyle Style(Pen pen, int size, TextAnchor align)
        {
            if (fonts[(int)pen] == null) { fonts[(int)pen] = Resources.Load<Font>("Fonts/" + files[(int)pen]); styles.Clear(); }
            int key = (size * 16 + (int)align) * 4 + (int)pen;
            if (styles.TryGetValue(key, out var s)) return s;
            s = new GUIStyle { font = fonts[(int)pen], fontSize = size, alignment = align, clipping = TextClipping.Overflow, wordWrap = false, richText = false };
            s.normal.textColor = Color.white;
            return styles[key] = s;
        }

        public static float Wide(string text, Pen pen, int size) => Style(pen, size, TextAnchor.MiddleCenter).CalcSize(new GUIContent(text)).x;

        /// <param name="at">Where its left end (side -1), its middle (0) or its right end (1) is.</param>
        /// <param name="edge">How far the ink round the letters goes.</param>
        /// <param name="turn">Degrees, clockwise.</param>
        public static void Write(string text, Vector2 at, Pen pen, int size, Color c, int side = 0, float edge = 0f, float turn = 0f, float grow = 1f)
        {
            var s = Style(pen, size, side < 0 ? TextAnchor.MiddleLeft : side > 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter);
            var r = new Rect(at.x - (side + 1) * 1000f, at.y - size, 2000f, size * 2f);
            var old = GUI.color; var matrix = GUI.matrix;
            if (turn != 0f || grow != 1f) GUI.matrix = matrix * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, turn), new Vector3(grow, grow, 1f)) * Matrix4x4.TRS(-at, Quaternion.identity, Vector3.one);
            if (edge > 0f)
            {
                var ink = WheelsLook.Ink; ink.a = c.a;
                GUI.color = ink;
                int n = edge > 5f ? 16 : 10;
                for (int i = 0; i < n; i++) { float a = i * 2f * Mathf.PI / n; GUI.Label(new Rect(r.x + Mathf.Cos(a) * edge, r.y + Mathf.Sin(a) * edge, r.width, r.height), text, s); }
            }
            GUI.color = c;
            GUI.Label(r, text, s);
            GUI.color = old; GUI.matrix = matrix;
        }
    }
}
