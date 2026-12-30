using UnityEngine;

namespace Sector
{
    /// <summary>The rail rifle, the cells it is loaded with and its drum, and a drone. In metres, the way they lie in the hand: z is ahead.</summary>
    public static class SectorModels
    {
        const float Turn = 2f * Mathf.PI;
        public static readonly Vector3 Muzzle = new Vector3(0f, 0.012f, 1.02f);
        static Color32 P(Color c, float glow = 0f) => SectorShape.Paint(c, glow);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static Mesh Gun(Color own)
        {
            var s = new SectorShape();
            Color32 hull = P(SectorLook.Hull), side = P(SectorLook.Hull3), dark = P(SectorLook.Dark), dark2 = P(SectorLook.Dark2), black = P(SectorLook.Ink), light = P(own, 1f), amber = P(SectorLook.Amber, 1f), steel = P(SectorLook.Steel), steel2 = P(SectorLook.Steel2), cloth = P(SectorLook.Cloth), skin = P(SectorLook.Skin);

            // The other arm is made of steel
            s.Tube(steel2, 10, true, (V(-0.02f, -0.085f, 0.44f), 0.045f), (V(-0.12f, -0.17f, 0.3f), 0.05f), (V(-0.42f, -0.38f, 0.02f), 0.08f));
            s.Tube(light, 10, true, (V(-0.078f, -0.134f, 0.359f), 0.051f), (V(-0.095f, -0.149f, 0.335f), 0.053f));
            s.Tube(steel, 10, true, (V(-0.075f, -0.13f, 0.365f), 0.042f), (V(-0.012f, -0.075f, 0.47f), 0.046f));
            for (int i = 0; i < 4; i++)
            {
                float z = 0.4f + i * 0.031f;
                s.Tube(steel, 7, true, (V(-0.03f, -0.085f, z), 0.0145f), (V(-0.074f, -0.045f, z), 0.0145f), (V(-0.062f, -0.002f, z), 0.012f));
                s.Tube(light, 5, true, (V(-0.0885f, -0.046f, z), 0.0035f), (V(-0.0865f, -0.034f, z), 0.0035f));
            }

            // The barrel: two jaws, and the shot charges between them
            s.Slab(0f, 0.3f, 0.9f, new Vector2(0.05f, 0.036f), new Vector2(-0.075f, -0.048f), new Vector2(-0.03f, -0.018f), dark, P(new Color(0.13f, 0.1f, 0.27f)), dark2, 0.1f);
            s.Tube(black, 10, true, (V(0f, 0.004f, 0.28f), 0.03f), (V(0f, 0.004f, 0.93f), 0.024f));
            s.Tube(light, 8, true, (V(0f, 0.004f, 0.3f), 0.026f), (V(0f, 0.004f, 0.965f), 0.02f));
            foreach (float e in new[] { 1f, -1f })
            {
                s.Slab(e * 0.042f, 0.28f, 0.9f, new Vector2(0.017f, 0.013f), new Vector2(0.022f, 0.017f), new Vector2(0.068f, 0.048f), hull, side, dark, 0.35f);
                s.Slab(e * 0.036f, 0.9f, 1.03f, new Vector2(0.013f, 0.005f), new Vector2(0.01f, 0.014f), new Vector2(0.048f, 0.03f), light, light, light, 0.3f);
                for (int i = 0; i < 4; i++) s.Box(V(e * (0.041f - i * 0.0012f), 0.0635f - i * 0.0032f, 0.47f + i * 0.11f), V(0.036f, 0.012f, 0.026f), black);
                s.Box(V(e * 0.0595f, 0.036f, 0.56f), V(0.004f, 0.006f, 0.42f), light);
            }
            foreach (float z in new[] { 0.46f, 0.7f }) s.Tube(dark, 7, true, (V(-0.056f, 0.02f, z), 0.009f), (V(-0.034f, 0.074f, z), 0.009f), (V(0.034f, 0.074f, z), 0.009f), (V(0.056f, 0.02f, z), 0.009f));
            s.Tube(dark2, 8, true, (V(0f, -0.085f, 0.32f), 0.016f), (V(0f, -0.07f, 0.86f), 0.011f));

            // The drum with its six cells
            s.Place = Matrix4x4.Translate(V(0f, -0.005f, 0f));
            s.Lathe(dark2, 24, new Vector2(0.125f, 0f), new Vector2(0.125f, 0.082f), new Vector2(0.135f, 0.096f), new Vector2(0.262f, 0.096f), new Vector2(0.272f, 0.08f), new Vector2(0.272f, 0f));
            foreach (float z in new[] { 0.128f, 0.262f }) s.Lathe(P(SectorLook.Hull2), 24, new Vector2(z, 0.09f), new Vector2(z, 0.102f), new Vector2(z + 0.012f, 0.102f), new Vector2(z + 0.012f, 0.09f));
            for (int i = 0; i < 6; i++)
            {
                float a = (i + 0.5f) / 6f * Turn, x = Mathf.Cos(a) * 0.088f, y = Mathf.Sin(a) * 0.088f;
                s.Tube(black, 8, true, (V(x, y, 0.15f), 0.02f), (V(x, y, 0.25f), 0.02f)); s.Tube(amber, 7, true, (V(x * 1.13f, y * 1.13f, 0.165f), 0.0115f), (V(x * 1.13f, y * 1.13f, 0.235f), 0.0115f));
            }
            s.Place = Matrix4x4.identity;

            // The body
            s.Slab(0f, -0.26f, 0.12f, new Vector2(0.052f, 0.06f), new Vector2(-0.075f, -0.07f), new Vector2(0.05f, 0.062f), hull, side, dark2);
            foreach (float e in new[] { 1f, -1f }) { s.Box(V(e * 0.0575f, -0.022f, -0.06f), V(0.008f, 0.046f, 0.26f), dark); s.Box(V(e * 0.062f, -0.022f, -0.055f), V(0.004f, 0.009f, 0.22f), light); s.Box(V(e * 0.056f, -0.055f, 0.06f), V(0.01f, 0.012f, 0.05f), amber); }
            s.Box(V(0f, 0.062f, -0.07f), V(0.042f, 0.016f, 0.34f), dark);
            for (int i = 0; i < 7; i++) s.Box(V(0f, 0.071f, -0.215f + i * 0.047f), V(0.034f, 0.008f, 0.02f), black);
            s.Slab(0f, -0.4f, -0.26f, new Vector2(0.034f, 0.04f), new Vector2(-0.07f, -0.055f), new Vector2(0.03f, 0.036f), dark, dark2, dark2);
            s.Box(V(0f, -0.012f, -0.404f), V(0.05f, 0.06f, 0.012f), black); s.Box(V(0f, 0.0f, -0.412f), V(0.03f, 0.03f, 0.008f), amber);

            // The sight: a pane of light in a frame (the pane is SectorGun's)
            foreach (float e in new[] { 1f, -1f }) { s.Tube(dark, 6, true, (V(e * 0.03f, 0.06f, -0.02f), 0.007f), (V(e * 0.044f, 0.075f, 0.04f), 0.007f)); s.Tube(light, 6, true, (V(e * 0.043f, 0.074f, 0.04f), 0.0036f), (V(e * 0.037f, 0.146f, 0.04f), 0.0036f)); }
            s.Tube(light, 6, true, (V(-0.037f, 0.146f, 0.04f), 0.0036f), (V(0.037f, 0.146f, 0.04f), 0.0036f));

            // Your own hand on the grip
            s.Tube(dark2, 9, true, (V(0f, -0.06f, -0.17f), 0.032f), (V(0.006f, -0.19f, -0.23f), 0.034f));
            s.Tube(cloth, 10, true, (V(0.07f, -0.2f, -0.29f), 0.058f), (V(0.4f, -0.42f, -0.42f), 0.1f));
            s.Tube(light, 10, true, (V(0.066f, -0.19f, -0.283f), 0.058f), (V(0.08f, -0.2f, -0.294f), 0.06f));
            s.Tube(skin, 9, true, (V(0.02f, -0.115f, -0.21f), 0.043f), (V(0.045f, -0.165f, -0.255f), 0.046f));
            for (int i = 0; i < 3; i++) s.Tube(skin, 7, true, (V(0.03f, -0.1f - i * 0.03f, -0.2f - i * 0.012f), 0.0155f), (V(-0.036f, -0.1f - i * 0.03f, -0.178f - i * 0.012f), 0.0155f), (V(-0.034f, -0.102f - i * 0.03f, -0.215f - i * 0.012f), 0.014f));
            s.Tube(skin, 7, true, (V(0.04f, -0.075f, -0.225f), 0.0155f), (V(-0.02f, -0.064f, -0.235f), 0.0155f), (V(-0.054f, -0.06f, -0.17f), 0.014f));
            return s.Make("Gun");
        }

