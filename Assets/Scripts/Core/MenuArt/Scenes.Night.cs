using UnityEngine;

namespace MenuArt
{
    public static partial class Scenes
    {
        /// <summary>A zombie reaches for you in a moonlit street, with more on the way.</summary>
        public static Scene Zombies()
        {
            Color mist = Rgb(0.13f, 0.2f, 0.27f);
            var s = new Scene
            {
                Eye = V(0, 1.75f, -7.6f), Target = V(0, 1.55f, 0), Fov = 30f,
                KeyFrom = V(-0.45f, 0.55f, -0.8f), Key = Rgb(0.82f, 0.95f, 1f), KeyPower = 1.5f,
                Above = Rgb(0.32f, 0.45f, 0.62f), Below = Rgb(0.2f, 0.24f, 0.24f),
                RimFrom = V(0.75f, 0.6f, 0.6f), Rim = new Color(0.65f, 0.85f, 1f, 3.2f), Rim2From = V(-0.9f, 0.1f, 0.5f), Rim2 = new Color(1f, 0.55f, 0.2f, 1.8f),
                Fog = mist, FogFrom = 8f, FogTo = 40f,
                Backdrop = (x, y) =>
                {
                    var c = Color.Lerp(mist, Hex(0x0a1026), Smooth(-10f, 150f, y));
                    c = Stars(c, x, y, 0.6f * Smooth(30f, 90f, y));
                    float moon = Far(x - 82f, y - 82f);
                    c = Halo(c, moon, 130f, Rgb(0.5f, 0.68f, 0.95f), 0.75f);
                    c = Disc(c, moon, 30f, Color.Lerp(Hex(0xf4f3e4), Hex(0xb9c3d3), Smooth(0.35f, 0.75f, Cloudy(x * 0.06f, y * 0.06f))));
                    float cloud = Smooth(0.52f, 0.75f, Cloudy(x * 0.013f + 1f, y * 0.045f));
                    return Color.Lerp(c, Rgb(0.2f, 0.27f, 0.38f), 0.6f * cloud);
                },
            };
            s.Ground(0f, new Stuff(p =>
            {
                if (Mathf.Abs(p.x) < 0.09f && Mathf.Repeat(p.z, 2.4f) < 1.3f) return Hex(0xa39a72);
                return Color.Lerp(Hex(0x191c24), Hex(0x30353f), Cloudy(p.x * 2f, p.z * 2f));
            }, 0.3f) { Mirror = 0.4f });
            for (int side = -1; side <= 1; side += 2)
            {
                s.Box(V(side * 4.4f, 0.05f, 12f), V(3f, 0.24f, 40f), 0.04f, new Stuff(Hex(0x3d424c), 0.2f));
                for (int i = 0; i < 4; i++)
                {
                    float high = 4.2f + 3.8f * Hash(i, side + 5);
                    int home = i * 10 + side;
                    s.Box(V(side * 6.1f, high / 2f, 1.6f + i * 5.6f), V(3f, high, 5.2f), 0.06f, new Stuff(p =>
                    {
                        // Windows on the street side and the front; some are lit.
                        float along = Mathf.Abs(p.z) > 2.55f ? p.x : p.z, u = Mathf.Repeat(along / 1.05f + 20f, 1f), v = Mathf.Repeat(p.y / 1.15f + 20f, 1f);
                        if (u < 0.25f || u > 0.78f || v < 0.25f || v > 0.85f) return Color.Lerp(Hex(0x3d2f38), Hex(0x272630), Cloudy(along * 2f, p.y * 2f));
                        float lit = Hash(Mathf.FloorToInt(along / 1.05f + 20f) + home * 7, Mathf.FloorToInt(p.y / 1.15f + 20f));
                        return lit > 0.72f ? new Color(1f, 0.72f, 0.32f, 1.9f) : Hex(0x101623);
                    }, 0.3f));
                }
            }
            Stuff iron = new Stuff(Hex(0x1b1d24), 0.5f);
            s.Limb(V(-2.7f, 0, 3.4f), V(-2.7f, 4.1f, 3.4f), 0.07f, 0.05f, iron);
            s.Limb(V(-2.7f, 4.1f, 3.4f), V(-2.05f, 4.2f, 3.4f), 0.05f, 0.05f, iron);
            s.Egg(V(-2f, 4.1f, 3.4f), 0.26f, 0.12f, 0.2f, new Stuff(Rgb(1f, 0.75f, 0.4f), 0.3f, 0f, 2f));
            s.Light(V(-2f, 3.6f, 3f), new Color(1f, 0.6f, 0.25f, 3f), 7f);

            s.Place(V(-2.25f, 0.6f, 3.6f), 0, -8f, 5f, 0.98f); Zombie(s, Hex(0x6d6247), 0.6f);
            s.Place(V(2.5f, 0.55f, 5f), 0, 10f, -6f, 0.98f); Zombie(s, Hex(0x4b3a5e), -0.4f);
            s.Layer();
            s.Place(V(0.05f, 0.02f, -1f), 5f, 0, -4f, 1.3f);
            Zombie(s, Hex(0x7d2f28), 0f);
            for (int i = -1; i <= 1; i += 2) s.Mark(V(0.03f + i * 0.16f, 1.685f, -0.55f));
            return s;
        }

