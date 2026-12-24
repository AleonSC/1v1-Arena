using UnityEngine;

namespace MenuArt
{
    public static partial class Scenes
    {
        /// <summary>An air hockey table in an arcade: a red glove and a blue glove on their mallets, and a burning puck between them.</summary>
        public static Scene Hockey()
        {
            Color night = Hex(0x150a2e);
            var s = new Scene
            {
                Eye = V(0, 4.1f, -7.6f), Target = V(0, 0.84f, 0.35f), Fov = 32f, Loose = true, // everything moves: the menu draws the shadows
                KeyFrom = V(-0.35f, 0.9f, -0.45f), Key = Rgb(1f, 0.95f, 0.95f), KeyPower = 1.5f,
                Above = Rgb(0.42f, 0.34f, 0.74f), Below = Rgb(0.3f, 0.14f, 0.36f),
                RimFrom = V(0.8f, 0.45f, 0.6f), Rim = new Color(0.25f, 0.7f, 1f, 2.4f), Rim2From = V(-0.8f, 0.4f, 0.55f), Rim2 = new Color(1f, 0.3f, 0.55f, 2.2f),
                Fog = night, FogFrom = 12f, FogTo = 22f,
                Backdrop = (x, y) => night,
            };
            const float wide = 2.35f, near = -2.9f, far = 3.4f, mid = 0.35f;
            Stuff red = new Stuff(Rgb(1f, 0.16f, 0.12f), 0.4f, 0f, 2.4f), blue = new Stuff(Rgb(0.12f, 0.5f, 1f), 0.4f, 0f, 2.4f), body = new Stuff(Hex(0x1b1630), 0.7f);
            // A carpet with stars and squiggles, as in every arcade there ever was.
            s.Ground(-2.2f, new Stuff(p =>
            {
                int ix = Mathf.FloorToInt(p.x / 0.8f), iz = Mathf.FloorToInt(p.z / 0.8f);
                float u = Mathf.Repeat(p.x / 0.8f, 1f) - 0.5f, v = Mathf.Repeat(p.z / 0.8f, 1f) - 0.5f, pick = Hash(ix, iz);
                bool on = pick < 0.35f ? Far(u, v) < 0.17f : pick < 0.7f ? Mathf.Abs(v - 0.13f * Mathf.Sin(u * 13f)) < 0.05f && Mathf.Abs(u) < 0.36f : Mathf.Abs(Far(u, v) - 0.2f) < 0.045f;
                return on ? new[] { Hex(0xff4fa3), Hex(0x3fd8ff), Hex(0xffd23a), Hex(0x7a5cff) }[(int)(Hash(iz, ix) * 3.99f)] : Hex(0x120c26);
            }, 0.1f));
            // The ice: red on the left, blue on the right, with lines painted on.
            s.Box(V(0, -0.2f, mid * 0.7f), V(wide * 2f + 0.1f, 0.4f, far - near + 0.1f), 0.02f, new Stuff(p =>
            {
                float x = p.x, z = p.z, ring = Mathf.Abs(Far(x, z) - 0.78f), line = Mathf.Min(Mathf.Abs(x), ring);
                float k = Smooth(0.6f, -0.6f, x), hole = Far(Mathf.Repeat(x, 0.3f) - 0.15f, Mathf.Repeat(z, 0.3f) - 0.15f);
                var c = Color.Lerp(Hex(0x6f8df5), Hex(0xf97a8c), k);
                if (hole < 0.022f) c = Shade(c, 0.6f);
                if (line < 0.045f || Far(x, z) < 0.12f) return new Color(1f, 1f, 1f, 1.25f);
                if (Mathf.Abs(Mathf.Abs(x) - 1.45f) < 0.035f) return x < 0f ? Rgb(1f, 0.25f, 0.25f) : Rgb(0.2f, 0.45f, 1f);
                return c;
            }, 0.85f));
            // Rails, with a glowing tube on top that changes colour halfway.
            for (int i = -1; i <= 1; i += 2)
            {
                float z = i < 0 ? near : far;
                s.Box(V(0, 0.02f, z), V(wide * 2f + 0.7f, 0.62f, 0.34f), 0.1f, body);
                s.Box(V(i * (wide + 0.17f), 0.02f, mid * 0.7f), V(0.34f, 0.62f, far - near + 0.3f), 0.1f, body);
                s.Limb(V(-wide - 0.17f, 0.36f, z), V(-0.03f, 0.36f, z), 0.055f, 0.055f, red);
                s.Limb(V(0.03f, 0.36f, z), V(wide + 0.17f, 0.36f, z), 0.055f, 0.055f, blue);
                s.Limb(V(i * (wide + 0.17f), 0.36f, near), V(i * (wide + 0.17f), 0.36f, far), 0.055f, 0.055f, i < 0 ? red : blue);
            }
            s.Box(V(0, -0.9f, mid * 0.7f), V(wide * 2f + 0.3f, 1.3f, far - near), 0.15f, new Stuff(Hex(0x2a1f4d), 0.5f));
            // Arcade machines along the back.
            Color[] trims = { Hex(0xff3d9a), Hex(0x2fd8ff), Hex(0xffc53a), Hex(0x5dff8a), Hex(0xa06bff) };
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 1.75f, z = 6.6f + 0.18f * Mathf.Abs(i);
                var trim = new Stuff(trims[i + 2], 0.3f, 0f, 1.9f);
                int n = i;
                s.Box(V(x, 0f, z), V(1.5f, 4.6f, 1f), 0.08f, body);
                s.Box(V(x, 0.42f, z - 0.62f), V(1.36f, 0.16f, 0.7f), 0.06f, new Stuff(Shade(trims[i + 2], 0.5f), 0.5f)).Turn(-14f, 0, 0);
                s.Box(V(x, 1.15f, z - 0.5f), V(1.16f, 0.92f, 0.08f), 0.03f, new Stuff(p =>
                {
                    var c = Color.Lerp(trims[(n + 4) % 5], trims[(n + 6) % 5], Smooth(-0.4f, 0.4f, p.y + 0.2f * Mathf.Sin(p.x * 6f + n)));
                    float dot = Far(p.x - 0.2f * Mathf.Sin(n * 2f), p.y - 0.1f);
                    return new Color(dot < 0.17f ? 1f : c.r * 0.7f, dot < 0.17f ? 0.95f : c.g * 0.7f, dot < 0.17f ? 0.8f : c.b * 0.7f, 1.5f);
                }, 0.6f));
                s.Box(V(x, 2f, z - 0.52f), V(1.4f, 0.42f, 0.12f), 0.05f, trim);
                foreach (int e in new[] { -1, 1 }) s.Limb(V(x + e * 0.74f, -1.2f, z - 0.5f), V(x + e * 0.74f, 2.2f, z - 0.5f), 0.035f, 0.035f, trim);
            }
            s.Light(V(-wide, 0.7f, 0f), new Color(1f, 0.15f, 0.15f, 1.6f), 3f);
            s.Light(V(wide, 0.7f, 0f), new Color(0.15f, 0.45f, 1f, 1.6f), 3f);

