using System.Collections.Generic;
using UnityEngine;

namespace Sector
{
    /// <summary>Puts a mesh together out of boxes, tubes and discs. What SectorSolid.shader and SectorGlow.shader want to know about a corner goes with it.</summary>
    public sealed class SectorShape
    {
        /// <summary>What a surface is: see SectorSolid.shader.</summary>
        public const float Plain = 0f, Windows = 1f, Shop = 2f, Letters = 3f, Stripes = 4f, Grille = 5f;

        readonly List<Vector3> at = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<Vector4> uv = new List<Vector4>(), more = new List<Vector4>(), edges = new List<Vector4>();
        readonly List<int> triangles = new List<int>();

        /// <summary>Moves every corner before it is written down, and says how high the road is there.</summary>
        public System.Func<Vector3, Vector3> Bend;
        public System.Func<float, float> Ground;
        /// <summary>For what comes next: where it is, how it is turned and how large.</summary>
        public Matrix4x4 Place = Matrix4x4.identity;
        public int Count => at.Count;

        public void Clear() { at.Clear(); normals.Clear(); colors.Clear(); uv.Clear(); more.Clear(); edges.Clear(); triangles.Clear(); Place = Matrix4x4.identity; }

        /// <param name="glow">0 is painted, 1 shines.</param>
        public static Color32 Paint(Color c, float glow = 0f) { c.a = glow; return c; }

        int Corner(Vector3 p, Vector3 n, Color32 c, Vector4 u)
        {
            p = Place.MultiplyPoint3x4(p);
            u.w = Mathf.Round(u.w * 64f) / 64f; // exactly what the shader takes it for
            float ground = Ground != null ? Ground(p.z) : 0f;
            if (Bend != null) p = Bend(p);
            at.Add(p); normals.Add(Place.MultiplyVector(n).normalized); colors.Add(c); uv.Add(u); more.Add(new Vector4(ground, 0f, 0f, 0f));
            return at.Count - 1;
        }

        void Two(int a, int b, int c, int d) { triangles.Add(a); triangles.Add(b); triangles.Add(c); triangles.Add(a); triangles.Add(c); triangles.Add(d); }

        /// <summary>Four corners, clockwise from the front. uv: of the first and of the third.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 paint, Vector4 from = default, Vector4 to = default)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            Two(Corner(a, n, paint, from), Corner(b, n, paint, new Vector4(from.x, to.y, from.z, from.w)), Corner(c, n, paint, new Vector4(to.x, to.y, from.z, from.w)), Corner(d, n, paint, new Vector4(to.x, from.y, from.z, from.w)));
        }

        public void Box(Vector3 middle, Vector3 size, Color32 paint, float kind = Plain, float seed = 0f)
        {
            var h = size * 0.5f;
            for (int axis = 0; axis < 3; axis++)
                for (int s = -1; s < 2; s += 2)
                {
                    Vector3 n = Vector3.zero, u = Vector3.zero, v = Vector3.zero;
                    n[axis] = s; u[axis == 0 ? 2 : 0] = axis == 0 ? -s : axis == 1 ? -1f : s; v[axis == 1 ? 2 : 1] = axis == 1 ? s : 1f;
                    float wide = size[axis == 0 ? 2 : 0], tall = size[axis == 1 ? 2 : 1];
                    Vector3 o = middle + Vector3.Scale(n, h), p = Vector3.Scale(u, h), q = Vector3.Scale(v, h);
                    Two(Corner(o + p - q, n, paint, new Vector4(0f, 0f, kind, seed)), Corner(o + p + q, n, paint, new Vector4(0f, tall, kind, seed)), Corner(o - p + q, n, paint, new Vector4(wide, tall, kind, seed)), Corner(o - p - q, n, paint, new Vector4(wide, 0f, kind, seed)));
                }
        }

        /// <summary>Round, through some points, as thick as it says at each of them. Its ends are round too.</summary>
        public void Tube(Color32 paint, int sides, bool caps, params (Vector3 at, float thick)[] points)
        {
            int rings = points.Length, before = -1;
            for (int i = 0; i < rings; i++)
            {
                Vector3 way = (points[Mathf.Min(i + 1, rings - 1)].at - points[Mathf.Max(i - 1, 0)].at).normalized;
                if (way.sqrMagnitude < 0.5f) way = Vector3.forward;
                Vector3 x = Vector3.Cross(Mathf.Abs(way.y) > 0.95f ? Vector3.forward : Vector3.up, way).normalized, y = Vector3.Cross(way, x);
                if (i == 0 && caps) { before = Hoop(points[0].at - way * points[0].thick * 0.75f, x, y, way, points[0].thick * 0.6f, -0.8f, paint, sides, -1); Lid(points[0].at - way * points[0].thick, -way, before, paint, sides, true); }
                before = Hoop(points[i].at, x, y, way, points[i].thick, 0f, paint, sides, before);
                if (i == rings - 1 && caps) { before = Hoop(points[i].at + way * points[i].thick * 0.75f, x, y, way, points[i].thick * 0.6f, 0.8f, paint, sides, before); Lid(points[i].at + way * points[i].thick, way, before, paint, sides, false); }
            }
        }

        int Hoop(Vector3 middle, Vector3 x, Vector3 y, Vector3 way, float r, float lean, Color32 paint, int sides, int before)
        {
            int first = at.Count;
            for (int k = 0; k <= sides; k++)
            {
                float a = k * 2f * Mathf.PI / sides;
                var o = x * Mathf.Cos(a) + y * Mathf.Sin(a);
                Corner(middle + o * r, o + way * lean, paint, default);
            }
            for (int k = 0; before >= 0 && k < sides; k++) Two(before + k, before + k + 1, first + k + 1, first + k);
            return first;
        }

