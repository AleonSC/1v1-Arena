using UnityEngine;

namespace MenuArt
{
    public static partial class Scenes
    {
        /// <summary>A test dummy, and in front of it a red and a blue fist with a knife. Layers: dummy, blue, red. Marks: where the blades meet, on each.</summary>
        public static Scene Crash()
        {
            Color wall = Hex(0xb9c0c6);
            var s = new Scene
            {
                Eye = V(0, 1.7f, -9f), Target = V(0, 1.62f, 0), Fov = 25f, Loose = true, // everything moves: the menu draws the shadows
                KeyFrom = V(-0.4f, 0.85f, -0.6f), Key = Rgb(1f, 0.97f, 0.9f), KeyPower = 1.75f,
                Above = Rgb(0.62f, 0.68f, 0.78f), Below = Rgb(0.4f, 0.36f, 0.34f),
                RimFrom = V(0.8f, 0.5f, 0.55f), Rim = new Color(0.7f, 0.85f, 1f, 1.3f), Rim2From = V(-0.8f, 0.5f, 0.55f), Rim2 = new Color(1f, 0.85f, 0.7f, 1.3f),
                Fog = wall, FogFrom = 14f, FogTo = 60f,
                Backdrop = (x, y) => wall,
            };
            Stuff black = new Stuff(Hex(0x1b1c20), 0.4f), yellow = new Stuff(Hex(0xf7b512), 0.45f);
            // A wall like the ones that cars are driven into: a chequered board to measure by, over yellow and black blocks.
            s.Ground(-0.6f, new Stuff(p => Mathf.Repeat(p.x / 1.2f + 0.5f, 1f) < 0.03f || Mathf.Repeat(p.z / 1.2f, 1f) < 0.03f ? Hex(0x4c5158) : Shade(Hex(0xc9cdd0), 0.9f + 0.15f * Cloudy(p.x, p.z)), 0.45f));
            s.Box(V(0, 3f, 4.6f), V(20f, 9f, 0.4f), 0.02f, new Stuff(p =>
            {
                float x = p.x, y = p.y;
                if (Mathf.Abs(x) < 3.9f && y > -2.05f && y < 1.05f)
                {
                    if (Mathf.Abs(x) > 3.8f || y < -1.95f || y > 0.95f) return Hex(0x2a2c31);
                    return (Mathf.FloorToInt(x / 0.6f) + Mathf.FloorToInt((y + 1.95f) / 0.58f)) % 2 == 0 ? Hex(0xf1f2f0) : Hex(0x34373d);
                }
                return Shade(wall, y < -2.4f ? 0.5f : 0.95f);
            }, 0.15f));
            for (int i = -4; i <= 4; i++) s.Box(V(i * 1.42f, -0.12f, 3.6f), V(1.36f, 0.98f, 0.7f), 0.14f, i % 2 == 0 ? yellow : black);
            for (int i = -1; i <= 1; i += 2) s.Box(V(i * 1.9f, 4.35f, 3.4f), V(2.3f, 0.12f, 0.6f), 0.04f, new Stuff(Color.white, 0.2f, 0f, 2.2f));

            s.Layer();
            s.Place(V(0, 0.1f, 1f), 0, 0, 0, 1.06f);
            Dummy(s, black);
            s.Layer();
            Fist(s, Blue, -1);
            s.Layer();
            Fist(s, Red, 1);
            return s;
        }

