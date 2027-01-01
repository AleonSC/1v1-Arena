// What SunderView and its models use of Unity and of the rest of the game, just good enough to be written down afterwards.
// Vectors and turns are in Tools/Tests/Unity.cs. Models come from models.py, turned the way Unity turns them.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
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
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
        public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k);
        public static Color operator *(float k, Color c) => c * k;
        public static Color operator *(Color c, Color d) => new Color(c.r * d.r, c.g * d.g, c.b * d.b, c.a * d.a);
        public static Color operator +(Color c, Color d) => new Color(c.r + d.r, c.g + d.g, c.b + d.b, c.a + d.a);
        public static implicit operator Color(Vector4 v) => new Color(v.x, v.y, v.z, v.w);
        public static bool operator ==(Color a, Color b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
        public static bool operator !=(Color a, Color b) => !(a == b);
        public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a);
    }
    public struct Bounds { public Vector3 center, size; public Bounds(Vector3 at, Vector3 size) { center = at; this.size = size; } }

    public enum HideFlags { None, DontSave, HideAndDontSave, DontUnloadUnusedAsset }
    public class Object
    {
        public string name = "";
        public HideFlags hideFlags;
        public static implicit operator bool(Object o) => o is object;
        public static void Destroy(Object o) { }
        public static void DestroyImmediate(Object o) { }
        public static T Instantiate<T>(T what, Transform parent, bool stay) where T : Object
        {
            var go = (GameObject)(Object)what;
            var copy = new GameObject(go.name) { layer = go.layer };
            copy.SetActive(go.activeSelf);
            Transform a = go.transform, b = copy.transform;
            b.SetParent(parent, false);
            b.localPosition = a.localPosition; b.localRotation = a.localRotation; b.localScale = a.localScale;
            foreach (var c in go.Parts)
            {
                if (c is MeshFilter f) copy.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;
                if (c is SkinnedMeshRenderer s) { var t = copy.AddComponent<SkinnedMeshRenderer>(); t.sharedMesh = s.sharedMesh; t.sharedMaterials = s.sharedMaterials; }
                else if (c is MeshRenderer m) copy.AddComponent<MeshRenderer>().sharedMaterials = m.sharedMaterials;
            }
            foreach (var t in a.Children.ToArray()) Instantiate(t.gameObject, b, false);
            return (T)(Object)copy;
        }
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public string tag;
        public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
        public T[] GetComponentsInChildren<T>(bool all = false) where T : Component => gameObject.GetComponentsInChildren<T>(all);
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
        public GameObject(string name = "") { this.name = name; transform = new Transform { gameObject = this, name = name }; All.Add(this); }
        public void SetActive(bool on) => activeSelf = on;
        public bool Seen => activeSelf && (transform.parent is null || transform.parent.gameObject.Seen);
        public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this, name = name }; Parts.Add(c); return c; }
        public T GetComponent<T>() where T : Component => typeof(T) == typeof(Transform) ? transform as T : Parts.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool all = false) where T : Component
        {
            var mine = typeof(T) == typeof(Transform) ? new[] { transform as T } : Parts.OfType<T>();
            return mine.Concat(transform.Children.SelectMany(t => t.gameObject.GetComponentsInChildren<T>(all))).ToArray();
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
            if (stay) { rotation = turn; position = at; } // sizes are all 1 here
        }
        public Matrix4x4 localToWorldMatrix { get { var m = Matrix4x4.TRS(localPosition, localRotation, localScale); return parent is null ? m : parent.localToWorldMatrix * m; } }
        public Matrix4x4 worldToLocalMatrix => localToWorldMatrix.inverse;
        public Vector3 position { get => localToWorldMatrix.At; set => localPosition = parent is null ? value : parent.worldToLocalMatrix.MultiplyPoint3x4(value); }
        public Quaternion rotation { get => parent is null ? localRotation : parent.rotation * localRotation; set => localRotation = parent is null ? value : Quaternion.Inverse(parent.rotation) * value; }
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public void SetPositionAndRotation(Vector3 at, Quaternion turn) { position = at; rotation = turn; }
        public Vector3 TransformPoint(Vector3 p) => localToWorldMatrix.MultiplyPoint3x4(p);
        public Vector3 InverseTransformPoint(Vector3 p) => worldToLocalMatrix.MultiplyPoint3x4(p);
        public Vector3 lossyScale { get { var m = localToWorldMatrix; return new Vector3(m.X.magnitude, m.Y.magnitude, m.Z.magnitude); } }
        public Vector3 TransformDirection(Vector3 d) => rotation * d;
        public Vector3 InverseTransformDirection(Vector3 d) => Quaternion.Inverse(rotation) * d;
    }

    public sealed class Mesh : Object
    {
        /// <summary>One out of models.py: where it is in models.bin. Null: made by the game.</summary>
        public JsonElement? Kept;
        public Vector3[] vertices = new Vector3[0], normals = new Vector3[0];
        public Vector2[] uv = new Vector2[0];
        public Color[] colors = new Color[0];
        public int[] triangles = new int[0];
        public readonly Dictionary<int, Vector4[]> Wide = new Dictionary<int, Vector4[]>();
        public Bounds bounds;
        public IndexFormat indexFormat;
        public void MarkDynamic() { }
        public void Clear(bool keep = true) { }
        public void RecalculateBounds() { }
        static T[] Part<T>(T[] all, int from, int n) => all.Skip(from).Take(n).ToArray();
        public void SetVertices(Vector3[] v, int from, int n, MeshUpdateFlags how) => vertices = Part(v, from, n);
        public void SetColors(Color[] v, int from, int n, MeshUpdateFlags how) => colors = Part(v, from, n);
        public void SetUVs(int channel, Vector4[] v, int from, int n, MeshUpdateFlags how) => Wide[channel] = Part(v, from, n);
        public void SetUVs(int channel, Vector2[] v, int from, int n, MeshUpdateFlags how) => Wide[channel] = Part(v, from, n).Select(u => new Vector4(u.x, u.y, 0f, 0f)).ToArray();
        public void SetUVs(int channel, Vector3[] v, int from, int n, MeshUpdateFlags how) => Wide[channel] = Part(v, from, n).Select(u => new Vector4(u.x, u.y, u.z, 0f)).ToArray();
        public void SetIndices(int[] v, int from, int n, MeshTopology kind, int part, bool bounds) => triangles = Part(v, from, n);
        public void SetIndices(ushort[] v, int from, int n, MeshTopology kind, int part, bool bounds) => triangles = Part(v, from, n).Select(i => (int)i).ToArray();
        public void SetVertices(List<Vector3> v) => vertices = v.ToArray();
        public void SetNormals(List<Vector3> v) => normals = v.ToArray();
        public void SetUVs(int channel, List<Vector4> v) => Wide[channel] = v.ToArray();
        public void SetColors(List<Color> v) => colors = v.ToArray();
        public void SetTriangles(List<int> v, int part, bool bounds = true) => triangles = v.ToArray();
    }
    public enum MeshTopology { Triangles }
    public enum MotionVectorGenerationMode { ForceNoMotion }
    public sealed class MeshFilter : Component { public Mesh sharedMesh; }
    public class Renderer : Component
    {
        public bool enabled = true;
        public LightProbeUsage lightProbeUsage; public ReflectionProbeUsage reflectionProbeUsage; public MotionVectorGenerationMode motionVectorGenerationMode;
        public Material[] sharedMaterials = new Material[1];
        public Material sharedMaterial { get => sharedMaterials[0]; set => sharedMaterials = sharedMaterials.Select(_ => value).ToArray(); }
        public MaterialPropertyBlock Block;
        public ShadowCastingMode shadowCastingMode; public bool receiveShadows;
        public void SetPropertyBlock(MaterialPropertyBlock b) => Block = b;
    }
    public sealed class MeshRenderer : Renderer { }
    public enum SkinQuality { Bone4 }
    public sealed class SkinnedMeshRenderer : Renderer { public Mesh sharedMesh; public SkinQuality quality; public bool updateWhenOffscreen; }

    public class Numbers : Object
    {
        public void SetFloat(int n, float v) => SetFloat(Shader.Names[n], v);
        public void SetVector(int n, Vector4 v) => SetVector(Shader.Names[n], v);
        public void SetColor(int n, Color v) => SetColor(Shader.Names[n], v);
        public readonly Dictionary<string, float> Floats = new Dictionary<string, float>();
        public readonly Dictionary<string, Vector4> Vectors = new Dictionary<string, Vector4>();
        public readonly Dictionary<string, Texture> Pictures = new Dictionary<string, Texture>();
        public void SetFloat(string n, float v) => Floats[n] = v;
        public void SetVector(string n, Vector4 v) => Vectors[n] = v;
        public void SetColor(string n, Color v) => Vectors[n] = v;
        public void SetTexture(string n, Texture t) => Pictures[n] = t;
        public Vector4 GetVector(string n) => Vectors.TryGetValue(n, out var v) ? v : default;
    }
    public sealed class MaterialPropertyBlock : Numbers { }
    public sealed class Material : Numbers
    {
        public Shader shader; public int renderQueue = -1;
        public Material(Shader s) => shader = s;
        public int passCount => 9;
        public Material(Material m) { shader = m.shader; renderQueue = m.renderQueue; foreach (var f in m.Floats) Floats[f.Key] = f.Value; foreach (var v in m.Vectors) Vectors[v.Key] = v.Value; foreach (var t in m.Pictures) Pictures[t.Key] = t.Value; }
    }
    public sealed class Shader : Object
    {
        public bool isSupported => true;
        public static readonly List<string> Names = new List<string>();
        public static int PropertyToID(string n) { int at = Names.IndexOf(n); if (at < 0) { at = Names.Count; Names.Add(n); } return at; }
        public static void SetGlobalFloat(int n, float v) => SetGlobalFloat(Names[n], v);
        public static void SetGlobalVector(int n, Vector4 v) => SetGlobalVector(Names[n], v);
        public static void SetGlobalVectorArray(int n, Vector4[] v) => SetGlobalVectorArray(Names[n], v);
        public static readonly Dictionary<string, Vector4[]> Known = new Dictionary<string, Vector4[]>();
        public static readonly Dictionary<string, Texture> Shared = new Dictionary<string, Texture>();
        public static void SetGlobalFloat(string n, float v) => Known[n] = new[] { new Vector4(v, v, v, v) };
        public static void SetGlobalVector(string n, Vector4 v) => Known[n] = new[] { v };
        public static void SetGlobalVectorArray(string n, Vector4[] v) => Known[n] = (Vector4[])v.Clone();
        public static void SetGlobalTexture(string n, Texture t) => Shared[n] = t;
    }

    // Pictures are only names here. A painted one says what it was painted with: see.js does it again.
    public enum TextureFormat { RGBA32 }
    public enum RenderTextureFormat { ARGB32, ARGBHalf }
    public enum RenderTextureReadWrite { Linear }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureWrapMode { Clamp, Repeat }
    public class Texture : Object { public int width, height, anisoLevel; public FilterMode filterMode; public TextureWrapMode wrapMode; }
    public sealed class Texture2D : Texture
    {
        public static readonly Texture2D blackTexture = new Texture2D { name = "black" }, whiteTexture = new Texture2D { name = "white" };
        public Texture2D() { }
        public Texture2D(int w, int h, TextureFormat f, bool mips, bool linear) { width = w; height = h; }
        public void ReadPixels(Rect r, int x, int y, bool mips) => name = RenderTexture.active.name;
        public void Apply(bool mips, bool last) { }
    }
    public sealed class RenderTexture : Texture
    {
        public static RenderTexture active;
        public static RenderTexture GetTemporary(int w, int h, int depth, RenderTextureFormat f, RenderTextureReadWrite r) => new RenderTexture { width = w, height = h };
        public static void ReleaseTemporary(RenderTexture t) { }
    }
    public static class Graphics
    {
        public static void Blit(Texture from, RenderTexture to, Material m, int pass) => to.name = FormattableString.Invariant($"paint {m.Floats["_Kind"]} {m.Floats["_Texel"]} {m.Floats["_Relief"]} {to.width} {pass}");
    }

    public sealed class Camera : Behaviour { public float nearClipPlane, farClipPlane, fieldOfView = 60f; public int cullingMask = -1; public float aspect = 16f / 9f; public Color Background;
        public Rect pixelRect => new Rect(GameManager.Part.x * Screen.width, 0f, GameManager.Part.width * Screen.width, Screen.height);
        public Vector3 WorldToScreenPoint(Vector3 p)
        {
            var v = Quaternion.Inverse(transform.rotation) * (p - transform.position); float k = 1f / Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1e-4f, Mathf.Abs(v.z));
            var r = pixelRect; return new Vector3(r.x + r.width * (0.5f + 0.5f * v.x * k / aspect), r.y + r.height * (0.5f + 0.5f * v.y * k), v.z);
        }
    }
    public static class Screen { public static int width = 1920, height = 1080; }
    public sealed class AudioClip : Object { }
    public sealed class AudioSource : Behaviour { public AudioClip clip; public bool loop, playOnAwake, isPlaying; public float spatialBlend, volume, pitch; public void Play() { } public void Stop() { } }
    public static class Time { public static float time, unscaledTime, timeScale = 1f, deltaTime = 1f / 60f; public static float unscaledDeltaTime => deltaTime; }
    public static class Random
    {
        static System.Random luck = new System.Random(4);
        public static void Seed(int s) => luck = new System.Random(s);
        public static float value => (float)luck.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => luck.Next(a, b);
        public static Vector3 insideUnitSphere { get { while (true) { var v = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)); if (v.sqrMagnitude <= 1f) return v; } } }
        public static Vector3 onUnitSphere => insideUnitSphere.normalized;
        public static Vector2 insideUnitCircle { get { var v = insideUnitSphere; return new Vector2(v.x, v.y); } }
        public static Quaternion rotation => Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), Range(0f, 360f));
    }

    public static class Resources
    {
        static readonly Dictionary<string, Object> loaded = new Dictionary<string, Object>();
        public static JsonDocument Models;
        public static T Load<T>(string path) where T : Object
        {
            if (!loaded.TryGetValue(path, out var o)) loaded[path] = o = typeof(T) == typeof(Shader) ? new Shader { name = path } : typeof(T) == typeof(GameObject) ? Model(path.Split('/').Last()) : (Object)new Texture2D { name = path };
            return (T)o;
        }
        static GameObject Model(string file)
        {
            var root = new GameObject(file);
            root.SetActive(false); // the one that's kept isn't in the scene
            var made = new List<(Transform T, Matrix4x4 M)>();
            foreach (var n in Models.RootElement.GetProperty(file).EnumerateArray())
            {
                float[] v = n.GetProperty("m").EnumerateArray().Select(x => x.GetSingle()).ToArray();
                Vector3 X = new Vector3(v[0], v[1], v[2]), Y = new Vector3(v[4], v[5], v[6]), Z = new Vector3(v[8], v[9], v[10]);
                var m = Matrix4x4.TRS(new Vector3(v[12], v[13], v[14]), Quaternion.LookRotation(Z, Y), new Vector3(X.magnitude, Y.magnitude, Z.magnitude));
                var go = new GameObject(n.GetProperty("name").GetString());
                var p = n.GetProperty("parent");
                var parent = p.ValueKind == JsonValueKind.Null ? root.transform : made[p.GetInt32()].T;
                go.transform.SetParent(parent, false);
                go.transform.position = m.At; go.transform.rotation = Quaternion.LookRotation(Z, Y); go.transform.localScale = new Vector3(X.magnitude, Y.magnitude, Z.magnitude);
                made.Add((go.transform, m));
                if (!n.TryGetProperty("mesh", out var mesh)) continue;
                var kept = new Mesh { name = file + "/" + go.name, Kept = mesh };
                var mats = mesh.GetProperty("skins").EnumerateArray().Select(s => new Material((Shader)null) { name = s.GetString() }).ToArray();
                if (mesh.GetProperty("skinned").GetBoolean()) { var s = go.AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = kept; s.sharedMaterials = mats; }
                else { go.AddComponent<MeshFilter>().sharedMesh = kept; go.AddComponent<MeshRenderer>().sharedMaterials = mats; }
            }
            root.SetActive(true);
            GameObject.All.RemoveAll(g => Under(g.transform, root.transform));
            return root;
        }
        static bool Under(Transform t, Transform root) { for (; !(t is null); t = t.parent) if (ReferenceEquals(t, root)) return true; return false; }
    }

    public enum EventType { Repaint }
    public sealed class Event { public static Event current; public EventType type; }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public static class GUI
    {
        public static Rect? Group;
        public static void BeginGroup(Rect r) => Group = r;
        public static void EndGroup() => Group = null;
        public static (float Angle, Vector2 Round) matrix;
    }
    public static class GUIUtility { public static void RotateAroundPivot(float angle, Vector2 round) => GUI.matrix = (GUI.matrix.Angle + angle, round); }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On, ShadowsOnly }
    public enum LightProbeUsage { Off }
    public enum ReflectionProbeUsage { Off }
    [Flags] public enum MeshUpdateFlags { Default = 0, DontValidateIndices = 1, DontRecalculateBounds = 8 }
    public enum IndexFormat { UInt16, UInt32 }
}

