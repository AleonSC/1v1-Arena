using UnityEngine;

namespace MenuArt
{
    public static partial class Scenes
    {
        /// <summary>Your own two hands, one with a candle and one with the curse in it, and what comes down the passage towards them.</summary>
        public static Scene Haunting()
        {
            Color dark = Rgb(0.012f, 0.035f, 0.035f);
            var s = new Scene
            {
                Eye = V(0, 1.55f, -7f), Target = V(0, 1.42f, 0), Fov = 30f,
                KeyFrom = V(0.05f, 0.45f, -0.9f), Key = Rgb(0.8f, 1f, 0.8f), KeyPower = 1.9f, // from over the candle, so that the hands throw no shadow on it
                Above = Rgb(0.13f, 0.22f, 0.21f), Below = Rgb(0.10f, 0.15f, 0.12f),
                RimFrom = V(0.12f, 0.3f, 1f), Rim = new Color(0.45f, 1f, 0.72f, 3f), Rim2From = V(-0.12f, 0.4f, 1f), Rim2 = new Color(0.4f, 0.65f, 1f, 1.6f),
                Fog = dark, FogFrom = 6.5f, FogTo = 17f,
                Backdrop = (x, y) => dark,
            };
            // A passage: a chequered floor, papered walls with damp in them, doors that stand open, and faces in frames.
            s.Ground(0f, new Stuff(p =>
            {
                bool odd = (Mathf.FloorToInt(p.x / 0.62f + 100.5f) + Mathf.FloorToInt(p.z / 0.62f + 100f)) % 2 == 0;
                return Shade(odd ? Hex(0xa9a894) : Hex(0x14181a), 0.7f + 0.5f * Cloudy(p.x * 2f, p.z * 2f));
            }, 0.6f) { Mirror = 0.35f });
            Stuff wood = new Stuff(p => Shade(Hex(0x4a2f22), 0.6f + 0.7f * Noise(p.x * 14f + p.z * 14f, p.y * 1.5f)), 0.45f), black = new Stuff(Hex(0x040606), 0.1f), frame = new Stuff(Hex(0x8a6a35), 0.6f, 0.7f);
            for (int side = -1; side <= 1; side += 2)
            {
                int wall = side;
                s.Box(V(side * 1.95f, 1.9f, 3f), V(0.3f, 4f, 16f), 0.01f, new Stuff(p =>
                {
                    float u = p.z / 0.46f, v = p.y / 0.62f, wave = Mathf.Abs(Mathf.Repeat(u + 0.16f * Mathf.Sin(v * 6.283f), 1f) - 0.5f), leaf = Far((Mathf.Repeat(u, 1f) - 0.5f) * 1.2f, Mathf.Repeat(v, 1f) - 0.5f);
                    var c = Color.Lerp(Hex(0x5e4038), Hex(0x93705a), Mathf.Max(Smooth(0.45f, 0.49f, wave), leaf < 0.2f ? 0.75f : 0f));
                    float damp = Smooth(0.5f, 0.75f, Cloudy(p.z * 1.6f + wall * 9f, p.y * 0.7f));
                    return Color.Lerp(c, Hex(0x1c1f1b), damp * 0.8f);
                }, 0.1f));
                s.Box(V(side * 1.8f, 0.42f, 3f), V(0.1f, 0.84f, 16f), 0.02f, wood);
                s.Box(V(side * 1.76f, 0.86f, 3f), V(0.16f, 0.07f, 16f), 0.02f, wood);
                for (int i = 0; i < 3; i++)
                {
                    float z = -0.6f + i * 2.7f + (side > 0 ? 1.1f : 0f), y = 1.85f + 0.12f * Hash(i, side + 3);
                    s.Box(V(side * 1.77f, y, z), V(0.08f, 0.9f, 0.7f), 0.02f, frame).Turn(side * (4f - 7f * Hash(i, side + 8)), 0, 0);
                    s.Box(V(side * 1.735f, y, z), V(0.05f, 0.74f, 0.54f), 0.01f, new Stuff(Hex(0x0d1110), 0.5f));
                    s.Egg(V(side * 1.71f, y + 0.05f, z), 0.014f, 0.16f, 0.115f, new Stuff(Hex(0x8f8a76), 0.3f));
                    s.Egg(V(side * 1.71f, y - 0.26f, z), 0.012f, 0.13f, 0.2f, new Stuff(Hex(0x1c2628), 0.3f));
                    for (int e = -1; e <= 1; e += 2) s.Egg(V(side * 1.70f, y + 0.08f, z + e * 0.045f), 0.010f, 0.026f, 0.024f, black);
                }
            }
            // The door it came through, and the storm behind it.
            s.Box(V(0, 2f, 7.6f), V(4f, 4.2f, 0.2f), 0.01f, new Stuff(Hex(0x3a2c28), 0.1f));
            s.Box(V(0, 1.3f, 7.45f), V(1.7f, 2.75f, 0.2f), 0.02f, wood);
            s.Box(V(0, 1.25f, 7.35f), V(1.35f, 2.5f, 0.2f), 0.01f, new Stuff(Rgb(0.16f, 0.42f, 0.40f), 0.1f, 0f, 0.9f));
            s.Light(V(0, 1.6f, 5.8f), new Color(0.35f, 1f, 0.7f, 2.2f), 6f);

            s.Layer();
            s.Place(V(0.10f, 0f, 0.3f), 0, -3f, 0, 1f);
            Ghost(s);
            for (int i = -1; i <= 1; i += 2) s.Mark(V(i * 0.080f, 2.205f, -0.505f));

            // The hands are the player's own, close to the eye.
            s.Layer();
            s.Place(V(-0.55f, 0.84f, -3.55f), 0, 14f, 4f, 0.60f);
            Candle(s);
            s.Mark(V(0f, 0.93f, 0f));
            s.Layer();
            s.Place(V(0.53f, 0.92f, -3.7f), 0, -16f, 10f, 0.74f);
            Cursed(s);
            return s;
        }

