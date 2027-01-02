using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Giants
{
    /// <summary>The models of Loose Ball, from Resources/LooseBall/Giants.bytes: Art/LooseBall/pack.py builds that and says what is in it. Grass, rain and what glows are made here.</summary>
    public static class GiantsLook
    {
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Texture2D digits;

        public static Mesh Shape(string name)
        {
            Load();
            if (meshes.TryGetValue(name, out var m) && m != null) return m;
            Debug.LogError("Loose Ball has no model called " + name);
            return meshes[name] = new Mesh();
        }

        /// <summary>The shaders in Resources/LooseBall, by the last part of their names: Man, Ghost, Turf, Grass, Place, Fx.</summary>
        public static Material Stuff(string name)
        {
            if (materials.TryGetValue(name, out var m) && m != null) return m;
            var shader = Resources.Load<Shader>("LooseBall/Giants" + name);
            if (shader == null) Debug.LogError("Missing shader: Resources/LooseBall/Giants" + name);
            m = new Material(shader) { name = "Giants " + name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (name == "Man" || name == "Ghost") { Load(); m.SetTexture("_Digits", digits); }
            return materials[name] = m;
        }

        static Mesh Keep(string name, Vector3[] where, Vector3[] faces, Color32[] color, Vector4[] more, int[] turns, Bounds box)
        {
            var mesh = new Mesh { name = "Giants " + name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (where.Length >= 65536) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(where);
            if (faces != null) mesh.SetNormals(faces);
            if (color != null) mesh.SetColors(color);
            if (more != null) mesh.SetUVs(0, more);
            mesh.SetTriangles(turns, 0);
            mesh.bounds = box;
            mesh.UploadMeshData(true);
            return meshes[name] = mesh;
        }

        static readonly Bounds everywhere = new Bounds(Vector3.zero, new Vector3(600f, 200f, 600f));

        // ---------------------------------------------------------------- made here

        /// <summary>A flat piece, one unit from its middle to each side. how: what GiantsFx.shader takes it for.</summary>
        public static Mesh Flat(int how)
        {
            string name = "Flat " + how;
            if (meshes.TryGetValue(name, out var m) && m != null) return m;
            var p = new Vector3[4]; var uv = new Vector4[4];
            for (int i = 0; i < 4; i++) { float x = i % 2 * 2 - 1, y = i / 2 * 2 - 1; p[i] = new Vector3(x, y, 0f); uv[i] = new Vector4(x, y, 0f, how); }
            return Keep(name, p, null, null, uv, new[] { 0, 2, 1, 1, 2, 3 }, new Bounds(Vector3.zero, new Vector3(2f, 2f, 0.1f)));
        }

        /// <summary>The ground, and the night behind it all.</summary>
        public static Mesh Ground
        {
            get
            {
                if (meshes.TryGetValue("Ground", out var m) && m != null) return m;
                const float w = 190f, h = 130f;
                return Keep("Ground", new[] { new Vector3(-w, 0f, -h), new Vector3(w, 0f, -h), new Vector3(-w, 0f, h), new Vector3(w, 0f, h) }, new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }, null, null, new[] { 0, 2, 1, 1, 2, 3 }, new Bounds(Vector3.zero, new Vector3(w * 2f, 1f, h * 2f)));
            }
        }
        public static Mesh Night
        {
            get
            {
                if (meshes.TryGetValue("Night", out var m) && m != null) return m;
                const float w = 330f, h = 200f;
                var c = new Color32(255, 255, 255, 12);
                return Keep("Night", new[] { new Vector3(-w, -h, 0f), new Vector3(w, -h, 0f), new Vector3(-w, h, 0f), new Vector3(w, h, 0f) }, new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }, new[] { c, c, c, c }, new Vector4[4], new[] { 0, 2, 1, 1, 2, 3 }, new Bounds(Vector3.zero, new Vector3(w * 2f, h * 2f, 1f)));
            }
        }

        /// <summary>How wide and how deep the patch of grass is that goes along with the ball.</summary>
        public const float PatchWide = 74f, PatchDeep = 52f;

        public static Mesh Grass
        {
            get
            {
                if (meshes.TryGetValue("Grass", out var m) && m != null) return m;
                const int n = 30000;
                var dice = new System.Random(4);
                float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
                var p = new Vector3[n * 5]; var root = new Vector4[n * 5]; var turns = new int[n * 9];
                for (int i = 0, v = 0, t = 0; i < n; i++, v += 5, t += 9)
                {
                    // Tufts: a few blades from nearly the same spot
                    if (i % 4 == 0) root[v] = new Vector4(Any(-0.5f, 0.5f) * PatchWide, Any(-0.5f, 0.5f) * PatchDeep, 0f, Any(0f, 1f));
                    else root[v] = root[v - 5] + new Vector4(Any(-0.16f, 0.16f), Any(-0.16f, 0.16f), 0f, 0f);
                    root[v].w = Mathf.Clamp01(root[v].w * 0.8f + Any(0f, 0.2f)); root[v].z = 0f;
                    float a = Any(0f, Mathf.PI), high = Any(0.34f, 0.92f), wide = Any(0.035f, 0.06f), lean = Any(0.05f, 0.42f) * high, to = Any(0f, Mathf.PI * 2f);
                    Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a) * 0.4f) * wide, over = new Vector3(Mathf.Cos(to), 0f, Mathf.Sin(to)) * lean;
                    p[v] = -side; p[v + 1] = side;
                    p[v + 2] = -side * 0.8f + over * 0.3f + Vector3.up * (high * 0.55f); p[v + 3] = side * 0.8f + over * 0.3f + Vector3.up * (high * 0.55f);
                    p[v + 4] = over + Vector3.up * high;
                    for (int k = 1; k < 5; k++) { root[v + k] = root[v]; root[v + k].z = k == 1 ? 0f : k < 4 ? 0.55f : 1f; }
                    int[] order = { 0, 2, 1, 1, 2, 3, 2, 4, 3 };
                    for (int k = 0; k < 9; k++) turns[t + k] = v + order[k];
                }
                return Keep("Grass", p, null, null, root, turns, everywhere);
            }
        }

        public static Mesh Rain
        {
            get
            {
                if (meshes.TryGetValue("Rain", out var m) && m != null) return m;
                const int n = 2600;
                var dice = new System.Random(9);
                float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
                var p = new Vector3[n * 4]; var uv = new Vector4[n * 4]; var turns = new int[n * 6];
                for (int i = 0; i < n; i++)
                {
                    var at = new Vector3(Any(-0.5f, 0.5f), Any(-0.5f, 0.5f), Any(-0.5f, 0.5f)); float fast = Any(46f, 64f);
                    for (int k = 0; k < 4; k++) { p[i * 4 + k] = at; uv[i * 4 + k] = new Vector4(k % 2 * 2 - 1, k / 2 * 2 - 1, fast, 0f); }
                    int v = i * 4, t = i * 6;
                    turns[t] = v; turns[t + 1] = v + 2; turns[t + 2] = v + 1; turns[t + 3] = v + 1; turns[t + 4] = v + 2; turns[t + 5] = v + 3;
                }
                return Keep("Rain", p, null, null, uv, turns, everywhere);
            }
        }

        // ---------------------------------------------------------------- from the file

        static void Load()
        {
            if (digits != null) return;
            var all = Resources.Load<TextAsset>("LooseBall/Giants").bytes;
            int at = 0;
            int Int() { at += 4; return BitConverter.ToInt32(all, at - 4); }
            float Float() { at += 4; return BitConverter.ToSingle(all, at - 4); }
            for (int left = Int(); left > 0; left--)
            {
                int letters = all[at];
                string name = System.Text.Encoding.ASCII.GetString(all, at + 1, letters);
                at += 1 + letters;
                int points = Int(), corners = Int();
                Vector3 low = new Vector3(Float(), Float(), Float()), high = new Vector3(Float(), Float(), Float()), size = (high - low) / 65535f;
                var where = new Vector3[points]; var faces = new Vector3[points]; var color = new Color32[points]; var more = new Vector4[points]; var turns = new int[corners];
                for (int i = 0; i < points; i++, at += 6) where[i] = low + new Vector3(size.x * BitConverter.ToUInt16(all, at), size.y * BitConverter.ToUInt16(all, at + 2), size.z * BitConverter.ToUInt16(all, at + 4));
                for (int i = 0; i < points; i++, at += 4) faces[i] = new Vector3((sbyte)all[at], (sbyte)all[at + 1], (sbyte)all[at + 2]).normalized;
                for (int i = 0; i < points; i++, at += 4) color[i] = new Color32(all[at], all[at + 1], all[at + 2], all[at + 3]);
                for (int i = 0; i < points; i++, at += 8) more[i] = new Vector4(BitConverter.ToUInt16(all, at), BitConverter.ToUInt16(all, at + 2), BitConverter.ToUInt16(all, at + 4), BitConverter.ToUInt16(all, at + 6)) * (1f / 4096f);
                if (points < 65536) for (int i = 0; i < corners; i++, at += 2) turns[i] = BitConverter.ToUInt16(all, at);
                else for (int i = 0; i < corners; i++) turns[i] = Int();
                // A man leaves the box he stands in when he moves
                bool man = name == "Body" || name.StartsWith("Hair");
                Keep(name, where, faces, color, more, turns, man ? new Bounds(new Vector3(0f, 8f, 0f), new Vector3(22f, 22f, 22f)) : new Bounds((low + high) * 0.5f, high - low));
            }
            int w = Int(), h = Int();
            var px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) { byte v = all[at + i]; px[i] = new Color32(v, v, v, 255); }
            digits = new Texture2D(w, h, TextureFormat.RGBA32, true, true) { name = "Giants digits", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            digits.SetPixels32(px);
            digits.Apply(true, true);
        }
    }

    /// <summary>One thing on the pitch.</summary>
    public sealed class Prop
    {
        static readonly int tint = Shader.PropertyToID("_Tint"), own = Shader.PropertyToID("_Own");
        public readonly Transform At;
        public readonly MeshRenderer Body;
        MaterialPropertyBlock block;
        bool shown = true;

        public Prop(Transform parent, string model, bool shadow = true) : this(parent, model, GiantsLook.Shape(model), "Place", shadow) { }
        public Prop(Transform parent, string name, Mesh mesh, string stuff, bool shadow)
        {
            var go = new GameObject(name);
            At = go.transform;
            At.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            Body = go.AddComponent<MeshRenderer>();
            Body.sharedMaterial = GiantsLook.Stuff(stuff);
            Body.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            Body.lightProbeUsage = LightProbeUsage.Off;
            Body.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        public bool Shown { get => shown; set { if (shown != value) At.gameObject.SetActive(shown = value); } }
        MaterialPropertyBlock Block => block ?? (block = new MaterialPropertyBlock());
        public void Tint(Color c, float much) { Block.SetVector(tint, new Vector4(c.r, c.g, c.b, much)); Body.SetPropertyBlock(Block); }
        /// <summary>The ball's colour, and how dirty it is.</summary>
        public void Own(Color c, float dirt) { Block.SetVector(own, new Vector4(c.r, c.g, c.b, dirt)); Body.SetPropertyBlock(Block); }

        public void Put(Vector3 at, Quaternion turn, Vector3 size) { At.localPosition = at; At.localRotation = turn; At.localScale = size; }
        public void Put(Vector3 at, Quaternion turn, float size = 1f) => Put(at, turn, Vector3.one * size);
    }
}
