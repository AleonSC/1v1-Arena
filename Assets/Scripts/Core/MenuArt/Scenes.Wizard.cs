using UnityEngine;

namespace MenuArt
{
    public static partial class Scenes
    {
        /// <summary>Two wizards in a dark hall whose spells meet in the middle. Layers: blue, red. Marks: the tips of red's and blue's wand.</summary>
        public static Scene Wizards()
        {
            Color night = Hex(0x0a0814), red = Rgb(1f, 0.42f, 0.10f), blue = Rgb(0.20f, 0.60f, 1f);
            var s = new Scene
            {
                Eye = V(0, 1.75f, -9f), Target = V(0, 1.72f, 0), Fov = 27f,
                KeyFrom = V(0f, 0.75f, -0.7f), Key = Rgb(0.75f, 0.72f, 1f), KeyPower = 0.3f,
                Above = Rgb(0.17f, 0.16f, 0.28f), Below = Rgb(0.13f, 0.09f, 0.13f),
                RimFrom = V(0.8f, 0.45f, 0.6f), Rim = new Color(0.3f, 0.6f, 1f, 2.0f), Rim2From = V(-0.8f, 0.45f, 0.6f), Rim2 = new Color(1f, 0.42f, 0.14f, 2.0f),
                Fog = night, FogFrom = 11f, FogTo = 17f,
                Backdrop = (x, y) =>
                {
                    var c = Shade(night, 0.7f + 0.6f * Cloudy(x / 60f + 9f, y / 60f));
                    c = Halo(c, Far(x + 90f, y - 5f), 190f, red, 0.35f);
                    c = Halo(c, Far(x - 90f, y - 5f), 190f, blue, 0.4f);
                    // The rose window over the far door.
                    float far = Far(x, y - 62f), turn = Mathf.Atan2(y - 62f, x) / (2f * Mathf.PI) + 0.5f;
                    c = Halo(c, far, 80f, Rgb(0.5f, 0.35f, 1f), 0.3f);
                    if (far > 34f) return c;
                    int ring = far < 9f ? 0 : far < 22f ? 1 : 2, parts = ring == 0 ? 1 : ring * 8;
                    bool lead = far > 32f || Mathf.Abs(far - 9f) < 1f || Mathf.Abs(far - 22f) < 1f || (ring > 0 && Mathf.Abs(Mathf.Repeat(turn * parts, 1f) - 0.5f) > 0.5f - parts * 0.16f / Mathf.Max(6f, far));
                    if (lead) return Hex(0x14101c);
                    float pick = Hash(Mathf.FloorToInt(turn * parts) + ring * 31, ring);
                    return Shade(pick < 0.34f ? Rgb(0.30f, 0.22f, 0.95f) : pick < 0.67f ? Rgb(0.16f, 0.45f, 0.95f) : Rgb(0.62f, 0.24f, 0.88f), 0.75f + 0.35f * Hash(ring + 5, Mathf.FloorToInt(turn * parts)));
                },
            };
            s.Ground(0f, new Stuff(p =>
            {
                float u = p.x / 0.9f, v = p.z / 0.9f;
                bool gap = Mathf.Repeat(u, 1f) < 0.04f || Mathf.Repeat(v, 1f) < 0.04f, dark = ((Mathf.FloorToInt(u) + Mathf.FloorToInt(v)) & 1) == 0;
                return Shade(dark ? Hex(0x34303e) : Hex(0x6c6674), gap ? 0.4f : 0.8f + 0.35f * Hash(Mathf.FloorToInt(u), Mathf.FloorToInt(v)));
            }, 0.6f) { Mirror = 0.25f });
            Stuff stone = new Stuff(Hex(0x7a7484), 0.25f), wax = new Stuff(Hex(0xf2e2c0), 0.3f, 0f, 0.35f), flame = new Stuff(Rgb(1f, 0.72f, 0.28f), 0.2f, 0f, 2.4f);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Tube(V(i * 2.55f, 2.4f, 2.6f), 0.3f, 5f, 0.05f, stone);
                for (int k = 0; k < 6; k++) s.Limb(V(i * 2.55f + 0.32f * Mathf.Sin(k * 1.05f), 0.4f, 2.6f + 0.32f * Mathf.Cos(k * 1.05f)), V(i * 2.55f + 0.32f * Mathf.Sin(k * 1.05f), 5f, 2.6f + 0.32f * Mathf.Cos(k * 1.05f)), 0.09f, 0.09f, stone);
                s.Tube(V(i * 2.55f, 0.18f, 2.6f), 0.55f, 0.36f, 0.08f, stone);
            }
            // Candles that hang in the air by themselves.
            for (int i = 0; i < 9; i++)
            {
                if (i == 4) continue; // there's the window
                var at = V(-2.2f + 0.55f * i, 2.72f + 0.55f * Hash(i, 3), 1.2f + 1.2f * Hash(i, 8));
                s.Limb(at, at + V(0, 0.17f, 0), 0.038f, 0.038f, wax);
                s.Limb(at + V(0, 0.255f, 0), at + V(0, 0.33f, 0), 0.032f, 0.008f, flame);
            }

