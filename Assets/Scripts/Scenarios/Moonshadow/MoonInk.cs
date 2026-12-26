using UnityEngine;

namespace Moon
{
    /// <summary>
    /// What Moonshadow writes and draws over the picture with: square things, as large as the picture's own dots, in the lettering
    /// of the menus (see Core/Pixel.cs).
    /// </summary>
    public static class MoonInk
    {
        /// <summary>A dot of the picture, in what the UI measures in: 216 of them from top to bottom.</summary>
        public const float Dot = 5f;
        public static readonly Color Back = new Color(0.055f, 0.063f, 0.141f, 0.88f), Line = new Color(0.47f, 0.5f, 0.67f), Moonlit = new Color(0.72f, 0.82f, 1f), Gold = new Color(1f, 0.78f, 0.4f),
            Blood = new Color(0.93f, 0.25f, 0.2f), Sick = new Color(0.55f, 0.8f, 0.25f), Steel = new Color(0.86f, 0.9f, 0.96f), Dim = new Color(0.55f, 0.58f, 0.72f);

        public static float Snap(float x) => Mathf.Round(x / Dot) * Dot;

        /// <summary>Flat, in a line of one dot, with a dark one under it.</summary>
        public static void Box(Rect r, Color back, Color line)
        {
            UI.Fill(new Rect(r.x + Dot, r.yMax, r.width, Dot), new Color(0f, 0f, 0f, 0.5f));
            UI.Fill(Pixel.Grow(r, -Dot), back);
            Pixel.Ring(Pixel.Grow(r, -Dot), 0f, Dot, line);
        }

        /// <summary>How much of something there is: lighter above, darker below.</summary>
        public static void Bar(Rect r, float t, Color c, float was = 0f)
        {
            UI.Fill(r, new Color(0.02f, 0.02f, 0.05f, 0.9f));
            if (was > t) UI.Fill(new Rect(r.x, r.y, Snap(r.width * Mathf.Clamp01(was)), r.height), new Color(1f, 0.92f, 0.78f));
            if (t <= 0f) return;
            float wide = Mathf.Max(Dot, Snap(r.width * Mathf.Clamp01(t)));
            UI.Fill(new Rect(r.x, r.y, wide, r.height), c);
            if (r.height < Dot * 3f) return;
            UI.Fill(new Rect(r.x, r.y, wide, Dot), Color.Lerp(c, Color.white, 0.45f));
            UI.Fill(new Rect(r.x, r.yMax - Dot, wide, Dot), Color.Lerp(c, Color.black, 0.4f));
        }

        /// <summary>One square on the grid of the picture. size: in dots.</summary>
        public static void Spot(Vector2 at, int size, Color c) { float s = size * Dot; UI.Fill(new Rect(Snap(at.x - s / 2f), Snap(at.y - s / 2f), s, s), c); }

        /// <summary>A bow of squares, at so many degrees clockwise from up.</summary>
        public static void Bow(Vector2 middle, float radius, float to, float half, int size, Color c)
        {
            float step = size * Dot / radius * Mathf.Rad2Deg;
            for (float a = -half; a <= half + 0.01f; a += step)
            {
                float r = (to + a) * Mathf.Deg2Rad;
                Spot(middle + new Vector2(Mathf.Sin(r), -Mathf.Cos(r)) * radius, size, c);
            }
        }

        /// <summary>A colour that comes in from the edges, in steps.</summary>
        public static void Edges(Rect v, Color c)
        {
            const int steps = 6;
            const float wide = Dot * 5f;
            for (int i = 0; i < steps; i++) Pixel.Ring(Pixel.Grow(v, -wide * (i + 1)), 0f, wide, UI.Alpha(c, c.a * (1f - i / (float)steps) * (1f - i / (float)steps)));
        }

        /// <summary>Block capitals with a dark edge.</summary>
        public static void Write(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter)
        {
            float by = Mathf.Max(2f, size / 8f);
            for (int k = 0; k < 4; k++) UI.Blocks(new Rect(r.x + (k == 0 ? by : k == 1 ? -by : 0f), r.y + (k == 2 ? by : k == 3 ? -by : 0f), r.width, r.height), text, size, UI.Alpha(Pixel.Ink, c.a), align);
            UI.Blocks(r, text, size, c, align);
        }

        /// <summary>A headline in the middle of a view, on an edge of a darker shade of its own colour.</summary>
        public static void Shout(Rect r, string text, int size, Color c) => Pixel.Title(r, text, Pixel.Fitting(text, r.width - 60f, size), c, Color.Lerp(c, Pixel.Ink, 0.6f));
    }
}