            s.Layer();
            s.Place(V(-1.34f, 0.02f, -0.75f), 0, 0, 0, 1.12f);
            Striker(s, Red, 1);
            s.Layer();
            s.Place(V(1.38f, 0.02f, 0.55f), 0, 0, 0, 1.12f);
            Striker(s, Blue, -1);
            s.Layer();
            s.Place(V(0, 0.02f, 0f), 0, 0, 0, 1.25f);
            s.Tube(V(0, 0.09f, 0), 0.38f, 0.17f, 0.06f, new Stuff(p => Far(p.x, p.z) < 0.24f ? new Color(1f, 0.86f, 0.35f, 1.9f) : new Color(1f, 0.38f, 0.08f, 1.5f), 0.7f));
            s.Ring(V(0, 0.17f, 0), 0.3f, 0.035f, new Stuff(Rgb(1f, 0.95f, 0.75f), 0.6f, 0f, 1.8f));
            s.Mark(V(0, 0.12f, 0));
            s.Place();
            s.Mark(V(-1.34f, 0f, -0.75f));
            s.Mark(V(1.38f, 0f, 0.55f));
            return s;
        }

        /// <summary>A mallet with a gloved hand on it, reaching in from the side; way = 1 for the one on the left.</summary>
        static void Striker(Scene s, Color color, int way)
        {
            Stuff shell = new Stuff(color, 0.8f), pale = new Stuff(Color.Lerp(color, Color.white, 0.3f), 0.8f), glove = new Stuff(Hex(0xf6f1ea), 0.3f), sleeve = new Stuff(Shade(color, 0.75f), 0.2f), felt = new Stuff(Hex(0x15121f), 0.1f);
            s.Tube(V(0, 0.06f, 0), 0.7f, 0.08f, 0.03f, felt);
            s.Spun(V(0, 0.1f, 0), shell, 0.03f, true, 0.2f, 0.42f, 0.42f, 0.26f, 0.56f, 0.3f, 0.7f, 0.2f, 0.7f, 0.02f);
            s.Ring(V(0, 0.36f, 0), 0.6f, 0.05f, pale);
            s.Tube(V(0, 0.55f, 0), 0.2f, 0.7f, 0.1f, shell);
            // The hand over the knob: a palm, four fingers in front and a thumb.
            s.Egg(V(-way * 0.08f, 0.98f, 0.04f), 0.35f, 0.24f, 0.36f, glove);
            for (int i = 0; i < 4; i++)
            {
                float x = way * (0.25f - i * 0.165f), front = -0.27f - 0.05f * (1.5f - Mathf.Abs(i - 1.5f));
                s.Limb(V(x, 1.04f, -0.12f), V(x * 1.04f, 0.92f, front), 0.105f, 0.1f, glove).Join(0.04f);
                s.Limb(V(x * 1.04f, 0.92f, front), V(x * 0.9f, 0.66f, front + 0.03f), 0.1f, 0.085f, glove).Join(0.03f);
            }
            s.Limb(V(way * 0.2f, 0.98f, 0.1f), V(way * 0.4f, 0.72f, 0.02f), 0.115f, 0.095f, glove).Join(0.05f);
            // The arm goes up and out of the picture.
            s.Limb(V(-way * 0.24f, 1.08f, 0.12f), V(-way * 0.62f, 1.36f, 0.3f), 0.22f, 0.22f, glove).Join(0.1f);
            s.Ring(V(-way * 0.62f, 1.36f, 0.3f), 0.24f, 0.1f, pale).Turn(0, 0, way * 52f);
            s.Limb(V(-way * 0.66f, 1.4f, 0.32f), V(-way * 2.4f, 2.5f, 1.2f), 0.26f, 0.4f, sleeve);
        }
    }
}
