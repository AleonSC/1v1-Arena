using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tapes
{
    /// <summary>Puts a mesh together, for the yard and what's in it. Every side carries its picture at the same size.</summary>
    public sealed class Shape
    {
        /// <summary>How many dots of a picture there are to a metre.</summary>
        public const float Fine = 16f;

        readonly List<Vector3> at = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Vector4> uv = new List<Vector4>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> triangles = new List<int>();
        public Color32 Ink = new Color32(255, 255, 255, 255);
        /// <summary>How many dots wide and high the picture is. It repeats.</summary>
        public Vector2 Sheet = new Vector2(64f, 64f);

        public Shape Of(Color32 ink) { Ink = ink; return this; }
        public Shape On(float w, float h) { Sheet = new Vector2(w, h); return this; }

        void Corner(Vector3 p, Vector3 n, Vector2 t) { at.Add(p); normals.Add(n); uv.Add(new Vector4(t.x, t.y, 0f, 0f)); colors.Add(Ink); }

        /// <summary>Four corners going round, and which part of the picture is on it (0 to 1).</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ta, Vector2 tb, Vector2 tc, Vector2 td, bool both = false)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            for (int side = 0; side < (both ? 2 : 1); side++)
            {
                int i = at.Count; var m = side == 0 ? n : -n;
                Corner(a, m, ta); Corner(b, m, tb); Corner(c, m, tc); Corner(d, m, td);
                if (side == 0) triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); else triangles.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }
        }

        /// <summary>A flat side: from the lower left corner to the right and up, as whoever looks at it sees it.</summary>
        /// <param name="whole">The whole picture goes on it, once.</param>
        public void Side(Vector3 low, Vector3 right, Vector3 up, bool whole = false, bool both = false)
        {
            float w = whole ? 1f : right.magnitude * Fine / Sheet.x, h = whole ? 1f : up.magnitude * Fine / Sheet.y;
            Quad(low, low + up, low + up + right, low + right, new Vector2(0f, 0f), new Vector2(0f, h), new Vector2(w, h), new Vector2(w, 0f), both);
        }

        [System.Flags] public enum Of6 { Near = 1, Far = 2, Left = 4, Right = 8, Top = 16, Under = 32, Round = 15, All = 63 }

        /// <summary>A box, or only some of its sides. Near looks along -z.</summary>
        public void Box(Vector3 a, Vector3 b, Of6 sides = Of6.All, bool whole = false)
        {
            Vector3 d = b - a, x = Vector3.right * d.x, y = Vector3.up * d.y, z = Vector3.forward * d.z;
            if ((sides & Of6.Near) != 0) Side(a, x, y, whole);
            if ((sides & Of6.Far) != 0) Side(a + z + x, -x, y, whole);
            if ((sides & Of6.Left) != 0) Side(a + z, -z, y, whole);
            if ((sides & Of6.Right) != 0) Side(a + x, z, y, whole);
            if ((sides & Of6.Top) != 0) Side(a + y, x, z, whole);
            if ((sides & Of6.Under) != 0) Side(a + z, x, -z, whole);
        }
        public void Block(float x, float y, float z, float w, float h, float d, Of6 sides = Of6.All) => Box(new Vector3(x - w * 0.5f, y - h * 0.5f, z - d * 0.5f), new Vector3(x + w * 0.5f, y + h * 0.5f, z + d * 0.5f), sides);

        /// <summary>A round bar.</summary>
        public void Rod(Vector3 a, Vector3 b, float ra, float rb = -1f, int sides = 6, bool ends = true)
        {
            if (rb < 0f) rb = ra;
            Vector3 way = (b - a).normalized, u = Vector3.Cross(way, Mathf.Abs(way.y) > 0.9f ? Vector3.right : Vector3.up).normalized, v = Vector3.Cross(way, u);
            int first = at.Count; float high = (b - a).magnitude * Fine / Sheet.y;
            for (int i = 0; i <= sides; i++)
            {
                float t = i * Mathf.PI * 2f / sides; var n = u * Mathf.Cos(t) + v * Mathf.Sin(t);
                Corner(a + n * ra, n, new Vector2(i / (float)sides, 0f)); Corner(b + n * rb, n, new Vector2(i / (float)sides, high));
                if (i > 0) { int k = first + i * 2; triangles.AddRange(new[] { k - 2, k, k - 1, k, k + 1, k - 1 }); }
            }
            if (!ends) return;
            for (int e = 0; e < 2; e++)
            {
                int m = at.Count; var n = e == 0 ? -way : way; var p = e == 0 ? a : b; float r = e == 0 ? ra : rb;
                Corner(p, n, new Vector2(0.5f, 0.5f));
                for (int i = 0; i <= sides; i++) { float t = i * Mathf.PI * 2f / sides; Corner(p + (u * Mathf.Cos(t) + v * Mathf.Sin(t)) * r, n, new Vector2(0.5f + 0.5f * Mathf.Cos(t), 0.5f + 0.5f * Mathf.Sin(t))); if (i > 0) triangles.AddRange(e == 0 ? new[] { m, m + i + 1, m + i } : new[] { m, m + i, m + i + 1 }); }
            }
        }

        /// <summary>A rough ball: leaves, bags, stones.</summary>
        public void Lump(Vector3 c, Vector3 r, System.Random dice, int sides = 6, int rows = 4)
        {
            int first = at.Count; var rough = new float[(sides + 1) * (rows + 1)];
            for (int j = 0; j <= rows; j++) for (int i = 0; i <= sides; i++) rough[j * (sides + 1) + i] = i == sides ? rough[j * (sides + 1)] : 0.82f + 0.36f * (float)dice.NextDouble();
            for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides, b = j * Mathf.PI / rows, k = j == 0 || j == rows ? 1f : rough[j * (sides + 1) + i];
                    var n = new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b));
                    Corner(c + new Vector3(n.x * r.x, n.y * r.y, n.z * r.z) * k, n, new Vector2(i / (float)sides * 2f, j / (float)rows));
                    if (i == 0 || j == 0) continue;
                    int q = first + j * (sides + 1) + i, up = q - sides - 1;
                    triangles.AddRange(new[] { q, q - 1, up, up, q - 1, up - 1 });
                }
        }

        public Mesh Mesh(string name)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            if (at.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(at); m.SetNormals(normals); m.SetColors(colors); m.SetUVs(0, uv); m.SetTriangles(triangles, 0);
            m.RecalculateBounds();
            return m;
        }

        public MeshRenderer Done(Transform parent, string name, Material paint, bool casts = true) => Hang(parent, name, Mesh(name), paint, casts);

        public static MeshRenderer Hang(Transform parent, string name, Mesh mesh, Material paint, bool casts = true)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = paint; r.shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }
    }
}
