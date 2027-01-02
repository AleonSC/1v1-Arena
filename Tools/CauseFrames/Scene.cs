// Just enough of Unity's scenes for CauseView to run without it: things with transforms and renderers, cameras that write down what they see
// instead of drawing it. What the game's own helpers do that doesn't matter for a picture is left out.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using TrafficStop;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine
{
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color black => new Color(0f, 0f, 0f);
        public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a);
    }
    public struct Bounds { public Vector3 center, size; public Bounds(Vector3 center, Vector3 size) { this.center = center; this.size = size; } }

    public static class Random
    {
        static readonly System.Random all = new System.Random(5);
        public static float value => (float)all.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => all.Next(a, b);
        public static Vector3 insideUnitSphere { get { while (true) { var v = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)); if (v.sqrMagnitude < 1f) return v; } } }
        public static Quaternion rotation => Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), Range(0f, 360f));
    }

    public class Object
    {
        public string name = "";
        public HideFlags hideFlags;
        public static void Destroy(Object o) { }
    }
    [Flags] public enum HideFlags { None, DontSave, DontUnloadUnusedAsset }

    public class GameObject : Object
    {
        readonly List<Component> parts = new List<Component>();
        public readonly Transform transform;
        public bool activeSelf { get; private set; } = true;
        public int layer;
        public static readonly List<GameObject> All = new List<GameObject>();
        public GameObject(string name) { this.name = name; transform = AddComponent<Transform>(); All.Add(this); }
        public void SetActive(bool on) => activeSelf = on;
        public bool activeInHierarchy => activeSelf && (transform.parent == null || transform.parent.gameObject.activeInHierarchy);
        public T AddComponent<T>() where T : Component, new() { var c = new T(); c.gameObject = this; parts.Add(c); return c; }
        public T GetComponent<T>() where T : Component => parts.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool hidden = false) where T : Component => parts.OfType<T>().Concat(transform.Children.SelectMany(t => t.gameObject.GetComponentsInChildren<T>(hidden))).ToArray();
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public new string name { get => gameObject.name; set => gameObject.name = value; }
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }

    public sealed class Transform : Component
    {
        public readonly List<Transform> Children = new List<Transform>();
        public Transform parent { get; private set; }
        public Vector3 localPosition, localScale = Vector3.one;
        public Quaternion localRotation = Quaternion.identity;
        public void SetParent(Transform to, bool stay = true) { parent?.Children.Remove(this); parent = to; to?.Children.Add(this); }
        public Matrix4x4 localToWorldMatrix { get { var own = Matrix4x4.TRS(localPosition, localRotation, localScale); return parent == null ? own : parent.localToWorldMatrix * own; } }
        public Vector3 position { get => localToWorldMatrix.At; set => localPosition = parent == null ? value : parent.localToWorldMatrix.inverse.MultiplyPoint3x4(value); }
        public Quaternion rotation { get => parent == null ? localRotation : parent.rotation * localRotation; set => localRotation = parent == null ? value : Quaternion.Inverse(parent.rotation) * value; }
        public Vector3 lossyScale => parent == null ? localScale : Vector3.Scale(parent.lossyScale, localScale);
        public Vector3 localEulerAngles => localRotation.eulerAngles;
        public Vector3 forward => rotation * Vector3.forward;
        public void SetPositionAndRotation(Vector3 at, Quaternion turn) { position = at; rotation = turn; }
    }

    /// <summary>Three corners after one another, fourteen numbers each: where, normal, uv, what it's made of, colour. See models.py.</summary>
    public sealed class Mesh : Object
    {
        public const int Wide = 14;
        public static readonly List<Mesh> All = new List<Mesh>();
        public readonly int Id;
        public string File;
        public Vector3[] vertices;
        public int[] triangles;
        public Bounds bounds;
        public IndexFormat indexFormat;
        float[] data;
        public Mesh() { Id = All.Count; All.Add(this); }
        public float[] Data
        {
            get
            {
                if (data != null) return data;
                if (File != null) { var b = System.IO.File.ReadAllBytes(Path.Combine(Scene.Folder, File)); data = new float[b.Length / 4]; Buffer.BlockCopy(b, 0, data, 0, b.Length); return data; }
                data = new float[triangles.Length * Wide];
                // What is made by code goes round the other way from Blender's.
                for (int i = 0; i < triangles.Length; i++) { var v = vertices[triangles[i - i % 3 + 2 - i % 3]]; int k = i * Wide; data[k] = v.x; data[k + 1] = v.y; data[k + 2] = v.z; }
                return data;
            }
        }
        public void CombineMeshes(CombineInstance[] all, bool one, bool place)
        {
            data = new float[all.Sum(c => c.mesh.Data.Length)];
            int at = 0;
            foreach (var c in all)
            {
                var from = c.mesh.Data;
                Array.Copy(from, 0, data, at, from.Length);
                for (int k = 0; k < from.Length; k += Wide)
                {
                    var p = c.transform.MultiplyPoint3x4(new Vector3(from[k], from[k + 1], from[k + 2])); var n = c.transform.MultiplyVector(new Vector3(from[k + 3], from[k + 4], from[k + 5])).normalized;
                    data[at + k] = p.x; data[at + k + 1] = p.y; data[at + k + 2] = p.z; data[at + k + 3] = n.x; data[at + k + 4] = n.y; data[at + k + 5] = n.z;
                }
                at += from.Length;
            }
        }
        public void UploadMeshData(bool forGood) { }
        public string Kept()
        {
            if (File != null) return File;
            var b = new byte[Data.Length * 4]; File = "made." + Id + ".bin"; Buffer.BlockCopy(Data, 0, b, 0, b.Length); System.IO.File.WriteAllBytes(Path.Combine(Scene.Folder, File), b);
            return File;
        }
    }
    public struct CombineInstance { public Mesh mesh; public Matrix4x4 transform; }
    public sealed class MeshFilter : Component { public Mesh sharedMesh; }

    public class Texture : Object { }
    public enum RenderTextureFormat { Default }
    public enum FilterMode { Bilinear }
    public enum TextureWrapMode { Clamp }
    public sealed class RenderTexture : Texture
    {
        public readonly int width, height;
        public FilterMode filterMode; public TextureWrapMode wrapMode;
        public int Number; static int made;
        public RenderTexture(int width, int height, int deep, RenderTextureFormat format) { this.width = width; this.height = height; Number = made++; }
        public void Release() { }
    }

    public sealed class Shader : Object
    {
        static readonly List<string> names = new List<string>();
        public static readonly Dictionary<string, float[]> Globals = new Dictionary<string, float[]>();
        public static int PropertyToID(string name) { int i = names.IndexOf(name); if (i < 0) { i = names.Count; names.Add(name); } return i; }
        public static string Name(int id) => names[id];
        public static void SetGlobalVector(int id, Vector4 v) => Globals[names[id]] = new[] { v.x, v.y, v.z, v.w };
        public static void SetGlobalVectorArray(int id, Vector4[] all) => Globals[names[id]] = all.SelectMany(v => new[] { v.x, v.y, v.z, v.w }).ToArray();
    }
    public sealed class Material : Object
    {
        public Shader shader;
        public readonly Dictionary<string, float[]> Values = new Dictionary<string, float[]>();
        public Material(Shader s) { shader = s; }
        public void SetVector(int id, Vector4 v) => Values[Shader.Name(id)] = new[] { v.x, v.y, v.z, v.w };
    }
    public sealed class MaterialPropertyBlock
    {
        public readonly Dictionary<string, float[]> Values = new Dictionary<string, float[]>();
        public void Clear() => Values.Clear();
        public void SetVector(int id, Vector4 v) => Values[Shader.Name(id)] = new[] { v.x, v.y, v.z, v.w };
        public void SetTexture(int id, Texture t) => Values[Shader.Name(id)] = new[] { (float)((RenderTexture)t).Number };
    }

    public class Renderer : Component
    {
        public bool enabled = true, receiveShadows = true;
        public Material sharedMaterial;
        public ShadowCastingMode shadowCastingMode = ShadowCastingMode.On;
        public LightProbeUsage lightProbeUsage; public ReflectionProbeUsage reflectionProbeUsage; public MotionVectorGenerationMode motionVectorGenerationMode;
        public Dictionary<string, float[]> Own = new Dictionary<string, float[]>();
        public void SetPropertyBlock(MaterialPropertyBlock b) => Own = new Dictionary<string, float[]>(b.Values);
    }
    public sealed class MeshRenderer : Renderer { }
    public enum MotionVectorGenerationMode { ForceNoMotion }

    public enum LightRenderMode { ForcePixel }
    public sealed class Light : Behaviour
    {
        public bool Spot; public float range, spotAngle, intensity, shadowStrength, shadowBias, shadowNormalBias, shadowNearPlane;
        public LightRenderMode renderMode; public int cullingMask; public Color color;
    }
    public enum CameraClearFlags { SolidColor }
    public sealed class Camera : Behaviour
    {
        public float nearClipPlane = 0.3f, farClipPlane = 1000f, fieldOfView = 60f, aspect = Scene.Aspect;
        public CameraClearFlags clearFlags; public Color backgroundColor; public bool allowHDR, allowMSAA, useOcclusionCulling; public RenderTexture targetTexture;
        public void Render() => Scene.Shoot(this);
        public Vector3 WorldToViewportPoint(Vector3 at)
        {
            var p = Quaternion.Inverse(transform.rotation) * (at - transform.position); float k = 0.5f / (Mathf.Tan(fieldOfView * Mathf.Deg2Rad / 2f) * p.z);
            return new Vector3(0.5f + p.x * k / aspect, 0.5f + p.y * k, p.z);
        }
    }

    public enum ColorSpace { Gamma, Linear }
    public static class QualitySettings { public static ColorSpace activeColorSpace = ColorSpace.Gamma; }
    public sealed class TextAsset : Object { public string text; }
    public static class Resources
    {
        static Dictionary<string, Dictionary<string, Scene.Part>> models;
        public static T Load<T>(string path) where T : Object
        {
            string name = path.Substring(path.IndexOf('/') + 1);
            if (typeof(T) == typeof(Shader)) return (T)(Object)new Shader { name = name };
            if (typeof(T) == typeof(TextAsset)) return (T)(Object)new TextAsset { text = File.ReadAllText(Path.Combine(Application.dataPath, "Resources", path + ".txt")) };
            models ??= JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, Scene.Part>>>(File.ReadAllText(Path.Combine(Scene.Folder, "models.json")));
            var root = new GameObject(name); root.SetActive(false);
            foreach (var p in models[name])
            {
                var go = new GameObject(p.Key); go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(p.Value.pivot[0], p.Value.pivot[1], p.Value.pivot[2]);
                go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // how Unity turns what has z up
                go.AddComponent<MeshFilter>().sharedMesh = new Mesh { name = p.Key, File = p.Value.file };
            }
            return (T)(Object)root;
        }
    }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }
    public enum LightProbeUsage { Off }
    public enum ReflectionProbeUsage { Off }
    public enum IndexFormat { UInt16, UInt32 }
}

