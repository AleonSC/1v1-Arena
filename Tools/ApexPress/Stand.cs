// What Apex Rush's view needs of Unity, for as long as it only has to be written down: things that hang on each other, meshes, materials with
// their numbers and cameras. Vectors and turns are in Tools/Tests/Unity.cs. Press.cs writes all of it down, press.js draws it.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Rendering;

namespace UnityEngine
{
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color grey => new Color(0.5f, 0.5f, 0.5f);
        public static Color black => new Color(0f, 0f, 0f);
        public static Color red => new Color(1f, 0f, 0f);
        public static Color green => new Color(0f, 1f, 0f);
        public static Color clear => new Color(0f, 0f, 0f, 0f);
        static float Real(float v) => v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
        public Color linear => new Color(Real(r), Real(g), Real(b), a);
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return x * (1f - t) + y * t; }
        public static Color HSVToRGB(float h, float s, float v) { float F(float n) { float k = (n + h * 6f) % 6f; return v - v * s * Mathf.Max(0f, Mathf.Min(1f, Mathf.Min(k, 4f - k))); } return new Color(F(5f), F(3f), F(1f)); }
        public static Color operator +(Color c, Color d) => new Color(c.r + d.r, c.g + d.g, c.b + d.b, c.a + d.a);
        public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k);
        public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a);
    }
    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        static byte B(float v) => (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(v));
        public static implicit operator Color32(Color c) => new Color32(B(c.r), B(c.g), B(c.b), B(c.a));
        public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
    }
    public struct Bounds
    {
        public Vector3 center, size;
        public Bounds(Vector3 center, Vector3 size) { this.center = center; this.size = size; }
        public Vector3 min => center - size * 0.5f;
        public Vector3 max => center + size * 0.5f;
        public float SqrDistance(Vector3 p) => (p - Vector3.Min(Vector3.Max(p, min), max)).sqrMagnitude;
    }

    public class Object
    {
        public string name { get; set; } = "";
        public HideFlags hideFlags;
        public static void Destroy(Object o) { if (o is GameObject g) g.SetActive(false); }
    }
    public enum HideFlags { None, HideAndDontSave, DontUnloadUnusedAsset, DontSave }
    public sealed class TextAsset : Object { public byte[] bytes; }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public sealed class RequireComponent : Attribute { public RequireComponent(Type t) { } }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class => gameObject.GetComponent<T>();
        public T[] GetComponentsInChildren<T>(bool off = false) where T : class => gameObject.GetComponentsInChildren<T>(off);
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }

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
            Say(c, "Awake");
            return c;
        }
        public static object Say(Component c, string what, params object[] with) => c.GetType().GetMethod(what, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.Invoke(c, with);
        public T[] GetComponentsInChildren<T>(bool off = false) where T : class => All.Where(g => (off || g.activeInHierarchy) && g.transform.Under(transform)).SelectMany(g => typeof(T) == typeof(Transform) ? new Component[] { g.transform } : g.Parts.AsEnumerable()).OfType<T>().ToArray();
        public T GetComponent<T>() where T : class => typeof(T) == typeof(Transform) ? transform as T : Parts.OfType<T>().FirstOrDefault();
    }

    public sealed class Transform : Component
    {
        public Transform parent { get; private set; }
        public Vector3 localPosition, localScale = Vector3.one;
        public Quaternion localRotation = Quaternion.identity;
        public bool Under(Transform p) { for (var t = this; t != null; t = t.parent) if (t == p) return true; return false; }
        public void SetParent(Transform p, bool stay = true) => parent = p;
        public Matrix4x4 localToWorldMatrix { get { var m = Matrix4x4.TRS(localPosition, localRotation, localScale); return parent == null ? m : parent.localToWorldMatrix * m; } }
        public Vector3 position { get => localToWorldMatrix.At; set => localPosition = parent == null ? value : parent.localToWorldMatrix.inverse.MultiplyPoint3x4(value); }
        public Quaternion rotation { get => parent == null ? localRotation : parent.rotation * localRotation; set => localRotation = parent == null ? value : Quaternion.Inverse(parent.rotation) * value; }
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public Vector3 TransformPoint(Vector3 p) => localToWorldMatrix.MultiplyPoint3x4(p);
        public Vector3 TransformDirection(Vector3 d) => rotation * d;
        public void SetPositionAndRotation(Vector3 at, Quaternion turn) { position = at; rotation = turn; }
    }

    public sealed class Mesh : Object
    {
        static int count;
        public readonly int Number = count++;
        public int Version;
        public Vector3[] vertices = new Vector3[0], Normals = new Vector3[0];
        public Color32[] Colors = new Color32[0];
        public Vector3[] normals { get => Normals; set => Normals = value; }
        public readonly Vector4[][] More = new Vector4[3][];
        public int[] triangles = new int[0];
        public Bounds bounds;
        public IndexFormat indexFormat;
        public void MarkDynamic() { }
        public void Clear() { vertices = Normals = new Vector3[0]; Colors = new Color32[0]; More[0] = More[1] = More[2] = null; triangles = new int[0]; Version++; }
        public void SetNormals(Vector3[] v) => Normals = (Vector3[])v.Clone();
        public void SetVertices(List<Vector3> v) => SetVertices(v.ToArray());
        public void SetVertices(Vector3[] v) { vertices = (Vector3[])v.Clone(); Version++; }
        public void SetNormals(List<Vector3> v) => Normals = v.ToArray();
        public void SetColors(List<Color32> v) => Colors = v.ToArray();
        public void SetColors(List<Color> v) => Colors = v.Select(c => (Color32)c).ToArray();
        public void SetColors(Color32[] v) => Colors = (Color32[])v.Clone();
        public void SetUVs(int n, List<Vector4> v) => More[n] = v.ToArray();
        public void SetUVs(int n, List<Vector2> v) => More[n] = v.Select(p => new Vector4(p.x, p.y, 0f, 1f)).ToArray();
        public void SetUVs(int n, Vector4[] v) => More[n] = (Vector4[])v.Clone();
        public void SetUVs(int n, List<Vector3> v) => More[n] = v.Select(p => new Vector4(p.x, p.y, p.z, 1f)).ToArray();
        public void SetTriangles(List<int> v, int part) => triangles = v.ToArray();
        public void SetTriangles(int[] v, int part) => triangles = (int[])v.Clone();
        public void UploadMeshData(bool forget) { }
        public void RecalculateBounds()
        {
            Vector3 a = vertices[0], b = a;
            foreach (var p in vertices) { a = Vector3.Min(a, p); b = Vector3.Max(b, p); }
            bounds = new Bounds((a + b) * 0.5f, b - a);
        }
    }
    public sealed class MeshFilter : Component { public Mesh sharedMesh; }
    public class Renderer : Component
    {
        public bool enabled = true, receiveShadows = true;
        public ShadowCastingMode shadowCastingMode = ShadowCastingMode.On;
        public LightProbeUsage lightProbeUsage;
        public ReflectionProbeUsage reflectionProbeUsage;
        public Material sharedMaterial;
        public Dictionary<string, float[]> Own;
        public Dictionary<string, Texture> OwnTextures;
        public void SetPropertyBlock(MaterialPropertyBlock b) { Own = b?.Values.ToDictionary(p => p.Key, p => (float[])p.Value.Clone()); OwnTextures = b != null && b.Textures.Count > 0 ? new Dictionary<string, Texture>(b.Textures) : null; }
        /// <summary>Good enough for things that are not turned.</summary>
        public Bounds bounds { get { var b = GetComponent<MeshFilter>().sharedMesh.bounds; b.center += transform.position; return b; } }
    }
    public sealed class MeshRenderer : Renderer { }
    public enum LineAlignment { View, TransformZ }
    public sealed class TrailRenderer : Renderer
    {
        public float time, startWidth, endWidth, minVertexDistance;
        public bool emitting;
        public Color startColor, endColor;
        public LineAlignment alignment;
        public readonly List<(Vector3 at, float when)> Points = new List<(Vector3, float)>();
        public void Clear() => Points.Clear();
        public void Follow(float now)
        {
            Points.RemoveAll(p => p.when < now - time);
            if (emitting && (Points.Count == 0 || (Points[Points.Count - 1].at - transform.position).sqrMagnitude > minVertexDistance * minVertexDistance)) Points.Add((transform.position, now));
        }
    }

    public class Texture : Object { public FilterMode filterMode; public TextureWrapMode wrapMode; public int width, height, anisoLevel; }
    public sealed class Texture2D : Texture
    {
        public Color32[] Pixels;
        /// <summary>Or numbers: one, two or four for each pixel.</summary>
        public byte[] Raw;
        public bool Full => Pixels != null || Raw != null;
        public int Version;
        public Texture2D(int w, int h, TextureFormat f = TextureFormat.RGBA32, bool mips = false, bool linear = false) { width = w; height = h; }
        public void SetPixels32(Color32[] px) { Pixels = (Color32[])px.Clone(); Version++; }
        public void SetPixelData<T>(T[] all, int mip) where T : struct { Raw = new byte[Buffer.ByteLength(all)]; Buffer.BlockCopy(all, 0, Raw, 0, Raw.Length); Version++; }
        public void Apply(bool mips = false, bool forget = false) { }
        public static readonly Texture2D whiteTexture = new Texture2D(1, 1) { name = "white" }, blackTexture = new Texture2D(1, 1) { name = "black" };
    }
    /// <summary>Its pixels just as they're handed over, a list of bytes or of halves.</summary>
    public sealed class Texture3D : Texture
    {
        public readonly int depth;
        public byte[] Raw;
        public int Version;
        public Texture3D(int w, int h, int d, Experimental.Rendering.GraphicsFormat f, Experimental.Rendering.TextureCreationFlags flags) { width = w; height = h; depth = d; }
        public void SetPixelData<T>(T[] all, int mip) where T : struct { Raw = new byte[Buffer.ByteLength(all)]; Buffer.BlockCopy(all, 0, Raw, 0, Raw.Length); Version++; }
        public void Apply(bool mips = false) { }
    }
    public enum TextureFormat { RGBA32, RGFloat, RFloat, RGBAFloat }
    public enum TextureWrapMode { Clamp, Repeat }
    public enum FilterMode { Point, Bilinear, Trilinear }

    public enum RenderTextureFormat { ARGB32, Default, DefaultHDR, ARGBHalf }
    public enum RenderTextureReadWrite { Default, Linear, sRGB }
    public sealed class RenderTexture : Texture
    {
        static int count;
        public RenderTextureFormat format;
        public int antiAliasing;
        public bool useMipMap;
        public RenderTexture() { }
        public RenderTexture(int w, int h, int depth, RenderTextureFormat f) { width = w; height = h; format = f; }
        public RenderTexture(int w, int h, int depth, RenderTextureFormat f, RenderTextureReadWrite way) { width = w; height = h; format = f; }
        public void Release() { }
        public void Create() { }
        /// <summary>Never: what is painted once is painted for every picture.</summary>
        public bool IsCreated() => false;
        public static RenderTexture GetTemporary(int w, int h, int depth = 0, RenderTextureFormat f = RenderTextureFormat.Default, RenderTextureReadWrite way = RenderTextureReadWrite.Default) => new RenderTexture { width = w, height = h, format = f, name = "t" + count++ };
        public static void ReleaseTemporary(RenderTexture t) { }
    }
    /// <summary>What it wants done to the picture is only noted.</summary>
    public static class Graphics
    {
        public sealed class Step { public string shader; public Texture from; public RenderTexture to; public int pass; public Dictionary<string, float[]> values; public Dictionary<string, Texture> textures; }
        public static readonly List<Step> Steps = new List<Step>();
        public static void Blit(Texture from, RenderTexture to) => throw new NotSupportedException();
        public static void Blit(Texture from, RenderTexture to, Material m, int pass = 0) => Steps.Add(new Step { shader = m.shader.name, from = from, to = to, pass = pass, values = m.Values.ToDictionary(p => p.Key, p => (float[])p.Value.Clone()), textures = new Dictionary<string, Texture>(m.Textures) });
    }

    public sealed class Shader : Object
    {
        static readonly List<string> ids = new List<string>();
        public static readonly Dictionary<string, float[]> Globals = new Dictionary<string, float[]>();
        public static readonly Dictionary<string, Texture> GlobalTextures = new Dictionary<string, Texture>();
        public static readonly HashSet<string> Keywords = new HashSet<string>();
        public bool isSupported => true;
        public static int PropertyToID(string name) { int i = ids.IndexOf(name); if (i >= 0) return i; ids.Add(name); return ids.Count - 1; }
        public static string Name(int id) => ids[id];
        public static void EnableKeyword(string word) => Keywords.Add(word);
        public static void DisableKeyword(string word) => Keywords.Remove(word);
        public static void SetGlobalFloat(string name, float v) => Globals[name] = new[] { v };
        public static void SetGlobalFloat(int id, float v) => SetGlobalFloat(ids[id], v);
        public static void SetGlobalVector(int id, Vector4 v) => Globals[ids[id]] = new[] { v.x, v.y, v.z, v.w };
        public static void SetGlobalVector(string name, Vector4 v) => Globals[name] = new[] { v.x, v.y, v.z, v.w };
        public static void SetGlobalVectorArray(int id, Vector4[] v) => SetGlobalVectorArray(ids[id], v);
        public static void SetGlobalVectorArray(string name, Vector4[] v) => Globals[name] = Flat(v);
        public static void SetGlobalTexture(string name, Texture t) => GlobalTextures[name] = t;
        public static float[] Flat(Vector4[] v) => v.SelectMany(q => new[] { q.x, q.y, q.z, q.w }).ToArray();
    }
    public class MaterialPropertyBlock
    {
        public readonly Dictionary<string, float[]> Values = new Dictionary<string, float[]>();
        public void SetVector(string name, Vector4 v) => Values[name] = new[] { v.x, v.y, v.z, v.w };
        public void SetVector(int id, Vector4 v) => SetVector(Shader.Name(id), v);
        public void SetFloat(string name, float v) => Values[name] = new[] { v };
        public void SetFloat(int id, float v) => SetFloat(Shader.Name(id), v);
        public void SetVectorArray(int id, Vector4[] v) => Values[Shader.Name(id)] = Shader.Flat(v);
        public readonly Dictionary<string, Texture> Textures = new Dictionary<string, Texture>();
        public void SetTexture(int id, Texture t) => Textures[Shader.Name(id)] = t;
        public void Clear() { Values.Clear(); Textures.Clear(); }
    }
    public sealed class Material : Object
    {
        public readonly Shader shader;
        public int renderQueue = -1;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        public Dictionary<string, float[]> Values => block.Values;
        public readonly Dictionary<string, Texture> Textures = new Dictionary<string, Texture>();
        public Material(Shader s) { shader = s; }
        public void SetVector(string name, Vector4 v) => block.SetVector(name, v);
        public void SetVector(int id, Vector4 v) => block.SetVector(id, v);
        public void SetColor(string name, Color c) => block.SetVector(name, c);
        public void SetFloat(string name, float v) => block.SetFloat(name, v);
        public void SetFloat(int id, float v) => block.SetFloat(id, v);
        public void SetVectorArray(int id, Vector4[] v) => block.SetVectorArray(id, v);
        public void SetVectorArray(string name, Vector4[] v) => block.SetVectorArray(Shader.PropertyToID(name), v);
        public void SetTexture(string name, Texture t) => Textures[name] = t;
        public void SetTexture(int id, Texture t) => Textures[Shader.Name(id)] = t;
    }

    public sealed class Light : Behaviour { public float shadowStrength, shadowBias, shadowNormalBias; public int cullingMask = -1; }
    [Flags] public enum DepthTextureMode { None = 0, Depth = 1 }
    public enum CameraClearFlags { Skybox, SolidColor }
    public enum RenderingPath { UsePlayerSettings, Forward }
    public enum ColorSpace { Gamma, Linear }
    public static class QualitySettings { public static ColorSpace activeColorSpace => ColorSpace.Gamma; }
    public sealed class Camera : Behaviour
    {
        public float nearClipPlane = 0.3f, farClipPlane = 1000f, fieldOfView = 60f;
        public Rect rect = new Rect(0f, 0f, 1f, 1f);
        public int cullingMask = -1;
        public DepthTextureMode depthTextureMode;
        public CameraClearFlags clearFlags;
        public Color backgroundColor;
        public bool allowHDR, allowMSAA, useOcclusionCulling;
        /// <summary>A picture that one camera makes for the others isn't made here: the tool shoots it itself (Paper.Shoot).</summary>
        public void Render() { }
        public float depth;
        public RenderingPath renderingPath;
        public RenderTexture targetTexture;
        float asked;
        public int pixelWidth => targetTexture != null ? targetTexture.width : Mathf.RoundToInt(Screen.width * rect.width);
        public int pixelHeight => targetTexture != null ? targetTexture.height : Mathf.RoundToInt(Screen.height * rect.height);
        public float aspect { get => asked > 0f ? asked : (float)pixelWidth / pixelHeight; set => asked = value; }
        public Vector3 WorldToViewportPoint(Vector3 p)
        {
            var q = Quaternion.Inverse(transform.rotation) * (p - transform.position);
            float t = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            return new Vector3(0.5f + 0.5f * q.x / (q.z * t * aspect), 0.5f + 0.5f * q.y / (q.z * t), q.z);
        }
    }

    public static class Screen { public static int width = 1920, height = 1080; }
    public static class Time { public static float time, unscaledTime, timeScale = 1f, deltaTime; public static float unscaledDeltaTime => deltaTime; }
    public static class RenderSettings { public static Material skybox; }
    public static class PlayerPrefs { public static float GetFloat(string key, float other) => other; public static void SetFloat(string key, float v) { } }

    public static class Random
    {
        static readonly System.Random luck = new System.Random(3);
        public static float value => (float)luck.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => luck.Next(a, b);
        public static Quaternion rotation => Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), Range(0f, 360f));
        public static Vector3 insideUnitSphere { get { while (true) { var v = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)); if (v.sqrMagnitude <= 1f) return v; } } }
        public static Vector3 onUnitSphere { get { while (true) { var v = insideUnitSphere; if (v.sqrMagnitude > 0.01f) return v.normalized; } } }
    }

    public static class Resources
    {
        /// <summary>Where the files are that aren't shaders.</summary>
        public static string Folder;
        /// <summary>For a game whose pictures are files: reads one of them. Without it, they are taken for shaders that do nothing.</summary>
        public static Func<string, Texture2D> Pictures;
        public static T Load<T>(string path) where T : Object => typeof(T) == typeof(Texture2D) && Pictures != null ? Pictures(path) as T : typeof(T) == typeof(TextAsset) ? new TextAsset { bytes = System.IO.File.ReadAllBytes(System.IO.Path.Combine(Folder, path + ".bytes")) } as T : typeof(T).Name == "Font" ? Named(System.Activator.CreateInstance<T>(), path) : new Shader { name = path } as T;
        static T Named<T>(T what, string name) where T : Object { what.name = name; return what; }
        public static void UnloadUnusedAssets() { }
    }

    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public static partial class GUI { public static Matrix4x4 matrix = Matrix4x4.identity; }
    public static class GUIUtility { public static void RotateAroundPivot(float angle, Vector2 round) { } }
}

namespace UnityEngine.Experimental.Rendering
{
    public enum GraphicsFormat { R8_UNorm, R8G8_UNorm, R16G16B16A16_SFloat }
    public enum TextureCreationFlags { None }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On }
    public enum LightProbeUsage { Off }
    public enum ReflectionProbeUsage { Off }
    public enum IndexFormat { UInt16, UInt32 }
    public enum CompareFunction { Disabled, Never, Less, Equal, LessEqual, Greater, NotEqual, GreaterEqual, Always }
}
