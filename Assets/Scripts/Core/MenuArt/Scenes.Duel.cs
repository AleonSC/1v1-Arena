using UnityEngine;

namespace MenuArt
{
    public static partial class Scenes
    {
        static readonly Stuff Gun = new Stuff(Hex(0x24262c), 0.6f, 0.4f), Steel = new Stuff(Rgb(0.75f, 0.78f, 0.84f), 0.7f, 1f);

        /// <summary>Clouds seen from above; clear where there are none.</summary>
        static Color SeaOfClouds(float x, float y, float level, Color high, Color low, Color glow)
        {
            var c = new Color(0, 0, 0, 0);
            // Banks of cloud, back to front.
            for (int i = 0; i < 5; i++)
            {
                float k = i / 4f, top = level - k * k * 95f + (9f + 15f * k) * (Cloudy(x * (0.035f - 0.019f * k) + i * 7f, i * 3f) - 0.35f) * 2f;
                if (y > top) continue;
                float puff = Cloudy(x * 0.03f + i * 5f, y * 0.045f + i), deep = Mathf.Clamp01((top - y) / (12f + 24f * k));
                c = Color.Lerp(Color.Lerp(high, glow, 0.5f - 0.4f * k), low, Mathf.Clamp01(deep * 0.8f + (puff - 0.5f) * 1.1f));
                c.a = 1f;
            }
            return c;
        }

