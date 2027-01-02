using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>Item boxes, mines, rockets, and the bubbles that go round things.</summary>
    public static class ItemMesh
    {
        static readonly Color32 White = new Color32(255, 255, 255, 255);
        static readonly Color Dark = new Color(0.15f, 0.15f, 0.17f), Metal = new Color(0.55f, 0.56f, 0.60f);

        /// <summary>A see-through crate with a question mark in it, centred on the origin.</summary>
        public static MeshData Box()
        {
            var mesh = new MeshData();
            const float r = 0.72f;
            void Face(Vector3 n, Vector3 x, Vector3 y)
            {
                int V(float a, float b) => mesh.Raw((n + x * (a * 2 - 1) + y * (b * 2 - 1)) * r, n, White, new Vector4(a, b, 0, 0));
                mesh.Quad(V(0, 0), V(0, 1), V(1, 1), V(1, 0));
            }
            Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
            Face(Z, X, Y); Face(-Z, X, Y); Face(X, Z, Y); Face(-X, Z, Y); Face(Y, X, Z); Face(-Y, X, Z);

            // The question mark, as a flat band seen from both sides.
            void Dab(Vector2 a, Vector2 b, float wide)
            {
                Vector2 way = (b - a).normalized * wide, side = new Vector2(-way.y, way.x);
                int V(Vector2 p) => mesh.Raw(new Vector3(p.x, p.y, 0), Z, White, new Vector4(0.5f, 0.5f, 1, 0));
                mesh.Quad(V(a - way * 0.5f - side), V(b + way * 0.5f - side), V(b + way * 0.5f + side), V(a - way * 0.5f + side));
            }
            Vector2 last = default;
            for (int i = 0; i <= 9; i++)
            {
                float a = Mathf.Lerp(Mathf.PI, -Mathf.PI * 0.42f, i / 9f);
                var p = new Vector2(Mathf.Cos(a) * 0.19f, 0.17f + Mathf.Sin(a) * 0.19f);
                if (i > 0) Dab(last, p, 0.052f);
                last = p;
            }
            Dab(last, new Vector2(0, -0.10f), 0.052f);
            Dab(new Vector2(0, -0.10f), new Vector2(0, -0.17f), 0.052f);
            Dab(new Vector2(0, -0.34f), new Vector2(0, -0.30f), 0.06f);
            return mesh;
        }

        /// <summary>Turns a profile (radius, height) round the y axis.</summary>
        static void Lathe(MeshData mesh, Vector2[] p, int sides)
        {
            for (int i = 0; i + 1 < p.Length; i++)
                for (int k = 0; k < sides; k++)
                {
                    float a = k * Mathf.PI * 2 / sides, b = (k + 1) * Mathf.PI * 2 / sides;
                    Vector3 P(Vector2 q, float t) => new Vector3(Mathf.Cos(t) * q.x, q.y, Mathf.Sin(t) * q.x);
                    Vector2 d = p[i + 1] - p[i];
                    var n = new Vector2(d.y, -d.x).normalized;
                    int V(Vector2 q, float t) => mesh.Vertex(P(q, t), new Vector3(Mathf.Cos(t) * n.x, n.y, Mathf.Sin(t) * n.x), 1, 0);
                    mesh.Quad(V(p[i], b), V(p[i + 1], b), V(p[i + 1], a), V(p[i], a));
                }
        }

        /// <summary>A spiked disc with a blinking eye.</summary>
        public static MeshData Mine()
        {
            var mesh = new MeshData();
            mesh.Use(Part.Plain, Dark, 0.35f, 0.6f);
            Lathe(mesh, new[] { new Vector2(0.62f, 0.02f), new Vector2(0.70f, 0.10f), new Vector2(0.60f, 0.22f), new Vector2(0.38f, 0.30f) }, 14);
            mesh.Use(Part.Plain, Metal, 0.3f, 0.9f);
            Lathe(mesh, new[] { new Vector2(0.38f, 0.30f), new Vector2(0.36f, 0.36f), new Vector2(0.26f, 0.37f) }, 14);
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2 / 7;
                var way = new Vector3(Mathf.Cos(a), 0.25f, Mathf.Sin(a));
                mesh.Bar(way * 0.55f + Vector3.up * 0.02f, way * 0.92f + Vector3.up * 0.04f, 0.075f, 6, 0.004f);
            }
            mesh.Use(Part.Blink, new Color(1f, 0.20f, 0.12f));
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6, b = (i + 1) * Mathf.PI / 6;
                Vector3 P(float t, float r, float y) => new Vector3(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r);
                int V(Vector3 p) => mesh.Vertex(p, Vector3.up, 16f, 11f);
                mesh.Quad(V(P(b, 0.26f, 0.37f)), V(P(b, 0.02f, 0.46f)), V(P(a, 0.02f, 0.46f)), V(P(a, 0.26f, 0.37f)));
                mesh.Quad(V(P(b, 0.715f, 0.09f)), V(P(b, 0.712f, 0.13f)), V(P(a, 0.712f, 0.13f)), V(P(a, 0.715f, 0.09f)));
            }
            return mesh;
        }

        /// <summary>A rocket pointing along +z.</summary>
        public static MeshData Rocket()
        {
            var mesh = new MeshData();
            var up = new MeshData();
            up.Use(Part.Plain, new Color(0.86f, 0.86f, 0.90f), 0.3f, 0.2f);
            Lathe(up, new[] { new Vector2(0.11f, -0.62f), new Vector2(0.14f, -0.45f), new Vector2(0.15f, 0.25f) }, 12);
            up.Use(Part.Plain, new Color(0.95f, 0.22f, 0.12f), 0.3f);
            Lathe(up, new[] { new Vector2(0.15f, 0.25f), new Vector2(0.13f, 0.48f), new Vector2(0.07f, 0.68f), new Vector2(0.002f, 0.76f) }, 12);
            up.Use(Part.Plain, Dark, 0.4f, 0.5f);
            Lathe(up, new[] { new Vector2(0.155f, -0.10f), new Vector2(0.155f, 0.02f) }, 12);
            foreach (int i in new[] { 0, 1, 2, 3 })
            {
                float a = i * Mathf.PI / 2 + Mathf.PI / 4;
                var way = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                up.Box(way * 0.25f + Vector3.up * -0.48f, way * 0.13f, Vector3.up * 0.13f + way * 0.0f, Vector3.Cross(Vector3.up, way) * 0.012f);
            }
            // Lay it down: y becomes z.
            for (int i = 0; i < up.Vertices.Count; i++)
            {
                Vector3 p = up.Vertices[i], n = up.Normals[i];
                mesh.Raw(new Vector3(p.x, -p.z, p.y), new Vector3(n.x, -n.z, n.y), up.Colors[i], up.First[i], up.Second[i], up.Third[i]);
            }
            foreach (int t in up.Triangles) mesh.Triangles.Add(t);
            return mesh;
        }

        /// <summary>A ball one metre across the middle, for shields and shockwaves.</summary>
        public static MeshData Ball()
        {
            var mesh = new MeshData();
            const int rows = 14, columns = 24;
            for (int i = 0; i <= rows; i++)
                for (int k = 0; k <= columns; k++)
                {
                    float a = Mathf.PI * i / rows, b = Mathf.PI * 2 * k / columns;
                    var p = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                    int v = mesh.Raw(p, p, White, new Vector4((float)k / columns, (float)i / rows, 0, 0));
                    if (i > 0 && k > 0) mesh.Quad(v - columns - 2, v - columns - 1, v, v - 1);
                }
            return mesh;
        }

        /// <summary>Light lying on the road, one metre from the middle to each side.</summary>
        public static MeshData Pool()
        {
            var mesh = new MeshData();
            int V(float x, float z) => mesh.Raw(new Vector3(x, 0, z), Vector3.up, White, new Vector4(x, z, 0, 0));
            mesh.Quad(V(-1, -1), V(-1, 1), V(1, 1), V(1, -1));
            return mesh;
        }

        /// <summary>Room for a portal one metre across the middle, and for the glow around it.</summary>
        public static MeshData Portal()
        {
            var mesh = new MeshData();
            const float r = 1.5f;
            int V(float x, float y) => mesh.Raw(new Vector3(x, y, 0), Vector3.back, White, new Vector4(x, y, 0, 0));
            mesh.Quad(V(-r, -r), V(-r, r), V(r, r), V(r, -r));
            return mesh;
        }

        /// <summary>A straight tube along z that ends just past the origin, with a lid on that end.</summary>
        public static MeshData Tunnel(float radius, float length)
        {
            var mesh = new MeshData();
            const int sides = 64, rows = 6;
            const float past = 12f;
            int V(int side, int row)
            {
                float a = side * Mathf.PI * 2 / sides;
                var way = new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0);
                return mesh.Raw(way * radius + Vector3.forward * (past - (length + past) * row / rows), -way, White, default);
            }
            int middle = mesh.Raw(Vector3.forward * past, Vector3.back, White, default);
            for (int k = 0; k < sides; k++)
            {
                for (int i = 0; i < rows; i++) mesh.Quad(V(k, i), V(k, i + 1), V(k + 1, i + 1), V(k + 1, i));
                mesh.Triangle(middle, V(k, 0), V(k + 1, 0));
            }
            return mesh;
        }

        public static MeshData Glare(float size, Color color)
        {
            var mesh = new MeshData();
            mesh.Flare(Vector3.zero, size, color, 0.6f);
            return mesh;
        }
    }
}
