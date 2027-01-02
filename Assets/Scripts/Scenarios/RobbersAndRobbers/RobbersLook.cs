using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Robbers
{
    /// <summary>The models and colours of Robbers and Robbers, from Resources/RobbersAndRobbers/House.bytes. Art/RobbersAndRobbers/pack.py builds that and says what is in it.</summary>
    public static class RobbersLook
    {
        public const int Colors = 128;
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, int> colors = new Dictionary<string, int>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Color32[] table = new Color32[Colors];
        static Texture2D colorTable, grain;

        /// <summary>All colours in a row. a: how much of a torch's yellow each takes.</summary>
        public static Texture2D Table
        {
            get
            {
                if (colorTable != null) return colorTable;
                Load();
                colorTable = Picture(Colors, 1, table, FilterMode.Point);
                return colorTable;
            }
        }

        /// <summary>What the page is painted with.</summary>
        public static Texture2D Grain
        {
            get
            {
                if (grain != null) return grain;
                var all = Resources.Load<TextAsset>("RobbersAndRobbers/Grain").bytes;
                var px = new Color32[256 * 256];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(all[i * 4], all[i * 4 + 1], all[i * 4 + 2], all[i * 4 + 3]);
                return grain = Picture(256, 256, px, FilterMode.Bilinear);
            }
        }

        static Texture2D Picture(int w, int h, Color32[] px, FilterMode how)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false, true) { filterMode = how, wrapMode = how == FilterMode.Point ? TextureWrapMode.Clamp : TextureWrapMode.Repeat, hideFlags = HideFlags.DontUnloadUnusedAsset };
            t.SetPixels32(px);
            t.Apply(false);
            return t;
        }

        public static Mesh Shape(string name)
        {
            Load();
            if (meshes.TryGetValue(name, out var m)) return m;
            Debug.LogError("Robbers and Robbers has no model called " + name);
            return meshes[name] = new Mesh();
        }

        /// <summary>Where a colour stands in the table.</summary>
        public static int Color(string name) { Load(); return colors[name]; }

        /// <summary>above: walls don't hide it.</summary>
        public static Material Ink(bool above = false)
        {
            string key = above ? "above" : "ink";
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Get("RobbersInk")) { name = "Robbers " + key, hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.SetVector("_Own", new Vector4(0f, above ? 2f : 0f, -1f, 0f));
            m.SetFloat("_Test", above ? 8f : 4f);
            if (above) m.renderQueue = 2100; // after everything else
            return materials[key] = m;
        }

        public static Shader Get(string name)
        {
            var shader = Resources.Load<Shader>("RobbersAndRobbers/" + name);
            if (shader == null) Debug.LogError("Missing shader: Resources/RobbersAndRobbers/" + name);
            return shader;
        }

        static void Load()
        {
            if (meshes.Count > 0) return;
            var all = Resources.Load<TextAsset>("RobbersAndRobbers/House").bytes;
            int at = 0;
            int Int() { at += 4; return BitConverter.ToInt32(all, at - 4); }
            float Float() { at += 4; return BitConverter.ToSingle(all, at - 4); }
            string Name() { int n = all[at++]; at += n; return System.Text.Encoding.ASCII.GetString(all, at - n, n); }
            for (int i = 0, n = Int(); i < n; i++)
            {
                colors[Name()] = i;
                table[i] = new Color32(all[at], all[at + 1], all[at + 2], all[at + 3]);
                at += 4;
            }
            for (int left = Int(); left > 0; left--)
            {
                string name = Name();
                int points = Int(), corners = Int();
                Vector3 low = new Vector3(Float(), Float(), Float()), high = new Vector3(Float(), Float(), Float()), size = (high - low) / 65535f;
                var where = new Vector3[points]; var faces = new Vector3[points]; var color = new Color32[points]; var turns = new int[corners];
                for (int i = 0; i < points; i++, at += 6) where[i] = low + new Vector3(size.x * BitConverter.ToUInt16(all, at), size.y * BitConverter.ToUInt16(all, at + 2), size.z * BitConverter.ToUInt16(all, at + 4));
                for (int i = 0; i < points; i++, at += 4) faces[i] = new Vector3((sbyte)all[at], (sbyte)all[at + 1], (sbyte)all[at + 2]).normalized;
                for (int i = 0; i < points; i++, at += 4) color[i] = new Color32(all[at], all[at + 1], all[at + 2], all[at + 3]);
                if (points < 65536) for (int i = 0; i < corners; i++, at += 2) turns[i] = BitConverter.ToUInt16(all, at);
                else for (int i = 0; i < corners; i++) turns[i] = Int();
                var mesh = new Mesh { name = "Robbers " + name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                if (points >= 65536) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(where); mesh.SetNormals(faces); mesh.SetColors(color); mesh.SetTriangles(turns, 0);
                mesh.bounds = new Bounds((low + high) * 0.5f, high - low);
                mesh.UploadMeshData(true);
                meshes[name] = mesh;
            }
        }
    }

    /// <summary>One model on the stage.</summary>
    public sealed class Prop
    {
        static readonly int own = Shader.PropertyToID("_Own");
        public readonly Transform At;
        readonly MeshRenderer body;
        readonly MeshFilter shape;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        bool shown = true;

        /// <param name="id">Added to what its parts belong to: there's a line between two things that differ in it.</param>
        /// <param name="who">1: somebody, who is always in full colour. 0: seen or not, like the house.</param>
        public Prop(Transform parent, string model, int id, int who = 0, bool shadow = true)
        {
            var go = new GameObject(model);
            At = go.transform;
            At.SetParent(parent, false);
            shape = go.AddComponent<MeshFilter>();
            shape.sharedMesh = RobbersLook.Shape(model);
            body = go.AddComponent<MeshRenderer>();
            body.sharedMaterial = RobbersLook.Ink();
            body.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            body.lightProbeUsage = LightProbeUsage.Off;
            body.reflectionProbeUsage = ReflectionProbeUsage.Off;
            block.SetVector(own, new Vector4(id % 499, who, -1f, 0f));
            body.SetPropertyBlock(block);
        }

        public bool Shown { get => shown; set { if (shown != value) At.gameObject.SetActive(shown = value); } }
        public string Model { set { var m = RobbersLook.Shape(value); if (shape.sharedMesh != m) shape.sharedMesh = m; } }

        public void Put(Vector3 at, Quaternion turn, float size = 1f) { At.localPosition = at; At.localRotation = turn; At.localScale = Vector3.one * size; }
        /// <summary>east, north and up; turn: as on a compass.</summary>
        public void Put(Vector2 at, float high, float turn, float size = 1f) => Put(new Vector3(at.x, high, at.y), Quaternion.Euler(0f, turn, 0f), size);
    }
}
