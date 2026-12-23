using System;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>Paints the game's textures. Rows run bottom to top.</summary>
    public static class Pixels
    {
        static byte B(float v) => (byte)(Mathf.Clamp01(v) * 255f + 0.5f);
        static Color32 Rgb(float r, float g, float b) => new Color32(B(r), B(g), B(b), 255);

        /// <summary>Tarmac: 19 m across, 24 m along.</summary>
        public static Color32[] Road(int w, int h)
        {
            var random = new System.Random(3);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float m = ((x + 0.5f) / w - 0.5f) * 19f, along = (float)y / h;
                    float a = Mathf.Abs(m);
                    float g = 0.085f + (float)random.NextDouble() * 0.035f;
                    // Rubbered-in racing line.
                    g -= 0.02f * Mathf.Exp(-(a - 2.2f) * (a - 2.2f) * 1.5f);
                    Color32 c = Rgb(g, g, g * 1.12f);
                    if (Mathf.Abs(a - 3.1f) < 0.09f && along < 0.42f) c = Rgb(0.72f, 0.72f, 0.72f);
                    if (Mathf.Abs(a - 8.6f) < 0.10f) c = Rgb(0.85f, 0.85f, 0.85f);
                    if (a > 8.95f) c = (y * 8 / h) % 2 == 0 ? Rgb(0.62f, 0.05f, 0.10f) : Rgb(0.78f, 0.78f, 0.78f);
                    px[y * w + x] = c;
                }
            return px;
        }

        /// <summary>Lit windows on black, used as an emission map. 8 x 8 windows.</summary>
        public static Color32[] Windows(int size, int seed, bool warm)
        {
            var random = new System.Random(seed);
            var px = new Color32[size * size];
            int cell = size / 8;
            for (int cy = 0; cy < 8; cy++)
            {
                bool darkFloor = random.NextDouble() < 0.2;
                for (int cx = 0; cx < 8; cx++)
                {
                    float level = random.NextDouble() < (darkFloor ? 0.12 : 0.5) ? 0.25f + 0.75f * (float)random.NextDouble() : 0.015f;
                    Color32 c = warm ? Rgb(level, level * 0.66f, level * 0.34f) : Rgb(level * 0.45f, level * 0.75f, level);
                    for (int y = cell / 4; y < cell * 3 / 4; y++)
                        for (int x = cell / 6; x < cell - cell / 6; x++)
                            px[(cy * cell + y) * size + cx * cell + x] = c;
                }
            }
            for (int i = 0; i < px.Length; i++) px[i].a = 255;
            return px;
        }

        /// <summary>Street grid seen from above, used as an emission map. One city block.</summary>
        public static Color32[] Streets(int size)
        {
            var random = new System.Random(11);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int half = size / 2;
                    float d = Mathf.Min(Mathf.Abs(x % half - half / 2), Mathf.Abs(y % half - half / 2)) / (float)size;
                    float g = Mathf.Exp(-d * d * 1800f) * (0.55f + 0.45f * (float)random.NextDouble());
                    px[y * size + x] = Rgb(g * 0.9f, g * 0.42f, g * 0.16f);
                }
            return px;
        }

        /// <summary>Chevrons that point up the texture (forward along the road).</summary>
        public static Color32[] Chevron(int size)
        {
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / size - 0.5f), v = (y + 0.5f) / size;
                    float band = Mathf.Repeat(v + u * 0.9f, 0.5f);
                    float g = band < 0.24f ? 1f : 0.10f;
                    px[y * size + x] = Rgb(g, g, g);
                }
            return px;
        }

        /// <summary>A row of arrows that point right.</summary>
        public static Color32[] Arrow(int size)
        {
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, v = Mathf.Abs((y + 0.5f) / size - 0.5f);
                    bool on = v < 0.42f && Mathf.Repeat(u + v * 0.55f, 0.5f) < 0.23f;
                    px[y * size + x] = on ? Rgb(1, 1, 1) : Rgb(0.02f, 0.02f, 0.02f);
                }
            return px;
        }

        public static Color32[] Checker(int size)
        {
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float g = (x * 4 / size + y * 4 / size) % 2 == 0 ? 0.9f : 0.02f;
                    px[y * size + x] = Rgb(g, g, g);
                }
            return px;
        }

        /// <summary>Soft round dot for particles, white with alpha.</summary>
        public static Color32[] Dot(int size)
        {
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2 - 1, v = (y + 0.5f) / size * 2 - 1;
                    float a = Mathf.Clamp01(1 - Mathf.Sqrt(u * u + v * v));
                    px[y * size + x] = new Color32(255, 255, 255, B(a * a));
                }
            return px;
        }

        /// <summary>Plan of the circuit, white on clear. Returns the world-to-texture mapping too.</summary>
        public static Color32[] Map(Sim.Track track, int size, out Vector3 origin, out float scale)
        {
            Vector3 min = track.Frames[0].pos, max = min;
            foreach (var f in track.Frames)
            {
                min = new Vector3(Mathf.Min(min.x, f.pos.x), 0, Mathf.Min(min.z, f.pos.z));
                max = new Vector3(Mathf.Max(max.x, f.pos.x), 0, Mathf.Max(max.z, f.pos.z));
            }
            float span = Mathf.Max(max.x - min.x, max.z - min.z) * 1.1f;
            Vector3 mid = (min + max) * 0.5f;
            origin = new Vector3(mid.x - span * 0.5f, 0, mid.z - span * 0.5f);
            scale = 1f / span;

            var px = new Color32[size * size];
            const float radius = 3.2f;
            foreach (var f in track.Frames)
            {
                float cx = (f.pos.x - origin.x) * scale * size, cy = (f.pos.z - origin.z) * scale * size;
                for (int y = (int)(cy - radius); y <= cy + radius + 1; y++)
                    for (int x = (int)(cx - radius); x <= cx + radius + 1; x++)
                    {
                        float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        byte a = B((radius - d) * 0.8f);
                        ref Color32 p = ref px[y * size + x];
                        if (a > p.a) p = new Color32(255, 255, 255, a);
                    }
            }
            return px;
        }
    }
}