        /// <summary>Through the scope: a rival on a tower above the clouds, who has seen you too.</summary>
        public static Scene Sniper()
        {
            var s = new Scene
            {
                Eye = V(0, 2f, -11f), Target = V(0, 2f, 0), Fov = 25f,
                KeyFrom = V(0.7f, 0.45f, -0.5f), Key = Rgb(1f, 0.82f, 0.55f), KeyPower = 2f,
                Above = Rgb(0.5f, 0.6f, 0.88f), Below = Rgb(0.6f, 0.45f, 0.42f),
                RimFrom = V(0.8f, 0.4f, 0.5f), Rim = new Color(1f, 0.75f, 0.4f, 2.4f), Rim2From = V(-0.8f, 0.4f, 0.5f), Rim2 = new Color(0.6f, 0.75f, 1f, 1.4f),
                Backdrop = (x, y) =>
                {
                    var c = Color.Lerp(Hex(0xffd08a), Hex(0x4d8fdc), Smooth(-50f, 130f, y));
                    float sun = Far(x - 84f, y - 34f);
                    c = Halo(c, sun, 190f, Rgb(1f, 0.7f, 0.3f), 0.75f);
                    c = Disc(c, sun, 17f, Hex(0xfff6d8));
                    c = Color.Lerp(c, Hex(0xfff0dc), 0.6f * Smooth(0.52f, 0.72f, Cloudy(x * 0.014f + 4f, y * 0.05f)));
                    var sea = SeaOfClouds(x, y, -42f, Hex(0xfff3e4), Hex(0x93a0cf), Hex(0xffcf9a));
                    return sea.a > 0f ? sea : c;
                },
            };
            Stuff wall = new Stuff(p =>
            {
                float row = Mathf.Floor(p.y / 0.36f + 50f), u = Mathf.Repeat(p.x / 0.7f + row % 2f * 0.5f + 50f, 1f), v = Mathf.Repeat(p.y / 0.36f + 50f, 1f);
                return u < 0.06f || v < 0.1f ? Hex(0x6d6470) : Shade(Hex(0xc8b9a8), 0.75f + 0.4f * Cloudy(p.x * 2f + row, p.y * 3f));
            }, 0.1f), roof = new Stuff(p => Shade(Hex(0x2f63b8), Mathf.Repeat(p.y * 5f, 1f) < 0.16f ? 0.6f : 0.95f), 0.35f), wood = new Stuff(p => Shade(Hex(0x7d5431), 0.7f + 0.6f * Noise(p.x * 14f, p.y * 2f + p.z * 2f)), 0.2f);
            // The tower.
            s.Box(V(0, -1.6f, 0.9f), V(2.5f, 5f, 2.2f), 0.05f, wall);
            s.Box(V(0, 0.82f, 0.9f), V(3f, 0.26f, 2.7f), 0.05f, wall);
            for (int i = -2; i <= 2; i++) if (i != 0) s.Box(V(i * 0.64f, 1.14f, -0.3f), V(0.44f, 0.5f, 0.28f), 0.05f, wall);
            for (int i = -1; i <= 1; i += 2) s.Box(V(i * 1.24f, 2.15f, 1.5f), V(0.16f, 2.6f, 0.16f), 0.02f, wood);
            for (int i = -1; i <= 1; i += 2) s.Box(V(i * 1.24f, 2.15f, 0.1f), V(0.14f, 2.6f, 0.14f), 0.02f, wood);
            s.Spun(V(0, 3.3f, 0.8f), roof, 0.03f, false, 0f, 1.3f, 0.12f, 1.2f, 2.1f, 0.05f, 2.05f, -0.08f, 0f, 0.05f);
            s.Limb(V(0, 4.5f, 0.8f), V(0, 5.2f, 0.8f), 0.03f, 0.02f, Gun);
            // The rival, leaning on the wall.
            Stuff coat = new Stuff(Shade(Blue, 0.9f), 0.35f), dark = new Stuff(Shade(Blue, 0.42f), 0.35f), skin = new Stuff(Hex(0xe9b48a), 0.35f);
            s.Place(V(-0.03f, 1.02f, 0.25f), 0, 0, 0, 1.12f);
            s.Egg(V(0.06f, 0.3f, 0.3f), 0.46f, 0.46f, 0.32f, coat);
            s.Limb(V(-0.4f, 0.48f, 0.22f), V(-0.5f, 0.2f, -0.2f), 0.17f, 0.13f, coat);
            s.Limb(V(-0.5f, 0.2f, -0.2f), V(-0.12f, 0.36f, -0.42f), 0.13f, 0.1f, coat).Join(0.05f);
            s.Limb(V(0.46f, 0.46f, 0.22f), V(0.52f, 0.2f, -0.12f), 0.17f, 0.13f, coat);
            s.Limb(V(0.52f, 0.2f, -0.12f), V(0.16f, 0.34f, -0.16f), 0.13f, 0.1f, coat).Join(0.05f);
            s.Ball(V(-0.08f, 0.38f, -0.46f), 0.11f, dark);
            s.Ball(V(0.14f, 0.36f, -0.2f), 0.11f, dark);
            s.Ball(V(0.1f, 0.88f, 0.12f), 0.29f, skin);
            s.Egg(V(0.1f, 0.98f, 0.15f), 0.32f, 0.26f, 0.32f, coat); // a cap
            s.Egg(V(0.1f, 0.95f, -0.16f), 0.25f, 0.05f, 0.2f, dark);
            s.Limb(V(-0.13f, 0.72f, 0.02f), V(0.33f, 0.72f, 0.02f), 0.13f, 0.13f, new Stuff(Hex(0xd9d2c4), 0.15f)); // a scarf
            s.Egg(V(0.2f, 0.87f, -0.15f), 0.05f, 0.055f, 0.03f, Black);
            // The rifle, pointed right at you.
            s.Limb(V(0.02f, 0.5f, 0.1f), V(-0.06f, 0.5f, -0.6f), 0.1f, 0.08f, wood);
            s.Limb(V(-0.05f, 0.55f, -0.4f), V(-0.1f, 0.55f, -1.15f), 0.05f, 0.045f, Gun);
            s.Limb(V(-0.1f, 0.55f, -1.1f), V(-0.105f, 0.55f, -1.25f), 0.075f, 0.075f, Gun);
            s.Limb(V(0f, 0.76f, -0.02f), V(-0.05f, 0.76f, -0.5f), 0.085f, 0.085f, Gun);
            s.Limb(V(-0.045f, 0.76f, -0.45f), V(-0.055f, 0.76f, -0.6f), 0.1f, 0.13f, Gun).Join(0.02f);
            s.Ball(V(-0.056f, 0.76f, -0.665f), 0.095f, new Stuff(Rgb(0.6f, 0.85f, 1f), 0.95f, 0f, 1.2f));
            s.Mark(V(-0.056f, 0.76f, -0.75f));

            // Your own scope, with its marks.
            const float inside = 113f;
            s.Layer((x, y) =>
            {
                float d = Far(x, y), ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                if (d > inside + 1f) // the tube: dark metal with a lit edge
                {
                    float around = Mathf.Atan2(y, x), lit = 0.5f + 0.5f * Mathf.Sin(around * 1f + 0.9f), rim = Mathf.Clamp01(1f - Mathf.Abs(d - inside - 6f) / 4.5f), knurl = 0.5f + 0.5f * Mathf.Sin(around * 90f);
                    var c = Color.Lerp(Hex(0x090a0e), Hex(0x24262e), lit * Smooth(150f, inside, d));
                    if (d > inside + 14f && d < inside + 26f) c = Color.Lerp(c, Hex(0x3b3e49), knurl * (0.25f + 0.6f * lit));
                    c = Plus(c, Color.Lerp(Rgb(0.45f, 0.55f, 0.8f), Rgb(1f, 0.8f, 0.5f), lit), rim * rim * (0.12f + 0.75f * lit * lit));
                    c.a = 1f;
                    return c;
                }
                float shade = Mathf.Clamp01((d - inside + 34f) / 34f), a = 0.93f * shade * shade * shade;
                bool mark = (Mathf.Min(ax, ay) < 0.75f && Mathf.Max(ax, ay) > 13f) || (Mathf.Min(ax, ay) < 1.9f && Mathf.Max(ax, ay) > 58f);
                for (int i = 1; i <= 3 && !mark; i++) mark = (Mathf.Abs(ax - 13f * i - 6f) < 0.6f && ay < 3.6f) || (Mathf.Abs(ay - 13f * i - 6f) < 0.6f && ax < 3.6f);
                if (mark) a = Mathf.Max(a, 0.9f);
                float glass = Smooth(24f, 0f, Mathf.Abs(Far(x + 60f, y - 60f) - 118f)) * Smooth(20f, 80f, d) * 0.1f; // a soft reflection
                return a > glass ? new Color(0.01f, 0.012f, 0.02f, a) : new Color(0.85f, 0.95f, 1f, glass);
            });
            return s;
        }

