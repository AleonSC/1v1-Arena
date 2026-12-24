using System.Collections.Generic;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>
    /// Three kinds of supercar, each drawn as a handful of profiles along its length. Origin on the ground, nose along +z.
    /// The body is a smooth skin through the cross-sections those give, with the wheel arches cut out of it.
    /// </summary>
    public static class CarMesh
    {
        public const float WheelRadius = 0.36f;
        public const int Kinds = 3;
        const float ArchRadius = 0.405f, WheelZ = 1.38f;
        public static readonly Vector3[] Wheels =
        {
            new Vector3(-0.87f, WheelRadius, WheelZ), new Vector3(0.87f, WheelRadius, WheelZ),
            new Vector3(-0.89f, WheelRadius, -WheelZ), new Vector3(0.89f, WheelRadius, -WheelZ),
        };
        static readonly Color Black = new Color(0.10f, 0.10f, 0.11f), Carbon = new Color(0.17f, 0.17f, 0.185f), Void = new Color(0.03f, 0.03f, 0.035f);

        /// <summary>Numbers down the length of the car: a row for each, starting with where along z.</summary>
        sealed class Shape
        {
            // Body: widest line (half width, height), sill (half width, height), top of the wings (half width, height), height in the middle.
            public float[] z, wide, waist, sill, floor, crown, crownY, middle;
            // Cabin: bottom of the glass (half width, height), roof (half width, height).
            public float[] cz, baseWide, baseY, roofWide, roofY;
            public float screenEnd, rearGlass, sideFrom, sideTo; // where the windscreen ends, the rear window starts, and the side windows run
            public float wingY, wingZ;
        }

        static readonly Shape[] Shapes =
        {
            new Shape // low wedge, engine in the middle
            {
                z =      new[] { -2.30f, -2.18f, -1.90f, -1.38f, -0.75f, 0.00f, 0.75f, 1.38f, 1.95f, 2.20f, 2.32f },
                wide =   new[] { 0.86f, 0.97f, 1.03f, 1.05f, 0.98f, 0.92f, 0.95f, 1.00f, 0.93f, 0.80f, 0.60f },
                waist =  new[] { 0.62f, 0.62f, 0.62f, 0.60f, 0.56f, 0.51f, 0.49f, 0.48f, 0.42f, 0.36f, 0.33f },
                sill =   new[] { 0.74f, 0.84f, 0.90f, 0.93f, 0.89f, 0.87f, 0.88f, 0.90f, 0.84f, 0.72f, 0.54f },
                floor =  new[] { 0.40f, 0.34f, 0.24f, 0.15f, 0.12f, 0.12f, 0.12f, 0.13f, 0.15f, 0.18f, 0.23f },
                crown =  new[] { 0.72f, 0.80f, 0.86f, 0.87f, 0.80f, 0.72f, 0.76f, 0.80f, 0.68f, 0.55f, 0.42f },
                crownY = new[] { 0.80f, 0.86f, 0.90f, 0.91f, 0.82f, 0.74f, 0.77f, 0.825f, 0.66f, 0.50f, 0.39f },
                middle = new[] { 0.78f, 0.83f, 0.86f, 0.86f, 0.83f, 0.76f, 0.67f, 0.58f, 0.49f, 0.43f, 0.375f },
                cz =       new[] { -1.72f, -1.35f, -0.90f, -0.45f, 0.00f, 0.35f, 0.75f, 1.08f },
                baseWide = new[] { 0.52f, 0.62f, 0.72f, 0.75f, 0.74f, 0.72f, 0.66f, 0.56f },
                baseY =    new[] { 0.84f, 0.84f, 0.80f, 0.76f, 0.71f, 0.68f, 0.655f, 0.61f },
                roofWide = new[] { 0.36f, 0.43f, 0.48f, 0.50f, 0.505f, 0.51f, 0.52f, 0.50f },
                roofY =    new[] { 0.875f, 0.97f, 1.07f, 1.12f, 1.10f, 1.00f, 0.82f, 0.645f },
                screenEnd = 0.16f, rearGlass = -0.62f, sideFrom = -0.92f, sideTo = 0.62f, wingY = 1.20f, wingZ = -2.10f,
            },
            new Shape // long bonnet, cabin far back
            {
                z =      new[] { -2.30f, -2.18f, -1.90f, -1.38f, -0.75f, 0.00f, 0.75f, 1.38f, 1.95f, 2.20f, 2.32f },
                wide =   new[] { 0.80f, 0.94f, 1.01f, 1.05f, 0.97f, 0.91f, 0.93f, 1.00f, 0.95f, 0.85f, 0.66f },
                waist =  new[] { 0.60f, 0.62f, 0.63f, 0.63f, 0.60f, 0.58f, 0.57f, 0.56f, 0.52f, 0.46f, 0.42f },
                sill =   new[] { 0.72f, 0.82f, 0.88f, 0.93f, 0.89f, 0.87f, 0.87f, 0.90f, 0.86f, 0.78f, 0.60f },
                floor =  new[] { 0.36f, 0.30f, 0.21f, 0.15f, 0.13f, 0.13f, 0.13f, 0.14f, 0.15f, 0.18f, 0.25f },
                crown =  new[] { 0.62f, 0.72f, 0.80f, 0.83f, 0.76f, 0.70f, 0.72f, 0.77f, 0.72f, 0.62f, 0.48f },
                crownY = new[] { 0.78f, 0.85f, 0.90f, 0.92f, 0.84f, 0.80f, 0.82f, 0.845f, 0.75f, 0.62f, 0.50f },
                middle = new[] { 0.79f, 0.86f, 0.90f, 0.92f, 0.88f, 0.84f, 0.80f, 0.76f, 0.69f, 0.60f, 0.49f },
                cz =       new[] { -2.02f, -1.65f, -1.20f, -0.80f, -0.35f, 0.00f, 0.35f, 0.62f },
                baseWide = new[] { 0.48f, 0.60f, 0.70f, 0.74f, 0.74f, 0.72f, 0.67f, 0.58f },
                baseY =    new[] { 0.88f, 0.90f, 0.89f, 0.86f, 0.83f, 0.81f, 0.795f, 0.77f },
                roofWide = new[] { 0.38f, 0.46f, 0.51f, 0.54f, 0.54f, 0.53f, 0.53f, 0.50f },
                roofY =    new[] { 0.915f, 1.03f, 1.16f, 1.23f, 1.22f, 1.12f, 0.95f, 0.80f },
                screenEnd = -0.18f, rearGlass = -0.98f, sideFrom = -1.22f, sideTo = 0.26f, wingY = 0f, wingZ = 0f,
            },
            new Shape // endurance racer: big wings, a narrow bubble and a fin
            {
                z =      new[] { -2.30f, -2.18f, -1.90f, -1.38f, -0.75f, 0.00f, 0.75f, 1.38f, 1.95f, 2.20f, 2.32f },
                wide =   new[] { 0.94f, 1.00f, 1.04f, 1.05f, 1.00f, 0.95f, 0.97f, 1.03f, 0.99f, 0.90f, 0.72f },
                waist =  new[] { 0.56f, 0.56f, 0.56f, 0.56f, 0.48f, 0.42f, 0.44f, 0.52f, 0.42f, 0.33f, 0.28f },
                sill =   new[] { 0.84f, 0.90f, 0.93f, 0.94f, 0.92f, 0.90f, 0.91f, 0.94f, 0.92f, 0.84f, 0.66f },
                floor =  new[] { 0.40f, 0.34f, 0.24f, 0.14f, 0.10f, 0.10f, 0.10f, 0.12f, 0.12f, 0.13f, 0.18f },
                crown =  new[] { 0.78f, 0.82f, 0.85f, 0.85f, 0.74f, 0.66f, 0.72f, 0.80f, 0.72f, 0.62f, 0.50f },
                crownY = new[] { 0.80f, 0.86f, 0.92f, 0.94f, 0.76f, 0.62f, 0.70f, 0.865f, 0.70f, 0.46f, 0.33f },
                middle = new[] { 0.70f, 0.72f, 0.74f, 0.76f, 0.74f, 0.66f, 0.56f, 0.48f, 0.40f, 0.35f, 0.31f },
                cz =       new[] { -1.95f, -1.45f, -0.95f, -0.50f, -0.05f, 0.35f, 0.75f, 1.12f },
                baseWide = new[] { 0.22f, 0.36f, 0.50f, 0.58f, 0.60f, 0.58f, 0.52f, 0.40f },
                baseY =    new[] { 0.73f, 0.745f, 0.74f, 0.70f, 0.65f, 0.60f, 0.545f, 0.50f },
                roofWide = new[] { 0.12f, 0.22f, 0.32f, 0.38f, 0.40f, 0.40f, 0.38f, 0.33f },
                roofY =    new[] { 0.80f, 0.93f, 1.05f, 1.12f, 1.10f, 0.98f, 0.76f, 0.54f },
                screenEnd = 0.10f, rearGlass = -2.5f, sideFrom = -0.70f, sideTo = 0.62f, wingY = 1.24f, wingZ = -2.06f,
            },
        };

        /// <summary>The value of a profile at z, along a smooth curve through its points.</summary>
        static float At(float[] zs, float[] v, float z)
        {
            int n = zs.Length;
            if (z <= zs[0]) return v[0];
            if (z >= zs[n - 1]) return v[n - 1];
            int i = 0;
            while (z > zs[i + 1]) i++;
            float h = zs[i + 1] - zs[i], t = (z - zs[i]) / h;
            float Slope(int k) => k == 0 ? (v[1] - v[0]) / (zs[1] - zs[0]) : k == n - 1 ? (v[n - 1] - v[n - 2]) / (zs[n - 1] - zs[n - 2]) : (v[k + 1] - v[k - 1]) / (zs[k + 1] - zs[k - 1]);
            float a = Slope(i) * h, b = Slope(i + 1) * h, t2 = t * t, t3 = t2 * t;
            return (2 * t3 - 3 * t2 + 1) * v[i] + (t3 - 2 * t2 + t) * a + (3 * t2 - 2 * t3) * v[i + 1] + (t3 - t2) * b;
        }

        const int Around = 17; // points from the sill to the middle of the car

        /// <summary>One side of a cross-section, from the sill up over the wing to the middle, evenly spread. Cut off at the wheel arch.</summary>
        static Vector3[] Section(Shape s, float z, bool whole = false)
        {
            float V(float[] v) => At(s.z, v, z);
            float floor = V(s.floor), waist = V(s.waist), wide = V(s.wide), sill = V(s.sill), crown = V(s.crown), crownY = V(s.crownY), middle = V(s.middle);
            var key = new[]
            {
                new Vector2(sill, floor), new Vector2(Mathf.Lerp(sill, wide, 0.55f), Mathf.Lerp(floor, waist, 0.45f)), new Vector2(wide, waist),
                new Vector2(Mathf.Lerp(crown, wide, 0.80f), Mathf.Lerp(waist, crownY, 0.66f)), new Vector2(crown, crownY),
                new Vector2(crown * 0.62f, Mathf.Lerp(crownY, middle, 0.72f)), new Vector2(crown * 0.30f, Mathf.Lerp(crownY, middle, 0.96f)), new Vector2(0, middle),
            };
            var fine = new List<Vector2>();
            const int per = 6;
            for (int i = 0; i + 1 < key.Length; i++)
                for (int k = 0; k < per; k++)
                {
                    Vector2 a = key[Mathf.Max(i - 1, 0)], b = key[i], c = key[i + 1], d = i + 2 < key.Length ? key[i + 2] : new Vector2(-key[i].x, key[i].y);
                    float t = (float)k / per, t2 = t * t, t3 = t2 * t;
                    fine.Add((b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * t2 + (b * 3 - a - c * 3 + d) * t3) * 0.5f);
                }
            fine.Add(key[key.Length - 1]);

            float arch = whole ? 0 : Arch(z);
            int from = 0;
            while (from < fine.Count - 2 && fine[from + 1].y < arch) from++;
            if (fine[from].y < arch)
            {
                float t = Mathf.InverseLerp(fine[from].y, fine[from + 1].y, arch);
                fine[from] = Vector2.Lerp(fine[from], fine[from + 1], t);
            }
            float total = 0;
            for (int i = from; i + 1 < fine.Count; i++) total += (fine[i + 1] - fine[i]).magnitude;
            var ring = new Vector3[Around];
            float walked = 0;
            for (int i = 0, seg = from; i < Around; i++)
            {
                float target = total * i / (Around - 1), len = (fine[seg + 1] - fine[seg]).magnitude;
                while (walked + len < target && seg < fine.Count - 2) { walked += len; seg++; len = (fine[seg + 1] - fine[seg]).magnitude; }
                Vector2 p = Vector2.Lerp(fine[seg], fine[seg + 1], Mathf.Clamp01((target - walked) / Mathf.Max(len, 1e-5f)));
                ring[i] = new Vector3(i == Around - 1 ? 0 : p.x, p.y, z);
            }
            return ring;
        }

        /// <summary>Height of the wheel arch at z, or nothing where there isn't one.</summary>
        static float Arch(float z)
        {
            float d = Mathf.Abs(Mathf.Abs(z) - WheelZ);
            return d < ArchRadius ? WheelRadius - 0.01f + Mathf.Sqrt(ArchRadius * ArchRadius - d * d) : 0;
        }

        public static MeshData Body(int kind)
        {
            Shape s = Shapes[kind];
            var mesh = new MeshData();
            // Slices: closer together at the ends and round the arches.
            var cuts = new List<float>();
            for (float z = -2.30f; z < 2.32f; z += 0.115f) if (Mathf.Abs(Mathf.Abs(z) - WheelZ) > ArchRadius + 0.03f) cuts.Add(z);
            foreach (int end in new[] { -1, 1 })
                for (int i = 0; i <= 12; i++) cuts.Add(end * WheelZ - Mathf.Cos(Mathf.PI * i / 12) * (ArchRadius - 0.0004f));
            foreach (float z in new[] { 2.24f, 2.28f, 2.32f, -2.26f }) cuts.Add(z);
            cuts.Sort();
            int n = cuts.Count;
            var skin = new Vector3[n, Around * 2 - 1];
            for (int i = 0; i < n; i++)
            {
                Vector3[] ring = Section(s, cuts[i]);
                for (int k = 0; k < Around; k++)
                {
                    skin[i, k] = new Vector3(-ring[k].x, ring[k].y, ring[k].z);
                    skin[i, Around * 2 - 2 - k] = ring[k];
                }
            }
            mesh.Use(Part.Paint);
            Skin(mesh, skin, null);
            Ends(mesh, skin, n);
            Underneath(mesh, s, cuts);
            Cabin(mesh, s);
            Details(mesh, s, kind);
            return mesh;
        }

        /// <summary>
        /// A sheet through a grid of points (rows along z, columns from left to right over the top). Neighbouring faces share
        /// their shading unless the edge between them is sharp. `part` picks what each cell is made of.
        /// </summary>
        static void Skin(MeshData mesh, Vector3[,] p, System.Action<int, int> part)
        {
            int rows = p.GetLength(0), columns = p.GetLength(1);
            var face = new Vector3[rows - 1, columns - 1];
            for (int i = 0; i < rows - 1; i++)
                for (int k = 0; k < columns - 1; k++)
                    face[i, k] = Vector3.Cross(p[i + 1, k + 1] - p[i, k], p[i, k + 1] - p[i + 1, k]);
            Vector3 Normal(int i, int k, int ci, int ck)
            {
                Vector3 own = face[ci, ck].normalized, sum = Vector3.zero;
                for (int a = i - 1; a <= i; a++)
                    for (int b = k - 1; b <= k; b++)
                        if (a >= 0 && b >= 0 && a < rows - 1 && b < columns - 1 && Vector3.Dot(face[a, b].normalized, own) > 0.80f) sum += face[a, b];
                return sum.sqrMagnitude > 0 ? sum.normalized : own;
            }
            for (int i = 0; i < rows - 1; i++)
                for (int k = 0; k < columns - 1; k++)
                {
                    if (face[i, k].sqrMagnitude < 1e-10f) continue;
                    part?.Invoke(i, k);
                    int a = mesh.Vertex(p[i, k], Normal(i, k, i, k)), b = mesh.Vertex(p[i + 1, k], Normal(i + 1, k, i, k));
                    int c = mesh.Vertex(p[i + 1, k + 1], Normal(i + 1, k + 1, i, k)), d = mesh.Vertex(p[i, k + 1], Normal(i, k + 1, i, k));
                    mesh.Quad(a, b, c, d);
                }
        }

        static void Ends(MeshData mesh, Vector3[,] skin, int n)
        {
            int m = Around * 2 - 1;
            foreach (int row in new[] { 0, n - 1 })
            {
                Vector3 way = row == 0 ? Vector3.back : Vector3.forward;
                mesh.Use(Part.Plain, Black, 0.35f);
                for (int k = 0; k < Around - 1; k++)
                {
                    Vector3 a = skin[row, k], b = skin[row, k + 1], c = skin[row, m - 2 - k], d = skin[row, m - 1 - k];
                    mesh.QuadFacingOut(a, b, c, d, (a + c) * 0.5f - way);
                }
            }
        }

        // The floor, and dark linings inside the wheel arches.
        static void Underneath(MeshData mesh, Shape s, List<float> cuts)
        {
            mesh.Use(Part.Plain, Void, 0.8f, 0, 0.1f);
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                float a = cuts[i], b = cuts[i + 1];
                bool arch = Mathf.Abs(Mathf.Abs((a + b) * 0.5f) - WheelZ) < ArchRadius;
                float wa = arch ? 0.62f : At(s.z, s.sill, a), wb = arch ? 0.62f : At(s.z, s.sill, b), ya = At(s.z, s.floor, a), yb = At(s.z, s.floor, b);
                mesh.Quad(new Vector3(wa, ya, a), new Vector3(wb, yb, b), new Vector3(-wb, yb, b), new Vector3(-wa, ya, a));
                if (!arch) continue;
                float ta = Mathf.Max(Arch(a), ya), tb = Mathf.Max(Arch(b), yb);
                foreach (int side in new[] { -1, 1 })
                {
                    float xa = Section(s, a)[0].x * side, xb = Section(s, b)[0].x * side, inner = 0.60f * side;
                    var hub = new Vector3(0.8f * side, WheelRadius, WheelZ * Mathf.Sign(a + b));
                    Vector3 oa = new Vector3(xa, ta, a), ob = new Vector3(xb, tb, b), ia = new Vector3(inner, ta, a), ib = new Vector3(inner, tb, b);
                    // Facing the wheel, and the wall behind it.
                    Flip(mesh, oa, ob, ib, ia, hub);
                    Flip(mesh, ia, ib, new Vector3(inner, yb, b), new Vector3(inner, ya, a), hub);
                }
            }
        }

        /// <summary>A quad turned to face `towards`.</summary>
        static void Flip(MeshData mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 towards) =>
            mesh.QuadFacingOut(a, b, c, d, (a + b + c + d) * 0.5f - towards);

        static void Cabin(MeshData mesh, Shape s)
        {
            const int rows = 27;
            float back = s.cz[0], front = s.cz[s.cz.Length - 1];
            // Across: base, bottom and top of the side glass, edge of the roof, then the roof itself to the middle.
            const int half = 9;
            var p = new Vector3[rows, half * 2 - 1];
            var zs = new float[rows];
            for (int i = 0; i < rows; i++)
            {
                float z = zs[i] = Mathf.Lerp(back, front, (float)i / (rows - 1));
                float bw = At(s.cz, s.baseWide, z), by = At(s.cz, s.baseY, z), rw = At(s.cz, s.roofWide, z), ry = Mathf.Max(At(s.cz, s.roofY, z), by + 0.01f);
                float h = ry - by;
                Vector2 Point(int k) =>
                    k == 0 ? new Vector2(bw + 0.03f, by - 0.10f) : k == 1 ? new Vector2(bw, by + h * 0.10f) : k == 2 ? new Vector2(Mathf.Lerp(bw, rw, 0.50f) + 0.022f, by + h * 0.52f)
                    : k == 3 ? new Vector2(Mathf.Lerp(bw, rw, 0.86f) + 0.012f, by + h * 0.80f) : k == 4 ? new Vector2(rw * 0.965f, by + h * 0.90f)
                    : new Vector2(rw * new[] { 0.86f, 0.62f, 0.32f, 0f }[k - 5], by + h * new[] { 0.952f, 0.982f, 0.996f, 1f }[k - 5]);
                for (int k = 0; k < half; k++)
                {
                    Vector2 q = Point(k);
                    p[i, k] = new Vector3(-q.x, q.y, z);
                    p[i, half * 2 - 2 - k] = new Vector3(q.x, q.y, z);
                }
            }
            Skin(mesh, p, (i, k) =>
            {
                int side = Mathf.Min(k, half * 2 - 3 - k); // 0 at the bottom, half - 2 in the middle of the roof
                float z = (zs[i] + zs[i + 1]) * 0.5f;
                bool glass = side >= 4 ? z > s.screenEnd || z < s.rearGlass : side >= 1 && side < 3 && z > s.sideFrom && z < s.sideTo;
                bool dark = !glass && (side == 3 || side == 0) || side >= 4 && z < s.rearGlass && i % 3 == 0; // pillars, seals, louvres
                if (glass && !dark) mesh.Use(Part.Glass);
                else if (dark) mesh.Use(Part.Plain, Black, 0.3f);
                else mesh.Use(Part.Paint);
            });
        }

        /// <summary>A patch lying on the body: from z0 to z1, and between two places up the side (0 the sill, 1 the middle).</summary>
        static void Patch(MeshData mesh, Shape s, float z0, float z1, float t0, float t1, float lean = 0, float lift = 0.012f)
        {
            const int along = 10, up = 4;
            foreach (int side in new[] { -1, 1 })
            {
                var p = new Vector3[along + 1, up + 1];
                for (int i = 0; i <= along; i++)
                    for (int k = 0; k <= up; k++)
                    {
                        float t = Mathf.Lerp(t0, t1, (float)k / up), z = Mathf.Lerp(z0, z1, (float)i / along) + lean * k / up;
                        Vector3 q = On(s, z, t), dz = On(s, z + 0.02f, t) - On(s, z - 0.02f, t), dt = On(s, z, t + 0.02f) - On(s, z, t - 0.02f);
                        Vector3 n = Vector3.Cross(dt, dz).normalized;
                        q += n * lift;
                        p[i, k] = new Vector3(q.x * side, q.y, q.z);
                    }
                for (int i = 0; i < along; i++)
                    for (int k = 0; k < up; k++)
                    {
                        Vector3 a = p[i, k], b = p[i, k + 1], c = p[i + 1, k + 1], d = p[i + 1, k];
                        Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                        bool flip = side < 0;
                        if (flip) n = -n;
                        int va = mesh.Vertex(a, n, (float)i / along, (float)k / up), vb = mesh.Vertex(b, n, (float)i / along, (k + 1f) / up);
                        int vc = mesh.Vertex(c, n, (i + 1f) / along, (k + 1f) / up), vd = mesh.Vertex(d, n, (i + 1f) / along, (float)k / up);
                        if (flip) mesh.Quad(vd, vc, vb, va);
                        else mesh.Quad(va, vb, vc, vd);
                    }
            }
        }

        static Vector3 On(Shape s, float z, float t)
        {
            Vector3[] ring = Section(s, z, true);
            float at = Mathf.Clamp01(t) * (Around - 1);
            int i = Mathf.Min((int)at, Around - 2);
            return Vector3.LerpUnclamped(ring[i], ring[i + 1], at - i);
        }

        static void Details(MeshData mesh, Shape s, int kind)
        {
            void B(float x, float y, float z, float hx, float hy, float hz) => mesh.Box(new Vector3(x, y, z), new Vector3(hx, 0, 0), new Vector3(0, hy, 0), new Vector3(0, 0, hz));

            // Lamps, vents and shut lines, laid on the skin.
            mesh.Use(Part.Plain, Void, 0.2f);
            Patch(mesh, s, 1.60f, 2.18f, 0.44f, 0.62f, -0.10f, 0.010f);
            mesh.Use(Part.HeadLight);
            Patch(mesh, s, 1.69f, 2.15f, 0.485f, 0.575f, -0.07f, 0.016f);
            mesh.Use(Part.Plain, Void, 0.7f);
            Patch(mesh, s, -0.86f, -0.40f, 0.20f, 0.46f, -0.12f);         // side intakes
            Patch(mesh, s, 0.62f, 0.66f, 0.05f, 0.52f, 0.10f, 0.009f);    // doors
            Patch(mesh, s, -0.36f, -0.33f, 0.05f, 0.50f, -0.10f, 0.009f);
            if (kind != 1) Patch(mesh, s, 0.98f, 1.16f, 0.74f, 0.90f, -0.10f); // bonnet vents
            else for (int i = 0; i < 3; i++) Patch(mesh, s, 0.85f + i * 0.16f, 0.93f + i * 0.16f, 0.78f, 0.93f, -0.03f);
            Patch(mesh, s, -1.98f, -1.72f, 0.60f, 0.72f, 0.05f);

            // Nose: intakes and a splitter.
            float noseY = At(s.z, s.floor, 2.28f), noseTop = At(s.z, s.middle, 2.32f);
            mesh.Use(Part.Plain, Carbon, 0.4f);
            // The splitter follows the outline of the nose, a hand's width in front of it.
            const int slices = 9;
            for (int i = 0; i < slices; i++)
            {
                float a = Mathf.Lerp(1.84f, 2.385f, Mathf.Sin((float)i / slices * Mathf.PI * 0.5f)), b = Mathf.Lerp(1.84f, 2.385f, Mathf.Sin((i + 1f) / slices * Mathf.PI * 0.5f));
                float Reach(float z) => z > 2.384f ? 0.42f : At(s.z, s.wide, z - 0.06f) + 0.02f;
                float wa = Reach(a), wb = Reach(b), y = Mathf.Min(noseY - 0.05f, 0.12f);
                var h = new Vector3(0, 0.022f, 0);
                Vector3 l0 = new Vector3(-wa, y, a), r0 = new Vector3(wa, y, a), l1 = new Vector3(-wb, y, b), r1 = new Vector3(wb, y, b), middle = new Vector3(0, y, 1.9f);
                mesh.Quad(l0 + h, l1 + h, r1 + h, r0 + h);
                mesh.QuadFacingOut(l0 - h, l1 - h, l1 + h, l0 + h, middle);
                mesh.QuadFacingOut(r0 - h, r1 - h, r1 + h, r0 + h, middle);
                if (i == slices - 1) mesh.QuadFacingOut(l1 - h, r1 - h, r1 + h, l1 + h, middle);
            }
            foreach (int side in new[] { -1, 1 })
            {
                mesh.Use(Part.Plain, Void, 0.6f);
                B(side * 0.36f, Mathf.Lerp(noseY, noseTop, 0.45f), 2.312f, 0.20f, (noseTop - noseY) * 0.26f, 0.02f);
            }

            // Skirts with neon under them, mirrors.
            foreach (int side in new[] { -1, 1 })
            {
                mesh.Use(Part.Plain, Carbon, 0.4f);
                B(side * 0.93f, 0.125f, -0.02f, 0.055f, 0.02f, 0.92f);
                mesh.Use(Part.Neon);
                mesh.Bar(new Vector3(side * 0.94f, 0.098f, -0.88f), new Vector3(side * 0.94f, 0.098f, 0.86f), 0.018f, 5);
                float mz = Mathf.Lerp(s.sideFrom, s.sideTo, 0.92f), my = At(s.cz, s.baseY, mz) + 0.13f, mx = At(s.cz, s.baseWide, mz);
                mesh.Use(Part.Plain, Black, 0.4f);
                mesh.Bar(new Vector3(side * (mx - 0.02f), my - 0.07f, mz), new Vector3(side * (mx + 0.22f), my, mz - 0.02f), 0.014f, 5);
                mesh.Use(Part.Paint);
                mesh.Bar(new Vector3(side * (mx + 0.15f), my + 0.01f, mz), new Vector3(side * (mx + 0.36f), my + 0.02f, mz - 0.05f), 0.052f, 8, 0.036f);
            }

            // Tail: a full-width light bar in a dark panel, diffuser, exhausts.
            float tailY = At(s.z, s.crownY, -2.28f) - 0.10f, tailWide = At(s.z, s.crown, -2.28f) + 0.04f;
            mesh.Use(Part.Plain, Void, 0.4f);
            B(0, tailY - 0.02f, -2.302f, tailWide, 0.075f, 0.015f);
            mesh.Use(Part.TailLight);
            mesh.Panel(new Vector3(0, tailY, -2.321f), Vector3.right * (tailWide * 0.96f), Vector3.up * 0.030f);
            foreach (int side in new[] { -1, 1 })
            {
                mesh.Panel(new Vector3(side * tailWide * 0.80f, tailY - 0.055f, -2.321f), Vector3.right * 0.13f, Vector3.up * 0.020f);
                // Round the corner, so it shows from the side.
                Vector3 c = new Vector3(side * (tailWide * 0.98f), tailY, -2.32f), d = new Vector3(side * (At(s.z, s.wide, -2.2f) + 0.004f), tailY - 0.02f, -2.12f), h = Vector3.up * 0.026f;
                if (side > 0) mesh.Quad(c - h, c + h, d + h, d - h);
                else mesh.Quad(d - h, d + h, c + h, c - h);
            }
            mesh.Use(Part.Plain, Carbon, 0.45f);
            float floor = At(s.z, s.floor, -2.25f);
            B(0, floor - 0.13f, -2.12f, 0.80f, 0.02f, 0.22f);
            for (int i = -3; i <= 3; i++) B(i * 0.23f, floor - 0.06f, -2.16f, 0.010f, 0.085f, 0.20f);
            foreach (int side in new[] { -1, 1 })
            {
                mesh.Use(Part.Plain, new Color(0.62f, 0.60f, 0.60f), 0.25f, 0.9f);
                mesh.Bar(new Vector3(side * 0.30f, 0.43f, -2.24f), new Vector3(side * 0.30f, 0.43f, -2.36f), 0.075f, 12, 0.080f);
                mesh.Use(Part.Exhaust);
                int k = mesh.Vertices.Count;
                Vector3 e = new Vector3(side * 0.30f, 0.43f, -2.352f);
                for (int i = 0; i < 12; i++) mesh.Vertex(e + new Vector3(Mathf.Cos(i * Mathf.PI / 6), Mathf.Sin(i * Mathf.PI / 6), 0) * 0.066f, Vector3.back, 1);
                for (int i = 1; i < 11; i++) mesh.Triangle(k, k + i + 1, k + i);
            }

            if (s.wingY > 0)
            {
                // A curved wing on two swan necks.
                float y = s.wingY, z = s.wingZ, deck = At(s.z, s.crownY, z);
                const float span = 0.99f;
                var foil = new[] { new Vector2(0.20f, 0.000f), new Vector2(0.12f, 0.022f), new Vector2(0.00f, 0.028f), new Vector2(-0.12f, 0.040f), new Vector2(-0.21f, 0.075f), new Vector2(-0.20f, 0.058f), new Vector2(-0.10f, 0.010f), new Vector2(0.06f, -0.012f), new Vector2(0.20f, 0.000f) };
                for (int i = 0; i + 1 < foil.Length; i++)
                {
                    mesh.Use(i < 4 ? Part.Paint : Part.Plain, Carbon, 0.35f);
                    Vector3 a = new Vector3(-span, y + foil[i].y, z + foil[i].x), b = new Vector3(-span, y + foil[i + 1].y, z + foil[i + 1].x), x = Vector3.right * (span * 2);
                    mesh.QuadFacingOut(a, b, b + x, a + x, new Vector3(0, y + 0.02f, z));
                }
                foreach (int side in new[] { -1, 1 })
                {
                    mesh.Use(Part.Plain, Carbon, 0.35f);
                    B(side * span, y - 0.03f, z - 0.02f, 0.012f, 0.13f, 0.25f);
                    mesh.Box(new Vector3(side * 0.52f, (deck + y) * 0.5f, z + 0.10f), new Vector3(0.015f, 0, 0), new Vector3(0, (y - deck) * 0.5f + 0.02f, 0.03f), new Vector3(0, 0, 0.07f));
                }
            }
            else
            {
                mesh.Use(Part.Paint);
                B(0, At(s.z, s.middle, -2.2f) + 0.035f, -2.21f, 0.74f, 0.018f, 0.075f); // a lip instead
            }
            if (kind == 2)
            {
                // The fin down its back.
                mesh.Use(Part.Paint);
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 x = Vector3.right * (side * 0.014f), a = new Vector3(0, 1.02f, -0.95f), b = new Vector3(0, 1.20f, -1.70f), c = new Vector3(0, 1.20f, -2.04f), d = new Vector3(0, 0.70f, -2.04f);
                    mesh.QuadFacingOut(a + x, b + x, c + x, d + x, Vector3.down * 0 + new Vector3(0, 1, -1.7f));
                }
            }
            // A scoop on the roof.
            if (kind == 0)
            {
                float top = At(s.cz, s.roofY, -0.35f);
                mesh.Use(Part.Paint);
                mesh.Bar(new Vector3(0, top - 0.015f, -0.18f), new Vector3(0, top - 0.09f, -0.85f), 0.085f, 10, 0.05f);
                mesh.Use(Part.Plain, Void, 0.8f);
                mesh.Bar(new Vector3(0, top - 0.012f, -0.17f), new Vector3(0, top - 0.013f, -0.175f), 0.07f, 10, 0.001f);
            }
        }

        /// <summary>One wheel, centred on its axle (the x axis).</summary>
        public static MeshData Wheel()
        {
            var mesh = new MeshData();
            const int n = 28;
            const float w = 0.165f, rim = 0.262f;
            // Across the tyre: distance along the axle, radius.
            var tyre = new[] { new Vector2(-w * 0.80f, rim), new Vector2(-w * 0.98f, rim + 0.03f), new Vector2(-w, WheelRadius - 0.035f), new Vector2(-w * 0.86f, WheelRadius - 0.006f), new Vector2(-w * 0.5f, WheelRadius),
                new Vector2(w * 0.5f, WheelRadius), new Vector2(w * 0.86f, WheelRadius - 0.006f), new Vector2(w, WheelRadius - 0.035f), new Vector2(w * 0.98f, rim + 0.03f), new Vector2(w * 0.80f, rim) };
            var grid = new Vector3[tyre.Length, n + 1];
            for (int i = 0; i < tyre.Length; i++)
                for (int k = 0; k <= n; k++)
                {
                    float a = k * Mathf.PI * 2 / n;
                    grid[i, k] = new Vector3(tyre[i].x, Mathf.Cos(a) * tyre[i].y, Mathf.Sin(a) * tyre[i].y);
                }
            mesh.Use(Part.Plain, new Color(0.085f, 0.085f, 0.09f), 0.72f, 0, 0.7f);
            Skin(mesh, grid, null);
            var metal = new Color(0.62f, 0.62f, 0.66f);
            foreach (int side in new[] { -1, 1 })
            {
                // A dished face; the shader cuts the spokes out of it.
                mesh.Use(Part.Rim, metal, 0.3f, 0.9f, 0.8f);
                var ring = new[] { new Vector2(0.0f, 0.55f), new Vector2(0.18f, 0.52f), new Vector2(0.5f, 0.60f), new Vector2(0.88f, 0.84f), new Vector2(1f, 0.88f) };
                for (int i = 0; i + 1 < ring.Length; i++)
                    for (int k = 0; k < n; k++)
                    {
                        float a = k * Mathf.PI * 2 / n, b = (k + 1) * Mathf.PI * 2 / n;
                        Vector3 P(Vector2 r, float t) => new Vector3(side * w * r.y, Mathf.Cos(t) * rim * r.x, Mathf.Sin(t) * rim * r.x);
                        Vector3 p0 = P(ring[i], a), p1 = P(ring[i + 1], a), p2 = P(ring[i + 1], b), p3 = P(ring[i], b);
                        Vector3 normal = new Vector3(side, Mathf.Cos((a + b) * 0.5f) * -0.25f, Mathf.Sin((a + b) * 0.5f) * -0.25f).normalized;
                        int V(Vector3 p) => mesh.Vertex(p, normal, p.z / rim, p.y / rim);
                        int v0 = V(p0), v1 = V(p1), v2 = V(p2), v3 = V(p3);
                        if (side > 0) mesh.Quad(v0, v1, v2, v3);
                        else mesh.Quad(v3, v2, v1, v0);
                    }
            }
            return mesh;
        }

        /// <summary>Boost flame: a tapered cone behind the origin, one metre long.</summary>
        public static MeshData Flame()
        {
            var mesh = new MeshData();
            const int n = 12, rows = 6;
            for (int i = 0; i <= rows; i++)
            {
                float t = (float)i / rows, r = (0.075f + 0.10f * Mathf.Sin(Mathf.Min(t * 2.2f, 1.9f))) * (1 - t * t) + 0.004f;
                for (int k = 0; k <= n; k++)
                {
                    float a = k * Mathf.PI * 2 / n;
                    var out1 = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    int v = mesh.Raw(out1 * r - Vector3.forward * t, out1, new Color32(255, 255, 255, 255), new Vector4((float)k / n, t, 0, 0));
                    if (i > 0 && k > 0) mesh.Quad(v - n - 2, v - 1, v, v - n - 1);
                }
            }
            return mesh;
        }

        /// <summary>The two headlight beams.</summary>
        public static MeshData Beams()
        {
            var mesh = new MeshData();
            foreach (int side in new[] { -1, 1 })
                mesh.Cone(new Vector3(side * 0.68f, 0.52f, 2.1f), new Vector3(side * 1.0f, 0.42f, 15f), 0.06f, 1.7f, Color.white, 16);
            return mesh;
        }

        /// <summary>Glare on the lamps.</summary>
        public static MeshData Glare(bool front)
        {
            var mesh = new MeshData();
            foreach (int side in new[] { -1, 1 })
                if (front) mesh.Flare(new Vector3(side * 0.68f, 0.52f, 2.2f), 1.0f, new Color(0.85f, 0.92f, 1f, 0.75f), 0.35f);
                else mesh.Flare(new Vector3(side * 0.66f, 0.72f, -2.34f), 0.62f, new Color(1f, 0.10f, 0.08f, 0.5f), 0.2f);
            return mesh;
        }
    }
}