        /// <summary>One energy cell, as long as 2.4 of its own radius. Its front is ahead.</summary>
        public static Mesh Cell()
        {
            var s = new SectorShape();
            Color32 steel = P(SectorLook.Steel), dark = P(SectorLook.Dark2), hot = P(SectorLook.Amber, 1f), white = P(SectorLook.White, 1f);
            s.Lathe(steel, 20, new Vector2(-1.2f, 0f), new Vector2(-1.2f, 0.72f));
            s.Lathe(steel, 20, new Vector2(-1.24f, 0.72f), new Vector2(-1.24f, 0.96f), new Vector2(-1.1f, 1f), new Vector2(-0.72f, 1f), new Vector2(-0.68f, 0.86f));
            s.Lathe(dark, 20, new Vector2(-1.21f, 0.5f), new Vector2(-1.21f, 0.72f)); s.Lathe(hot, 20, new Vector2(-1.22f, 0.24f), new Vector2(-1.22f, 0.52f)); s.Lathe(white, 14, new Vector2(-1.225f, 0f), new Vector2(-1.225f, 0.25f));
            s.Lathe(hot, 20, new Vector2(-0.7f, 0.84f), new Vector2(0.72f, 0.84f));
            for (int i = 0; i < 6; i++) { float a = i * Turn / 6f; s.Box(V(Mathf.Cos(a) * 0.86f, Mathf.Sin(a) * 0.86f, 0f), V(0.13f, 0.13f, 1.5f), dark); }
            s.Lathe(steel, 20, new Vector2(0.68f, 0.86f), new Vector2(0.72f, 1f), new Vector2(1.02f, 1f), new Vector2(1.2f, 0.66f), new Vector2(1.2f, 0f));
            return s.Make("Cell");
        }

