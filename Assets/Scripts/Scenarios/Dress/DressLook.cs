using System;
using UnityEngine;

namespace Robed
{
    /// <summary>
    /// The four robes, and the shapes of Dress Code from Resources/Dress/Models.bytes: the mannequin, what they wear and the giants round
    /// the stage. Art/Dress/bake.js makes that file.
    /// </summary>
    public static class DressLook
    {
        public sealed class Robe
        {
            public string Key, Name, Say;
            /// <summary>What shines in it, and what that runs over into. As on a screen, not as light.</summary>
            public Color Glow, Glow2;
            /// <summary>How much of a pearl's sheen is on it; how large its wearer is; how wide the trousers end.</summary>
            public float Pearl, Size, Hem;
            public bool Dark;
        }

        public static readonly Robe[] Robes =
        {
            new Robe { Key = "tiger", Name = "Tiger", Say = "Low, claws out", Glow = C(0x2dff7e), Glow2 = C(0x8dffd8), Pearl = 0.35f, Size = 0.99f, Hem = 0.075f },
            new Robe { Key = "crane", Name = "Crane", Say = "Upright, one wing raised", Glow = C(0x3fd0ff), Glow2 = C(0xd9b4ff), Pearl = 1f, Size = 1f, Hem = 0.16f },
            new Robe { Key = "serpent", Name = "Serpent", Say = "Coiled, open hands", Glow = C(0xb94dff), Glow2 = C(0x48c8ff), Pearl = 0.75f, Size = 1f, Hem = 0.075f },
            new Robe { Key = "dragon", Name = "Dragon", Say = "Tall, at ease", Glow = C(0xffab24), Glow2 = C(0xffe6a0), Pearl = 0.3f, Size = 1.06f, Hem = 0.155f, Dark = true },
        };

        static Color C(int hex) => new Color((hex >> 16) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);

        /// <summary>A colour as light: the shaders work with that, and DressFilm turns it back.</summary>
        public static Vector3 Light(Color c) { var l = c.linear; return new Vector3(l.r, l.g, l.b); }

        /// <summary>What shines on somebody. If both wear the same robe, the second one's light is the other way about.</summary>
        public static (Color, Color) Shine(int who, int robe, int other) => who == 1 && robe == other ? (Robes[robe].Glow2, Robes[robe].Glow) : (Robes[robe].Glow, Robes[robe].Glow2);

        public const int Pel = 0, Spi = 1, Che = 2, Nec = 3, Hea = 4, UaL = 5, FaL = 6, HaL = 7, UaR = 8, FaR = 9, HaR = 10, ThL = 11, ShL = 12, FoL = 13, ThR = 14, ShR = 15, FoR = 16, SwL = 17, SwR = 18, Bones = 19;

        /// <summary>Loose cloth that hangs on one bone: a net of so many squares across and down.</summary>
        public sealed class Panel
        {
            public int Across, Down, Bone;
            public bool Free;
            public float Heavy, Drag, Stiff, Shape, Lift;
            /// <summary>Its place in the picture of the cloth, and how many pieces it frays into.</summary>
            public Vector4 Uv;
            public Vector2 Cells;
            public Vector3[] Rest;
        }

        /// <summary>From the pose the shapes are made in to a bone: three rows each.</summary>
        public static readonly Vector4[] Inverse = new Vector4[Bones * 3];
        /// <summary>The mannequin, with all four hands (see DressBody.shader).</summary>
        public static Mesh Body { get; private set; }
        public static readonly Mesh[] Cut = new Mesh[4];
        public static readonly Panel[][] Loose = new Panel[4][];
        /// <summary>Points of the giants: w is whose colour, and between 0 and 1 something to tell them apart.</summary>
        public static Vector4[] Giants { get; private set; }

        public static Material Paint(string shader)
        {
            var s = Resources.Load<Shader>("Dress/" + shader);
            if (s == null) Debug.LogError("Missing shader: Resources/Dress/" + shader);
            return new Material(s) { name = shader, hideFlags = HideFlags.DontSave };
        }

