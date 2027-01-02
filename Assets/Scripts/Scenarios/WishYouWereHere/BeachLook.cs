using System;
using System.Collections.Generic;
using Beach.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Beach
{
    /// <summary>The models of Wish You Were Here, from Resources/WishYouWereHere/Beach.bytes. Art/WishYouWereHere/pack.py builds that and says what is in it.</summary>
    public static class BeachLook
    {
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static Texture2D grain;
        static Material poster;

        /// <summary>What it is printed with.</summary>
        public static Texture2D Grain
        {
            get
            {
                if (grain != null) return grain;
                var all = Resources.Load<TextAsset>("WishYouWereHere/Grain").bytes;
                var px = new Color32[256 * 256];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(all[i * 4], all[i * 4 + 1], all[i * 4 + 2], all[i * 4 + 3]);
                grain = new Texture2D(256, 256, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontUnloadUnusedAsset };
                grain.SetPixels32(px);
                grain.Apply(false);
                return grain;
            }
        }

        public static Mesh Shape(string name)
        {
            Load();
            if (meshes.TryGetValue(name, out var m) && m != null) return m;
            Debug.LogError("Wish You Were Here has no model called " + name);
            return meshes[name] = new Mesh();
        }

        public static Material Poster
        {
            get
            {
                if (poster != null) return poster;
                return poster = new Material(Get("BeachPoster")) { name = "Beach poster", hideFlags = HideFlags.DontUnloadUnusedAsset };
            }
        }

        public static Shader Get(string name)
        {
            var shader = Resources.Load<Shader>("WishYouWereHere/" + name);
            if (shader == null) Debug.LogError("Missing shader: Resources/WishYouWereHere/" + name);
            return shader;
        }

        /// <summary>How high the sand is: it rises a little inland, and goes down into the sea. As in pack.py.</summary>
        public static float Height(Vector2 at)
        {
            float d = at.y - Shore.Edge(at.x);
            return d < 0f ? 0.02f - 0.05f * d : Mathf.Max(0.02f - 0.30f * d, -2f);
        }

        static void Load()
        {
            if (meshes.Count > 0) return;
            var all = Resources.Load<TextAsset>("WishYouWereHere/Beach").bytes;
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
                var where = new Vector3[points]; var faces = new Vector3[points]; var color = new Color32[points]; var turns = new int[corners];
                for (int i = 0; i < points; i++, at += 6) where[i] = low + new Vector3(size.x * BitConverter.ToUInt16(all, at), size.y * BitConverter.ToUInt16(all, at + 2), size.z * BitConverter.ToUInt16(all, at + 4));
                for (int i = 0; i < points; i++, at += 4) faces[i] = new Vector3((sbyte)all[at], (sbyte)all[at + 1], (sbyte)all[at + 2]).normalized;
                for (int i = 0; i < points; i++, at += 4) color[i] = new Color32(all[at], all[at + 1], all[at + 2], all[at + 3]);
                if (points < 65536) for (int i = 0; i < corners; i++, at += 2) turns[i] = BitConverter.ToUInt16(all, at);
                else for (int i = 0; i < corners; i++) turns[i] = Int();
                var mesh = new Mesh { name = "Beach " + name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                if (points >= 65536) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(where); mesh.SetNormals(faces); mesh.SetColors(color); mesh.SetTriangles(turns, 0);
                mesh.bounds = new Bounds((low + high) * 0.5f, high - low);
                mesh.UploadMeshData(true);
                meshes[name] = mesh;
            }
        }
    }

    /// <summary>One model on the beach.</summary>
    public sealed class Prop
    {
        static readonly int marks = Shader.PropertyToID("_Marks"), own = Shader.PropertyToID("_Own");
        public readonly Transform At;
        readonly MeshRenderer body;
        readonly MeshFilter shape;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        bool shown = true;

        public Prop(Transform parent, string model, bool shadow = true)
        {
            var go = new GameObject(model);
            At = go.transform;
            At.SetParent(parent, false);
            shape = go.AddComponent<MeshFilter>();
            shape.sharedMesh = BeachLook.Shape(model);
            body = go.AddComponent<MeshRenderer>();
            body.sharedMaterial = BeachLook.Poster;
            body.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            body.lightProbeUsage = LightProbeUsage.Off;
            body.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        public bool Shown { get => shown; set { if (shown != value) At.gameObject.SetActive(shown = value); } }
        public string Model { set { var m = BeachLook.Shape(value); if (shape.sharedMesh != m) shape.sharedMesh = m; } }
        /// <summary>Marks on the water in a tank: the height of its floor, how far one is from the next, and where from side to side.</summary>
        public void Marks(float from, float each, float x) { block.SetVector(marks, new Vector4(from, each, x, 0f)); body.SetPropertyBlock(block); }
        public void Tint(Color c, float much) { block.SetVector(own, new Vector4(c.r, c.g, c.b, much)); body.SetPropertyBlock(block); }

        public void Put(Vector3 at, Quaternion turn, Vector3 size) { At.localPosition = at; At.localRotation = turn; At.localScale = size; }
        public void Put(Vector3 at, Quaternion turn, float size = 1f) => Put(at, turn, Vector3.one * size);
        /// <summary>east, out to sea, and up; yaw: as in the game, 0 is east and 90 out to sea.</summary>
        public void Put(Vector2 at, float high, float yaw, float size = 1f) => Put(new Vector3(at.x, high, at.y), Quaternion.Euler(0f, 90f - yaw, 0f), size);
    }
}