        /// <summary>The drum as one looks into it from behind, 1 wide to its edge, with its first chamber on top. The chambers are holes in what one sees.</summary>
        public static Mesh Drum(Color own)
        {
            var s = new SectorShape();
            Color32 plate = P(new Color(0.17f, 0.14f, 0.36f)), dark = P(SectorLook.Dark), black = P(SectorLook.Ink), light = P(own, 1f), hull = P(SectorLook.Hull2);
            s.Lathe(plate, 48, new Vector2(0f, 0f), new Vector2(0f, 0.95f));
            s.Lathe(hull, 48, new Vector2(0f, 0.93f), new Vector2(-0.05f, 0.95f), new Vector2(-0.05f, 1.02f), new Vector2(0.03f, 1.06f), new Vector2(0.5f, 1.06f), new Vector2(0.56f, 0.98f));
            s.Lathe(light, 48, new Vector2(-0.056f, 0.97f), new Vector2(-0.056f, 1.0f));
            s.Lathe(dark, 48, new Vector2(0.56f, 0.98f), new Vector2(0.56f, 0f));
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.PI / 2f - i * Turn / 6f, b = a - Turn / 12f, x = Mathf.Cos(a) * 0.6f, y = Mathf.Sin(a) * 0.6f;
                s.Place = Matrix4x4.Translate(V(x, y, 0f));
                s.Lathe(black, 24, new Vector2(-0.012f, 0f), new Vector2(-0.012f, 0.245f)); s.Lathe(hull, 24, new Vector2(-0.01f, 0.245f), new Vector2(-0.05f, 0.255f), new Vector2(-0.05f, 0.285f), new Vector2(0f, 0.3f));
                s.Place = Matrix4x4.TRS(V(Mathf.Cos(b) * 0.72f, Mathf.Sin(b) * 0.72f, 0f), Quaternion.Euler(0f, 0f, b * Mathf.Rad2Deg), Vector3.one);
                s.Box(V(0f, 0f, -0.02f), V(0.36f, 0.13f, 0.05f), dark); s.Box(V(0.15f, 0f, -0.05f), V(0.03f, 0.09f, 0.02f), light); s.Box(V(0.36f, 0f, 0.25f), V(0.05f, 0.2f, 0.4f), dark);
            }
            s.Place = Matrix4x4.identity;
            s.Lathe(dark, 28, new Vector2(-0.09f, 0f), new Vector2(-0.09f, 0.17f), new Vector2(-0.03f, 0.23f), new Vector2(0f, 0.23f)); s.Lathe(light, 28, new Vector2(-0.094f, 0.15f), new Vector2(-0.094f, 0.17f));
            return s.Make("Drum");
        }