        /// <summary>A hooded archer in red takes aim at the castle across the valley.</summary>
        public static Scene Archery()
        {
            var s = new Scene
            {
                Eye = V(0, 1.7f, -9f), Target = V(0, 1.55f, 0), Fov = 29f,
                KeyFrom = V(0.35f, 0.75f, -0.75f), Key = Rgb(1f, 0.94f, 0.78f), KeyPower = 1.9f,
                Above = Rgb(0.5f, 0.7f, 1f), Below = Rgb(0.36f, 0.42f, 0.26f),
                RimFrom = V(0.85f, 0.5f, 0.5f), Rim = new Color(1f, 0.92f, 0.65f, 2.2f), Rim2From = V(-0.8f, 0.5f, 0.6f), Rim2 = new Color(0.6f, 0.8f, 1f, 1.2f),
                Fog = Rgb(0.72f, 0.84f, 0.95f), FogFrom = 14f, FogTo = 95f,
                Backdrop = (x, y) =>
                {
                    var c = Color.Lerp(Hex(0xe8f1e6), Hex(0x3f8fe6), Smooth(-35f, 130f, y));
                    float sun = Far(x - 40f, y - 118f);
                    c = Color.Lerp(c, Hex(0xfff4d2), 0.9f * Mathf.Pow(Mathf.Clamp01(1f - sun / 150f), 2f));
                    float cloud = Smooth(0.5f, 0.68f, Cloudy(x * 0.017f + 8f, y * 0.036f + 2f));
                    c = Color.Lerp(c, Color.Lerp(Hex(0xcfdcec), Color.white, Smooth(0.5f, 0.75f, Cloudy(x * 0.017f + 8.2f, y * 0.036f + 2.3f))), cloud * 0.9f);
                    for (int i = 0; i < 4; i++) // hills
                    {
                        float k = i / 3f, top = 14f - i * 25f + (24f - 6f * i) * (Noise(x * (0.017f - 0.002f * i) + i * 11f, i) - 0.5f) + 3f * Noise(x * 0.2f, i);
                        if (y > top) continue;
                        c = Color.Lerp(Hex(0x9cc0d6), Color.Lerp(Hex(0x5f9b3c), Hex(0x82bd4c), Cloudy(x * 0.06f, y * 0.13f + i)), 0.25f + 0.75f * k);
                        c = Plus(c, Rgb(1f, 1f, 0.6f), 0.12f * Smooth(9f, 0f, top - y));
                    }
                    return c;
                },
            };
            // The castle, with the other archer's flags.
            Stuff stone = new Stuff(p =>
            {
                float row = Mathf.Floor(p.y / 0.3f + 50f), u = Mathf.Repeat((p.x + p.z) / 0.6f + row % 2f * 0.5f + 50f, 1f), v = Mathf.Repeat(p.y / 0.3f + 50f, 1f);
                return u < 0.08f || v < 0.13f ? Hex(0x8d8a92) : Shade(Hex(0xd2cbc0), 0.8f + 0.25f * Hash((int)row, (int)((p.x + p.z) / 0.6f + 50f)));
            }, 0.1f), slate = new Stuff(Hex(0x2f62c4), 0.4f), hole = new Stuff(Hex(0x2b2a38), 0.1f);
            void Turret(float x, float z, float high, float r)
            {
                s.Tube(V(x, high / 2f - 1.5f, z), r, high + 3f, 0.03f, stone);
                s.Tube(V(x, high + 0.1f, z), r * 1.2f, 0.45f, 0.04f, stone);
                s.Spun(V(x, high + 0.3f, z), slate, 0.02f, false, 0f, r * 2.9f, 0.05f, r * 2.8f, r * 1.32f, 0.02f, r * 1.25f, -0.05f, 0f, 0f);
                s.Limb(V(x, high + r * 3f, z), V(x, high + r * 3f + 1.2f, z), 0.04f, 0.03f, hole);
                s.Slab(V(x + 0.5f, high + r * 3f + 0.95f, z), 0.06f, new Stuff(Blue, 0.3f), 0.01f, -0.48f, 0.26f, 0.55f, 0.16f, 0.32f, 0f, 0.55f, -0.18f, -0.48f, -0.26f);
                s.Box(V(x, high - 0.7f, z - r), V(0.16f, 0.6f, 0.2f), 0.04f, hole);
            }
            s.Place(V(3.3f, 0.1f, 13f), 0, -16f, 0, 1.12f);
            Turret(-1.75f, 0, 2.6f, 0.62f); Turret(1.75f, 0, 2.5f, 0.62f); Turret(0.35f, 2.2f, 4f, 0.8f);
            s.Egg(V(0.2f, -3.2f, 0.5f), 7f, 3f, 5f, new Stuff(p => Color.Lerp(Hex(0x4f9434), Hex(0x86c24c), Cloudy(p.x * 1.1f, p.z * 1.1f + p.y)), 0.1f));
            s.Box(V(0, 0.4f, 0), V(3f, 2.9f, 0.6f), 0.03f, stone);
            for (int i = -2; i <= 2; i++) s.Box(V(i * 0.55f, 1.95f, 0), V(0.3f, 0.34f, 0.6f), 0.03f, stone);
            s.Box(V(0, 0f, -0.28f), V(0.8f, 1.4f, 0.2f), 0.05f, hole);
            s.Limb(V(0, 0.7f, -0.28f), V(0, 0.7f, -0.29f), 0.4f, 0.4f, hole).Join(0.02f);

            s.Layer();
            s.Place(V(-1.08f, 0.1f, 0), 0, 14f, -5f, 1.24f);
            Archer(s, Red);
            s.Layer();
            Arrow(s, Red);
            return s;
        }

