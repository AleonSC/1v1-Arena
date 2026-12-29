// As much of Unity as Ripcord needs to put its scene together. Nothing is drawn: Press.cs writes down what there is, and
// Art/Ripcord/press.py makes a picture of that. Vectors and turns are in Tools/Tests/Unity.cs, what is drawn over the picture in Hud.cs.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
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
        static float Real(float v) => v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
        static float Seen(float v) => v <= 0.0031308f ? v * 12.92f : 1.055f * Mathf.Pow(v, 1f / 2.4f) - 0.055f;
        public Color linear => new Color(Real(r), Real(g), Real(b), a);
        public Color gamma => new Color(Seen(r), Seen(g), Seen(b), a);
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
        public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k);
        public static Color operator *(Color c, Color k) => new Color(c.r * k.r, c.g * k.g, c.b * k.b, c.a * k.a);
        public static Color operator +(Color c, Color k) => new Color(c.r + k.r, c.g + k.g, c.b + k.b, c.a + k.a);
        public static bool operator ==(Color c, Color k) => c.r == k.r && c.g == k.g && c.b == k.b && c.a == k.a;
        public static bool operator !=(Color c, Color k) => !(c == k);
        public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a);
        public static implicit operator Color(Vector4 c) => new Color(c.x, c.y, c.z, c.w);
    }
    public static class ColorUtility { public static string ToHtmlStringRGB(Color c) => $"{(int)Mathf.Round(c.r * 255f):X2}{(int)Mathf.Round(c.g * 255f):X2}{(int)Mathf.Round(c.b * 255f):X2}"; }
    public struct Bounds { public Vector3 center, size; public Vector3 extents => size * 0.5f; public Bounds(Vector3 center, Vector3 size) { this.center = center; this.size = size; } }

    public static class Random
    {
        static System.Random dice = new System.Random(5);
        public static void Seed(int n) => dice = new System.Random(n);
        public static float value => (float)dice.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => dice.Next(a, b);
        public static Vector3 insideUnitSphere { get { while (true) { var v = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)); if (v.sqrMagnitude <= 1f) return v; } } }
        public static Vector3 onUnitSphere => insideUnitSphere.normalized;
    }
    public static class Time { public static float unscaledTime, time, deltaTime, unscaledDeltaTime, timeScale = 1f; public static int frameCount; }
    public static class Screen { public static int width = 1920, height = 1080; }

    // ---------------------------------------------------------------- things and where they are

    public enum HideFlags { None, DontSave, DontUnloadUnusedAsset, HideAndDontSave }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public sealed class RequireComponent : Attribute { public RequireComponent(Type t) { } }

    public class Object
    {
        string own = "";
        public string name { get => this is Component c && c.gameObject != null ? c.gameObject.own : own; set { if (this is Component c && c.gameObject != null) c.gameObject.own = value; else own = value; } }
        public HideFlags hideFlags;
        public static void Destroy(Object o)
        {
            if (o is GameObject g) { g.SetActive(false); g.transform.SetParent(null, false); g.Gone = true; }
            else if (o is Component c) c.gameObject.Parts.Remove(c);
        }
        public static T Instantiate<T>(T o, Transform parent = null, bool stay = false) where T : Object
        {
            if (o is GameObject g) { var copy = g.Copy(); copy.transform.SetParent(parent, stay); return copy as T; }
            if (o is Component c) { var copy = c.gameObject.Copy(); copy.transform.SetParent(parent, stay); return copy.Parts[c.gameObject.Parts.IndexOf(c)] as T; }
            if (o is Mesh m) return m.Copy() as T;
            throw new NotSupportedException();
        }
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public virtual Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class => gameObject.GetComponent<T>();
        public T[] GetComponentsInChildren<T>(bool all = false) where T : class => gameObject.GetComponentsInChildren<T>(all);
        public virtual void Take(Component from, Dictionary<Transform, Transform> now) { }
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }

    public sealed class GameObject : Object
    {
        public readonly List<Component> Parts = new List<Component>();
        public readonly Transform transform;
        public int layer;
        public bool Gone;
        public bool activeSelf { get; private set; } = true;
        public bool activeInHierarchy => !Gone && activeSelf && (transform.parent == null || transform.parent.gameObject.activeInHierarchy);
        public GameObject(string name = "") { this.name = name; transform = new Transform { gameObject = this }; }
        public void SetActive(bool on) => activeSelf = on;
        public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this }; Parts.Add(c); return c; }
        public T GetComponent<T>() where T : class => typeof(T) == typeof(Transform) ? transform as T : Parts.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool all = false) where T : class
        {
            var l = new List<T>();
            void Go(Transform t) { if (!all && !t.gameObject.activeSelf) return; l.AddRange(t.gameObject.Parts.OfType<T>()); foreach (var k in t.Children) Go(k); }
            Go(transform);
            return l.ToArray();
        }
        public GameObject Copy()
        {
            var now = new Dictionary<Transform, Transform>(); var pairs = new List<(Component, Component)>();
            GameObject One(GameObject g)
            {
                var c = new GameObject(g.name) { layer = g.layer }; c.SetActive(g.activeSelf); now[g.transform] = c.transform;
                c.transform.localPosition = g.transform.localPosition; c.transform.localRotation = g.transform.localRotation; c.transform.localScale = g.transform.localScale;
                foreach (var p in g.Parts) { var q = (Component)Activator.CreateInstance(p.GetType()); q.gameObject = c; c.Parts.Add(q); pairs.Add((p, q)); }
                foreach (var k in g.transform.Children) One(k.gameObject).transform.SetParent(c.transform, false);
                return c;
            }
            var made = One(this);
            foreach (var (p, q) in pairs) q.Take(p, now);
            return made;
        }
    }

    /// <summary>Whatever is larger one way than another has nothing turned about on it here, so no shear comes up.</summary>
    public sealed class Transform : Component
    {
        public override Transform transform => this;
        public readonly List<Transform> Children = new List<Transform>();
        public Transform parent { get; private set; }
        public Vector3 localPosition, localScale = Vector3.one;
        public Quaternion localRotation = Quaternion.identity;
        public Matrix4x4 localToWorldMatrix { get { var m = Matrix4x4.TRS(localPosition, localRotation, localScale); return parent == null ? m : parent.localToWorldMatrix * m; } }
        public Matrix4x4 worldToLocalMatrix => localToWorldMatrix.inverse;
        public Vector3 position { get => localToWorldMatrix.At; set => localPosition = parent == null ? value : parent.localToWorldMatrix.inverse.MultiplyPoint3x4(value); }
        public Quaternion rotation { get => parent == null ? localRotation : parent.rotation * localRotation; set => localRotation = parent == null ? value : Quaternion.Inverse(parent.rotation) * value; }
        public Vector3 lossyScale => parent == null ? localScale : Vector3.Scale(parent.lossyScale, localScale);
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public Vector3 TransformPoint(Vector3 p) => localToWorldMatrix.MultiplyPoint3x4(p);
        public Vector3 TransformDirection(Vector3 v) => rotation * v;
        public int childCount => Children.Count; public Transform GetChild(int i) => Children[i];
        public bool IsChildOf(Transform t) => this == t || parent != null && parent.IsChildOf(t);
        public Vector3 InverseTransformPoint(Vector3 p) => localToWorldMatrix.inverse.MultiplyPoint3x4(p);
        public void SetPositionAndRotation(Vector3 at, Quaternion turn) { position = at; rotation = turn; }
        public void SetParent(Transform to, bool stay = true)
        {
            Vector3 at = position, big = lossyScale; var turn = rotation;
            parent?.Children.Remove(this); parent = to; to?.Children.Add(this);
            if (!stay) return;
            position = at; rotation = turn;
            var over = to == null ? Vector3.one : to.lossyScale; localScale = new Vector3(big.x / over.x, big.y / over.y, big.z / over.z);
        }
    }

    // ---------------------------------------------------------------- what they look like

    public struct BoneWeight { public int boneIndex0, boneIndex1, boneIndex2, boneIndex3; public float weight0, weight1, weight2, weight3; }
    public enum MeshTopology { Triangles }

    public sealed class Mesh : Object
    {
        static int count;
        public readonly int Number = count++;
        public int Turns, Written = -1; // how often it has changed, and which of those Press.cs has put into a file
        Vector3[] v = new Vector3[0];
        public Vector3[] vertices { get => v; set { v = value; Turns++; } }
        public Vector3[] normals = new Vector3[0];
        public Color[] colors = new Color[0];
        public readonly Vector4[][] Uv = new Vector4[6][];
        public int[] triangles = new int[0];
        Bounds? told;
        public Bounds bounds
        {
            get
            {
                if (told != null || v.Length == 0) return told ?? default;
                Vector3 a = v[0], b = v[0];
                foreach (var q in v) { a = new Vector3(Math.Min(a.x, q.x), Math.Min(a.y, q.y), Math.Min(a.z, q.z)); b = new Vector3(Math.Max(b.x, q.x), Math.Max(b.y, q.y), Math.Max(b.z, q.z)); }
                return (told = new Bounds((a + b) * 0.5f, b - a)).Value;
            }
            set => told = value;
        }
        public BoneWeight[] boneWeights;
        public Matrix4x4[] bindposes;
        public int subMeshCount => 1;
        static Vector4[] Wide(Vector2[] a) => a?.Select(q => new Vector4(q.x, q.y, 0f, 0f)).ToArray();
        static T[] Part<T>(T[] a, int from, int n) => a.Skip(from).Take(n).ToArray();
        public Vector2[] uv { set => Uv[0] = Wide(value); }
        public Vector2[] uv2 { set => Uv[1] = Wide(value); }
        public Vector2[] uv3 { set => Uv[2] = Wide(value); }
        public bool HasVertexAttribute(VertexAttribute a) => a >= VertexAttribute.TexCoord0 && Uv[a - VertexAttribute.TexCoord0] != null;
        public void GetUVs(int k, List<Vector2> to) { to.Clear(); if (Uv[k] != null) to.AddRange(Uv[k].Select(q => new Vector2(q.x, q.y))); }
        public int[] GetTriangles(int part) => (int[])triangles.Clone();
        public void SetTriangles(int[] t, int part) { triangles = t; Turns++; }
        public void MarkDynamic() { }
        public void Clear(bool keep = true) { v = normals = new Vector3[0]; triangles = new int[0]; Turns++; }
        public void SetVertices(Vector3[] a, int from, int n, MeshUpdateFlags f = 0) { v = Part(a, from, n); Turns++; }
        public void SetColors(Color[] a, int from, int n, MeshUpdateFlags f = 0) => colors = Part(a, from, n);
        public void SetUVs(int k, Vector4[] a, int from, int n, MeshUpdateFlags f = 0) => Uv[k] = Part(a, from, n);
        public void SetIndices(int[] a, int from, int n, MeshTopology t, int part, bool measure = true) => triangles = Part(a, from, n);
        public Mesh Copy()
        {
            var m = new Mesh { name = name, vertices = (Vector3[])v.Clone(), normals = (Vector3[])normals.Clone(), colors = (Color[])colors.Clone(), triangles = (int[])triangles.Clone(), bounds = bounds, boneWeights = boneWeights, bindposes = bindposes };
            for (int i = 0; i < 6; i++) m.Uv[i] = Uv[i];
            return m;
        }
    }
    public sealed class MeshFilter : Component { public Mesh sharedMesh; public override void Take(Component from, Dictionary<Transform, Transform> now) => sharedMesh = ((MeshFilter)from).sharedMesh; }
    public class Renderer : Component
    {
        public bool enabled = true, receiveShadows = true;
        public ShadowCastingMode shadowCastingMode = ShadowCastingMode.On;
        public LightProbeUsage lightProbeUsage; public ReflectionProbeUsage reflectionProbeUsage; public MotionVectorGenerationMode motionVectorGenerationMode;
        public Material sharedMaterial;
        public MaterialPropertyBlock Own = new MaterialPropertyBlock();
        public void SetPropertyBlock(MaterialPropertyBlock b) => Own = b.Copy();
        public void GetPropertyBlock(MaterialPropertyBlock b) => b.Take(Own);
        public override void Take(Component from, Dictionary<Transform, Transform> now)
        {
            var r = (Renderer)from;
            enabled = r.enabled; receiveShadows = r.receiveShadows; shadowCastingMode = r.shadowCastingMode; sharedMaterial = r.sharedMaterial; Own = r.Own.Copy();
        }
    }
    public sealed class MeshRenderer : Renderer { }
    public enum SkinQuality { Bone4 }
    public sealed class SkinnedMeshRenderer : Renderer
    {
        public Mesh sharedMesh; public Transform[] bones; public Transform rootBone; public SkinQuality quality; public bool updateWhenOffscreen, skinnedMotionVectors; public Bounds localBounds;
        public override void Take(Component from, Dictionary<Transform, Transform> now)
        {
            base.Take(from, now);
            var s = (SkinnedMeshRenderer)from; sharedMesh = s.sharedMesh; bones = s.bones; rootBone = s.rootBone;
        }
    }

    public class Texture : Object { public FilterMode filterMode; public TextureWrapMode wrapMode; public int width, height; }
    public sealed class Texture2D : Texture
    {
        public static readonly List<Texture2D> Made = new List<Texture2D>();
        /// <summary>Where it is, under Assets/Resources; or else what is in it.</summary>
        public string File; public Color[] Pixels; public readonly int Number;
        public Texture2D(int w, int h, TextureFormat f = TextureFormat.RGBA32, bool mips = false, bool linear = false) { width = w; height = h; Pixels = new Color[w * h]; Number = Made.Count; Made.Add(this); }
        public Texture2D(string file, int w, int h) { File = file; width = w; height = h; }
        public void SetPixel(int x, int y, Color c) => Pixels[y * width + x] = c;
        public void SetPixels(Color[] c) => Pixels = c;
        public void Apply(bool mips = false, bool forget = false) { }
        static Texture2D Plain(Color c) => new Texture2D(1, 1) { Pixels = new[] { c } };
        public static readonly Texture2D whiteTexture = Plain(Color.white), blackTexture = Plain(Color.black);
        public string Name => File != null ? "file:" + File : "made:" + Number;
    }
    public enum TextureFormat { RGBA32 } public enum TextureWrapMode { Repeat, Clamp } public enum FilterMode { Point, Bilinear, Trilinear }

    /// <summary>What it wants done to the picture is only noted: press.py does it.</summary>
    public enum RenderTextureFormat { ARGB32, R8, Default } public enum RenderTextureReadWrite { Default, Linear, sRGB }
    public sealed class RenderTexture : Texture
    {
        static int count;
        public string Name = "t" + count++;
        public RenderTextureFormat format; public RenderTextureReadWrite Way;
        public RenderTexture(int w, int h, int depth, RenderTextureFormat f, RenderTextureReadWrite way) { width = w; height = h; format = f; Way = way; }
        public static RenderTexture GetTemporary(int w, int h, int depth = 0, RenderTextureFormat f = RenderTextureFormat.Default, RenderTextureReadWrite way = RenderTextureReadWrite.Default) => new RenderTexture(w, h, depth, f, way);
        public static void ReleaseTemporary(RenderTexture t) { }
        public void Release() { }
    }
    public static class Graphics
    {
        public static readonly List<object> Done = new List<object>();
        static object To(RenderTexture t) => t == null ? null : new { name = t.Name, w = t.width, h = t.height, one = t.format == RenderTextureFormat.R8, seen = t.Way != RenderTextureReadWrite.Linear };
        public static void Blit(Texture from, RenderTexture to, Material m, int pass) => Done.Add(new { from = Written.Name(from), to = To(to), shader = m.shader.File, pass, values = m.All.ToDictionary(q => q.Key, q => q.Value), textures = m.Textures.Where(q => q.Value != null).ToDictionary(q => q.Key, q => Written.Name(q.Value)) });
    }

    public sealed class Shader : Object
    {
        static readonly List<string> ids = new List<string>();
        public static readonly Dictionary<string, float[]> Globals = new Dictionary<string, float[]>();
        public static readonly Dictionary<string, Texture> GlobalTextures = new Dictionary<string, Texture>();
        /// <summary>Its Properties, with what they are if nobody says so.</summary>
        public readonly Dictionary<string, float[]> Own = new Dictionary<string, float[]>(); public readonly Dictionary<string, Texture> Pictures = new Dictionary<string, Texture>();
        public readonly HashSet<string> Colours = new HashSet<string>();
        public string File; public int Queue = 2000;
        public static int PropertyToID(string name) { int i = ids.IndexOf(name); if (i >= 0) return i; ids.Add(name); return ids.Count - 1; }
        public static string Name(int id) => ids[id];
        public static void SetGlobalVector(string name, Vector4 v) => Globals[name] = new[] { v.x, v.y, v.z, v.w };
        public static void SetGlobalVector(int id, Vector4 v) => SetGlobalVector(ids[id], v);
        public static void SetGlobalFloat(int id, float v) => Globals[ids[id]] = new[] { v };
        public static void SetGlobalVectorArray(int id, Vector4[] v) => Globals[ids[id]] = v.SelectMany(q => new[] { q.x, q.y, q.z, q.w }).ToArray();
        public static void SetGlobalTexture(string name, Texture t) => GlobalTextures[name] = t;
        public static void SetGlobalTexture(int id, Texture t) => GlobalTextures[ids[id]] = t;

        public static Shader Read(string path, string file)
        {
            string text = Regex.Replace(System.IO.File.ReadAllText(file), "//.*", "");
            var s = new Shader { name = Regex.Match(text, "Shader \"(.*?)\"").Groups[1].Value, File = path };
            foreach (Match m in Regex.Matches(text, @"(_\w+)\s*\(""[^""]*"",\s*(\w+)(?:\([^)]*\))?\)\s*=\s*(\([^)]*\)|""\w*""|[-\d.]+)"))
            {
                string name = m.Groups[1].Value, kind = m.Groups[2].Value, v = m.Groups[3].Value;
                if (v[0] == '"') s.Pictures[name] = v.Contains("black") ? Texture2D.blackTexture : Texture2D.whiteTexture;
                else s.Own[name] = v.Trim('(', ')').Split(',').Select(q => float.Parse(q, CultureInfo.InvariantCulture)).ToArray();
                if (kind == "Color") { s.Colours.Add(name); if (RipPress.Linear) s.Own[name] = Written.Of(((Color)new Vector4(s.Own[name][0], s.Own[name][1], s.Own[name][2], s.Own[name][3])).linear); }
            }
            var q = Regex.Match(text, "\"Queue\"\\s*=\\s*\"(\\w+)([+-]\\d+)?\"");
            if (q.Success) s.Queue = (q.Groups[1].Value switch { "Background" => 1000, "AlphaTest" => 2450, "Transparent" => 3000, "Overlay" => 4000, _ => 2000 }) + (q.Groups[2].Success ? int.Parse(q.Groups[2].Value) : 0);
            return s;
        }
    }

    public sealed class Material : Object
    {
        public Shader shader; int queue = -1;
        public int renderQueue { get => queue < 0 ? shader.Queue : queue; set => queue = value; }
        public readonly Dictionary<string, float[]> Values = new Dictionary<string, float[]>(); public readonly Dictionary<string, Texture> Textures;
        public Material(Shader s) { shader = s; Textures = new Dictionary<string, Texture>(s.Pictures); }
        public Material(Material m) { shader = m.shader; queue = m.queue; Values = new Dictionary<string, float[]>(m.Values); Textures = new Dictionary<string, Texture>(m.Textures); }
        public IEnumerable<KeyValuePair<string, float[]>> All => shader.Own.Where(q => !Values.ContainsKey(q.Key)).Concat(Values);
        /// <summary>Only what the other shader has too comes along.</summary>
        public void CopyPropertiesFromMaterial(Material m)
        {
            foreach (var q in m.All) if (shader.Own.ContainsKey(q.Key)) Values[q.Key] = q.Value;
            foreach (var q in m.Textures) if (shader.Pictures.ContainsKey(q.Key)) Textures[q.Key] = q.Value;
            queue = m.queue;
        }
        public void SetVector(int id, Vector4 v) => SetVector(Shader.Name(id), v);
        public void SetVector(string name, Vector4 v) => Values[name] = Written.Of(v);
        public void SetColor(string name, Color c) => Values[name] = Written.Of(RipPress.Linear ? c.linear : c);
        public void SetFloat(int id, float v) => SetFloat(Shader.Name(id), v);
        public void SetFloat(string name, float v) => Values[name] = new[] { v };
        public void SetTexture(int id, Texture t) => SetTexture(Shader.Name(id), t);
        public void SetTexture(string name, Texture t) => Textures[name] = t;
        public bool HasProperty(string name) => shader.Own.ContainsKey(name) || shader.Pictures.ContainsKey(name);
        public float GetFloat(string name) => All.First(q => q.Key == name).Value[0];
        public Color GetColor(string name) { var v = All.First(q => q.Key == name).Value; var c = new Color(v[0], v[1], v[2], v[3]); return RipPress.Linear ? c.gamma : c; }
        public Texture GetTexture(string name) => Textures.TryGetValue(name, out var t) ? t : null;
        public Vector2 GetTextureScale(string name) => Vector2.one; public Vector2 GetTextureOffset(string name) => Vector2.zero;
        public bool IsKeywordEnabled(string word) => false;
    }
    public sealed class MaterialPropertyBlock
    {
        public Dictionary<string, float[]> Values = new Dictionary<string, float[]>();
        public MaterialPropertyBlock Copy() => new MaterialPropertyBlock { Values = new Dictionary<string, float[]>(Values) };
        public void Take(MaterialPropertyBlock from) => Values = new Dictionary<string, float[]>(from.Values);
        public void Clear() => Values.Clear();
        public void SetVector(int id, Vector4 v) => Values[Shader.Name(id)] = Written.Of(v);
        public void SetColor(int id, Color c) => Values[Shader.Name(id)] = Written.Of(RipPress.Linear ? c.linear : c);
        public void SetFloat(int id, float v) => Values[Shader.Name(id)] = new[] { v };
        public void SetVectorArray(int id, Vector4[] v) => Values[Shader.Name(id)] = v.SelectMany(q => new[] { q.x, q.y, q.z, q.w }).ToArray();
    }

    public enum LightType { Spot, Directional, Point } public enum LightShadows { None, Hard, Soft }
    public sealed class Light : Behaviour { public LightType type; public Color color; public float intensity, range, spotAngle, shadowStrength, shadowBias, shadowNormalBias; public LightShadows shadows; public int cullingMask = -1; }
    [Flags] public enum DepthTextureMode { None = 0, Depth = 1 } public enum CameraClearFlags { SolidColor }
    public sealed class Camera : Behaviour
    {
        public float nearClipPlane = 0.3f, farClipPlane = 1000f, fieldOfView = 60f, depth; public int cullingMask = -1; public CameraClearFlags clearFlags;
        public bool allowHDR, allowMSAA; public DepthTextureMode depthTextureMode; public Color backgroundColor; public RenderTexture targetTexture;
        public int pixelWidth => targetTexture != null ? targetTexture.width : Screen.width;
        public int pixelHeight => targetTexture != null ? targetTexture.height : Screen.height;
        public float aspect => (float)pixelWidth / pixelHeight;
        public Vector3 WorldToViewportPoint(Vector3 p)
        {
            var q = Quaternion.Inverse(transform.rotation) * (p - transform.position); float t = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            return new Vector3(0.5f + 0.5f * q.x / (q.z * t * aspect), 0.5f + 0.5f * q.y / (q.z * t), q.z);
        }
    }
    public static class QualitySettings { public static ColorSpace activeColorSpace => RipPress.Linear ? ColorSpace.Linear : ColorSpace.Gamma; } public enum ColorSpace { Gamma, Linear }
    public enum MotionVectorGenerationMode { ForceNoMotion }

    /// <summary>Models are what press.py took out of the .fbx files, shaders are read for what they're set to, and of pictures there's only the size.</summary>
    public static class Resources
    {
        public static void UnloadAsset(object what) { }
        public static string Folder = ".", Models = ".";
        static readonly Dictionary<string, Object> had = new Dictionary<string, Object>();
        public static T Load<T>(string path) where T : Object
        {
            string key = typeof(T).Name + path;
            if (!had.TryGetValue(key, out var o)) had[key] = o = typeof(T) == typeof(Shader) ? Ink(path) : typeof(T) == typeof(Texture2D) || typeof(T) == typeof(Texture) ? Picture(path) : typeof(T) == typeof(Font) ? Font.Read(path) : Model(path);
            return o as T;
        }
        static Object Ink(string path) { string f = Path.Combine(Folder, path + ".shader"); return File.Exists(f) ? Shader.Read(path, f) : null; }
        static Object Picture(string path)
        {
            string f = Path.Combine(Folder, path + ".png");
            if (!File.Exists(f)) return null;
            var b = new byte[24]; using (var s = File.OpenRead(f)) s.Read(b, 0, 24);
            return new Texture2D(path, b[16] << 24 | b[17] << 16 | b[18] << 8 | b[19], b[20] << 24 | b[21] << 16 | b[22] << 8 | b[23]);
        }
        static Object Model(string path)
        {
            string file = Path.Combine(Models, path.Replace('/', '.') + ".model");
            if (!File.Exists(file)) return null;
            var root = new GameObject(Path.GetFileName(path));
            using var r = new BinaryReader(File.OpenRead(file));
            for (int parts = r.ReadInt32(); parts > 0; parts--)
            {
                var go = new GameObject(r.ReadString());
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                // As Unity reads them: the file has z up and centimetres.
                go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                go.transform.localScale = Vector3.one * 100f;
                int n = r.ReadInt32(), m = r.ReadInt32(), k = r.ReadInt32(), wide = 10 + 2 * k;
                float[] all = new float[n * wide]; int[] t = new int[m];
                Buffer.BlockCopy(r.ReadBytes(all.Length * 4), 0, all, 0, all.Length * 4); Buffer.BlockCopy(r.ReadBytes(m * 4), 0, t, 0, m * 4);
                var mesh = new Mesh { name = go.name, normals = new Vector3[n], colors = new Color[n], triangles = t };
                var v = new Vector3[n]; for (int q = 0; q < k; q++) mesh.Uv[q] = new Vector4[n];
                for (int i = 0; i < n; i++)
                {
                    int a = i * wide;
                    v[i] = new Vector3(all[a], all[a + 1], all[a + 2]); mesh.normals[i] = new Vector3(all[a + 3], all[a + 4], all[a + 5]); mesh.colors[i] = new Color(all[a + 6], all[a + 7], all[a + 8], all[a + 9]);
                    for (int q = 0; q < k; q++) mesh.Uv[q][i] = new Vector4(all[a + 10 + 2 * q], all[a + 11 + 2 * q], 0f, 0f);
                }
                mesh.vertices = v;
                go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>();
            }
            return root;
        }
        public static void UnloadUnusedAssets() { }
    }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly } public enum LightProbeUsage { Off } public enum ReflectionProbeUsage { Off } public enum BlendMode { Zero, One, SrcAlpha, OneMinusSrcAlpha }
    [Flags] public enum MeshUpdateFlags { DontRecalculateBounds = 1, DontValidateIndices = 2 }
    public enum VertexAttribute { Position, Normal, Tangent, Color, TexCoord0, TexCoord1, TexCoord2, TexCoord3 }
}
