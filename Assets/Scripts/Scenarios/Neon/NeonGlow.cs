using UnityEngine;
using UnityEngine.Rendering;

namespace Neon
{
    /// <summary>
    /// Everything made of nothing but light, as one mesh that is filled anew for every picture. It holds single points: the shader
    /// (NeonGlow) turns them towards whichever camera is looking, so both halves of a split screen share it. The floor mirrors it.
    /// </summary>
    public sealed class NeonGlow
    {
        /// <summary>The shapes the shader knows.</summary>
        public const int Soft = 0, Spark = 1, Ring = 2, Trail = 3, Path = 4, Bit = 5, Glint = 6, Mark = 7, Shield = 8;

        const float Facing = 0f, Along = 0.5f, Across = 1f;

        readonly int max;
        readonly Mesh mesh;
        readonly Vector3[] at;
        readonly Color[] color;
        readonly Vector4[] shape, axis, more;
        readonly int[] tris;
        int n;

        /// <summary>layer: only for the camera of one player.</summary>
        public NeonGlow(Transform parent, int max, bool mirrored, int layer = 0)
        {
            this.max = max;
            at = new Vector3[max * 4]; color = new Color[max * 4]; shape = new Vector4[max * 4]; axis = new Vector4[max * 4]; more = new Vector4[max * 4]; tris = new int[max * 6];
            mesh = new Mesh { name = "Neon glow", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            NeonLook.Hold("Glow", parent, mesh, NeonLook.Get("NeonGlow")).gameObject.layer = layer;
            if (mirrored) NeonLook.Hold("Glow below", parent, mesh, NeonLook.Get("NeonGlow", true)).gameObject.layer = layer;
            for (int q = 0; q < max; q++)
            {
                int v = q * 4, i = q * 6;
                tris[i] = v; tris[i + 1] = v + 1; tris[i + 2] = v + 2; tris[i + 3] = v; tris[i + 4] = v + 2; tris[i + 5] = v + 3;
            }
        }

        public void Destroy() { if (mesh != null) Object.Destroy(mesh); }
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
            if (n >= max || bright <= 0.003f || size <= 0f) return;
            Corner(0, p, c, how, -1f, -1f, bright, kind, way, size, rest);
            Corner(1, p, c, how, -1f, 1f, bright, kind, way, size, rest);
            Corner(2, p, c, how, 1f, 1f, bright, kind, way, size, rest);
            Corner(3, p, c, how, 1f, -1f, bright, kind, way, size, rest);
            n++;
        }

        /// <summary>Faces whoever looks.</summary>
        public void Dot(Vector3 p, float size, Color c, float bright, int kind = Soft, float seed = 0f, float age = 0f) => Quad(p, c, Facing, bright, kind, default, size, new Vector4(seed, age, 0f, 1f));

        /// <summary>Lies flat across `way`.</summary>
        public void Flat(Vector3 p, Vector3 way, float size, Color c, float bright, int kind = Ring, float seed = 0f, float age = 0f) => Quad(p, c, Across, bright, kind, way, size, new Vector4(seed, age, 0f, 1f));

        /// <summary>From a to b, `wide` to either side. along: how many metres in it begins; fades: how much of it is left at either end.</summary>
        public void Line(Vector3 a, Vector3 b, float wideA, float wideB, Color c, float bright, int kind = Spark, float along = 0f, float fadeA = 1f, float fadeB = 1f)
        {
            if (n >= max || bright <= 0.003f) return;
            Vector3 way = b - a;
            float far = way.magnitude;
            Vector4 restA = new Vector4(0f, 0f, along, fadeA), restB = new Vector4(0f, 0f, along + far, fadeB);
            Corner(0, a, c, Along, -1f, -1f, bright, kind, way, wideA, restA);
            Corner(1, b, c, Along, -1f, 1f, bright, kind, way, wideB, restB);
            Corner(2, b, c, Along, 1f, 1f, bright, kind, way, wideB, restB);
            Corner(3, a, c, Along, 1f, -1f, bright, kind, way, wideA, restA);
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
        }
    }
}
