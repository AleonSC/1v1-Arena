using UnityEngine;

namespace MenuArt
{
    public static partial class Scenes
    {
        static readonly Stuff White = new Stuff(Rgb(0.98f, 0.98f, 1f), 0.85f), Black = new Stuff(Rgb(0.03f, 0.03f, 0.05f), 0.9f);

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
