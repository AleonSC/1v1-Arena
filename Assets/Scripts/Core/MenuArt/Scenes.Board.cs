using UnityEngine;

namespace MenuArt
{
    public static partial class Scenes
    {
        static Stuff Lacquer(Color c) => new Stuff(c, 0.72f);

        /// <summary>A blue knight charges at the red king across a board in a candle-lit hall.</summary>
        public static Scene Chess()
        {
            var s = new Scene
            {
                Eye = V(0, 2.5f, -9f), Target = V(0, 1.42f, 0), Fov = 28f,
                KeyFrom = V(-0.55f, 0.75f, -0.55f), Key = Rgb(1f, 0.87f, 0.68f), KeyPower = 1.8f,
                Above = Rgb(0.42f, 0.38f, 0.6f), Below = Rgb(0.4f, 0.24f, 0.16f),
                RimFrom = V(0.8f, 0.4f, 0.7f), Rim = new Color(1f, 0.62f, 0.28f, 2.2f), Rim2From = V(-0.8f, 0.5f, 0.7f), Rim2 = new Color(0.4f, 0.6f, 1f, 1.6f),
                Backdrop = Hall, Fog = Rgb(0.11f, 0.065f, 0.075f), FogFrom = 9f, FogTo = 22f,
            };
            s.Ground(0f, new Stuff(p =>
            {
                float x = p.x / 1.5f + 0.5f, z = p.z / 1.5f + 0.28f;
                bool dark = (Mathf.FloorToInt(x) + Mathf.FloorToInt(z) & 1) == 0;
                float vein = Cloudy(p.x * 1.3f + (dark ? 9f : 0f), p.z * 1.3f + p.x);
                return dark ? Color.Lerp(Hex(0x3a1d14), Hex(0x5d3320), vein) : Color.Lerp(Hex(0x9a6d40), Hex(0xcfa876), vein);
            }, 0.2f) { Mirror = 0.22f });
            // Onlookers in the dark.
            s.Place(V(-3.1f, 0, 4.2f), size: 0.8f); Rook(s, Lacquer(Red));
            s.Place(V(3.3f, 0, 4.6f), size: 0.8f); Rook(s, Lacquer(Blue));
            s.Place(V(-1.3f, 0, 5.8f), size: 0.72f); Pawn(s, Lacquer(Red));
            s.Place(V(1.45f, 0, 6.2f), size: 0.72f); Pawn(s, Lacquer(Blue));

            s.Layer();
            s.Place(V(-0.98f, 0, 0.35f), size: 1.02f); King(s, Lacquer(Red));
            s.Layer();
            s.Place(V(1.08f, 0.36f, -0.35f), 0, 0, 11f, 1.05f); Knight(s, Lacquer(Blue), -1f);
            return s;
        }

        static Color Hall(float x, float y)
        {
            var c = Color.Lerp(Hex(0x2a1613), Hex(0x120b16), Smooth(-20, 140, y));
            // Tall windows with moonlight.
            for (int i = -1; i <= 1; i++)
            {
                float wx = x - i * 104f, half = 21f, top = 96f;
                float inside = y < top ? half - Mathf.Abs(wx) : half - Far(wx, (y - top) * 0.7f);
                if (inside > 0f && y > 6f)
                {
                    bool bar = Mathf.Abs(wx) < 1.4f || Mathf.Repeat(y, 27f) < 2.4f || inside < 2f;
                    c = bar ? Hex(0x1a1016) : Color.Lerp(Hex(0x2e4a86), Hex(0x86a9e8), Smooth(0f, 150f, y + 20f * Noise(x * 0.05f, y * 0.05f)) * 0.85f);
                }
                c = Halo(c, Far(wx, y - 70f), 85f, Rgb(0.25f, 0.4f, 0.8f), 0.45f);
            }
            for (int i = 0; i < 11; i++)
            {
                float cx = (i - 5) * 31f + 14f * Hash(i, 3), cy = 18f + 26f * Hash(i, 9), d = Far(x - cx, (y - cy) * 0.8f);
                c = Halo(c, d, 34f, Rgb(1f, 0.55f, 0.2f), 0.75f);
                c = Disc(c, d, 2.6f + 3.5f * Hash(i, 5), new Color(1f, 0.85f, 0.55f));
            }
            return c;
        }

