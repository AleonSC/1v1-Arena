using System;
using System.Collections.Generic;
using Quiet.Sim;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Quiet
{
    /// <summary>Somebody in several poses, with the same corners in each of them.</summary>
    public sealed class QuietModel
    {
        public const int Rods = 10;
        public Color32[] Greys;
        public int[] Triangles;
        /// <summary>By pose.</summary>
        public Vector3[][] At, Normals;
        /// <summary>What throws their shadow in each pose: ten rods, from and to, and how thick they are there.</summary>
        public Vector4[][] From, To;
    }

    /// <summary>The models of Quiet Please, from Resources/QuietPlease/Models.bytes, and what everything is drawn with. Art/QuietPlease/pack.py builds that and says what is in it.</summary>
    public static class QuietLook
    {
        /// <summary>Player 1 and player 2, what can be thrown, paper, and her.</summary>
        public static readonly Color[] Own = { Hex(0xff4a3d), Hex(0x4fa3ff) };
        public static readonly Color Gold = Hex(0xffc928), Paper = Hex(0xf2ead6), Her = Hex(0xfff8ea), Warm = Hex(0xfff0cc);
        /// <summary>Which word in Words.png: what the clock says at midnight, and plain white.</summary>
        public const int Dong = Sounds.Count, White = 31;

        static readonly string[] things = { "case", "messy", "table", "chair", "ladder", "globe", "clock", "bust", "cart", "desk", "book", "bell", "alarm", "stapler", "plane" };
        static readonly Dictionary<string, Mesh> all = new Dictionary<string, Mesh>();
        static readonly float[] wide = new float[Sounds.Count + 1];
        static QuietModel kid, her;

        static Color Hex(int c) => new Color((c >> 16) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);

        public static Mesh Thing(string name) { Load(); return all[name]; }
        public static QuietModel Kid { get { Load(); return kid; } }
        public static QuietModel Librarian { get { Load(); return her; } }
        /// <summary>How wide a word is for its height.</summary>
        public static float Wide(int word) { Load(); return word < wide.Length ? wide[word] : 1f; }

        public static Material Paint(string shader)
        {
            var s = Resources.Load<Shader>("QuietPlease/" + shader);
            if (s == null) Debug.LogError("Missing shader: Resources/QuietPlease/" + shader);
            return new Material(s) { name = shader, hideFlags = HideFlags.DontSave };
        }

        /// <param name="metres">How wide a sheet of print is.</param>
        /// <param name="lift">How much shows between the letters.</param>
        /// <param name="grey">How much the model's own greys count.</param>
        public static Material Print(bool bold, float metres, Color tint, float lift, float grey, float glow = 0f, string shader = "QuietPrint")
        {
            var m = Paint(shader);
            m.SetTexture("_Sheet", Resources.Load<Texture2D>(bold ? "QuietPlease/PageBold" : "QuietPlease/PageFine"));
            m.SetVector("_Tint", tint.linear);
            m.SetVector("_Look", new Vector4(1f / metres, lift, grey, glow));
            return m;
        }

        static void Load()
        {
            if (all.Count > 0 && all["case"] != null && kid != null) return;
            all.Clear();
            var b = Resources.Load<TextAsset>("QuietPlease/Models").bytes;
            int at = 0;
            int Int() { at += 4; return BitConverter.ToInt32(b, at - 4); }
            float Float() { at += 4; return BitConverter.ToSingle(b, at - 4); }
            Vector3[] Places(int n) { var v = new Vector3[n]; for (int i = 0; i < n; i++, at += 6) v[i] = new Vector3(BitConverter.ToInt16(b, at), BitConverter.ToInt16(b, at + 2), BitConverter.ToInt16(b, at + 4)) * 0.001f; return v; }
            Vector3[] Ways(int n) { var v = new Vector3[n]; for (int i = 0; i < n; i++, at += 3) v[i] = new Vector3((sbyte)b[at], (sbyte)b[at + 1], (sbyte)b[at + 2]) / 127f; return v; }
            Color32[] Greys(int n) { var v = new Color32[n]; for (int i = 0; i < n; i++, at++) v[i] = new Color32(b[at], b[at], b[at], 255); return v; }
            int[] Corners(int n) { var v = new int[n]; for (int i = 0; i < n; i++, at += 2) v[i] = BitConverter.ToUInt16(b, at); return v; }

            foreach (string name in things)
            {
                int n = Int(), corners = Int();
                var mesh = new Mesh { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                mesh.SetVertices(Places(n)); mesh.SetNormals(Ways(n)); mesh.SetColors(Greys(n)); mesh.SetTriangles(Corners(corners), 0);
                mesh.RecalculateBounds();
                mesh.UploadMeshData(false);
                all[name] = mesh;
            }
            QuietModel Person()
            {
                int n = Int(), corners = Int(), poses = Int();
                var m = new QuietModel { Greys = Greys(n), Triangles = Corners(corners), At = new Vector3[poses][], Normals = new Vector3[poses][], From = new Vector4[poses][], To = new Vector4[poses][] };
                for (int i = 0; i < poses; i++) { m.At[i] = Places(n); m.Normals[i] = Ways(n); }
                for (int i = 0; i < poses; i++)
                {
                    m.From[i] = new Vector4[QuietModel.Rods]; m.To[i] = new Vector4[QuietModel.Rods];
                    for (int k = 0; k < QuietModel.Rods; k++)
                    {
                        var v = new float[8];
                        for (int j = 0; j < 8; j++) v[j] = Float();
                        m.From[i][k] = new Vector4(v[0], v[1], v[2], v[6]); m.To[i][k] = new Vector4(v[3], v[4], v[5], v[7]);
                    }
                }
                return m;
            }
            kid = Person(); her = Person();
            for (int i = 0; i < wide.Length; i++) wide[i] = Float();
        }

        /// <summary>A box in one grey, for floors and walls.</summary>
        public static Mesh Box(float w, float h, float d, float grey)
        {
            var at = new List<Vector3>(); var ways = new List<Vector3>(); var t = new List<int>();
            foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                Vector3 u = n.y != 0f ? Vector3.forward : Vector3.up, v = Vector3.Cross(n, u);
                int k = at.Count;
                for (int i = 0; i < 4; i++) { at.Add(Vector3.Scale(n + u * ((i & 1) * 2 - 1) + v * ((i >> 1) * 2 - 1), new Vector3(w, h, d) * 0.5f)); ways.Add(n); }
                t.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 });
            }
            byte g = (byte)Mathf.RoundToInt(grey * 255f);
            var colors = new Color32[at.Count];
            for (int i = 0; i < colors.Length; i++) colors[i] = new Color32(g, g, g, 255);
            var m = new Mesh { name = "Box", hideFlags = HideFlags.DontSave };
            m.SetVertices(at); m.SetNormals(ways); m.SetColors(colors); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