        static void Dummy(Scene s, Stuff black)
        {
            // The mark that says "measure this": a circle in quarters.
            Stuff Marked(float x, float y, float r) => new Stuff(p =>
            {
                float u = p.x - x, v = p.y - y, d = Far(u, v);
                if (p.z < 0f && d < r) return d > r * 0.87f || u * v > 0f ? Hex(0x17181c) : Hex(0xffd21e);
                return Shade(Hex(0xe9a336), 0.95f + 0.1f * Noise(p.x * 9f, p.y * 9f));
            }, 0.5f);
            var skin = new Stuff(Hex(0xe9a336), 0.5f);
            s.Limb(V(0, -0.6f, 0.15f), V(0, 0.5f, 0.1f), 0.09f, 0.09f, black); // its post
            s.Egg(V(0, 0.42f, 0), 0.43f, 0.32f, 0.31f, black);
            s.Egg(V(0, 1.12f, 0), 0.6f, 0.62f, 0.4f, Marked(0f, 0.02f, 0.3f));
            s.Tube(V(0, 1.78f, 0.02f), 0.15f, 0.34f, 0.03f, black);
            for (int i = 0; i < 3; i++) s.Ring(V(0, 1.68f + i * 0.09f, 0.02f), 0.16f, 0.035f, black);
            s.Egg(V(0, 2.32f, 0), 0.4f, 0.47f, 0.42f, skin);
            s.Egg(V(0, 2.12f, -0.06f), 0.32f, 0.27f, 0.34f, skin).Join(0.1f);
            s.Limb(V(0, 2.36f, -0.4f), V(0, 2.2f, -0.47f), 0.05f, 0.075f, skin).Join(0.06f); // a nose, and no face
            for (int i = -1; i <= 1; i += 2) s.Egg(V(i * 0.17f, 2.37f, -0.36f), 0.1f, 0.075f, 0.06f, skin).Cut(0.05f);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Egg(V(i * 0.4f, 2.3f, 0.04f), 0.05f, 0.17f, 0.17f, Marked(0f, 0f, 0f));
                s.Ball(V(i * 0.72f, 1.42f, 0), 0.2f, black);
                s.Limb(V(i * 0.76f, 1.36f, 0), V(i * 0.92f, 0.72f, 0.05f), 0.17f, 0.14f, skin);
                s.Ball(V(i * 0.93f, 0.66f, 0.04f), 0.15f, black);
                s.Limb(V(i * 0.94f, 0.6f, 0.02f), V(i * 0.98f, 0f, -0.2f), 0.14f, 0.11f, skin);
            }
            s.Limb(V(-0.1f, 2.06f, -0.39f), V(0.1f, 2.06f, -0.39f), 0.018f, 0.018f, black);
        }

        /// <summary>A gloved fist with a big knife, coming in from below; way = 1 for the one on the left.</summary>
        static void Fist(Scene s, Color color, int way)
        {
            Stuff sleeve = new Stuff(color, 0.35f), cuff = new Stuff(Shade(color, 0.55f), 0.4f), glove = new Stuff(Hex(0x26282e), 0.4f), pad = new Stuff(Shade(color, 0.85f), 0.5f), grip = new Stuff(Hex(0x17181b), 0.5f);
            // Its own axes: y along the blade, x towards the edge.
            s.Place(V(way * -1.02f, 1f, way > 0 ? -1.7f : -1.35f), 0f, way * 14f, way * -47f, 0.92f);
            s.Slab(V(0, 0, 0), 0.075f, Steel, 0.012f, -0.13f, 0.3f, 0.17f, 0.3f, 0.19f, 1.15f, 0.12f, 1.48f, -0.08f, 1.82f, -0.12f, 1.5f, -0.13f, 1.3f);
            s.Slab(V(0.13f, 0.86f, 0), 0.03f, new Stuff(Rgb(0.95f, 0.97f, 1f), 0.8f, 0.8f), 0.008f, 0f, -0.5f, 0.1f, -0.46f, 0.105f, 0.3f, 0.02f, 0.62f, -0.12f, 0.86f, -0.03f, 0.55f); // ground edge
            s.Box(V(0.02f, 0.26f, 0), V(0.56f, 0.1f, 0.2f), 0.04f, grip); // guard
            s.Limb(V(0, 0.25f, 0), V(0, -0.5f, 0), 0.1f, 0.115f, grip);
            s.Ball(V(0, -0.52f, 0), 0.13f, Steel);
            // The hand round it.
            s.Egg(V(-0.13f, -0.12f, 0.05f), 0.2f, 0.33f, 0.24f, glove);
            for (int f = 0; f < 4; f++)
            {
                float y = 0.13f - f * 0.155f;
                s.Limb(V(-0.17f, y, -0.13f), V(0.13f, y - 0.01f, -0.19f), 0.095f, 0.09f, glove).Join(0.02f);
                s.Limb(V(0.13f, y - 0.01f, -0.19f), V(0.17f, y - 0.01f, 0.05f), 0.09f, 0.08f, glove).Join(0.02f);
                s.Box(V(-0.12f, y, -0.225f), V(0.15f, 0.12f, 0.06f), 0.025f, pad);
            }
            s.Limb(V(-0.1f, 0.12f, 0.2f), V(0.12f, 0.2f, 0.06f), 0.1f, 0.085f, glove).Join(0.03f);
            // The arm goes down and out of the picture.
            Vector3 wrist = V(-0.22f, -0.46f, 0.02f), off = V(-0.2f, -0.97f, 0.1f);
            s.Limb(V(-0.14f, -0.18f, 0.04f), wrist, 0.2f, 0.18f, glove).Join(0.06f);
            s.Limb(wrist, wrist + off * 0.2f, 0.225f, 0.235f, cuff);
            s.Limb(wrist + off * 0.18f, wrist + off * 3f, 0.24f, 0.4f, sleeve);
            s.Mark(V(0.1f, 1.02f, 0f));
        }
    }
}