        /// <summary>A sunny picnic: the red disc leaps over the blue one.</summary>
        public static Scene Checkers()
        {
            var s = new Scene
            {
                Eye = V(0, 5.4f, -7.4f), Target = V(0, 0.55f, 0.1f), Fov = 29f,
                KeyFrom = V(-0.6f, 0.75f, -0.1f), Key = Rgb(1f, 0.95f, 0.8f), KeyPower = 1.9f,
                Above = Rgb(0.5f, 0.72f, 0.98f), Below = Rgb(0.42f, 0.42f, 0.2f),
                Rim = new Color(1f, 0.95f, 0.7f, 1.2f),
                Backdrop = (x, y) =>
                {
                    var c = Color.Lerp(Hex(0x4d9a35), Hex(0xa9dd55), Cloudy(x * 0.03f, y * 0.05f) + y * 0.002f);
                    for (int i = 0; i < 14; i++)
                    {
                        float d = Far(x - (Hash(i, 1) - 0.5f) * 320f, y - 60f - 90f * Hash(i, 2)), r = 7f + 13f * Hash(i, 3);
                        c = Color.Lerp(c, Rgb(1f, 1f, 0.75f), Mathf.Clamp01((r - d) * 0.6f) * 0.28f);
                    }
                    return c;
                },
            };
            const float cell = 1.25f;
            Stuff light = new Stuff(p => Color.Lerp(Hex(0xe8c88c), Hex(0xcb9f5d), Grain(p)), 0.5f), rim = new Stuff(p => Color.Lerp(Hex(0x7a4522), Hex(0x59300f), Grain(p)), 0.55f);
            s.Ground(-0.62f, new Stuff(p => // the picnic cloth
            {
                bool a = Mathf.Repeat(p.x + p.z * 0.2f, 1.1f) < 0.55f, b = Mathf.Repeat(p.z - p.x * 0.2f, 1.1f) < 0.55f;
                return a && b ? Hex(0xd8352f) : a || b ? Hex(0xee8f86) : Hex(0xfaf3ea);
            }, 0.1f));
            s.Place(V(0.1f, 0, 0.5f), 0, 12f, 0);
            s.Box(V(0, -0.36f, 0), V(cell * 6.7f, 0.5f, cell * 6.7f), 0.1f, rim);
            s.Box(V(0, -0.2f, 0), V(cell * 6f, 0.4f, cell * 6f), 0.02f, new Stuff(p =>
            {
                bool dark = (Mathf.FloorToInt(p.x / cell + 20f) + Mathf.FloorToInt(p.z / cell + 20f) & 1) == 0;
                return dark ? Color.Lerp(Hex(0x1f5a38), Hex(0x123a24), Grain(p)) : light.Paint(p);
            }, 0.55f));
            Disc(s, V(-2.5f * cell, 0, 0.5f * cell), Red, false);
            Disc(s, V(-1.5f * cell, 0, 1.5f * cell), Red, false);
            Disc(s, V(1.5f * cell, 0, 1.5f * cell), Blue, false);
            Disc(s, V(2.5f * cell, 0, 0.5f * cell), Blue, false);
            Disc(s, V(0.5f * cell, 0, 2.5f * cell), Blue, false);
            Disc(s, V(2.5f * cell, 0, -1.5f * cell), Red, true);
            s.Layer();
            s.Place(V(0.42f, 0, -0.28f), 0, 12f, 0, 1.18f);
            Disc(s, default, Blue, true);
            s.Layer();
            s.Place(V(-0.62f, 1.5f, -0.75f), -18f, 10f, 20f, 1.42f);
            Disc(s, default, Red, true);
            return s;
        }

        static float Grain(Vector3 p) => Noise(p.x * 0.9f + 0.4f * Noise(p.x * 2f, p.z), p.z * 9f) * 0.7f + Noise(p.x * 3f, p.z * 26f) * 0.3f;

        static void Disc(Scene s, Vector3 at, Color c, bool king)
        {
            Stuff m = new Stuff(c, 0.75f);
            s.Tube(at + V(0, 0.15f, 0), 0.54f, 0.3f, 0.07f, m);
            s.Tube(at + V(0, 0.33f, 0), 0.4f, 0.14f, 0.05f, m).Cut(0.03f);
            for (int i = 0; i < 20; i++) // the grip around the edge
            {
                float a = i * Mathf.PI / 10f;
                s.Limb(at + V(Mathf.Cos(a) * 0.555f, 0.1f, Mathf.Sin(a) * 0.555f), at + V(Mathf.Cos(a) * 0.555f, 0.2f, Mathf.Sin(a) * 0.555f), 0.022f, 0.022f, m).Cut(0.02f);
            }
            s.Ring(at + V(0, 0.285f, 0), 0.44f, 0.032f, king ? Gold : m);
            if (!king) s.Tube(at + V(0, 0.27f, 0), 0.2f, 0.06f, 0.025f, m);
            else s.Slab(at + V(0, 0.28f, 0), 0.07f, Gold, 0.02f, -0.24f, -0.17f, 0.24f, -0.17f, 0.29f, 0.15f, 0.12f, 0.02f, 0f, 0.24f, -0.12f, 0.02f, -0.29f, 0.15f).Turn(90f, 0, 0);
        }

        static void Foot(Scene s, Stuff m, float r)
        {
            s.Tube(V(0, 0.09f, 0), r, 0.18f, 0.05f, m);
            s.Ring(V(0, 0.2f, 0), r * 0.9f, 0.05f, Gold);
        }

