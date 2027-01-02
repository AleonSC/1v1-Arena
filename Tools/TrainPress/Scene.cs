// As much of Unity as Last Train needs to put its scene together and to draw its HUD. Nothing is drawn: Press.cs writes down what
// there is, and Art/LastTrain/press.py makes a picture of that.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace UnityEngine
{
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color black => new Color(0f, 0f, 0f);
        public static Color clear => new Color(0f, 0f, 0f, 0f);
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
        public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k);
    }

    public static class Random
    {
        public static System.Random Dice = new System.Random(5);
        public static float value => (float)Dice.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => Dice.Next(a, b);
        public static Vector3 onUnitSphere { get { Vector3 v; do v = new Vector3(value * 2f - 1f, value * 2f - 1f, value * 2f - 1f); while (v.sqrMagnitude > 1f || v.sqrMagnitude < 0.001f); return v.normalized; } }
        public static Vector3 insideUnitSphere => onUnitSphere * Mathf.Pow(value, 1f / 3f);
        public static Quaternion rotation => Quaternion.LookRotation(onUnitSphere, onUnitSphere);
    }

    public static class Time { public static float unscaledTime, time, deltaTime; public static int frameCount; }
    public static class Screen { public static int width = 1920, height = 1080; }

    // ---------------------------------------------------------------- things and where they are

    public enum HideFlags { None, DontSave, DontUnloadUnusedAsset, HideAndDontSave }
    [AttributeUsage(AttributeTargets.Class)] public sealed class RequireComponent : Attribute { public RequireComponent(Type t) { } }

    public class Object
    {
        public string name = "";
        public HideFlags hideFlags;
        public static void Destroy(Object o) { }
        public static GameObject Instantiate(GameObject source, Transform parent, bool stays)
        {
            var copy = new GameObject(source.name);
            copy.transform.SetParent(parent, stays);
            foreach (Transform child in source.transform.kids) Copy(child, copy.transform);
            return copy;
        }
        static void Copy(Transform from, Transform to)
        {
            var go = new GameObject(from.name); var t = go.transform;
            t.SetParent(to, false); t.localPosition = from.localPosition; t.localRotation = from.localRotation; t.localScale = from.localScale;
            foreach (var c in from.gameObject.parts)
                if (c is MeshFilter f) go.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;
                else if (c is SkinnedMeshRenderer s) { var n = go.AddComponent<SkinnedMeshRenderer>(); n.sharedMesh = s.sharedMesh; }
                else if (c is MeshRenderer) go.AddComponent<MeshRenderer>();
            foreach (var k in from.kids) Copy(k, t);
        }
        public static implicit operator bool(Object o) => o != null;
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public new string name { get => gameObject.name; set => gameObject.name = value; }
        public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
        public T[] GetComponentsInChildren<T>(bool hidden = false) where T : Component => gameObject.GetComponentsInChildren<T>(hidden);
        public T GetComponentInChildren<T>(bool hidden = false) where T : Component => GetComponentsInChildren<T>(hidden).FirstOrDefault();
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }

    public sealed class GameObject : Object
    {
        public readonly Transform transform;
        public readonly List<Component> parts = new List<Component>();
        public bool activeSelf { get; private set; } = true;
        public GameObject(string name) { this.name = name; transform = new Transform { gameObject = this }; parts.Add(transform); }
        public void SetActive(bool on) => activeSelf = on;
        public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this }; parts.Add(c); return c; }
        public T GetComponent<T>() where T : Component => parts.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool hidden = false) where T : Component
        {
            var all = new List<T>();
            void Go(Transform t) { if (!hidden && !t.gameObject.activeSelf) return; all.AddRange(t.gameObject.parts.OfType<T>()); foreach (var k in t.kids) Go(k); }
            Go(transform);
            return all.ToArray();
        }
    }

    /// <summary>Nothing in this game is larger one way than another with something turned about on it, so no shear comes up.</summary>
    public sealed class Transform : Component, IEnumerable
    {
        public readonly List<Transform> kids = new List<Transform>();
        public Transform parent { get; private set; }
        public Vector3 localPosition, localScale = Vector3.one;
        public Quaternion localRotation = Quaternion.identity;
        public IEnumerator GetEnumerator() => kids.GetEnumerator();
        public Matrix4x4 localToWorldMatrix { get { var own = Matrix4x4.TRS(localPosition, localRotation, localScale); return parent == null ? own : parent.localToWorldMatrix * own; } }
        public Quaternion rotation { get => parent == null ? localRotation : parent.rotation * localRotation; set => localRotation = parent == null ? value : Quaternion.Inverse(parent.rotation) * value; }
        public Vector3 position { get => parent == null ? localPosition : parent.TransformPoint(localPosition); set => localPosition = parent == null ? value : parent.InverseTransformPoint(value); }
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public Vector3 TransformPoint(Vector3 p) => localToWorldMatrix.MultiplyPoint3x4(p);
        public Vector3 InverseTransformPoint(Vector3 p) => localToWorldMatrix.inverse.MultiplyPoint3x4(p);
        public void SetPositionAndRotation(Vector3 at, Quaternion turn) { position = at; rotation = turn; }
        public void SetParent(Transform to, bool stays = true)
        {
            Vector3 at = position; var turn = rotation;
            parent?.kids.Remove(this); parent = to; to?.kids.Add(this);
            if (stays) { position = at; rotation = turn; }
        }
    }

    // ---------------------------------------------------------------- what they look like

    namespace Rendering { public enum ShadowCastingMode { Off, On } public enum LightProbeUsage { Off } public enum ReflectionProbeUsage { Off } }
    public enum SkinQuality { Auto, Bone1, Bone2, Bone4 }

    public sealed class Mesh : Object
    {
        public string File; // of a model
        public Vector3[] vertices = new Vector3[0], normals = new Vector3[0]; public Color[] colors = new Color[0]; public int[] triangles = new int[0];
        public void MarkDynamic() { }
        public void RecalculateBounds() { }
    }
    public sealed class MeshFilter : Component { public Mesh sharedMesh; }
    public class Renderer : Component
    {
        public Material sharedMaterial; public bool receiveShadows, enabled = true; public MaterialPropertyBlock Own;
        public Rendering.ShadowCastingMode shadowCastingMode; public Rendering.LightProbeUsage lightProbeUsage; public Rendering.ReflectionProbeUsage reflectionProbeUsage;
        public void GetPropertyBlock(MaterialPropertyBlock b) { b.Floats.Clear(); if (Own != null) foreach (var f in Own.Floats) b.Floats[f.Key] = f.Value; }
        public void SetPropertyBlock(MaterialPropertyBlock b) { Own = new MaterialPropertyBlock(); foreach (var f in b.Floats) Own.Floats[f.Key] = f.Value; }
    }
    public sealed class MeshRenderer : Renderer { }
    public sealed class SkinnedMeshRenderer : Renderer { public Mesh sharedMesh; public bool updateWhenOffscreen; public SkinQuality quality; }
    public sealed class MaterialPropertyBlock { public readonly Dictionary<int, float> Floats = new Dictionary<int, float>(); public void SetFloat(int id, float v) => Floats[id] = v; }

    public sealed class Shader : Object
    {
        public bool isSupported => true;
        public static readonly List<string> Ids = new List<string>();
        public static readonly Dictionary<int, Vector4[]> Globals = new Dictionary<int, Vector4[]>();
        public static int PropertyToID(string name) { int i = Ids.IndexOf(name); if (i < 0) { i = Ids.Count; Ids.Add(name); } return i; }
        public static void SetGlobalVector(int id, Vector4 v) => Globals[id] = new[] { v };
        public static void SetGlobalVectorArray(int id, Vector4[] v) => Globals[id] = (Vector4[])v.Clone();
    }
    public sealed class Material : Object
    {
        public Shader shader; public readonly Dictionary<int, float> Floats = new Dictionary<int, float>(); public readonly Dictionary<int, Vector4> Vectors = new Dictionary<int, Vector4>();
        public readonly Dictionary<int, Vector4[]> Arrays = new Dictionary<int, Vector4[]>();
        public Material(Shader s) => shader = s;
        public void SetFloat(string id, float v) => Floats[Shader.PropertyToID(id)] = v;
        public void SetVector(int id, Vector4 v) => Vectors[id] = v;
        public void SetVectorArray(int id, Vector4[] v) => Arrays[id] = (Vector4[])v.Clone();
        public void SetTexture(int id, Texture t) { }
    }

    public enum TextureFormat { RGBA32 } public enum FilterMode { Point, Bilinear, Trilinear } public enum TextureWrapMode { Repeat, Clamp }
    public enum RenderTextureFormat { ARGB32, ARGBHalf } public enum RenderTextureReadWrite { Default, Linear, sRGB }
    public class Texture : Object { public int width, height; public FilterMode filterMode; public TextureWrapMode wrapMode; }
    public sealed class Texture2D : Texture
    {
        public static readonly Texture2D whiteTexture = new Texture2D(4, 4, TextureFormat.RGBA32, false, false) { name = "white" };
        public Texture2D(int w, int h, TextureFormat f, bool mips, bool linear) { width = w; height = h; }
        public void LoadRawTextureData(byte[] b) { } public void Apply() { }
    }
    public sealed class RenderTexture : Texture
    {
        public bool useMipMap; public int antiAliasing;
        public RenderTexture(int w, int h, int depth, RenderTextureFormat f, RenderTextureReadWrite rw) { width = w; height = h; }
        public void Release() { }
        public static RenderTexture GetTemporary(int w, int h, int depth, RenderTextureFormat f) => new RenderTexture(w, h, depth, f, RenderTextureReadWrite.Default);
        public static void ReleaseTemporary(RenderTexture t) { }
    }
    public static class Graphics
    {
        public static readonly List<(Mesh Mesh, Matrix4x4 At, Material Material)> Loose = new List<(Mesh, Matrix4x4, Material)>();
        /// <summary>What pictures were made with, one after the other: the page, and in the intro what's done to that.</summary>
        public static readonly List<Material> Pages = new List<Material>();
        public static void DrawMesh(Mesh m, Matrix4x4 at, Material material, int layer, Camera c, int sub, MaterialPropertyBlock b, bool casts, bool gets) => Loose.Add((m, at, material));
        public static void Blit(Texture a, RenderTexture b, Material m) => Pages.Add(m);
        public static void Blit(Texture a, RenderTexture b) { }
    }

    public enum CameraClearFlags { SolidColor } public enum RenderingPath { Forward }
    public sealed class Camera : Behaviour
    {
        public CameraClearFlags clearFlags; public Color backgroundColor; public bool allowHDR, allowMSAA; public RenderingPath renderingPath; public float nearClipPlane, farClipPlane, fieldOfView = 60f, depth; public int cullingMask;
        public Rect rect = new Rect(0f, 0f, 1f, 1f); public RenderTexture targetTexture;
        float? own;
        public int pixelWidth => targetTexture != null ? targetTexture.width : Mathf.RoundToInt(rect.width * Screen.width);
        public int pixelHeight => targetTexture != null ? targetTexture.height : Mathf.RoundToInt(rect.height * Screen.height);
        public float aspect { get => own ?? (float)pixelWidth / pixelHeight; set => own = value; }
    }

    /// <summary>What Unity has read out of Assets/Resources. Press.cs fills it.</summary>
    public static class Resources
    {
        public static readonly Dictionary<string, Object> All = new Dictionary<string, Object>();
        public static T Load<T>(string path) where T : Object => All.TryGetValue(path, out var o) ? o as T : null;
    }

    // ---------------------------------------------------------------- the HUD

    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum EventType { Repaint, Layout } public sealed class Event { public static Event current; public EventType type; }
    public enum TextClipping { Overflow, Clip } public enum FontStyle { Normal, Bold, Italic }
    public sealed class Font : Object { public readonly Dictionary<char, float> Wide = new Dictionary<char, float>(); }
    public sealed class GUIContent { public string text; public GUIContent(string t) => text = t; }
    public sealed class RectOffset { }
    public sealed class GUIStyleState { public Color textColor; }
    public sealed class GUIStyle
    {
        public int fontSize; public TextAnchor alignment; public bool richText, wordWrap; public TextClipping clipping; public FontStyle fontStyle; public Font font; public GUIStyleState normal = new GUIStyleState(); public RectOffset padding, margin;
        public GUIStyle() { } public GUIStyle(GUIStyle s) { }
        public Vector2 CalcSize(GUIContent c) => new Vector2(font == null ? 0f : c.text.Sum(k => font.Wide.TryGetValue(k, out float w) ? w : 0.5f) * fontSize, fontSize);
    }
    public sealed class GUISkin { public GUIStyle label = new GUIStyle(); }
    public static class GUI
    {
        public static TextWriter Out = TextWriter.Null;
        public static Matrix4x4 matrix = Matrix4x4.identity; public static Color color = Color.white; public static GUISkin skin = new GUISkin();
        static string S(params float[] v) => string.Join(" ", v.Select(x => x.ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture)));
        static string Way(Rect r) => S(matrix.m00, matrix.m01, matrix.m03, matrix.m10, matrix.m11, matrix.m13, r.x, r.y, r.width, r.height, color.r, color.g, color.b, Mathf.Clamp01(color.a));
        public static void DrawTexture(Rect r, Texture t) => DrawTextureWithTexCoords(r, t, new Rect(0f, 0f, 1f, 1f));
        public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect uv) { if (color.a > 0f) Out.WriteLine("image " + t.name.Replace(' ', '_') + " " + Way(r) + " " + S(uv.x, uv.y, uv.width, uv.height)); }
        public static void Label(Rect r, string text, GUIStyle s) { if (color.a > 0f && text.Length > 0) Out.WriteLine("words " + s.font.name + " " + Way(r) + " " + s.fontSize + " " + (int)s.alignment + " " + text); }
    }
}
