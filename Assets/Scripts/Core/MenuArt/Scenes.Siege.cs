using UnityEngine;

namespace MenuArt
{
    public static partial class Scenes
    {
        static Stuff Masonry(Color light, Color joint, float size) => new Stuff(p =>
        {
            float row = Mathf.Floor(p.y / size + 50f), u = Mathf.Repeat((p.x + p.z) / (size * 2f) + row % 2f * 0.5f + 50f, 1f), v = Mathf.Repeat(p.y / size + 50f, 1f);
            return u < 0.07f || v < 0.12f ? joint : Shade(light, 0.82f + 0.25f * Hash((int)row, (int)((p.x + p.z) / (size * 2f) + 50f)));
        }, 0.12f);

        static readonly Stuff siegeWood = new Stuff(p => Shade(Hex(0xa8703a), 0.74f + 0.5f * Cloudy(p.x * 1.2f + p.z, p.y * 9f)), 0.25f), siegeIron = new Stuff(Hex(0x4a4e5a), 0.75f, 0.8f), siegeRope = new Stuff(Hex(0xd9b878), 0.15f);
        static readonly Stuff siegeRock = new Stuff(p => Shade(Hex(0x9d968c), 0.72f + 0.5f * Cloudy(p.x * 5f + p.z * 3f, p.y * 5f)), 0.12f);