        static void King(Scene s, Stuff m)
        {
            Foot(s, m, 0.72f);
            s.Spun(default, m, 0.02f, true, 0f, 2.3f, 0.36f, 2.3f, 0.46f, 2.22f, 0.4f, 2f, 0.3f, 1.72f, 0.26f, 1.5f, 0.24f, 1.2f, 0.27f, 0.85f, 0.38f, 0.5f, 0.6f, 0.26f, 0.62f, 0.16f);
            s.Ring(V(0, 1.72f, 0), 0.34f, 0.055f, Gold);
            s.Ring(V(0, 1.6f, 0), 0.38f, 0.05f, m);
            s.Ring(V(0, 2.28f, 0), 0.42f, 0.055f, Gold);
            s.Egg(V(0, 2.32f, 0), 0.38f, 0.2f, 0.38f, m);
            s.Ball(V(0, 2.54f, 0), 0.09f, Gold);
            s.Box(V(0, 2.8f, 0), V(0.15f, 0.5f, 0.12f), 0.03f, Gold);
            s.Box(V(0, 2.84f, 0), V(0.42f, 0.15f, 0.12f), 0.03f, Gold).Join(0.02f);
        }

        /// <summary>facing: 1 = right, -1 = left.</summary>
        static void Knight(Scene s, Stuff m, float facing)
        {
            float f = facing;
            Foot(s, m, 0.72f);
            s.Spun(default, m, 0.02f, true, 0f, 0.72f, 0.42f, 0.7f, 0.46f, 0.55f, 0.6f, 0.3f, 0.62f, 0.16f);
            s.Ring(V(0, 0.68f, 0), 0.46f, 0.055f, Gold);
            // Neck, head and muzzle grown together.
            s.Limb(V(-0.1f * f, 0.75f, 0), V(-0.18f * f, 1.5f, 0), 0.42f, 0.36f, m);
            s.Limb(V(-0.18f * f, 1.5f, 0), V(0.05f * f, 2.05f, 0), 0.36f, 0.33f, m).Join(0.12f);
            s.Limb(V(0.08f * f, 2.02f, 0), V(0.68f * f, 1.62f, 0), 0.32f, 0.2f, m).Join(0.12f);
            s.Egg(V(0.68f * f, 1.6f, 0), 0.2f, 0.19f, 0.2f, m).Join(0.08f);
            s.Egg(V(0.12f * f, 1.86f, -0.18f), 0.22f, 0.25f, 0.16f, m).Join(0.06f);
            s.Limb(V(0.42f * f, 1.42f, -0.1f), V(0.86f * f, 1.47f, -0.12f), 0.025f, 0.03f, new Stuff(Hex(0x0a1430), 0.3f)).Cut(0.02f);
            for (int z = -1; z <= 1; z += 2)
            {
                s.Limb(V(-0.08f * f, 2.25f, 0.13f * z), V(-0.05f * f, 2.58f, 0.17f * z), 0.1f, 0.03f, m);
                s.Ball(V(0.3f * f, 1.98f, 0.26f * z), 0.075f, new Stuff(Rgb(1f, 0.95f, 0.8f), 0.9f, 0f, 0.35f));
                s.Ball(V(0.34f * f, 1.97f, 0.31f * z), 0.04f, new Stuff(Hex(0x0a0a14), 0.95f));
                s.Ball(V(0.8f * f, 1.66f, 0.13f * z), 0.04f, new Stuff(Hex(0x0a1430), 0.3f));
            }
            // A golden mane of plates.
            for (int i = 0; i < 7; i++)
            {
                float a = i / 6f, x = Mathf.Lerp(-0.12f, -0.52f, Mathf.Sin(a * Mathf.PI * 0.72f)), y = 2.4f - 1.45f * a;
                s.Egg(V(x * f, y, 0), 0.2f, 0.13f, 0.09f, Gold).Turn(0, 0, (35f - 60f * a) * -f);
            }
        }

        static void Rook(Scene s, Stuff m)
        {
            Foot(s, m, 0.7f);
            s.Spun(default, m, 0.02f, true, 0f, 1.6f, 0.48f, 1.6f, 0.44f, 1.42f, 0.36f, 1.2f, 0.36f, 0.7f, 0.45f, 0.4f, 0.62f, 0.2f);
            s.Tube(V(0, 1.78f, 0), 0.54f, 0.42f, 0.03f, m);
            s.Tube(V(0, 1.95f, 0), 0.36f, 0.3f, 0.02f, m).Cut();
            s.Box(V(0, 2f, 0), V(1.2f, 0.24f, 0.18f), 0.01f, m).Cut();
            s.Box(V(0, 2f, 0), V(0.18f, 0.24f, 1.2f), 0.01f, m).Cut();
            s.Ring(V(0, 1.55f, 0), 0.5f, 0.05f, Gold);
        }

        static void Pawn(Scene s, Stuff m)
        {
            Foot(s, m, 0.62f);
            s.Spun(default, m, 0.02f, true, 0f, 1.3f, 0.2f, 1.3f, 0.2f, 1.1f, 0.24f, 0.7f, 0.36f, 0.4f, 0.55f, 0.2f);
            s.Ring(V(0, 1.18f, 0), 0.26f, 0.05f, Gold);
            s.Ball(V(0, 1.5f, 0), 0.36f, m);
        }
    }
}
