using System;
using System.Collections.Generic;
using Lunar.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lunar
{
    /// <summary>The models of Moon Race, from Resources/MoonRace/Lunar.bytes. Art/MoonRace/pack.py builds that and says what is in it. The ground comes from Luna.cs.</summary>
    public static class LunarLook
    {
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static Material card, fire;
        static Mesh sheet;

        public static Mesh Shape(string name)
        {
            Load();
            if (meshes.TryGetValue(name, out var m) && m != null) return m;
            Debug.LogError("Moon Race has no model called " + name);
            return meshes[name] = new Mesh();
        }

        public static Material Card => card != null ? card : card = New("LunarCard");
        public static Material Fire => fire != null ? fire : fire = New("LunarFire");

        static Material New(string name)
        {
            var shader = Resources.Load<Shader>("MoonRace/" + name);
            if (shader == null) Debug.LogError("Missing shader: Resources/MoonRace/" + name);
            return new Material(shader) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>The bedsheet: every corner of the net the rules walk on.</summary>
        public static Mesh Sheet
        {
            get
            {
                if (sheet != null) return sheet;
                const int n = Luna.Side;
                var where = new Vector3[n * n]; var faces = new Vector3[n * n]; var color = new Color32[n * n]; var turns = new int[(n - 1) * (n - 1) * 6];
                for (int j = 0, k = 0; j < n; j++)
                    for (int i = 0; i < n; i++, k++)
                    {
                        var p = new Vector2(i * Luna.Cell - Luna.Far, j * Luna.Cell - Luna.Far);
                        float high = Luna.At(p), hollow = (Luna.At(p + new Vector2(1.6f, 0f)) + Luna.At(p - new Vector2(1.6f, 0f)) + Luna.At(p + new Vector2(0f, 1.6f)) + Luna.At(p - new Vector2(0f, 1.6f))) * 0.25f - high;
                        where[k] = new Vector3(p.x, high, p.y);
                        faces[k] = Luna.Up(p, Luna.Cell);
                        // It is darker where it's hollow
                        byte v = (byte)Mathf.Clamp(172f - 110f * hollow, 116f, 190f);
                        color[k] = new Color32(v, v, (byte)(v + 2), 4);
                    }
                for (int j = 0, k = 0; j < n - 1; j++)
                    for (int i = 0; i < n - 1; i++, k += 6)
                    {
                        int a = j * n + i;
                        turns[k] = a; turns[k + 1] = a + n; turns[k + 2] = a + n + 1; turns[k + 3] = a; turns[k + 4] = a + n + 1; turns[k + 5] = a + 1;
                    }
                sheet = new Mesh { name = "Lunar sheet", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontUnloadUnusedAsset };
                sheet.SetVertices(where); sheet.SetNormals(faces); sheet.SetColors(color); sheet.SetTriangles(turns, 0);
                sheet.bounds = new Bounds(Vector3.zero, new Vector3(Luna.Far * 2f, 12f, Luna.Far * 2f));
                sheet.UploadMeshData(true);
                return sheet;
            }
        }

        static void Load()
        {
            if (meshes.Count > 0) return;
            var all = Resources.Load<TextAsset>("MoonRace/Lunar").bytes;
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
                var mesh = new Mesh { name = "Lunar " + name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                if (points >= 65536) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(where); mesh.SetNormals(faces); mesh.SetColors(color); mesh.SetTriangles(turns, 0);
                mesh.bounds = new Bounds((low + high) * 0.5f, high - low);
                mesh.UploadMeshData(true);
                meshes[name] = mesh;
            }
        }
    }

    /// <summary>One model on the moon.</summary>
    public sealed class Prop
    {
        static readonly int burn = Shader.PropertyToID("_Burn"), own = Shader.PropertyToID("_Own");
        public readonly Transform At;
        readonly MeshRenderer body;
        readonly MeshFilter shape;
        MaterialPropertyBlock block;
        bool shown = true;

        public Prop(Transform parent, string model, bool shadow = true) : this(parent, model, LunarLook.Shape(model), LunarLook.Card, shadow) { }
        public Prop(Transform parent, string name, Mesh mesh, Material material, bool shadow)
        {
            var go = new GameObject(name);
            At = go.transform;
            At.SetParent(parent, false);
            shape = go.AddComponent<MeshFilter>();
            shape.sharedMesh = mesh;
            body = go.AddComponent<MeshRenderer>();
            body.sharedMaterial = material;
            body.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            body.lightProbeUsage = LightProbeUsage.Off;
            body.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        public bool Shown { get => shown; set { if (shown != value) At.gameObject.SetActive(shown = value); } }
        public string Model { set { var m = LunarLook.Shape(value); if (shape.sharedMesh != m) shape.sharedMesh = m; } }
        MaterialPropertyBlock Block => block ?? (block = new MaterialPropertyBlock());
        /// <summary>For a fire: how hard it burns, a number of its own, and seconds.</summary>
        public void Burn(float how, float luck, float now) { Block.SetVector(burn, new Vector4(how, luck, now, 0f)); body.SetPropertyBlock(Block); }
        public void Tint(Color c, float much) { Block.SetVector(own, new Vector4(c.r, c.g, c.b, much)); body.SetPropertyBlock(Block); }

        public void Put(Vector3 at, Quaternion turn, Vector3 size) { At.localPosition = at; At.localRotation = turn; At.localScale = size; }
        public void Put(Vector3 at, Quaternion turn, float size = 1f) => Put(at, turn, Vector3.one * size);
    }
}
