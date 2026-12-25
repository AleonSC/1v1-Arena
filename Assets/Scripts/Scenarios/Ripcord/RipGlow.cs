using UnityEngine;
using UnityEngine.Rendering;

namespace Rip
{
    /// <summary>
    /// Everything made of light and dust, as one mesh that is filled anew for every picture. It holds single points: the shader
    /// (RipGlow) turns them towards the camera. And the sparks, which fly by themselves once they are thrown.
    /// </summary>
    public sealed class RipGlow
    {
        /// <summary>The shapes the shader knows.</summary>
        public const int Soft = 0, Spark = 1, Ring = 2, Trail = 3, Gust = 4, Puff = 5, Shell = 6, Glint = 7;

        const int Max = 3000, MaxBits = 900;
        const float Facing = 0f, Along = 0.5f, Across = 1f;

        /// <summary>Something thrown. Streak: drawn out along its way by so many seconds of it. Floor: bounces off the dish.</summary>
        struct Bit
        {
            public Vector3 At, Vel;
            public float Left, For, Size, Grow, Bright, Falls, Drag, Streak, Seed;
            public Color Color;
            public int Kind;
            public bool Covers, Flat;
        }

        readonly Mesh mesh;
        readonly Vector3[] at = new Vector3[Max * 4];
        readonly Color[] color = new Color[Max * 4];
        readonly Vector4[] shape = new Vector4[Max * 4], axis = new Vector4[Max * 4], more = new Vector4[Max * 4];
        readonly int[] tris = new int[Max * 6];
        readonly Bit[] bits = new Bit[MaxBits];
        int n, thrown;

        public RipGlow(Transform parent)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Ripcord glow", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            RipLook.Plain(go.AddComponent<MeshRenderer>(), RipLook.Glow());
            for (int q = 0; q < Max; q++)
            {
                int v = q * 4, i = q * 6;
                tris[i] = v; tris[i + 1] = v + 1; tris[i + 2] = v + 2; tris[i + 3] = v; tris[i + 4] = v + 2; tris[i + 5] = v + 3;
            }
        }

        public void Destroy() { if (mesh != null) Object.Destroy(mesh); }

        // ---------------------------------------------------------------- shapes

        public void Begin() => n = 0;

        void Corner(int k, Vector3 p, Color c, float how, float u, float v, float bright, int kind, Vector3 way, float size, Vector4 rest)
        {
            int i = n * 4 + k;
            at[i] = p;
            color[i] = new Color(c.r, c.g, c.b, how);
            shape[i] = new Vector4(u, v, bright, kind);
            axis[i] = new Vector4(way.x, way.y, way.z, size);
            more[i] = rest;
        }

        void Quad(Vector3 p, Color c, float how, float bright, int kind, Vector3 way, float size, Vector4 rest)
        {
            if (n >= Max || bright <= 0.002f || size <= 0f) return;
            Corner(0, p, c, how, -1f, -1f, bright, kind, way, size, rest);
            Corner(1, p, c, how, -1f, 1f, bright, kind, way, size, rest);
            Corner(2, p, c, how, 1f, 1f, bright, kind, way, size, rest);
            Corner(3, p, c, how, 1f, -1f, bright, kind, way, size, rest);
            n++;
        }

        /// <summary>Faces the camera. covers: 0 adds its light, 1 hides what is behind it.</summary>
        public void Dot(Vector3 p, float size, Color c, float bright, int kind = Soft, float seed = 0f, float age = 0f, float covers = 0f) => Quad(p, c, Facing, bright, kind, default, size, new Vector4(seed, age, covers, 1f));

        /// <summary>Lies flat across `way`.</summary>
        public void Flat(Vector3 p, Vector3 way, float size, Color c, float bright, int kind = Ring, float seed = 0f, float age = 0f) => Quad(p, c, Across, bright, kind, way, size, new Vector4(seed, age, 0f, 1f));

        /// <summary>From a to b, `wide` to either side; b is its head.</summary>
        public void Line(Vector3 a, Vector3 b, float wide, Color c, float bright, int kind = Spark)
        {
            if (n >= Max || bright <= 0.002f) return;
            Vector3 way = b - a;
            var rest = new Vector4(0f, 0f, 0f, way.magnitude / Mathf.Max(wide, 0.01f));
            Corner(0, a, c, Along, -1f, -1f, bright, kind, way, wide, rest);
            Corner(1, b, c, Along, -1f, 1f, bright, kind, way, wide, rest);
            Corner(2, b, c, Along, 1f, 1f, bright, kind, way, wide, rest);
            Corner(3, a, c, Along, 1f, -1f, bright, kind, way, wide, rest);
            n++;
        }

        /// <summary>One piece of a ribbon: how wide and how full (0 to 1) it is at each end, and which way it runs there.</summary>
        public void Strip(Vector3 a, Vector3 b, Vector3 wayA, Vector3 wayB, float wideA, float wideB, float fullA, float fullB, Color c, float bright)
        {
            if (n >= Max || bright <= 0.002f) return;
            var rest = new Vector4(0f, 0f, 0f, 1f);
            Corner(0, a, c, Along, -1f, fullA, bright, Trail, wayA, wideA, rest);
            Corner(1, b, c, Along, -1f, fullB, bright, Trail, wayB, wideB, rest);
            Corner(2, b, c, Along, 1f, fullB, bright, Trail, wayB, wideB, rest);
            Corner(3, a, c, Along, 1f, fullA, bright, Trail, wayA, wideA, rest);
            n++;
        }

