using System.Collections.Generic;
using UnityEngine;

namespace Ships
{
    /// <summary>
    /// What Broadside's HUD is drawn with: torn black sailcloth, bones, old lettering and keys. The pictures are made by Art/Broadside/hud.js,
    /// and measured in its units: a screen of 900 of them high, where UI has 1080. U is how much one of those is.
    /// </summary>
    public static class ShipPens
    {
        public const float U = 1.2f;
        public static readonly Color Cloth = Pixel.Hue(0x14110f), Bone = Pixel.Hue(0xefe5cb), Dim = Pixel.Hue(0xa3977d), Blood = Pixel.Hue(0xe5301f), Sea = Pixel.Hue(0x2b9cc4), Foam = Pixel.Hue(0xa8e6f7),
            RedSea = Pixel.Hue(0xc22a1c), RedFoam = Pixel.Hue(0xff9c86), Alarm = Pixel.Hue(0xff6a55), Blush = Pixel.Hue(0xff8b78);

        static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, string[]> keys = new Dictionary<string, string[]>();
        static readonly Rect whole = new Rect(0f, 0f, 1f, 1f);

        /// <summary>The pictures aren't kept once the game is over.</summary>
        public static void Forget() => pictures.Clear();

        static Texture2D Of(string name)
        {
            if (!pictures.TryGetValue(name, out var t) || t == null) pictures[name] = t = Resources.Load<Texture2D>("Broadside/Hud/" + name);
            return t;
        }

        // ---------------------------------------------------------------- pictures

        /// <summary>One of the pictures, or a part of it, from its lower left.</summary>
        public static void Part(string name, Rect r, Rect part, Color c)
        {
            if (r.width <= 0f || r.height <= 0f) return;
            var old = GUI.color; GUI.color = c;
            GUI.DrawTextureWithTexCoords(r, Of(name), part);
            GUI.color = old;
        }

        public static void Put(string name, Rect r, Color c, bool mirrored = false) => Part(name, r, mirrored ? new Rect(1f, 0f, -1f, 1f) : whole, c);

        /// <summary>In the middle of a spot, and turned clockwise.</summary>
        public static void Put(string name, Vector2 centre, float size, Color c, float turned = 0f)
        {
            var r = new Rect(centre.x - size / 2f, centre.y - size / 2f, size, size);
            if (turned == 0f) { Put(name, r, c); return; }
            var was = GUI.matrix;
            GUIUtility.RotateAroundPivot(turned, centre * UI.Scale); // it wants real pixels
            Put(name, r, c);
            GUI.matrix = was;
        }

        /// <summary>A strip of torn cloth, as wide as it has to be: the picture's two ends, which meet in the middle.</summary>
        public static void Rag(Rect r, float alpha = 1f)
        {
            // The cloth itself is 1000 x 56 at 12, 8 in a picture of 1024 x 88.
            float k = r.height / 56f, half = Pixels(r.width / 2f), over = 12f * k, part = Mathf.Min(0.5f, (half + over) / (1024f * k)), wide = half + over;
            float x = Pixels(r.center.x), y = r.y - 8f * k, high = 88f * k;
            var c = UI.Alpha(Color.white, alpha);
            Part("Rag", new Rect(x - wide, y, wide, high), new Rect(0f, 0f, part, 1f), c);
            Part("Rag", new Rect(x, y, wide, high), new Rect(1f - part, 0f, part, 1f), c);
        }

        /// <summary>The nearest spot where one of the screen's own dots begins: things that touch there show no line between them.</summary>
        public static float Pixels(float at) => Mathf.Round(at * UI.Scale) / UI.Scale;

        /// <summary>Part of a ring, clockwise from the top, for as far as `t` of the way round. Returns where it ends.</summary>
        public static Vector2 Ring(Vector2 centre, float radius, float thick, float t, Color c)
        {
            Vector2 At(float a) => centre + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * radius;
            float end = Mathf.Clamp01(t) * 2f * Mathf.PI, step = thick * 0.45f / radius;
            for (float a = 0f; a < end; a += step) UI.Circle(At(a), thick / 2f, c);
            if (end > 0f) UI.Circle(At(end), thick / 2f, c);
            return At(end);
        }

        // ---------------------------------------------------------------- letters

        /// <summary>One line that stands on `foot`. x is its left, middle or right: align is -1, 0 or 1. edge: how wide the line of cloth round it is.</summary>
        public static void Write(float x, float foot, string text, float size, Color c, int align = 0, float edge = 0f)
        {
            int px = Mathf.Max(8, Mathf.RoundToInt(size));
            var r = new Rect(x - 600f - align * 600f, foot - 0.332f * px - px, 1200f, px * 2f); // how far its feet are below the middle of its line
            var anchor = align < 0 ? TextAnchor.MiddleLeft : align > 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
            var ink = UI.Alpha(Cloth, c.a);
            for (int i = 0; edge > 0f && i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                UI.Film(new Rect(r.x + Mathf.Cos(a) * edge, r.y + Mathf.Sin(a) * edge, r.width, r.height), text, px, ink, true, anchor);
            }
            UI.Film(r, text, px, c, true, anchor);
        }
        public static float Measure(string text, float size) => UI.MeasureFilm(text, Mathf.Max(8, Mathf.RoundToInt(size)), true);

        // ---------------------------------------------------------------- keys

        /// <summary>"[A] [D]" as "A" and "D".</summary>
        static string[] Each(string names)
        {
            if (keys.TryGetValue(names, out var all)) return all;
            var found = new List<string>();
            for (int at = names.IndexOf('['); at >= 0;)
            {
                int end = names.IndexOf(']', at + 2); // the key itself can be a bracket
                if (end < 0) break;
                found.Add(names.Substring(at + 1, end - at - 1));
                at = names.IndexOf('[', end + 1);
            }
            return keys[names] = found.ToArray();
        }

        static bool Mouse(string key) => key == "Click" || key == "Right click";
        static float KeySize(string key, float k) => (key.Length > 1 ? 22f : 27f) * k;
        static float KeyWidth(string key, float k) => Mouse(key) ? 30f * k : Mathf.Max(38f * k, Measure(key, KeySize(key, k)) + 18f * k);

        const float KeyGap = 5f, WordGap = 8f, Words = 26f;
        /// <summary>How wide keys and what they do come out. k: how much one unit of the pictures is.</summary>
        public static float HintWidth(string names, string what, float k)
        {
            float w = (WordGap - KeyGap) * k + Measure(what, Words * k);
            foreach (string key in Each(names)) w += KeyWidth(key, k) + KeyGap * k;
            return w;
        }

        /// <summary>Keys, "[A] [D]", and what they do, from `x` on.</summary>
        public static void Hint(float x, float middle, string names, string what, float k)
        {
            foreach (string key in Each(names))
            {
                float w = KeyWidth(key, k);
                if (Mouse(key)) Put("Mouse", new Rect(x - k, middle - 20f * k, 32f * k, 40f * k), Color.white, key != "Click");
                else
                {
                    UI.Panel(new Rect(x, middle - 18f * k, w, 36f * k), Bone, true);
                    Write(x + w / 2f, middle + (key.Length > 1 ? 7.5f : 9f) * k, key, KeySize(key, k), Cloth);
                }
                x += w + KeyGap * k;
            }
            Write(x + (WordGap - KeyGap) * k, middle + 9f * k, what, Words * k, Bone, -1);
        }
    }
}
