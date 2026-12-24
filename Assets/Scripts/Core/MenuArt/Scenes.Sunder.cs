using UnityEngine;

namespace MenuArt
{
    public static partial class Scenes
    {
        /// <summary>A furnace and a lake knight in the air over a drowned valley, each throwing a beam at the other. Layers: Tarn, Kiln. Marks: Tarn's hands, Kiln's hands.</summary>
        public static Scene Sunder()
        {
            Color ember = Rgb(1f, 0.42f, 0.12f), ice = Rgb(0.3f, 0.85f, 1f), haze = Hex(0x8a4a5c);
            var s = new Scene
            {
                Eye = V(0, 0.3f, -9f), Target = V(0, 0.55f, 0), Fov = 27f, Loose = true,
                KeyFrom = V(0.1f, 0.6f, -0.8f), Key = Rgb(1f, 0.9f, 0.85f), KeyPower = 1.15f,
                Above = Rgb(0.36f, 0.36f, 0.66f), Below = Rgb(0.42f, 0.24f, 0.28f),
                RimFrom = V(0.75f, 0.3f, 0.45f), Rim = new Color(ice.r, ice.g, ice.b, 1.7f), Rim2From = V(-0.75f, 0.3f, 0.45f), Rim2 = new Color(ember.r, ember.g, ember.b, 1.9f),
                Fog = haze, FogFrom = 11f, FogTo = 34f,
                Backdrop = (x, y) =>
                {
                    // Dusk: a low sun behind the furnace's shoulder, long clouds lit from below.
                    float up = Mathf.Clamp01((y + 30f) / 190f), side = Mathf.Clamp01(0.5f - x / 330f);
                    var c = Color.Lerp(Color.Lerp(Hex(0x35608a), Hex(0xf08a4c), side), Color.Lerp(Hex(0x1b1f55), Hex(0x5d2a63), side), Smooth(0f, 0.75f, up));
                    float bank = Cloudy(x / 95f + 3f, y / 21f + 2f);
                    c = Color.Lerp(c, Color.Lerp(Hex(0x3a3566), Hex(0xffa268), side), Smooth(0.46f, 0.72f, bank) * 0.75f * Mathf.Clamp01(1.3f - up));
                    c = Halo(c, Far(x + 62f, y + 4f), 120f, Rgb(1f, 0.55f, 0.25f), 0.8f);
                    c = Stars(c, x, y, Mathf.Clamp01(up * 2f - 0.9f));
                    return Disc(c, Far(x + 62f, y + 4f), 17f, Rgb(1f, 0.93f, 0.74f));
                },
            };
            s.Ground(-2.1f, new Stuff(p => Shade(Color.Lerp(Hex(0x9a5a55), Hex(0x2f5a7a), Smooth(-3f, 3f, p.x)), 0.72f + 0.5f * Noise(p.x * 1.1f, p.z * 4f)), 0.85f) { Mirror = 0.35f });
            // Six-sided columns standing in the water, and the wall of the valley behind them.
            for (int i = 0; i < 26; i++)
            {
                bool wall = i >= 9;
                float x = wall ? (i - 17f) * 1.55f + 0.5f * Hash(i, 9) : new[] { -4.6f, -3.9f, -3.3f, 2.9f, 3.6f, 4.3f, 4.9f, -5.3f, 0.6f }[i], z = wall ? 14f + 9f * Hash(i, 4) : 5.5f + 2.6f * Hash(i, 1), w = wall ? 0.95f : 0.42f;
                float high = wall ? 1.7f + 3.2f * Hash(i, 2) + 0.12f * Mathf.Abs(i - 17f) : i == 8 ? 0.7f : 2.6f + 2.4f * Hash(i, 3);
                var stone = Shade(Color.Lerp(Hex(0x7d5560), Hex(0x57506c), Hash(i, 5)), 0.75f + 0.4f * Hash(i, 6));
                var column = new float[12];
                for (int k = 0; k < 6; k++) { column[k * 2] = w * Mathf.Cos(k * Mathf.PI / 3f); column[k * 2 + 1] = w * Mathf.Sin(k * Mathf.PI / 3f); }
                s.Slab(V(x, -2.4f + high / 2f, z), high, new Stuff(p => Shade(stone, 0.75f + 0.5f * Noise(p.x * 7f, p.y * 7f)), 0.3f), 0.03f, column).Turn(90f, 0, 0);
            }
            s.Light(V(-1.1f, 0.6f, -1f), new Color(ember.r, ember.g, ember.b, 2.6f), 2.6f);
            s.Light(V(1.1f, 0.6f, -1f), new Color(ice.r, ice.g, ice.b, 2.4f), 2.6f);

            s.Layer();
            s.Place(V(1.32f, 0.46f, 0.25f), 14f, 62f, -16f, 0.76f);
            LakeKnight(s);
            s.Layer();
            s.Place(V(-1.27f, 0.4f, 0f), 14f, -60f, 16f, 0.78f);
            Furnace(s);
            return s;
        }

