using System.Collections.Generic;
using UnityEngine;

namespace HalfPipe
{
    /// <summary>A light cycle and whoever lies on it, from rings and beams: that of Mockups/HalfLight/bike.js, corner for corner. There the front is -z, and so it is in here until the end.</summary>
    public sealed class HalfBike
    {
        /// <summary>How finely the round parts are cut.</summary>
        const int Fine = 5;
        enum Part { Paint, Dark, Glow }

        readonly List<Vector3> at = new List<Vector3>();
        readonly List<Part> parts = new List<Part>();

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Part part)
        {
            at.Add(a); at.Add(b); at.Add(c); at.Add(a); at.Add(c); at.Add(d);
            for (int i = 0; i < 6; i++) parts.Add(part);
        }

        /// <summary>A skin over a row of rings, closed at both ends.</summary>
        void Loft(Vector3[][] rings, Part part)
        {
            int k = rings[0].Length;
            for (int i = 0; i + 1 < rings.Length; i++) for (int j = 0; j < k; j++) Quad(rings[i][j], rings[i][(j + 1) % k], rings[i + 1][(j + 1) % k], rings[i + 1][j], part);
            for (int e = 0; e < 2; e++)
            {
                var r = rings[e == 0 ? 0 : rings.Length - 1];
                for (int j = 1; j + 1 < k; j += 2) { var last = r[Mathf.Min(j + 2, k - 1)]; if (e == 0) Quad(last, r[j + 1], r[j], r[0], part); else Quad(r[0], r[j], r[j + 1], last, part); }
            }
        }

        void Beam(Vector3 a, Vector3 b, float w1, float h1, float w2, float h2, Part part)
        {
            Vector3 d = (b - a).normalized, side = Mathf.Abs(d.x) > 0.9f ? V(0, 0, 1) : V(1, 0, 0), up = Vector3.Cross(side, d).normalized, right = Vector3.Cross(d, up);
            Vector3[] Ring(Vector3 p, float w, float h) => new[] { p - right * (w / 2f) - up * (h / 2f), p + right * (w / 2f) - up * (h / 2f), p + right * (w / 2f) + up * (h / 2f), p - right * (w / 2f) + up * (h / 2f) };
            Loft(new[] { Ring(a, w1, h1), Ring(b, w2, h2) }, part);
        }

        /// <summary>A ring with eight sides round the spine.</summary>
        static Vector3[] Oct(float z, float y, float w, float h)
        {
            float a = w / 2f, b = h / 2f;
            const float c = 0.4f;
            return new[] { V(-a * c, y - b, z), V(a * c, y - b, z), V(a, y - b * c, z), V(a, y + b * c, z), V(a * c, y + b, z), V(-a * c, y + b, z), V(-a, y + b * c, z), V(-a, y - b * c, z) };
        }