        /// <summary>From the waist up, at full draw, aiming right.</summary>
        static void Archer(Scene s, Color c)
        {
            Stuff cloak = new Stuff(p => Shade(c, 0.8f + 0.3f * Noise(p.x * 3f + p.y, p.y * 2f)), 0.2f), lining = new Stuff(Shade(c, 0.4f), 0.2f), leather = new Stuff(p => Shade(Hex(0x7a4a27), 0.75f + 0.5f * Noise(p.x * 9f, p.y * 9f)), 0.4f);
            Stuff skin = new Stuff(Hex(0xeab288), 0.4f), wood = new Stuff(p => Shade(Hex(0xa8672f), 0.7f + 0.5f * Noise(p.x * 5f, p.y * 20f)), 0.55f), shirt = new Stuff(Hex(0x4b5a3a), 0.2f), dark = new Stuff(Hex(0x24161a), 0.2f);
            // Body, belt and cloak.
            s.Limb(V(-0.05f, -0.3f, 0), V(0, 1.1f, 0), 0.42f, 0.36f, shirt);
            s.Ring(V(-0.03f, 0.25f, 0), 0.4f, 0.07f, leather);
            s.Limb(V(-0.24f, 1.2f, -0.36f), V(0.2f, 0.32f, -0.4f), 0.05f, 0.05f, leather);
            s.Limb(V(-0.1f, 1.22f, 0.12f), V(-0.55f, -0.4f, 0.32f), 0.42f, 0.62f, cloak);
            s.Limb(V(-0.05f, 1.28f, -0.16f), V(-0.05f, 1.28f, 0.2f), 0.33f, 0.36f, cloak).Join(0.15f);
            s.Ball(V(0.2f, 1.18f, -0.36f), 0.075f, Gold);
            // The hood, with a face in its shade.
            s.Egg(V(0.02f, 1.72f, 0), 0.42f, 0.44f, 0.4f, cloak);
            s.Limb(V(-0.1f, 1.95f, 0), V(-0.52f, 1.86f, 0.05f), 0.24f, 0.05f, cloak).Join(0.15f);
            s.Egg(V(0.26f, 1.67f, -0.17f), 0.31f, 0.33f, 0.3f, lining).Cut(0.05f);
            s.Ball(V(0.11f, 1.66f, -0.08f), 0.285f, skin);
            s.Egg(V(0.4f, 1.62f, -0.13f), 0.07f, 0.055f, 0.055f, skin).Join(0.05f);
            s.Egg(V(0.33f, 1.72f, -0.24f), 0.04f, 0.055f, 0.04f, Black);
            s.Limb(V(0.24f, 1.79f, -0.33f), V(0.38f, 1.775f, -0.2f), 0.022f, 0.018f, dark);
            s.Limb(V(0.29f, 1.52f, -0.25f), V(0.35f, 1.52f, -0.16f), 0.014f, 0.014f, dark);
            // Quiver.
            s.Limb(V(-0.42f, 0.75f, -0.12f), V(-0.72f, 1.5f, -0.05f), 0.13f, 0.15f, leather);
            for (int i = 0; i < 4; i++)
            {
                Vector3 at = V(-0.72f - 0.07f * i + 0.08f, 1.55f + 0.03f * i, -0.12f + 0.06f * i), end = at + V(-0.13f, 0.36f, 0);
                s.Limb(at, end, 0.02f, 0.02f, wood);
                s.Slab(end, 0.03f, new Stuff(i % 2 == 0 ? Hex(0xf4ecd8) : c, 0.2f), 0.005f, -0.07f, -0.13f, 0.07f, -0.13f, 0.07f, 0.12f, 0f, 0.17f, -0.07f, 0.12f).Turn(0, 0, 20f);
            }
            // The arm that holds the bow, and the one that draws.
            const float line = 1.42f; // the arrow's height
            s.Limb(V(0.26f, 1.2f, -0.18f), V(0.85f, line - 0.06f, -0.34f), 0.17f, 0.13f, shirt);
            s.Limb(V(0.85f, line - 0.06f, -0.34f), V(1.4f, line - 0.04f, -0.38f), 0.125f, 0.09f, leather);
            s.Ball(V(1.5f, line - 0.03f, -0.38f), 0.12f, skin);
            s.Limb(V(-0.16f, 1.2f, -0.34f), V(-0.58f, 1.3f, -0.72f), 0.17f, 0.13f, shirt);
            s.Limb(V(-0.58f, 1.3f, -0.72f), V(0.02f, line, -0.55f), 0.125f, 0.09f, leather).Join(0.04f);
            s.Ball(V(0.13f, line, -0.5f), 0.115f, skin);
            // Bow and string.
            var last = Vector3.zero;
            for (int i = 0; i <= 12; i++)
            {
                float a = (i - 6) / 6f, far = Mathf.Abs(a);
                var at = V(1.62f - 0.62f * a * a + 0.14f * Mathf.Pow(far, 8f), line + a * 1.3f, -0.4f);
                if (i > 0)
                {
                    var part = s.Limb(last, at, 0.03f + 0.035f * (1f - Mathf.Abs((i - 7) / 6f)), 0.03f + 0.035f * (1f - far), Mathf.Abs(i - 6.5f) < 1f ? leather : wood);
                    if (i > 1) part.Join(0.01f);
                }
                last = at;
            }
            Stuff thread = new Stuff(Hex(0xf5efe0), 0.3f);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Ball(V(1.14f, line + i * 1.3f, -0.4f), 0.05f, Gold);
                s.Limb(V(1.14f, line + i * 1.3f, -0.4f), V(0.2f, line, -0.55f), 0.012f, 0.012f, thread);
            }
        }

        /// <summary>The arrow that the archer above is holding.</summary>
        static void Arrow(Scene s, Color c)
        {
            const float line = 1.42f;
            Stuff wood = new Stuff(Hex(0xf5efe0), 0.3f);
            s.Limb(V(0.16f, line + 0.02f, -0.56f), V(1.95f, line + 0.02f, -0.47f), 0.024f, 0.024f, wood);
            s.Spun(V(2.06f, line + 0.02f, -0.465f), Steel, 0.005f, false, 0f, 0.17f, 0.03f, 0.1f, 0.08f, -0.09f, 0.02f, -0.05f).Turn(0, 0, -90f);
            for (int i = -1; i <= 1; i += 2) s.Slab(V(0.42f, line + 0.02f + i * 0.06f, -0.55f), 0.02f, new Stuff(c, 0.2f), 0.004f, -0.14f, -0.03f * i, -0.18f, 0.06f * i, 0.04f, 0.06f * i, 0.14f, -0.03f * i);
            s.Mark(V(2.2f, line + 0.02f, -0.465f));
        }
    }
}
