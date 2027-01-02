using UnityEngine;
using UnityEngine.Rendering;

namespace Sunder
{
    /// <summary>
    /// Smoke, dust, spray and the ribbons behind hands and feet, as one mesh that is filled anew for every picture. It holds single
    /// points: the shader (SunderGlow) turns them towards whichever camera is looking. All the rest is drawn by SunderStorm.
    /// </summary>
    public sealed class SunderGlow
    {
        // The shapes the shader knows.
        const int Trail = 0, Puff = 1;

        const int Max = 1500;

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

        void Corner(int k, Vector3 p, Color c, float u, float v, float bright, int kind, Vector3 way, float size, Vector4 rest)
        {
            int i = n * 4 + k;
            at[i] = p;
            color[i] = c;
            shape[i] = new Vector4(u, v, bright, kind);
            axis[i] = new Vector4(way.x, way.y, way.z, size);
            more[i] = rest;
        }

        /// <summary>A cloud that faces whoever looks. solid: how much it hides of what is behind it.</summary>
        public void Cloud(Vector3 p, float size, Color c, float seed, float age, float solid)
        {
            if (n >= Max || solid <= 0f || size <= 0f) return;
            var rest = new Vector4(seed, age, solid, 0f);
            Corner(0, p, c, -1f, -1f, 1f, Puff, default, size, rest);
            Corner(1, p, c, -1f, 1f, 1f, Puff, default, size, rest);
            Corner(2, p, c, 1f, 1f, 1f, Puff, default, size, rest);
            Corner(3, p, c, 1f, -1f, 1f, Puff, default, size, rest);
            n++;
        }

        /// <summary>One piece of a ribbon: how wide and how full (0 to 1) it is at each end, and which way it runs there.</summary>
        public void Strip(Vector3 a, Vector3 b, Vector3 wayA, Vector3 wayB, float wideA, float wideB, float fullA, float fullB, Color c, float bright)
        {
            if (n >= Max || bright <= 0.002f) return;
            var rest = Vector4.zero;
            Corner(0, a, c, -1f, fullA, bright, Trail, wayA, wideA, rest);
            Corner(1, b, c, -1f, fullB, bright, Trail, wayB, wideB, rest);
            Corner(2, b, c, 1f, fullB, bright, Trail, wayB, wideB, rest);
            Corner(3, a, c, 1f, fullA, bright, Trail, wayA, wideA, rest);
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
