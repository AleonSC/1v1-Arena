using System.Collections.Generic;
using UnityEngine;

namespace Standing
{
    /// <summary>The lettering of Last Two Standing: stencils on crates, and a narrow hand for everything smaller.</summary>
    public static class StandingType
    {
        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        static Font plain, stencil;

        static GUIStyle Style(int size, TextAnchor align, bool big)
        {
            if (plain == null) { plain = Resources.Load<Font>("Fonts/SairaCondensed-SemiBold"); stencil = Resources.Load<Font>("Fonts/SairaStencilOne-Regular"); styles.Clear(); }
            int key = size * 32 + (int)align * 2 + (big ? 1 : 0);
            if (styles.TryGetValue(key, out var s)) return s;
            s = new GUIStyle { font = big ? stencil : plain, fontSize = size, alignment = align, clipping = TextClipping.Overflow, wordWrap = false, richText = false };
            s.normal.textColor = Color.white;
            return styles[key] = s;
        }

        public static float Wide(string text, int size, bool big = false) => Style(size, TextAnchor.MiddleCenter, big).CalcSize(new GUIContent(text)).x;

        /// <param name="big">In stencil letters.</param>
        /// <param name="shade">How dark what lies behind the letters is, so that they can be read on anything.</param>
        /// <param name="grown">So many times as large, from its middle on. For what grows smoothly: size goes in steps.</param>
        public static void Write(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, bool big = false, float shade = 0.75f, float grown = 1f)
        {
            if (grown != 1f)
            {
                var was = GUI.matrix;
                GUI.matrix = was * Matrix4x4.TRS(r.center * (1f - grown), Quaternion.identity, new Vector3(grown, grown, 1f));
                Write(r, text, size, c, align, big, shade);
                GUI.matrix = was;
                return;
            }
            var s = Style(size, align, big);
            var old = GUI.color;
            if (shade > 0f)
            {
                GUI.color = new Color(0.04f, 0.03f, 0.02f, shade * c.a);
                GUI.Label(new Rect(r.x + 1.5f, r.y + 2.5f, r.width, r.height), text, s);
                GUI.color = new Color(0.04f, 0.03f, 0.02f, shade * 0.4f * c.a);
                GUI.Label(new Rect(r.x - 1.5f, r.y + 1f, r.width, r.height), text, s);
            }
            GUI.color = c;
            GUI.Label(r, text, s);
            GUI.color = old;
        }
    }
}
