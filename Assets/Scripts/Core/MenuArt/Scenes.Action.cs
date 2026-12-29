using UnityEngine;

namespace MenuArt
{
    public static partial class Scenes
    {
        /// <summary>Two cars at full boost, on a wet road into a neon sunset.</summary>
        public static Scene Race()
        {
            var s = new Scene
            {
                Eye = V(0.2f, 2.1f, -8f), Target = V(0.1f, 1.12f, 0), Fov = 33f,
                KeyFrom = V(-0.5f, 0.85f, -0.6f), Key = Rgb(0.85f, 0.75f, 1f), KeyPower = 1.1f,
                Above = Rgb(0.55f, 0.32f, 0.85f), Below = Rgb(0.32f, 0.1f, 0.3f),
                RimFrom = V(0.6f, 0.5f, 0.8f), Rim = new Color(1f, 0.4f, 0.4f, 2f), Rim2From = V(-0.8f, 0.4f, 0.5f), Rim2 = new Color(0.2f, 0.7f, 1f, 1.5f),
                Fog = Rgb(0.62f, 0.13f, 0.42f), FogFrom = 12f, FogTo = 75f,
                Backdrop = (x, y) =>
                {
                    const float land = 26f;
                    var c = Color.Lerp(Hex(0xff8a4a), Hex(0xc4256f), Smooth(land, land + 40f, y));
                    c = Color.Lerp(c, Hex(0x3a1363), Smooth(land + 25f, land + 95f, y));
                    c = Color.Lerp(c, Hex(0x0d0a2c), Smooth(land + 70f, land + 170f, y));
                    c = Stars(c, x, y, 0.7f * Smooth(80f, 120f, y));
                    float sun = Far(x - 4f, y - land - 30f);
                    c = Halo(c, sun, 150f, Rgb(1f, 0.35f, 0.4f), 0.7f);
                    bool gap = y < land + 40f && Mathf.Repeat(y - land, 9f) < 1f + (land + 40f - y) * 0.1f;
                    if (!gap) c = Disc(c, sun, 44f, Color.Lerp(Hex(0xff3d7f), Hex(0xffe066), Smooth(land - 5f, land + 70f, y)));
                    // The city, in two rows.
                    for (int row = 0; row < 2; row++)
                    {
                        float wide = row == 0 ? 15f : 23f;
                        int n = Mathf.FloorToInt(x / wide + 50f);
                        float ax = Mathf.Abs((n - 49.5f) * wide), high = land + (row == 0 ? 10f : 2f) + (24f + 50f * Hash(n, row + 3)) * Smooth(12f, 110f, ax);
                        if (y > high) continue;
                        float u = Mathf.Repeat(x / wide + 50f, 1f);
                        c = Color.Lerp(row == 0 ? Hex(0x4a1a68) : Hex(0x1d0d3d), Hex(0xa8286e), 0.45f * Smooth(land + 40f, land, y));
                        int wx = Mathf.FloorToInt(u * 5f), wy = Mathf.FloorToInt(y / 4.4f);
                        if (row == 1 && u > 0.1f && u < 0.9f && Mathf.Repeat(y, 4.4f) > 1.7f && Hash(n * 31 + wx, wy) > 0.66f) c = Hash(n, 77) > 0.5f ? Hex(0x54e4ff) : Hex(0xffb35c);
                        if (high - y < 1.2f && row == 1) c = Hash(n, 77) > 0.5f ? Hex(0x3fd8ff) : Hex(0xff4fa3);
                    }
                    return y < land ? Color.Lerp(c, Rgb(0.62f, 0.13f, 0.42f), Smooth(land, land - 8f, y)) : c;
                },
            };
            s.Ground(0f, new Stuff(p =>
            {
                float edge = Mathf.Abs(p.x);
                if (Mathf.Abs(edge - 1.9f) < 0.05f && Mathf.Repeat(p.z, 3f) < 1.6f) return Hex(0xe8e4ff);
                return Color.Lerp(Hex(0x0e0b1c), Hex(0x241d38), Cloudy(p.x * 1.6f, p.z * 0.6f));
            }, 0.5f) { Mirror = 0.75f });
            for (int i = -1; i <= 1; i += 2)
            {
                var neon = new Stuff(i < 0 ? Rgb(0.1f, 0.85f, 1f) : Rgb(1f, 0.2f, 0.6f), 0.4f, 0f, 2.2f);
                s.Box(V(i * 5.2f, 0.25f, 30f), V(0.3f, 0.5f, 90f), 0.04f, new Stuff(Hex(0x1a1430), 0.5f));
                s.Box(V(i * 5.05f, 0.55f, 30f), V(0.12f, 0.12f, 90f), 0.04f, neon);
                for (int k = 0; k < 5; k++)
                {
                    s.Limb(V(i * 5.6f, 0, 6f + k * 8f), V(i * 5.6f, 4.4f, 6f + k * 8f), 0.08f, 0.06f, Gun);
                    s.Limb(V(i * 5.6f, 4.4f, 6f + k * 8f), V(i * 4f, 4.7f, 6f + k * 8f), 0.07f, 0.07f, neon);
                }
            }
            s.Layer();
            s.Place(V(1.9f, 0, 4.4f), 0, -6f, 0, 1f);
            Racer(s, Rgb(0.05f, 0.3f, 1f), Rgb(0.2f, 0.65f, 1f));
            s.Layer();
            s.Place(V(-0.5f, 0, 0.5f), 0, 8f, -1.5f, 1f);
            Racer(s, Rgb(0.95f, 0.06f, 0.07f), Rgb(1f, 0.25f, 0.12f));
            return s;
        }

