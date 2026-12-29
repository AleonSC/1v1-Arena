using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What CurseView and its models use of Unity and of the rest of the game, just good enough to be written down afterwards.
namespace UnityEngine
{
    public enum RuntimePlatform { LinuxPlayer, WebGLPlayer }
    public static partial class Application { public static RuntimePlatform platform => RuntimePlatform.LinuxPlayer; }
    public static partial class Debug { public static void LogError(object what) => throw new Exception(what.ToString()); }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color black => new Color(0f, 0f, 0f);
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
        public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k);
        public static implicit operator Color(Vector4 v) => new Color(v.x, v.y, v.z, v.w);
    }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public static class ColorUtility { public static string ToHtmlStringRGB(Color c) => string.Concat(new[] { c.r, c.g, c.b }.Select(v => ((int)(v * 255f)).ToString("X2"))); }
    public struct Bounds { public Bounds(Vector3 at, Vector3 size) { } }

    public enum HideFlags { HideAndDontSave, DontUnloadUnusedAsset }
    public class Object
    {
        public string name;
        public HideFlags hideFlags;
        public static implicit operator bool(Object o) => o is object;
        public static void Destroy(Object o) { }
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }

    public sealed class GameObject : Object
    {
        public static readonly List<GameObject> All = new List<GameObject>();
        readonly List<Component> parts = new List<Component>();
        public int layer;
        public bool activeSelf = true;
        public readonly Transform transform;
        public GameObject(string name) { this.name = name; transform = AddComponent<Transform>(); All.Add(this); }
        public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this }; parts.Add(c); return c; }
        public T GetComponent<T>() where T : Component => parts.OfType<T>().FirstOrDefault();
        public void SetActive(bool on) => activeSelf = on;
        public bool Seen { get { for (var t = transform; t is object; t = t.Parent) if (!t.gameObject.activeSelf) return false; return true; } }
    }

    public sealed class Transform : Component
    {
        public Transform Parent;
        public Vector3 localPosition, localScale = Vector3.one;
        public Quaternion localRotation = Quaternion.identity;
        public void SetParent(Transform to, bool stay) => Parent = to;
        public Matrix4x4 Matrix { get { var m = Matrix4x4.TRS(localPosition, localRotation, localScale); return Parent is object ? Parent.Matrix * m : m; } }
        public Vector3 position => Matrix.At;
        public Vector3 TransformPoint(Vector3 p) => Matrix.MultiplyPoint3x4(p);
    }

    public sealed class Camera : Behaviour
    {
        public float nearClipPlane, farClipPlane, fieldOfView;
        public int cullingMask = -1;
        public bool allowMSAA = true;
    }

    public struct BoneWeight { public int boneIndex0, boneIndex1, boneIndex2; public float weight0, weight1, weight2; }
    public sealed class Mesh : Object
    {
        public Vector3[] Points, Normals; public Color[] Colors; public Vector4[] Paint; public int[] Corners;
        public BoneWeight[] boneWeights; public Matrix4x4[] bindposes; public Rendering.IndexFormat indexFormat;
        public void SetVertices(List<Vector3> v) => Points = v.ToArray();
        public void SetNormals(List<Vector3> v) => Normals = v.ToArray();
        public void SetColors(List<Color> v) => Colors = v.ToArray();
        public void SetUVs(int channel, List<Vector4> v) => Paint = v.ToArray();
        public void SetTriangles(List<int> v, int part) => Corners = v.ToArray();
        public void RecalculateBounds() { }
        public void UploadMeshData(bool last) { }
    }
    public sealed class MeshFilter : Component { public Mesh sharedMesh; }
    public class Renderer : Component { public Material sharedMaterial; public Rendering.ShadowCastingMode shadowCastingMode; public bool receiveShadows; public Rendering.LightProbeUsage lightProbeUsage; public Rendering.ReflectionProbeUsage reflectionProbeUsage; }
    public sealed class MeshRenderer : Renderer { }
    public enum SkinQuality { Bone4 }
    public sealed class SkinnedMeshRenderer : Renderer { public Mesh sharedMesh; public Transform[] bones; public SkinQuality quality; public bool updateWhenOffscreen; public Bounds localBounds; }

    public sealed class Shader : Object
    {
        static readonly List<string> names = new List<string>();
        /// <summary>Whatever all of them can read.</summary>
        public static readonly Dictionary<string, Vector4[]> Known = new Dictionary<string, Vector4[]>();
        public static readonly Dictionary<string, Texture2D> Pictures = new Dictionary<string, Texture2D>();
        public static int PropertyToID(string name) { int i = names.IndexOf(name); if (i >= 0) return i; names.Add(name); return names.Count - 1; }
        public static string Name(int id) => names[id];
        public static void SetGlobalTexture(string name, Texture2D t) => Pictures[name] = t;
        public static void SetGlobalVector(string name, Vector4 v) => Known[name] = new[] { v };
        public static void SetGlobalVectorArray(string name, Vector4[] v) => Known[name] = v;
    }
    public sealed class Material : Object
    {
        public readonly Dictionary<string, Vector4> Set = new Dictionary<string, Vector4>();
        public Shader shader;
        public Material(Shader s) => shader = s;
        public void SetVector(string name, Vector4 v) => Set[name] = v;
        public void SetVector(int id, Vector4 v) => Set[Shader.Name(id)] = v;
    }

    public enum TextureFormat { RGBA32, RGBAFloat }
    public enum FilterMode { Point, Bilinear }
    public enum TextureWrapMode { Clamp, Repeat }
    public sealed class Texture2D : Object
    {
        public Color32[] Bytes; public Vector4[] Floats; public readonly int Width, Height;
        public FilterMode filterMode; public TextureWrapMode wrapMode, wrapModeU, wrapModeV;
        public Texture2D(int w, int h, TextureFormat f, bool mips, bool linear = false) { Width = w; Height = h; }
        public void SetPixels32(Color32[] v) => Bytes = v;
        public void SetPixelData(Vector4[] v, int level) => Floats = v;
        public void Apply(bool mips, bool last = false) { }
    }

    public static class Resources { public static T Load<T>(string name) where T : new() => new T(); }
    public static class Time { public static float unscaledTime, timeScale = 1f, deltaTime = 1f / 60f; public static float unscaledDeltaTime => deltaTime; }
    public static class Random
    {
        static readonly System.Random luck = new System.Random(4);
        public static float value => (float)luck.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * value;
        public static Vector3 insideUnitSphere => new Vector3(value * 2f - 1f, value * 2f - 1f, value * 2f - 1f) * 0.6f;
    }

    public enum EventType { Repaint }
    public sealed class Event { public static Event current; public EventType type; }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public static class GUI
    {
        /// <summary>Only ever turned round a point here, by so many degrees.</summary>
        public static (float Angle, Vector2 Round) matrix;
        public static void DrawTextureWithTexCoords(Rect r, Texture2D t, Rect part) => UI.Say("tile", r, new Color(part.x, part.y, part.width, part.height), "", 0);
    }
    public static class GUIUtility { public static void RotateAroundPivot(float angle, Vector2 round) => GUI.matrix = (angle, round); }
}

