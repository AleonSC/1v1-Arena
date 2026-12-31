// What Until Sunrise needs of Unity, for as long as it only has to be written down: things that hang on each other, meshes, materials,
// lights, cameras and IMGUI (Tools/MoonFrames uses it too). Vectors and turns are in Tools/Tests/Unity.cs. Bodies slide through walls and stand on the ground.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine.Rendering;

namespace UnityEngine
{
    public struct Color : IEquatable<Color>
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color black => new Color(0f, 0f, 0f);
        public static Color clear => new Color(0f, 0f, 0f, 0f);
        public static Color magenta => new Color(1f, 0f, 1f);
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
        public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k);
        public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a);
        public static implicit operator Color32(Color c) => new Color32(Byte(c.r), Byte(c.g), Byte(c.b), Byte(c.a));
        static byte Byte(float v) => (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(v));
        public bool Equals(Color o) => (r, g, b, a).Equals((o.r, o.g, o.b, o.a));
        public override bool Equals(object o) => o is Color c && Equals(c);
        public override int GetHashCode() => (r, g, b, a).GetHashCode();
    }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string s, out Color c) { c = Color.white; return false; }
        public static string ToHtmlStringRGB(Color c) => "FFFFFF";
    }

    public enum HideFlags { None, DontUnloadUnusedAsset, HideAndDontSave }
    public class Object
    {
        public string name = "";
        public HideFlags hideFlags;
        public bool Gone;
        public static bool operator ==(Object a, Object b) => (a is null || a.Gone) ? b is null || b.Gone : ReferenceEquals(a, b);
        public static bool operator !=(Object a, Object b) => !(a == b);
        public override bool Equals(object o) => ReferenceEquals(this, o);
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
        public static implicit operator bool(Object o) => o != null;
        public static T Instantiate<T>(T what) where T : Object => what is Mesh m ? m.Copy() as T : what;
        public static void Destroy(Object o)
        {
            if (o == null) return;
            o.Gone = true;
            if (o is GameObject g)
            {
                foreach (var c in g.Parts) c.Gone = true;
                foreach (var t in g.transform.Children.ToArray()) Destroy(t.gameObject);
                g.transform.parent?.Children.Remove(g.transform);
                GameObject.All.Remove(g);
            }
            else if (o is Component c) c.gameObject.Parts.Remove(c);
        }
        public static void DestroyImmediate(Object o) => Destroy(o);
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class => gameObject.GetComponent<T>();
        public T AddComponent<T>() where T : Component => gameObject.AddComponent<T>();
        public T[] GetComponentsInChildren<T>(bool all = false) where T : class => gameObject.GetComponentsInChildren<T>();
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { public bool Started; }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public sealed class RequireComponent : Attribute { public RequireComponent(Type t) { } }

    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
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
        public T AddComponent<T>() where T : Component { var c = (T)Activator.CreateInstance(typeof(T)); c.gameObject = this; Parts.Add(c); Tell(c, "Awake"); return c; }
        public T GetComponent<T>() where T : class => typeof(T) == typeof(Transform) ? transform as T : Parts.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>() where T : class => Parts.OfType<T>().Concat(transform.Children.SelectMany(t => t.gameObject.GetComponentsInChildren<T>())).ToArray();
        public static GameObject CreatePrimitive(PrimitiveType t) { var go = new GameObject(t.ToString()); go.AddComponent<MeshFilter>().sharedMesh = Shapes.Of(t); go.AddComponent<MeshRenderer>(); go.AddComponent<BoxCollider>(); return go; }

        public static void Tell(Component c, string what)
        {
            for (var t = c.GetType(); t != typeof(Component) && t != null; t = t.BaseType)
            {
                var m = t.GetMethod(what, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                if (m == null) continue;
                m.Invoke(c, null); // an override is found first, and calls the rest itself
                return;
            }
        }
        /// <summary>One frame of everything.</summary>
        public static void Everybody()
        {
            foreach (string what in new[] { "Update", "LateUpdate" })
                foreach (var go in All.ToArray())
                    foreach (var c in go.Parts.OfType<MonoBehaviour>().ToArray())
                    {
                        if (c.Gone || go.Gone || !c.enabled || !go.activeInHierarchy) continue;
                        if (!c.Started) { c.Started = true; Tell(c, "Start"); }
                        Tell(c, what);
                    }
        }
    }

    public enum Space { World, Self }
    public sealed class Transform : Component, System.Collections.IEnumerable
    {
        /// <summary>Only which way it looks: nothing here leans over.</summary>
        public Vector3 eulerAngles => new Vector3(-Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg, Mathf.Repeat(Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg, 360f), 0f);
        public readonly List<Transform> Children = new List<Transform>();
        public Transform parent { get; private set; }
        public Vector3 localPosition, localScale = Vector3.one;
        public Quaternion localRotation = Quaternion.identity;
        public System.Collections.IEnumerator GetEnumerator() => Children.ToList().GetEnumerator();
        public void SetParent(Transform p, bool stay = true) { parent?.Children.Remove(this); parent = p; p?.Children.Add(this); }
        public bool IsChildOf(Transform t) => ReferenceEquals(this, t) || !(parent is null) && parent.IsChildOf(t);
        public Matrix4x4 localToWorldMatrix { get { var m = Matrix4x4.TRS(localPosition, localRotation, localScale); return parent is null ? m : parent.localToWorldMatrix * m; } }
        public Vector3 position { get => localToWorldMatrix.At; set => localPosition = parent is null ? value : parent.localToWorldMatrix.inverse.MultiplyPoint3x4(value); }
        public Quaternion rotation { get => parent is null ? localRotation : parent.rotation * localRotation; set => localRotation = parent is null ? value : Quaternion.Inverse(parent.rotation) * value; }
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public void SetPositionAndRotation(Vector3 at, Quaternion turn) { position = at; rotation = turn; }
        public void Rotate(float x, float y, float z) => localRotation *= Quaternion.Euler(x, y, z);
        public void Rotate(Vector3 v, Space s) { if (s == Space.World) rotation = Quaternion.Euler(v) * rotation; else localRotation *= Quaternion.Euler(v); }
        public Vector3 TransformPoint(Vector3 p) => localToWorldMatrix.MultiplyPoint3x4(p);
        public Vector3 InverseTransformPoint(Vector3 p) => localToWorldMatrix.inverse.MultiplyPoint3x4(p);
        public Vector3 TransformDirection(Vector3 d) => rotation * d;
        public Vector3 InverseTransformDirection(Vector3 d) => Quaternion.Inverse(rotation) * d;
    }

    public sealed class Mesh : Object
    {
        public Vector3[] vertices = new Vector3[0], normals = new Vector3[0];
        public Color[] colors = new Color[0];
        public int[] triangles = new int[0];
        public int vertexCount => vertices.Length;
        public IndexFormat indexFormat;
        public Mesh Copy() => new Mesh { name = name, vertices = vertices, normals = normals, colors = colors, triangles = triangles };
        public void SetVertices(List<Vector3> v) => vertices = v.ToArray();
        public void SetNormals(List<Vector3> v) => normals = v.ToArray();
        public void SetTangents(List<Vector4> v) { }
        public void SetColors(List<Color> v) => colors = v.ToArray();
        public void SetTriangles(List<int> v, int part) => triangles = v.ToArray();
        public void RecalculateBounds() { }
        public void UploadMeshData(bool forget) { }
    }
    /// <summary>Unity's own ones.</summary>
    static class Shapes
    {
        static readonly Dictionary<PrimitiveType, Mesh> made = new Dictionary<PrimitiveType, Mesh>();
        public static Mesh Of(PrimitiveType t)
        {
            if (made.TryGetValue(t, out var m)) return m;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<int>();
            void Face(Vector3 way, Vector3 x, Vector3 y, float deep) { int i = v.Count; foreach (var (a, b) in new[] { (-1, -1), (-1, 1), (1, 1), (1, -1) }) { v.Add(way * deep + x * a * 0.5f + y * b * 0.5f); n.Add(way); } c.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); }
            if (t == PrimitiveType.Cube)
            {
                Face(Vector3.back, Vector3.right, Vector3.up, 0.5f); Face(Vector3.forward, Vector3.left, Vector3.up, 0.5f); Face(Vector3.right, Vector3.forward, Vector3.up, 0.5f);
                Face(Vector3.left, Vector3.back, Vector3.up, 0.5f); Face(Vector3.up, Vector3.right, Vector3.forward, 0.5f); Face(Vector3.down, Vector3.left, Vector3.forward, 0.5f);
            }
            else if (t == PrimitiveType.Cylinder)
            {
                for (int i = 0; i <= 20; i++) { float a = i * Mathf.PI / 10f; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); v.Add(o * 0.5f + Vector3.down); v.Add(o * 0.5f + Vector3.up); n.Add(o); n.Add(o); if (i < 20) c.AddRange(new[] { i * 2, i * 2 + 1, i * 2 + 2, i * 2 + 2, i * 2 + 1, i * 2 + 3 }); }
                foreach (float y in new[] { 1f, -1f }) { int k = v.Count; for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10f; v.Add(new Vector3(Mathf.Sin(a) * 0.5f, y, Mathf.Cos(a) * 0.5f)); n.Add(Vector3.up * y); if (i > 1) c.AddRange(y > 0f ? new[] { k, k + i - 1, k + i } : new[] { k, k + i, k + i - 1 }); } }
            }
            else
            {
                const int R = 16, S = 24;
                for (int i = 0; i <= R; i++) for (int k = 0; k <= S; k++) { float a = i * Mathf.PI / R, b = k * 2f * Mathf.PI / S; var o = new Vector3(Mathf.Sin(a) * Mathf.Sin(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Cos(b)); v.Add(o * 0.5f); n.Add(o); if (i < R && k < S) { int q = i * (S + 1) + k; c.AddRange(new[] { q, q + S + 1, q + 1, q + 1, q + S + 1, q + S + 2 }); } }
                for (int i = 0; i < c.Count; i += 3) if (Vector3.Dot(Vector3.Cross(v[c[i + 1]] - v[c[i]], v[c[i + 2]] - v[c[i]]), n[c[i]] + n[c[i + 1]] + n[c[i + 2]]) < 0f) (c[i + 1], c[i + 2]) = (c[i + 2], c[i + 1]);
            }
            return made[t] = new Mesh { name = t + " Instance", vertices = v.ToArray(), normals = n.ToArray(), triangles = c.ToArray() };
        }
    }
    public sealed class MeshFilter : Component { public Mesh sharedMesh; }
    public class Renderer : Component
    {
        public bool enabled = true, receiveShadows = true;
        public ShadowCastingMode shadowCastingMode = ShadowCastingMode.On;
        Material own; bool mine;
        public Material sharedMaterial { get => own; set { own = value; mine = false; } }
        public Material material { get { if (!mine) { own = new Material(own); mine = true; } return own; } set { own = value; mine = true; } }
    }
    public sealed class MeshRenderer : Renderer { }
    public sealed class SpriteRenderer : Renderer { public Sprite sprite; public Color color; public int sortingOrder; }
    public sealed class Sprite : Object { public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float per) => new Sprite(); }

    public class Collider : Component { }
    public sealed class BoxCollider : Collider { public Vector3 size = Vector3.one; }
    public sealed class SphereCollider : Collider { public float radius; }
    public sealed class CapsuleCollider : Collider { public float radius, height; }
    public sealed class CharacterController : Collider
    {
        public float radius, height; public Vector3 center; public bool isGrounded = true;
        public void Move(Vector3 by) { var t = transform; t.position += by; isGrounded = t.position.y <= 1f; if (isGrounded) t.position = new Vector3(t.position.x, 1f, t.position.z); }
    }
    public class BoxCollider2D : Component { }
    public class Rigidbody2D : Component { public Vector2 velocity; }
    public class Rigidbody : Component { public Vector3 velocity; }
    public struct RaycastHit { public Collider collider; }
    public static class Physics
    {
        static List<(Collider C, Matrix4x4 In)> all = new List<(Collider, Matrix4x4)>();
        public static void SyncTransforms() => all = GameObject.All.SelectMany(g => g.Parts.OfType<Collider>()).Where(c => c is BoxCollider || c is CapsuleCollider).Select(c => (c, c.transform.localToWorldMatrix.inverse)).ToList();
        public static Collider[] OverlapCapsule(Vector3 a, Vector3 b, float r) => all.Where(q =>
        {
            var half = q.C is BoxCollider x ? x.size * 0.5f : new Vector3(((CapsuleCollider)q.C).radius, ((CapsuleCollider)q.C).height * 0.5f, ((CapsuleCollider)q.C).radius);
            for (int i = 0; i < 3; i++) { var p = q.In.MultiplyPoint3x4(Vector3.Lerp(a, b, i / 2f)); if ((p - Vector3.Max(-half, Vector3.Min(half, p))).magnitude < r) return true; }
            return false;
        }).Select(q => q.C).ToArray();
        public static bool Raycast(Vector3 from, Vector3 way, out RaycastHit hit, float far) { hit = default; return false; }
    }

    public class Texture : Object { public FilterMode filterMode; public TextureWrapMode wrapMode; public int width, height; }
    public sealed class Texture2D : Texture
    {
        public Color32[] Pixels;
        public Texture2D(int w, int h, TextureFormat f = TextureFormat.RGBA32, bool mips = false, bool linear = false) { width = w; height = h; Pixels = new Color32[w * h]; }
        public void SetPixels32(Color32[] px) => Pixels = px;
        public void SetPixel(int x, int y, Color c) => Pixels[y * width + x] = c;
        public void Apply(bool mips = false, bool forget = false) { }
        static Texture2D One(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); return t; }
        public static readonly Texture2D whiteTexture = One(Color.white), blackTexture = One(Color.black);
    }
    public enum TextureFormat { RGBA32 }
    public enum TextureWrapMode { Clamp, Repeat }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum RenderTextureFormat { ARGB32, ARGBHalf, Default }
    public enum RenderTextureReadWrite { Default, Linear, sRGB }
    public sealed class RenderTexture : Texture
    {
        public static RenderTexture active;
        public RenderTexture(int w, int h, int depth, RenderTextureFormat f = RenderTextureFormat.Default, RenderTextureReadWrite way = RenderTextureReadWrite.Default) { width = w; height = h; }
        public static RenderTexture GetTemporary(int w, int h, int depth = 0, RenderTextureFormat f = RenderTextureFormat.Default) => new RenderTexture(w, h, depth, f);
        public static void ReleaseTemporary(RenderTexture t) { }
        public void Release() { }
    }
    public static class GL { public static void Clear(bool depth, bool color, Color c) { if (RenderTexture.active != null) GUI.Inked.Clear(); } }
    public static class Graphics
    {
        public static void Blit(Texture from, RenderTexture to) { }
        /// <summary>see.js does the same. What it's done with stays in the material.</summary>
        public static void Blit(Texture from, RenderTexture to, Material m, int pass) { }
    }

    public sealed class Shader : Object
    {
        static readonly List<string> ids = new List<string>();
        public static readonly Dictionary<string, Texture> Pictures = new Dictionary<string, Texture>();
        public bool isSupported => true;
        public static int PropertyToID(string name) { int i = ids.IndexOf(name); if (i >= 0) return i; ids.Add(name); return ids.Count - 1; }
        public static string Name(int id) => ids[id];
        public static Shader Find(string name) => new Shader { name = name };
        public static void SetGlobalTexture(string name, Texture t) => Pictures[name] = t;
    }
    public sealed class Material : Object
    {
        public Shader shader;
        public Color color = Color.white;
        public int renderQueue = -1;
        public readonly Dictionary<string, float> Floats = new Dictionary<string, float>();
        public readonly Dictionary<string, Vector4> Vectors = new Dictionary<string, Vector4>();
        public Material(Shader s) { shader = s; All.Add(this); }
        public Material(Material m) { shader = m.shader; color = m.color; renderQueue = m.renderQueue; foreach (var f in m.Floats) Floats[f.Key] = f.Value; }
        public static readonly List<Material> All = new List<Material>();
        public void SetFloat(string name, float v) => Floats[name] = v;
        public float GetFloat(string name) => Floats.TryGetValue(name, out float v) ? v : 0f;
        public void SetVector(int id, Vector4 v) => Vectors[Shader.Name(id)] = v;
        public void SetTexture(int id, Texture t) { }
    }

    // ---------------------------------------------------------------- sound: nothing is heard here

    public sealed class AudioClip : Object
    {
        public float length;
        public static AudioClip Create(string name, int samples, int channels, int rate, bool stream) => new AudioClip { name = name, length = (float)samples / rate };
        public bool SetData(float[] data, int offset) => true;
    }
    public sealed class AudioSource : Behaviour
    {
        public AudioClip clip; public bool playOnAwake, isPlaying; public float spatialBlend, volume, time;
        public void Play() => isPlaying = true;
        public void Pause() => isPlaying = false;
        public void Stop() => isPlaying = false;
    }

    public enum LightType { Spot, Directional, Point }
    public enum LightShadows { None, Hard, Soft }
    public sealed class Light : Behaviour
    {
        public LightType type; public Color color; public float intensity = 1f, range = 10f, spotAngle = 30f, shadowStrength = 1f; public LightShadows shadows; public int cullingMask = -1;
    }
    public static class RenderSettings { public static AmbientMode ambientMode; public static Color ambientSkyColor, ambientEquatorColor, ambientGroundColor, fogColor; public static bool fog; public static FogMode fogMode; public static float fogDensity; }
    public enum FogMode { ExponentialSquared }

    public enum CameraClearFlags { SolidColor }
    [Flags] public enum DepthTextureMode { None = 0, Depth = 1 }
    public sealed class Camera : Behaviour
    {
        public float nearClipPlane = 0.3f, farClipPlane = 1000f, fieldOfView = 60f, depth;
        public Rect rect = new Rect(0f, 0f, 1f, 1f);
        public bool allowHDR, orthographic; public int cullingMask = -1; public CameraClearFlags clearFlags; public DepthTextureMode depthTextureMode; public Color backgroundColor;
        public float aspect => Screen.width * rect.width / (Screen.height * rect.height);
        public Vector3 WorldToViewportPoint(Vector3 p)
        {
            var q = Quaternion.Inverse(transform.rotation) * (p - transform.position);
            float t = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            return new Vector3(0.5f + 0.5f * q.x / (q.z * t * aspect), 0.5f + 0.5f * q.y / (q.z * t), q.z);
        }
    }

    public static class Screen { public static int width = 1920, height = 1080; }
    public static class Time { public static float unscaledTime, time, timeScale = 1f, deltaTime, unscaledDeltaTime; public static int frameCount = 100; }
    public static class Random
    {
        static System.Random luck = new System.Random(3);
        public static void Seed(int v) => luck = new System.Random(v);
        public static float value => (float)luck.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => luck.Next(a, b);
        public static Vector3 insideUnitSphere { get { while (true) { var v = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)); if (v.sqrMagnitude <= 1f) return v; } } }
        public static Vector3 onUnitSphere => insideUnitSphere.normalized;
        public static Vector2 insideUnitCircle { get { while (true) { var v = new Vector2(Range(-1f, 1f), Range(-1f, 1f)); if (v.sqrMagnitude <= 1f) return v; } } }
        public static Quaternion rotation => Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), Range(0f, 360f));
    }
    public static class Resources
    {
        static readonly Dictionary<string, Object> loaded = new Dictionary<string, Object>();
        public static T Load<T>(string path) where T : Object
        {
            if (!loaded.TryGetValue(path, out var o)) loaded[path] = o = typeof(T) == typeof(Font) ? new Font(Path.Combine(Application.dataPath, "Resources", path + ".ttf")) : typeof(T) == typeof(Shader) ? new Shader { name = path } : typeof(T) == typeof(Texture2D) ? new Texture2D(1, 1) { name = path } : (Object)new Material(new Shader { name = path });
            return (T)o;
        }
    }

    // ---------------------------------------------------------------- IMGUI

    /// <summary>Only how wide its letters are and where they stand.</summary>
    public sealed class Font : Object
    {
        readonly byte[] b; readonly Dictionary<string, int> tables = new Dictionary<string, int>(); readonly Dictionary<char, float> wide = new Dictionary<char, float>();
        public readonly float Up, Down;
        int U(int at) => b[at] << 8 | b[at + 1];
        int S(int at) => (short)U(at);
        public Font(string file)
        {
            name = Path.GetFileNameWithoutExtension(file); b = File.ReadAllBytes(file);
            for (int i = 0; i < U(4); i++) { int at = 12 + i * 16; tables[System.Text.Encoding.ASCII.GetString(b, at, 4)] = U(at + 8) << 16 | U(at + 10); }
            float em = U(tables["head"] + 18); int many = U(tables["hhea"] + 34), map = tables["cmap"], use = -1;
            Up = S(tables["hhea"] + 4) / em; Down = -S(tables["hhea"] + 6) / em;
            for (int i = 0; i < U(map + 2); i++) { int at = map + (U(map + 8 + i * 8) << 16 | U(map + 10 + i * 8)); if (U(at) == 4) use = at; }
            int n = U(use + 6) / 2;
            for (int i = 0; i < n; i++)
            {
                int end = U(use + 14 + i * 2), start = U(use + 16 + (n + i) * 2), delta = U(use + 16 + (2 * n + i) * 2), at = use + 16 + (3 * n + i) * 2, off = U(at);
                for (int c = start; c <= end && c < 0x2100; c++) { int g = off == 0 ? c + delta & 0xFFFF : U(at + off + (c - start) * 2); if (off != 0 && g != 0) g = g + delta & 0xFFFF; wide[(char)c] = U(tables["hmtx"] + Math.Min(g, many - 1) * 4) / em; }
            }
        }
        public float Wide(string text) => text.Sum(c => wide.TryGetValue(c, out float w) ? w : 0.5f);
    }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum EventType { Repaint, Layout, MouseDown, MouseUp, MouseDrag, KeyDown, Used }
    public enum KeyCode { None, Escape, Return, KeypadEnter, Tab, Backspace, LeftArrow, RightArrow, UpArrow, DownArrow, V, A, C, X, Delete, Home, End }
    public sealed class Event { public static Event current = new Event(); public EventType type = EventType.Repaint, rawType; public Vector2 mousePosition = new Vector2(-1f, -1f), delta; public KeyCode keyCode; public char character; public int button; public bool control, command, shift; public void Use() { } public EventType GetTypeForControl(int id) => type; }
    public enum TextClipping { Overflow, Clip }
    public enum FontStyle { Normal, Bold, Italic }
    public sealed class RectOffset { public readonly int left, right, top, bottom; public RectOffset(int a, int b, int c, int d) { left = a; right = b; top = c; bottom = d; } }
    public sealed class GUIStyleState { public Color textColor; public Texture2D background; }
    public sealed class GUIContent { public static readonly GUIContent none = new GUIContent(""); public readonly string text; public GUIContent(string t) => text = t; }
    public sealed class GUIStyle
    {
        public static readonly GUIStyle none = new GUIStyle();
        public GUIStyleState normal = new GUIStyleState(), focused = new GUIStyleState(), hover = new GUIStyleState(), active = new GUIStyleState();
        public RectOffset border, padding, margin; public int fontSize; public TextAnchor alignment; public bool richText, wordWrap; public TextClipping clipping; public FontStyle fontStyle; public Font font;
        public GUIStyle() { }
        public GUIStyle(GUIStyle s) { }
        /// <summary>Unity leaves a little room around it as well.</summary>
        public Vector2 CalcSize(GUIContent c) => new Vector2((font != null ? font.Wide(c.text) : c.text.Length * 0.5f) * fontSize + 6f, fontSize);
        public float CalcHeight(GUIContent c, float w) => fontSize;
        /// <summary>The corners as they are, and what's between them stretched.</summary>
        public void Draw(Rect r, bool a, bool b, bool c, bool d)
        {
            var t = normal.background;
            if (t == null || border == null) return;
            float[] x = { r.x, r.x + border.left, r.xMax - border.right, r.xMax }, y = { r.y, r.y + border.top, r.yMax - border.bottom, r.yMax };
            float[] u = { 0f, (float)border.left / t.width, 1f - (float)border.right / t.width, 1f }, v = { 1f, 1f - (float)border.top / t.height, (float)border.bottom / t.height, 0f };
            if (x[1] > x[2]) x[1] = x[2] = r.center.x;
            if (y[1] > y[2]) y[1] = y[2] = r.center.y;
            for (int i = 0; i < 3; i++) for (int k = 0; k < 3; k++) GUI.DrawTextureWithTexCoords(new Rect(x[i], y[k], x[i + 1] - x[i], y[k + 1] - y[k]), t, new Rect(u[i], v[k + 1], u[i + 1] - u[i], v[k] - v[k + 1]));
        }
    }
    public sealed class GUISkin { public GUIStyle label = new GUIStyle(), textField = new GUIStyle(); public GUISettings settings = new GUISettings(); }
    public sealed class GUISettings { public Color cursorColor, selectionColor; }
    /// <summary>Writes down what's drawn, on the film and on the screen itself.</summary>
    public static class GUI
    {
        public static readonly List<string> Inked = new List<string>(), Shown = new List<string>();
        public static readonly List<Texture2D> Pictures = new List<Texture2D>();
        public static Matrix4x4 matrix = Matrix4x4.identity;
        public static Color color = Color.white, contentColor, backgroundColor;
        public static bool enabled = true;
        public static GUISkin skin = new GUISkin();
        static string N(params float[] v) => string.Join(",", v.Select(f => f.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)));
        static void Say(string more, Rect r) { if (color.a > 0.002f) (RenderTexture.active != null ? Inked : Shown).Add($"{{\"m\":[{N(matrix.m00, matrix.m10, matrix.m01, matrix.m11, matrix.m03, matrix.m13)}],\"r\":[{N(r.x, r.y, r.width, r.height)}],\"c\":[{N(color.r, color.g, color.b, Mathf.Clamp01(color.a))}],{more}}}"); }
        public static void DrawTexture(Rect r, Texture t) => DrawTextureWithTexCoords(r, t, new Rect(0f, 0f, 1f, 1f));
        public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect part) { var p = (Texture2D)t; if (!Pictures.Contains(p)) Pictures.Add(p); Say($"\"t\":{Pictures.IndexOf(p)},\"p\":[{N(part.x, part.y, part.width, part.height)}]", r); }
        public static void Label(Rect r, string text, GUIStyle s) => Say($"\"text\":{System.Text.Json.JsonSerializer.Serialize(text)},\"wrap\":{(s.wordWrap ? 1 : 0)},\"size\":{s.fontSize},\"align\":{(int)s.alignment},\"font\":\"{(s.font != null ? s.font.name : "")}\",\"up\":{N(s.font != null ? s.font.Up : 0.9f)},\"down\":{N(s.font != null ? s.font.Down : 0.2f)}", r);
        public static bool Button(Rect r, GUIContent c, GUIStyle s) => false;
        public static string TextField(Rect r, string text, int most, GUIStyle s) => text;
        public static void SetNextControlName(string name) { }
        public static string GetNameOfFocusedControl() => "";
        public static void FocusControl(string name) { }
    }
    public enum FocusType { Passive, Keyboard }
    public static class GUIUtility { public static int hotControl, keyboardControl; public static string systemCopyBuffer; public static int GetControlID(FocusType f) => 1; public static int GetControlID(FocusType f, Rect r) => 1; public static T GetStateObject<T>() where T : class => null; public static void RotateAroundPivot(float a, Vector2 p) => GUI.matrix = Matrix4x4.Translate(p) * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, a), Vector3.one) * Matrix4x4.Translate(-p) * GUI.matrix; }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }
    public enum IndexFormat { UInt16, UInt32 }
    public enum AmbientMode { Trilight }
}
