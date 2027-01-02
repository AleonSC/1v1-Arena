using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Scrap
{
    /// <summary>What a corner is made of: the kinds are in ScrapMetal.shader.</summary>
    public struct Stuff
    {
        public Color Color;
        public int Kind;
        /// <summary>Metal: how much of one it is, or how bright for a lamp. Rough: 0 a mirror, 1 chalk.</summary>
        public float Metal, Rough, U, V;

        public const int Plain = 0, Machined = 1, Armour = 2, Lamp = 4, Deck = 5, Crowd = 6, Inside = 7, Track = 8, Screen = 9, Concrete = 10;

        public Stuff(int kind, Color color, float metal = 0f, float rough = 0.5f, float u = 0f, float v = 0f) { Kind = kind; Color = color; Metal = metal; Rough = rough; U = u; V = v; }

        static Color Grey(float v, float blue = 0.02f) => new Color(v, v, v + blue);
        public static readonly Stuff Steel = new Stuff(Machined, Grey(0.62f), 0.95f, 0.32f), Dark = new Stuff(Machined, Grey(0.30f), 0.85f, 0.45f), Black = new Stuff(Plain, Grey(0.10f, 0.01f), 0f, 0.55f),
            Rubber = new Stuff(Plain, Grey(0.13f, 0f), 0f, 0.85f), Yellow = new Stuff(Plain, new Color(0.95f, 0.72f, 0.12f), 0f, 0.4f), Hard = new Stuff(Machined, new Color(0.78f, 0.74f, 0.66f), 1f, 0.26f);
        public static Stuff Glows(Color c, float strength) => new Stuff(Lamp, c, strength, 1f);
        public static Stuff Paint(Color c, float rough = 0.38f) => new Stuff(Plain, c, 0f, rough);
    }

    /// <summary>Puts a mesh together, piece by piece, in whatever space it is told to work in.</summary>
    public sealed class Shop
    {
        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<Vector4> uv = new List<Vector4>(), own = new List<Vector4>(), more = new List<Vector4>();
        readonly List<int> triangles = new List<int>();

        /// <summary>Everything from now on is put here.</summary>
        public Vector3 At = Vector3.zero;
        public Quaternion Turn = Quaternion.identity;
        public float Size = 1f;
        public Shop In(Vector3 at, Quaternion? turn = null, float size = 1f) { At = at; Turn = turn ?? Quaternion.identity; Size = size; return this; }

        public int Corners => points.Count;

        public int Corner(Vector3 p, Vector3 n, in Stuff s, float u, float v, Vector4 where)
        {
            points.Add(At + Turn * (p * Size)); normals.Add(Turn * n);
            Color c = s.Color; c.a = s.Rough;
            colors.Add(c); uv.Add(new Vector4(s.Kind, s.Metal, u, v)); own.Add(where);
            return points.Count - 1;
        }
        public int Corner(Vector3 p, Vector3 n, in Stuff s) => Corner(p, n, s, s.U, s.V, new Vector4(p.x, p.y, p.z, 0f));

        /// <summary>A triangle that is seen from where its corners look.</summary>
        public void Three(int a, int b, int c)
        {
            Vector3 n = normals[a] + normals[b] + normals[c];
            bool turned = Vector3.Dot(Vector3.Cross(points[b] - points[a], points[c] - points[a]), n) < 0f;
            triangles.Add(a); triangles.Add(turned ? c : b); triangles.Add(turned ? b : c);
        }
        public void Four(int a, int b, int c, int d) { Three(a, b, c); Three(a, c, d); }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, in Stuff s) => Four(Corner(a, n, s), Corner(b, n, s), Corner(c, n, s), Corner(d, n, s));
        /// <summary>With where each corner is on it, 0 to 1 both ways.</summary>
        public void Sheet(Vector3 corner, Vector3 across, Vector3 along, Vector3 n, in Stuff s, float wide = 1f, float high = 1f)
        {
            int A(float u, float v) { Vector3 p = corner + across * u + along * v; return Corner(p, n, s2, u * wide, v * high, p); }
            s2 = s;
            Four(A(0f, 0f), A(1f, 0f), A(1f, 1f), A(0f, 1f));
        }
        Stuff s2;

        /// <summary>A box with its edges taken off.</summary>
        public void Box(Vector3 middle, Vector3 half, in Stuff s, float bevel = 0.006f, Quaternion? turn = null)
        {
            Quaternion q = turn ?? Quaternion.identity;
            bevel = Mathf.Min(bevel, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.6f);
            Vector3 P(int i, int flat) // corner i, on its face that looks along axis flat
            {
                Vector3 v = default;
                for (int a = 0; a < 3; a++) v[a] = ((i >> a & 1) == 0 ? -1f : 1f) * (half[a] - (a == flat ? 0f : bevel));
                return v;
            }
            Vector3 Way(int i, int axis) { Vector3 v = default; v[axis] = (i >> axis & 1) == 0 ? -1f : 1f; return v; }
            var stuff = s;
            void Put(Vector3 n, params Vector3[] of)
            {
                n = q * n.normalized;
                int first = points.Count;
                foreach (var p in of) Corner(middle + q * p, n, stuff);
                Three(first, first + 1, first + 2);
                if (of.Length == 4) Three(first, first + 2, first + 3);
            }
            for (int a = 0; a < 3; a++)
            {
                int b = (a + 1) % 3, c = (a + 2) % 3;
                for (int side = 0; side < 2; side++)
                {
                    int i = side << a;
                    Put(Way(i, a), P(i, a), P(i | 1 << b, a), P(i | 1 << b | 1 << c, a), P(i | 1 << c, a));
                }
                if (bevel < 0.0005f) continue;
                for (int k = 0; k < 4; k++) // the four edges along this axis
                {
                    int i = (k & 1) << b | (k >> 1) << c, j = i | 1 << a;
                    Put(Way(i, b) + Way(i, c), P(i, b), P(j, b), P(j, c), P(i, c));
                }
            }
            if (bevel >= 0.0005f) for (int i = 0; i < 8; i++) Put(Way(i, 0) + Way(i, 1) + Way(i, 2), P(i, 0), P(i, 1), P(i, 2));
        }

        /// <summary>A round thing from one spot to another, closed at both ends.</summary>
        public void Rod(Vector3 from, Vector3 to, float r0, float r1, in Stuff s, int sides = 14, bool caps = true)
        {
            Vector3 way = (to - from).normalized, a = Vector3.Cross(way, Mathf.Abs(way.y) > 0.8f ? Vector3.right : Vector3.up).normalized, b = Vector3.Cross(way, a);
            float lean = (r0 - r1) / Mathf.Max(0.0001f, (to - from).magnitude);
            int first = points.Count;
            for (int i = 0; i <= sides; i++)
            {
                float t = i * 2f * Mathf.PI / sides;
                Vector3 o = a * Mathf.Cos(t) + b * Mathf.Sin(t), n = (o + way * lean).normalized;
                Corner(from + o * r0, n, s); Corner(to + o * r1, n, s);
            }
            for (int i = 0; i < sides; i++) { int k = first + i * 2; Four(k, k + 1, k + 3, k + 2); }
            if (!caps) return;
            for (int end = 0; end < 2; end++)
            {
                float r = end == 0 ? r0 : r1;
                if (r < 0.0005f) continue;
                Vector3 at = end == 0 ? from : to, n = end == 0 ? -way : way;
                int mid = Corner(at, n, s);
                for (int i = 0; i <= sides; i++) { float t = i * 2f * Mathf.PI / sides; Corner(at + (a * Mathf.Cos(t) + b * Mathf.Sin(t)) * r, n, s); }
                for (int i = 0; i < sides; i++) Three(mid, mid + 1 + i, mid + 2 + i);
            }
        }

        /// <summary>A tube through these spots.</summary>
        public void Pipe(float r, in Stuff s, int sides, params Vector3[] through) { for (int i = 0; i + 1 < through.Length; i++) Rod(through[i], through[i + 1], r, r, s, sides, i == 0 || i + 2 == through.Length); }

        /// <summary>Something turned on a lathe: how far from the axis at how far along it.</summary>
        public void Turned(Vector3 middle, Vector3 axis, in Stuff s, int sides, params Vector2[] shape)
        {
            Vector3 a = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.8f ? Vector3.right : Vector3.up).normalized, b = Vector3.Cross(axis, a);
            for (int k = 0; k + 1 < shape.Length; k++)
            {
                Vector2 d = shape[k + 1] - shape[k];
                Vector2 flat = new Vector2(d.y, -d.x).normalized; // out, along
                int first = points.Count;
                for (int i = 0; i <= sides; i++)
                {
                    float t = i * 2f * Mathf.PI / sides;
                    Vector3 o = a * Mathf.Cos(t) + b * Mathf.Sin(t), n = o * flat.x + axis * flat.y;
                    Corner(middle + o * shape[k].x + axis * shape[k].y, n, s); Corner(middle + o * shape[k + 1].x + axis * shape[k + 1].y, n, s);
                }
                for (int i = 0; i < sides; i++) { int j = first + i * 2; Four(j, j + 1, j + 3, j + 2); }
            }
        }

        /// <summary>A flat shape cut out of thick plate. Its outline goes round, seen from its middle; e1 and e2 are its two ways, thick is how far it goes to either side.</summary>
        public void Cut(Vector3 middle, Vector3 e1, Vector3 e2, float thick, in Stuff s, params Vector2[] outline)
        {
            Vector3 n = Vector3.Cross(e1, e2).normalized;
            Vector2 centre = Vector2.zero;
            foreach (var p in outline) centre += p / outline.Length;
            Vector3 At3(Vector2 p) => middle + e1 * p.x + e2 * p.y;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 off = n * (thick * side);
                int mid = Corner(At3(centre) + off, n * side, s);
                foreach (var p in outline) Corner(At3(p) + off, n * side, s);
                for (int i = 0; i < outline.Length; i++) Three(mid, mid + 1 + i, mid + 1 + (i + 1) % outline.Length);
            }
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 p = outline[i], q = outline[(i + 1) % outline.Length], d = q - p;
                Vector3 o = (e1 * d.y - e2 * d.x).normalized;
                if (Vector3.Dot(o, At3((p + q) * 0.5f) - At3(centre)) < 0f) o = -o;
                Quad(At3(p) - n * thick, At3(p) + n * thick, At3(q) + n * thick, At3(q) - n * thick, o, s);
            }
        }

        /// <summary>A model out of the kit. tint: 0 as it is, 1 all in that colour.</summary>
        public void Kit(string name, Vector3 at, Quaternion turn, float size = 1f, Color? tint = null, float much = 0.6f, int kind = Stuff.Plain, float seed = 0f)
        {
            var k = Scrap.Kit.Get(name);
            if (k == null) return;
            var was = (At, Turn, Size);
            Vector3 middle = At + Turn * (at * Size);
            In(middle, Turn * turn, Size * size);
            int first = points.Count;
            for (int i = 0; i < k.Points.Length; i++)
            {
                Color c = k.Colors[i];
                if (tint.HasValue) c = Color.Lerp(c, tint.Value * (0.35f + 0.65f * (c.r + c.g + c.b) / 3f), much);
                bool glows = k.Colors[i].a > 200;
                var s = kind != Stuff.Plain ? new Stuff(kind, c, 0f, 0.8f, seed, k.Points[i].y) : glows ? new Stuff(Stuff.Lamp, c, 1.6f, 1f) : new Stuff(Stuff.Plain, c, 0.1f, 0.5f);
                Corner(k.Points[i], k.Normals[i], s, s.U, s.V, k.Points[i]);
            }
            foreach (int t in k.Triangles) triangles.Add(first + t);
            (At, Turn, Size) = was;
        }

        /// <summary>For things that are seen through (ScrapAir.shader): what kind, instead of when it began.</summary>
        public int Air(Vector3 p, Vector3 n, Color c, float u, float v, int kind)
        {
            points.Add(At + Turn * (p * Size)); normals.Add(Turn * n); colors.Add(c); uv.Add(new Vector4(u, v, 0f, 0f)); own.Add(Vector4.zero); more.Add(new Vector4(kind, 0f, 0f, 0f));
            return points.Count - 1;
        }

        public void Clear() { points.Clear(); normals.Clear(); colors.Clear(); uv.Clear(); own.Clear(); more.Clear(); triangles.Clear(); In(Vector3.zero); }

        public Mesh Bake(string name, Mesh into = null)
        {
            if (into == null) into = new Mesh { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            else into.Clear();
            into.indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            into.SetVertices(points); into.SetNormals(normals); into.SetColors(colors); into.SetUVs(0, uv); into.SetUVs(1, own);
            if (more.Count > 0) into.SetUVs(2, more);
            into.SetTriangles(triangles, 0);
            into.RecalculateBounds();
            Clear();
            return into;
        }

        static Shader metal, air;
        static Shader Load(ref Shader shader, string name)
        {
            if (shader == null) shader = Resources.Load<Shader>("SpareParts/" + name);
            if (shader == null) Debug.LogError("Missing shader: Resources/SpareParts/" + name);
            return shader;
        }
        public static Material Metal() => new Material(Load(ref metal, "ScrapMetal")) { name = "Scrap metal" };
        public static Material Air(int order = 0) => new Material(Load(ref air, "ScrapAir")) { name = "Scrap air", renderQueue = 3000 + order };

        public static MeshRenderer Hang(Transform parent, string name, Mesh mesh, Material material, bool casts = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = casts || material.renderQueue < 2900;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }
    }

    /// <summary>The models from Model-Storage, packed by Art/SpareParts/kit.py.</summary>
    public sealed class Kit
    {
        public Vector3[] Points, Normals;
        public Color32[] Colors;
        public ushort[] Triangles;

        static Dictionary<string, Kit> all;

        public static Kit Get(string name)
        {
            if (all == null) Read();
            if (all.TryGetValue(name, out var k)) return k;
            Debug.LogError("Not in Resources/SpareParts/Kit: " + name);
            return null;
        }

        static void Read()
        {
            all = new Dictionary<string, Kit>();
            var file = Resources.Load<TextAsset>("SpareParts/Kit");
            if (file == null) return;
            using (var r = new BinaryReader(new MemoryStream(file.bytes)))
                for (int n = r.ReadInt32(); n > 0; n--)
                {
                    string name = new string(Array.ConvertAll(r.ReadBytes(r.ReadByte()), b => (char)b));
                    int corners = r.ReadInt32(), indices = r.ReadInt32();
                    var k = all[name] = new Kit { Points = new Vector3[corners], Normals = new Vector3[corners], Colors = new Color32[corners], Triangles = new ushort[indices] };
                    for (int i = 0; i < corners; i++)
                    {
                        k.Points[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        k.Normals[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()) / 127f;
                        r.ReadSByte();
                        k.Colors[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
                    }
                    for (int i = 0; i < indices; i++) k.Triangles[i] = r.ReadUInt16();
                }
        }
    }
}