namespace UnityEngine.Rendering
{
    public enum IndexFormat { UInt16, UInt32 }
    public enum ShadowCastingMode { Off, On }
    public enum LightProbeUsage { Off }
    public enum ReflectionProbeUsage { Off }
}

// ---------------------------------------------------------------- the game's own

public sealed class PostFx : MonoBehaviour { }
public sealed class PlayerView : MonoBehaviour { public int Player; }
public sealed class NetSession { public static NetSession Instance; public Vector2 LookOffset; }

public static class Make
{
    public static readonly Color[] PlayerColors = { new Color(1f, 0.36f, 0.32f), new Color(0.28f, 0.62f, 1f) };
    public static readonly Material LitBase = new Material(null);
    public static void Atmosphere(Color a, Color b, Color c, Color d, float fog) { }
    public static Camera Cam(Transform parent, string name, Color background)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<PostFx>();
        return go.AddComponent<Camera>();
    }
}

public static class Fx
{
    public static void Ember(Transform parent, Vector3 pos, Color color, float size, float life, Vector3 velocity, float gravity = 0f, int layer = 0) { }
    public static void Smoke(Transform parent, Vector3 pos, Color color, float startSize, float endSize, float life, Vector3 velocity, float drag = 1f, int layer = 0) { }
    public static void Shake(Component camera, float amount) { }
}

public static class GameManager
{
    public static bool Both;
    public static Rect? ViewportFor(int p) => Both ? new Rect(p * 0.5f, 0f, 0.5f, 1f) : p == 0 ? new Rect(0f, 0f, 1f, 1f) : (Rect?)null;
}

public static class Controls { public static string Say(int p, string first, string second, string pad) => p == 0 ? first : second; }

/// <summary>Writes down what it's told to draw, for see.js.</summary>
public static class UI
{
    public static readonly List<string> Told = new List<string>();
    public static float W = 1920f;
    public const float H = 1080f, Scale = 1f;
    public static readonly Color Accent = new Color(1f, 0.78f, 0.25f), Danger = new Color(1f, 0.32f, 0.27f);
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
    public static float Pulse(float speed) => 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed);

    public static void Say(string what, Rect r, Color c, string text, int size, TextAnchor align = TextAnchor.MiddleCenter) => Told.Add(System.Text.Json.JsonSerializer.Serialize(new
    {
        what, r = new[] { r.x, r.y, r.width, r.height }, c = new[] { c.r, c.g, c.b, c.a }, text, size, align = align.ToString(), turn = new[] { GUI.matrix.Angle, GUI.matrix.Round.x, GUI.matrix.Round.y },
    }));
    public static void Fill(Rect r, Color c) => Say("fill", r, c, "", 0);
    public static void Vignette(Rect r, Color c) => Say("vignette", r, c, "", 0);
    public static void Circle(Vector2 at, float radius, Color c) => Say("circle", new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c, "", 0);
    public static void Triangle(Rect r, Color c) => Say("triangle", r, c, "", 0);
    public static void Pixels(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter) => Say("pixels", r, c, text, size, align);
    public static void Text(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true, int outline = 2) => Say(bold ? "bold" : "text", r, c, text, size, align);
    /// <summary>About as wide as Jersey 10 is.</summary>
    public static float MeasurePixels(string text, int size) => text.Length * size * 0.385f;
    public static void HurtArc(Vector2 centre, float angle, float strength)
    {
        for (int k = -9; k <= 9 && strength > 0f; k++)
        {
            float a = (angle + k * 2.6f) * Mathf.Deg2Rad;
            Circle(centre + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 150f, 7f - Mathf.Abs(k) * 0.55f, Alpha(Danger, Mathf.Clamp01(strength) * 0.75f));
        }
    }
}

namespace Cursed
{
    public sealed class CurseAudio
    {
        public CurseAudio(GameObject host) { }
        public void React(CurseState s, Sim.Moment m) { }
        public void Update(CurseState s, CurseView view, float dt) { }
    }

    /// <summary>see.js does what the real one does.</summary>
    public sealed class CurseTape : MonoBehaviour { public float Near, Jolt, Black; public int Self; }
}
