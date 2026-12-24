using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>Paints the game's textures. Rows run bottom to top.</summary>
    public static class Pixels
    {
        static byte B(float v) => (byte)(Mathf.Clamp01(v) * 255f + 0.5f);

        /// <summary>
        /// Four kinds of noise that tile, one per channel: grit, blotches, big blotches, and streaks along v.
        /// ApexArt.cginc hands it to every shader.
        /// </summary>
        public static Color32[] Noise(int size)
        {
            var random = new System.Random(3);
            // Smooth steps between random numbers on a grid that wraps.
            float[] Grid(int across, int up)
            {
                var g = new float[across * up];
                for (int i = 0; i < g.Length; i++) g[i] = (float)random.NextDouble();
                var o = new float[size * size];
                for (int y = 0; y < size; y++)
                {
                    float fy = (float)y / size * up;
                    int y0 = (int)fy, y1 = (y0 + 1) % up;
                    float ty = fy - y0;
                    ty = ty * ty * (3 - 2 * ty);
                    for (int x = 0; x < size; x++)
                    {
                        float fx = (float)x / size * across;
                        int x0 = (int)fx, x1 = (x0 + 1) % across;
                        float tx = fx - x0;
                        tx = tx * tx * (3 - 2 * tx);
                        o[y * size + x] = Mathf.Lerp(Mathf.Lerp(g[y0 * across + x0], g[y0 * across + x1], tx), Mathf.Lerp(g[y1 * across + x0], g[y1 * across + x1], tx), ty);
                    }
                }
                return o;
            }
            float[] Sum(int across, int up, int layers)
            {
                var o = new float[size * size];
                float weight = 0.5f, total = 0;
                for (int l = 0; l < layers; l++, across *= 2, up *= 2, weight *= 0.55f)
                {
                    float[] g = Grid(across, up);
                    for (int i = 0; i < o.Length; i++) o[i] += g[i] * weight;
                    total += weight;
                }
                // Layers added together crowd round the middle: spread them out again.
                for (int i = 0; i < o.Length; i++) o[i] = Mathf.Clamp01((o[i] / total - 0.5f) * 1.7f + 0.5f);
                return o;
            }
            float[] fine = Sum(64, 64, 2), blotches = Sum(8, 8, 4), big = Sum(3, 3, 4), streaks = Sum(48, 3, 3);
            var px = new Color32[size * size];
            for (int i = 0; i < px.Length; i++)
                px[i] = new Color32(B(fine[i] * 0.6f + (float)random.NextDouble() * 0.4f), B(blotches[i]), B(big[i]), B(streaks[i]));
            return px;
        }

        /// <summary>Plan of the circuit and its side lanes, white on clear. Returns the world-to-texture mapping too.</summary>
        public static Color32[] Map(Sim.Track track, int size, out Vector3 origin, out float scale)
        {
            Vector3 min = track.Frames[0].pos, max = min;
            foreach (var f in track.Frames)
            {
                min = Vector3.Min(min, f.pos);
                max = Vector3.Max(max, f.pos);
            }
            float span = Mathf.Max(max.x - min.x, max.z - min.z) * 1.1f;
            Vector3 mid = (min + max) * 0.5f;
            Vector3 corner = origin = new Vector3(mid.x - span * 0.5f, 0, mid.z - span * 0.5f);
            float k = scale = 1f / span;

            var px = new Color32[size * size];
            void Dab(Vector3 at, float radius, byte strength)
            {
                float cx = (at.x - corner.x) * k * size, cy = (at.z - corner.z) * k * size;
                for (int y = (int)(cy - radius); y <= cy + radius + 1; y++)
                    for (int x = (int)(cx - radius); x <= cx + radius + 1; x++)
                    {
                        float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        byte a = (byte)(B((radius - d) * 0.8f) * strength / 255);
                        ref Color32 p = ref px[y * size + x];
                        if (a > p.a) p = new Color32(255, 255, 255, a);
                    }
            }
            float dab = size / 100f;
            foreach (var fork in track.Forks)
                for (float s = fork.Nose - 20f; s < fork.Rejoin + 20f; s += 2f) Dab(track.At(fork.Lane, s).pos, dab * 0.6f, 190);
            foreach (var f in track.Frames) Dab(f.pos, dab, 255);
            return px;
        }

        /// <summary>A picture for each power-up, drawn from distances: positive inside, in pixels of a 1 x 1 square.</summary>
        public static Color32[] Icon(Sim.Item item, int size) => Picture(size, p => Shape(item, p));

        /// <summary>For the phase glitch: a ball cut into slices that have slipped.</summary>
        public static Color32[] PhaseIcon(int size)
        {
            float[] slip = { 0.02f, -0.20f, 0.24f, -0.10f, 0.16f, 0 };
            return Picture(size, p =>
            {
                float row = (p.y + 0.8f) / 0.3f;
                if (row < 0 || row >= slip.Length) return -1;
                float slice = 0.115f - Mathf.Abs(row - Mathf.Floor(row) - 0.5f) * 0.3f;
                return Mathf.Min(slice, 0.70f - new Vector2(p.x - slip[(int)row], p.y).magnitude);
            });
        }

        static Color32[] Picture(int size, System.Func<Vector2, float> shape)
        {
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = shape(new Vector2((x + 0.5f) / size * 2 - 1, (y + 0.5f) / size * 2 - 1));
                    px[y * size + x] = new Color32(255, 255, 255, B(d * size * 0.5f + 0.5f));
                }
            return px;
        }

        static float Shape(Sim.Item item, Vector2 p)
        {
            float x = Mathf.Abs(p.x), r = p.magnitude;
            switch (item)
            {
                case Sim.Item.Turbo: // three chevrons pointing up
                {
                    float best = -1;
                    for (int i = 0; i < 3; i++)
                    {
                        float middle = 0.42f - i * 0.42f - x * 0.62f;
                        best = Mathf.Max(best, Mathf.Min(0.115f - Mathf.Abs(p.y - middle), 0.62f - x));
                    }
                    return best;
                }
                case Sim.Item.Shield:
                {
                    float low = Mathf.Clamp01((-p.y + 0.25f) / 1.05f), wide = 0.62f * Mathf.Sqrt(Mathf.Clamp01(1 - low * low * 1.02f));
                    float edge = Mathf.Min(Mathf.Min(wide - x, 0.72f - 0.10f * Mathf.Cos(x * 5f) - p.y), p.y + 0.82f);
                    float inner = edge - 0.15f;
                    return Mathf.Max(Mathf.Min(edge, -edge + 0.12f), Mathf.Min(inner, p.x < 0 ? inner : -1));
                }
                case Sim.Item.Seeker: // a rocket flying up to the right
                {
                    float u = (p.x + p.y) * 0.7071f, v = Mathf.Abs(p.x - p.y) * 0.7071f;
                    float body = Mathf.Min(Mathf.Min(u + 0.42f, 0.80f - u), 0.20f * Mathf.Sqrt(Mathf.Clamp01((0.80f - u) / 0.55f)) - v);
                    float fins = Mathf.Min(Mathf.Min(u + 0.62f, -u - 0.10f), Mathf.Min(0.42f - v + Mathf.Min(0, -u - 0.32f), v - 0.0f));
                    float hole = 0.085f - new Vector2(u - 0.28f, v).magnitude, tail = 0.10f * Mathf.Clamp01((u + 0.98f) / 0.3f) - v;
                    float flame = Mathf.Min(tail, Mathf.Min(u + 0.98f, -0.66f - u));
                    return Mathf.Max(Mathf.Min(Mathf.Max(body, fins), -hole), flame);
                }
                case Sim.Item.Mine:
                {
                    float a = Mathf.Atan2(p.y, p.x), spike = Mathf.Abs(Mathf.Repeat(a / (Mathf.PI / 4) + 0.5f, 1) - 0.5f) * Mathf.PI / 4 * r;
                    float ball = 0.50f - r, spikes = Mathf.Min(0.10f * Mathf.Clamp01((0.84f - r) / 0.3f) - spike, 0.84f - r), eye = 0.17f - r, ring = 0.055f - Mathf.Abs(r - 0.27f);
                    return Mathf.Max(Mathf.Min(Mathf.Max(ball, spikes), -ring), eye);
                }
                case Sim.Item.Pulse: // rings of a shockwave
                    return Mathf.Max(0.17f - r, Mathf.Max(0.065f - Mathf.Abs(r - 0.42f), 0.05f - Mathf.Abs(r - 0.74f)));
                case Sim.Item.Wormhole: // two arms winding into the middle
                {
                    float arm = Mathf.Abs(Mathf.Repeat(Mathf.Sqrt(r) * 2.6f + Mathf.Atan2(p.y, p.x) / Mathf.PI, 1) - 0.5f) * 2 * Mathf.Sqrt(r) / 2.6f;
                    float wide = 0.05f + 0.15f * r;
                    return Mathf.Max(Mathf.Min(wide - arm, 0.82f - r), 0.13f - r);
                }
                default: // a question mark
                {
                    var c = p - new Vector2(0, 0.28f);
                    float bow = 0.11f - Mathf.Abs(c.magnitude - 0.34f);
                    if (c.x < 0 && c.y < 0) bow = 0.11f - (c - new Vector2(-0.34f, 0)).magnitude;
                    if (c.x < 0 && c.y < 0) bow = Mathf.Max(bow, 0.11f - (c - new Vector2(0, -0.34f)).magnitude);
                    float stem = Mathf.Min(0.11f - x, Mathf.Min(-p.y + 0.02f, p.y + 0.36f)), dot = 0.14f - (p - new Vector2(0, -0.62f)).magnitude;
                    return Mathf.Max(bow, Mathf.Max(stem, dot));
                }
            }
        }
    }
}
