using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Standing
{
    /// <summary>
    /// The models of Last Two Standing, from Resources/LastTwoStanding/Models.bytes, and what they are drawn with. Art/LastTwoStanding/pack.py makes that
    /// file and says what is in it.
    ///
    /// The mockup's world was right-handed: z ran the other way. The models, the street and the soldiers' poses are still worked out there
    /// ("over there" below), and turned round at the very end: z times -1, and triangles the other way about.
    /// </summary>
    public static class StandingLook
    {
        /// <summary>What things are made of, in the order of the file.</summary>
        public static readonly string[] Mats = { "brick", "plaster", "concrete", "metal", "wood", "cloth", "bus", "barrier" };
        const int Mud = 5, Bones = 15;

        /// <summary>A model by its corners, over there.</summary>
        public sealed class Raw
        {
            public Vector3[] At, Normals;
            public Color32[] Colors;
            public Vector2[] Uv;
            /// <summary>Two bones and how much on each, for the soldiers.</summary>
            public Vector4[] Hangs;
            public int[] Triangles;
            /// <summary>Material, first index, how many.</summary>
            public (int Mat, int From, int Many)[] Groups;
            public Vector3 Low, High;
        }

        static readonly Dictionary<string, Raw> raws = new Dictionary<string, Raw>();
        static readonly Dictionary<string, List<(Mesh Mesh, int Mat)>> meshes = new Dictionary<string, List<(Mesh, int)>>();
        static readonly Material[] held = new Material[Mats.Length], built = new Material[Mats.Length];
        static readonly Mesh[] people = new Mesh[2];
        /// <summary>The joints of their left side: shoulder, elbow, wrist, hip, knee, ankle.</summary>
        public static readonly Vector3[] Joints = new Vector3[6];

        /// <summary>Player 1 in olive, player 2 in grey: for lettering and marks.</summary>
        public static readonly Color[] Own = { new Color(0.72f, 0.74f, 0.45f), new Color(0.62f, 0.68f, 0.74f) };
        public static readonly string[] Names = { "Olive", "Grey" };

        /// <summary>From over there to here, or back.</summary>
        public static Vector3 Flip(Vector3 v) => new Vector3(v.x, v.y, -v.z);
        public static Quaternion Flip(Quaternion q) => new Quaternion(-q.x, -q.y, q.z, q.w);

        static Texture2D Picture(string name) { var t = Resources.Load<Texture2D>("LastTwoStanding/" + name); if (t == null) Debug.LogError("Missing picture: Resources/LastTwoStanding/" + name); return t; }

        public static Material Paint(string shader)
        {
            var s = Resources.Load<Shader>("LastTwoStanding/" + shader);
            if (s == null) Debug.LogError("Missing shader: Resources/LastTwoStanding/" + shader);
            var m = new Material(s) { name = shader, hideFlags = HideFlags.DontSave };
            m.SetTexture("_Grime", Picture("grime"));
            return m;
        }

        /// <summary>street: part of it, so with dirt on it.</summary>
        public static Material Material(int mat, bool street)
        {
            var all = street ? built : held;
            if (all[mat] != null) return all[mat];
            var m = all[mat] = Paint("StandingWorld");
            string name = Mats[mat];
            m.SetTexture("_MainTex", Picture(name)); m.SetTexture("_Bumps", Picture(name + "_n")); m.SetTexture("_Brick", Picture("brick"));
            float wide = new[] { 2.1f, 3.2f, 2.6f, 1.3f, 1.25f, 0.7f, 1f, 1f }[mat];
            bool metal = name == "metal", bus = name == "bus";
            m.SetVector("_How", new Vector4(wide, metal || bus ? 0.62f : 0.94f, metal ? 0.35f : 0f, metal ? 1.8f : bus ? 1.7f : 1.12f));
            m.SetVector("_Dirt", new Vector4(metal || bus ? 0.45f : mat == Mud ? 0.35f : 0.62f, name == "plaster" ? 1f : 0f, street ? 1f : 0f, 0f));
            return m;
        }

        public static Material Ground()
        {
            var m = Paint("StandingGround");
            m.SetTexture("_MainTex", Picture("cobble")); m.SetTexture("_Bumps", Picture("cobble_n"));
            m.SetTexture("_Mud", Picture("mud")); m.SetTexture("_MudBumps", Picture("mud_n")); m.SetTexture("_Floor", Picture("floor"));
            return m;
        }

        public static Material Clothes(int who)
        {
            var m = Paint("StandingSoldier");
            m.SetTexture("_MainTex", Picture(who == 0 ? "kit_you" : "kit_rival")); m.SetTexture("_Bumps", Picture("kit_n"));
            return m;
        }

        public static Raw Model(string name) { Load(); return raws[name]; }

        /// <summary>The body of one of the two, arms down, which its bones then bend.</summary>
        public static Mesh Person(int who)
        {
            Load();
            if (people[who] != null) return people[who];
            var r = raws[who == 0 ? "you" : "rival"];
            var m = Turned(who == 0 ? "Olive" : "Grey", r, 0, r.Triangles.Length);
            m.SetUVs(1, r.Hangs);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f); // its bones put it anywhere
            return people[who] = m;
        }

        /// <summary>A thing that is carried or thrown.</summary>
        public static Transform Thing(string name, Transform parent)
        {
            Load();
            if (!meshes.TryGetValue(name, out var parts) || parts[0].Mesh == null)
            {
                var r = raws[name];
                meshes[name] = parts = new List<(Mesh, int)>();
                foreach (var g in r.Groups) { var m = Turned(name, r, g.From, g.Many); m.RecalculateBounds(); parts.Add((m, g.Mat)); }
            }
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            foreach (var (mesh, mat) in parts) Put(go.transform, name, mesh, Material(mat, false));
            return go.transform;
        }

        public static MeshRenderer Put(Transform parent, string name, Mesh mesh, Material material, bool shadows = true)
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

        static Mesh Turned(string name, Raw r, int from, int many)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            int n = r.At.Length;
            var at = new Vector3[n]; var normals = new Vector3[n]; var uv = new Vector4[n];
            for (int i = 0; i < n; i++) { at[i] = Flip(r.At[i]); normals[i] = Flip(r.Normals[i]); uv[i] = new Vector4(r.Uv[i].x, r.Uv[i].y, 0f, 0f); }
            var t = new int[many];
            for (int i = 0; i < many; i += 3) { t[i] = r.Triangles[from + i]; t[i + 1] = r.Triangles[from + i + 2]; t[i + 2] = r.Triangles[from + i + 1]; }
            m.SetVertices(at); m.SetNormals(normals); m.SetColors(r.Colors); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            return m;
        }

        static void Load()
        {
            if (raws.Count > 0) return;
            var b = Resources.Load<TextAsset>("LastTwoStanding/Models").bytes;
            int at = 0;
            int Int() { at += 4; return BitConverter.ToInt32(b, at - 4); }
            float Float() { at += 4; return BitConverter.ToSingle(b, at - 4); }
            for (int i = 0; i < Joints.Length; i++) Joints[i] = new Vector3(Float(), Float(), Float());
            for (int models = Int(); models > 0; models--)
            {
                int length = b[at++];
                string name = System.Text.Encoding.ASCII.GetString(b, at, length);
                at += length;
                int n = Int(), corners = Int();
                float step = Float();
                bool hangs = Int() > 0;
                var r = new Raw { At = new Vector3[n], Normals = new Vector3[n], Colors = new Color32[n], Uv = new Vector2[n], Triangles = new int[corners], Groups = new (int, int, int)[Int()], Low = Vector3.one * 99f, High = Vector3.one * -99f };
                for (int i = 0; i < r.Groups.Length; i++) r.Groups[i] = (Int(), Int(), Int());
                for (int i = 0; i < n; i++, at += 6)
                {
                    r.At[i] = new Vector3(BitConverter.ToInt16(b, at), BitConverter.ToInt16(b, at + 2), BitConverter.ToInt16(b, at + 4)) * step;
                    r.Low = Vector3.Min(r.Low, r.At[i]); r.High = Vector3.Max(r.High, r.At[i]);
                }
                for (int i = 0; i < n; i++, at += 3) r.Normals[i] = new Vector3((sbyte)b[at], (sbyte)b[at + 1], (sbyte)b[at + 2]) / 127f;
                for (int i = 0; i < n; i++, at += 3) r.Colors[i] = new Color32(b[at], b[at + 1], b[at + 2], 255);
                for (int i = 0; i < n; i++) r.Uv[i] = new Vector2(Float(), Float());
                if (hangs)
                {
                    r.Hangs = new Vector4[n];
                    for (int i = 0; i < n; i++, at += 2) { r.Hangs[i].x = Mathf.Min(b[at], Bones - 1); r.Hangs[i].y = Mathf.Min(b[at + 1], Bones - 1); }
                    for (int i = 0; i < n; i++, at += 2) { float all = Mathf.Max(1f, b[at] + b[at + 1]); r.Hangs[i].z = b[at] / all; r.Hangs[i].w = 1f - r.Hangs[i].z; }
                }
                for (int i = 0; i < corners; i++) r.Triangles[i] = Int();
                raws[name] = r;
            }
        }
    }
}