// ---------------------------------------------------------------- the game's own

public sealed class PostFx : MonoBehaviour
{
    public float Bloom = 0.8f, Threshold = 0.65f, Vignette = 0.35f, Saturation = 1.1f, Contrast = 0.25f, Occlusion, Rush, Grain, Fringe;
    public Material Before;
    public Color Dark = Color.white, Light = Color.white;
    public void Set(float bloom, float threshold, float vignette, float saturation, float contrast) { Bloom = bloom; Threshold = threshold; Vignette = vignette; Saturation = saturation; Contrast = contrast; }
}
public sealed class PlayerView : MonoBehaviour { public int Player; }
public enum Art { Limb }
public sealed class ArtModel : Component { public ShadowCastingMode Shadows; public static ArtModel Add(Transform parent, Art art, int which, int layer = 0) => null; }
public static class FigureArt { public static readonly Vector3 Palm = new Vector3(-0.03f, -0.078f, 0f); }

public static class Make
{
    public static readonly Color[] PlayerColors = { new Color(1f, 0.36f, 0.32f), new Color(0.28f, 0.62f, 1f) };
    public static Color Hex(string s) { int v = Convert.ToInt32(s.Substring(1), 16); return new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f); }
    public static Material LitBase = new Material((Shader)null);
    public static int PrivateLayer(int player) => player == 0 ? 2 : 4;
    public static Camera Cam(Transform parent, string name, Color background)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<PostFx>();
        var cam = go.AddComponent<Camera>();
        cam.Background = background;
        return cam;
    }
}