        void Lid(Vector3 top, Vector3 way, int hoop, Color32 paint, int sides, bool under)
        {
            int m = Corner(top, way, paint, default);
            for (int k = 0; k < sides; k++) { triangles.Add(m); triangles.Add(hoop + (under ? k + 1 : k)); triangles.Add(hoop + (under ? k : k + 1)); }
        }

        /// <summary>Turned on a lathe round z: how far along, and how wide there. Its edges are sharp.</summary>
        public void Lathe(Color32 paint, int sides, params Vector2[] profile)
        {
            for (int i = 0; i + 1 < profile.Length; i++)
            {
                Vector2 a = profile[i], b = profile[i + 1], way = (b - a).normalized;
                int first = at.Count;
                for (int k = 0; k <= sides; k++)
                {
                    float g = k * 2f * Mathf.PI / sides, c = Mathf.Cos(g), s = Mathf.Sin(g);
                    var n = new Vector3(c * way.x, s * way.x, -way.y);
                    Corner(new Vector3(c * a.y, s * a.y, a.x), n, paint, default); Corner(new Vector3(c * b.y, s * b.y, b.x), n, paint, default);
                }
                for (int k = 0; k < sides; k++) Two(first + k * 2, first + k * 2 + 2, first + k * 2 + 3, first + k * 2 + 1);
            }
        }

        /// <summary>A long block along z whose upper edges are cut off. Two of everything: at its back and at its front. Half as wide as it says, from low to high.</summary>
        public void Slab(float x, float z0, float z1, Vector2 wide, Vector2 low, Vector2 high, Color32 top, Color32 side, Color32 back, float cut = 0.3f)
        {
            Vector3[] Cross(float z, float w, float l, float h) => new[] { new Vector3(x - w, l, z), new Vector3(x - w, Mathf.Lerp(l, h, 0.62f), z), new Vector3(x - w * (1f - cut), h, z), new Vector3(x + w * (1f - cut), h, z), new Vector3(x + w, Mathf.Lerp(l, h, 0.62f), z), new Vector3(x + w, l, z) };
            Vector3[] a = Cross(z0, wide.x, low.x, high.x), b = Cross(z1, wide.y, low.y, high.y);
            for (int i = 0; i < 6; i++) { int j = (i + 1) % 6; Quad(b[i], b[j], a[j], a[i], i == 1 || i == 2 || i == 3 ? top : side); }
            for (int e = 0; e < 2; e++)
            {
                var c = e == 0 ? a : b; var n = e == 0 ? Vector3.back : Vector3.forward;
                int first = at.Count;
                for (int i = 0; i < 6; i++) Corner(c[i], n, back, default);
                for (int i = 1; i < 5; i++) { triangles.Add(first); triangles.Add(first + (e == 0 ? i : i + 1)); triangles.Add(first + (e == 0 ? i + 1 : i)); }
            }
        }

        /// <summary>An outline in x and y, clockwise, pulled along z. Its front and its back can be smaller.</summary>
        public void Extrude(Vector2[] outline, float z0, float z1, float size0, float size1, System.Func<int, Color32> side, Color32 front, Color32 back)
        {
            int n = outline.Length;
            Vector3 At(int i, int e) => new Vector3(outline[i % n].x * (e == 0 ? size0 : size1), outline[i % n].y * (e == 0 ? size0 : size1), e == 0 ? z0 : z1);
            for (int i = 0; i < n; i++) Quad(At(i, 1), At(i + 1, 1), At(i + 1, 0), At(i, 0), side(i));
            for (int e = 0; e < 2; e++)
            {
                int first = at.Count;
                for (int i = 0; i < n; i++) Corner(At(i, e), e == 0 ? Vector3.back : Vector3.forward, e == 0 ? front : back, default);
                for (int i = 1; i < n - 1; i++) { triangles.Add(first); triangles.Add(first + (e == 0 ? i : i + 1)); triangles.Add(first + (e == 0 ? i + 1 : i)); }
            }
        }

        /// <summary>For the ink: which way each corner goes outwards, the same for all that are in one place.</summary>
        void Outwards()
        {
            var sum = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 2000f), Mathf.RoundToInt(p.y * 2000f), Mathf.RoundToInt(p.z * 2000f));
            for (int i = 0; i < at.Count; i++) { var k = Key(at[i]); sum.TryGetValue(k, out var v); sum[k] = v + normals[i]; }
            edges.Clear();
            for (int i = 0; i < at.Count; i++) { var v = sum[Key(at[i])]; edges.Add(v.sqrMagnitude > 0.001f ? v.normalized : normals[i]); }
        }

        /// <param name="round">All of it is round anyway, so the ink can go by how it is lit.</param>
        public void Into(Mesh m, bool round = false)
        {
            if (round) { edges.Clear(); for (int i = 0; i < normals.Count; i++) edges.Add(normals[i]); } else Outwards();
            m.Clear();
            m.indexFormat = at.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            m.SetVertices(at); m.SetNormals(normals); m.SetColors(colors);
            m.SetUVs(0, uv); m.SetUVs(1, more); m.SetUVs(2, edges);
            m.SetTriangles(triangles, 0);
            m.RecalculateBounds();
        }

        public Mesh Make(string name) { var m = new Mesh { name = name, hideFlags = HideFlags.DontSave }; Into(m); return m; }
    }
}
