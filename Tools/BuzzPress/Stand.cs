// As ../SkatePress/Stand.cs, and a little more: what Buzz Off's view needs of Unity and of the rest of the game, for as long as it only has to be written down: things that hang on each
// other, meshes, materials with their numbers and cameras. Vectors and turns are in Tools/Tests/Unity.cs. Press.cs writes all of it down.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using UnityEngine.Rendering;

namespace UnityEngine
{
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color black => new Color(0f, 0f, 0f);
        public static Color clear => new Color(0f, 0f, 0f, 0f);
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return x * (1f - t) + y * t; }
        public static Color HSVToRGB(float h, float s, float v) { float F(float n) { float k = (n + h * 6f) % 6f; return v - v * s * Mathf.Max(0f, Mathf.Min(1f, Mathf.Min(k, 4f - k))); } return new Color(F(5f), F(3f), F(1f)); }
        public static Color operator +(Color c, Color d) => new Color(c.r + d.r, c.g + d.g, c.b + d.b, c.a + d.a);
        public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k);
        static float Lin(float c) => c * (c * (c * 0.305306011f + 0.682171111f) + 0.012522878f);
        public Color linear => new Color(Lin(r), Lin(g), Lin(b), a);
        public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a);
    }
    public struct Bounds { public Vector3 center, size; public Bounds(Vector3 center, Vector3 size) { this.center = center; this.size = size; } }

    public class Object
    {
        string own = "";
        public string name { get => this is Component c && c.gameObject != null ? c.gameObject.own : own; set { if (this is Component c && c.gameObject != null) c.gameObject.own = value; else own = value; } }
        public HideFlags hideFlags;
        public static bool operator ==(Object a, Object b) => ReferenceEquals(a, b);
        public static bool operator !=(Object a, Object b) => !ReferenceEquals(a, b);
        public override bool Equals(object o) => ReferenceEquals(this, o);
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
        public static void Destroy(Object o) { if (o is GameObject g) { g.SetActive(false); g.transform.SetParent(null); } }
        public static T Instantiate<T>(T what, Transform parent, bool stay) where T : Object { var g = (what as GameObject).Copy(); g.transform.SetParent(parent, false); return g as T; }
    }
    public enum HideFlags { None, DontUnloadUnusedAsset, HideAndDontSave, DontSave }
    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class => gameObject.GetComponent<T>();
        public T[] GetComponentsInChildren<T>(bool all = false) where T : class => gameObject.GetComponentsInChildren<T>(all);
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public sealed class RequireComponent : Attribute { public RequireComponent(Type t) { } }

    public sealed class GameObject : Object
    {
        public readonly List<Component> Parts = new List<Component>();
        public readonly Transform transform;
        public int layer;
        public bool activeSelf { get; private set; } = true;
        public GameObject(string name = "") { this.name = name; transform = new Transform { gameObject = this }; }
        public void SetActive(bool on) => activeSelf = on;
        public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this }; Parts.Add(c); Say(c, "Awake"); return c; }
        public static void Say(Component c, string what, params object[] with) => c.GetType().GetMethod(what, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(c, with);
        public T GetComponent<T>() where T : class => typeof(T) == typeof(Transform) ? transform as T : Parts.OfType<T>().FirstOrDefault();
        public void GetComponentsInChildren<T>(bool all, List<T> into) where T : class { into.Clear(); into.AddRange(GetComponentsInChildren<T>(all)); }
        public T[] GetComponentsInChildren<T>(bool all = false) where T : class
        {
            if (!all && !activeSelf) return new T[0];
            var l = new List<T>(Parts.OfType<T>());
            if (transform is T me) l.Add(me);
            foreach (var t in transform.Children) l.AddRange(t.gameObject.GetComponentsInChildren<T>(all));
            return l.ToArray();
        }
        public GameObject Copy()
        {
            var g = new GameObject(name);
            g.transform.localPosition = transform.localPosition; g.transform.localRotation = transform.localRotation; g.transform.localScale = transform.localScale;
            foreach (var p in Parts)
                if (p is MeshFilter f) g.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;
                else if (p is SkinnedMeshRenderer s) g.AddComponent<SkinnedMeshRenderer>().sharedMesh = s.sharedMesh;
                else if (p is MeshRenderer) g.AddComponent<MeshRenderer>();
            foreach (var t in transform.Children) t.gameObject.Copy().transform.SetParent(g.transform, false);
            foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s.Holder = g.transform;
            return g;
        }
    }
    public sealed class Transform : Component
    {
        public readonly List<Transform> Children = new List<Transform>();
        public Transform parent { get; private set; }
        public Vector3 localPosition, localScale = Vector3.one;
        public Quaternion localRotation = Quaternion.identity;
        public void SetParent(Transform p, bool stay = true)
        {
            Vector3 at = position; var turn = rotation;
            parent?.Children.Remove(this); parent = p; p?.Children.Add(this);
            if (stay && p != null) { position = at; rotation = turn; }
        }
        public Matrix4x4 localToWorldMatrix { get { var m = Matrix4x4.TRS(localPosition, localRotation, localScale); return parent is null ? m : parent.localToWorldMatrix * m; } }
        public Vector3 position { get => localToWorldMatrix.MultiplyPoint3x4(Vector3.zero); set => localPosition = parent is null ? value : parent.localToWorldMatrix.inverse.MultiplyPoint3x4(value); }
        public Quaternion rotation { get => parent is null ? localRotation : parent.rotation * localRotation; set => localRotation = parent is null ? value : Quaternion.Inverse(parent.rotation) * value; }
        public Vector3 lossyScale => parent is null ? localScale : Vector3.Scale(parent.lossyScale, localScale);
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public Vector3 TransformPoint(Vector3 p) => localToWorldMatrix.MultiplyPoint3x4(p);
        public Vector3 InverseTransformPoint(Vector3 p) => localToWorldMatrix.inverse.MultiplyPoint3x4(p);
        public void SetPositionAndRotation(Vector3 at, Quaternion turn) { position = at; rotation = turn; }
    }

    public sealed class Mesh : Object
    {
        public Model From; public Part Piece;  // if it came out of a file
        public Vector3[] vertices = new Vector3[0], normals = new Vector3[0];
        public Color[] colors = new Color[0];
        public Vector2[] uv = new Vector2[0], uv2 = new Vector2[0];
        public int[] triangles = new int[0];
        public Bounds bounds;
        public IndexFormat indexFormat;
        public void MarkDynamic() { }
        public void Clear(bool keep = true) { vertices = normals = new Vector3[0]; triangles = new int[0]; }
        public void SetVertices(Vector3[] v, int from, int n, MeshUpdateFlags f = 0) => vertices = v[from..(from + n)];
        public void SetColors(Color[] v, int from, int n, MeshUpdateFlags f = 0) => colors = v[from..(from + n)];
        public void SetUVs(int k, Vector2[] v, int from, int n, MeshUpdateFlags f = 0) { if (k == 0) uv = v[from..(from + n)]; else uv2 = v[from..(from + n)]; }
        public void SetIndices(int[] v, int from, int n, MeshTopology t, int part, bool measure) => triangles = v[from..(from + n)];
    }
    public enum MeshTopology { Triangles }
    public sealed class MeshFilter : Component { public Mesh sharedMesh; }
    public class Renderer : Component
    {
        public bool enabled = true, receiveShadows = true, forceRenderingOff;
        public ShadowCastingMode shadowCastingMode; public LightProbeUsage lightProbeUsage; public ReflectionProbeUsage reflectionProbeUsage; public MotionVectorGenerationMode motionVectorGenerationMode;
        public Material[] sharedMaterials = new Material[0];
        public Material sharedMaterial { get => sharedMaterials.FirstOrDefault(); set => sharedMaterials = new[] { value }; }
        public Dictionary<string, float[]> Own;
        public void SetPropertyBlock(MaterialPropertyBlock b) => Own = new Dictionary<string, float[]>(b.Values);
    }
    public sealed class MeshRenderer : Renderer { }
    public sealed class SkinnedMeshRenderer : Renderer { public Mesh sharedMesh; public bool updateWhenOffscreen; public SkinQuality quality; public Transform Holder; }
    public enum SkinQuality { Bone4 }
    public enum MotionVectorGenerationMode { ForceNoMotion }

    public class Texture : Object { public FilterMode filterMode; public int width, height; }
    public sealed class Texture2D : Texture { public string Path; public static readonly Texture2D whiteTexture = new Texture2D { name = "white" }, blackTexture = new Texture2D { name = "black" }; }
    public enum FilterMode { Point, Bilinear }
    public enum RenderTextureFormat { ARGB32, R8, Default, DefaultHDR, ARGBHalf }
    public enum RenderTextureReadWrite { Default, Linear, sRGB }
    public sealed class RenderTexture : Texture
    {
        static int count;
        public RenderTextureFormat format;
        public static RenderTexture GetTemporary(int w, int h, int depth = 0, RenderTextureFormat f = RenderTextureFormat.Default, RenderTextureReadWrite way = RenderTextureReadWrite.Default) => new RenderTexture { width = w, height = h, format = f, name = "t" + count++ };
        public static void ReleaseTemporary(RenderTexture t) { }
    }
    public static class Graphics
    {
        public static readonly List<object> Steps = new List<object>();
        public static readonly List<(Mesh mesh, Material look, Matrix4x4 at, Dictionary<string, float[]> own)> Drawn = new List<(Mesh, Material, Matrix4x4, Dictionary<string, float[]>)>();
        public static void Blit(Texture from, RenderTexture to, Material m = null, int pass = 0) => Steps.Add(new { from = from.name, to = to?.name, width = to?.width ?? Screen.width, height = to?.height ?? Screen.height, fromWidth = from.width, fromHeight = from.height, pass, values = new Dictionary<string, float[]>(m.Values), textures = m.Textures.ToDictionary(p => p.Key, p => p.Value.name) });
        public static void DrawMeshInstanced(Mesh mesh, int part, Material m, Matrix4x4[] at, int n, MaterialPropertyBlock b, ShadowCastingMode shadows, bool takes)
        {
            for (int i = 0; i < n; i++) Drawn.Add((mesh, m, at[i], b.Values.ToDictionary(p => p.Key, p => p.Value.Skip(i * 4).Take(4).ToArray())));
        }
        public static void DrawMesh(Mesh mesh, Matrix4x4 at, Material m, int layer, Camera eye, int part, MaterialPropertyBlock b, ShadowCastingMode shadows, bool takes) => Drawn.Add((mesh, m, at, new Dictionary<string, float[]>(b.Values)));
    }
    public static class SystemInfo { public static bool supportsInstancing => true; }

    public sealed class Shader : Object
    {
        static readonly List<string> ids = new List<string>();
        public static readonly Dictionary<string, float[]> Globals = new Dictionary<string, float[]>();
        public static readonly Dictionary<string, Texture> GlobalTextures = new Dictionary<string, Texture>();
        public bool isSupported => true;
        public static int PropertyToID(string name) { int i = ids.IndexOf(name); if (i >= 0) return i; ids.Add(name); return ids.Count - 1; }
        public static string Name(int id) => ids[id];
        public static void SetGlobalVector(int id, Vector4 v) => Globals[ids[id]] = new[] { v.x, v.y, v.z, v.w };
        public static void SetGlobalVectorArray(int id, Vector4[] v) => Globals[ids[id]] = v.SelectMany(q => new[] { q.x, q.y, q.z, q.w }).ToArray();
        public static void SetGlobalTexture(string name, Texture t) => GlobalTextures[name] = t;
    }
    public sealed class Material : Object
    {
        public Shader shader; public int renderQueue = -1; public bool enableInstancing;
        public readonly Dictionary<string, float[]> Values = new Dictionary<string, float[]>();
        public readonly Dictionary<string, Texture> Textures = new Dictionary<string, Texture>();
        public Material(Shader s) { shader = s; }
        public void SetVector(string name, Vector4 v) => Values[name] = new[] { v.x, v.y, v.z, v.w };
        public void SetColor(string name, Color v) => Values[name] = new[] { v.r, v.g, v.b, v.a };
        public void SetFloat(string name, float v) => Values[name] = new[] { v };
        public void SetTexture(string name, Texture t) => Textures[name] = t;
    }
    public sealed class MaterialPropertyBlock
    {
        public readonly Dictionary<string, float[]> Values = new Dictionary<string, float[]>();
        public void SetVector(int id, Vector4 v) => Values[Shader.Name(id)] = new[] { v.x, v.y, v.z, v.w };
        public void SetVectorArray(int id, Vector4[] v) => Values[Shader.Name(id)] = v.SelectMany(q => new[] { q.x, q.y, q.z, q.w }).ToArray();
    }

    [Flags] public enum DepthTextureMode { None = 0, Depth = 1 }
    public sealed class Camera : Behaviour
    {
        public float nearClipPlane = 0.3f, farClipPlane = 1000f, fieldOfView = 60f;
        public DepthTextureMode depthTextureMode;
        public int pixelWidth => Screen.width;
        public int pixelHeight => Screen.height;
        public float aspect => (float)pixelWidth / pixelHeight;
        public Vector3 WorldToViewportPoint(Vector3 p) { var q = WorldToScreenPoint(p); return new Vector3(q.x / pixelWidth, q.y / pixelHeight, q.z); }
        public Vector3 WorldToScreenPoint(Vector3 p)
        {
            var q = transform.InverseTransformPoint(p); float k = 0.5f * pixelHeight / Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1e-4f, Mathf.Abs(q.z));
            return new Vector3(pixelWidth * 0.5f + q.x * k, pixelHeight * 0.5f + q.y * k, q.z);
        }
    }
    public static class Screen { public static int width = 1920, height = 1080; }
    public static class QualitySettings { public static ColorSpace activeColorSpace = ColorSpace.Gamma; }
    public enum ColorSpace { Gamma, Linear }
    public static class Time { public static float unscaledTime, time, deltaTime; }
    public static class Random
    {
        static readonly System.Random luck = new System.Random(3);
        public static float value => (float)luck.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => luck.Next(a, b);
        public static Vector3 insideUnitSphere { get { while (true) { var v = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)); if (v.sqrMagnitude <= 1f) return v; } } }
        public static Vector3 onUnitSphere => insideUnitSphere.normalized;
        public static Vector2 insideUnitCircle { get { var v = insideUnitSphere; return new Vector2(v.x, v.y); } }
    }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }

    public sealed class TextAsset : Object { public string text; public byte[] bytes; }
    /// <summary>What models.py has made of a model.</summary>
    public sealed class Model { public string File; public List<Joint> bones { get; set; } public List<Part> parts { get; set; } }
    public sealed class Joint { public string name { get; set; } public float[] at { get; set; } }
    public sealed class Part { public string name { get; set; } public long at { get; set; } public int vertices { get; set; } public int indices { get; set; } public float[] middle { get; set; } public float[] low { get; set; } public float[] high { get; set; } public long weights { get; set; } }

    public static class Resources
    {
        public static string Folder, Models;
        static readonly Dictionary<string, Object> kept = new Dictionary<string, Object>();
        public static T Load<T>(string path) where T : Object
        {
            if (kept.TryGetValue(path + typeof(T), out var o)) return o as T;
            string file = Path.Combine(Folder, path);
            if (typeof(T) == typeof(Shader)) o = File.Exists(file + ".shader") ? new Shader { name = path } : null;
            else if (typeof(T) == typeof(TextAsset)) o = File.Exists(file + ".txt") ? new TextAsset { text = File.ReadAllText(file + ".txt") } : File.Exists(file + ".bytes") ? new TextAsset { bytes = File.ReadAllBytes(file + ".bytes") } : null;
            else if (typeof(T) == typeof(Texture2D)) o = File.Exists(file + ".png") ? new Texture2D { name = path, Path = file + ".png" } : null;
            else o = Read(path.Substring(path.IndexOf('/') + 1));
            return (kept[path + typeof(T)] = o) as T;
        }
        static Vector3 V(float[] v) => new Vector3(v[0], v[1], v[2]);
        static GameObject Read(string name)
        {
            string file = Path.Combine(Models, name + ".json");
            if (!File.Exists(file)) { if (File.Exists(Path.Combine(Folder, "BuzzOff", name + ".fbx"))) throw new Exception("python3 models.py " + name); return null; }
            var m = JsonSerializer.Deserialize<Model>(File.ReadAllText(file)); m.File = name + ".bin";
            var root = new GameObject(name);
            foreach (var b in m.bones) { var g = new GameObject(b.name); g.transform.localPosition = V(b.at); g.transform.SetParent(root.transform, false); }
            foreach (var p in m.parts)
            {
                var g = new GameObject(p.name); g.transform.localPosition = V(p.middle); g.transform.SetParent(root.transform, false);
                var mesh = new Mesh { name = p.name, From = m, Piece = p, bounds = new Bounds((V(p.low) + V(p.high)) / 2f, V(p.high) - V(p.low)) };
                if (m.bones.Count > 0) g.AddComponent<SkinnedMeshRenderer>().sharedMesh = mesh;
                else { g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>(); }
            }
            return root;
        }
    }
}
namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On }
    public enum LightProbeUsage { Off }
    public enum ReflectionProbeUsage { Off }
    public enum IndexFormat { UInt16, UInt32 }
    public enum CompareFunction { Equal = 3, Always = 8 }
    [Flags] public enum MeshUpdateFlags { None, DontValidateIndices, DontRecalculateBounds = 8 }
}

