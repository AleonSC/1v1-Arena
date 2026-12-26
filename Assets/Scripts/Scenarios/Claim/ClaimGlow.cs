using UnityEngine;
using UnityEngine.Rendering;

namespace Claim
{
    /// <summary>
    /// Everything made of light, smoke or thread, as one mesh that is filled anew for every picture. It holds single points: the
    /// shader (ClaimGlow) turns them towards whichever camera is looking, so both halves of a split screen share it.
    /// </summary>
    public sealed class ClaimGlow
    {
        /// <summary>The shapes the shader knows.</summary>
        public const int Soft = 0, Spark = 1, Ring = 2, Beam = 3, Puff = 4, Fire = 5, Glint = 6, Rope = 7, Pull = 8, Jet = 9, Chip = 10;

        const int Max = 5000;
        const float Facing = 0f, Along = 0.5f, Across = 1f;

        readonly Mesh mesh;
        readonly Vector3[] at = new Vector3[Max * 4];
        readonly Color[] color = new Color[Max * 4];
        readonly Vector4[] shape = new Vector4[Max * 4], axis = new Vector4[Max * 4], more = new Vector4[Max * 4];
        readonly int[] tris = new int[Max * 6];
        int n;

        public ClaimGlow(Transform parent)
        {
            mesh = new Mesh { name = "Claim glow", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            ClaimLook.Hold("Glow", parent, mesh, ClaimLook.Glow());
            for (int q = 0; q < Max; q++)
            {
                int v = q * 4, i = q * 6;
                tris[i] = v; tris[i + 1] = v + 1; tris[i + 2] = v + 2; tris[i + 3] = v; tris[i + 4] = v + 2; tris[i + 5] = v + 3;
            }
        }

        public void Destroy() { if (mesh != null) Object.Destroy(mesh); }

        public int Count => n;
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
            if (n >= Max || bright <= 0.003f || size <= 0f) return;
            Corner(0, p, c, how, -1f, -1f, bright, kind, way, size, rest);
            Corner(1, p, c, how, -1f, 1f, bright, kind, way, size, rest);
            Corner(2, p, c, how, 1f, 1f, bright, kind, way, size, rest);
            Corner(3, p, c, how, 1f, -1f, bright, kind, way, size, rest);
            n++;
        }

        /// <summary>Faces whoever looks. covers: 0 adds its light, 1 hides what is behind it.</summary>
        public void Dot(Vector3 p, float size, Color c, float bright, int kind = Soft, float seed = 0f, float age = 0f, float covers = 0f) => Quad(p, c, Facing, bright, kind, default, size, new Vector4(seed, age, covers, 1f));

        /// <summary>Lies flat across `way`.</summary>
        public void Flat(Vector3 p, Vector3 way, float size, Color c, float bright, int kind = Ring, float seed = 0f, float age = 0f, float covers = 0f) => Quad(p, c, Across, bright, kind, way, size, new Vector4(seed, age, covers, 1f));

        /// <summary>From a to b, `wide` to either side.</summary>
        public void Line(Vector3 a, Vector3 b, float wide, Color c, float bright, int kind = Spark, float seed = 0f, float covers = 0f) => Line(a, b, b - a, b - a, wide, wide, c, bright, kind, seed, covers);

        /// <summary>One piece of something that bends: which way it runs at each end, and how wide it is there.</summary>
        public void Line(Vector3 a, Vector3 b, Vector3 wayA, Vector3 wayB, float wideA, float wideB, Color c, float bright, int kind, float seed = 0f, float covers = 0f, float from = 0f)
        {
            if (n >= Max || bright <= 0.003f) return;
            float far = (b - a).magnitude;
            Vector4 restA = new Vector4(seed, 0f, covers, from), restB = new Vector4(seed, far, covers, from + far);
            Corner(0, a, c, Along, -1f, -1f, bright, kind, wayA, wideA, restA);
            Corner(1, b, c, Along, -1f, 1f, bright, kind, wayB, wideB, restB);
            Corner(2, b, c, Along, 1f, 1f, bright, kind, wayB, wideB, restB);
            Corner(3, a, c, Along, 1f, -1f, bright, kind, wayA, wideA, restA);
            n++;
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
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 5000f);
        }
    }
}