            for (int i = 1; i >= 0; i--) // blue first: red stands in front
            {
                float m = i == 0 ? 1f : -1f; // which way is forward
                var c = i == 0 ? red : blue;
                s.Place();
                // Their own wand from ahead, and what flies about in the middle.
                s.Light(V(m * -0.35f, 1.9f, -1.2f), new Color(c.r, c.g, c.b, 3f), 2.4f);
                s.Light(V(m * -0.2f, 1.3f, -0.6f), new Color(1f, 0.85f, 0.9f, 1.6f), 2.2f);
                s.Layer();
                s.Place(V(m * -1.36f, 0.1f, 0), 0, m * -40f, m * -3f, 0.98f);
                if (i == 0) Greybeard(s, m); else Hooded(s, m);
            }
            for (int i = 0; i < 2; i++)
            {
                float m = i == 0 ? 1f : -1f;
                s.Place(V(m * -1.36f, 0.1f, 0), 0, m * -40f, m * -3f, 0.98f);
                s.Mark(Fist(m) + Point(m) * 0.6f);
            }
            return s;
        }

        /// <summary>Where the hand with the wand is, and which way the wand points from there.</summary>
        static Vector3 Fist(float m) => V(m * 0.34f, 1.3f, -0.68f);
        static Vector3 Point(float m) => V(m * 0.2f, 0.85f, -0.32f).normalized;

        /// <summary>A robe down to the floor, wide sleeves, one hand on a wand and the other thrown back.</summary>
        static void Gown(Scene s, float m, Stuff cloth, Stuff trim, Stuff hand, Stuff wand, Color stone)
        {
            s.Spun(V(0, 0, 0), cloth, 0.03f, true, 0.28f, 1.42f, 0.42f, 1.2f, 0.37f, 0.8f, 0.52f, 0.4f, 0.72f, 0.02f);
            s.Limb(V(-0.36f, 1.3f, 0), V(0.36f, 1.3f, 0), 0.2f, 0.2f, cloth).Join(0.14f);
            for (int i = -2; i <= 2; i++) s.Limb(V(i * 0.13f, 0.7f, -0.37f + Mathf.Abs(i) * 0.03f), V(i * 0.26f, 0.05f, -0.67f + Mathf.Abs(i) * 0.07f), 0.03f, 0.05f, cloth).Join(0.05f); // folds
            s.Ring(V(0, 0.05f, 0), 0.72f, 0.045f, trim);
            s.Tube(V(0, 0.8f, 0), 0.42f, 0.13f, 0.04f, trim);
            Vector3 fist = Fist(m), way = Point(m), back = V(m * -0.86f, 1.5f, -0.28f);
            foreach (bool front in new[] { false, true })
            {
                Vector3 at = front ? fist : back, shoulder = V((front ? m : -m) * 0.4f, 1.3f, 0), elbow = Vector3.Lerp(shoulder, at, 0.5f) + V(0, -0.14f, 0), arm = (at - elbow).normalized;
                s.Limb(shoulder, elbow, 0.19f, 0.18f, cloth);
                s.Limb(elbow, at - arm * 0.14f, 0.18f, 0.2f, cloth).Join(0.08f);
                s.Limb(at - arm * 0.16f, at - arm * 0.18f + V(0, -0.26f, 0.03f), 0.18f, 0.08f, cloth).Join(0.08f); // the sleeve hangs open
                s.Limb(at - arm * 0.12f, at - arm * 0.11f, 0.205f, 0.205f, trim);
                s.Ball(at, 0.13f, hand);
                for (int f = 0; f < 4; f++)
                {
                    if (front) s.Limb(at + way * (0.08f - f * 0.05f) + V(0.07f, 0, -0.08f), at + way * (0.08f - f * 0.05f) + V(-0.07f, 0, -0.12f), 0.038f, 0.034f, hand);
                    else s.Limb(at, at + V(m * (-0.16f + f * 0.05f), 0.16f + 0.02f * f, -0.04f), 0.045f, 0.03f, hand); // fingers spread
                }
            }
            s.Limb(fist - way * 0.2f, fist + way * 0.56f, 0.042f, 0.022f, wand);
            s.Ball(fist + way * 0.6f, 0.05f, new Stuff(stone, 0.4f, 0f, 2.4f));
        }

