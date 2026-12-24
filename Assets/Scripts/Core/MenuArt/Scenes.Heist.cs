using UnityEngine;

namespace MenuArt
{
    public static partial class Scenes
    {
        /// <summary>A burglar tiptoes off with a museum's diamond, through the lasers, just as the guard's torch finds them.</summary>
        public static Scene Museum()
        {
            Color dusk = Hex(0x0b1a26);
            var s = new Scene
            {
                Eye = V(0, 1.55f, -9f), Target = V(0, 1.6f, 0), Fov = 30f,
                KeyFrom = V(-0.75f, 0.35f, -0.55f), Key = Rgb(1f, 0.92f, 0.74f), KeyPower = 2f, // the torch, more or less
                Above = Rgb(0.26f, 0.36f, 0.58f), Below = Rgb(0.22f, 0.14f, 0.18f),
                RimFrom = V(0.75f, 0.5f, 0.6f), Rim = new Color(0.45f, 0.7f, 1f, 3.4f), Rim2From = V(-0.8f, 0.3f, 0.6f), Rim2 = new Color(1f, 0.25f, 0.18f, 1.8f),
                Fog = dusk, FogFrom = 9f, FogTo = 26f,
                Backdrop = (x, y) => dusk,
            };
            Stuff marble = new Stuff(p =>
            {
                float vein = Mathf.Abs(Cloudy(p.x * 1.6f + 3f, p.y * 1.1f + p.z) - 0.5f);
                return Color.Lerp(Hex(0x7f8794), Hex(0xd7dbe2), Smooth(0f, 0.09f, vein));
            }, 0.55f);
            Stuff wall = new Stuff(p => p.y < -1.35f ? Shade(Hex(0x39414f), Mathf.Repeat(p.x / 1.5f, 1f) < 0.06f || p.y > -1.42f ? 0.6f : 1f)
                : Color.Lerp(Hex(0x12463f), Hex(0x1b6156), Mathf.Repeat(p.x / 0.6f, 1f) < 0.5f ? 0.25f + 0.3f * Cloudy(p.x, p.y) : 0.6f), 0.15f);
            s.Ground(0f, new Stuff(p =>
            {
                bool light = (Mathf.FloorToInt(p.x / 1.1f + 100.5f) + Mathf.FloorToInt(p.z / 1.1f + 100f)) % 2 == 0;
                return Shade(light ? Hex(0xb9bec9) : Hex(0x232833), 0.8f + 0.4f * Cloudy(p.x * 2f, p.z * 2f));
            }, 0.6f) { Mirror = 0.35f });
            s.Box(V(0, 2.6f, 6.4f), V(16f, 5.6f, 0.4f), 0.02f, wall);
            s.Box(V(0, 5.1f, 6.1f), V(16f, 0.4f, 0.6f), 0.08f, marble);
            for (int i = -1; i <= 1; i++)
            {
                s.Tube(V(i * 3.5f + 0.4f, 2.5f, 4.6f), 0.42f, 5.2f, 0.02f, marble);
                s.Tube(V(i * 3.5f + 0.4f, 0.16f, 4.6f), 0.62f, 0.34f, 0.1f, marble);
                s.Ring(V(i * 3.5f + 0.4f, 0.4f, 4.6f), 0.46f, 0.09f, marble);
                s.Box(V(i * 3.5f + 0.4f, 4.7f, 4.6f), V(1.2f, 0.35f, 1.2f), 0.08f, Gold);
            }
            // Someone's masterpiece.
            s.Box(V(-1.25f, 3.3f, 6.1f), V(2f, 1.6f, 0.2f), 0.07f, Gold);
            s.Box(V(-1.25f, 3.3f, 6f), V(1.64f, 1.24f, 0.16f), 0.01f, new Stuff(p =>
            {
                float sun = Far(p.x - 0.3f, p.y - 0.15f), hill = -0.2f + 0.16f * Mathf.Sin(p.x * 4f);
                return p.y < hill ? Hex(0x27506b) : sun < 0.2f ? Hex(0xffd35a) : Color.Lerp(Hex(0xf08a4b), Hex(0x7a3f7d), Smooth(hill, 0.6f, p.y));
            }, 0.4f));
            // The case the diamond was in, lit from above, with a round hole cut out of its glass.
            s.Box(V(0.55f, 0.6f, 3f), V(1f, 1.2f, 1f), 0.05f, new Stuff(Hex(0x4a2320), 0.6f));
            s.Box(V(0.55f, 1.24f, 3f), V(1.12f, 0.1f, 1.12f), 0.03f, Gold);
            s.Egg(V(0.55f, 1.32f, 3f), 0.4f, 0.12f, 0.36f, new Stuff(Hex(0x2f4fc0), 0.1f));
            foreach (float x in new[] { 0.06f, 1.04f }) foreach (float z in new[] { 2.5f, 3.5f }) s.Limb(V(x, 1.3f, z), V(x, 2.25f, z), 0.025f, 0.025f, Gold);
            s.Light(V(0.55f, 2.6f, 2.6f), new Color(0.55f, 0.75f, 1f, 2.5f), 3.2f);

            s.Layer();
            s.Place(V(-1.22f, 0.1f, 0.9f), 0, -18f, 4f, 1.16f);
            Watchman(s);
            s.Mark(V(0.62f, 1.44f, -1.02f));
            s.Layer();
            s.Place(V(0.82f, 0.1f, -1.2f), 0, 10f, -5f, 1.12f);
            Burglar(s);
            s.Mark(V(0, 0.1f, -0.4f)); // on the diamond
            s.Layer();
            s.Place();
            Stuff beam = new Stuff(Rgb(1f, 0.1f, 0.08f), 0.2f, 0f, 3f);
            s.Limb(V(-3.4f, 0.85f, -1.9f), V(3.4f, 0.3f, -1.9f), 0.014f, 0.014f, beam);
            s.Limb(V(-3.4f, 0.12f, -2.1f), V(3.4f, 1.05f, -2.1f), 0.014f, 0.014f, beam);
            return s;
        }

