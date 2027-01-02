using System.Collections.Generic;
using UnityEngine;

namespace Train
{
    /// <summary>What the words on a bill are set in: tall and fancy, wide and heavy, or plainer.</summary>
    public enum Wood { Head, Block, Plain }

    /// <summary>
    /// The printer's shop for TrainHud: pictures of paper from Art/LastTrain/bills.py, and words on them in wood type. A bill is as large
    /// as its paper; the shadow round it comes on top of that.
    /// </summary>
    public static class TrainBills
    {
        public static readonly Color Paper = Make.Hex("#f6e6bd"), Ink = Make.Hex("#1f1b3a"), Red = Make.Hex("#d8321f"), Blue = Make.Hex("#1f62b8"), Gold = Make.Hex("#eea824"), Cream = Make.Hex("#f8ead0");
        /// <summary>By Move: the paper of its card, and of the strip with its key.</summary>
        public static readonly Color[] Papers = { Paper, Make.Hex("#f0b13c"), Make.Hex("#8fc1ab"), Make.Hex("#ee8a5c"), Make.Hex("#b9b2d8") };
        public static Color Coat(int who) => who == 0 ? Red : Blue;

        /// <summary>As in bills.py: how much room a bill has round it, and how many points of its picture go into one of the screen.</summary>
        const float Edge = 14f, Fine = 2.5f;
        /// <summary>How tall the capitals are for the size of the type, and how far below the top of a line they begin.</summary>
        static readonly (string File, float Tall, float Top)[] type = { ("Sancreek-Regular", 0.763f, 0.264f), ("Ultra-Regular", 0.719f, 0.290f), ("Bevan-Regular", 0.777f, 0.378f) };

        static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        static readonly Dictionary<string, GUIContent> said = new Dictionary<string, GUIContent>();

        static Texture2D Picture(string name)
        {
            if (pictures.TryGetValue(name, out var t) && t != null) return t;
            t = Resources.Load<Texture2D>("LastTrain/" + name);
            if (t == null) { Debug.LogError("Missing picture: Resources/LastTrain/" + name); t = Texture2D.whiteTexture; }
            return pictures[name] = t;
        }

        static GUIStyle Style(Wood wood, int size)
        {
            int key = size * 4 + (int)wood;
            if (styles.TryGetValue(key, out var s) && s.font != null) return s;
            s = new GUIStyle { font = Resources.Load<Font>("Fonts/" + type[(int)wood].File), fontSize = size, alignment = TextAnchor.UpperCenter, clipping = TextClipping.Overflow, wordWrap = false, richText = false };
            s.normal.textColor = Color.white;
            return styles[key] = s;
        }

        static Color Thin(Color c, float alpha) { c.a *= alpha; return c; }

        // ---------------------------------------------------------------- how it hangs

        /// <summary>Everything from here on is turned round a spot, clockwise, and made larger. Put back what it gives afterwards.</summary>
        public static Matrix4x4 Turn(Vector2 at, float degrees, float wide = 1f, float tall = 1f)
        {
            var was = GUI.matrix;
            GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, degrees), new Vector3(wide, tall, 1f)) * Matrix4x4.TRS(-at, Quaternion.identity, Vector3.one);
            return was;
        }

        // ---------------------------------------------------------------- what's on it

        /// <summary>A bill. Blank ones take the colour.</summary>
        public static void Bill(string name, Rect r, Color c, float alpha = 1f)
        {
            var t = Picture(name);
            float x = Edge * r.width / (t.width / Fine - Edge * 2f), y = Edge * r.height / (t.height / Fine - Edge * 2f);
            Print(name, new Rect(r.x - x, r.y - y, r.width + x * 2f, r.height + y * 2f), Thin(c, alpha));
        }
        public static Rect Bill(string name, Vector2 at, float wide, float tall, Color c, float alpha = 1f)
        {
            var r = new Rect(at.x - wide * 0.5f, at.y - tall * 0.5f, wide, tall);
            Bill(name, r, c, alpha);
            return r;
        }

        public static void Print(string name, Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, Picture(name));
            GUI.color = old;
        }
        public static void Print(string name, Vector2 at, float wide, float tall, Color c) => Print(name, new Rect(at.x - wide * 0.5f, at.y - tall * 0.5f, wide, tall), c);

        /// <summary>Only a part of it: from its left edge, 0 to 1.</summary>
        public static void Part(string name, Rect r, float part, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTextureWithTexCoords(new Rect(r.x, r.y, r.width * part, r.height), Picture(name), new Rect(0f, 0f, part, 1f));
            GUI.color = old;
        }

        public static float Measure(string text, Wood wood, float tall) => Style(wood, Mathf.Max(1, Mathf.RoundToInt(tall / type[(int)wood].Tall))).CalcSize(Said(text)).x;

        static GUIContent Said(string text)
        {
            if (said.TryGetValue(text, out var c)) return c;
            if (said.Count > 300) said.Clear();
            return said[text] = new GUIContent(text);
        }

        /// <summary>One line of capitals, as tall as `r` and in the middle of it. It's stretched to be as wide, but no more than so many times. Gives how wide it is.</summary>
        public static float Words(Rect r, string text, Wood wood, Color c, float stretch = 1.5f)
        {
            var (_, tall, top) = type[(int)wood];
            int size = Mathf.Max(1, Mathf.RoundToInt(r.height / tall));
            var style = Style(wood, size);
            float own = style.CalcSize(Said(text)).x;
            if (own <= 0f) return 0f;
            float wide = Mathf.Min(stretch, r.width / own), high = Mathf.Min(1f, wide / 0.5f); // squeezed so far, and then smaller altogether
            var was = Turn(r.center, 0f, wide, high);
            var old = GUI.color; GUI.color = c;
            GUI.Label(new Rect(r.center.x - own * 0.5f - 20f, r.center.y - (top + tall * 0.5f) * size, own + 40f, size * 1.6f), text, style);
            GUI.color = old; GUI.matrix = was;
            return own * wide;
        }

        /// <summary>The same with a pair of rules on both sides, if there's room for them.</summary>
        public static void Ruled(Rect r, string text, Wood wood, Color c, float stretch = 1.2f)
        {
            float side = (r.width - Words(r, text, wood, c, stretch)) * 0.5f - 9f;
            if (side < 10f) return;
            for (int k = 0; k < 4; k++) Rule(new Rect(k < 2 ? r.x : r.xMax - side, r.center.y + (k % 2 == 0 ? -3f : 1.5f), side, 1.6f), c);
        }

        public static void Rule(Rect r, Color c) => UI.Fill(r, c);

        /// <summary>Where the ink didn't take: specks of the paper over everything that's on it.</summary>
        public static void Wear(Rect r, Color paper, float alpha)
        {
            const float wide = 256f, tall = 128f;
            var old = GUI.color; GUI.color = Thin(paper, alpha);
            for (float y = r.y; y < r.yMax - 0.5f; y += tall)
                for (float x = r.x; x < r.xMax - 0.5f; x += wide)
                {
                    float w = Mathf.Min(wide, r.xMax - x), h = Mathf.Min(tall, r.yMax - y);
                    GUI.DrawTextureWithTexCoords(new Rect(x, y, w, h), Picture("Wear"), new Rect(0f, 1f - h / tall, w / wide, h / tall));
                }
            GUI.color = old;
        }
    }
}