        /// <summary>Colour with lit cracks running over it.</summary>
        static Stuff Cracked(Color c, Color lit, float gloss, float seed) => new Stuff(p =>
        {
            float a = Noise(p.x * 3.1f + seed, p.y * 3.1f + p.z * 1.7f), b = Noise(p.y * 3.3f + 9f, p.z * 3.3f + p.x * 1.3f + seed), line = Mathf.Min(Mathf.Abs(a - 0.5f), Mathf.Abs(b - 0.47f));
            return line < 0.022f ? new Color(lit.r, lit.g, lit.b, 2.3f) : Shade(c, 0.85f + 0.3f * a);
        }, gloss);

        /// <summary>Kiln: fired clay round a fire, a chimney for a crest, both fists thrown forward.</summary>
        static void Furnace(Scene s)
        {
            Color hot = Rgb(1f, 0.5f, 0.14f);
            Stuff clay = Cracked(Hex(0xb9583a), hot, 0.45f, 1f), dark = new Stuff(Hex(0x2b2422), 0.35f), rim = new Stuff(Hex(0x7a3a28), 0.4f), brass = new Stuff(Hex(0xd9a066), 0.6f, 0.6f), fire = new Stuff(Rgb(1f, 0.66f, 0.28f), 0.3f, 0f, 2.6f);
            // Body: a barrel of a chest with a furnace door in it, and a kilt of tiles.
            s.Egg(V(0, 0.1f, 0.05f), 0.4f, 0.5f, 0.34f, dark);
            s.Egg(V(0, 0.42f, -0.02f), 0.56f, 0.42f, 0.42f, clay);
            s.Ring(V(0, 0.4f, -0.44f), 0.17f, 0.045f, brass).Turn(90f, 0, 0);
            s.Tube(V(0, 0.4f, -0.41f), 0.15f, 0.05f, 0.02f, fire).Turn(90f, 0, 0);
            for (int i = -1; i <= 1; i++) s.Limb(V(i * 0.08f, 0.52f, -0.46f), V(i * 0.08f, 0.28f, -0.46f), 0.018f, 0.018f, rim);
            s.Ring(V(0, -0.22f, 0.04f), 0.36f, 0.07f, rim);
            for (int i = 0; i < 7; i++) { float a = i * 2f * Mathf.PI / 7f; s.Box(V(0.38f * Mathf.Sin(a), -0.46f, 0.04f - 0.38f * Mathf.Cos(a)), V(0.24f, 0.46f, 0.07f), 0.03f, clay).Turn(-14f * Mathf.Cos(a), -a * Mathf.Rad2Deg, 14f * Mathf.Sin(a)); }
            // Legs trail behind.
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 hip = V(i * 0.2f, -0.3f, 0.06f), knee = V(i * 0.27f, -0.92f, i > 0 ? 0.02f : 0.34f), foot = V(i * 0.29f, -1.42f, i > 0 ? 0.42f : 0.86f);
                s.Limb(hip, knee, 0.2f, 0.17f, dark);
                s.Limb(knee, foot, 0.17f, 0.24f, clay);
                s.Ball(knee + V(0, 0, -0.06f), 0.16f, brass);
                s.Limb(foot, foot + V(0, -0.14f, 0f), 0.17f, 0.15f, rim);
            }
            // Arms: big pauldrons, bells for gauntlets.
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 shoulder = V(i * 0.58f, 0.62f, 0), elbow = V(i * 0.6f, 0.4f, -0.42f), hand = V(i * 0.2f, 0.42f, -1.0f);
                s.Limb(shoulder, elbow, 0.15f, 0.13f, dark);
                s.Limb(elbow, Vector3.Lerp(elbow, hand, 0.72f), 0.15f, 0.21f, clay);
                s.Limb(Vector3.Lerp(elbow, hand, 0.7f), Vector3.Lerp(elbow, hand, 0.76f), 0.235f, 0.235f, brass);
                s.Ball(hand, 0.17f, dark);
                s.Egg(shoulder + V(i * 0.06f, 0.1f, 0f), 0.32f, 0.25f, 0.32f, clay);
                s.Ring(shoulder + V(i * 0.07f, -0.02f, 0f), 0.28f, 0.05f, rim).Turn(0, 0, i * -14f);
            }
            s.Mark(V(0, 0.42f, -1.2f));
            // Head: a dome over a slot of fire, with teeth and a chimney.
            s.Ring(V(0, 0.82f, 0f), 0.24f, 0.08f, rim);
            s.Egg(V(0, 1.1f, 0f), 0.33f, 0.36f, 0.34f, clay);
            s.Box(V(0, 1.14f, -0.24f), V(0.52f, 0.12f, 0.24f), 0.03f, fire);
            s.Box(V(0, 1.23f, -0.18f), V(0.64f, 0.05f, 0.4f), 0.02f, rim);
            for (int i = -2; i <= 2; i++) s.Limb(V(i * 0.065f, 1.01f, -0.335f + Mathf.Abs(i) * 0.02f), V(i * 0.062f, 0.89f, -0.29f + Mathf.Abs(i) * 0.02f), 0.02f, 0.02f, brass);
            s.Tube(V(0, 1.55f, 0.04f), 0.11f, 0.3f, 0.03f, rim).Turn(-10f, 0, 0);
            s.Ring(V(0, 1.7f, 0.07f), 0.115f, 0.035f, brass).Turn(-10f, 0, 0);
            s.Ball(V(0, 1.7f, 0.07f), 0.09f, fire);
        }

        /// <summary>Tarn: fins, ribs that glow, a dark mask with two slanting eyes, one arm out and the other drawn back.</summary>
        static void LakeKnight(Scene s)
        {
            Color cold = Rgb(0.5f, 0.95f, 1f);
            Stuff scale = Cracked(Hex(0x3f9fbd), cold, 0.65f, 5f), skin = new Stuff(Hex(0x141b30), 0.6f), bone = new Stuff(Hex(0xdde3da), 0.5f), lit = new Stuff(Rgb(0.7f, 1f, 1f), 0.3f, 0f, 2.4f), fin = new Stuff(Hex(0x8fd6e4), 0.6f, 0f, 0.25f);
            s.Spun(V(0, 0, 0.02f), skin, 0.02f, true, 0.12f, 0.86f, 0.36f, 0.62f, 0.33f, 0.36f, 0.22f, 0.02f, 0.27f, -0.24f);
            s.Egg(V(0, 0.55f, -0.1f), 0.42f, 0.2f, 0.27f, scale);
            for (int i = -1; i <= 1; i += 2)
                for (int k = 0; k < 3; k++) s.Limb(V(i * 0.07f, 0.28f - k * 0.1f, -0.29f + k * 0.02f), V(i * 0.23f, 0.32f - k * 0.1f, -0.16f + k * 0.02f), 0.022f, 0.016f, lit);
            s.Egg(V(0, 0.6f, -0.35f), 0.05f, 0.09f, 0.05f, lit);
            s.Ring(V(0, -0.14f, 0.02f), 0.25f, 0.045f, bone);
            for (int i = 0; i < 9; i++) // a skirt of long fins, streaming back
            {
                float a = i * 2f * Mathf.PI / 9f;
                Vector3 top = V(0.25f * Mathf.Sin(a), -0.16f, 0.02f - 0.25f * Mathf.Cos(a)), end = V(0.44f * Mathf.Sin(a), -0.86f - 0.12f * Hash(i, 3), 0.42f - 0.4f * Mathf.Cos(a));
                s.Limb(top, end, 0.1f, 0.025f, i % 2 == 0 ? scale : fin);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 hip = V(i * 0.15f, -0.25f, 0.04f), knee = V(i * 0.18f, -0.9f, i > 0 ? 0.16f : -0.12f), foot = V(i * 0.17f, -1.5f, i > 0 ? 0.72f : 0.36f);
                s.Limb(hip, knee, 0.15f, 0.11f, skin);
                s.Limb(knee, foot, 0.13f, 0.09f, scale);
                s.Ball(knee, 0.12f, bone);
                s.Limb(foot, foot + V(0, -0.2f, 0.06f), 0.09f, 0.05f, bone);
                s.Slab(Vector3.Lerp(knee, foot, 0.6f) + V(0, 0.05f, 0.2f), 0.03f, fin, 0.01f, 0f, -0.25f, 0.3f, 0.05f, 0.12f, 0.35f).Turn(0, -90f, 0);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                bool front = i < 0; // the arm on the near side throws
                Vector3 shoulder = V(i * 0.42f, 0.68f, 0), elbow = front ? V(-0.4f, 0.58f, -0.45f) : V(0.66f, 0.62f, 0.4f), hand = front ? V(-0.14f, 0.52f, -1.0f) : V(0.62f, 0.86f, -0.02f);
                s.Limb(shoulder, elbow, 0.11f, 0.09f, skin);
                s.Limb(elbow, hand, 0.12f, 0.08f, scale);
                s.Ball(hand, 0.1f, skin);
                s.Slab(Vector3.Lerp(elbow, hand, 0.4f) + V(i * 0.12f, 0f, 0f), 0.025f, fin, 0.01f, 0f, -0.3f, i * 0.34f, -0.1f, i * 0.26f, 0.2f, 0f, 0.24f).Turn(90f, 0, 0);
                for (int k = 0; k < 3; k++) s.Egg(shoulder + V(i * (0.05f + 0.03f * k), 0.1f - 0.09f * k, 0f), 0.2f - 0.015f * k, 0.1f, 0.21f - 0.01f * k, scale);
            }
            s.Mark(V(-0.12f, 0.52f, -1.2f));
            // Head.
            s.Limb(V(0, 0.8f, 0), V(0, 1f, 0), 0.1f, 0.1f, skin);
            s.Egg(V(0, 1.16f, 0f), 0.23f, 0.29f, 0.26f, scale);
            s.Egg(V(0, 1.14f, -0.12f), 0.2f, 0.15f, 0.18f, skin);
            s.Limb(V(-0.2f, 1.28f, -0.14f), V(0.2f, 1.28f, -0.14f), 0.045f, 0.045f, bone);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Limb(V(i * 0.05f, 1.12f, -0.295f), V(i * 0.14f, 1.17f, -0.255f), 0.02f, 0.03f, lit);
                for (int k = 0; k < 3; k++) s.Limb(V(i * 0.2f, 1.26f - k * 0.12f, 0.04f), V(i * (0.52f - 0.05f * k), 1.46f - k * 0.2f, 0.24f), 0.05f, 0.015f, k == 1 ? fin : bone);
            }
            s.Limb(V(0, 1.42f, -0.04f), V(0, 1.72f, -0.14f), 0.025f, 0.018f, bone); // a lure, like a fish of the deep
            s.Limb(V(0, 1.72f, -0.14f), V(0, 1.7f, -0.34f), 0.018f, 0.016f, bone);
            s.Ball(V(0, 1.66f, -0.38f), 0.075f, lit);
        }
    }
}
