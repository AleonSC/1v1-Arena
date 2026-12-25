using UnityEngine;
using UnityEngine.Rendering;

namespace Sunder
{
    /// <summary>
    /// Everything made of light, smoke and spray, as one mesh that is filled anew for every picture. It holds single points: the
    /// shader (SunderGlow) turns them towards whichever camera is looking, so both halves of a split screen share it.
    /// </summary>
    public sealed class SunderGlow
    {
        /// <summary>The shapes the shader knows.</summary>
        public const int Soft = 0, Beam = 1, Ring = 2, Trail = 3, Flame = 4, Stream = 5, Puff = 6, Bubble = 7, Whirl = 8, Glint = 9;

        const int Max = 4000;
        const float Facing = 0f, Along = 0.5f, Across = 1f;

        readonly Mesh mesh;
        readonly GameObject go;
        readonly Vector3[] at = new Vector3[Max * 4];
        readonly Color[] color = new Color[Max * 4];
        readonly Vector4[] shape = new Vector4[Max * 4], axis = new Vector4[Max * 4], more = new Vector4[Max * 4];
        readonly int[] tris = new int[Max * 6];
        int n;

        public SunderGlow(Transform parent)
        {
            go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Sunder glow", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            SunderLook.Plain(go.AddComponent<MeshRenderer>(), SunderLook.Glow());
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
            if (n >= Max || bright <= 0.002f && rest.z <= 0f || size <= 0f) return;
            Corner(0, p, c, how, -1f, -1f, bright, kind, way, size, rest);
            Corner(1, p, c, how, -1f, 1f, bright, kind, way, size, rest);
            Corner(2, p, c, how, 1f, 1f, bright, kind, way, size, rest);
            Corner(3, p, c, how, 1f, -1f, bright, kind, way, size, rest);
            n++;
        }

        /// <summary>Faces whoever looks. covers: 0 adds its light, 1 hides what is behind it.</summary>
        public void Dot(Vector3 p, float size, Color c, float bright, int kind = Soft, float seed = 0f, float age = 0f, float covers = 0f) => Quad(p, c, Facing, bright, kind, default, size, new Vector4(seed, age, covers, 1f));

        /// <summary>Lies flat across `way`.</summary>
        public void Flat(Vector3 p, Vector3 way, float size, Color c, float bright, int kind = Ring, float seed = 0f, float age = 0f) => Quad(p, c, Across, bright, kind, way, size, new Vector4(seed, age, 0f, 1f));

        /// <summary>From a to b, `wide` to either side.</summary>
        public void Line(Vector3 a, Vector3 b, float wide, Color c, float bright, int kind = Soft, float seed = 0f, float covers = 0f)
        {
            if (n >= Max || bright <= 0.002f) return;
            Vector3 way = b - a;
            var rest = new Vector4(seed, 0f, covers, way.magnitude / Mathf.Max(wide, 0.01f));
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
