using UnityEngine;

namespace MenuArt
{
    public static partial class Scenes
    {
        static readonly Stuff White = new Stuff(Rgb(0.98f, 0.98f, 1f), 0.85f), Black = new Stuff(Rgb(0.03f, 0.03f, 0.05f), 0.9f);

        /// <summary>Two wrestlers crash into each other on a clay ring above a lantern-lit lake.</summary>
        public static Scene Sumo()
        {
            var s = new Scene
            {
                Eye = V(0, 2.7f, -9f), Target = V(0, 0.95f, 0), Fov = 30f, Loose = true,
                KeyFrom = V(-0.35f, 0.9f, -0.6f), Key = Rgb(1f, 0.86f, 0.7f), KeyPower = 1.6f,
                Above = Rgb(0.42f, 0.42f, 0.72f), Below = Rgb(0.42f, 0.26f, 0.2f),
                RimFrom = V(0.8f, 0.5f, 0.6f), Rim = new Color(1f, 0.6f, 0.3f, 2.4f), Rim2From = V(-0.8f, 0.6f, 0.6f), Rim2 = new Color(0.6f, 0.7f, 1f, 2.2f),
                Backdrop = (x, y) =>
                {
                    const float water = 34f;
                    float up = y < water ? 2f * water - y : y, sway = y < water ? 3f * (Noise(x * 0.08f, y * 0.7f) - 0.5f) : 0f;
                    var c = Color.Lerp(Hex(0x4a2f63), Hex(0x10132f), Smooth(water, 130f, up));
                    c = Stars(c, x + sway, up, y < water ? 0.25f : 0.8f);
                    float moon = Far(x + 98f + sway * 3f, up - 116f);
                    c = Halo(c, moon, 95f, Rgb(0.55f, 0.6f, 0.95f), 0.6f);
                    c = Disc(c, moon, 21f, Color.Lerp(Hex(0xf3efe0), Hex(0xcfd2e6), Cloudy(x * 0.12f, up * 0.12f)));
                    float hills = water + 10f + 13f * Noise(x * 0.022f + 5f, 1f) + 5f * Noise(x * 0.07f, 2f);
                    if (up < hills) c = Color.Lerp(Hex(0x1b1838), Hex(0x2b2147), (hills - up) / 22f);
                    return y < water ? Color.Lerp(c, Hex(0x0e1836), 0.35f + 0.25f * Noise(x * 0.04f, y * 0.9f)) : c;
                },
            };
            // The gate on the lake.
            Stuff gate = new Stuff(Rgb(0.8f, 0.16f, 0.1f), 0.4f);
            s.Place(V(4.4f, -1.6f, 13f), 0, -14f, 0, 1.5f);
            for (int i = -1; i <= 1; i += 2) s.Limb(V(i * 1.25f, -1f, 0), V(i * 1.1f, 3f, 0), 0.17f, 0.15f, gate);
            s.Box(V(0, 2.35f, 0), V(3f, 0.24f, 0.2f), 0.02f, gate);
            s.Slab(V(0, 3.05f, 0), 0.46f, new Stuff(Rgb(0.2f, 0.07f, 0.08f), 0.4f), 0.03f, -1.95f, 0.34f, -1.7f, -0.05f, 0, -0.16f, 1.7f, -0.05f, 1.95f, 0.34f, 0f, 0.12f);
            // Paper lanterns.
            Stuff paper = new Stuff(p => Color.Lerp(Rgb(1f, 0.72f, 0.36f), Rgb(1f, 0.42f, 0.2f), Mathf.Abs(p.y) * 1.8f), 0.2f) { Glow = 1.3f };
            Stuff wood = new Stuff(Rgb(0.2f, 0.1f, 0.08f), 0.3f);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Place(V(i * 3.05f, 0, 2.6f));
                s.Limb(V(0, -2f, 0), V(0, 2.35f, 0), 0.08f, 0.08f, wood);
                s.Limb(V(0, 2.3f, 0), V(-i * 0.55f, 2.42f, 0), 0.05f, 0.05f, wood);
                s.Egg(V(-i * 0.52f, 1.9f, 0), 0.32f, 0.42f, 0.32f, paper);
                s.Tube(V(-i * 0.52f, 2.29f, 0), 0.17f, 0.08f, 0.02f, wood);
                s.Tube(V(-i * 0.52f, 1.5f, 0), 0.17f, 0.08f, 0.02f, wood);
                s.Mark(V(-i * 0.52f, 1.9f, 0));
                s.Light(V(-i * 0.5f, 1.8f, -0.4f), new Color(1f, 0.55f, 0.22f, 3f), 5.5f);
            }
            // The ring.
            s.Place(V(0, 0, 0.55f));
            s.Tube(V(0, -0.5f, 0), 3f, 1f, 0.12f, new Stuff(p =>
            {
                float d = Far(p.x, p.z);
                var c = Color.Lerp(Hex(0xa87647), Hex(0xc99a66), Cloudy(p.x * 1.6f, p.z * 1.6f + p.y * 2f));
                return Mathf.Abs(Mathf.Abs(p.x) - 1.7f) < 0.06f && Mathf.Abs(p.z) < 0.8f && d < 2.5f ? Hex(0xf6efe0) : c;
            }, 0.15f));
            for (int i = 0; i < 26; i++)
            {
                float a = i * Mathf.PI / 13f, b = a + 0.2f;
                Stuff straw = new Stuff(i % 2 == 0 ? Hex(0xf0dda2) : Hex(0xc9a765), 0.15f);
                s.Limb(V(Mathf.Cos(a) * 2.62f, 0.05f, Mathf.Sin(a) * 2.62f), V(Mathf.Cos(b) * 2.62f, 0.05f, Mathf.Sin(b) * 2.62f), 0.13f, 0.13f, straw);
            }
            s.Layer();
            s.Place(V(0.98f, 1.06f, 0.1f), 6f, 46f, 7f, 1.72f);
            Wrestler(s, Blue);
            s.Layer();
            s.Place(V(-0.98f, 1.06f, -0.05f), 6f, -46f, -7f, 1.72f);
            Wrestler(s, Red);
            return s;
        }