public static class Fx { public static void Shake(Component camera, float amount) { } }
public static class GameManager
{
    /// <summary>Whose eyes, and which part of the screen they have.</summary>
    public static int Who; public static Rect Part = new Rect(0f, 0f, 1f, 1f);
    public static Rect? ViewportFor(int p) => p == Who ? Part : (Rect?)null;
}
public static class Controls { public static bool OnPad; public static string Say(string keys) => keys; public static Vector2 FightLook(int p) => Vector2.zero; }
public enum Sound { Brace, Collapse, Dash, Empty, Explode, Glass, Splash, StoneHit, SunderBlink, SunderBurst, SunderChime, SunderEmber, SunderFurnace, SunderGather, SunderLance, SunderPunch, SunderReady, SunderRise, SunderShard, SunderSmash, SunderSwirl }
public static class Sfx { public static void PlayLocal(Sound s, float volume = 1f, float pitch = 1f) { } }

/// <summary>Writes down what it's told to draw, for see.js.</summary>
public static class UI
{
    public static readonly List<object> Told = new List<object>();
    public static float Scale = 1f; public static float W = 1920f;
    public static readonly Color Dark = new Color(0.07f, 0.08f, 0.11f, 0.92f), Accent = new Color(1f, 0.78f, 0.25f), Muted = new Color(0.72f, 0.75f, 0.82f), Danger = new Color(1f, 0.32f, 0.27f), Ink = new Color(0.05f, 0.06f, 0.09f);
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
    public static float Pulse(float speed = 4f) => 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed);

    /// <summary>about how wide a line is: see.js measures the real letters, and hands them over in widths.json.</summary>
    static readonly Dictionary<char, float> wide = new Dictionary<char, float>();
    public static void Know(JsonElement e) { foreach (var p in e.EnumerateObject()) wide[p.Name[0]] = p.Value.GetSingle(); }
    public static float MeasureTitle(string text, int size) => text.Sum(c => wide.TryGetValue(c, out var w) ? w : 0.6f) * size;
    public const float H = 1080f;

    static void Say(string what, Rect r, Color c, string text = "", int size = 0, TextAnchor align = TextAnchor.MiddleCenter, int outline = 0, float lean = 0f) => Told.Add(new
    { what, r = new[] { r.x, r.y, r.width, r.height }, c = new[] { c.r, c.g, c.b, c.a }, text, size, align = align.ToString(), outline, lean });
    public static void Slab(Rect r, Color c, float lean) => Say("slab", r, c, lean: lean);
    public static void Fill(Rect r, Color c) => Say("fill", r, c);
    public static void Panel(Rect r, Color c, bool tight = false) => Say("panel", r, c);
    public static void Vignette(Rect r, Color c) => Say("vignette", r, c);
    public static void Glow(Rect r, Color c) => Say("glow", r, c);
    public static void Glow(Vector2 at, float radius, Color c) => Glow(new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static void Circle(Vector2 at, float radius, Color c) => Say("circle", new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static void Image(Rect r, Texture t, Color c) => Say("image", r, c, t.name);
    public static void Text(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true, int outline = 2) => Say(bold ? "bold" : "text", r, c, text, size, align, outline);
    public static void Title(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter) => Say("title", r, c, text, size, align);
    public static void HitMarker(Vector2 centre, float left, float kind) { }
    public static void HurtArc(Vector2 centre, float angle, float strength)
    {
        for (int k = -9; k <= 9 && strength > 0f; k++)
        {
            float a = (angle + k * 2.6f) * Mathf.Deg2Rad;
            Circle(centre + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 150f, 7f - Mathf.Abs(k) * 0.55f, Alpha(Danger, Mathf.Clamp01(strength) * 0.75f));
        }
    }
}
