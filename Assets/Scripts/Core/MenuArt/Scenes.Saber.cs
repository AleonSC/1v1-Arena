using UnityEngine;

namespace MenuArt
{
    public static partial class Scenes
    {
        /// <summary>Two duelists in the dark, lit by their blades. Layers: blue, red, blue's blade, red's blade. Marks: hilt and tip of each.</summary>
        public static Scene Sabers()
        {
            Color night = Hex(0x07070f), red = Rgb(1f, 0.12f, 0.08f), blue = Rgb(0.14f, 0.42f, 1f);
            var s = new Scene
            {
                Eye = V(0, 1.75f, -9f), Target = V(0, 1.62f, 0), Fov = 27f,
                KeyFrom = V(0f, 0.75f, -0.7f), Key = Rgb(0.7f, 0.75f, 1f), KeyPower = 0.22f,
                Above = Rgb(0.13f, 0.14f, 0.25f), Below = Rgb(0.12f, 0.08f, 0.13f),
                RimFrom = V(0.8f, 0.45f, 0.6f), Rim = new Color(0.25f, 0.5f, 1f, 2.6f), Rim2From = V(-0.8f, 0.45f, 0.6f), Rim2 = new Color(1f, 0.22f, 0.14f, 2.6f),
                Fog = night, FogFrom = 9.5f, FogTo = 14.5f,
                Backdrop = (x, y) =>
                {
                    var c = Shade(night, 0.7f + 0.6f * Cloudy(x / 60f + 4f, y / 60f));
                    c = Halo(c, Far(x + 80f, y - 5f), 210f, red, 0.5f);
                    return Halo(c, Far(x - 80f, y - 5f), 210f, blue, 0.6f);
                },
            };
            // The ring: slabs around the middle, and a kerb.
            s.Ground(0f, new Stuff(p =>
            {
                float far = Far(p.x, p.z), row = far / 1.1f, part = (Mathf.Atan2(p.z, p.x) / (2f * Mathf.PI) + 0.5f) * 6f * (Mathf.FloorToInt(row) + 1);
                bool gap = Mathf.Repeat(row, 1f) < 0.05f || Mathf.Repeat(part, 1f) < 0.03f;
                return Shade(Hex(0x4a4a58), (gap ? 0.35f : 0.75f + 0.4f * Hash(Mathf.FloorToInt(part), Mathf.FloorToInt(row))) * (far > 5f ? 0.2f : 1f));
            }, 0.6f) { Mirror = 0.3f });
            s.Ring(V(0, 0.05f, 0), 4.6f, 0.2f, new Stuff(Hex(0x3a3a46), 0.4f));

            for (int i = 1; i >= 0; i--) // blue first: red stands in front
            {
                float m = i == 0 ? 1f : -1f; // which way is forward
                // What the blades throw on both of them.
                var c = i == 0 ? red : blue;
                s.Place();
                s.Light(V(m * -0.45f, 1.45f, -1f), new Color(c.r, c.g, c.b, 5f), 2.6f);
                s.Light(V(m * 0.55f, 2.7f, -0.8f), new Color(c.r, c.g, c.b, 3f), 2.4f);
                s.Layer();
                s.Place(V(m * -1.16f, 0.02f, 0), 0, m * -38f, m * -4f, 1.1f);
                if (i == 0) Sith(s, m); else Knight(s, m);
            }
            for (int i = 1; i >= 0; i--)
            {
                float m = i == 0 ? 1f : -1f;
                s.Layer();
                s.Place(V(m * -1.16f, 0.02f, 0), 0, m * -38f, m * -4f, 1.1f);
                Vector3 low = Grip(m) + Way(m) * 0.2f, high = Grip(m) + Way(m) * 1.85f;
                s.Limb(low, high, 0.044f, 0.04f, new Stuff(i == 0 ? Rgb(1f, 0.74f, 0.68f) : Rgb(0.72f, 0.87f, 1f), 0.2f, 0f, 1.6f));
                s.Mark(low); s.Mark(high);
            }
            return s;
        }

        /// <summary>Where the hands are, and which way the blade points from there.</summary>
        static Vector3 Grip(float m) => V(m * 0.1f, 1.2f, -0.78f);
        static Vector3 Way(float m) => V(m * 0.5f, 0.78f, -0.38f).normalized;

        /// <summary>Two sleeves and two hands on a hilt.</summary>
        static void Hold(Scene s, float m, Stuff sleeve, Stuff hand)
        {
            Vector3 grip = Grip(m), way = Way(m);
            Stuff metal = new Stuff(Rgb(0.62f, 0.64f, 0.7f), 0.75f, 1f), black = new Stuff(Hex(0x15151b), 0.5f);
            s.Limb(grip - way * 0.3f, grip + way * 0.17f, 0.075f, 0.075f, metal);
            s.Limb(grip + way * 0.13f, grip + way * 0.21f, 0.1f, 0.1f, black);
            s.Limb(grip - way * 0.34f, grip - way * 0.3f, 0.095f, 0.095f, black);
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 at = grip + way * (i * m > 0f ? 0.03f : -0.2f), elbow = V(i * 0.62f, 0.86f, -0.36f), wrist = at + (elbow - at).normalized * 0.16f;
                s.Limb(V(i * 0.42f, 1.3f, 0), elbow, 0.18f, 0.18f, sleeve);
                s.Limb(elbow, wrist, 0.18f, 0.2f, sleeve).Join(0.06f); // wide at the end
                s.Ball(at, 0.135f, hand);
                for (int f = 0; f < 3; f++) s.Limb(at + way * (0.07f - f * 0.07f) + V(i * 0.08f, 0, -0.08f), at + way * (0.07f - f * 0.07f) + V(-i * 0.06f, 0, -0.13f), 0.042f, 0.036f, hand);
            }
        }