        /// <summary>From the knees up, about 2 tall. twist moves the arms.</summary>
        static void Zombie(Scene s, Color shirt, float twist)
        {
            Stuff skin = new Stuff(p => Color.Lerp(Hex(0x6f9c4e), Hex(0x93bd68), Cloudy(p.x * 5f + 3f, p.y * 5f + p.z * 3f)), 0.35f), dead = new Stuff(Hex(0x3c1a22), 0.3f);
            Stuff cloth = new Stuff(p =>
            {
                float n = Cloudy(p.x * 4f + 9f, p.y * 4f + p.z);
                return Mathf.Repeat(p.y * 5f + n, 1f) < 0.18f ? Shade(shirt, 0.6f) : Shade(shirt, 0.75f + 0.5f * n);
            }, 0.1f), jeans = new Stuff(p => Shade(Hex(0x35415c), 0.7f + 0.6f * Cloudy(p.x * 6f, p.y * 6f)), 0.1f);
            for (int i = -1; i <= 1; i += 2) s.Limb(V(i * 0.24f, 0.15f, 0), V(i * 0.3f, -0.9f, i * 0.12f), 0.22f, 0.17f, jeans);
            // A hunched body in a torn shirt.
            s.Egg(V(0, 0.55f, 0), 0.5f, 0.62f, 0.34f, cloth);
            s.Limb(V(-0.5f, 0.95f, 0), V(0.5f, 0.95f, 0), 0.24f, 0.24f, cloth).Join(0.2f);
            s.Egg(V(0.2f, 0.42f, -0.34f), 0.15f, 0.2f, 0.12f, new Stuff(Hex(0x7c1717), 0.6f)).Cut(0.03f);
            for (int i = 0; i < 3; i++) s.Limb(V(0.08f, 0.34f + i * 0.1f, -0.29f), V(0.32f, 0.31f + i * 0.1f, -0.27f), 0.025f, 0.02f, new Stuff(Hex(0xe4dcc0), 0.4f));
            // Arms, reaching.
            for (int i = -1; i <= 1; i += 2)
            {
                float lift = 0.12f * i + twist * 0.3f * i;
                Vector3 shoulder = V(i * 0.62f, 0.95f, -0.05f), elbow = V(i * 0.86f, 0.62f + lift, -0.62f), wrist = V(i * 0.66f, 0.88f + lift * 1.6f, -1.28f);
                s.Limb(shoulder, Vector3.Lerp(shoulder, elbow, 0.7f), 0.21f, 0.2f, cloth);
                s.Limb(shoulder, elbow, 0.14f, 0.125f, skin);
                s.Limb(elbow, wrist, 0.125f, 0.095f, skin).Join(0.04f);
                s.Egg(wrist + V(0, 0.06f, -0.12f), 0.15f, 0.16f, 0.09f, skin).Join(0.06f);
                for (int f = 0; f < 4; f++)
                {
                    float a = (f - 1.5f) * 0.3f + i * 0.12f;
                    Vector3 root = wrist + V(Mathf.Sin(a) * 0.17f, 0.12f + Mathf.Cos(a) * 0.07f, -0.14f), knuckle = root + V(Mathf.Sin(a) * 0.16f, 0.15f, -0.07f);
                    s.Limb(root, knuckle, 0.05f, 0.045f, skin).Join(0.03f);
                    s.Limb(knuckle, knuckle + V(Mathf.Sin(a) * 0.03f, 0.05f, -0.14f), 0.045f, 0.028f, skin).Join(0.02f);
                }
                s.Limb(wrist + V(-i * 0.1f, 0.02f, -0.12f), wrist + V(-i * 0.26f, 0.13f, -0.22f), 0.05f, 0.035f, skin).Join(0.03f);
            }
            // The head hangs forward.
            s.Limb(V(0, 1.05f, -0.02f), V(0.02f, 1.35f, -0.12f), 0.17f, 0.17f, skin);
            s.Egg(V(0.03f, 1.68f, -0.16f), 0.4f, 0.42f, 0.4f, skin);
            s.Egg(V(0.04f, 1.42f, -0.28f), 0.27f, 0.22f, 0.25f, skin).Join(0.12f);
            s.Limb(V(-0.24f, 1.79f, -0.5f), V(0.3f, 1.79f, -0.5f), 0.07f, 0.07f, skin).Join(0.09f);
            s.Egg(V(0.045f, 1.36f, -0.55f), 0.17f, 0.115f, 0.16f, dead).Cut(0.03f);
            s.Egg(V(0.035f, 1.6f, -0.57f), 0.045f, 0.06f, 0.06f, dead).Cut(0.02f);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Egg(V(0.035f + i * 0.165f, 1.69f, -0.53f), 0.115f, 0.095f, 0.1f, dead).Cut(0.03f);
                s.Ball(V(0.03f + i * 0.16f, 1.685f, -0.485f), 0.082f, new Stuff(Rgb(1f, 0.9f, 0.5f), 0.6f, 0f, 0.7f));
                s.Ball(V(0.03f + i * 0.155f, 1.685f, -0.548f), 0.032f, new Stuff(Rgb(0.8f, 0.06f, 0.02f), 0.6f, 0f, 1.2f));
                s.Egg(V(0.03f + i * 0.41f, 1.64f, -0.12f), 0.05f, 0.11f, 0.08f, skin);
            }
            Stuff tooth = new Stuff(Hex(0xe9dfb4), 0.5f);
            for (int i = 0; i < 4; i++) s.Box(V(-0.06f + i * 0.07f, 1.44f - (i == 2 ? 0.015f : 0f), -0.5f), V(0.052f, i == 2 ? 0.09f : 0.06f, 0.04f), 0.01f, tooth);
            for (int i = 0; i < 3; i++) s.Box(V(-0.03f + i * 0.075f, 1.28f, -0.49f), V(0.05f, 0.06f, 0.04f), 0.01f, tooth);
            Stuff hair = new Stuff(Hex(0x2a231d), 0.3f);
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) * 0.36f;
                s.Limb(V(0.03f + Mathf.Sin(a) * 0.3f, 1.66f + Mathf.Cos(a) * 0.36f, -0.12f), V(0.03f + Mathf.Sin(a) * 0.42f + 0.05f, 1.7f + Mathf.Cos(a) * 0.46f, -0.2f - 0.1f * Hash(i, 2)), 0.11f, 0.03f, hair);
            }
            for (int i = 0; i < 3; i++) s.Limb(V(0.2f + i * 0.06f, 1.93f - i * 0.03f, -0.44f + i * 0.03f), V(0.22f + i * 0.06f, 1.85f - i * 0.03f, -0.5f + i * 0.03f), 0.012f, 0.012f, dead);
        }

        /// <summary>A horned thing out of the woods stoops over someone with a flashlight, as dawn is about to break.</summary>
        public static Scene Night()
        {
            Color mist = Rgb(0.2f, 0.13f, 0.2f);
            var s = new Scene
            {
                Eye = V(0, 1.5f, -9f), Target = V(0, 2f, 0), Fov = 30f,
                KeyFrom = V(-0.75f, -0.1f, -0.6f), Key = Rgb(1f, 0.93f, 0.75f), KeyPower = 1.5f, // the flashlight
                Above = Rgb(0.16f, 0.18f, 0.34f), Below = Rgb(0.2f, 0.1f, 0.1f),
                RimFrom = V(0.6f, 0.1f, 0.8f), Rim = new Color(1f, 0.42f, 0.15f, 4f), Rim2From = V(-0.6f, 0.5f, 0.7f), Rim2 = new Color(0.45f, 0.5f, 1f, 2.6f),
                Fog = mist, FogFrom = 9f, FogTo = 26f,
                Backdrop = (x, y) =>
                {
                    const float land = -48f;
                    var c = Color.Lerp(Hex(0xff9a42), Hex(0xb4344a), Smooth(land, land + 38f, y));
                    c = Color.Lerp(c, Hex(0x2b1a45), Smooth(land + 18f, land + 85f, y));
                    c = Color.Lerp(c, Hex(0x080b1f), Smooth(land + 70f, land + 210f, y));
                    c = Stars(c, x, y, 0.9f * Smooth(0f, 90f, y));
                    c = Halo(c, Far(x - 60f, (y - land) * 1.5f), 130f, Rgb(1f, 0.6f, 0.2f), 0.6f);
                    // Bare trees and hills.
                    float hill = land + 6f + 10f * Noise(x * 0.02f, 4f);
                    for (int i = 0; i < 9; i++)
                    {
                        float tx = (i - 4) * 41f + 16f * Hash(i, 8), high = 45f + 50f * Hash(i, 6), up = (y - hill) / high, dx = x - tx - 5f * Mathf.Sin(up * 4f + i);
                        if (up > 1f || up < 0f) continue;
                        bool wood = Mathf.Abs(dx) < 3.4f * (1f - up) + 0.4f;
                        for (int b = 0; b < 5 && !wood; b++)
                        {
                            float from = 0.35f + b * 0.13f, side = b % 2 == 0 ? 1f : -1f, along = dx * side;
                            wood = along > 0f && along < 17f * (1.1f - from) && Mathf.Abs((up - from) * high - along * 0.9f) < 1f;
                        }
                        if (wood) c = Hex(0x150d1c);
                    }
                    return y < hill ? Hex(0x150d1c) : c;
                },
            };
            Stuff soil = new Stuff(p => Color.Lerp(Hex(0x1d1a22), Hex(0x35302f), Cloudy(p.x * 1.5f, p.z * 1.5f)), 0.1f), stone = new Stuff(p => Shade(Hex(0x7f7d88), 0.6f + 0.7f * Cloudy(p.x * 5f, p.y * 5f)), 0.15f);
            s.Ground(0f, soil);
            void Grave(float x, float z, float lean, float size, bool cross)
            {
                s.Place(V(x, 0, z), lean * 0.6f, lean, lean, size);
                if (cross) { s.Box(V(0, 0.6f, 0), V(0.18f, 1.3f, 0.16f), 0.03f, stone); s.Box(V(0, 0.85f, 0), V(0.68f, 0.18f, 0.16f), 0.03f, stone).Join(0.02f); }
                else s.Slab(V(0, 0.45f, 0), 0.2f, stone, 0.04f, -0.36f, -0.5f, 0.36f, -0.5f, 0.36f, 0.25f, 0.27f, 0.42f, 0.1f, 0.52f, -0.1f, 0.52f, -0.27f, 0.42f, -0.36f, 0.25f);
                s.Egg(V(0, 0, -0.5f), 0.5f, 0.14f, 0.7f, soil);
            }
            Grave(-3f, 3.2f, 8f, 1.1f, true); Grave(-1.5f, 5f, -7f, 1f, false); Grave(3.3f, 2f, -9f, 1.15f, false); Grave(2f, 6f, 5f, 1.1f, true); Grave(-3.9f, 6.5f, -4f, 1.2f, false);

            s.Layer();
            s.Place(V(0.68f, 0.05f, 0.6f), 0, 14f, 0, 0.9f);
            Monster(s);
            for (int i = -1; i <= 1; i += 2) s.Mark(V(-0.075f + i * 0.25f, 3.01f, -1.28f));
            s.Layer();
            s.Place(V(-1.26f, 0.12f, -1.6f), 0, -152f, 0, 0.88f);
            Survivor(s);
            s.Mark(V(-0.42f, 1.39f, -0.85f));
            return s;
        }

        static void Monster(Scene s)
        {
            Stuff fur = new Stuff(p => Shade(Hex(0x3a2c30), 0.55f + 0.9f * Noise(p.x * 22f, p.y * 5f + p.z * 14f)), 0.15f), bone = new Stuff(p => Color.Lerp(Hex(0xb8a688), Hex(0xefe4c8), Cloudy(p.x * 5f, p.y * 5f + p.z * 3f)), 0.4f);
            Stuff hollow = new Stuff(Hex(0x120608), 0.1f), horn = new Stuff(p => Color.Lerp(Hex(0x6b5139), Hex(0xa98a62), Noise(p.x * 9f, p.y * 9f)), 0.35f), ember = new Stuff(Rgb(1f, 0.3f, 0.04f), 0.4f, 0f, 3f);
            // A great stooping back, with a ragged mane.
            s.Egg(V(0.1f, 1.5f, 0.55f), 1.05f, 1.35f, 0.8f, fur);
            s.Egg(V(0, 2.45f, 0.3f), 1.35f, 0.72f, 0.75f, fur).Join(0.45f);
            s.Limb(V(0, 2.6f, 0.1f), V(-0.05f, 2.75f, -0.5f), 0.55f, 0.42f, fur).Join(0.3f);
            for (int i = 0; i < 15; i++)
            {
                float a = (i - 7) * 0.24f, h = Hash(i, 4);
                s.Limb(V(Mathf.Sin(a) * 1.05f, 2.75f - 0.5f * Mathf.Abs(a) * 0.5f, 0.1f - 0.3f * Mathf.Cos(a)), V(Mathf.Sin(a) * (1.35f + 0.25f * h), 2.1f - 0.55f * h, -0.35f * Mathf.Cos(a) - 0.3f), 0.2f, 0.02f, fur);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                s.Limb(V(0.1f + i * 0.5f, 1.1f, 0.4f), V(0.1f + i * 0.72f, 0.55f, -0.1f), 0.42f, 0.24f, fur);
                s.Limb(V(0.1f + i * 0.72f, 0.55f, -0.1f), V(0.1f + i * 0.72f, 0.02f, 0.3f), 0.22f, 0.13f, fur).Join(0.1f);
            }
            // Long arms that end in claws.
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 shoulder = V(i * 1.2f, 2.45f, 0.1f), elbow = V(i * 1.72f, 1.35f, 0f), wrist = i < 0 ? V(-1.45f, 1.35f, -1.15f) : V(1.5f, 0.72f, -1f);
                s.Limb(shoulder, elbow, 0.34f, 0.2f, fur);
                s.Limb(elbow, wrist, 0.2f, 0.13f, fur).Join(0.1f);
                s.Ball(wrist, 0.19f, fur).Join(0.08f);
                for (int f = 0; f < 4; f++)
                {
                    float a = (f - 1.5f) * 0.42f;
                    Vector3 knuckle = wrist + V(Mathf.Sin(a) * 0.3f, -0.05f - 0.1f * Mathf.Cos(a), -0.3f), tip = knuckle + V(Mathf.Sin(a) * 0.12f - i * 0.05f, -0.34f, -0.14f);
                    s.Limb(wrist, knuckle, 0.08f, 0.07f, fur);
                    s.Limb(knuckle, tip, 0.065f, 0.008f, bone);
                }
            }
            // A deer's skull, tilted down at its prey.
            s.Egg(V(-0.05f, 3.05f, -0.85f), 0.44f, 0.38f, 0.5f, bone);
            s.Limb(V(-0.07f, 2.92f, -1.05f), V(-0.12f, 2.3f, -1.62f), 0.3f, 0.17f, bone).Join(0.16f);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Limb(V(-0.06f + i * 0.36f, 3f, -1.12f), V(-0.1f + i * 0.2f, 2.62f, -1.36f), 0.1f, 0.07f, bone).Join(0.08f);
                s.Egg(V(-0.07f + i * 0.27f, 3.02f, -1.28f), 0.15f, 0.135f, 0.17f, hollow).Cut(0.04f);
                s.Egg(V(-0.12f + i * 0.07f, 2.32f, -1.79f), 0.045f, 0.11f, 0.08f, hollow).Cut(0.02f);
            }
            s.Limb(V(-0.07f, 3.25f, -1.28f), V(-0.1f, 2.75f, -1.52f), 0.012f, 0.012f, hollow).Cut(0.02f);
            for (int i = -1; i <= 1; i += 2) { s.Ball(V(-0.07f + i * 0.255f, 3.01f, -1.2f), 0.075f, ember); s.Ball(V(-0.075f + i * 0.25f, 3.01f, -1.245f), 0.04f, new Stuff(Rgb(1f, 0.85f, 0.4f), 0.4f, 0f, 3f)); }
            s.Limb(V(-0.03f, 2.72f, -0.95f), V(-0.12f, 2f, -1.4f), 0.2f, 0.1f, bone); // the jaw hangs open
            for (int i = 0; i < 5; i++)
                for (int k = -1; k <= 1; k += 2)
                    s.Limb(V(-0.1f + k * (0.17f - i * 0.012f), 2.52f - i * 0.075f, -1.32f - i * 0.075f), V(-0.1f + k * (0.16f - i * 0.012f), 2.4f - i * 0.075f, -1.33f - i * 0.075f), 0.035f, 0.01f, bone);
            // Antlers.
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 a = V(-0.05f + i * 0.26f, 3.32f, -0.8f), b = a + V(i * 0.42f, 0.42f, 0.1f), c = b + V(i * 0.28f, 0.6f, -0.05f), d = c + V(-i * 0.12f, 0.5f, -0.18f);
                s.Limb(a, b, 0.1f, 0.085f, horn);
                s.Limb(b, c, 0.085f, 0.065f, horn).Join(0.03f);
                s.Limb(c, d, 0.065f, 0.012f, horn).Join(0.02f);
                s.Limb(a + (b - a) * 0.5f, a + (b - a) * 0.5f + V(-i * 0.03f, 0.42f, -0.22f), 0.06f, 0.012f, horn).Join(0.03f);
                s.Limb(b, b + V(-i * 0.1f, 0.5f, -0.2f), 0.065f, 0.012f, horn).Join(0.03f);
                s.Limb(b, b + V(i * 0.48f, 0.14f, -0.15f), 0.06f, 0.012f, horn).Join(0.03f);
                s.Limb(c, c + V(i * 0.38f, 0.28f, -0.1f), 0.055f, 0.012f, horn).Join(0.03f);
            }
        }

        /// <summary>Someone small in a blue coat and a woolly hat, holding a light up.</summary>
        static void Survivor(Scene s)
        {
            Stuff coat = new Stuff(Hex(0x2f6fd8), 0.25f), trousers = new Stuff(Hex(0x2a2f3f), 0.2f), hat = new Stuff(p => Mathf.Repeat(p.y * 16f, 1f) < 0.25f ? Hex(0x8a3a1e) : Hex(0xd9622e), 0.1f), skin = new Stuff(Hex(0xe8b48c), 0.35f), pack = new Stuff(Hex(0x7a5532), 0.3f);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Limb(V(i * 0.15f, 0.7f, 0), V(i * 0.2f, 0.12f, i * 0.14f), 0.14f, 0.11f, trousers);
                s.Egg(V(i * 0.2f, 0.07f, i * 0.14f - 0.06f), 0.12f, 0.09f, 0.2f, new Stuff(Hex(0x3a2417), 0.3f));
            }
            s.Limb(V(0, 0.75f, 0), V(0, 1.2f, 0), 0.29f, 0.27f, coat);
            s.Box(V(0, 1.08f, 0.32f), V(0.46f, 0.56f, 0.26f), 0.09f, pack);
            s.Limb(V(-0.26f, 1.42f, 0.32f), V(0.26f, 1.42f, 0.32f), 0.1f, 0.1f, new Stuff(Hex(0x3f7d52), 0.2f));
            s.Ball(V(0, 1.66f, -0.03f), 0.27f, skin);
            s.Egg(V(0, 1.74f, 0.01f), 0.29f, 0.25f, 0.29f, hat);
            s.Ring(V(0, 1.68f, 0), 0.265f, 0.05f, hat);
            s.Ball(V(0, 2.02f, 0.02f), 0.09f, new Stuff(Hex(0xf3ead6), 0.1f));
            s.Limb(V(-0.28f, 1.25f, 0), V(-0.42f, 1.2f, -0.42f), 0.11f, 0.09f, coat); // holds the light
            s.Limb(V(0.28f, 1.25f, 0), V(0.46f, 0.92f, -0.16f), 0.11f, 0.09f, coat);
            s.Ball(V(-0.42f, 1.22f, -0.48f), 0.1f, skin);
            s.Ball(V(0.47f, 0.88f, -0.2f), 0.1f, skin);
            s.Limb(V(-0.42f, 1.22f, -0.42f), V(-0.42f, 1.36f, -0.74f), 0.055f, 0.055f, new Stuff(Hex(0x1c1c22), 0.6f));
            s.Limb(V(-0.42f, 1.35f, -0.72f), V(-0.42f, 1.39f, -0.8f), 0.085f, 0.1f, new Stuff(Rgb(1f, 0.95f, 0.75f), 0.6f, 0f, 1.6f));
        }
    }
}
