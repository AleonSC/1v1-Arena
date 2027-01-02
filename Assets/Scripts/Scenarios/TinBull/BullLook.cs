using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bull
{
    /// <summary>The models of Tin Bull, from Resources/TinBull/Bull.bytes. Art/TinBull/pack.py builds that and says what is in it.</summary>
    public static class BullLook
    {
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static Texture2D grain;
        static Material stage;

        /// <summary>The dots of the film, and how paint is brushed on.</summary>
        public static Texture2D Grain
        {
            get
            {
                if (grain != null) return grain;
                var all = Resources.Load<TextAsset>("TinBull/Grain").bytes;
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
            Debug.LogError("Tin Bull has no model called " + name);
            return meshes[name] = new Mesh();
        }

        public static Material Stage
        {
            get
            {
                if (stage != null) return stage;
                return stage = new Material(Get("BullStage")) { name = "Bull stage", hideFlags = HideFlags.DontUnloadUnusedAsset };
            }
        }

        public static Shader Get(string name)
        {
            var shader = Resources.Load<Shader>("TinBull/" + name);
            if (shader == null) Debug.LogError("Missing shader: Resources/TinBull/" + name);
            return shader;
        }

        static void Load()
        {
            if (meshes.Count > 0) return;
            var all = Resources.Load<TextAsset>("TinBull/Bull").bytes;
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
                var where = new Vector3[points]; var faces = new Vector3[points]; var color = new Color32[points]; var light = new Vector2[points]; var turns = new int[corners];
                for (int i = 0; i < points; i++, at += 6) where[i] = low + new Vector3(size.x * BitConverter.ToUInt16(all, at), size.y * BitConverter.ToUInt16(all, at + 2), size.z * BitConverter.ToUInt16(all, at + 4));
                for (int i = 0; i < points; i++, at += 4) { faces[i] = new Vector3((sbyte)all[at], (sbyte)all[at + 1], (sbyte)all[at + 2]).normalized; light[i] = new Vector2(all[at + 3] / 255f, 0f); }
                for (int i = 0; i < points; i++, at += 4) color[i] = new Color32(all[at], all[at + 1], all[at + 2], all[at + 3]);
                if (points < 65536) for (int i = 0; i < corners; i++, at += 2) turns[i] = BitConverter.ToUInt16(all, at);
                else for (int i = 0; i < corners; i++) turns[i] = Int();
                var mesh = new Mesh { name = "Bull " + name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                if (points >= 65536) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(where); mesh.SetNormals(faces); mesh.SetColors(color); mesh.SetUVs(0, new List<Vector2>(light)); mesh.SetTriangles(turns, 0);
                mesh.bounds = new Bounds((low + high) * 0.5f, high - low);
                mesh.UploadMeshData(true);
                meshes[name] = mesh;
            }
        }
    }

    /// <summary>One model on the stage.</summary>
    public sealed class Prop
    {
        static readonly int trim = Shader.PropertyToID("_Trim"), glow = Shader.PropertyToID("_Glow");
        public readonly Transform At;
        readonly MeshRenderer body;
        readonly MeshFilter shape;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        Color hue;
        bool shown = true;

        public Prop(Transform parent, string model, bool shadow = true)
        {
            var go = new GameObject(model);
            At = go.transform;
            At.SetParent(parent, false);
            shape = go.AddComponent<MeshFilter>();
            shape.sharedMesh = BullLook.Shape(model);
            body = go.AddComponent<MeshRenderer>();
            body.sharedMaterial = BullLook.Stage;
            body.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            body.lightProbeUsage = LightProbeUsage.Off;
            body.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        public bool Shown { get => shown; set { if (shown != value) At.gameObject.SetActive(shown = value); } }
        public string Model { set { var m = BullLook.Shape(value); if (shape.sharedMesh != m) shape.sharedMesh = m; } }
        /// <summary>Whatever of it is in the rider's colour.</summary>
        public Color Hue { set { if (hue.Equals(value)) return; hue = value; block.SetVector(trim, (Vector4)value); body.SetPropertyBlock(block); } }
        public float Glow { set { block.SetFloat(glow, value); body.SetPropertyBlock(block); } }

        public void Put(Vector3 at, Quaternion turn, Vector3 size) { At.localPosition = at; At.localRotation = turn; At.localScale = size; }
        public void Put(Vector3 at, Quaternion turn, float size = 1f) => Put(at, turn, Vector3.one * size);
        /// <summary>For what points up: from here to there, and as thick as it is.</summary>
        public void Reach(Vector3 from, Vector3 to, Vector3 ahead, float size, float length)
        {
            var way = to - from;
            Put(from, Along(way, ahead), new Vector3(size, way.magnitude / length, size));
        }
        /// <summary>Its up goes this way, and its x as nearly as it can that way.</summary>
        public static Quaternion Along(Vector3 up, Vector3 ahead)
        {
            var side = Vector3.Cross(ahead, up);
            if (side.sqrMagnitude < 0.0001f) side = Vector3.Cross(Vector3.up, up);
            return side.sqrMagnitude < 0.0001f ? Quaternion.identity : Quaternion.LookRotation(side, up);
        }
    }
}
