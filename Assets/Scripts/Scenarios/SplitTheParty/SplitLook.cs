using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Split
{
    /// <summary>Points, still to be put somewhere: what a mesh is made of.</summary>
    public sealed class Form
    {
        public Vector3[] At, Facing;
        public Color32[] Color;
        public int[] Turns;
        /// <summary>Only a die and a pile of coins have these.</summary>
        public Vector4[] More;
    }

    /// <summary>
    /// What Split the Party is made of. The models come out of Resources/SplitTheParty/Split.bytes (Art/SplitTheParty/pack.py says what is in it) and are painted here the way
    /// miniatures are: a base coat, a dark wash in the folds, a dry brush over the edges.
    /// </summary>
    public static class SplitLook
    {
        /// <summary>The players, and everybody else.</summary>
        public static readonly Color[] Tint = { Hex(0xff5a4a), Hex(0x59a6ff), Hex(0xe9ddc4) };
        /// <summary>What a point's alpha says, above how shiny it is.</summary>
        public const byte Wood = 210, Lit = 255;

        struct Coat { public Color Base, Wash, Brush; public float Gloss; public bool Lit; }
        static readonly Dictionary<string, Coat> paints = new Dictionary<string, Coat>();
        static readonly Coat[] team = { Of(0xc4302b, 0x3f060c, 0xec7350, 0.18f), Of(0x2f6fc4, 0x07183f, 0x9ad0ff, 0.18f), Of(0x6a6470, 0x1c1a22, 0xaaa4b0, 0.18f) };

        static Coat Of(int a, int b, int c, float gloss, bool lit = false) => new Coat { Base = Hex(a).linear, Wash = Hex(b).linear, Brush = Hex(c).linear, Gloss = gloss, Lit = lit };
        public static Color Hex(int c) => new Color((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);

        static SplitLook()
        {
            void Is(string name, int a, int b, int c, float gloss, bool lit = false) => paints[name] = Of(a, b, c, gloss, lit);
            Is("skin", 0xc98a62, 0x5e2c22, 0xf3c79f, 0.25f); Is("skin2", 0x8a5638, 0x35170f, 0xc88c62, 0.25f); Is("skin3", 0xe0ab86, 0x7a3f33, 0xffdcc0, 0.25f); Is("white", 0xe4dcc8, 0x6f6552, 0xfffaf0, 0.2f);
            Is("ink", 0x0c0b0d, 0x000000, 0x1c1a20, 0.6f); Is("hair1", 0xa5521f, 0x3a1508, 0xe29a4a, 0.2f); Is("hair2", 0xe0b45c, 0x6b4215, 0xfff0b0, 0.2f); Is("beard", 0xc9ccd0, 0x5d6470, 0xffffff, 0.15f);
            Is("steel", 0x8d98a5, 0x1f2530, 0xeef4fa, 0.72f); Is("blade", 0xb9c4ce, 0x39424f, 0xffffff, 0.8f); Is("iron", 0x4a4d55, 0x121318, 0x9aa0aa, 0.6f); Is("rust", 0x8a5a3c, 0x2a120c, 0xd59a6a, 0.5f);
            Is("gold", 0xd9a02c, 0x5b2c08, 0xfff0a0, 0.78f); Is("leather", 0x7a4a2a, 0x26110a, 0xb98455, 0.3f); Is("dark", 0x3a2a28, 0x0e0808, 0x7a5c50, 0.3f); Is("night", 0x2f3350, 0x0a0a1a, 0x6f78a8, 0.15f);
            Is("sack", 0xa08a5e, 0x40301a, 0xd8c698, 0.1f); Is("robe", 0x5a3f86, 0x1c0f38, 0xa48bd0, 0.15f); Is("moss", 0x5c6e36, 0x1a220e, 0xa3b56a, 0.15f); Is("wood", 0x7d5330, 0x2a150a, 0xbf8f5a, 0.2f);
            Is("ember", 0xff9a2e, 0xd8430c, 0xfff0a8, 0.3f, true); Is("string", 0xd9cfb8, 0x8a7d60, 0xffffff, 0.1f); Is("ferret", 0xc48d54, 0x4f2a12, 0xf3d6a4, 0.2f); Is("goblin", 0x6f9440, 0x23360f, 0xbcd878, 0.25f);
            Is("yellow", 0xffd23a, 0xb36a06, 0xfff6b0, 0.5f); Is("rag", 0x7b4038, 0x260e0c, 0xb97a68, 0.1f); Is("bone", 0xd9cca6, 0x5c4726, 0xfff8dc, 0.15f); Is("soul", 0x59f2c8, 0x1a9a86, 0xd8fff2, 0.3f, true);
            Is("chest", 0x86512a, 0x2b1207, 0xcf9358, 0.25f); Is("gum", 0xa02f48, 0x3a0a18, 0xe2788a, 0.6f); Is("tongue", 0xd4566e, 0x6a1530, 0xffa9b4, 0.7f); Is("ruby", 0xd2163a, 0x4d0214, 0xff8f9f, 0.95f);
            Is("emerald", 0x17a35c, 0x033a20, 0x8ff0bc, 0.95f); Is("scale", 0xa3271f, 0x2c0608, 0xf0884a, 0.4f); Is("scale2", 0x7a1a18, 0x2c0608, 0xd0603a, 0.4f); Is("wing", 0xc0562c, 0x45100c, 0xf6b06a, 0.25f);
            Is("horn", 0xd8c08c, 0x4a2f18, 0xfff4d0, 0.35f); Is("eye", 0xffe14a, 0xf08a10, 0xffffff, 0.7f, true); Is("cask", 0x94602f, 0x30170a, 0xd4a064, 0.25f); Is("danger", 0xe8dcc0, 0x8a3a20, 0xffffff, 0.1f);
            Is("coal", 0xff6a1c, 0x6a1206, 0xffd070, 0.1f, true); Is("stone", 0x8b8880, 0x2b2930, 0xd2cdbf, 0.12f); Is("wax", 0xefe2bd, 0xa8834a, 0xfffbe8, 0.45f);
        }

        // ------------------------------------------------------------ models

        sealed class Part { public string Paint; public Vector3[] At, Facing; public byte[] Open, Edge; public int[] Turns; }
        static Dictionary<string, Part[]> models;
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

        static void Load()
        {
            if (models != null) return;
            models = new Dictionary<string, Part[]>();
            var all = Resources.Load<TextAsset>("SplitTheParty/Split").bytes;
            int at = 4;
            int Int() { at += 4; return BitConverter.ToInt32(all, at - 4); }
            string Word() { int n = all[at]; at += 1 + n; return System.Text.Encoding.ASCII.GetString(all, at - n, n); }
            for (int left = BitConverter.ToInt32(all, 0); left > 0; left--)
            {
                string name = Word();
                float size = BitConverter.ToSingle(all, at);
                at += 4;
                var parts = models[name] = new Part[Int()];
                for (int k = 0; k < parts.Length; k++)
                {
                    var p = parts[k] = new Part { Paint = Word() };
                    int n = Int();
                    p.Turns = new int[Int()]; p.At = new Vector3[n]; p.Facing = new Vector3[n]; p.Open = new byte[n]; p.Edge = new byte[n];
                    for (int i = 0; i < n; i++, at += 6) p.At[i] = new Vector3(BitConverter.ToInt16(all, at), BitConverter.ToInt16(all, at + 2), BitConverter.ToInt16(all, at + 4)) * size;
                    for (int i = 0; i < n; i++, at += 4) { p.Facing[i] = new Vector3((sbyte)all[at], (sbyte)all[at + 1], (sbyte)all[at + 2]).normalized; p.Open[i] = all[at + 3]; }
                    for (int i = 0; i < n; i++) p.Edge[i] = all[at++];
                    bool big = n >= 65536;
                    for (int i = 0; i < p.Turns.Length; i++) { p.Turns[i] = big ? BitConverter.ToInt32(all, at) : BitConverter.ToUInt16(all, at); at += big ? 4 : 2; }
                }
            }
        }

        /// <summary>A model as it is painted for a side. stone: what the room's stone looks like, or null.</summary>
        public static Form Painted(string name, int side = 2, Sim.Room stone = null)
        {
            Load();
            var parts = models[name];
            int n = 0, m = 0;
            foreach (var p in parts) { n += p.At.Length; m += p.Turns.Length; }
            var f = new Form { At = new Vector3[n], Facing = new Vector3[n], Color = new Color32[n], Turns = new int[m] };
            n = m = 0;
            foreach (var p in parts)
            {
                var coat = p.Paint == "team" ? team[side] : p.Paint == "stone" && stone != null ? Of(stone.Stone, stone.Dark, stone.Edge, 0.12f) : paints[p.Paint];
                byte gloss = coat.Lit ? Lit : (byte)(coat.Gloss * 200f);
                for (int i = 0; i < p.At.Length; i++)
                {
                    float open = p.Open[i] / 255f, up = p.Facing[i].y;
                    var c = Color.Lerp(coat.Wash, coat.Base, (open - 0.2f) * 1.42f);
                    c = Color.Lerp(c, coat.Brush, Mathf.Clamp01((p.Edge[i] / 255f - 0.13f) * 2.6f) * (0.3f + 0.7f * open) * (0.66f + 0.34f * up) * 0.85f);
                    if (up > 0f) c = Color.Lerp(c, coat.Brush, up * up * 0.13f * open);
                    f.At[n + i] = p.At[i]; f.Facing[n + i] = p.Facing[i]; f.Color[n + i] = Shown(c, gloss);
                }
                for (int i = 0; i < p.Turns.Length; i++) f.Turns[m + i] = n + p.Turns[i];
                n += p.At.Length; m += p.Turns.Length;
            }
            return f;
        }

        static float Bright(float v) => v <= 0.0031308f ? v * 12.92f : 1.055f * Mathf.Pow(v, 1f / 2.4f) - 0.055f;
        static Color32 Shown(Color c, byte a) => new Color32((byte)(Bright(c.r) * 255f + 0.5f), (byte)(Bright(c.g) * 255f + 0.5f), (byte)(Bright(c.b) * 255f + 0.5f), a);

        public static Mesh Shape(string name, int side = 2, Sim.Room stone = null) => Kept(name + side + stone?.Name, () => Painted(name, side, stone));

        /// <summary>A mesh that is made once and stays.</summary>
        public static Mesh Kept(string key, Func<Form> make)
        {
            if (meshes.TryGetValue(key, out var m) && m != null) return m;
            return meshes[key] = Made(make(), key);
        }

        public static Mesh Made(Form f, string name)
        {
            var mesh = new Mesh { name = "Split " + name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (f.At.Length >= 65536) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(f.At); mesh.SetNormals(f.Facing); mesh.SetColors(f.Color);
            if (f.More != null) mesh.SetUVs(0, f.More);
            mesh.SetTriangles(f.Turns, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        // ------------------------------------------------------------ what they are drawn with

        static Material table;
        static Texture2D digits;
        static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();

        static Shader Get(string name)
        {
            var shader = Resources.Load<Shader>("SplitTheParty/" + name);
            if (shader == null) Debug.LogError("Missing shader: Resources/SplitTheParty/" + name);
            return shader;
        }

        /// <summary>For everything solid.</summary>
        public static Material Table => table != null ? table : table = new Material(Get("SplitTable")) { name = "Split table", hideFlags = HideFlags.DontUnloadUnusedAsset };

        /// <summary>For one kind of thing one can see through: see SplitGlow.shader. Whoever makes one keeps it.</summary>
        public static Material Glow(int kind, int queue, float pull = 0f)
        {
            var m = new Material(Get("SplitGlow")) { name = "Split glow", hideFlags = HideFlags.DontUnloadUnusedAsset, renderQueue = 3000 + queue };
            m.SetFloat("_Kind", kind); m.SetFloat("_Pull", pull); m.SetFloat("_Cull", kind == 6 ? 2f : 0f);
            return m;
        }

        /// <summary>The numbers on a die.</summary>
        public static Texture2D Digits
        {
            get
            {
                if (digits != null) return digits;
                var all = Resources.Load<TextAsset>("SplitTheParty/Digits").bytes;
                var px = new Color32[all.Length];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(all[i], all[i], all[i], 255);
                digits = new Texture2D(640, 512, TextureFormat.RGBA32, true, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
                digits.SetPixels32(px);
                digits.Apply(true);
                return digits;
            }
        }

        static Texture2D Picture(string name)
        {
            if (pictures.TryGetValue(name, out var t) && t != null) return t;
            return pictures[name] = Resources.Load<Texture2D>("SplitTheParty/" + name);
        }
        public static Texture2D Face(Sim.Kind kind, int side) => Picture("Faces/" + kind.ToString().ToLowerInvariant() + side);
        public static Texture2D Icon(Sim.Act act) => Picture("Icons/" + act.ToString().ToLowerInvariant());
    }

    /// <summary>Puts forms together into one, and makes the simple ones.</summary>
    public sealed class Clay
    {
        readonly List<Vector3> at = new List<Vector3>(), facing = new List<Vector3>();
        readonly List<Color32> color = new List<Color32>();
        readonly List<Vector4> more = new List<Vector4>();
        readonly List<int> turns = new List<int>();
        bool uses;
        /// <summary>What is made from now on is this, and so shiny.</summary>
        public Color32 Paint = new Color32(255, 255, 255, 0);
        /// <summary>Everything that is made from now on goes here.</summary>
        public Matrix4x4 Place = Matrix4x4.identity;
        Vector4 extra;
        public Vector4 Extra { set { extra = value; uses = true; } }

        public static Color32 Tinted(int hex, float gloss) { Color32 c = SplitLook.Hex(hex); c.a = (byte)(gloss * 200f); return c; }

        public Form Form => new Form { At = at.ToArray(), Facing = facing.ToArray(), Color = color.ToArray(), Turns = turns.ToArray(), More = uses ? more.ToArray() : null };

        int Point(Vector3 p, Vector3 n, Vector4? m = null)
        {
            at.Add(Place.MultiplyPoint3x4(p)); facing.Add(Turned(n)); color.Add(Paint); more.Add(m ?? extra);
            return at.Count - 1;
        }
        Vector3 Turned(Vector3 n)
        {
            // Right for things that are stretched too, as long as it is along their own axes
            Vector3 x = Place.MultiplyVector(Vector3.right), y = Place.MultiplyVector(Vector3.up), z = Place.MultiplyVector(Vector3.forward);
            return (x * (n.x / x.sqrMagnitude) + y * (n.y / y.sqrMagnitude) + z * (n.z / z.sqrMagnitude)).normalized;
        }
        void Turn(int a, int b, int c) { turns.Add(a); turns.Add(b); turns.Add(c); }
        void Four(int a, int b, int c, int d) { Turn(a, b, c); Turn(a, c, d); }

        /// <summary>A whole form, as bright as this.</summary>
        public void Add(Form f, Matrix4x4 where, float bright = 1f)
        {
            int first = at.Count;
            var old = Place; Place = where;
            float k = Mathf.Pow(bright, 1f / 2.2f);
            for (int i = 0; i < f.At.Length; i++)
            {
                var c = f.Color[i];
                at.Add(where.MultiplyPoint3x4(f.At[i])); facing.Add(Turned(f.Facing[i])); more.Add(extra);
                color.Add(bright == 1f ? c : new Color32((byte)Mathf.Min(255f, c.r * k), (byte)Mathf.Min(255f, c.g * k), (byte)Mathf.Min(255f, c.b * k), c.a));
            }
            foreach (int t in f.Turns) turns.Add(first + t);
            Place = old;
        }

        /// <summary>Round, and standing: r0 at the bottom, r1 at the top.</summary>
        public void Tube(float r0, float r1, float y0, float y1, int sides)
        {
            float lean = (r0 - r1) / Mathf.Max(0.0001f, y1 - y0);
            int first = at.Count, n = sides + 1;
            for (int i = 0; i < n; i++)
            {
                float a = i * 2f * Mathf.PI / sides, x = Mathf.Cos(a), z = Mathf.Sin(a);
                Point(new Vector3(x * r0, y0, z * r0), new Vector3(x, lean, z).normalized);
                Point(new Vector3(x * r1, y1, z * r1), new Vector3(x, lean, z).normalized);
                if (i > 0) { int k = first + i * 2; Four(k - 2, k - 1, k + 1, k); }
            }
            Disc(r1, y1, sides, false);
            Disc(r0, y0, sides, true);
        }
        public void Disc(float r, float y, int sides, bool down)
        {
            if (r <= 0f) return;
            var up = down ? Vector3.down : Vector3.up;
            int middle = Point(new Vector3(0f, y, 0f), up);
            for (int i = 0; i <= sides; i++)
            {
                float a = i * 2f * Mathf.PI / sides;
                int k = Point(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), up);
                if (i > 0) { if (down) Turn(middle, k - 1, k); else Turn(middle, k, k - 1); }
            }
        }
        /// <summary>A ring lying on the floor, or part of one. thick: half of how thick it is.</summary>
        public void Hoop(float r, float thick, int round, int sides, float arc = 2f * Mathf.PI)
        {
            int first = at.Count, n = sides + 1;
            for (int i = 0; i <= round; i++) for (int k = 0; k <= sides; k++)
            {
                float a = i * arc / round, b = k * 2f * Mathf.PI / sides;
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var nor = way * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                Point(way * r + nor * thick, nor);
                if (i > 0 && k > 0) { int p = first + i * n + k; Four(p - n - 1, p - n, p, p - 1); }
            }
        }
        public void Ball(int round, int high)
        {
            int first = at.Count, n = round + 1;
            for (int k = 0; k <= high; k++) for (int i = 0; i <= round; i++)
            {
                float a = i * 2f * Mathf.PI / round, b = k * Mathf.PI / high;
                var p = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a));
                Point(p, p);
                if (i > 0 && k > 0) { int q = first + k * n + i; Four(q - n - 1, q - n, q, q - 1); }
            }
        }
        /// <summary>A flat piece in x and y, seen from both sides; bend says where each of its points is.</summary>
        public void Sheet(float wide, float high, int nx, int ny, Func<Vector3, Vector3> bend)
        {
            foreach (int back in new[] { 0, 1 })
            {
                int first = at.Count, n = nx + 1;
                Vector3 P(float i, float k) => bend(new Vector3((i / nx - 0.5f) * wide, (k / ny - 0.5f) * high, 0f));
                for (int k = 0; k <= ny; k++) for (int i = 0; i <= nx; i++)
                {
                    var nor = Vector3.Cross(P(i, k + 0.1f) - P(i, k - 0.1f), P(i + 0.1f, k) - P(i - 0.1f, k)).normalized; // towards -z
                    Point(P(i, k), back == 0 ? nor : -nor);
                    if (i > 0 && k > 0) { int q = first + k * n + i; if (back == 0) Four(q - n - 1, q - 1, q, q - n); else Four(q - n - 1, q - n, q, q - 1); }
                }
            }
        }
        /// <summary>A box round the middle, in pieces so that it can wobble.</summary>
        public void Box(float size, int parts)
        {
            foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                Vector3 a = new Vector3(n.y, n.z, n.x), b = Vector3.Cross(n, a);
                int first = at.Count, w = parts + 1;
                for (int k = 0; k <= parts; k++) for (int i = 0; i <= parts; i++)
                {
                    Point((n + a * (i * 2f / parts - 1f) + b * (k * 2f / parts - 1f)) * (size / 2f), n);
                    if (i > 0 && k > 0) { int q = first + k * w + i; Four(q - w - 1, q - w, q, q - 1); }
                }
            }
        }

        // ------------------------------------------------------------ a die with twenty sides

        static readonly Quaternion[] faces = new Quaternion[20];
        static Form die;
        /// <summary>How a die is turned when this number lies along z, and the right way up.</summary>
        public static Quaternion Shows(int number) { Die(); return Quaternion.Inverse(faces[number - 1]); }
        public static Form Die()
        {
            if (die != null) return die;
            const float R = 0.72f;
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var p = new List<Vector3>();
            foreach (float a in new[] { -1f, 1f }) foreach (float b in new[] { -t, t }) { p.Add(new Vector3(a, b, 0f)); p.Add(new Vector3(0f, a, b)); p.Add(new Vector3(b, 0f, a)); }
            for (int i = 0; i < 12; i++) p[i] = p[i].normalized * R;
            float side = float.MaxValue;
            for (int i = 1; i < 12; i++) side = Mathf.Min(side, (p[i] - p[0]).magnitude);
            bool Near(Vector3 a, Vector3 b) => (a - b).magnitude < side * 1.1f;
            var clay = new Clay();
            int n = 0;
            for (int a = 0; a < 12; a++) for (int b = a + 1; b < 12; b++) for (int c = b + 1; c < 12; c++)
            {
                if (!Near(p[a], p[b]) || !Near(p[b], p[c]) || !Near(p[a], p[c])) continue;
                Vector3 middle = (p[a] + p[b] + p[c]) / 3f, nor = middle.normalized, up = (p[a] - middle).normalized, right = Vector3.Cross(nor, up);
                faces[n] = Quaternion.LookRotation(nor, up);
                Vector4 Uv(Vector3 q) { var e = (q - middle) * (59f / (p[a] - middle).magnitude); return new Vector4((n % 5 * 128 + 64 + Vector3.Dot(e, right)) / 640f, 1f - (n / 5 * 128 + 75 - Vector3.Dot(e, up)) / 512f, 0f, 0f); }
                int k = clay.Point(p[a], nor, Uv(p[a]));
                bool turned = Vector3.Dot(Vector3.Cross(p[b] - p[a], p[c] - p[a]), nor) < 0f;
                int other = turned ? c : b, last = turned ? b : c;
                clay.Point(p[other], nor, Uv(p[other])); clay.Point(p[last], nor, Uv(p[last]));
                clay.Turn(k, k + 1, k + 2);
                n++;
            }
            clay.uses = true;
            return die = clay.Form;
        }
    }

    /// <summary>One thing that is drawn.</summary>
    public sealed class Piece
    {
        public readonly Transform At;
        public readonly MeshRenderer Body;
        readonly MeshFilter shape;
        MaterialPropertyBlock block;
        bool shown = true;

        public Piece(Transform parent, Mesh mesh, Material look = null, string name = null)
        {
            var go = new GameObject(name ?? mesh.name);
            At = go.transform;
            At.SetParent(parent, false);
            shape = go.AddComponent<MeshFilter>();
            shape.sharedMesh = mesh;
            Body = go.AddComponent<MeshRenderer>();
            Body.sharedMaterial = look != null ? look : SplitLook.Table;
            Body.shadowCastingMode = look == null ? ShadowCastingMode.On : ShadowCastingMode.Off;
            Body.receiveShadows = look == null;
            Body.lightProbeUsage = LightProbeUsage.Off;
            Body.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
        public bool Shown { get => shown; set { if (shown != value) At.gameObject.SetActive(shown = value); } }
        public Mesh Mesh { set { if (shape.sharedMesh != value) shape.sharedMesh = value; } }
        public Piece Put(Vector3 at, Quaternion turn, float size = 1f) { At.localPosition = at; At.localRotation = turn; At.localScale = Vector3.one * size; return this; }
        public void Set(int what, Vector4 v) { block ??= new MaterialPropertyBlock(); block.SetVector(what, v); Body.SetPropertyBlock(block); }
        public void Away() => UnityEngine.Object.Destroy(At.gameObject);
    }
}