/// <summary>What was seen, one camera after another.</summary>
public static class Scene
{
    public sealed class Part { public string file { get; set; } public int count { get; set; } public float[] pivot { get; set; } }
    public static float Aspect = 16f / 9f;
    public static string Folder => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Art", "ProbableCause", "work", "frames");
    public static readonly List<string> Shots = new List<string>();
    public static readonly Dictionary<GameObject, int> Layers = new Dictionary<GameObject, int>(); // of the menu's picture
    static string N(float v) => v.ToString("0.######", CultureInfo.InvariantCulture);
    static string L(IEnumerable<float> v) => "[" + string.Join(",", v.Select(N)) + "]";
    static string L(Vector3 v) => L(new[] { v.x, v.y, v.z });
    static string L(Matrix4x4 m) => L(new[] { m.m00, m.m01, m.m02, m.m03, m.m10, m.m11, m.m12, m.m13, m.m20, m.m21, m.m22, m.m23 });
    static string T(Dictionary<string, float[]> all) => "{" + string.Join(",", all.Select(p => $"\"{p.Key}\":{L(p.Value)}")) + "}";

    public static void Shoot(Camera c, string extra = "")
    {
        var things = new List<string>(); var lights = new List<string>();
        foreach (var go in GameObject.All)
        {
            var r = go.GetComponent<MeshRenderer>();
            if (r != null && r.enabled && go.activeInHierarchy && go.GetComponent<MeshFilter>()?.sharedMesh is Mesh mesh)
            {
                var values = new Dictionary<string, float[]>(r.sharedMaterial.Values); foreach (var p in r.Own) values[p.Key] = p.Value;
                things.Add($"{{\"name\":\"{go.name}\",\"layer\":{(Layers.TryGetValue(go, out int n) ? n : 0)},\"mesh\":\"{mesh.Kept()}\",\"shader\":\"{r.sharedMaterial.shader.name}\",\"casts\":{(int)r.shadowCastingMode},\"gets\":{(r.receiveShadows ? 1 : 0)},\"at\":{L(go.transform.localToWorldMatrix)},\"own\":{T(values)}}}");
            }
            var l = go.GetComponent<Light>();
            if (l != null && l.enabled && go.activeInHierarchy) lights.Add($"{{\"spot\":{(l.Spot ? "true" : "false")},\"at\":{L(go.transform.position)},\"way\":{L(go.transform.forward)},\"up\":{L(go.transform.rotation * Vector3.up)},\"range\":{N(l.range)},\"angle\":{N(l.spotAngle)},\"near\":{N(l.shadowNearPlane)}}}");
        }
        var t = c.transform; var turn = t.rotation;
        Shots.Add($"{{\"target\":{(c.targetTexture == null ? "null" : L(new float[] { c.targetTexture.Number, c.targetTexture.width, c.targetTexture.height }))},\"at\":{L(t.position)},\"axes\":[{L(turn * Vector3.right)},{L(turn * Vector3.up)},{L(turn * Vector3.forward)}],"
            + $"\"fov\":{N(c.fieldOfView)},\"aspect\":{N(c.aspect)},\"near\":{N(c.nearClipPlane)},\"far\":{N(c.farClipPlane)},{extra}\"globals\":{T(Shader.Globals)},\"lights\":[{string.Join(",", lights)}],\"things\":[\n{string.Join(",\n", things)}]}}");
    }
}