        /// <summary>In red, with a cap and a moustache, holding a torch out. About 2 tall, facing the viewer.</summary>
        static void Watchman(Scene s)
        {
            Stuff coat = new Stuff(Red, 0.3f), dark = new Stuff(Hex(0x1d1a26), 0.45f), skin = new Stuff(Hex(0xe3a27c), 0.4f), hair = new Stuff(Hex(0x4a2a1c), 0.3f), trousers = new Stuff(Hex(0x2a2636), 0.2f);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Limb(V(i * 0.2f, 0.65f, 0), V(i * 0.26f, 0.1f, 0), 0.2f, 0.16f, trousers);
                s.Egg(V(i * 0.28f, 0f, -0.1f), 0.17f, 0.12f, 0.27f, dark);
            }
            s.Egg(V(0, 0.95f, 0), 0.5f, 0.52f, 0.4f, coat);
            s.Limb(V(-0.36f, 1.28f, 0), V(0.36f, 1.28f, 0), 0.2f, 0.2f, coat).Join(0.15f);
            s.Ring(V(0, 0.66f, 0), 0.44f, 0.06f, dark);
            s.Box(V(0, 0.66f, -0.46f), V(0.18f, 0.14f, 0.08f), 0.03f, Gold);
            for (int i = 0; i < 3; i++) s.Ball(V(0, 0.84f + i * 0.17f, -0.41f + i * 0.03f), 0.04f, Gold);
            s.Slab(V(-0.27f, 1.15f, -0.37f), 0.05f, Gold, 0.015f, 0, 0.12f, 0.1f, 0.06f, 0.07f, -0.08f, 0, -0.13f, -0.07f, -0.08f, -0.1f, 0.06f).Turn(12f, 20f, 0);
            // Arms: one with the torch, one shaking a fist.
            s.Limb(V(0.45f, 1.26f, 0), V(0.72f, 1.06f, -0.4f), 0.17f, 0.15f, coat);
            s.Limb(V(0.72f, 1.06f, -0.4f), V(0.64f, 1.32f, -0.72f), 0.15f, 0.12f, coat).Join(0.05f);
            s.Ball(V(0.63f, 1.37f, -0.8f), 0.14f, skin);
            s.Limb(V(0.63f, 1.33f, -0.62f), V(0.62f, 1.43f, -0.96f), 0.065f, 0.07f, dark);
            s.Limb(V(0.62f, 1.42f, -0.93f), V(0.62f, 1.44f, -1.02f), 0.11f, 0.13f, dark);
            s.Limb(V(0.62f, 1.44f, -1f), V(0.62f, 1.45f, -1.06f), 0.105f, 0.115f, new Stuff(Rgb(1f, 0.96f, 0.8f), 0.6f, 0f, 2.5f));
            s.Limb(V(-0.45f, 1.26f, 0), V(-0.82f, 1.2f, -0.1f), 0.17f, 0.15f, coat);
            s.Limb(V(-0.82f, 1.2f, -0.1f), V(-0.84f, 1.6f, -0.24f), 0.15f, 0.12f, coat).Join(0.05f);
            s.Ball(V(-0.84f, 1.72f, -0.28f), 0.16f, skin);
            // An angry face under a cap.
            s.Egg(V(0, 1.76f, -0.05f), 0.36f, 0.38f, 0.35f, skin);
            s.Ball(V(0, 1.72f, -0.43f), 0.085f, new Stuff(Hex(0xe58a70), 0.45f));
            for (int i = -1; i <= 1; i += 2)
            {
                s.Egg(V(i * 0.14f, 1.83f, -0.35f), 0.095f, 0.1f, 0.07f, White);
                s.Ball(V(i * 0.13f + 0.025f, 1.82f, -0.415f), 0.045f, Black);
                s.Limb(V(i * 0.05f, 1.88f, -0.43f), V(i * 0.27f, 1.98f, -0.34f), 0.045f, 0.035f, hair);
                s.Limb(V(i * 0.03f, 1.62f, -0.42f), V(i * 0.26f, 1.57f, -0.34f), 0.075f, 0.03f, hair);
                s.Ball(V(i * 0.36f, 1.74f, -0.02f), 0.08f, skin);
            }
            s.Egg(V(0, 1.5f, -0.33f), 0.09f, 0.05f, 0.05f, new Stuff(Hex(0x3a0d14), 0.4f));
            s.Tube(V(0, 2.03f, -0.04f), 0.37f, 0.16f, 0.03f, dark);
            s.Egg(V(0, 2.18f, -0.06f), 0.5f, 0.14f, 0.46f, coat).Turn(-10f, 0, 0);
            s.Egg(V(0, 1.98f, -0.38f), 0.32f, 0.035f, 0.2f, dark).Turn(12f, 0, 0);
            s.Ball(V(0, 2.08f, -0.42f), 0.065f, Gold);
        }