        /// <summary>Far too tall, in a gown, with its hair hanging and both its hands out. 2.4 high.</summary>
        static void Ghost(Scene s)
        {
            Stuff gown = new Stuff(p => Shade(Hex(0xc4c0ac), (0.62f + 0.5f * Noise(Mathf.Atan2(p.x, p.z) * 9f, p.y * 1.2f)) * Mathf.Lerp(0.25f, 1f, Smooth(-1.1f, 0.4f, p.y))), 0.1f);
            Stuff skin = new Stuff(p => Color.Lerp(Hex(0x9fae9a), Hex(0xd3d8c4), Cloudy(p.x * 7f + 2f, p.y * 7f + p.z * 4f)), 0.35f), hole = new Stuff(Hex(0x030303), 0.05f);
            Stuff hair = new Stuff(p => Shade(Hex(0x14161a), 0.6f + 0.9f * Noise(p.x * 40f, p.y * 2f)), 0.7f), claw = new Stuff(Hex(0x0c0c0d), 0.7f), tooth = new Stuff(Hex(0xc9bd8d), 0.5f);
            // The gown: narrow shoulders, and folds down to the floor.
            s.Limb(V(0, 1.15f, 0f), V(0, 1.72f, -0.08f), 0.21f, 0.19f, gown);
            s.Limb(V(-0.24f, 1.78f, -0.08f), V(0.24f, 1.78f, -0.08f), 0.10f, 0.10f, gown).Join(0.1f);
            for (int i = 0; i < 11; i++)
            {
                float a = i / 11f * 6.283f, wide = 0.40f + 0.12f * Hash(i, 3);
                s.Limb(V(Mathf.Sin(a) * 0.10f, 1.15f, Mathf.Cos(a) * 0.09f), V(Mathf.Sin(a) * wide, 0.02f, Mathf.Cos(a) * wide + 0.1f), 0.13f, 0.12f, gown).Join(0.05f);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                // Wide sleeves, and arms that are too long.
                Vector3 shoulder = V(i * 0.27f, 1.76f, -0.08f), elbow = V(i * 0.62f, 1.42f, -0.42f), wrist = V(i * 0.60f, 1.66f + (i > 0 ? 0.10f : 0f), -1.02f);
                s.Limb(shoulder, elbow, 0.095f, 0.12f, gown);
                s.Limb(elbow, Vector3.Lerp(elbow, wrist, 0.5f), 0.12f, 0.15f, gown).Join(0.05f);
                for (int r = 0; r < 4; r++) s.Limb(Vector3.Lerp(elbow, wrist, 0.35f) + V((r - 1.5f) * 0.05f, -0.06f, 0), Vector3.Lerp(elbow, wrist, 0.45f) + V((r - 1.5f) * 0.07f, -0.30f - 0.2f * Hash(r, i + 4), 0), 0.055f, 0.012f, gown).Join(0.05f);
                s.Limb(elbow, wrist, 0.05f, 0.04f, skin);
                s.Egg(wrist + V(0, 0.05f, -0.05f), 0.085f, 0.10f, 0.045f, skin).Join(0.04f);
                for (int f = 0; f < 4; f++)
                {
                    float a = (f - 1.5f) * 0.34f + i * 0.10f, up = 0.20f + 0.03f * (f % 3);
                    Vector3 root = wrist + V(Mathf.Sin(a) * 0.09f, 0.10f + Mathf.Cos(a) * 0.03f, -0.06f), knuckle = root + V(Mathf.Sin(a) * up, Mathf.Cos(a) * up, -0.05f), tip = knuckle + V(Mathf.Sin(a) * 0.05f, 0.05f, -0.14f);
                    s.Limb(root, knuckle, 0.026f, 0.022f, skin).Join(0.015f);
                    s.Limb(knuckle, tip, 0.022f, 0.015f, skin).Join(0.01f);
                    s.Limb(tip, tip + V(Mathf.Sin(a) * 0.01f, -0.05f, -0.08f), 0.016f, 0.002f, claw);
                }
                Vector3 thumb = wrist + V(-i * 0.07f, 0.03f, -0.06f), end = thumb + V(-i * 0.14f, 0.07f, -0.08f);
                s.Limb(thumb, end, 0.028f, 0.018f, skin).Join(0.02f);
                s.Limb(end, end + V(-i * 0.03f, 0.05f, -0.05f), 0.016f, 0.002f, claw);
            }
            // The head hangs to one side; the mouth is open much too far.
            s.Limb(V(0, 1.78f, -0.1f), V(0, 2.02f, -0.24f), 0.062f, 0.058f, skin);
            s.Egg(V(0, 2.20f, -0.36f), 0.185f, 0.225f, 0.20f, skin);
            s.Egg(V(0, 2.02f, -0.42f), 0.115f, 0.17f, 0.12f, skin).Join(0.09f);
            s.Limb(V(0, 2.23f, -0.56f), V(0, 2.135f, -0.585f), 0.020f, 0.026f, skin).Join(0.03f);
            s.Egg(V(0, 1.99f, -0.54f), 0.062f, 0.105f, 0.09f, hole).Cut(0.03f);
            for (int i = -1; i <= 1; i += 2) s.Egg(V(i * 0.080f, 2.205f, -0.55f), 0.058f, 0.060f, 0.07f, hole).Cut(0.035f);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Ball(V(i * 0.080f, 2.205f, -0.505f), 0.017f, new Stuff(Rgb(0.85f, 1f, 0.92f), 0.6f, 0f, 3.5f));
                s.Limb(V(i * 0.078f, 2.155f, -0.545f), V(i * 0.088f, 2.00f, -0.525f), 0.009f, 0.004f, hole);
            }
            for (int i = 0; i < 6; i++)
            {
                float x = (i - 2.5f) * 0.017f;
                if (i != 1) s.Limb(V(x, 2.085f - Mathf.Abs(x) * 0.4f, -0.52f), V(x, 2.040f, -0.525f), 0.0075f, 0.003f, tooth);
                if (i != 4) s.Limb(V(x, 1.895f + Mathf.Abs(x) * 0.4f, -0.515f), V(x, 1.935f, -0.52f), 0.0075f, 0.003f, tooth);
            }
            // Hair: down both sides of the face, and over the shoulders.
            s.Egg(V(0, 2.255f, -0.315f), 0.205f, 0.215f, 0.20f, hair);
            for (int i = 0; i < 22; i++)
            {
                float k = i / 21f, a = Mathf.Lerp(-1f, 1f, k), h = Hash(i, 6), side = a < 0f ? -1f : 1f, out1 = Mathf.Lerp(0.62f, 1f, Mathf.Abs(a));
                Vector3 top = V(a * 0.13f, 2.43f - 0.05f * a * a, -0.40f), brow = V(side * 0.198f * out1, 2.24f, -0.50f + 0.19f * Mathf.Abs(a)), low = V(side * (0.15f + 0.13f * Mathf.Abs(a)) + 0.03f * (h - 0.5f), 1.80f, -0.40f + 0.16f * Mathf.Abs(a)), end = low + V(0.05f * (h - 0.5f), -0.30f - 0.45f * h, 0.05f);
                s.Limb(top, brow, 0.028f, 0.026f, hair).Join(0.012f);
                s.Limb(brow, low, 0.026f, 0.020f, hair).Join(0.008f);
                s.Limb(low, end, 0.020f, 0.003f, hair).Join(0.006f);
            }
        }