// ---------------------------------------------------------------- the game's own helpers

public sealed class PostFx : MonoBehaviour
{
    public static bool On => true;
    public float Bloom, Vignette, Saturation, Contrast, Rush, Fringe, Occlusion, Grain;
    public void Set(float bloom, float threshold, float vignette, float saturation, float contrast) { Bloom = bloom; Vignette = vignette; Saturation = saturation; Contrast = contrast; }
}
public sealed class PlayerView : MonoBehaviour { public int Player; }

public static class Make
{
    public static readonly Color[] PlayerColors = { new Color(1.00f, 0.36f, 0.32f), new Color(0.28f, 0.62f, 1.00f) };
    public static Material LitBase => throw new InvalidOperationException("a model or shader is missing");
    public static Color Vary(Color c, float amount) => c;
    public static void Atmosphere(Color sky, Color equator, Color ground, Color fog, float density) { }
    static Light New(Transform root, string name, bool spot) { var l = new GameObject(name).AddComponent<Light>(); l.transform.SetParent(root, false); l.Spot = spot; return l; }
    public static Light Sun(Transform root, Color color, float intensity, Vector3 euler) { var l = New(root, "Sun", false); l.transform.localRotation = Quaternion.Euler(euler); return l; }
    public static Light Spot(Transform root, Vector3 at, Color color, float range, float angle, float intensity) { var l = New(root, "Spot", true); l.range = range; l.spotAngle = angle; return l; }
    public static Camera Cam(Transform root, string name, Color back) { var c = new GameObject(name).AddComponent<Camera>(); c.transform.SetParent(root, false); c.gameObject.AddComponent<PostFx>(); return c; }
}

public static class Fx
{
    public static void Smoke(Transform root, Vector3 at, Color c, float from, float to, float life, Vector3 way, float drag = 1f, int layer = 0) { }
    public static void Mote(Transform root, Vector3 at, Color c, Vector3 size, Vector3 way, float life, float spin = 90f) { }
    public static void Shake(Component camera, float amount) { }
}

public static class UI { public static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a); }

/// <summary>Each player has a machine of their own here: Frames.cs says whose turn it is.</summary>
public static class GameManager { public static int Whose; public static Rect? ViewportFor(int player) => player == Whose ? new Rect(0f, 0f, 1f, 1f) : (Rect?)null; }

public sealed class NetSession { public static NetSession Instance => null; public Vector2 LookOffset; }

namespace TrafficStop
{
    using TrafficStop.Sim;
    public sealed class CauseHud { public delegate bool Finder(int player, Vector3 at, out Vector2 where); public CauseHud(Finder f) { } public void React(CauseState s, Moment m) { } public void Draw(CauseState s, float over) { } }
    public sealed class CauseAudio { public CauseAudio(GameObject host) { } public void React(CauseState s, Moment m) { } public void Update(CauseState s, CauseEye[] eyes, CauseRoad road, float over, float dt) { } }
}
