// What Taken's view needs of Unity, for as long as it only has to be written down: things that hang on each other, meshes, materials with
// their numbers, lights and cameras. Vectors and turns are in Tools/Tests/Unity.cs, what's drawn over the picture is in Hud.cs.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine.Rendering;

namespace UnityEngine
{
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color black => new Color(0f, 0f, 0f);
        public static Color yellow => new Color(1f, 0.92f, 0.016f);
        public static Color clear => new Color(0f, 0f, 0f, 0f);
        static float Real(float v) => v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
        public Color linear => new Color(Real(r), Real(g), Real(b), a);
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
        public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k);
        public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a);
        public static implicit operator Color32(Color c) => new Color32((byte)Mathf.RoundToInt(255f * Mathf.Clamp01(c.r)), (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(c.g)), (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(c.b)), (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(c.a)));
    }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public struct Bounds
    {
        public Vector3 center, size;
        public Bounds(Vector3 center, Vector3 size) { this.center = center; this.size = size; }
        public void Expand(float by) => size += Vector3.one * by;
    }

    public class Object
    {
        string own = "";
        public string name { get => this is Component c && c.gameObject != null ? c.gameObject.own : own; set { if (this is Component c && c.gameObject != null) c.gameObject.own = value; else own = value; } }
        public HideFlags hideFlags;
        public static void Destroy(Object o) { if (o is GameObject g) { g.SetActive(false); GameObject.All.Remove(g); } else if (o is Component c) c.gameObject.Parts.Remove(c); }
        public static void DestroyImmediate(Object o) => Destroy(o);
    }
    public enum HideFlags { None, DontUnloadUnusedAsset, HideAndDontSave }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class => gameObject.GetComponent<T>();
        public T AddComponent<T>() where T : Component, new() => gameObject.AddComponent<T>();
        public T[] GetComponentsInChildren<T>(bool all = false) where T : class => gameObject.GetComponentsInChildren<T>(all);
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public sealed class RequireComponent : Attribute { public RequireComponent(Type t) { } }

    public sealed class GameObject : Object
    {
        public static readonly List<GameObject> All = new List<GameObject>();
        public readonly List<Component> Parts = new List<Component>();
        public readonly Transform transform;
        public int layer;
        public bool activeSelf { get; private set; } = true;
        public bool activeInHierarchy => activeSelf && (transform.parent == null || transform.parent.gameObject.activeInHierarchy);
        public GameObject(string name = "") { this.name = name; transform = new Transform { gameObject = this }; All.Add(this); }
        public void SetActive(bool on) => activeSelf = on;
        public T AddComponent<T>() where T : Component, new()
        {
            var c = new T { gameObject = this };
            Parts.Add(c);
            typeof(T).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.Invoke(c, null);
            return c;
        }
        public T GetComponent<T>() where T : class => typeof(T) == typeof(Transform) ? transform as T : Parts.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool all = false) where T : class
        {
            var l = new List<T>(Parts.OfType<T>());
            foreach (var t in transform.Children) l.AddRange(t.gameObject.GetComponentsInChildren<T>(all));
            return l.ToArray();
        }
    }

    public sealed class Transform : Component
    {
        public readonly List<Transform> Children = new List<Transform>();
        public Transform parent { get; private set; }
        public Vector3 localPosition, localScale = Vector3.one;
        public Quaternion localRotation = Quaternion.identity;
        public void SetParent(Transform p, bool stay = true) { parent?.Children.Remove(this); parent = p; p?.Children.Add(this); }
        public Matrix4x4 localToWorldMatrix { get { var m = Matrix4x4.TRS(localPosition, localRotation, localScale); return parent == null ? m : parent.localToWorldMatrix * m; } }
        public Vector3 position { get => localToWorldMatrix.At; set => localPosition = parent == null ? value : parent.localToWorldMatrix.inverse.MultiplyPoint3x4(value); }
        public Quaternion rotation { get => parent == null ? localRotation : parent.rotation * localRotation; set => localRotation = parent == null ? value : Quaternion.Inverse(parent.rotation) * value; }
        public Vector3 lossyScale => parent == null ? localScale : Vector3.Scale(parent.lossyScale, localScale);
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public void SetPositionAndRotation(Vector3 at, Quaternion turn) { position = at; rotation = turn; }
    }

    public sealed class Mesh : Object
    {
        static int count;
        public readonly int Number = count++;
        public string Source;                    // file and part, if it came out of a file
        public Vector3[] vertices = new Vector3[0], normals = new Vector3[0];
        public Vector2[] uv = new Vector2[0], uv2 = new Vector2[0];
        public Vector4[] tangents = new Vector4[0];
        public Color32[] colors32 = new Color32[0];
        public int[] triangles = new int[0];
        public Bounds bounds;
        public IndexFormat indexFormat;
        public bool Changed = true;
        public void MarkDynamic() { }
        public void Clear(bool keep = true) { vertices = normals = new Vector3[0]; triangles = new int[0]; Changed = true; }
        public void SetVertices(List<Vector3> v) { vertices = v.ToArray(); Changed = true; }
        public void SetNormals(List<Vector3> v) => normals = v.ToArray();
        public void SetTangents(List<Vector4> v) => tangents = v.ToArray();
        public void SetUVs(int n, List<Vector2> v) { if (n == 0) uv = v.ToArray(); else uv2 = v.ToArray(); }
        public void SetColors(List<Color32> v) => colors32 = v.ToArray();
        public void SetTriangles(List<int> v, int part, bool measure = true) => triangles = v.ToArray();
        public void RecalculateBounds() { }
        public void UploadMeshData(bool forget) { }
    }
    public sealed class MeshFilter : Component { public Mesh sharedMesh; public Mesh mesh { get => sharedMesh; set => sharedMesh = value; } }
    public class Renderer : Component
    {
        public bool enabled = true, receiveShadows = true;
        public ShadowCastingMode shadowCastingMode = ShadowCastingMode.On;
        public LightProbeUsage lightProbeUsage;
        public ReflectionProbeUsage reflectionProbeUsage;
        public MotionVectorGenerationMode motionVectorGenerationMode;
        public Material sharedMaterial;
        public Material material { get => sharedMaterial; set => sharedMaterial = value; }
        public Dictionary<string, float[]> Own = new Dictionary<string, float[]>();
        public void SetPropertyBlock(MaterialPropertyBlock b) => Own = new Dictionary<string, float[]>(b.Values);
    }
    public sealed class MeshRenderer : Renderer { }

    public class Texture : Object { public FilterMode filterMode; public TextureWrapMode wrapMode; public int width, height; }
    public sealed class Texture2D : Texture
    {
        public byte[] Pixels;
        public Texture2D(int w, int h, TextureFormat f = TextureFormat.RGBA32, bool mips = false, bool linear = false) { width = w; height = h; }
        public void SetPixels32(Color32[] px) => Pixels = px.SelectMany(p => new[] { p.r, p.g, p.b, p.a }).ToArray();
        public void Apply(bool mips = false, bool forget = false) { }
        public static readonly Texture2D whiteTexture = new Texture2D(1, 1), blackTexture = new Texture2D(1, 1);
    }
    public enum TextureFormat { RGBA32 }
    public enum TextureWrapMode { Clamp, Repeat }
    public enum FilterMode { Point, Bilinear, Trilinear }

    /// <summary>What it wants done to the picture is only noted: press.py does it.</summary>
    public enum RenderTextureFormat { ARGB32, R8, Default }
    public enum RenderTextureReadWrite { Default, Linear, sRGB }
    public sealed class RenderTexture : Texture
    {
        static int count;
        public string Name;
        public RenderTextureFormat format;
        public RenderTextureReadWrite Way;
        public static RenderTexture GetTemporary(int w, int h, int depth = 0, RenderTextureFormat f = RenderTextureFormat.Default, RenderTextureReadWrite way = RenderTextureReadWrite.Default) => new RenderTexture { width = w, height = h, format = f, Way = way, Name = "t" + count++ };
        public static void ReleaseTemporary(RenderTexture t) { }
    }
    public static class Graphics
    {
        public static TextWriter Out = TextWriter.Null;
        static string S(RenderTexture t) => t == null ? "null" : $"{t.Name}:{t.width}:{t.height}:{t.format}:{t.Way}:{t.filterMode}";
        public static void Blit(Texture from, RenderTexture to) => Out.WriteLine("copy " + S((RenderTexture)from) + " " + S(to));
        public static void Blit(Texture from, RenderTexture to, Material m, int pass = 0) => Out.WriteLine("blit " + S((RenderTexture)from) + " " + S(to) + " " + m.shader.name + " " + pass + " " + Written.All(m.Values) + " " + string.Join(";", m.Textures.Select(q => q.Key + "=" + S(q.Value as RenderTexture))));
    }

    public sealed class Shader : Object
    {
        static readonly List<string> ids = new List<string>();
        public static readonly Dictionary<string, float[]> Globals = new Dictionary<string, float[]>();
        public static readonly Dictionary<string, Texture> GlobalTextures = new Dictionary<string, Texture>();
        public bool isSupported => true;
        public static int PropertyToID(string name) { int i = ids.IndexOf(name); if (i >= 0) return i; ids.Add(name); return ids.Count - 1; }
        public static string Name(int id) => ids[id];
        public static void SetGlobalVector(int id, Vector4 v) => Globals[ids[id]] = new[] { v.x, v.y, v.z, v.w };
        public static void SetGlobalFloat(int id, float v) => Globals[ids[id]] = new[] { v };
        public static void SetGlobalVectorArray(int id, Vector4[] v) => Globals[ids[id]] = v.SelectMany(q => new[] { q.x, q.y, q.z, q.w }).ToArray();
        public static void SetGlobalTexture(int id, Texture t) => GlobalTextures[ids[id]] = t;
    }
    public sealed class Material : Object
    {
        public Shader shader;
        public int renderQueue = -1;
        public readonly Dictionary<string, float[]> Values = new Dictionary<string, float[]>();
        public readonly Dictionary<string, Texture> Textures = new Dictionary<string, Texture>();
        public Material(Shader s) { shader = s; }
        public void SetVector(int id, Vector4 v) => Values[Shader.Name(id)] = new[] { v.x, v.y, v.z, v.w };
        public void SetVector(string name, Vector4 v) => Values[name] = new[] { v.x, v.y, v.z, v.w };
        public void SetFloat(int id, float v) => Values[Shader.Name(id)] = new[] { v };
        public void SetTexture(int id, Texture t) => Textures[Shader.Name(id)] = t;
    }
    public sealed class MaterialPropertyBlock
    {
        public readonly Dictionary<string, float[]> Values = new Dictionary<string, float[]>();
        public void Clear() => Values.Clear();
        public void SetVector(int id, Vector4 v) => Values[Shader.Name(id)] = new[] { v.x, v.y, v.z, v.w };
        public void SetVector(string name, Vector4 v) => Values[name] = new[] { v.x, v.y, v.z, v.w };
    }

    public enum LightType { Spot, Directional, Point }
    public enum LightShadows { None, Hard, Soft }
    public enum LightRenderMode { Auto, ForcePixel }
    public sealed class Light : Behaviour
    {
        public LightType type;
        public Color color;
        public float intensity, range, spotAngle, shadowStrength, shadowBias, shadowNormalBias, shadowNearPlane;
        public LightShadows shadows;
        public LightRenderMode renderMode;
        public int cullingMask;
    }

    [Flags] public enum DepthTextureMode { None = 0, Depth = 1 }
    public sealed class Camera : Behaviour
    {
        public float nearClipPlane = 0.3f, farClipPlane = 1000f, fieldOfView = 60f, depth;
        public Rect rect = new Rect(0f, 0f, 1f, 1f);
        public bool allowHDR, allowMSAA;
        public DepthTextureMode depthTextureMode;
        public Color backgroundColor;
        public int pixelWidth => Mathf.RoundToInt(Screen.width * rect.width);
        public int pixelHeight => Mathf.RoundToInt(Screen.height * rect.height);
        public float aspect => (float)pixelWidth / pixelHeight;
        public Vector3 WorldToViewportPoint(Vector3 p)
        {
            var q = Quaternion.Inverse(transform.rotation) * (p - transform.position);
            float t = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            return new Vector3(0.5f + 0.5f * q.x / (q.z * t * aspect), 0.5f + 0.5f * q.y / (q.z * t), q.z);
        }
    }

    public static class Screen { public static int width = 1920, height = 1080; }
    public static class QualitySettings { public static ColorSpace activeColorSpace = ColorSpace.Gamma; }
    public enum ColorSpace { Gamma, Linear }
    public static class Time { public static float unscaledTime, time, timeScale = 1f, deltaTime, unscaledDeltaTime; public static int frameCount; }

    public static class Random
    {
        static readonly System.Random luck = new System.Random(3);
        public static float value => (float)luck.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => luck.Next(a, b);
        public static Vector3 insideUnitSphere { get { while (true) { var v = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)); if (v.sqrMagnitude <= 1f) return v; } } }
        public static Vector2 insideUnitCircle { get { while (true) { var v = new Vector2(Range(-1f, 1f), Range(-1f, 1f)); if (v.sqrMagnitude <= 1f) return v; } } }
    }

    /// <summary>Models come from what press.py took out of the .fbx files, shaders are only a name.</summary>
    public static class Resources
    {
        public static string Folder = ".";
        public static T Load<T>(string path) where T : Object
        {
            string name = Path.GetFileName(path);
            if (typeof(T) == typeof(Shader)) return new Shader { name = name } as T;
            string file = Path.Combine(Folder, name + ".model");
            if (typeof(T) != typeof(GameObject) || !File.Exists(file)) return null;
            var root = new GameObject(name);
            using var r = new BinaryReader(File.OpenRead(file));
            for (int parts = r.ReadInt32(); parts > 0; parts--)
            {
                var go = new GameObject(r.ReadString());
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                // As Unity reads them: the file has z up and centimetres.
                go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                go.transform.localScale = Vector3.one * 100f;
                int n = r.ReadInt32(), m = r.ReadInt32();
                var mesh = new Mesh { name = go.name, Source = name + "/" + go.name, vertices = new Vector3[n], normals = new Vector3[n], uv = new Vector2[n], uv2 = new Vector2[n], colors32 = new Color32[n], triangles = new int[m] };
                for (int i = 0; i < n; i++)
                {
                    mesh.vertices[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); mesh.normals[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    mesh.uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); mesh.uv2[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                    mesh.colors32[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
                }
                for (int i = 0; i < m; i++) mesh.triangles[i] = r.ReadInt32();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
            }
            foreach (var t in root.GetComponentsInChildren<MeshFilter>()) GameObject.All.Remove(t.gameObject);
            GameObject.All.Remove(root);
            return root as T;
        }
        public static void UnloadUnusedAssets() { }
    }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }
    public enum LightProbeUsage { Off }
    public enum ReflectionProbeUsage { Off }
    public enum IndexFormat { UInt16, UInt32 }
    public enum AmbientMode { Trilight }
}
namespace UnityEngine { public enum MotionVectorGenerationMode { ForceNoMotion } }