// ---------------------------------------------------------------- of the rest of the game

public static class Make
{
    public static readonly UnityEngine.Color[] PlayerColors = { new UnityEngine.Color(1.00f, 0.36f, 0.32f), new UnityEngine.Color(0.28f, 0.62f, 1.00f) };
    public static readonly UnityEngine.Material LitBase = new UnityEngine.Material(new UnityEngine.Shader { name = "none" });
    public static UnityEngine.Color Hex(string s) { float B(int i) => Convert.ToInt32(s.Substring(i, 2), 16) / 255f; return new UnityEngine.Color(B(1), B(3), B(5)); }
    public static UnityEngine.Camera Cam(UnityEngine.Transform parent, string name, UnityEngine.Color back) { var go = new UnityEngine.GameObject(name); go.transform.SetParent(parent, false); var c = go.AddComponent<UnityEngine.Camera>(); go.AddComponent<PostFx>(); return c; }
    public static void Atmosphere(UnityEngine.Color a, UnityEngine.Color b, UnityEngine.Color c, UnityEngine.Color d, float e) { }
}
public class PlayerView : UnityEngine.MonoBehaviour { public int Player; }
public static class Fx { public static void Shake(UnityEngine.Component cam, float much) { } }
public static class GameManager
{
    /// <summary>Who is looking: 0 or 1.</summary>
    public static int Who;
    public static UnityEngine.Rect? ViewportFor(int p) => p == Who ? new UnityEngine.Rect(0f, 0f, 1f, 1f) : (UnityEngine.Rect?)null;
}
public static class Controls { public static bool OnPad; public static string Say(string keys, string pad = null) => OnPad && pad != null ? pad : keys; }