        /// <summary>In a striped shirt and a mask, hugging the diamond and looking back. About 2 tall, facing the viewer.</summary>
        static void Burglar(Scene s)
        {
            Stuff wool = new Stuff(p => Shade(Hex(0x232a3c), 0.8f + 0.4f * Mathf.Repeat(p.y * 14f, 1f)), 0.15f), skin = new Stuff(Hex(0xf0b78f), 0.4f), glove = new Stuff(Hex(0x161922), 0.5f), trousers = new Stuff(Hex(0x272c3d), 0.2f);
            Stuff Shirt(float k) => new Stuff(p => Mathf.Repeat(p.y * k + 0.2f, 1f) < 0.5f ? Blue : Hex(0xe9eef7), 0.25f);
            // One foot up, on the toes of the other.
            s.Limb(V(-0.16f, 0.62f, 0), V(-0.2f, 0.06f, 0.1f), 0.17f, 0.12f, trousers);
            s.Limb(V(0.16f, 0.62f, 0), V(0.38f, 0.36f, -0.34f), 0.17f, 0.14f, trousers);
            s.Limb(V(0.38f, 0.36f, -0.34f), V(0.42f, 0.08f, -0.06f), 0.14f, 0.11f, trousers).Join(0.05f);
            s.Egg(V(-0.2f, -0.04f, 0f), 0.14f, 0.09f, 0.22f, glove);
            s.Egg(V(0.43f, 0f, -0.14f), 0.14f, 0.09f, 0.22f, glove).Turn(-25f, 0, 0);
            s.Limb(V(0, 0.72f, 0), V(0, 1.16f, 0), 0.34f, 0.31f, Shirt(4.2f));
            // The bag on the back, bulging.
            s.Egg(V(0.5f, 1.18f, 0.42f), 0.5f, 0.56f, 0.4f, new Stuff(p => Shade(Hex(0xa9834f), 0.7f + 0.5f * Cloudy(p.x * 5f, p.y * 5f)), 0.1f));
            s.Limb(V(0.42f, 1.62f, 0.36f), V(0.3f, 1.86f, 0.3f), 0.17f, 0.12f, new Stuff(Hex(0x8f6c3e), 0.1f)).Join(0.12f);
            s.Box(V(0.86f, 1.62f, 0.4f), V(0.42f, 0.5f, 0.08f), 0.03f, Gold).Turn(0, 0, -24f);
            s.Box(V(0.86f, 1.62f, 0.36f), V(0.28f, 0.36f, 0.06f), 0.01f, new Stuff(Hex(0x3b7a6a), 0.4f)).Turn(0, 0, -24f);
            // The head, turned to the one with the torch.
            s.Limb(V(0, 1.3f, 0), V(-0.02f, 1.45f, 0), 0.16f, 0.16f, wool);
            s.Egg(V(-0.02f, 1.78f, -0.04f), 0.4f, 0.41f, 0.39f, wool);
            s.Egg(V(-0.07f, 1.83f, -0.34f), 0.29f, 0.135f, 0.12f, skin).Join(0.02f);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Egg(V(-0.075f + i * 0.135f, 1.84f, -0.42f), 0.118f, 0.13f, 0.07f, White);
                s.Ball(V(-0.125f + i * 0.135f, 1.845f, -0.475f), 0.045f, Black);
                s.Limb(V(-0.075f + i * 0.06f, 2.03f, -0.41f), V(-0.075f + i * 0.23f, 1.98f, -0.38f), 0.028f, 0.022f, new Stuff(Hex(0x4a2a1c), 0.3f));
            }
            s.Egg(V(-0.06f, 1.6f, -0.4f), 0.07f, 0.09f, 0.04f, new Stuff(Hex(0x3a0d14), 0.4f)); // "oh no"
            // Both arms around the loot.
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 elbow = V(i * 0.6f, 0.86f, -0.2f), hand = V(i * 0.33f - 0.04f, 0.78f + 0.06f * i, -0.66f);
                s.Limb(V(i * 0.34f, 1.2f, 0), elbow, 0.14f, 0.12f, Shirt(4.2f));
                s.Limb(elbow, hand, 0.12f, 0.1f, Shirt(5f)).Join(0.04f);
                s.Ball(hand, 0.13f, glove);
                for (int f = 0; f < 3; f++) s.Limb(hand + V(0, 0.07f - f * 0.075f, -0.05f), hand + V(-i * 0.13f, 0.08f - f * 0.075f, -0.13f), 0.045f, 0.035f, glove);
            }
            s.Place(V(0.78f, 1.12f, -1.93f), -8f, 10f, -9f, 1.12f);
            s.Spun(default, new Stuff(p =>
            {
                // Cut in facets: each of the flat faces catches the light its own way.
                float a = Mathf.Atan2(p.x, -p.z) / (Mathf.PI / 4f) + 20f, up = p.y;
                float half = Mathf.Abs(Mathf.Repeat(a, 1f) - 0.5f), k = up > 0.12f ? Hash(Mathf.FloorToInt(a + (half * 0.5f > (up - 0.12f) ? 0.5f : 0f)), 3) : Hash(Mathf.FloorToInt(a), half > 0.25f + up * 0.4f ? 5 : 6);
                var c = Color.Lerp(Hex(0x2f9fe8), Hex(0xeafcff), k);
                return new Color(c.r, c.g, c.b, 1.3f + 0.5f * k);
            }, 0.95f), 0.01f, false, 0.27f, 0.25f, 0.45f, 0.07f, 0.02f, -0.45f);
        }
    }
}