        /// <summary>A pointed hat, a long white beard.</summary>
        static void Greybeard(Scene s, float m)
        {
            Stuff cloth = new Stuff(p => Shade(Hex(0xb02a24), 0.8f + 0.4f * Cloudy(p.x * 3f, p.y * 3f)), 0.2f), gold = new Stuff(Hex(0xe0a840), 0.6f, 0.6f), skin = new Stuff(Hex(0xe8ac86), 0.4f), hair = new Stuff(p => Shade(Hex(0xe8e4dc), 0.85f + 0.3f * Cloudy(p.x * 14f, p.y * 3f)), 0.25f);
            Gown(s, m, cloth, gold, skin, new Stuff(Hex(0x6a4226), 0.4f), Rgb(1f, 0.6f, 0.2f));
            s.Egg(V(0, 1.86f, -0.02f), 0.37f, 0.4f, 0.36f, skin);
            s.Egg(V(0, 1.76f, 0.12f), 0.4f, 0.44f, 0.34f, hair); // long at the back
            s.Egg(V(0, 1.62f, -0.2f), 0.34f, 0.25f, 0.26f, hair);
            s.Limb(V(0, 1.55f, -0.34f), V(m * 0.05f, 0.98f, -0.55f), 0.23f, 0.05f, hair).Join(0.1f);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Limb(V(i * 0.03f, 1.72f, -0.4f), V(i * 0.24f, 1.62f, -0.36f), 0.06f, 0.03f, hair);
                s.Egg(V(i * 0.145f, 1.92f, -0.335f), 0.085f, 0.09f, 0.06f, White);
                s.Ball(V(i * 0.145f + m * 0.02f, 1.915f, -0.388f), 0.042f, Black);
                s.Limb(V(i * 0.06f, 2.0f, -0.39f), V(i * 0.26f, 2.07f, -0.33f), 0.046f, 0.03f, hair);
            }
            s.Egg(V(0, 1.82f, -0.41f), 0.075f, 0.085f, 0.09f, skin);
            // The hat, bent at the top.
            s.Tube(V(0, 2.12f, 0.02f), 0.68f, 0.05f, 0.024f, cloth);
            s.Ring(V(0, 2.12f, 0.02f), 0.67f, 0.032f, gold);
            s.Limb(V(0, 2.16f, 0.02f), V(m * -0.04f, 2.62f, 0.06f), 0.37f, 0.18f, cloth);
            s.Limb(V(m * -0.04f, 2.62f, 0.06f), V(m * -0.3f, 2.92f, 0.12f), 0.18f, 0.045f, cloth).Join(0.06f);
            s.Tube(V(0, 2.21f, 0.02f), 0.395f, 0.1f, 0.03f, gold);
        }

        /// <summary>A hood with two cold eyes in it.</summary>
        static void Hooded(Scene s, float m)
        {
            Stuff cloth = new Stuff(p => Shade(Hex(0x2a55b8), 0.8f + 0.4f * Cloudy(p.x * 3f, p.y * 3f)), 0.2f), silver = new Stuff(Hex(0xc4d2ea), 0.6f, 0.5f), dark = new Stuff(Hex(0x0a0d18), 0.3f), glove = new Stuff(Hex(0x1c2236), 0.5f);
            Gown(s, m, cloth, silver, glove, new Stuff(Hex(0xd0d8e8), 0.7f, 0.8f), Rgb(0.4f, 0.8f, 1f));
            s.Egg(V(0, 1.86f, 0), 0.47f, 0.53f, 0.48f, cloth);
            s.Egg(V(0, 2.16f, 0.22f), 0.24f, 0.24f, 0.36f, cloth).Join(0.2f); // its tip, falling back
            s.Limb(V(-0.28f, 1.44f, 0), V(0.28f, 1.44f, 0), 0.2f, 0.2f, cloth).Join(0.14f);
            s.Egg(V(0, 1.83f, -0.45f), 0.355f, 0.42f, 0.36f, silver).Cut(0.03f); // a bright edge
            s.Egg(V(0, 1.82f, -0.42f), 0.32f, 0.385f, 0.4f, dark).Cut(0.03f);
            s.Egg(V(0, 1.8f, -0.07f), 0.33f, 0.37f, 0.27f, dark);
            for (int i = -1; i <= 1; i += 2)
                s.Limb(V(i * 0.07f, 1.83f, -0.35f), V(i * 0.2f, 1.9f, -0.32f), 0.036f, 0.046f, new Stuff(Rgb(0.5f, 0.92f, 1f), 0.4f, 0f, 2.6f));
            s.Ball(V(0, 1.36f, -0.36f), 0.065f, new Stuff(Rgb(0.4f, 0.8f, 1f), 0.6f, 0f, 1.4f));
        }
    }
}
