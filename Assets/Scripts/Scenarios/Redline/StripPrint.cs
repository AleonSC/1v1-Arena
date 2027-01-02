using System;
using UnityEngine;

namespace Strip
{
    /// <summary>The shapes StripHud is put together from, all with a line of ink around them. White is where a colour goes.</summary>
    public static class StripPrint
    {
        public static readonly Color Ink = new Color(0.055f, 0.03f, 0.12f);
        /// <summary>A star with uneven points, a full disc, an open ring, an arrow that points up and one that points down, the face of the rev counter, its needle, and dots that get smaller towards the top.</summary>
        public static Texture2D Burst, Disc, Ring, Up, Down, Dial, Needle, Dots;

        /// <summary>The dial: degrees from straight up at no revs and at Full.</summary>
        public const float From = -125f, To = 125f, Full = 9000f;

        /// <summary>From a texture's own point of view: x and y from -1 to 1, up is up.</summary>
        static Texture2D Make(int size, Func<float, float, Color> at)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            var all = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) all[y * size + x] = at((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
            t.SetPixels(all);
            t.Apply();
            return t;
        }

        /// <summary>inside: how far inside the shape a point is, in halves of the picture. line: how thick the ink is.</summary>
        static Texture2D Shape(int size, float line, Func<float, float, float> inside) => Make(size, (x, y) =>
        {
            float d = inside(x, y), px = size * 0.5f;
            var c = Color.Lerp(Ink, Color.white, Mathf.Clamp01((d - line) * px + 0.5f)); c.a = Mathf.Clamp01(d * px + 0.5f);
            return c;
        });

        static float Any(int n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f + 4f) * 4375.85f, 1f);

        public static void Prepare()
        {
            if (Burst != null) return;
            const int points = 15;
            Burst = Shape(384, 0.030f, (x, y) =>
            {
                float turn = Mathf.Repeat(Mathf.Atan2(y, x) / (2f * Mathf.PI), 1f) * points; int k = Mathf.FloorToInt(turn);
                float t = turn - k, low = 0.60f + 0.05f * Any(k + 50), next = 0.60f + 0.05f * Any((k + 1) % points + 50), tip = 0.80f + 0.17f * Any(k);
                float edge = t < 0.5f ? Mathf.Lerp(low, tip, t * 2f) : Mathf.Lerp(tip, next, t * 2f - 1f);
                return (edge - Mathf.Sqrt(x * x + y * y)) * 0.62f; // the sides are steep
            });
            Disc = Shape(128, 0.13f, (x, y) => 0.98f - Mathf.Sqrt(x * x + y * y));
            Ring = Shape(192, 0.055f, (x, y) => 0.16f - Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.82f));
            float Arrow(float x, float y) => Mathf.Max(Mathf.Min((0.96f - y - Mathf.Abs(x)) * 0.707f, y + 0.02f), Mathf.Min(0.42f - Mathf.Abs(x), Mathf.Min(y + 0.96f, 0.4f - y)));
            Up = Shape(192, 0.085f, Arrow); Down = Shape(192, 0.085f, (x, y) => Arrow(x, -y));
            Needle = Shape(256, 0.030f, (x, y) => Mathf.Min(Mathf.Lerp(0.085f, 0.012f, y * 0.5f + 0.5f) - Mathf.Abs(x), Mathf.Min(0.90f - y, y + 0.18f)));
            Dots = Make(256, (x, y) =>
            {
                float u = (x + y) * 25.1327f, v = (x - y) * 25.1327f, ridge = (Mathf.Cos(u) + Mathf.Cos(v)) * 0.25f + 0.5f;
                return new Color(1f, 1f, 1f, Mathf.Clamp01((ridge - 0.42f - (y * 0.5f + 0.5f) * 0.62f) * 9f));
            });
            Color paper = new Color(1f, 0.97f, 0.88f), green = new Color(0.22f, 0.80f, 0.42f), red = new Color(0.96f, 0.22f, 0.20f);
            Dial = Make(512, (x, y) =>
            {
                float r = Mathf.Sqrt(x * x + y * y), revs = Mathf.InverseLerp(From, To, Mathf.Atan2(x, y) * Mathf.Rad2Deg) * Full, px = 256f;
                float On(float d) => Mathf.Clamp01(d * px + 0.5f);
                var c = Color.Lerp(paper, new Color(0.93f, 0.86f, 0.80f), On(-y * 0.5f - 0.35f - 0.10f * x));
                // Where to change up, and where there's nothing left.
                float band = On(r - 0.66f) * On(0.90f - r), part = Mathf.Deg2Rad * (To - From) / Full * Mathf.Max(r, 0.1f);
                float good = On(Mathf.Min(revs - Sim.Rules.GreenLow, Sim.Rules.GreenHigh - revs) * part), over = On((revs - Sim.Rules.GreenHigh) * part) * (Mathf.Abs(x) < 0.7f && y < 0f ? 0f : 1f);
                c = Color.Lerp(c, green, band * good); c = Color.Lerp(c, red, band * over);
                c = Color.Lerp(c, Ink, band * Mathf.Max(On(0.012f - Mathf.Abs(revs - Sim.Rules.GreenLow) * part), On(0.012f - Mathf.Abs(revs - Sim.Rules.GreenHigh) * part)));
                // A mark every 500, a longer one every 1000.
                float to = Mathf.Round(revs / 500f) * 500f, wide = to % 1000f < 1f ? 0.020f : 0.011f, long_ = to % 1000f < 1f ? 0.70f : 0.78f;
                if (revs > 0f && revs < Full) c = Color.Lerp(c, Ink, On(wide - Mathf.Abs(revs - to) * part) * On(r - long_) * On(0.90f - r));
                c = Color.Lerp(c, Ink, On(r - 0.90f)); c.a = On(0.99f - r);
                return c;
            });
        }
    }
}