        /// <summary>A front of wind that stands upright across `way`, curved like a fan.</summary>
        public void Front(Vector3 p, Vector3 way, Vector3 up, float size, Color c, float bright, float seed)
        {
            if (n >= Max || bright <= 0.002f) return;
            Vector3 side = Vector3.Cross(up, way).normalized * size, ahead = way.normalized * (size * 0.55f), rise = up * (size * 0.16f);
            var rest = new Vector4(seed, 0f, 0f, 1f);
            // Four spots of its own: how it lies is worked out here, not in the shader.
            Corner(0, p - side - ahead, c, Across, -1f, -1f, bright, Gust, up, 0f, rest);
            Corner(1, p - side + ahead + rise, c, Across, -1f, 1f, bright, Gust, up, 0f, rest);
            Corner(2, p + side + ahead + rise, c, Across, 1f, 1f, bright, Gust, up, 0f, rest);
            Corner(3, p + side - ahead, c, Across, 1f, -1f, bright, Gust, up, 0f, rest);
            n++;
        }

        // ---------------------------------------------------------------- what flies by itself

        ref Bit Throw() => ref bits[thrown++ % MaxBits];

        /// <summary>Glowing bits of metal: from `p`, along `way` and spread out from there.</summary>
        public void Sparks(Vector3 p, Vector3 way, int count, float speed, float spread, Color c, float bright = 1f, float seconds = 0.5f)
        {
            for (int i = 0; i < count; i++)
            {
                float s = speed * Random.Range(0.25f, 1.1f);
                Throw() = new Bit
                {
                    At = p, Vel = (way + Random.insideUnitSphere * spread).normalized * s + Vector3.up * (s * 0.25f), For = seconds, Left = seconds * Random.Range(0.45f, 1.1f),
                    Size = Random.Range(0.012f, 0.026f), Bright = bright * Random.Range(1.4f, 3.2f), Falls = 9f, Drag = 1.6f, Streak = 0.03f, Color = c, Kind = Spark,
                };
            }
        }

        /// <summary>A soft speck, a ring or a puff that floats off.</summary>
        public void Puffs(Vector3 p, Vector3 vel, float size, float grow, float seconds, Color c, float bright, int kind = Soft, bool covers = false, float falls = 0f, float drag = 1f, bool flat = false) => Throw() = new Bit
        {
            At = p, Vel = vel, For = seconds, Left = seconds, Size = size, Grow = grow, Bright = bright, Falls = falls, Drag = drag, Color = c, Kind = kind, Covers = covers, Flat = flat, Seed = Random.value,
        };

        /// <summary>Moves them all on and adds them to the picture. dt 0: everything stands still for a beast.</summary>
        public void Fly(float dt)
        {
            for (int i = 0; i < MaxBits; i++)
            {
                ref var b = ref bits[i];
                if (b.Left <= 0f) continue;
                b.Left -= dt;
                if (b.Left <= 0f) continue;
                b.Vel += (Vector3.down * b.Falls - b.Vel * b.Drag) * dt;
                b.At += b.Vel * dt;
                b.Size += b.Grow * dt;
                float r = Mathf.Sqrt(b.At.x * b.At.x + b.At.z * b.At.z), floor = r < Sim.Dish.Wall ? Sim.Dish.Height(r) + 0.02f : RipView.Deck;
                if (b.Falls > 0f && b.At.y < floor && b.Vel.y < 0f) { b.At.y = floor; b.Vel = new Vector3(b.Vel.x * 0.6f, -b.Vel.y * 0.35f, b.Vel.z * 0.6f); }
                float left = b.Left / b.For, a = Mathf.Clamp01(left * 2.5f);
                if (b.Streak > 0f) Line(b.At - b.Vel * b.Streak - Vector3.up * 0.001f, b.At, b.Size, Color.Lerp(new Color(1f, 0.25f, 0.05f), b.Color, left * 1.4f), b.Bright * a);
                else if (b.Flat) Flat(b.At, Vector3.up, b.Size, b.Color, b.Bright * a * a, b.Kind, b.Seed, 1f - left);
                else Dot(b.At, b.Size, b.Color, b.Bright * a * (b.Covers ? 1f : a), b.Kind, b.Seed, 1f - left, b.Covers ? 0.6f * a : 0f);
            }
        }

        public void End()
        {
            mesh.Clear(true);
            if (n == 0) return;
            const MeshUpdateFlags quick = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            mesh.SetVertices(at, 0, n * 4, quick);
            mesh.SetColors(color, 0, n * 4, quick);
            mesh.SetUVs(0, shape, 0, n * 4, quick);
            mesh.SetUVs(1, axis, 0, n * 4, quick);
            mesh.SetUVs(2, more, 0, n * 4, quick);
            mesh.SetIndices(tris, 0, n * 6, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
        }
    }
}
