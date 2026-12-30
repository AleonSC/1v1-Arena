using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rabbit
{
    /// <summary>What a part is made of. Colours are linear light, as in Rabbit.cginc.</summary>
    public struct Cloth
    {
        public Color Color, Other;
        /// <summary>1 stripes, 2 checks, in the other colour; and how fine.</summary>
        public int Pattern;
        public float Fine, Shine, Glow;
        /// <summary>No line of ink round it.</summary>
        public bool Bare;

        public Cloth(float r, float g, float b) : this() { Color = new Color(r, g, b); }
        public Cloth With(int pattern, float fine, float r, float g, float b) { var c = this; c.Pattern = pattern; c.Fine = fine; c.Other = new Color(r, g, b); return c; }
        public Cloth Bared() { var c = this; c.Bare = true; return c; }
        public Cloth Lit(float glow) { var c = this; c.Glow = glow; return c; }
    }

    /// <summary>
    /// Puts Alice, the White Rabbit and everything else that falls together from balls, rolls and rings, for RabbitPaint.shader. Whatever it
    /// makes faces -z in its own numbers, as in Mockups/Bottomless/people.js, and is turned round on the way out: down the hole is +z.
    /// </summary>
    public sealed class Sculptor
    {
        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<Vector4> how = new List<Vector4>(), on = new List<Vector4>(), other = new List<Vector4>();
        readonly List<int> triangles = new List<int>();
        readonly List<Mesh> made;
        const float Round = Mathf.PI * 2f;

        /// <param name="made">Gets every mesh it makes, to be thrown away one day.</param>
        public Sculptor(List<Mesh> made) => this.made = made;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 Flip(Vector3 v) => new Vector3(v.x, v.y, -v.z);
        /// <summary>Radians: about z first, then y, then x.</summary>
        static Quaternion Turned(Vector3 r) => Quaternion.AngleAxis(r.x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(r.y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(r.z * Mathf.Rad2Deg, Vector3.forward);
        /// <summary>The same for a thing that has been made: which way it is turned in Unity.</summary>
        public static Quaternion Turn(float x, float y, float z) => Quaternion.AngleAxis(-x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(-y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(z * Mathf.Rad2Deg, Vector3.forward);
        static Color Root(Color c, float line) => new Color(Mathf.Sqrt(c.r), Mathf.Sqrt(c.g), Mathf.Sqrt(c.b), line);

        /// <summary>Everything is a sheet that is bent: f says where on it a corner goes, and where it looks.</summary>
        void Sheet(in Cloth c, int across, int along, Func<float, float, (Vector3 at, Vector3 way)> f, Vector3 at, Vector3? turn, Vector3? size)
        {
            var q = Turned(turn ?? Vector3.zero); var s = size ?? Vector3.one;
            int first = points.Count;
            Color32 color = Root(c.Color, c.Bare ? 0f : 1f);
            Color second = Root(c.Other, 0f);
            for (int j = 0; j <= along; j++)
                for (int i = 0; i <= across; i++)
                {
                    var (p, n) = f((float)i / across, (float)j / along);
                    points.Add(Flip(at + q * Vector3.Scale(p, s)));
                    normals.Add(Flip(q * V(n.x / s.x, n.y / s.y, n.z / s.z)).normalized);
                    colors.Add(color); on.Add(p); other.Add(second);
                    how.Add(new Vector4(c.Pattern, c.Fine, c.Shine, c.Glow));
                }
            for (int j = 0; j < along; j++)
                for (int i = 0; i < across; i++)
                {
                    int a = first + j * (across + 1) + i, b = a + across + 1;
                    Three(a, a + 1, b); Three(a + 1, b + 1, b);
                }
        }

        void Three(int a, int b, int c)
        {
            var out_ = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
            if (out_.sqrMagnitude < 1e-14f) return;
            bool turned = Vector3.Dot(out_, normals[a] + normals[b] + normals[c]) < 0f; // seen from where its corners look
            triangles.Add(a); triangles.Add(turned ? c : b); triangles.Add(turned ? b : c);
        }

        public void Ball(in Cloth c, float r, Vector3 at, Vector3? size = null, Vector3? turn = null, int fine = 22) => Sheet(c, fine, fine * 2 / 3, (u, v) =>
        {
            var n = V(Mathf.Cos(u * Round) * Mathf.Sin(v * Mathf.PI), Mathf.Cos(v * Mathf.PI), Mathf.Sin(u * Round) * Mathf.Sin(v * Mathf.PI));
            return (n * r, n);
        }, at, turn, size);

        /// <summary>A roll with round ends, along y. l: without them.</summary>
        public void Roll(in Cloth c, float r, float l, Vector3 at, Vector3? turn = null, Vector3? size = null) => Sheet(c, 18, 13, (u, v) =>
        {
            int k = Mathf.RoundToInt(v * 13f); // 6 rows for each end, and one for what's between them
            bool top = k < 7;
            float a = (top ? k : k - 1) / 12f * Mathf.PI;
            var n = V(Mathf.Cos(u * Round) * Mathf.Sin(a), Mathf.Cos(a), Mathf.Sin(u * Round) * Mathf.Sin(a));
            return (n * r + V(0f, top ? l * 0.5f : -l * 0.5f, 0f), n);
        }, at, turn, size);

        /// <summary>Straight ends: along y.</summary>
        public void Rod(in Cloth c, float top, float bottom, float h, Vector3 at, Vector3? turn = null, Vector3? size = null, int sides = 26)
        {
            Sheet(c, sides, 1, (u, v) => { var n = V(Mathf.Cos(u * Round), (bottom - top) / h, Mathf.Sin(u * Round)).normalized; float r = v < 0.5f ? top : bottom; return (V(Mathf.Cos(u * Round) * r, v < 0.5f ? h * 0.5f : -h * 0.5f, Mathf.Sin(u * Round) * r), n); }, at, turn, size);
            for (int s = -1; s <= 1; s += 2) { float r = s > 0 ? top : bottom, y = s * h * 0.5f, up = s; Sheet(c, sides, 1, (u, v) => (V(Mathf.Cos(u * Round) * r * v, y, Mathf.Sin(u * Round) * r * v), V(0f, up, 0f)), at, turn, size); }
        }

        /// <summary>A ring round z, or the part of one that starts at x.</summary>
        public void Ring(in Cloth c, float r, float thick, Vector3 at, Vector3? turn = null, Vector3? size = null, float part = 1f, int fine = 26) => Sheet(c, fine, 10, (u, v) =>
        {
            float a = u * Round * part, b = v * Round;
            var n = V(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b));
            return (V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f) + n * thick, n);
        }, at, turn, size);

        /// <summary>Turned on a lathe, round y: thin, so it is seen from both sides and has no ink.</summary>
        public void Lathe(in Cloth c, Vector3 at, Vector3? turn, Vector3? size, int sides, params Vector2[] shape) => Sheet(c.Bared(), sides, shape.Length - 1, (u, v) =>
        {
            int k = Mathf.RoundToInt(v * (shape.Length - 1));
            Vector2 d = (shape[Mathf.Min(k + 1, shape.Length - 1)] - shape[Mathf.Max(k - 1, 0)]).normalized;
            float x = Mathf.Cos(u * Round), z = Mathf.Sin(u * Round);
            return (V(x * shape[k].x, shape[k].y, z * shape[k].x), V(x * -d.y, d.x, z * -d.y));
        }, at, turn, size);

        public void Box(in Cloth c, float x, float y, float z, Vector3 at, Vector3? turn = null)
        {
            for (int side = 0; side < 6; side++)
            {
                int a = side % 3; float s = side < 3 ? 1f : -1f; var half = V(x, y, z) * 0.5f;
                Sheet(c, 1, 1, (u, v) =>
                {
                    Vector3 p = default, n = default;
                    p[a] = half[a] * s; p[(a + 1) % 3] = half[(a + 1) % 3] * (u * 2f - 1f); p[(a + 2) % 3] = half[(a + 2) % 3] * (v * 2f - 1f); n[a] = s;
                    return (p, n);
                }, at, turn, null);
            }
        }

        /// <summary>Flat, and looks along z.</summary>
        public void Disc(in Cloth c, float r, Vector3 at, Vector3? turn = null) => Sheet(c.Bared(), 30, 1, (u, v) => (V(Mathf.Cos(u * Round) * r * v, Mathf.Sin(u * Round) * r * v, 0f), V(0f, 0f, 1f)), at, turn, null);

        /// <summary>All of it so far, as one thing. It starts afresh then.</summary>
        public Transform Done(Transform parent, string name, Vector3 at, Material paint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Flip(at);
            if (points.Count == 0) return go.transform;
            var mesh = new Mesh { name = name, indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(colors);
            mesh.SetUVs(0, how); mesh.SetUVs(1, on); mesh.SetUVs(2, other);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            made.Add(mesh);
            Show(go, mesh, paint);
            points.Clear(); normals.Clear(); colors.Clear(); how.Clear(); on.Clear(); other.Clear(); triangles.Clear();
            return go.transform;
        }

        public static MeshRenderer Show(GameObject go, Mesh mesh, Material paint)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = paint;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }
    }
}
