using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>A low, wide wedge of a supercar, modelled from cross-sections. Origin on the ground, nose along +z.</summary>
    public static class CarMesh
    {
        public const float WheelRadius = 0.36f;
        public static readonly Vector3[] Wheels =
        {
            new Vector3(-0.88f, WheelRadius, 1.38f), new Vector3(0.88f, WheelRadius, 1.38f),
            new Vector3(-0.90f, WheelRadius, -1.38f), new Vector3(0.90f, WheelRadius, -1.38f),
        };

        struct Section
        {
            public float z, sillWidth, waistWidth, topWidth, bottom, waist, top;
            public Section(float z, float sill, float waistW, float topW, float bottom, float waist, float top)
            {
                this.z = z; sillWidth = sill; waistWidth = waistW; topWidth = topW;
                this.bottom = bottom; this.waist = waist; this.top = top;
            }
            public Vector3[] Ring() => new[]
            {
                new Vector3(-sillWidth, bottom, z), new Vector3(-waistWidth, waist, z), new Vector3(-topWidth, top, z),
                new Vector3(topWidth, top, z), new Vector3(waistWidth, waist, z), new Vector3(sillWidth, bottom, z),
            };
        }

        public static MeshData Body()
        {
            var mesh = new MeshData();
            Loft(mesh, Surface.Paint, true,
                new Section(2.28f, 0.62f, 0.70f, 0.50f, 0.20f, 0.33f, 0.40f),
                new Section(1.95f, 0.86f, 0.93f, 0.66f, 0.15f, 0.42f, 0.52f),
                new Section(1.38f, 0.80f, 1.00f, 0.74f, 0.15f, 0.56f, 0.68f),
                new Section(0.80f, 0.86f, 0.97f, 0.72f, 0.13f, 0.52f, 0.74f),
                new Section(-0.20f, 0.88f, 0.93f, 0.74f, 0.13f, 0.52f, 0.80f),
                new Section(-0.85f, 0.88f, 1.00f, 0.80f, 0.13f, 0.60f, 0.88f),
                new Section(-1.45f, 0.82f, 1.05f, 0.82f, 0.17f, 0.64f, 0.92f),
                new Section(-2.05f, 0.86f, 1.00f, 0.82f, 0.28f, 0.66f, 0.88f),
                new Section(-2.25f, 0.80f, 0.94f, 0.78f, 0.36f, 0.62f, 0.80f));
            Loft(mesh, Surface.Glass, false,
                new Section(1.05f, 0.62f, 0.60f, 0.56f, 0.68f, 0.70f, 0.715f),
                new Section(0.30f, 0.72f, 0.66f, 0.50f, 0.72f, 0.92f, 1.08f),
                new Section(-0.45f, 0.72f, 0.66f, 0.50f, 0.78f, 0.98f, 1.15f),
                new Section(-1.10f, 0.66f, 0.58f, 0.44f, 0.84f, 0.98f, 1.08f),
                new Section(-1.95f, 0.50f, 0.46f, 0.38f, 0.84f, 0.88f, 0.90f));

            void B(Surface m, float x, float y, float z, float hx, float hy, float hz) =>
                mesh.Box(m, new Vector3(x, y, z), new Vector3(hx, 0, 0), new Vector3(0, hy, 0), new Vector3(0, 0, hz));

            B(Surface.Trim, 0, 0.13f, 2.12f, 0.92f, 0.025f, 0.28f);            // splitter
            B(Surface.Trim, 0, 0.27f, -2.04f, 0.78f, 0.08f, 0.22f);            // diffuser
            B(Surface.Paint, 0, 1.19f, -2.12f, 1.00f, 0.025f, 0.20f);          // wing
            foreach (int side in new[] { -1, 1 })
            {
                B(Surface.Trim, side * 0.62f, 1.02f, -2.08f, 0.03f, 0.17f, 0.12f);
                B(Surface.Paint, side * 1.00f, 1.18f, -2.12f, 0.02f, 0.11f, 0.24f);
                B(Surface.Trim, side * 0.94f, 0.17f, 0f, 0.05f, 0.05f, 0.85f); // sills
                B(Surface.Glow, side * 0.985f, 0.24f, 0f, 0.015f, 0.018f, 0.80f);
                B(Surface.HeadLight, side * 0.60f, 0.455f, 2.10f, 0.17f, 0.025f, 0.10f);
                B(Surface.Paint, side * 0.98f, 0.86f, 0.62f, 0.10f, 0.05f, 0.07f); // mirrors
                B(Surface.Rim, side * 0.30f, 0.40f, -2.27f, 0.09f, 0.045f, 0.05f);  // exhausts
            }
            B(Surface.TailLight, 0, 0.70f, -2.245f, 0.82f, 0.028f, 0.03f);
            return mesh;
        }

        static void Loft(MeshData mesh, Surface m, bool floor, params Section[] sections)
        {
            for (int i = 0; i + 1 < sections.Length; i++)
            {
                Vector3[] a = sections[i].Ring(), b = sections[i + 1].Ring();
                Vector3 inside = Center(a, b);
                int count = floor ? 6 : 5;
                for (int k = 0; k < count; k++) mesh.QuadFacingOut(m, a[k], a[(k + 1) % 6], b[(k + 1) % 6], b[k], inside);
            }
            foreach (int end in new[] { 0, sections.Length - 1 })
            {
                Vector3[] r = sections[end].Ring();
                Vector3 inside = Center(r, sections[end == 0 ? 1 : end - 1].Ring());
                mesh.QuadFacingOut(m, r[0], r[1], r[4], r[5], inside);
                mesh.QuadFacingOut(m, r[1], r[2], r[3], r[4], inside);
            }
        }

        static Vector3 Center(Vector3[] a, Vector3[] b)
        {
            Vector3 c = Vector3.zero;
            foreach (var p in a) c += p;
            foreach (var p in b) c += p;
            return c / (a.Length + b.Length);
        }

        /// <summary>One wheel, centred on its axle (the x axis).</summary>
        public static MeshData Wheel()
        {
            var mesh = new MeshData();
            const int n = 20;
            const float w = 0.15f, rim = 0.25f;
            Vector3 P(float x, float r, int i)
            {
                float a = i * Mathf.PI * 2 / n;
                return new Vector3(x, Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            for (int i = 0; i < n; i++)
            {
                mesh.QuadFacingOut(Surface.Tyre, P(-w, WheelRadius, i), P(w, WheelRadius, i), P(w, WheelRadius, i + 1), P(-w, WheelRadius, i + 1), Vector3.zero);
                foreach (int side in new[] { -1, 1 })
                {
                    float x = w * side;
                    mesh.QuadFacingOut(Surface.Tyre, P(x, WheelRadius, i), P(x, rim, i), P(x, rim, i + 1), P(x, WheelRadius, i + 1), Vector3.zero);
                    if (i % 4 < 2) mesh.QuadFacingOut(Surface.Rim, P(x, rim, i), P(x, 0.05f, i), P(x, 0.05f, i + 1), P(x, rim, i + 1), Vector3.zero);
                    mesh.QuadFacingOut(Surface.Trim, P(x * 0.6f, rim, i), P(x * 0.6f, 0.02f, i), P(x * 0.6f, 0.02f, i + 1), P(x * 0.6f, rim, i + 1), Vector3.zero);
                }
            }
            return mesh;
        }

        /// <summary>Boost flame: a tapered cone behind the origin, one metre long.</summary>
        public static MeshData Flame()
        {
            var mesh = new MeshData();
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n;
                Vector3 A = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0), B = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0);
                Vector3 mid = new Vector3(0, 0, -0.25f), tip = new Vector3(0, 0, -1f);
                mesh.QuadFacingOut(Surface.Glow, A * 0.07f, B * 0.07f, mid + B * 0.11f, mid + A * 0.11f, mid);
                mesh.QuadFacingOut(Surface.Glow, mid + A * 0.11f, mid + B * 0.11f, tip + B * 0.004f, tip + A * 0.004f, mid);
            }
            return mesh;
        }
    }
}