        HalfBike()
        {
            // Two wheels without spokes or hubs, each with a ring of light
            foreach (var (z, r, w) in new[] { (-1.72f, 0.66f, 0.3f), (1.5f, 0.74f, 0.46f) })
            {
                const int n = 12 * Fine;
                float q = r * 0.68f, h = w / 2f;
                Vector3 At(int i, float far, float x) { float a = (float)i / n * 6.2832f; return V(x, r + Mathf.Cos(a) * far, z + Mathf.Sin(a) * far); }
                for (int i = 0; i < n; i++)
                {
                    Quad(At(i, r, h), At(i + 1, r, h), At(i + 1, r, -h), At(i, r, -h), Part.Dark);
                    Quad(At(i, q, -h), At(i + 1, q, -h), At(i + 1, q, h), At(i, q, h), Part.Glow);
                    for (int e = -1; e <= 1; e += 2)
                    {
                        float x = e * h;
                        Quad(At(i, r, x), At(i + 1, r, x), At(i + 1, r * 0.84f, x), At(i, r * 0.84f, x), Part.Dark);
                        Quad(At(i, r * 0.84f, x * 1.04f), At(i + 1, r * 0.84f, x * 1.04f), At(i + 1, q, x), At(i, q, x), Part.Glow);
                    }
                }
            }
            // Long and low, a blade over the front wheel and a tail over the back one
            Loft(new[] { Oct(-2.5f, 0.98f, 0.1f, 0.1f), Oct(-1.9f, 1.34f, 0.34f, 0.2f), Oct(-1.05f, 1.22f, 0.5f, 0.5f), Oct(-0.3f, 0.82f, 0.56f, 0.74f), Oct(0.45f, 0.8f, 0.56f, 0.66f), Oct(1.1f, 1.3f, 0.52f, 0.4f), Oct(1.9f, 1.56f, 0.4f, 0.2f), Oct(2.5f, 1.62f, 0.16f, 0.08f) }, Part.Paint);
            Beam(V(0, 0.42f, -0.95f), V(0, 0.42f, 0.72f), 0.5f, 0.3f, 0.5f, 0.34f, Part.Dark);
            var line = new[] { V(0.2f, 1.36f, -1.95f), V(0.29f, 1.2f, -1.02f), V(0.31f, 0.9f, -0.3f), V(0.31f, 0.88f, 0.48f), V(0.29f, 1.33f, 1.12f), V(0.22f, 1.58f, 1.95f) };
            for (int x = -1; x <= 1; x += 2)
            {
                Beam(V(x * 0.24f, 1.2f, -1.35f), V(x * 0.22f, 0.66f, -1.72f), 0.1f, 0.22f, 0.1f, 0.14f, Part.Paint);
                Beam(V(x * 0.3f, 0.84f, 0.55f), V(x * 0.3f, 0.74f, 1.5f), 0.12f, 0.3f, 0.12f, 0.18f, Part.Paint);
                for (int i = 0; i < 5; i++) { Vector3 a = line[i], b = line[i + 1]; Quad(V(x * a.x, a.y - 0.08f, a.z), V(x * b.x, b.y - 0.08f, b.z), V(x * b.x * 0.97f, b.y + 0.09f, b.z), V(x * a.x * 0.97f, a.y + 0.09f, a.z), Part.Glow); }
                Beam(V(x * 0.26f, 1.42f, 1.1f), V(x * 0.5f, 1.62f, 2.5f), 0.2f, 0.34f, 0.1f, 0.16f, Part.Paint);
                Quad(V(x * 0.56f, 1.5f, 1.7f), V(x * 0.57f, 1.56f, 2.54f), V(x * 0.55f, 1.74f, 2.54f), V(x * 0.5f, 1.64f, 1.7f), Part.Glow);
            }
            Quad(V(-0.42f, 1.44f, 2.52f), V(0.42f, 1.44f, 2.52f), V(0.3f, 1.76f, 2.56f), V(-0.3f, 1.76f, 2.56f), Part.Glow);
            Quad(V(-0.23f, 0.2f, 2.1f), V(0.23f, 0.2f, 2.1f), V(0.23f, 1.3f, 2.2f), V(-0.23f, 1.3f, 2.2f), Part.Glow);
            // The rider lies along it
            Loft(new[] { Oct(0.95f, 1.5f, 0.5f, 0.34f), Oct(0.4f, 1.72f, 0.54f, 0.42f), Oct(-0.25f, 1.9f, 0.62f, 0.4f), Oct(-0.55f, 1.92f, 0.5f, 0.3f) }, Part.Dark);
            Quad(V(-0.07f, 1.98f, 0.55f), V(0.07f, 1.98f, 0.55f), V(0.07f, 2.12f, -0.24f), V(-0.07f, 2.12f, -0.24f), Part.Glow);
            for (int x = -1; x <= 1; x += 2)
            {
                Beam(V(x * 0.3f, 1.88f, -0.38f), V(x * 0.42f, 1.56f, -0.8f), 0.19f, 0.19f, 0.15f, 0.15f, Part.Dark);
                Beam(V(x * 0.42f, 1.56f, -0.8f), V(x * 0.3f, 1.36f, -1.25f), 0.15f, 0.15f, 0.11f, 0.11f, Part.Dark);
                Beam(V(x * 0.22f, 1.5f, 0.85f), V(x * 0.4f, 1.12f, 0.12f), 0.25f, 0.25f, 0.19f, 0.19f, Part.Dark);
                Beam(V(x * 0.4f, 1.12f, 0.12f), V(x * 0.36f, 0.62f, 0.86f), 0.19f, 0.19f, 0.13f, 0.15f, Part.Dark);
                Quad(V(x * 0.5f, 1.06f, 0.1f), V(x * 0.44f, 0.62f, 0.78f), V(x * 0.44f, 0.7f, 0.84f), V(x * 0.5f, 1.18f, 0.16f), Part.Glow);
            }
            const int round = 6 * Fine, high = 4 * Fine;
            Vector3 Ball(int i, int j) { float a = (float)i / round * 6.2832f, b = (float)j / high * Mathf.PI; return V(Mathf.Cos(a) * Mathf.Sin(b) * 0.24f, 2.14f + Mathf.Cos(b) * 0.25f, -0.76f + Mathf.Sin(a) * Mathf.Sin(b) * 0.32f); }
            for (int i = 0; i < round; i++) for (int j = 0; j < high; j++) Quad(Ball(i + 1, j), Ball(i, j), Ball(i, j + 1), Ball(i + 1, j + 1), Part.Dark);
            Quad(V(-0.03f, 2.39f, -0.98f), V(0.03f, 2.39f, -0.98f), V(0.03f, 2.2f, -0.42f), V(-0.03f, 2.2f, -0.42f), Part.Glow);
        }

