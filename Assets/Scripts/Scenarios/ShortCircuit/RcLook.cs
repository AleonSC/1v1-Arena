using System;
using System.Collections.Generic;
using Rc.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rc
{
    /// <summary>
    /// One of the places as the camera and the light have it. The numbers are those of Art/ShortCircuit/sets.py, which the pictures were taken with:
    /// a car only looks as if it were in the picture as long as both agree.
    /// </summary>
    public sealed class Scene
    {
        public string Name;
        /// <summary>Where the camera is, and what it looks at.</summary>
        public Vector3 Eye, To;
        /// <summary>Where the sun stands, and how high, in degrees.</summary>
        public Vector2 Sun;
        /// <summary>The light on something white: from the sun, the sky, and what comes back from the ground.</summary>
        public Color Light, Sky, Ground;
        /// <summary>What is left of the ground's colour in the shade.</summary>
        public Color Shade;
        public float Exposed = 1f;
        public bool Agx;
        /// <summary>What the wheels throw up, and what they leave on the ground.</summary>
        public Color Dust, Track;

        /// <summary>To where the light comes from.</summary>
        public Vector3 ToSun { get { float a = Sun.x * Mathf.Deg2Rad, h = Sun.y * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a) * Mathf.Cos(h), Mathf.Sin(h), -Mathf.Cos(a) * Mathf.Cos(h)); } }

        static Color C(float r, float g, float b, float much = 1f) => new Color(r * much, g * much, b * much);

        /// <summary>By Place, and then the workbench.</summary>
        public static readonly Scene[] All =
        {
            new Scene { Name = "Rug", Eye = new Vector3(0f, 20.5f, -13.2f), To = new Vector3(0f, 0f, -0.35f), Sun = new Vector2(38f, 40f), Light = C(1f, 0.88f, 0.72f, 1.97f), Sky = C(0.72f, 0.80f, 1f, 1.25f), Ground = C(0.30f, 0.32f, 0.30f), Shade = C(0.34f, 0.55f, 0.62f), Dust = C(0.80f, 0.80f, 0.80f), Track = C(0.05f, 0.05f, 0.09f) },
            new Scene { Name = "Dirt", Eye = new Vector3(0f, 19.5f, -13.6f), To = new Vector3(0f, 0f, -0.5f), Sun = new Vector2(55f, 32f), Light = C(1f, 0.74f, 0.46f, 2.07f), Sky = C(0.50f, 0.62f, 0.95f, 0.95f), Ground = C(0.42f, 0.27f, 0.16f), Shade = C(0.48f, 0.55f, 0.65f), Exposed = 1.57f, Agx = true, Dust = C(0.80f, 0.60f, 0.42f), Track = C(0.24f, 0.12f, 0.07f) },
            new Scene { Name = "Chalk", Eye = new Vector3(0f, 22f, -9.5f), To = new Vector3(0f, 0f, -0.15f), Sun = new Vector2(-32f, 46f), Light = C(1f, 0.93f, 0.82f, 1.46f), Sky = C(0.60f, 0.74f, 1f, 0.62f), Ground = C(0.13f, 0.13f, 0.15f), Shade = C(0.27f, 0.43f, 0.61f), Exposed = 1.11f, Dust = C(0.86f, 0.86f, 0.90f), Track = C(0.80f, 0.80f, 0.84f) },
            new Scene { Name = "Bench", Eye = new Vector3(0f, 4.5f, -9.3f), To = new Vector3(0f, -0.05f, 0f), Sun = new Vector2(-28f, 52f), Light = C(1f, 0.88f, 0.74f, 1.9f), Sky = C(0.62f, 0.62f, 0.72f, 0.75f), Ground = C(0.30f, 0.20f, 0.14f), Shade = C(0.45f, 0.42f, 0.46f), Dust = C(1f, 1f, 1f), Track = C(0f, 0f, 0f) },
        };
        public const int Bench = 3;
        public static Scene Of(Place p) => All[(int)p];
    }

    /// <summary>The models of Short Circuit (Resources/ShortCircuit/Rc.bytes, which Art/ShortCircuit/pack.py builds and describes), its pictures, and what the ground is like.</summary>
    public static class RcLook
    {
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static Material thing, mark;

        public static Mesh Shape(string name)
        {
            Load();
            if (meshes.TryGetValue(name, out var m) && m != null) return m;
            Debug.LogError("Short Circuit has no model called " + name);
            return meshes[name] = new Mesh();
        }

        public static Material Thing => thing != null ? thing : thing = new Material(Get("RcThing")) { name = "Rc thing", hideFlags = HideFlags.DontUnloadUnusedAsset };
        public static Material Mark => mark != null ? mark : mark = new Material(Get("RcMark")) { name = "Rc mark", hideFlags = HideFlags.DontUnloadUnusedAsset };

        public static Shader Get(string name)
        {
            var shader = Resources.Load<Shader>("ShortCircuit/" + name);
            if (shader == null) Debug.LogError("Missing shader: Resources/ShortCircuit/" + name);
            return shader;
        }

        public static Texture2D Picture(string name)
        {
            var t = Resources.Load<Texture2D>("ShortCircuit/" + name);
            if (t == null) Debug.LogError("Missing picture: Resources/ShortCircuit/" + name);
            return t;
        }

        // ---------------------------------------------------------------- the ground

        /// <summary>What Sunny covers: from x to x, and from z to z.</summary>
        public static readonly Vector4 Span = new Vector4(-11.5f, 11.5f, -7.2f, 7.2f);
        const int MaskWide = 512, MaskHigh = 320;
        static readonly Texture2D[] sunny = new Texture2D[Track.Count];
        static byte[] ground;
        static float[] heights;
        static float firstX, firstZ, step;
        static int wide, high;

        static byte[] Ground()
        {
            if (ground != null) return ground;
            ground = Resources.Load<TextAsset>("ShortCircuit/Ground").bytes;
            int at = MaskWide * MaskHigh * Track.Count;
            firstX = BitConverter.ToSingle(ground, at); firstZ = BitConverter.ToSingle(ground, at + 4); step = BitConverter.ToSingle(ground, at + 8);
            wide = BitConverter.ToInt32(ground, at + 12); high = BitConverter.ToInt32(ground, at + 16);
            heights = new float[wide * high];
            Buffer.BlockCopy(ground, at + 20, heights, 0, heights.Length * 4);
            return ground;
        }

        /// <summary>Where in a place the sun gets to.</summary>
        public static Texture2D Sunny(Place place)
        {
            int k = (int)place;
            if (sunny[k] != null) return sunny[k];
            var all = Ground();
            var px = new Color32[MaskWide * MaskHigh];
            for (int i = 0; i < px.Length; i++) { byte v = all[k * px.Length + i]; px[i] = new Color32(v, v, v, 255); }
            var t = new Texture2D(MaskWide, MaskHigh, TextureFormat.RGBA32, false, true) { name = "Rc sunny " + place, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            t.SetPixels32(px);
            t.Apply(false);
            return sunny[k] = t;
        }

        /// <summary>How high the ground lies, without what there is to jump from. Only the backyard has any ups and downs; a wheel sinks into the rug a little.</summary>
        public static float Height(Place place, Vector2 p)
        {
            if (place != Place.Dirt) return place == Place.Rug ? 0.035f : 0f;
            Ground();
            float x = Mathf.Clamp((p.x - firstX) / step, 0f, wide - 1.001f), z = Mathf.Clamp((p.y - firstZ) / step, 0f, high - 1.001f);
            int i = (int)x, k = (int)z; x -= i; z -= k;
            return Mathf.Lerp(Mathf.Lerp(heights[k * wide + i], heights[k * wide + i + 1], x), Mathf.Lerp(heights[(k + 1) * wide + i], heights[(k + 1) * wide + i + 1], x), z) + 0.01f;
        }

        static void Load()
        {
            if (meshes.Count > 0) return;
            var all = Resources.Load<TextAsset>("ShortCircuit/Rc").bytes;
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
                var mesh = new Mesh { name = "Rc " + name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                if (points >= 65536) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(where); mesh.SetNormals(faces); mesh.SetColors(color); mesh.SetTriangles(turns, 0);
                mesh.bounds = new Bounds((low + high) * 0.5f, high - low);
                mesh.UploadMeshData(true);
                meshes[name] = mesh;
            }
        }
    }

    /// <summary>One model somewhere.</summary>
    public sealed class Prop
    {
        static readonly int own = Shader.PropertyToID("_Own"), held = Shader.PropertyToID("_Held");
        public readonly Transform At;
        readonly MeshRenderer body;
        readonly MeshFilter shape;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        bool shown = true;

        public Prop(Transform parent, string model, bool shadow = true, Material of = null)
        {
            var go = new GameObject(model);
            At = go.transform;
            At.SetParent(parent, false);
            shape = go.AddComponent<MeshFilter>();
            shape.sharedMesh = RcLook.Shape(model);
            body = go.AddComponent<MeshRenderer>();
            body.sharedMaterial = of != null ? of : RcLook.Thing;
            body.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            body.lightProbeUsage = LightProbeUsage.Off;
            body.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        public bool Shown { get => shown; set { if (shown != value) At.gameObject.SetActive(shown = value); } }
        public string Model { set { var m = RcLook.Shape(value); if (shape.sharedMesh != m) shape.sharedMesh = m; } }
        public void Tint(Color c, float much) { block.SetVector(own, new Vector4(c.r, c.g, c.b, much)); body.SetPropertyBlock(block); }
        public void Held() { block.SetVector(held, new Vector4(1f, 0f, 0f, 0f)); body.SetPropertyBlock(block); }
        public void Put(Vector3 at, Quaternion turn, Vector3 size) { At.localPosition = at; At.localRotation = turn; At.localScale = size; }
        public void Put(Vector3 at, Quaternion turn, float size = 1f) => Put(at, turn, Vector3.one * size);
    }
}