        /// <summary>A boulder on its way from a red catapult to a blue castle, which is already missing a piece.</summary>
        public static Scene Siege()
        {
            var s = new Scene
            {
                Eye = V(0, 1.9f, -9f), Target = V(0, 1.6f, 0), Fov = 30f,
                KeyFrom = V(-0.55f, 0.6f, -0.65f), Key = Rgb(1f, 0.88f, 0.66f), KeyPower = 2.2f,
                Above = Rgb(0.5f, 0.6f, 0.92f), Below = Rgb(0.42f, 0.34f, 0.28f),
                RimFrom = V(0.8f, 0.5f, 0.6f), Rim = new Color(1f, 0.8f, 0.5f, 2.4f), Rim2From = V(-0.8f, 0.5f, 0.6f), Rim2 = new Color(1f, 0.55f, 0.35f, 1.6f),
                Fog = Rgb(0.95f, 0.72f, 0.55f), FogFrom = 13f, FogTo = 70f,
                Backdrop = (x, y) =>
                {
                    var c = Color.Lerp(Hex(0xffc987), Hex(0x3b6fc4), Smooth(-30f, 150f, y));
                    c = Color.Lerp(c, Hex(0xfff0c4), 0.9f * Mathf.Pow(Mathf.Clamp01(1f - Far(x + 95f, y - 40f) / 170f), 2f));
                    float cloud = Smooth(0.5f, 0.7f, Cloudy(x * 0.015f + 3f, y * 0.04f + 7f));
                    c = Color.Lerp(c, Color.Lerp(Hex(0xe58f7a), Hex(0xfff1dc), Smooth(0.5f, 0.75f, Cloudy(x * 0.015f + 3.2f, y * 0.04f + 7.3f))), cloud * 0.85f);
                    for (int i = 0; i < 3; i++)
                    {
                        float k = i / 2f, top = 8f - i * 22f + (30f - 8f * i) * (Noise(x * (0.018f - 0.002f * i) + i * 13f + 4f, i) - 0.5f);
                        if (y > top) continue;
                        c = Color.Lerp(Hex(0xb58fa6), Color.Lerp(Hex(0x6f8f3c), Hex(0x9bb24c), Cloudy(x * 0.06f, y * 0.13f + i)), 0.2f + 0.8f * k);
                        c = Plus(c, Rgb(1f, 0.75f, 0.4f), 0.16f * Smooth(9f, 0f, top - y));
                    }
                    return c;
                },
            };
            s.Ground(0f, new Stuff(p => Color.Lerp(Hex(0x5d7f31), Hex(0x9a8748), Smooth(0.4f, 0.75f, Cloudy(p.x * 0.8f, p.z * 0.8f))), 0.08f));
            Stuff stone = Masonry(Hex(0xd8d0c4), Hex(0x8a8690), 0.27f), hole = new Stuff(Hex(0x2a2734), 0.1f), slate = new Stuff(Hex(0x2f62c4), 0.4f);
            void Teeth(float x0, float x1, float y, float z, int n) { for (int i = 0; i < n; i++) s.Box(V(Mathf.Lerp(x0, x1, (i + 0.5f) / n), y, z), V((x1 - x0) / n * 0.56f, 0.34f, 0.5f), 0.04f, stone); }
            s.Place(V(1.85f, 0, 1.6f), 0, -14f, 0, 1.12f);
            s.Box(V(0, 1.1f, 0), V(2.4f, 2.2f, 0.9f), 0.04f, stone);
            Teeth(-1.2f, 1.2f, 2.36f, -0.2f, 5);
            s.Box(V(0, 0.5f, -0.4f), V(0.7f, 1f, 0.3f), 0.05f, hole);
            s.Limb(V(0, 1f, -0.4f), V(0, 1f, -0.41f), 0.35f, 0.35f, hole).Join(0.02f);
            foreach (float x in new[] { -1.25f, 1.3f })
            {
                bool tall = x > 0f;
                float high = tall ? 3.5f : 2.75f;
                s.Tube(V(x, high / 2f, 0), 0.58f, high, 0.03f, stone);
                s.Tube(V(x, high + 0.1f, 0), 0.7f, 0.36f, 0.04f, stone);
                s.Box(V(x, high - 0.8f, -0.55f), V(0.16f, 0.6f, 0.2f), 0.04f, hole);
                if (tall)
                {
                    s.Spun(V(x, high + 0.25f, 0), slate, 0.02f, false, 0f, 1.35f, 0.05f, 1.3f, 0.86f, 0.02f, 0.8f, -0.05f, 0f, 0f);
                    s.Limb(V(x, high + 1.5f, 0), V(x, high + 2.2f, 0), 0.035f, 0.03f, hole);
                    s.Slab(V(x - 0.42f, high + 1.98f, 0), 0.06f, slate, 0.01f, 0.4f, 0.22f, -0.5f, 0.14f, -0.3f, 0f, -0.5f, -0.16f, 0.4f, -0.22f);
                }
                else
                {
                    // Where the last one hit.
                    s.Ball(V(x - 0.36f, high + 0.12f, -0.4f), 0.42f, siegeRock).Cut(0.05f);
                    for (int i = 0; i < 6; i++) s.Box(V(x - 0.5f - 0.28f * (i % 3), 0.12f + 0.12f * (i / 3), -0.95f + 0.2f * (i % 2)), V(0.26f, 0.2f, 0.24f), 0.05f, stone).Turn(i * 17f, i * 41f, i * 23f);
                }
            }

            s.Layer();
            s.Place(V(-1.6f, 0.02f, -1.5f), 0, 24f, 0, 1.05f);
            Trebuchet(s, -38f, Red, false);
            s.Layer();
            s.Place(V(0.1f, 3.05f, -0.9f), 20f, 30f, 0, 1f);
            Stone(s, default, 0.42f);
            s.Mark(V(0, 0, 0));
            return s;
        }

        static void Stone(Scene s, Vector3 at, float r)
        {
            s.Egg(at, r, r * 0.86f, r * 0.92f, siegeRock);
            s.Egg(at + V(r * 0.35f, r * 0.3f, -r * 0.2f), r * 0.7f, r * 0.66f, r * 0.7f, siegeRock).Join(r * 0.12f);
            s.Egg(at + V(-r * 0.4f, -r * 0.15f, -r * 0.25f), r * 0.66f, r * 0.7f, r * 0.66f, siegeRock).Join(r * 0.12f);
        }

