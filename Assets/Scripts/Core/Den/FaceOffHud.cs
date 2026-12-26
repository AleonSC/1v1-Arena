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

        /// <summary>flash: how white everything is. middle: where their noses meet, on the virtual screen.</summary>
        public static void Draw(in FaceMoment now, float flash, float w, float h, Vector2 middle, Name red, Name blue, int firstTo)
        {
            float t = now.T;
            if (t >= FaceOff.Red)
            {
                int alone = FaceOff.Alone(t);
                if (alone >= 0) Corner(alone, now.Clock - Entrances.Named(now.Does), w, h, alone == 0 ? red : blue);
                else if (t >= FaceOff.Clash) Versus(t - FaceOff.Clash, w, h, middle, red, blue, firstTo);
                UI.Vignette(new Rect(0f, 0f, w, h), UI.Alpha(Pixel.Ink, 0.55f));
                float bar = 62f * Swing((t - FaceOff.Red) / 0.3f);
                UI.Fill(new Rect(0f, 0f, w, bar), Color.black);
                UI.Fill(new Rect(0f, h - bar, w, bar), Color.black);
            }
            if (flash > 0.01f) UI.Fill(new Rect(0f, 0f, w, h), new Color(1f, 0.98f, 0.95f, flash * 0.85f));
            float dark = Mathf.Max(FaceOff.Dark(t), now.Dark);
            if (dark > 0f) UI.Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, dark));
        }

        /// <summary>One of them by themselves, and their name on the free side of the picture.</summary>
        static void Corner(int side, float t, float w, float h, Name name)
        {
            if (t < 0f) return;
            float s = Mathf.Min(1f, w / 1750f), way = side == 0 ? 1f : -1f, drift = -way * t * 16f;
            // Measured from the edge that the name runs off, so that blue's is red's in a mirror.
            Rect From(float edge, float y, float wide, float tall, float into) => new Rect((side == 0 ? w - edge - wide : edge) + way * (1f - into) * w * 0.8f + drift, y, wide, tall);
            float y0 = h * 0.52f, a = Swing((t - 0.04f) / 0.24f), b = Swing((t - 0.10f) / 0.26f), d = Swing((t - 0.18f) / 0.26f);

            Pixel.Band(From(-140f * s, y0, 1120f * s, 214f * s, a), Pixel.Team[side]);
            Pixel.Title(From(56f * s, y0, 860f * s, 206f * s, b), name.Who, Pixel.Fitting(name.Who, 820f * s, Mathf.RoundToInt(112f * s)));
            Tag(From(330f * s, y0 - 84f * s, 560f * s, 62f * s, d), side == 0 ? "IN THE RED CORNER" : "IN THE BLUE CORNER", 28f * s, Pixel.Night, Pixel.TeamInk[side]);
            if (name.Tag != null) Tag(From(90f * s, y0 + 236f * s, (56f + 36f * name.Tag.Length) * s, 62f * s, d), name.Tag, 36f * s, Pixel.Gold, Pixel.Ink);
        }

        static void Tag(Rect r, string text, float size, Color back, Color ink)
        {
            Pixel.Box(r, back, Color.white);
            UI.Blocks(new Rect(r.x, r.y + 2f, r.width, r.height), text, Mathf.RoundToInt(size), ink);
        }

        static void Versus(float t, float w, float h, Vector2 middle, Name red, Name blue, int firstTo)
        {
            float s = Mathf.Min(1f, w / 1750f);

            // Both names, from either side.
            float into = Swing((t - 0.16f) / 0.28f), wide = Mathf.Min(620f * s, w * 0.35f), tall = 116f * s, y = h - 62f - tall - 26f * s;
            for (int side = 0; side < 2 && into > 0f; side++)
            {
                var name = side == 0 ? red : blue;
                float away = (1f - into) * (wide + 80f);
                var r = side == 0 ? new Rect(-40f - away, y, wide + 40f, tall) : new Rect(w - wide + away, y, wide + 40f, tall);
                Pixel.Band(r, Pixel.Team[side]);
                var words = new Rect(side == 0 ? r.x + 40f : r.x, r.y, wide, tall);
                Pixel.Title(words, name.Who, Pixel.Fitting(name.Who, wide - 60f * s, Mathf.RoundToInt(64f * s)));
                if (name.Tag == null) continue;
                float tagWide = (40f + 26f * name.Tag.Length) * s;
                Tag(new Rect(side == 0 ? r.xMax - tagWide - 40f * s : r.x + 40f * s, r.y - 34f * s, tagWide, 46f * s), name.Tag, 26f * s, Pixel.Gold, Pixel.Ink);
            }

            // It lands hard, and then beats like a heart.
            float land = Mathf.Clamp01(t / 0.13f), beat = t < 0.3f ? 0f : Mathf.Pow(Mathf.Max(0f, Mathf.Sin((t - 0.3f) * 5.2f)), 6f);
            float size = Mathf.Lerp(3.4f, 1f, land * land) + 0.035f * beat + (land < 1f ? 0f : 0.10f * Mathf.Exp((0.13f - t) / 0.06f)), shiver = Mathf.Exp(-t / 0.18f) * 22f;
            var at = new Vector2(w * 0.5f + (Mathf.PerlinNoise(t * 41f, 0.5f) - 0.5f) * shiver, Mathf.Clamp(middle.y + 300f * s, h * 0.655f, h * 0.68f) + (Mathf.PerlinNoise(0.5f, t * 41f) - 0.5f) * shiver);
            var was = GUI.matrix;
            GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.identity, new Vector3(size, size, 1f)) * Matrix4x4.Translate(-at);
            UI.Glow(at, 400f * s, UI.Alpha(Pixel.Ink, 0.45f * land));
            for (int side = 0; side < 2; side++)
            {
                var letter = new Rect(at.x + (side == 0 ? -290f : 10f) * s, at.y - 160f * s, 280f * s, 280f * s);
                Pixel.Title(letter, side == 0 ? "V" : "S", Mathf.RoundToInt(280f * s), side);
            }
            GUI.matrix = was;

            float low = Swing((t - 0.5f) / 0.25f);
            if (low <= 0f) return;
            var goal = new Rect(w * 0.5f - 170f * s, y + tall - 54f * s + (1f - low) * 260f, 340f * s, 54f * s);
            Tag(goal, "FIRST TO " + firstTo, 26f * s, Pixel.Night, Pixel.Gold);
        }
    }
}