        /// <summary>A round little wrestler, 1.2 across, facing the viewer.</summary>
        static void Wrestler(Scene s, Color c)
        {
            Stuff skin = new Stuff(c, 0.6f), hair = new Stuff(Rgb(0.05f, 0.04f, 0.07f), 0.75f), belt = new Stuff(Shade(c, 0.32f), 0.4f), brow = new Stuff(Rgb(0.06f, 0.03f, 0.06f), 0.4f);
            s.Ball(default, 0.6f, skin);
            s.Egg(V(0, 0.36f, 0.16f), 0.47f, 0.3f, 0.42f, hair);
            s.Egg(V(0, 0.67f, 0.13f), 0.12f, 0.1f, 0.2f, hair).Join(0.06f);
            s.Ring(V(0, -0.2f, 0), 0.555f, 0.075f, belt);
            s.Box(V(0, -0.24f, -0.6f), V(0.26f, 0.2f, 0.12f), 0.05f, Gold);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Ball(V(i * 0.2f, 0.2f, -0.44f), 0.165f, White);
                s.Ball(V(i * 0.17f, 0.19f, -0.565f), 0.075f, Black);
                s.Ball(V(i * 0.17f - 0.03f, 0.225f, -0.63f), 0.02f, new Stuff(Color.white, 0.9f, 0f, 1f));
                s.Limb(V(i * 0.05f, 0.28f, -0.6f), V(i * 0.36f, 0.43f, -0.46f), 0.045f, 0.035f, brow);
                s.Ball(V(i * 0.6f, -0.06f, -0.34f), 0.17f, new Stuff(Color.Lerp(c, Color.white, 0.12f), 0.6f));
                s.Egg(V(i * 0.36f, 0.02f, -0.455f), 0.085f, 0.05f, 0.05f, new Stuff(Color.Lerp(c, Rgb(1f, 0.75f, 0.7f), 0.55f), 0.5f));
                s.Egg(V(i * 0.25f, -0.56f, -0.1f), 0.19f, 0.1f, 0.25f, skin).Join(0.05f);
            }
            s.Limb(V(-0.1f, -0.01f, -0.585f), V(0.1f, -0.01f, -0.585f), 0.022f, 0.022f, brow);
        }

        /// <summary>Red and blue leap for a crown at the top of a stone tower, with lava far below.</summary>
        public static Scene Crown()
        {
            var s = new Scene
            {
                Eye = V(0, 1.4f, -10f), Target = V(0, 2.3f, 0), Fov = 28f,
                KeyFrom = V(-0.5f, 0.8f, -0.5f), Key = Rgb(1f, 0.95f, 0.82f), KeyPower = 1.8f,
                Above = Rgb(0.55f, 0.75f, 1f), Below = Rgb(0.85f, 0.42f, 0.2f),
                Rim = new Color(1f, 0.9f, 0.6f, 1.6f), Rim2From = V(-0.6f, -0.7f, 0.5f), Rim2 = new Color(1f, 0.45f, 0.1f, 1.6f),
                Backdrop = (x, y) =>
                {
                    var c = Color.Lerp(Hex(0xffd9a0), Hex(0x2f86e8), Smooth(-110f, 130f, y));
                    // Rays behind the crown.
                    float dx = x, dy = y - 58f, a = Mathf.Atan2(dy, dx), d = Far(dx, dy);
                    c = Plus(c, Rgb(1f, 0.9f, 0.55f), Mathf.Pow(0.5f + 0.5f * Mathf.Sin(a * 14f), 2f) * 0.2f * Mathf.Max(0f, 1f - d / 190f));
                    c = Halo(c, d, 130f, Rgb(1f, 0.85f, 0.45f), 0.7f);
                    float cloud = Smooth(0.5f, 0.72f, Cloudy(x * 0.016f + 3f, y * 0.034f)) * Smooth(-150f, 0f, y);
                    c = Color.Lerp(c, Color.Lerp(Hex(0xffe2c4), Color.white, Smooth(-40f, 90f, y)), cloud * 0.85f);
                    return Color.Lerp(c, Color.Lerp(Hex(0xff7a1c), Hex(0xd92c08), Cloudy(x * 0.05f, y * 0.12f)), Smooth(-70f, -150f, y));
                },
            };
            Stuff stone = new Stuff(p =>
            {
                float row = Mathf.Floor(p.y / 0.42f + 50f), across = p.x / 0.8f + 0.5f * (row % 2f) + 50f, u = Mathf.Repeat(across, 1f), v = Mathf.Repeat(p.y / 0.42f + 50f, 1f);
                float shade = 0.8f + 0.25f * Hash((int)across, (int)row) + 0.18f * (Cloudy(p.x * 3f, p.y * 3f) - 0.5f);
                return u < 0.07f || v < 0.12f ? Hex(0x5b5668) : Shade(Hex(0xa9a4b5), shade);
            }, 0.1f);
            Stuff grass = new Stuff(p => Color.Lerp(Hex(0x4fa83a), Hex(0x86d64e), Cloudy(p.x * 3f, p.z * 3f)), 0.15f);
            void Ledge(float x, float y, float z, float w)
            {
                s.Box(V(x, y - 0.32f, z), V(w, 0.62f, 1.1f), 0.08f, stone);
                s.Box(V(x, y, z), V(w + 0.12f, 0.2f, 1.22f), 0.09f, grass);
            }
            s.Box(V(0, -3.6f, 2.2f), V(2.7f, 11f, 2f), 0.06f, stone); // the tower
            for (int i = -1; i <= 1; i++) s.Box(V(i * 1.05f, 2.15f, 1.3f), V(0.6f, 0.55f, 0.4f), 0.06f, stone);
            s.Box(V(0, 0.35f, 1.22f), V(0.55f, 0.9f, 0.1f), 0.02f, new Stuff(Hex(0x241d33), 0.2f));
            Ledge(-2.45f, 0.42f, 0.2f, 1.7f);
            Ledge(2.6f, 0.95f, 0.5f, 1.6f);
            Ledge(0.35f, -0.35f, -0.3f, 1.5f);
            Ledge(3.4f, 3.7f, 3.4f, 1.4f);
            Ledge(-3.7f, 3.2f, 3.8f, 1.3f);
            s.Layer();
            s.Place(V(1.62f, 2.02f, -0.2f), -4f, 24f, 14f, 1.12f);
            Hopper(s, Blue, -1f);
            s.Layer();
            s.Place(V(-1.4f, 1.62f, -0.5f), -4f, -24f, -16f, 1.24f);
            Hopper(s, Red, 1f);
            s.Layer();
            s.Place(V(0.05f, 3.12f, -0.4f), -14f, 0, 5f, 0.98f);
            RoyalCrown(s);
            return s;
        }

        /// <summary>A block with eyes, about 1 across, reaching up. side: which hand is higher.</summary>
        static void Hopper(Scene s, Color c, float side)
        {
            Stuff body = new Stuff(c, 0.5f), dark = new Stuff(Shade(c, 0.45f), 0.4f);
            s.Box(default, V(1f, 1.05f, 0.86f), 0.2f, body);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Egg(V(i * 0.23f, 0.12f, -0.4f), 0.19f, 0.23f, 0.1f, White);
                s.Egg(V(i * 0.23f + side * 0.05f, 0.21f, -0.48f), 0.09f, 0.11f, 0.05f, Black);
                s.Ball(V(i * 0.23f + side * 0.05f - 0.03f, 0.26f, -0.53f), 0.026f, new Stuff(Color.white, 0.9f, 0f, 1f));
                bool high = i == side;
                s.Limb(V(i * 0.46f, 0.12f, 0), V(i * (high ? 0.72f : 0.8f), high ? 0.72f : 0.36f, -0.05f), 0.13f, 0.11f, body);
                s.Ball(V(i * (high ? 0.75f : 0.88f), high ? 0.82f : 0.42f, -0.06f), 0.18f, dark);
                s.Limb(V(i * 0.25f, -0.45f, 0), V(i * 0.32f, -0.68f, 0.12f * i), 0.14f, 0.13f, body);
                s.Egg(V(i * 0.33f, -0.78f, 0.12f * i - 0.07f), 0.19f, 0.12f, 0.25f, dark);
            }
            s.Egg(V(0, -0.2f, -0.43f), 0.17f, 0.12f, 0.06f, new Stuff(Hex(0x3a0d14), 0.4f)); // an open mouth
            s.Egg(V(0, -0.26f, -0.465f), 0.1f, 0.05f, 0.04f, new Stuff(Hex(0xff7a7a), 0.5f));
        }

        static void RoyalCrown(Scene s)
        {
            Stuff ruby = new Stuff(Rgb(1f, 0.1f, 0.15f), 0.95f, 0f, 0.25f), sapphire = new Stuff(Rgb(0.1f, 0.4f, 1f), 0.95f, 0f, 0.25f), emerald = new Stuff(Rgb(0.1f, 0.9f, 0.45f), 0.95f, 0f, 0.25f);
            s.Tube(V(0, 0, 0), 0.8f, 0.42f, 0.04f, Gold);
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * 45f, sin = Mathf.Sin(a * Mathf.Deg2Rad), cos = Mathf.Cos(a * Mathf.Deg2Rad);
                s.Limb(V(sin * 0.76f, 0.15f, cos * 0.76f), V(sin * 0.95f, 0.86f, cos * 0.95f), 0.24f, 0.035f, Gold).Join(0.06f);
            }
            s.Tube(V(0, 0.3f, 0), 0.69f, 1.4f, 0.04f, Gold).Cut(0.03f);
            s.Egg(V(0, 0.2f, 0), 0.67f, 0.42f, 0.67f, new Stuff(Rgb(0.62f, 0.05f, 0.16f), 0.15f));
            s.Ring(V(0, -0.2f, 0), 0.8f, 0.06f, Gold);
            s.Ring(V(0, 0.2f, 0), 0.8f, 0.04f, Gold);
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * 45f, sin = Mathf.Sin(a * Mathf.Deg2Rad), cos = Mathf.Cos(a * Mathf.Deg2Rad), b = i * 45f * Mathf.Deg2Rad;
                s.Ball(V(sin * 0.96f, 0.93f, cos * 0.96f), 0.1f, i % 2 == 0 ? ruby : sapphire);
                s.Egg(V(sin * 0.81f, 0f, cos * 0.81f), 0.1f, 0.1f, 0.1f, i % 2 == 0 ? sapphire : ruby);
                s.Ball(V(Mathf.Sin(b) * 0.82f, 0f, Mathf.Cos(b) * 0.82f), 0.06f, emerald);
            }
        }
    }
}