        public static Texture2D Picture(string name) { var t = Resources.Load<Texture2D>("Dress/" + name); if (t == null) Debug.LogError("Missing picture: Resources/Dress/" + name); return t; }

        static byte[] b;
        static int at;
        static int Int() { at += 4; return BitConverter.ToInt32(b, at - 4); }
        static float Float() { at += 4; return BitConverter.ToSingle(b, at - 4); }
        static short Short() { at += 2; return BitConverter.ToInt16(b, at - 2); }

        public static void Load()
        {
            if (Body != null) return;
            b = Resources.Load<TextAsset>("Dress/Models").bytes;
            at = 4;
            for (int i = 0; i < Inverse.Length; i++) Inverse[i] = new Vector4(Float(), Float(), Float(), Float());
            Body = Shape("Mannequin");
            int robes = Int();
            for (int r = 0; r < robes; r++)
            {
                Cut[r] = Shape(Robes[r].Name);
                Loose[r] = new Panel[Int()];
                for (int i = 0; i < Loose[r].Length; i++)
                {
                    var p = Loose[r][i] = new Panel { Across = Int(), Down = Int(), Bone = Int(), Free = Int() > 0, Heavy = Float(), Drag = Float(), Stiff = Float(), Shape = Float(), Lift = Float() };
                    p.Uv = new Vector4(Float(), Float(), Float(), Float());
                    p.Cells = new Vector2(Float(), Float());
                    p.Rest = new Vector3[(p.Across + 1) * (p.Down + 1)];
                    for (int k = 0; k < p.Rest.Length; k++) p.Rest[k] = new Vector3(Float(), Float(), Float());
                }
            }
            Giants = new Vector4[Int()];
            for (int i = 0; i < Giants.Length; i++, at += 2) { var p = new Vector3(Short(), Short(), Short()) / 200f; Giants[i] = new Vector4(p.x, p.y, p.z, b[at] + b[at + 1] / 256f); }
            b = null;
        }

        /// <summary>uv: its place in the picture, and which hand it belongs to; uv1 and uv2: four bones, and how much it hangs on each.</summary>
        static Mesh Shape(string name)
        {
            int n = Int(), corners = Int();
            var points = new Vector3[n]; var normals = new Vector3[n]; var uv = new Vector4[n]; var bones = new Vector4[n]; var hangs = new Vector4[n]; var triangles = new int[corners];
            for (int i = 0; i < n; i++) points[i] = new Vector3(Short(), Short(), Short()) / 8192f;
            for (int i = 0; i < n; i++, at += 3) normals[i] = new Vector3((sbyte)b[at], (sbyte)b[at + 1], (sbyte)b[at + 2]) / 127f;
            for (int i = 0; i < n; i++) uv[i] = new Vector4(Short() / 32767f, Short() / 32767f, 0f, 0f);
            for (int i = 0; i < n; i++) uv[i].z = b[at++];
            for (int i = 0; i < n; i++, at += 4) bones[i] = new Vector4(b[at], b[at + 1], b[at + 2], b[at + 3]);
            for (int i = 0; i < n; i++, at += 4) { var w = new Vector4(b[at], b[at + 1], b[at + 2], b[at + 3]); hangs[i] = w * (1f / Mathf.Max(1f, w.x + w.y + w.z + w.w)); }
            for (int i = 0; i < corners; i++) triangles[i] = Int();
            var m = New(name);
            m.SetVertices(points); m.SetNormals(normals); m.SetUVs(0, uv); m.SetUVs(1, bones); m.SetUVs(2, hangs); m.SetTriangles(triangles, 0);
            m.bounds = Everywhere;
            return m;
        }

        /// <summary>Its bones, or its shader, put it anywhere.</summary>
        public static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 20000f);

        public static Mesh New(string name) => new Mesh { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };

        public static MeshRenderer Put(Transform parent, string name, Mesh mesh, Material material, bool shadows = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = shadows;
            return r;
        }
    }
}