        static void CartWheel(Scene s, Vector3 at, float r)
        {
            s.Ring(at, r, r * 0.17f, siegeWood).Turn(90f, 0, 0);
            for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 4f; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0) * r; s.Limb(at - d, at + d, r * 0.09f, r * 0.09f, siegeWood); }
            s.Ball(at + V(0, 0, -r * 0.08f), r * 0.24f, siegeIron);
        }

        /// <summary>A catapult that throws to the right. Its arm leans this many degrees forward (less than 0) or back.</summary>
        static void Trebuchet(Scene s, float arm, Color cloth, bool loaded)
        {
            for (int k = -1; k <= 1; k += 2)
            {
                float z = k * 0.42f;
                s.Box(V(0, 0.42f, z), V(2.1f, 0.2f, 0.18f), 0.04f, siegeWood);
                s.Limb(V(-0.55f, 0.45f, z), V(0.28f, 1.42f, z), 0.08f, 0.08f, siegeWood);
                s.Limb(V(0.85f, 0.45f, z), V(0.32f, 1.42f, z), 0.08f, 0.08f, siegeWood);
                s.Limb(V(0.3f, 0.45f, z), V(0.3f, 1.55f, z), 0.1f, 0.1f, siegeWood);
                CartWheel(s, V(-0.72f, 0.3f, z + k * 0.17f), 0.3f);
                CartWheel(s, V(0.76f, 0.3f, z + k * 0.17f), 0.3f);
            }
            s.Limb(V(0.3f, 1.45f, -0.45f), V(0.3f, 1.45f, 0.45f), 0.14f, 0.14f, new Stuff(Hex(0x7a4526), 0.4f));
            s.Limb(V(-0.1f, 0.55f, -0.44f), V(-0.1f, 0.55f, 0.44f), 0.15f, 0.15f, siegeRope);
            float a = arm * Mathf.Deg2Rad;
            var up = V(-Mathf.Sin(a), Mathf.Cos(a), 0);
            var end = V(-0.1f, 0.55f, 0) + up * 1.75f;
            s.Limb(V(-0.1f, 0.55f, 0), end, 0.1f, 0.075f, siegeWood);
            s.Egg(end + up * 0.18f, 0.32f, 0.32f, 0.32f, siegeWood);
            s.Ball(end + up * 0.18f + V(-up.y, up.x, 0) * 0.2f, 0.27f, siegeWood).Cut(0.02f);
            if (loaded) Stone(s, end + up * 0.18f + V(-up.y, up.x, 0) * 0.16f, 0.27f);
            s.Box(V(0.62f, 0.78f, -0.55f), V(0.5f, 0.5f, 0.04f), 0.015f, new Stuff(cloth, 0.3f));
        }

        // ---------------------------------------------------------------- the buttons of Castle Siege

        /// <summary>One layer for each of its tools, in order, each in the middle of the picture.</summary>
        public static Scene SiegeTools()
        {
            var s = new Scene
            {
                Eye = V(0, 1.6f, -9f), Target = V(0, 0, 0), Fov = 24f, Loose = true,
                KeyFrom = V(-0.5f, 0.8f, -0.55f), Key = Rgb(1f, 0.95f, 0.86f), KeyPower = 2.1f,
                Above = Rgb(0.65f, 0.7f, 0.88f), Below = Rgb(0.45f, 0.38f, 0.38f),
                RimFrom = V(0.8f, 0.5f, 0.6f), Rim = new Color(0.8f, 0.9f, 1f, 2.2f), Rim2From = V(-0.8f, 0.5f, 0.6f), Rim2 = new Color(1f, 0.85f, 0.6f, 1.8f),
                Backdrop = (x, y) => Hex(0x20242e),
            };
            Stuff stone = Masonry(Hex(0xd8d0c4), Hex(0x8a8690), 0.42f), steel = new Stuff(Hex(0xc9d0da), 0.85f, 0.75f), skin = new Stuff(Hex(0xe8ae88), 0.4f), leather = new Stuff(Hex(0x6d4225), 0.35f), cloth = new Stuff(Hex(0xb9b2a4), 0.2f), dark = new Stuff(Hex(0x24222c), 0.4f), clayPot = new Stuff(Hex(0xb5613a), 0.4f);
            Stuff flame = new Stuff(p => Color.Lerp(Hex(0xfff0a0), Hex(0xff5a1c), Smooth(-0.1f, 0.75f, p.y)), 0.1f) { Glow = 1.3f };

            s.Layer(); s.Place(default, 0, 22f, 0); // timber
            for (int i = 0; i < 3; i++) s.Limb(V(-1.1f, -0.42f + (i == 2 ? 0.52f : 0f), i == 2 ? 0f : -0.3f + i * 0.6f), V(1.1f, -0.42f + (i == 2 ? 0.52f : 0f), i == 2 ? 0f : -0.3f + i * 0.6f), 0.28f, 0.28f, new Stuff(p => Mathf.Abs(p.x) > 1.24f ? Shade(Hex(0xe6bd82), 0.8f + 0.3f * Mathf.Sin(Far(p.y, p.z) * 40f)) : Shade(Hex(0x9a5f30), 0.7f + 0.55f * Cloudy(p.x * 0.8f, p.y * 9f + p.z * 7f)), 0.2f));
            s.Layer(); s.Place(default, 0, 26f, 0); // stone
            for (int r = 0; r < 3; r++) for (int i = 0; i < (r % 2 == 0 ? 2 : 3); i++) s.Box(V(r % 2 == 0 ? -0.5f + i : i == 1 ? 0f : (i - 1) * 0.76f, -0.6f + r * 0.6f, 0), V(r % 2 == 0 || i == 1 ? 0.96f : 0.44f, 0.56f, 0.8f), 0.08f, new Stuff(Shade(Hex(0xcfc8bd), 0.86f + 0.2f * Hash(r, i)), 0.15f));
            s.Layer(); s.Place(default, 0, 10f, -38f); // repair: a hammer
            s.Limb(V(0, -1.15f, 0), V(0, 0.6f, 0), 0.11f, 0.09f, siegeWood);
            s.Box(V(0.05f, 0.68f, 0), V(1.15f, 0.46f, 0.46f), 0.08f, steel);
            s.Layer(); s.Place(default, 0, 14f, 40f); // tear down: a pickaxe
            s.Limb(V(0, -1.15f, 0), V(0, 0.85f, 0), 0.1f, 0.1f, siegeWood);
            s.Limb(V(0, 0.75f, 0), V(-1f, 0.38f, 0), 0.17f, 0.04f, steel); s.Limb(V(0, 0.75f, 0), V(1f, 0.38f, 0), 0.17f, 0.04f, steel).Join(0.1f);

            s.Layer(); s.Place(default, 0, 16f, 0); // archers: a bow and arrow
            for (int k = -1; k <= 1; k += 2) { s.Limb(V(0.5f, 0, 0), V(0.32f, k * 0.62f, 0), 0.1f, 0.085f, siegeWood); s.Limb(V(0.32f, k * 0.62f, 0), V(-0.28f, k * 1.1f, 0), 0.085f, 0.05f, siegeWood); s.Limb(V(-0.28f, k * 1.1f, 0), V(-0.72f, 0, 0), 0.022f, 0.022f, siegeRope); }
            s.Limb(V(-0.72f, 0, -0.05f), V(0.95f, 0, -0.05f), 0.045f, 0.045f, siegeRope); s.Limb(V(0.9f, 0, -0.05f), V(1.25f, 0, -0.05f), 0.14f, 0.01f, steel);
            foreach (int k in new[] { -1, 1 }) s.Slab(V(-0.6f, k * 0.12f, -0.05f), 0.04f, new Stuff(Red, 0.3f), 0.01f, -0.18f, -0.07f * k, 0.2f, -0.09f * k, 0.08f, 0.1f * k, -0.24f, 0.1f * k);
            s.Layer(); s.Place(default, 0, 24f, 14f); // ballista
            s.Box(V(0, -0.05f, 0), V(2.3f, 0.24f, 0.26f), 0.05f, siegeWood); s.Box(V(0.55f, 0, 0), V(0.34f, 0.7f, 0.5f), 0.06f, siegeWood);
            for (int k = -1; k <= 1; k += 2) { s.Limb(V(0.55f, k * 0.3f, 0), V(0.1f, k * 1.05f, 0), 0.12f, 0.06f, siegeWood); s.Limb(V(0.1f, k * 1.05f, 0), V(-0.75f, 0.12f, 0), 0.022f, 0.022f, siegeRope); }
            s.Limb(V(-0.75f, 0.14f, 0), V(1f, 0.14f, 0), 0.07f, 0.07f, siegeRope); s.Limb(V(0.95f, 0.14f, 0), V(1.42f, 0.14f, 0), 0.18f, 0.01f, steel);
            s.Layer(); s.Place(V(0, -0.85f, 0), 0, 24f, 0, 0.92f); // catapult
            Trebuchet(s, 52f, Red, true);
            s.Layer(); s.Place(V(0, -0.35f, 0), 0, 28f, 0); // cannon
            s.Limb(V(-0.75f, 0.25f, 0), V(1.05f, 0.62f, 0), 0.36f, 0.26f, new Stuff(Hex(0x5b5f6b), 0.8f, 0.75f)); s.Limb(V(0.98f, 0.61f, 0), V(1.12f, 0.64f, 0), 0.32f, 0.32f, siegeIron).Join(0.03f); s.Limb(V(1.15f, 0.645f, 0), V(1.5f, 0.71f, 0), 0.17f, 0.17f, dark).Cut(0.02f); s.Ball(V(-1.12f, 0.18f, 0), 0.13f, siegeIron);
            s.Box(V(-0.35f, -0.12f, 0), V(1.7f, 0.26f, 0.62f), 0.06f, siegeWood).Turn(0, 0, 8f); CartWheel(s, V(0.05f, -0.2f, -0.45f), 0.5f); CartWheel(s, V(0.05f, -0.2f, 0.45f), 0.5f);
            s.Layer(); s.Place(V(0, -0.35f, 0)); // fire pot
            s.Spun(V(0, -0.55f, 0), clayPot, 0.03f, true, 0.42f, 1.15f, 0.36f, 1f, 0.7f, 0.65f, 0.66f, 0.25f, 0.4f, 0f, 0f, 0f);
            s.Egg(V(0, 0.95f, 0), 0.38f, 0.5f, 0.38f, flame); s.Limb(V(0.06f, 1.1f, 0), V(-0.08f, 1.72f, 0), 0.27f, 0.02f, flame).Join(0.14f); s.Limb(V(-0.22f, 0.9f, 0), V(-0.34f, 1.35f, 0), 0.16f, 0.02f, flame).Join(0.1f);
            s.Layer(); s.Place(V(0.1f, 0.1f, 0), 0, 0, -34f); // boiling oil
            s.Spun(V(0, -0.65f, 0), new Stuff(Hex(0x3a3b46), 0.7f, 0.6f), 0.03f, true, 0.88f, 1.12f, 0.78f, 1f, 0.86f, 0.65f, 0.7f, 0.2f, 0.35f, 0f, 0f, 0f);
            s.Egg(V(0, 0.42f, 0), 0.72f, 0.09f, 0.72f, new Stuff(Hex(0x4a2408), 0.95f)); s.Limb(V(0.72f, 0.46f, -0.1f), V(1.12f, -0.42f, -0.1f), 0.15f, 0.09f, new Stuff(Hex(0x5a2c0a), 0.95f)).Join(0.1f);

            s.Layer(); s.Place(V(0, -0.45f, 0), -14f, 0, 0); // mint: a heap of coins
            for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = i < 5 ? 0.62f : i < 8 ? 0.34f : 0f; int high = i < 5 ? 2 + i % 3 : i < 8 ? 4 + i % 2 : 7; for (int k = 0; k < high; k++) s.Tube(V(Mathf.Cos(a) * r + 0.03f * (k % 2), k * 0.15f - 0.2f, Mathf.Sin(a) * r), 0.36f, 0.13f, 0.03f, Gold); }
            s.Layer(); s.Place(V(0, -0.1f, 0), 0, 14f, 0); // masons: a trowel over a block
            s.Box(V(0, -0.55f, 0.1f), V(1.7f, 0.6f, 0.8f), 0.08f, new Stuff(Hex(0xcfc8bd), 0.15f)); s.Slab(V(-0.15f, 0.42f, -0.1f), 0.08f, steel, 0.02f, -0.95f, -0.42f, 0.25f, -0.36f, 0.3f, 0.34f).Turn(0, 0, 0); s.Limb(V(0.25f, 0.02f, -0.1f), V(0.55f, 0.42f, -0.1f), 0.05f, 0.05f, steel); s.Limb(V(0.5f, 0.42f, -0.1f), V(1f, 0.66f, -0.1f), 0.12f, 0.12f, siegeWood);

            s.Layer(); s.Place(default, 0, 8f, 0); // swordsmen: a sword across a shield
            s.Slab(V(0, 0, 0.1f), 0.2f, new Stuff(p => Mathf.Abs(p.x) < 0.14f || Mathf.Abs(p.y - 0.25f) < 0.14f ? Hex(0xf2ead6) : Red, 0.5f), 0.05f, -0.8f, 0.85f, 0.8f, 0.85f, 0.78f, 0.05f, 0.5f, -0.6f, 0f, -1.02f, -0.5f, -0.6f, -0.78f, 0.05f);
            s.Place(V(0, 0, -0.22f), 0, 8f, -45f); s.Slab(V(0, 0.3f, 0), 0.08f, steel, 0.02f, -0.12f, -0.75f, 0.12f, -0.75f, 0.1f, 0.85f, 0f, 1.05f, -0.1f, 0.85f); s.Limb(V(-0.34f, -0.5f, 0), V(0.34f, -0.5f, 0), 0.07f, 0.07f, Gold); s.Limb(V(0, -0.52f, 0), V(0, -0.98f, 0), 0.07f, 0.07f, leather); s.Ball(V(0, -1.06f, 0), 0.12f, Gold);
            s.Layer(); s.Place(V(0, -0.12f, 0), 0, 18f, 18f); // sapper: a powder keg with its fuse lit
            s.Spun(V(0, -0.8f, 0), siegeWood, 0.03f, true, 0.46f, 1.55f, 0.56f, 1.3f, 0.64f, 0.78f, 0.56f, 0.25f, 0.46f, 0f); s.Tube(V(0, 0.72f, 0), 0.44f, 0.08f, 0.02f, siegeWood); foreach (float y in new[] { -0.5f, 0.4f }) s.Ring(V(0, y, 0), 0.56f, 0.06f, siegeIron);
            s.Limb(V(0, 0.74f, 0), V(0.16f, 1.02f, 0), 0.05f, 0.05f, siegeRope); s.Limb(V(0.16f, 1.02f, 0), V(0.42f, 1.1f, 0), 0.05f, 0.05f, siegeRope).Join(0.03f); s.Ball(V(0.5f, 1.14f, 0), 0.17f, flame);
            s.Layer(); s.Place(V(0, -0.1f, 0), 0, 26f, 0); // ram
            s.Limb(V(-1.05f, -0.1f, 0), V(0.8f, -0.1f, 0), 0.24f, 0.24f, siegeWood); s.Limb(V(0.75f, -0.1f, 0), V(1.35f, -0.1f, 0), 0.32f, 0.14f, siegeIron);
            for (int k = -1; k <= 1; k += 2) { s.Slab(V(-0.15f, 0.62f, k * 0.34f), 0.12f, leather, 0.03f, -0.95f, -0.32f, 0.95f, -0.32f, 0.85f, 0.32f, -0.85f, 0.32f).Turn(k * 42f, 0, 0); CartWheel(s, V(-0.75f, -0.68f, k * 0.42f), 0.27f); CartWheel(s, V(0.45f, -0.68f, k * 0.42f), 0.27f); }
            for (int e = -1; e <= 1; e += 2) s.Limb(V(-0.15f + e * 0.65f, -0.65f, 0.3f), V(-0.15f + e * 0.65f, 0.6f, 0.3f), 0.07f, 0.07f, siegeWood);
            s.Box(V(-0.15f, -0.62f, 0), V(1.7f, 0.12f, 0.7f), 0.03f, siegeWood);
            return s;
        }
    }
}