        /// <summary>A hand in a red sleeve that holds a candle. The flame is about 0.93 up.</summary>
        static void Candle(Scene s)
        {
            Stuff wax = new Stuff(p => Color.Lerp(Hex(0xf1e6c2), Hex(0xcdbd8d), Cloudy(p.x * 9f, p.y * 5f)), 0.55f) { Glow = 0.12f }, brass = new Stuff(Hex(0xb58a3e), 0.7f, 0.9f), skin = new Stuff(Hex(0xe0a987), 0.35f);
            s.Spun(V(0, -0.02f, 0), brass, 0.012f, true, 0f, -0.42f, 0.17f, -0.42f, 0.17f, -0.39f, 0.05f, -0.34f, 0.045f, 0.10f, 0.07f, 0.13f, 0.17f, 0.15f, 0.18f, 0.18f, 0.06f, 0.18f, 0f, 0.18f);
            s.Tube(V(0, 0.44f, 0), 0.062f, 0.60f, 0.015f, wax);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.35f, low = 0.28f + 0.3f * Hash(i, 2);
                s.Limb(V(Mathf.Sin(a) * 0.056f, 0.74f, -Mathf.Cos(a) * 0.056f), V(Mathf.Sin(a) * 0.064f, low, -Mathf.Cos(a) * 0.064f), 0.014f, 0.022f, wax).Join(0.012f);
            }
            s.Limb(V(0, 0.73f, 0), V(0.004f, 0.79f, 0), 0.006f, 0.005f, new Stuff(Hex(0x1a1410), 0.1f));
            Stuff flame = new Stuff(Rgb(0.72f, 1f, 0.72f), 0.1f, 0f, 3f);
            s.Egg(V(0.004f, 0.845f, 0), 0.034f, 0.062f, 0.034f, flame);
            s.Limb(V(0.004f, 0.865f, 0), V(0.012f, 1.00f, 0), 0.028f, 0.002f, flame).Join(0.02f);
            s.Light(V(0, 0.9f, -0.12f), new Color(0.65f, 1f, 0.62f, 2.2f), 2.2f);
            // Fingers round the stem, from the left.
            s.Egg(V(-0.13f, -0.10f, -0.03f), 0.12f, 0.155f, 0.075f, skin);
            for (int f = 0; f < 4; f++)
            {
                float y = 0.02f - f * 0.075f;
                Vector3 root = V(-0.10f, y, -0.085f), bend = V(0.045f, y - 0.005f, -0.105f), tip = V(0.085f, y - 0.01f, -0.015f);
                s.Limb(root, bend, 0.042f, 0.038f, skin).Join(0.025f);
                s.Limb(bend, tip, 0.038f, 0.032f, skin).Join(0.012f);
            }
            s.Limb(V(-0.09f, 0.03f, -0.02f), V(-0.015f, 0.125f, -0.07f), 0.042f, 0.034f, skin).Join(0.03f);
            Sleeve(s, V(-0.17f, -0.20f, -0.05f), V(-0.46f, -0.85f, -0.5f), Red, Hex(0xd9d2bb));
        }

        /// <summary>The other hand, open and reaching, black with the curse.</summary>
        static void Cursed(Scene s)
        {
            Stuff skin = new Stuff(p =>
            {
                float vein = Mathf.Min(Mathf.Abs(Cloudy(p.x * 5f + 4f, p.y * 5f + p.z * 3f) - 0.5f), Mathf.Abs(Cloudy(p.x * 9f + 1f, p.y * 8f - p.z * 5f) - 0.46f));
                return Color.Lerp(Hex(0x080a0a), Color.Lerp(Hex(0x53685b), Hex(0x7f9a83), Cloudy(p.x * 6f, p.y * 6f)), Smooth(0.012f, 0.055f, vein));
            }, 0.45f), nail = new Stuff(Hex(0x0a0b0b), 0.7f);
            s.Egg(V(0, 0f, 0f), 0.135f, 0.17f, 0.075f, skin);
            s.Limb(V(-0.075f, 0.11f, 0.01f), V(0.085f, 0.09f, 0.01f), 0.055f, 0.05f, skin).Join(0.06f);
            float[] lean = { -0.30f, -0.09f, 0.10f, 0.32f }, reach = { 0.17f, 0.20f, 0.185f, 0.14f };
            for (int f = 0; f < 4; f++)
            {
                float a = lean[f];
                Vector3 root = V(-0.09f + f * 0.062f, 0.13f - 0.012f * f * (f - 1), 0.01f), knuckle = root + V(Mathf.Sin(a) * reach[f], Mathf.Cos(a) * reach[f], 0.02f), joint = knuckle + V(Mathf.Sin(a * 1.3f) * 0.11f, 0.085f, 0.075f), tip = joint + V(Mathf.Sin(a) * 0.03f, 0.03f, 0.085f);
                s.Limb(root, knuckle, 0.040f, 0.034f, skin).Join(0.025f);
                s.Limb(knuckle, joint, 0.035f, 0.029f, skin).Join(0.012f);
                s.Limb(joint, tip, 0.029f, 0.020f, skin).Join(0.01f);
                s.Egg(joint + V(0, 0.022f, 0.022f), 0.018f, 0.024f, 0.018f, nail);
            }
            s.Limb(V(-0.085f, -0.05f, 0.01f), V(-0.215f, 0.06f, 0.04f), 0.050f, 0.040f, skin).Join(0.04f);
            s.Limb(V(-0.215f, 0.06f, 0.04f), V(-0.275f, 0.17f, 0.09f), 0.040f, 0.024f, skin).Join(0.012f);
            Sleeve(s, V(0.03f, -0.17f, -0.02f), V(0.34f, -0.85f, -0.5f), Red, Hex(0xb9c4ae));
        }

        static void Sleeve(Scene s, Vector3 wrist, Vector3 elbow, Color coat, Color shirt)
        {
            Stuff wool = new Stuff(p => Shade(coat, 0.35f + 0.35f * Cloudy(p.x * 14f, p.y * 14f + p.z * 9f)), 0.1f);
            s.Limb(wrist, Vector3.Lerp(wrist, elbow, 0.10f), 0.105f, 0.115f, new Stuff(shirt, 0.15f));
            s.Limb(Vector3.Lerp(wrist, elbow, 0.12f), elbow, 0.135f, 0.19f, wool);
        }
    }
}