        static Mesh mesh;
        /// <summary>The front is z, up is y, the ground is y 0. As large as in the pictures.</summary>
        public static Mesh Mesh
        {
            get
            {
                if (mesh != null) return mesh;
                var b = new HalfBike();
                int n = b.at.Count;
                var p = new Vector3[n]; var face = new Vector3[n];
                var same = new Dictionary<(int, int, int), List<int>>();
                for (int i = 0; i < n; i++) p[i] = new Vector3(b.at[i].x * 1.5f, b.at[i].y * 1.3f, b.at[i].z * -1.25f);
                for (int i = 0; i < n; i += 3)
                {
                    var f = Vector3.Cross(p[i + 1] - p[i], p[i + 2] - p[i]);
                    f = f.magnitude < 1e-6f ? Vector3.up : f / f.magnitude;
                    for (int q = i; q < i + 3; q++)
                    {
                        face[q] = f;
                        var key = (Mathf.RoundToInt(b.at[q].x * 1000f), Mathf.RoundToInt(b.at[q].y * 1000f), Mathf.RoundToInt(b.at[q].z * 1000f));
                        if (!same.TryGetValue(key, out var list)) same[key] = list = new List<int>();
                        list.Add(q);
                    }
                }
                // Round where it bends a little, sharp where it bends a lot
                var way = new Vector3[n];
                foreach (var list in same.Values) foreach (int a in list) { var sum = Vector3.zero; foreach (int q in list) if (Vector3.Dot(face[q], face[a]) > 0.7f) sum += face[q]; way[a] = sum.normalized; }
                var heap = new HalfHeap();
                var kind = new Vector4(0f, 0f, 0f, (float)Kind.Bike);
                for (int i = 0; i < n; i++) { var c = b.parts[i] == Part.Paint ? HalfLook.Paint : HalfLook.Dark; if (b.parts[i] == Part.Glow) c.a = 255; heap.Corner(p[i], way[i], kind, c); }
                for (int i = 0; i < n; i += 3) heap.Three(i, i + 1, i + 2);
                return mesh = heap.Into(null);
            }
        }
    }
}
