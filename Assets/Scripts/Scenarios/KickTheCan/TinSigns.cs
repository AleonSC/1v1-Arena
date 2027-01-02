using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Tin
{
    /// <summary>Puts the numbers, words and buttons on the screen that Art/KickTheCan/signs.py made out of clay: all of them are in one picture, and a list says where.</summary>
    public static class TinSigns
    {
        static Texture2D sheet;
        static Dictionary<string, Rect> list; // in points of a screen with 1080 lines, from the top
        static Vector2 size;

        static Dictionary<string, Rect> All()
        {
            if (list != null && sheet != null) return list;
            sheet = Resources.Load<Texture2D>("KickTheCan/Signs");
            list = new Dictionary<string, Rect>();
            var text = Resources.Load<TextAsset>("KickTheCan/SignsList");
            if (sheet == null || text == null) { Debug.LogError("Missing signs: Resources/KickTheCan/Signs"); return list; }
            foreach (string line in text.text.Split('\n'))
            {
                var q = line.Trim().Split(' ');
                if (q.Length < 5) continue;
                float N(int i) => float.Parse(q[i], CultureInfo.InvariantCulture);
                if (q[0] == "sheet") size = new Vector2(N(3), N(4)); else list[q[0]] = new Rect(N(1), N(2), N(3), N(4));
            }
            return list;
        }

        /// <summary>How wide it is at its own size.</summary>
        public static float Wide(string name) => All().TryGetValue(name, out var r) ? r.width : 0f;

        /// <summary>Its middle goes there. big: 1 is the size it was made at. own: what its white parts look like.</summary>
        public static void Put(string name, float x, float y, float big, Color own)
        {
            if (!All().TryGetValue(name, out var r) || own.a <= 0f) return;
            var old = GUI.color;
            GUI.color = own;
            GUI.DrawTextureWithTexCoords(new Rect(x - r.width * big / 2f, y - r.height * big / 2f, r.width * big, r.height * big), sheet, new Rect(r.x / size.x, 1f - r.yMax / size.y, r.width / size.x, r.height / size.y));
            GUI.color = old;
        }
    }
}