        /// <summary>A guard drone. It looks at whoever comes up the street.</summary>
        public static Mesh Drone(Color own)
        {
            var s = new SectorShape();
            const float k = 0.0128f;
            Color32 up = P(new Color(0.66f, 0.61f, 0.95f)), down = P(new Color(0.35f, 0.29f, 0.69f)), dark = P(SectorLook.Dark2), light = P(own, 1f), cyan = P(SectorLook.Cyan, 1f), black = P(SectorLook.Ink);
            var hull = new[] { new Vector2(-30f, 4f), new Vector2(-15f, 24f), new Vector2(15f, 24f), new Vector2(30f, 4f), new Vector2(18f, -22f), new Vector2(-18f, -22f) };
            for (int i = 0; i < hull.Length; i++) hull[i] *= k;
            s.Extrude(hull, -0.2f, -0.02f, 0.78f, 1f, i => i < 3 ? up : down, down, dark);
            s.Extrude(hull, -0.02f, 0.26f, 1f, 0.6f, i => i < 3 ? up : down, down, dark);
            s.Lathe(black, 20, new Vector2(-0.205f, 0f), new Vector2(-0.205f, 0.215f), new Vector2(-0.1f, 0.24f)); s.Lathe(light, 24, new Vector2(-0.212f, 0.15f), new Vector2(-0.225f, 0.165f), new Vector2(-0.225f, 0.195f), new Vector2(-0.205f, 0.205f));
            s.Lathe(light, 16, new Vector2(-0.25f, 0.045f), new Vector2(-0.235f, 0.09f), new Vector2(-0.205f, 0.115f)); s.Lathe(P(SectorLook.White, 1f), 14, new Vector2(-0.262f, 0f), new Vector2(-0.25f, 0.05f));
            s.Box(V(0f, 0.31f, 0.06f), V(0.05f, 0.05f, 0.24f), dark); s.Box(V(0f, 0.34f, 0.12f), V(0.012f, 0.16f, 0.012f), dark); s.Box(V(0f, 0.43f, 0.12f), V(0.03f, 0.03f, 0.03f), light);
            s.Extrude(new[] { new Vector2(-0.1f, -0.28f), new Vector2(-0.07f, -0.2f), new Vector2(0.07f, -0.2f), new Vector2(0.1f, -0.28f) }, -0.08f, 0.1f, 1f, 1f, i => i == 3 ? light : dark, dark, dark);
            foreach (float e in new[] { 1f, -1f })
            {
                s.Tube(dark, 7, true, (V(e * 0.27f, 0.1f, 0f), 0.045f), (V(e * 0.55f, 0.29f, 0f), 0.032f)); s.Tube(P(own, 0.9f), 5, true, (V(e * 0.33f, 0.15f, -0.04f), 0.012f), (V(e * 0.49f, 0.26f, -0.034f), 0.012f));
                s.Place = Matrix4x4.TRS(V(e * 0.57f, 0.34f, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
                s.Lathe(cyan, 22, new Vector2(-0.012f, 0.225f), new Vector2(-0.012f, 0.255f), new Vector2(0.02f, 0.255f), new Vector2(0.02f, 0.225f), new Vector2(-0.012f, 0.225f));
                s.Lathe(dark, 10, new Vector2(-0.05f, 0f), new Vector2(-0.05f, 0.05f), new Vector2(0.06f, 0.05f), new Vector2(0.06f, 0f));
                for (int i = 0; i < 3; i++) { s.Place = Matrix4x4.TRS(V(e * 0.57f, 0.34f, 0f), Quaternion.Euler(0f, i * 60f + 20f, 0f), Vector3.one); s.Box(Vector3.zero, V(0.46f, 0.008f, 0.03f), dark); }
                s.Place = Matrix4x4.identity;
            }
            return s.Make("Drone");
        }
    }
}
