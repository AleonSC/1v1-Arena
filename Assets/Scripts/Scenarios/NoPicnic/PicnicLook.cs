using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Picnic
{
    /// <summary>A model as numbers too, for what is put together anew all the time.</summary>
    public sealed class PicnicModel
    {
        public Vector3[] At, Normals;
        public Color32[] Colors;
        public Vector2[] Swing;
        public int[] Triangles;
        public Mesh Mesh;
    }

    /// <summary>The models of No Picnic, from Resources/NoPicnic/Models.bytes (Art/NoPicnic/bake.js makes that, and says what is in it), and its colours.</summary>
    public static class PicnicLook
    {
        public static readonly Color Cloth = Hex(0xfbf3e0), Ink = Hex(0x54443b), Dim = Hex(0x7d6754), Red = Hex(0xc8604e), Blue = Hex(0x5f86b5), Gold = Hex(0xe8bb62), Card = Hex(0xead9b4), Leaf = Hex(0xd9e0c0), Green = Hex(0x3d7a2c);
        /// <summary>On the lawn and on the HUD.</summary>
        public static readonly Color[] Team = { Hex(0xd8412f), Hex(0x2f6fc4) }, Label = { Red, Blue };
        public static readonly Color Nobody = Hex(0xd9c79a);

        static readonly Dictionary<string, PicnicModel> all = new Dictionary<string, PicnicModel>();
        static readonly Dictionary<string, Texture2D> cards = new Dictionary<string, Texture2D>();

        public static Color Hex(int c) => new Color((c >> 16) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);

        public static PicnicModel Model(string name) { Load(); return all[name]; }
        public static Mesh Mesh(string name) => Model(name).Mesh;
        /// <summary>The small picture of a Tool, a Pest or the Sandwich.</summary>
        public static Texture2D Picture(string name)
        {
            if (!cards.TryGetValue(name, out var t) || t == null) cards[name] = t = Resources.Load<Texture2D>("NoPicnic/Cards/" + name);
            return t;
        }

        public static Material Paint(string shader)
        {
            var s = Resources.Load<Shader>("NoPicnic/" + shader);
            if (s == null) Debug.LogError("Missing shader: Resources/NoPicnic/" + shader);
            return new Material(s) { name = shader, hideFlags = HideFlags.DontSave };
        }

        static void Load()
        {
            if (all.Count > 0 && all["hill"].Mesh != null) return;
            all.Clear();
            var b = Resources.Load<TextAsset>("NoPicnic/Models").bytes;
            int at = 0;
            int Int() { at += 4; return BitConverter.ToInt32(b, at - 4); }
            for (int left = Int(); left > 0; left--)
            {
                string name = System.Text.Encoding.ASCII.GetString(b, at + 1, b[at]);
                at += 1 + b[at];
                int n = Int(), corners = Int();
                var m = new PicnicModel { At = new Vector3[n], Normals = new Vector3[n], Colors = new Color32[n], Swing = new Vector2[n], Triangles = new int[corners] };
                for (int i = 0; i < n; i++, at += 15)
                {
                    m.At[i] = new Vector3(BitConverter.ToInt16(b, at), BitConverter.ToInt16(b, at + 2), BitConverter.ToInt16(b, at + 4)) * 0.0005f;
                    m.Normals[i] = new Vector3((sbyte)b[at + 6], (sbyte)b[at + 7], (sbyte)b[at + 8]) / 127f;
                    m.Colors[i] = new Color32(b[at + 9], b[at + 10], b[at + 11], b[at + 12]);
                    m.Swing[i] = new Vector2(b[at + 13] / 255f, b[at + 14] == 255 ? -1f : b[at + 14] / 254f * 16f);
                }
                for (int i = 0; i < corners; i++, at += 2) m.Triangles[i] = BitConverter.ToUInt16(b, at);
                m.Mesh = new Mesh { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                m.Mesh.SetVertices(m.At); m.Mesh.SetNormals(m.Normals); m.Mesh.SetColors(m.Colors); m.Mesh.SetUVs(0, new List<Vector2>(m.Swing)); m.Mesh.SetTriangles(m.Triangles, 0);
                m.Mesh.RecalculateBounds();
                all[name] = m;
            }
        }
    }

    /// <summary>Many small things in one mesh that is put together anew whenever one of them has moved.</summary>
    public sealed class PicnicHeap
    {
        readonly List<Vector3> at = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> triangles = new List<int>();
        readonly Mesh mesh;
        readonly MeshRenderer draws;

        public PicnicHeap(Transform world, string name, Material material, bool casts)
        {
            var go = new GameObject(name);
            go.transform.SetParent(world, false);
            mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            draws = PicnicView.Dress(go, material, casts);
        }

        /// <summary>A mesh can hold no more than this.</summary>
        public bool Full => at.Count > 60000;

        public void Begin() { at.Clear(); normals.Clear(); colors.Clear(); triangles.Clear(); }

        public void Add(PicnicModel m, Vector3 where, Quaternion turn, Vector3 scale, Color color)
        {
            if (Full) return;
            int first = at.Count;
            Color32 c = color;
            c.a = 0; // it is nobody's
            for (int i = 0; i < m.At.Length; i++) { at.Add(where + turn * Vector3.Scale(m.At[i], scale)); normals.Add(turn * m.Normals[i]); colors.Add(c); }
            foreach (int t in m.Triangles) triangles.Add(first + t);
        }

        /// <summary>Four corners, one after the other.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            int first = at.Count;
            at.Add(a); at.Add(b); at.Add(c); at.Add(d);
            for (int i = 0; i < 4; i++) { normals.Add(Vector3.up); colors.Add(color); }
            triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2); triangles.Add(first); triangles.Add(first + 2); triangles.Add(first + 3);
        }

        /// <summary>A round stain that lies flat.</summary>
        public void Disc(Vector3 middle, float wide, float high, Color color)
        {
            const int n = 18;
            int first = at.Count;
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; at.Add(middle + new Vector3(Mathf.Cos(a) * wide, 0f, Mathf.Sin(a) * high)); normals.Add(Vector3.up); colors.Add(color); }
            for (int i = 2; i < n; i++) { triangles.Add(first); triangles.Add(first + i); triangles.Add(first + i - 1); }
        }

        public void End()
        {
            mesh.Clear();
            draws.enabled = at.Count > 0;
            if (at.Count == 0) return;
            mesh.SetVertices(at); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        public void Close() => Object.Destroy(mesh);
    }
}