/// <summary>What the HUD draws: lettering, plates and rings, roughly where they are.</summary>
public static class UI
{
    public static readonly List<object[]> Drawn = new List<object[]>();
    public static float W => UnityEngine.Screen.width / (UnityEngine.Screen.height / 1080f);
    public const float H = 1080f;
    public static readonly UnityEngine.Color Muted = new UnityEngine.Color(0.72f, 0.75f, 0.82f), Danger = new UnityEngine.Color(1f, 0.32f, 0.27f), Ink = new UnityEngine.Color(0.05f, 0.06f, 0.09f);
    public static float Scale => UnityEngine.Screen.height / 1080f;
    public static void Title(UnityEngine.Rect r, string text, int size, UnityEngine.Color c) => Text(r, text, size, c);
    public static void Vignette(UnityEngine.Rect r, UnityEngine.Color c) { }
    public static void Corners(UnityEngine.Rect r, UnityEngine.Color c) { }
    static void Put(string what, UnityEngine.Rect r, UnityEngine.Color c, params object[] more) { if (c.a > 0.002f) Drawn.Add(new object[] { what, r.x, r.y, r.width, r.height, c.r, c.g, c.b, c.a }.Concat(more).ToArray()); }
    static UnityEngine.Rect Round(UnityEngine.Vector2 at, float radius) => new UnityEngine.Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f);
    public static void Fill(UnityEngine.Rect r, UnityEngine.Color c) => Put("fill", r, c);
    public static void Panel(UnityEngine.Rect r, UnityEngine.Color c, bool tight = false) => Put("fill", r, c);
    public static void Bar(UnityEngine.Rect r, float much, UnityEngine.Color c) { Put("fill", r, new UnityEngine.Color(0f, 0f, 0f, 0.5f)); Put("fill", new UnityEngine.Rect(r.x, r.y, r.width * much, r.height), c); }
    public static void Circle(UnityEngine.Rect r, UnityEngine.Color c) => Put("circle", r, c);
    public static void Circle(UnityEngine.Vector2 at, float radius, UnityEngine.Color c) => Put("circle", Round(at, radius), c);
    public static void Glow(UnityEngine.Vector2 at, float radius, UnityEngine.Color c) => Put("glow", Round(at, radius), c);
    public static void Glow(UnityEngine.Rect r, UnityEngine.Color c) => Put("glow", r, c);
    public static void Text(UnityEngine.Rect r, string text, int size, UnityEngine.Color c, UnityEngine.TextAnchor align = UnityEngine.TextAnchor.MiddleCenter, bool bold = true, int outline = 2) => Put("text", r, c, size, (int)align, outline, text);
    public static UnityEngine.Color Alpha(UnityEngine.Color c, float a) { c.a = a; return c; }
    public static float Pulse(float speed) => 0.5f + 0.5f * UnityEngine.Mathf.Sin(UnityEngine.Time.unscaledTime * speed);
}