/// <summary>Numbers as text.</summary>
public static class Written
{
    public static string S(float v) => v.ToString("G7", CultureInfo.InvariantCulture);
    public static string All(IEnumerable<float> v) => string.Join(",", v.Select(S));
    public static string All(Dictionary<string, float[]> v) => v.Count == 0 ? "-" : string.Join(";", v.Select(q => q.Key + "=" + All(q.Value)));
    public static string M(UnityEngine.Matrix4x4 m) => All(new[] { m.m00, m.m01, m.m02, m.m03, m.m10, m.m11, m.m12, m.m13, m.m20, m.m21, m.m22, m.m23 });
}

// ---------------------------------------------------------------- of the rest of the game

public static class Make
{
    public static readonly UnityEngine.Color[] PlayerColors = { new UnityEngine.Color(1.00f, 0.36f, 0.32f), new UnityEngine.Color(0.28f, 0.62f, 1.00f) };
    public static readonly UnityEngine.Material LitBase = new UnityEngine.Material(new UnityEngine.Shader { name = "none" });
    static UnityEngine.Light Light(UnityEngine.Transform parent, UnityEngine.LightType type, UnityEngine.Color c, float strength)
    {
        var go = new UnityEngine.GameObject("Light"); go.transform.SetParent(parent, false);
        var l = go.AddComponent<UnityEngine.Light>(); l.type = type; l.color = c; l.intensity = strength; l.shadows = UnityEngine.LightShadows.Soft;
        return l;
    }
    public static UnityEngine.Light Sun(UnityEngine.Transform parent, UnityEngine.Color c, float strength, UnityEngine.Vector3 euler) { var l = Light(parent, UnityEngine.LightType.Directional, c, strength); l.transform.rotation = UnityEngine.Quaternion.Euler(euler); return l; }
    public static UnityEngine.Light Spot(UnityEngine.Transform parent, UnityEngine.Vector3 at, UnityEngine.Color c, float range, float angle, float strength) { var l = Light(parent, UnityEngine.LightType.Spot, c, strength); l.transform.localPosition = at; l.range = range; l.spotAngle = angle; return l; }
    public static UnityEngine.Camera Cam(UnityEngine.Transform parent, string name, UnityEngine.Color back) { var go = new UnityEngine.GameObject(name); go.transform.SetParent(parent, false); var c = go.AddComponent<UnityEngine.Camera>(); go.AddComponent<PostFx>(); return c; }
    public static void Atmosphere(UnityEngine.Color a, UnityEngine.Color b, UnityEngine.Color c, UnityEngine.Color d, float e) { }
}
public class PostFx : UnityEngine.MonoBehaviour { }
public class PlayerView : UnityEngine.MonoBehaviour
{
    public int Player;
    public void Place() { var r = GameManager.ViewportFor(Player); var c = GetComponent<UnityEngine.Camera>(); c.enabled = r.HasValue; if (r.HasValue) c.rect = r.Value; }
}
public static class Fx { public static float Shaken; public static void Shake(UnityEngine.Component cam, float much) => Shaken = much; }
public class NetSession { public static NetSession Instance; public UnityEngine.Vector2 LookOffset; }
public static class GameManager
{
    /// <summary>Who is looking: 0, 1, or -1 for both on one screen.</summary>
    public static int Who = 0;
    public static UnityEngine.Rect? ViewportFor(int p) => Who < 0 ? new UnityEngine.Rect(p * 0.5f, 0f, 0.5f, 1f) : p == Who ? new UnityEngine.Rect(0f, 0f, 1f, 1f) : (UnityEngine.Rect?)null;
}
namespace Abduction
{
    public sealed class TakenAudio
    {
        public TakenAudio(UnityEngine.GameObject host) { }
        public void React(TakenState s, Sim.Moment m) { }
        public void Update(TakenState s, TakenEye[] eyes, UnityEngine.Vector3 ship, float over, float dt) { }
    }
}