        /// <summary>A wedge of a car, 4.4 long, seen from behind; it points away from you.</summary>
        static void Racer(Scene s, Color c, Color glow)
        {
            Stuff paint = new Stuff(c, 0.88f), carbon = new Stuff(Hex(0x15161c), 0.55f), glass = new Stuff(Hex(0x0b0d18), 0.97f), light = new Stuff(Color.Lerp(Rgb(1f, 0.1f, 0.12f), glow, 0.15f), 0.5f, 0f, 3f), hot = new Stuff(Rgb(0.45f, 0.75f, 1f), 0.4f, 0f, 3.4f), stripe = new Stuff(Hex(0xf2f2f6), 0.8f);
            // Side view, pulled across the width.
            Solid Side(float x, float y, float width, Stuff m, float round, params float[] line) => s.Slab(V(x, y, 0), width, m, round, line).Turn(0, -90f, 0);
            Side(0, 0, 1.72f, paint, 0.09f, -2.05f, 0.42f, -2.1f, 0.8f, -1.75f, 0.93f, -0.8f, 0.94f, 0.9f, 0.72f, 2.1f, 0.42f, 2.15f, 0.28f, -1.8f, 0.28f);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Egg(V(i * 0.82f, 0.62f, -1.3f), 0.3f, 0.42f, 0.72f, paint).Join(0.16f); // rear haunches
                s.Egg(V(i * 0.8f, 0.52f, 1.35f), 0.26f, 0.32f, 0.62f, paint).Join(0.14f);
            }
            for (int i = -1; i <= 1; i += 2)
                for (int k = -1; k <= 1; k += 2)
                    s.Tube(V(i * 0.98f, 0.4f, k * 1.33f), 0.47f, 0.6f, 0.03f, carbon).Turn(0, 0, 90f).Cut(0.02f);
            Side(0, 0, 1.16f, glass, 0.12f, -1.35f, 0.9f, -0.62f, 1.26f, 0.05f, 1.28f, 0.95f, 0.76f);
            Side(0, 0.02f, 0.94f, paint, 0.05f, -0.82f, 1.24f, -0.55f, 1.33f, 0f, 1.345f, 0.2f, 1.27f);
            for (int i = -1; i <= 1; i += 2) Side(i * 0.17f, 0.025f, 0.16f, stripe, 0.03f, -0.84f, 1.24f, -0.55f, 1.335f, 0f, 1.35f, 0.2f, 1.275f);
            for (int i = -1; i <= 1; i += 2)
                for (int k = -1; k <= 1; k += 2)
                {
                    s.Tube(V(i * 0.86f, 0.4f, k * 1.33f), 0.4f, 0.34f, 0.06f, new Stuff(Hex(0x101014), 0.35f)).Turn(0, 0, 90f);
                    s.Tube(V(i * 1.03f, 0.4f, k * 1.33f), 0.25f, 0.06f, 0.02f, Steel).Turn(0, 0, 90f);
                }
            // The back: a bar of light, a diffuser, two exhausts and a wing.
            s.Box(V(0, 0.62f, -2.14f), V(1.56f, 0.3f, 0.16f), 0.05f, carbon);
            s.Box(V(0, 0.7f, -2.23f), V(1.46f, 0.06f, 0.05f), 0.02f, light);
            for (int i = -1; i <= 1; i += 2) s.Box(V(i * 0.6f, 0.6f, -2.23f), V(0.24f, 0.14f, 0.05f), 0.02f, light);
            s.Box(V(0, 0.32f, -2.05f), V(1.4f, 0.24f, 0.3f), 0.04f, carbon);
            for (int i = -2; i <= 2; i++) s.Box(V(i * 0.27f, 0.25f, -2.18f), V(0.035f, 0.26f, 0.3f), 0.01f, carbon);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Tube(V(i * 0.24f, 0.47f, -2.2f), 0.13f, 0.2f, 0.03f, Steel).Turn(90f, 0, 0);
                s.Tube(V(i * 0.24f, 0.47f, -2.29f), 0.095f, 0.06f, 0.01f, hot).Turn(90f, 0, 0);
                s.Box(V(i * 0.58f, 1.03f, -1.85f), V(0.06f, 0.34f, 0.28f), 0.02f, carbon);
                s.Box(V(i * 0.95f, 1.23f, -1.97f), V(0.05f, 0.24f, 0.48f), 0.02f, paint);
                s.Light(V(i * 0.3f, 0.45f, -2.75f), new Color(0.3f, 0.6f, 1f, 2f), 1.8f);
            }
            s.Box(V(0, 1.22f, -1.97f), V(1.9f, 0.06f, 0.42f), 0.025f, carbon).Turn(-8f, 0, 0);
            s.Box(V(0, 1.265f, -2.15f), V(1.88f, 0.035f, 0.04f), 0.01f, new Stuff(glow, 0.4f, 0f, 1.6f));
            for (int i = -1; i <= 1; i += 2) s.Mark(V(i * 0.24f, 0.47f, -2.33f));
            s.Light(V(0, 0.1f, -0.2f), new Color(glow.r, glow.g, glow.b, 2.5f), 2.6f);
        }

        /// <summary>Brick and Dot trade punches: fist on fist, in the game's ink and sunshine colours.</summary>
        public static Scene Fight()
        {
            Color ink = Hex(0x2b0d2e), sun = Hex(0xffc21a), paper = Hex(0xfff8e0);
            var s = new Scene
            {
                Eye = V(0, 1.35f, -9f), Target = V(0, 1.32f, 0), Fov = 26f,
                KeyFrom = V(-0.15f, 0.85f, -0.7f), Key = Rgb(1f, 0.96f, 0.85f), KeyPower = 1.8f,
                Above = Rgb(0.75f, 0.6f, 0.75f), Below = Rgb(0.45f, 0.18f, 0.4f),
                RimFrom = V(0.7f, 0.4f, 0.7f), Rim = new Color(1f, 0.8f, 0.3f, 2.6f), Rim2From = V(-0.7f, 0.4f, 0.7f), Rim2 = new Color(1f, 0.8f, 0.3f, 2.6f),
                Backdrop = (x, y) =>
                {
                    float d = Far(x, y - 14f), a = Mathf.Atan2(y - 14f, x);
                    var c = Mathf.Sin(a * 13f) > 0f ? Hex(0xff9414) : Hex(0xffae14);
                    c = Color.Lerp(c, Hex(0xe8590c), Smooth(90f, 230f, d) * 0.8f);
                    // Print dots that shrink towards the middle.
                    float u = (x + y) / 11f, v = (x - y) / 11f, dot = Far(Mathf.Repeat(u, 1f) - 0.5f, Mathf.Repeat(v, 1f) - 0.5f);
                    if (dot < 0.42f * Smooth(95f, 215f, d)) c = Color.Lerp(c, Hex(0xcf3a12), 0.55f);
                    c = Disc(c, d, 92f, sun);
                    c = Disc(c, d, 74f, Hex(0xffd75a));
                    return c;
                },
            };
            s.Ground(-0.6f, new Stuff(p =>
            {
                float stripes = Mathf.Repeat(p.x * 0.8f + p.z * 0.2f, 1f);
                return p.z > 2.8f ? Hex(0x642a6a) : stripes < 0.06f ? ink : Hex(0x4a1a4f);
            }, 0.4f));
            s.Layer();
            s.Place(V(1.27f, 0.02f, 0), 0, -28f, 5f, 0.9f);
            Fighter(s, Hex(0x1746e0), Hex(0x0c2c9c), paper, false);
            s.Layer();
            s.Place(V(-1.27f, 0.02f, 0), 0, 28f, -5f, 0.9f);
            Fighter(s, Hex(0xdf1450), Hex(0x8a0a3a), paper, true);
            // Where the fists meet.
            s.Layer((x, y) =>
            {
                float dx = x, dy = y + 11f, d = Far(dx, dy), a = Mathf.Atan2(dy, dx) + 0.2f;
                float Spikes(float inner, float outer, float n) { float k = Mathf.Abs(Mathf.Repeat(a * n / (2f * Mathf.PI), 1f) - 0.5f) * 2f; return Mathf.Lerp(inner, outer * (0.8f + 0.35f * Hash(Mathf.FloorToInt(a * n / (2f * Mathf.PI) + 30f), 5)), k); }
                float big = Spikes(20f, 62f, 11f) - d, small = Spikes(13f, 40f, 11f) - d;
                var c = Color.Lerp(ink, Color.Lerp(Hex(0xffe48a), paper, Mathf.Clamp01(small)), Mathf.Clamp01(big - 3.2f));
                c.a = Mathf.Clamp01(big + 0.5f);
                return c;
            });
            return s;
        }

        /// <summary>A little boxer whose head is a square or a ball, punching to the right (square) or left.</summary>
        static void Fighter(Scene s, Color main, Color deep, Color paper, bool square)
        {
            float f = square ? 1f : -1f; // which way is forward
            Stuff body = new Stuff(main, 0.55f), dark = new Stuff(deep, 0.5f), white = new Stuff(paper, 0.7f), ink = new Stuff(Hex(0x2b0d2e), 0.5f);
            if (square) s.Box(V(0, 1.75f, 0), V(1.06f, 1.02f, 0.92f), 0.16f, body);
            else s.Ball(V(0, 1.75f, 0), 0.6f, body);
            // A headband with its ends flying.
            if (square) s.Box(V(0, 2f, 0), V(1.12f, 0.2f, 0.98f), 0.07f, white);
            else s.Tube(V(0, 1.98f, 0), 0.6f, 0.2f, 0.06f, white);
            for (int i = 0; i < 2; i++)
            {
                Vector3 from = V(-f * 0.55f, 1.99f - i * 0.05f, 0.1f), mid = from + V(-f * 0.34f, 0.14f - i * 0.24f, 0.05f), end = mid + V(-f * 0.34f, -0.05f - i * 0.14f, 0f);
                s.Limb(from, mid, 0.06f, 0.075f, white);
                s.Limb(mid, end, 0.075f, 0.03f, white).Join(0.02f);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                float ex = f * 0.13f + i * 0.21f;
                s.Egg(V(ex, 1.72f, square ? -0.44f : -0.52f), 0.12f, 0.16f, 0.09f, White);
                s.Egg(V(ex + f * 0.045f, 1.71f, square ? -0.51f : -0.59f), 0.055f, 0.08f, 0.04f, Black);
                s.Limb(V(ex - 0.13f, 1.86f - 0.06f * i, square ? -0.5f : -0.57f), V(ex + 0.13f, 1.86f + 0.06f * i, square ? -0.5f : -0.57f), 0.045f, 0.045f, ink);
            }
            s.Limb(V(f * 0.02f, 1.43f, square ? -0.47f : -0.5f), V(f * 0.26f, 1.47f, square ? -0.47f : -0.49f), 0.035f, 0.035f, ink);
            // Body, belt and legs, leaning into the punch.
            s.Limb(V(-f * 0.12f, 1.06f, 0), V(-f * 0.24f, 0.56f, 0), 0.31f, 0.27f, body);
            s.Limb(V(-f * 0.43f, 0.6f, -0.16f), V(f * 0.02f, 0.68f, -0.18f), 0.12f, 0.12f, ink);
            s.Limb(V(-f * 0.1f, 0.42f, -0.1f), V(f * 0.3f, 0.02f, -0.2f), 0.2f, 0.16f, dark);
            s.Limb(V(f * 0.3f, 0.02f, -0.2f), V(f * 0.24f, -0.5f, -0.1f), 0.16f, 0.13f, dark).Join(0.05f);
            s.Limb(V(-f * 0.32f, 0.42f, 0.08f), V(-f * 0.72f, 0.02f, 0.1f), 0.2f, 0.16f, dark);
            s.Limb(V(-f * 0.72f, 0.02f, 0.1f), V(-f * 0.98f, -0.45f, 0.15f), 0.16f, 0.13f, dark).Join(0.05f);
            s.Egg(V(f * 0.32f, -0.56f, -0.14f), 0.27f, 0.13f, 0.18f, white);
            s.Egg(V(-f * 0.94f, -0.56f, 0.12f), 0.25f, 0.13f, 0.18f, white);
            // One fist forward, one on guard.
            s.Limb(V(f * 0.12f, 1.08f, -0.24f), V(f * 0.92f, 1.24f, -0.34f), 0.16f, 0.14f, body);
            s.Box(V(f * 1.2f, 1.3f, -0.36f), V(0.52f, 0.5f, 0.5f), 0.17f, white);
            s.Tube(V(f * 0.96f, 1.26f, -0.35f), 0.2f, 0.12f, 0.04f, dark).Turn(0, 0, 90f);
            s.Limb(V(-f * 0.4f, 1.02f, -0.1f), V(-f * 0.62f, 0.8f, -0.42f), 0.15f, 0.13f, body);
            s.Limb(V(-f * 0.62f, 0.8f, -0.42f), V(-f * 0.32f, 1.1f, -0.66f), 0.13f, 0.12f, body).Join(0.04f);
            s.Box(V(-f * 0.24f, 1.18f, -0.72f), V(0.42f, 0.42f, 0.4f), 0.15f, white);
        }

        /// <summary>A red and a blue can paint the rooftops of a block city at midnight, in paint that glows.</summary>
        public static Scene Spray()
        {
            var s = new Scene
            {
                Eye = V(0, 3.4f, -9.5f), Target = V(0, 1.25f, 0), Fov = 29f,
                KeyFrom = V(-0.5f, 0.85f, -0.45f), Key = Rgb(0.7f, 0.72f, 1f), KeyPower = 0.7f,
                Above = Rgb(0.2f, 0.15f, 0.42f), Below = Rgb(0.3f, 0.12f, 0.45f),
                RimFrom = V(0.8f, 0.4f, 0.6f), Rim = new Color(0.3f, 0.5f, 1f, 1.1f), Rim2From = V(-0.8f, 0.4f, 0.6f), Rim2 = new Color(1f, 0.25f, 0.35f, 1.1f),
                Fog = Hex(0x2c1758), FogFrom = 11f, FogTo = 40f,
                Backdrop = (x, y) =>
                {
                    var c = Color.Lerp(Hex(0x4b2480), Hex(0x0e0e30), Smooth(0f, 110f, y));
                    if (y > 30f) c = Stars(c, x, y, 0.9f);
                    float moon = Far(x - 6f, y - 118f);
                    c = Halo(c, moon, 90f, Hex(0x6a4cc0), 0.5f);
                    c = Disc(c, moon, 21f, Color.Lerp(Hex(0xe9e4fb), Hex(0xbdb4dc), Smooth(0.5f, 0.6f, Cloudy(x * 0.05f, y * 0.05f))));
                    var sea = SeaOfClouds(x, y, 22f, Hex(0x4a2f8c), Hex(0x24124c), Hex(0x6a46b4));
                    return sea.a > 0f ? sea : c;
                },
            };
            Stuff Paint(float left) => new Stuff(p =>
            {
                float wave = p.x + left + 0.9f * (Cloudy(p.x * 0.8f, p.z * 0.8f) - 0.5f);
                int bx = Mathf.FloorToInt(p.x / 0.5f + 40f), bz = Mathf.FloorToInt(p.z / 0.5f + 40f), by = Mathf.FloorToInt(p.y / 0.5f + 40f);
                float u = Mathf.Repeat(p.x / 0.5f + 40f, 1f), v = Mathf.Repeat(p.z / 0.5f + 40f, 1f), w = Mathf.Repeat(p.y / 0.5f + 40f, 1f), n = Hash(bx * 13 + by, bz);
                bool seam = (u < 0.05f ? 1 : 0) + (v < 0.05f ? 1 : 0) + (w < 0.05f ? 1 : 0) > 0;
                bool bare = Mathf.Abs(wave + (n - 0.5f) * 0.9f) < 0.3f || n > 0.93f;
                if (bare) return Shade(Hex(0x3a3560), seam ? 0.6f : 0.9f + 0.2f * n);
                float thick = 0.5f + 0.5f * Mathf.Sin((p.z + p.y) * 13f + 5f * Cloudy(p.x * 1.6f, p.z * 1.6f)); // back and forth with the can
                var c = Color.Lerp(wave < 0f ? Hex(0xff2a30) : Hex(0x1668ff), wave < 0f ? Hex(0xff8a78) : Hex(0x7fb4ff), 0.15f + 0.45f * thick);
                c.a = seam ? 1.15f : 1.55f; // glows
                return c;
            }, 0.35f);
            s.Box(V(0, -2f, 0.6f), V(6.4f, 4f, 4.4f), 0.03f, Paint(0f));
            s.Box(V(-2.6f, 0.45f, 2.2f), V(1.2f, 1f, 1.2f), 0.03f, Paint(-2.6f));
            s.Box(V(2.35f, 0.7f, 2.3f), V(1.4f, 1.5f, 1f), 0.03f, Paint(2.4f));
            for (int i = 0; i < 6; i++)
            {
                float x = new[] { -5.6f, 5.8f, -3.2f, 3.6f, -9f, 9.4f }[i], z = new[] { 7f, 8f, 13f, 14f, 15f, 17f }[i], high = 5f + 2.6f * Hash(i, 11);
                s.Box(V(x, high / 2f - 5f, z), V(2.6f, high, 2.6f), 0.03f, Paint(i % 2 == 0 ? -1.2f : 1.2f));
            }
            s.Layer();
            s.Place(V(1.2f, 1.14f, -0.1f), -8f, -20f, -15f, 0.92f);
            Can(s, Hex(0x1668ff), Hex(0x6ff0ff), -1f);
            s.Layer();
            s.Place(V(-1.16f, 1.1f, -0.75f), -8f, 20f, 15f, 1f);
            Can(s, Hex(0xff2a30), Hex(0xff9a5c), 1f);
            return s;
        }

        /// <summary>A dark spray can about 2.6 tall, around its middle, with a glowing label and cap. side: which way it sprays.</summary>
        static void Can(Scene s, Color c, Color hot, float side)
        {
            Stuff paint = new Stuff(p =>
            {
                float a = Mathf.Atan2(p.x, -p.z);
                float drip = 0.1f + 0.12f * Mathf.Sin(a * 7f) + 0.08f * Mathf.Sin(a * 13f + 1f);
                if (p.y < 0.42f + drip && !(p.y < -0.62f && p.y > -0.7f)) return Hex(0x3c3866);
                var shine = Color.Lerp(c, hot, 0.12f);
                shine.a = 1.8f;
                return shine;
            }, 0.8f), cap = new Stuff(hot, 0.5f, 0f, 0.9f), metal = new Stuff(Hex(0x6a6796), 0.7f, 0.6f), dark = new Stuff(Hex(0x1a1c24), 0.6f);
            s.Tube(V(0, -0.1f, 0), 0.62f, 1.9f, 0.05f, paint);
            s.Ring(V(0, -1.04f, 0), 0.6f, 0.06f, metal);
            s.Ring(V(0, 0.86f, 0), 0.58f, 0.065f, metal);
            s.Spun(V(0, 0.86f, 0), metal, 0.02f, true, 0f, 0.32f, 0.2f, 0.32f, 0.26f, 0.26f, 0.42f, 0.18f, 0.55f, 0.02f);
            s.Tube(V(0, 1.28f, 0), 0.17f, 0.26f, 0.05f, metal);
            s.Tube(V(0, 1.44f, 0), 0.2f, 0.2f, 0.05f, cap);
            s.Limb(V(side * 0.1f, 1.44f, -0.12f), V(side * 0.17f, 1.44f, -0.2f), 0.05f, 0.05f, dark);
            s.Mark(V(side * 0.22f, 1.44f, -0.26f));
            // A face, because everyone here has one.
            for (int i = -1; i <= 1; i += 2)
            {
                s.Egg(V(i * 0.2f, 0.06f, -0.56f), 0.125f, 0.17f, 0.08f, White);
                s.Egg(V(i * 0.2f - side * 0.04f, 0.05f, -0.63f), 0.06f, 0.09f, 0.04f, Black);
                s.Limb(V(i * 0.08f, 0.24f, -0.63f), V(i * 0.33f, 0.33f, -0.55f), 0.035f, 0.035f, cap);
            }
            s.Limb(V(-0.12f, -0.24f, -0.61f), V(0.12f, -0.2f, -0.61f), 0.03f, 0.03f, cap);
        }

        /// <summary>Two halves of a stage, and as layers: six faces and two tumbles of a red die, then of a blue one.</summary>
        public static Scene Dice()
        {
            var s = new Scene
            {
                Eye = V(0, 5.2f, -8f), Target = V(0, 0.1f, 0), Fov = 30f, Loose = true,
                KeyFrom = V(-0.45f, 0.85f, -0.4f), Key = Rgb(1f, 0.96f, 0.9f), KeyPower = 1.8f,
                Above = Rgb(0.6f, 0.6f, 0.75f), Below = Rgb(0.35f, 0.25f, 0.35f),
                RimFrom = V(0.8f, 0.4f, 0.6f), Rim = new Color(0.6f, 0.75f, 1f, 2.4f), Rim2From = V(-0.8f, 0.4f, 0.6f), Rim2 = new Color(1f, 0.6f, 0.5f, 2.4f),
                Backdrop = (x, y) =>
                {
                    float side = x - y * 0.27f, d = Far(x, y);
                    var c = side < 0f ? Color.Lerp(Hex(0xc8262a), Hex(0x4a0d14), Smooth(10f, 190f, d)) : Color.Lerp(Hex(0x1f63d8), Hex(0x0b1c4c), Smooth(10f, 190f, d));
                    // Slanted streaks rushing at each other.
                    float lane = Mathf.Floor(y / 7f), at = Mathf.Repeat(side / 90f + Hash((int)lane + 60, 4) * 3f, 1f);
                    if (Hash((int)lane + 60, 9) > 0.45f && Mathf.Repeat(y, 7f) < 3.4f && at < 0.45f) c = Plus(c, side < 0f ? Rgb(1f, 0.35f, 0.25f) : Rgb(0.3f, 0.6f, 1f), 0.16f * Mathf.Sin(at / 0.45f * Mathf.PI));
                    float slash = Mathf.Abs(side);
                    c = Halo(c, slash, 40f, Rgb(1f, 0.85f, 0.7f), 0.55f);
                    return Disc(c, slash, 2.2f, Hex(0xfff3dc));
                },
            };
            for (int side = 0; side < 2; side++)
            {
                Stuff body = new Stuff(side == 0 ? Red : Blue, 0.8f), pip = new Stuff(Hex(0xfffaf0), 0.5f, 0f, 0.15f);
                for (int pose = 0; pose < 8; pose++)
                {
                    s.Layer();
                    // Which way to roll the die so that this face ends on top; the last two are in mid-air.
                    float x = pose == 1 ? -90f : pose == 4 ? 90f : pose == 5 ? 180f : 0f, z = pose == 2 ? 90f : pose == 3 ? -90f : 0f;
                    var turn = pose < 6 ? Spin.Euler(x, 0, z).Then(Spin.Euler(0, side == 0 ? 28f : -30f, 0)) : pose == 6 ? Spin.Euler(38f, 20f, 47f) : Spin.Euler(-32f, 65f, 24f);
                    Die(s, turn, body, pip);
                }
            }
            return s;
        }

        static void Die(Scene s, Spin turn, Stuff body, Stuff pip)
        {
            s.Place(turn, 0.62f);
            s.Box(default, V(2f, 2f, 2f), 0.34f, body);
            for (int face = 1; face <= 6; face++)
                for (int u = -1; u <= 1; u++)
                    for (int v = -1; v <= 1; v++)
                    {
                        bool on = u == 0 && v == 0 ? face % 2 == 1 : u == 0 ? false : v == 0 ? face == 6 : u == v ? face >= 2 : face >= 4;
                        if (!on) continue;
                        const float d = 1.1f, step = 0.48f;
                        // 1 on top and 6 below, 2 in front and 5 behind, 3 to the right and 4 to the left.
                        Vector3 at = face == 1 ? V(u * step, d, v * step) : face == 6 ? V(u * step, -d, v * step) : face == 2 ? V(u * step, v * step, -d) : face == 5 ? V(u * step, v * step, d) : face == 3 ? V(d, u * step, v * step) : V(-d, u * step, v * step);
                        s.Ball(at, face == 1 ? 0.3f : 0.24f, pip).Cut(0.03f);
                    }
        }
    }
}
