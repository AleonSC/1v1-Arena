using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>The lettering of the face-off before a match: who's in which corner, and then the big VS.</summary>
    public static class FaceOffHud
    {
        /// <summary>One side: "PLAYER 1", and what goes on the tag next to it, if anything.</summary>
        public struct Name { public string Who, Tag; }

        /// <summary>0 to 1, fast at first, and a little too far on the way.</summary>
        static float Swing(float t)
        {
            t = Mathf.Clamp01(t) - 1f;
            return 1f + 2.2f * t * t * t + 1.2f * t * t;
        }

        static Color Deep(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);

        /// <summary>t: the face-off's clock. middle: where their noses meet, on the virtual screen.</summary>
        public static void Draw(float t, float w, float h, Vector2 middle, Name red, Name blue, int firstTo)
        {
            if (t >= FaceOff.Red)
            {
                int alone = FaceOff.Alone(t);
                if (alone >= 0) Corner(alone, t - (alone == 0 ? FaceOff.Red : FaceOff.Blue), w, h, alone == 0 ? red : blue);
                else if (t >= FaceOff.Clash) Versus(t - FaceOff.Clash, w, h, middle, red, blue, firstTo);
                UI.Vignette(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.55f));
                float bar = 62f * Swing((t - FaceOff.Red) / 0.3f);
                UI.Fill(new Rect(0f, 0f, w, bar), Color.black);
                UI.Fill(new Rect(0f, h - bar, w, bar), Color.black);
            }
            float flash = FaceOff.Flash(t), dark = FaceOff.Dark(t);
            if (flash > 0.01f) UI.Fill(new Rect(0f, 0f, w, h), new Color(1f, 0.98f, 0.95f, flash * 0.85f));
            if (dark > 0f) UI.Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, dark));
        }

        /// <summary>One of them by themselves, and their name on the free side of the picture.</summary>
        static void Corner(int side, float t, float w, float h, Name name)
        {
            float s = Mathf.Min(1f, w / 1750f), way = side == 0 ? 1f : -1f, drift = -way * t * 16f;
            Color c = Make.PlayerColors[side];
            // Measured from the edge that the name runs off, so that blue's is red's in a mirror.
            Rect From(float edge, float y, float wide, float tall, float into) => new Rect((side == 0 ? w - edge - wide : edge) + way * (1f - into) * w * 0.8f + drift, y, wide, tall);
            float y0 = h * 0.52f, a = Swing((t - 0.04f) / 0.24f), b = Swing((t - 0.10f) / 0.26f), d = Swing((t - 0.18f) / 0.26f);

            var band = From(-140f * s, y0, 1120f * s, 214f * s, a);
            UI.Slab(new Rect(band.x + 14f * s, band.y + 16f * s, band.width, band.height), new Color(0f, 0f, 0f, 0.55f));
            UI.Slab(band, Deep(c, 0.80f));
            UI.Slab(new Rect(band.x + 6f * s, band.y + band.height * 0.60f, band.width - 40f * s, band.height * 0.40f), Deep(c, 0.62f));
            UI.Slab(new Rect(band.x, band.yMax - 10f * s, band.width - 34f * s, 10f * s), Color.white);
            var words = From(56f * s, y0, 860f * s, 206f * s, b);
            Big(words, name.Who, Fit(name.Who, 176f, 860f) * s, Color.white, 7f * s);

            var corner = From(330f * s, y0 - 74f * s, 560f * s, 62f * s, d);
            UI.Slab(corner, UI.Ink);
            UI.Title(corner, side == 0 ? "IN THE RED CORNER" : "IN THE BLUE CORNER", Mathf.RoundToInt(38f * s), Color.Lerp(c, Color.white, 0.25f));
            if (name.Tag == null) return;
            float wide = (70f + 34f * name.Tag.Length) * s;
            var tag = From(90f * s, band.yMax + 16f * s, wide, 62f * s, d);
            UI.Slab(tag, UI.Accent);
            UI.Title(tag, name.Tag, Mathf.RoundToInt(42f * s), UI.Ink);
        }

        /// <summary>The largest size, up to `most`, at which this fits into so much room.</summary>
        static float Fit(string text, float most, float room) => Mathf.Min(most, room / (0.72f * Mathf.Max(1, text.Length)));

        /// <summary>Heavy lettering with a dark edge and a shadow.</summary>
        static void Big(Rect r, string text, float size, Color c, float edge, TextAnchor align = TextAnchor.MiddleCenter)
        {
            int n = Mathf.Max(8, Mathf.RoundToInt(size));
            UI.Title(new Rect(r.x + edge * 1.6f, r.y + edge * 2f, r.width, r.height), text, n, new Color(0f, 0f, 0f, c.a * 0.5f), align);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                UI.Title(new Rect(r.x + Mathf.Cos(a) * edge, r.y + Mathf.Sin(a) * edge, r.width, r.height), text, n, new Color(UI.Ink.r, UI.Ink.g, UI.Ink.b, c.a), align);
            }
            UI.Title(r, text, n, c, align);
        }

        static void Versus(float t, float w, float h, Vector2 middle, Name red, Name blue, int firstTo)
        {
            float s = Mathf.Min(1f, w / 1750f);

            // Both names, from either side.
            float into = Swing((t - 0.16f) / 0.28f), wide = Mathf.Min(620f * s, w * 0.35f), tall = 116f * s, y = h - 62f - tall - 26f * s;
            for (int side = 0; side < 2 && into > 0f; side++)
            {
                Color c = Make.PlayerColors[side];
                var name = side == 0 ? red : blue;
                float away = (1f - into) * (wide + 80f);
                var r = side == 0 ? new Rect(-40f - away, y, wide + 40f, tall) : new Rect(w - wide + away, y, wide + 40f, tall);
                UI.Slab(new Rect(r.x + 10f, r.y + 12f, r.width, r.height), new Color(0f, 0f, 0f, 0.5f));
                UI.Slab(r, Deep(c, 0.80f));
                UI.Slab(new Rect(r.x + (side == 0 ? 0f : 4f), r.y + tall * 0.60f, r.width - tall * 0.12f, tall * 0.40f), Deep(c, 0.62f));
                UI.Slab(new Rect(r.x, r.yMax - 7f, r.width - tall * 0.15f, 7f), Color.white);
                Big(new Rect(side == 0 ? 10f * s : r.x + 30f * s, r.y, wide - 40f * s, tall - 6f), name.Who, Fit(name.Who, 82f, wide / s - 90f) * s, Color.white, 5f * s);
                if (name.Tag == null) continue;
                float tagWide = (52f + 24f * name.Tag.Length) * s;
                var tag = new Rect(side == 0 ? r.xMax - tagWide - 60f * s : r.x + 60f * s, r.y - 34f * s, tagWide, 44f * s);
                UI.Slab(tag, UI.Accent);
                UI.Title(tag, name.Tag, Mathf.RoundToInt(30f * s), UI.Ink);
            }

            // It lands hard, and then beats like a heart.
            float land = Mathf.Clamp01(t / 0.13f), beat = t < 0.3f ? 0f : Mathf.Pow(Mathf.Max(0f, Mathf.Sin((t - 0.3f) * 5.2f)), 6f);
            float size = Mathf.Lerp(3.4f, 1f, land * land) + 0.035f * beat + (land < 1f ? 0f : 0.10f * Mathf.Exp((0.13f - t) / 0.06f)), shiver = Mathf.Exp(-t / 0.18f) * 22f;
            var at = new Vector2(w * 0.5f + (Mathf.PerlinNoise(t * 41f, 0.5f) - 0.5f) * shiver, Mathf.Clamp(middle.y + 300f * s, h * 0.655f, h * 0.68f) + (Mathf.PerlinNoise(0.5f, t * 41f) - 0.5f) * shiver);
            var was = GUI.matrix;
            GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, -4f), new Vector3(size, size, 1f)) * Matrix4x4.Translate(-at);
            float letter = 350f * s, see = land;
            UI.Glow(at, 400f * s, new Color(0f, 0f, 0f, 0.45f * see));
            var v = new Rect(at.x - 380f * s, at.y - 256f * s, 400f * s, 480f * s);
            var last = new Rect(at.x - 34f * s, at.y - 212f * s, 400f * s, 480f * s);
            Heavy(v, "V", letter, Make.PlayerColors[0], see, s);
            Heavy(last, "S", letter, Make.PlayerColors[1], see, s);
            GUI.matrix = was;

            float low = Swing((t - 0.5f) / 0.25f);
            if (low <= 0f) return;
            var goal = new Rect(w * 0.5f - 170f * s, y + tall - 54f * s + (1f - low) * 260f, 340f * s, 54f * s);
            UI.Slab(goal, UI.Ink);
            UI.Title(goal, "FIRST TO " + firstTo, Mathf.RoundToInt(34f * s), UI.Accent);
        }

        /// <summary>One of the two letters: its colour, a white edge, and a dark one round that.</summary>
        static void Heavy(Rect r, string text, float size, Color c, float see, float s)
        {
            int n = Mathf.RoundToInt(size);
            void Ring(float far, Color ink)
            {
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI / 8f;
                    UI.Title(new Rect(r.x + Mathf.Cos(a) * far, r.y + Mathf.Sin(a) * far, r.width, r.height), text, n, ink);
                }
            }
            UI.Title(new Rect(r.x + 20f * s, r.y + 26f * s, r.width, r.height), text, n, new Color(0f, 0f, 0f, 0.55f * see));
            Ring(19f * s, new Color(UI.Ink.r, UI.Ink.g, UI.Ink.b, see));
            Ring(9f * s, new Color(1f, 1f, 1f, see));
            UI.Title(r, text, n, new Color(c.r, c.g, c.b, see));
        }
    }
}
