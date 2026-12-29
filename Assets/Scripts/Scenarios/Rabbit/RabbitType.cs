using System.Collections.Generic;
using UnityEngine;

namespace Rabbit
{
    /// <summary>The storybook's letters: a cut of the types that John Fell bought for Oxford.</summary>
    public static class RabbitType
    {
        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        static Font font;

        /// <param name="line">How far the dark edge round the letters goes.</param>
        public static void Write(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, float line = 2f)
        {
            if (font == null) { font = Resources.Load<Font>("Fonts/IMFellDoublePica-Regular"); styles.Clear(); }
            int key = size * 16 + (int)align;
            if (!styles.TryGetValue(key, out var s))
            {
                s = new GUIStyle { font = font, fontSize = size, alignment = align, clipping = TextClipping.Overflow, wordWrap = false, richText = false };
                s.normal.textColor = Color.white;
                styles[key] = s;
            }
            var old = GUI.color;
            GUI.color = new Color(0.03f, 0.015f, 0.01f, 0.85f * c.a);
            if (line > 0f) for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; GUI.Label(new Rect(r.x + Mathf.Cos(a) * line, r.y + Mathf.Sin(a) * line + line * 0.4f, r.width, r.height), text, s); }
            GUI.color = c;
            GUI.Label(r, text, s);
            GUI.color = old;
        }
    }
}