        static void Robe(Scene s, Stuff cloth, Stuff belt)
        {
            s.Spun(V(0, 0, 0), cloth, 0.03f, true, 0.3f, 1.42f, 0.44f, 1.2f, 0.4f, 0.8f, 0.52f, 0.4f, 0.68f, 0.02f);
            s.Limb(V(-0.4f, 1.3f, 0), V(0.4f, 1.3f, 0), 0.2f, 0.2f, cloth).Join(0.14f);
            for (int i = -2; i <= 2; i++) s.Limb(V(i * 0.13f, 0.7f, -0.4f + Mathf.Abs(i) * 0.03f), V(i * 0.24f, 0.05f, -0.64f + Mathf.Abs(i) * 0.06f), 0.03f, 0.05f, cloth).Join(0.05f); // folds
            s.Tube(V(0, 0.78f, 0), 0.45f, 0.15f, 0.04f, belt);
            s.Box(V(0, 0.78f, -0.45f), V(0.2f, 0.17f, 0.08f), 0.03f, new Stuff(Rgb(0.7f, 0.72f, 0.78f), 0.7f, 1f));
        }

        /// <summary>A hood with nothing in it but two eyes.</summary>
        static void Sith(Scene s, float m)
        {
            Stuff cloth = new Stuff(p => Shade(Hex(0x34303c), 0.8f + 0.4f * Cloudy(p.x * 3f, p.y * 3f)), 0.2f), black = new Stuff(Hex(0x0a090d), 0.3f), leather = new Stuff(Hex(0x1a181f), 0.6f);
            Robe(s, cloth, new Stuff(Hex(0x7a1216), 0.5f));
            // The cape, flying out behind.
            s.Limb(V(0, 1.24f, 0.3f), V(-m * 0.5f, 0.3f, 0.7f), 0.36f, 0.46f, cloth);
            s.Egg(V(0, 1.84f, 0), 0.49f, 0.54f, 0.5f, cloth);
            s.Egg(V(0, 2.18f, 0.2f), 0.24f, 0.24f, 0.34f, cloth).Join(0.2f); // its tip, falling back
            s.Limb(V(-0.3f, 1.42f, 0), V(0.3f, 1.42f, 0), 0.2f, 0.2f, cloth).Join(0.14f);
            s.Egg(V(0, 1.8f, -0.42f), 0.33f, 0.4f, 0.4f, black).Cut(0.06f);
            s.Egg(V(0, 1.78f, -0.08f), 0.34f, 0.38f, 0.28f, black);
            for (int i = -1; i <= 1; i += 2)
                s.Limb(V(i * 0.07f, 1.8f, -0.36f), V(i * 0.2f, 1.87f, -0.33f), 0.035f, 0.045f, new Stuff(Rgb(1f, 0.62f, 0.2f), 0.4f, 0f, 2.6f));
            Hold(s, m, cloth, leather);
        }

        /// <summary>Beard, bun and a brown hood on the shoulders.</summary>
        static void Knight(Scene s, float m)
        {
            Stuff cloth = new Stuff(p => Shade(Hex(0xe0d0b0), 0.85f + 0.3f * Cloudy(p.x * 3f, p.y * 3f)), 0.2f), brown = new Stuff(Hex(0x7a5236), 0.25f), skin = new Stuff(Hex(0xe8ac86), 0.4f), hair = new Stuff(Hex(0x5a321c), 0.35f);
            Robe(s, cloth, new Stuff(Hex(0x4a2c1a), 0.5f));
            for (int i = -1; i <= 1; i += 2) s.Limb(V(i * 0.3f, 1.4f, -0.2f), V(i * 0.14f, 0.86f, -0.42f), 0.1f, 0.08f, brown);
            s.Ring(V(0, 1.45f, 0.02f), 0.3f, 0.13f, brown);
            s.Egg(V(0, 1.4f, 0.36f), 0.34f, 0.28f, 0.2f, brown).Join(0.1f);
            s.Egg(V(0, 1.86f, -0.02f), 0.38f, 0.41f, 0.37f, skin);
            s.Egg(V(0, 1.98f, 0.06f), 0.41f, 0.38f, 0.39f, hair);
            s.Egg(V(0, 1.82f, -0.42f), 0.36f, 0.32f, 0.36f, hair).Cut(0.03f); // the hairline
            s.Ball(V(0, 2.28f, 0.3f), 0.15f, hair);
            s.Egg(V(0, 1.62f, -0.2f), 0.29f, 0.22f, 0.22f, hair);
            s.Limb(V(-0.13f, 1.74f, -0.4f), V(0.13f, 1.74f, -0.4f), 0.05f, 0.05f, hair).Join(0.05f);
            s.Limb(V(-0.05f, 1.66f, -0.43f), V(0.06f, 1.67f, -0.43f), 0.024f, 0.024f, new Stuff(Hex(0x5a1a18), 0.4f));
            s.Ball(V(0, 1.84f, -0.42f), 0.075f, skin);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Egg(V(i * 0.145f, 1.94f, -0.345f), 0.088f, 0.095f, 0.06f, White);
                s.Ball(V(i * 0.145f + m * 0.015f, 1.935f, -0.4f), 0.042f, Black);
                s.Limb(V(i * 0.06f, 2.02f, -0.4f), V(i * 0.25f, 2.09f, -0.33f), 0.036f, 0.028f, hair);
                s.Ball(V(i * 0.38f, 1.85f, 0f), 0.075f, skin);
            }
            Hold(s, m, cloth, skin);
        }
    }
}
