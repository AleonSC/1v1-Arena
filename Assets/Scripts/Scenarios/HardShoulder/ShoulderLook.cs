using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shoulder
{
    /// <summary>A model by its corners. How: rough, metal, varnish, dirt. More: how it glows, the car's own paint, how far up a back, fed by the battery.</summary>
    public sealed class ShoulderPiece
    {
        public Vector3[] At, Normals;
        public Color32[] Colors;
        public Vector4[] How, More;
        public int[] Triangles;
        Mesh mesh;

        public Mesh Mesh
        {
            get
            {
                if (mesh != null) return mesh;
                mesh = new Mesh { name = "Hard Shoulder", hideFlags = HideFlags.DontUnloadUnusedAsset, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(At); mesh.SetNormals(Normals); mesh.SetColors(Colors); mesh.SetUVs(0, How); mesh.SetUVs(1, More); mesh.SetTriangles(Triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }

    /// <summary>
    /// The models of Hard Shoulder, from Resources/HardShoulder/Models.bytes (Art/HardShoulder/pack.py makes it and says what is in it), and what
    /// they are drawn with. It looks like one of two films, a summer blockbuster or a night of neon and rain: see Shoulder.cginc.
    /// </summary>
    public static class ShoulderLook
    {
        public const int Spine = 0, ChestAt = 1, Neck = 2, Head = 3, ArmL = 4, HandL = 6, FootL = 8;
        /// <summary>The driver's and the assassin's: lettering and marks.</summary>
        public static readonly Color[] Own = { new Color(0.29f, 0.64f, 1f), new Color(1f, 0.29f, 0.24f) };
        public static readonly string[] Names = { "The driver", "The assassin" };

        static readonly Dictionary<string, ShoulderPiece> pieces = new Dictionary<string, ShoulderPiece>();
        static readonly Vector3[] joints = new Vector3[20];
        static Texture2D noise;

        /// <summary>Seen from the hips. who: 0 the driver, 1 the assassin.</summary>
        public static Vector3 Joint(int who, int joint) { Load(); return joints[who * 10 + joint]; }
        public static ShoulderPiece Piece(string name) { Load(); return pieces[name]; }

        static void Load()
        {
            if (pieces.Count > 0) return;
            var b = Resources.Load<TextAsset>("HardShoulder/Models").bytes;
            int at = 0;
            int Int() { at += 4; return BitConverter.ToInt32(b, at - 4); }
            float Float() { at += 4; return BitConverter.ToSingle(b, at - 4); }
            Vector4[] Fours(int n) { var v = new Vector4[n]; for (int i = 0; i < n; i++, at += 4) v[i] = new Vector4(b[at] / 255f, b[at + 1] / 255f, b[at + 2] / 255f, b[at + 3] / 255f); return v; }
            int all = Int();
            for (int i = 0; i < all; i++) joints[i] = new Vector3(Float(), Float(), Float());
            for (int left = Int(); left > 0; left--)
            {
                int letters = b[at++];
                string name = System.Text.Encoding.ASCII.GetString(b, at, letters);
                at += letters;
                int n = Int(), corners = Int();
                float step = Float();
                var p = new ShoulderPiece { At = new Vector3[n], Normals = new Vector3[n], Colors = new Color32[n], Triangles = new int[corners] };
                for (int i = 0; i < n; i++, at += 6) p.At[i] = new Vector3(BitConverter.ToInt16(b, at), BitConverter.ToInt16(b, at + 2), BitConverter.ToInt16(b, at + 4)) * step;
                for (int i = 0; i < n; i++, at += 3) p.Normals[i] = new Vector3((sbyte)b[at], (sbyte)b[at + 1], (sbyte)b[at + 2]) / 127f;
                for (int i = 0; i < n; i++, at += 4) p.Colors[i] = new Color32(b[at], b[at + 1], b[at + 2], b[at + 3]);
                p.How = Fours(n); p.More = Fours(n);
                for (int i = 0; i < corners; i++, at += 4) p.Triangles[i] = BitConverter.ToInt32(b, at);
                pieces[name] = p;
            }
        }

        public static Material Paint(string shader)
        {
            var s = Resources.Load<Shader>("HardShoulder/" + shader);
            if (s == null) Debug.LogError("Missing shader: Resources/HardShoulder/" + shader);
            return new Material(s) { name = shader, hideFlags = HideFlags.DontSave };
        }

        public static MeshRenderer Put(Transform parent, string name, Mesh mesh, Material material, bool casts = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }

        // ---------------------------------------------------------------- noise

        /// <summary>Four sorts of noise that repeat, from large to fine. All of them lie round 0.5.</summary>
        public static Texture2D Noise()
        {
            if (noise != null) return noise;
            const int size = 256;
            var px = new Color32[size * size];
            var random = new System.Random(11);
            for (int c = 0; c < 4; c++)
            {
                var sum = new float[size * size];
                int cells = new[] { 4, 8, 32, 16 }[c];
                for (float much = 1f; cells <= 128; cells *= 2, much *= 0.52f)
                {
                    var g = new Vector2[cells * cells];
                    for (int i = 0; i < g.Length; i++) { double a = random.NextDouble() * Math.PI * 2; g[i] = new Vector2((float)Math.Cos(a), (float)Math.Sin(a)); }
                    for (int y = 0; y < size; y++)
                    {
                        float v = (y + 0.5f) * cells / size; int y0 = (int)v; v -= y0; int y1 = (y0 + 1) % cells;
                        float sv = v * v * v * (v * (v * 6f - 15f) + 10f);
                        for (int x = 0; x < size; x++)
                        {
                            float u = (x + 0.5f) * cells / size; int x0 = (int)u; u -= x0; int x1 = (x0 + 1) % cells;
                            float su = u * u * u * (u * (u * 6f - 15f) + 10f);
                            Vector2 a = g[y0 * cells + x0], b = g[y0 * cells + x1], d = g[y1 * cells + x0], e = g[y1 * cells + x1];
                            float low = a.x * u + a.y * v, lowR = b.x * (u - 1f) + b.y * v, high = d.x * u + d.y * (v - 1f), highR = e.x * (u - 1f) + e.y * (v - 1f);
                            low += (lowR - low) * su; high += (highR - high) * su;
                            sum[y * size + x] += (low + (high - low) * sv) * much;
                        }
                    }
                }
                double square = 0;
                foreach (float v in sum) square += v * v;
                float k = 0.155f / (float)Math.Sqrt(square / sum.Length);
                for (int i = 0; i < sum.Length; i++)
                {
                    byte v = (byte)Mathf.Clamp(Mathf.RoundToInt((0.5f + sum[i] * k) * 255f), 0, 255);
                    if (c == 0) px[i].r = v; else if (c == 1) px[i].g = v; else if (c == 2) px[i].b = v; else px[i].a = v;
                }
            }
            noise = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { name = "Hard Shoulder noise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 6, hideFlags = HideFlags.DontUnloadUnusedAsset };
            noise.SetPixels32(px); noise.Apply(true, true);
            return noise;
        }
    }

    /// <summary>Puts pieces and boxes together into one mesh.</summary>
    public sealed class ShoulderHeap
    {
        readonly List<Vector3> at = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<Vector4> how = new List<Vector4>(), more = new List<Vector4>();
        readonly List<int> triangles = new List<int>();

        public void Add(ShoulderPiece p, Vector3 where, Quaternion turn, float size = 1f)
        {
            int n = at.Count;
            foreach (var v in p.At) at.Add(where + turn * (v * size));
            foreach (var v in p.Normals) normals.Add(turn * v);
            colors.AddRange(p.Colors); how.AddRange(p.How); more.AddRange(p.More);
            foreach (int t in p.Triangles) triangles.Add(n + t);
        }

        /// <summary>Four corners, seen from where they go round clockwise.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color32 color, Vector4 ua, Vector4 ub, Vector4 uc, Vector4 ud, Vector4 more_ = default)
        {
            int n = at.Count;
            at.Add(a); at.Add(b); at.Add(c); at.Add(d); how.Add(ua); how.Add(ub); how.Add(uc); how.Add(ud);
            for (int i = 0; i < 4; i++) { normals.Add(normal); colors.Add(color); more.Add(more_); }
            triangles.Add(n); triangles.Add(n + 1); triangles.Add(n + 2); triangles.Add(n); triangles.Add(n + 2); triangles.Add(n + 3);
        }

        public Mesh Mesh(string name)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(at); m.SetNormals(normals); m.SetColors(colors); m.SetUVs(0, how); m.SetUVs(1, more); m.SetTriangles(triangles, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
