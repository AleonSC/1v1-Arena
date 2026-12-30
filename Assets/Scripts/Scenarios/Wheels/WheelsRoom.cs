using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Wheels.Sim;

namespace Wheels
{
    /// <summary>The bedroom: the tops of the course, which come from the numbers in Sim/Park.cs, and everything else, which comes from the mockup.</summary>
    public sealed class WheelsRoom
    {
        /// <summary>How fine the tops are, in metres.</summary>
        const float Fine = 0.2f;
        static readonly int[] below = { Shader.PropertyToID("_Below0"), Shader.PropertyToID("_Below1") };
        static readonly int sheet = Shader.PropertyToID("_Sheet");
        static Mesh[] tops;

        readonly List<Material> made = new List<Material>(), wet = new List<Material>();

        public WheelsRoom(Transform world, Material ink)
        {
            WheelsLook.Put(world, "Room", ink, made);
            if (tops == null || tops[0] == null) tops = System.Array.ConvertAll(Park.Tops, Shape);
            for (int i = 0; i < tops.Length; i++)
            {
                var paint = WheelsLook.Paint("WheelsTop", "Top-" + Park.Tops[i].Id);
                paint.SetVector("_Span", new Vector4(WheelsPaint.X, WheelsPaint.Z, 0f, 0f));
                wet.Add(paint);
                WheelsLook.Put(world, Park.Tops[i].Name, tops[i], paint, true, true);
            }
        }

        public void Destroy() { foreach (var m in made) Object.Destroy(m); foreach (var m in wet) Object.Destroy(m); }

        public void Show(Texture paint) { foreach (var m in wet) m.SetTexture(sheet, paint); }

        /// <summary>A ring where a hand will come down. Size 0: none.</summary>
        public void Below(int who, Vector3 at, float size) { foreach (var m in wet) m.SetVector(below[who], new Vector4(at.x, at.z, size, size > 0f ? 1f : 0f)); }

        static Mesh Shape(Top t)
        {
            bool flat = t.Slope == null && t.On.Length == 0;
            int nx = flat ? 1 : Mathf.CeilToInt((t.X1 - t.X0) / Fine), nz = flat ? 1 : Mathf.CeilToInt((t.Z1 - t.Z0) / Fine), wide = nx + 1;
            var at = new Vector3[wide * (nz + 1)]; var normal = new Vector3[at.Length]; var uv = new Vector4[at.Length]; var turns = new int[nx * nz * 6];
            for (int j = 0, i = 0; j <= nz; j++)
                for (int k = 0; k <= nx; k++, i++)
                {
                    float u = (float)k / nx, v = (float)j / nz, x = Mathf.Lerp(t.X0, t.X1, u), z = Mathf.Lerp(t.Z0, t.Z1, v);
                    at[i] = new Vector3(x, t.High(x, z), z); normal[i] = t.Normal(x, z); uv[i] = new Vector4(u, v, 0f, 0f);
                }
            for (int j = 0, i = 0; j < nz; j++)
                for (int k = 0; k < nx; k++)
                {
                    int a = j * wide + k;
                    turns[i++] = a; turns[i++] = a + wide; turns[i++] = a + wide + 1; turns[i++] = a; turns[i++] = a + wide + 1; turns[i++] = a + 1;
                }
            var m = new Mesh { name = t.Name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (at.Length >= 65536) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(at); m.SetNormals(normal); m.SetUVs(0, uv); m.SetTriangles(turns, 0);
            m.RecalculateBounds();
            m.UploadMeshData(true);
            return m;
        }
    }
}
