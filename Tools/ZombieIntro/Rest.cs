// What the intro needs of Unity and of the rest of the game. Vectors and turns are in Tools/Tests/Unity.cs. Whatever is drawn is written down, for page.js.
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
        public static Color black => new Color(0f, 0f, 0f);
        public static Color clear => new Color(0f, 0f, 0f, 0f);
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return x * (1f - t) + y * t; }
        public static Color operator +(Color c, Color d) => new Color(c.r + d.r, c.g + d.g, c.b + d.b, c.a + d.a);
        public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k);
        public static bool operator ==(Color c, Color d) => c.Equals(d);
        public static bool operator !=(Color c, Color d) => !c.Equals(d);
        public override bool Equals(object o) => o is Color c && c.r == r && c.g == g && c.b == b && c.a == a;
        public override int GetHashCode() => HashCode.Combine(r, g, b, a);
    }
    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        static byte B(float v) => (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(v));
        public static implicit operator Color32(Color c) => new Color32 { r = B(c.r), g = B(c.g), b = B(c.b), a = B(c.a) };
    }
    public struct Bounds { public Vector3 center, size; public Bounds(Vector3 c, Vector3 s) { center = c; size = s; } }
    [Flags] public enum HideFlags { None = 0, HideAndDontSave = 61 }
    public class Object { public string name { get; set; } = ""; public HideFlags hideFlags; public static void Destroy(Object o) { } }
    public sealed class Mesh : Object
    {
        public Vector3[] vertices, normals;
        public Color[] colors;
        public Vector2[] uv;
        public int[] triangles;
        public Bounds bounds;
        public IndexFormat indexFormat;
        public void SetVertices(List<Vector3> v) => vertices = v.ToArray();
        public void SetNormals(List<Vector3> v) => normals = v.ToArray();
        public void SetColors(List<Color> v) => colors = v.ToArray();
        public void SetUVs(int n, List<Vector2> v) => uv = v.ToArray();
        public void SetTriangles(List<int> v, int part) => triangles = v.ToArray();
        public void RecalculateBounds()
        {
            Vector3 a = vertices[0], b = a;
            foreach (var p in vertices) { a = Vector3.Min(a, p); b = Vector3.Max(b, p); }
            bounds = new Bounds((a + b) * 0.5f, b - a);
        }
    }

    // Only so that Model.cs can be read: nothing here ever hangs a model on anything.
    public class Component : Object { public GameObject gameObject; }
    public class MonoBehaviour : Component { }
    public class Transform : Component { public Vector3 localPosition; public void SetParent(Transform t, bool stay) { } }
    public class GameObject : Object { public readonly Transform transform = new Transform(); public GameObject(string n) { } public T AddComponent<T>() where T : Component, new() => new T { gameObject = this }; }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class MeshRenderer : Component { public LightProbeUsage lightProbeUsage; public ReflectionProbeUsage reflectionProbeUsage; public ShadowCastingMode shadowCastingMode; public Material sharedMaterial; public void SetPropertyBlock(MaterialPropertyBlock b) { } }
    /// <summary>Numbers and pictures by name.</summary>
    public class Said : Object
    {
        public readonly Dictionary<string, object> All = new Dictionary<string, object>();
        public void SetFloat(int id, float v) => All[Shader.Names[id]] = new[] { v };
        public void SetVector(int id, Vector4 v) => All[Shader.Names[id]] = Drawn.V(v);
        public void SetVectorArray(int id, Vector4[] v) => All[Shader.Names[id]] = v.SelectMany(Drawn.V).ToArray();
        public void SetTexture(int id, Texture t) => All[Shader.Names[id]] = t.Id;
        public void SetColor(int id, Color c) { }
        public void SetFloat(string n, float v) { }
        public Dictionary<string, object> Copy() => new Dictionary<string, object>(All);
    }
    public class MaterialPropertyBlock : Said { }
    public class Material : Said { public bool enableInstancing; public Material(Shader s) => name = s.name; }
    public class Shader : Object
    {
        public static readonly List<string> Names = new List<string>();
        public static Texture2D Noise; public bool isSupported => true;
        public static int PropertyToID(string n) { int i = Names.IndexOf(n); if (i < 0) { i = Names.Count; Names.Add(n); } return i; }
        public static Shader Find(string n) => new Shader { name = n };
        public static void SetGlobalTexture(string n, Texture2D t) => Noise = t;
    }
    public static class Resources { public static T Load<T>(string n) where T : Object, new() => new T { name = n }; }
    public enum TextureFormat { RGBA32, RGBAFloat, RFloat }
    public enum RenderTextureFormat { ARGBHalf, Shadowmap }
    public enum RenderTextureReadWrite { Linear }
    public enum TextureWrapMode { Repeat, Clamp }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public class Texture : Object { static int count; public readonly int Id = ++count; public int width, height; public TextureWrapMode wrapMode; public FilterMode filterMode; public int anisoLevel; }
    public class Texture2D : Texture
    {
        public static readonly List<Texture2D> Known = new List<Texture2D>();
        public static readonly Texture2D blackTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false, true) { Pixels = new[] { new Color32(0, 0, 0, 0) } };
        public readonly TextureFormat Format; public Color32[] Pixels; public float[] Numbers;
        public Texture2D(int w, int h, TextureFormat f, bool mips, bool linear) { width = w; height = h; Format = f; Known.Add(this); }
        public void SetPixels32(Color32[] p) => Pixels = p;
        public void SetPixelData(Vector4[] v, int mip) => Numbers = v.SelectMany(Drawn.V).ToArray();
        public void SetPixelData(float[] v, int mip) => Numbers = v.ToArray();
        public void Apply(bool mips, bool forget = false) { }
    }
    public class RenderTexture : Texture
    {
        static readonly List<RenderTexture> free = new List<RenderTexture>();
        string kind;
        public static RenderTexture GetTemporary(int w, int h, int depth, RenderTextureFormat f, RenderTextureReadWrite rw, int smooth)
        {
            string kind = $"{w} {h} {depth} {f} {smooth}"; var t = free.Find(x => x.kind == kind);
            if (t != null) free.Remove(t); else t = new RenderTexture { width = w, height = h, kind = kind };
            Drawn.Add("sheet", t.Id, w, h, depth, f.ToString(), smooth, t); // t: its filter is only said later
            return t;
        }
        public static void ReleaseTemporary(RenderTexture t) => free.Add(t);
    }
    public static class SystemInfo { public static bool usesReversedZBuffer => false; public static bool SupportsTextureFormat(TextureFormat f) => true; public static bool SupportsRenderTextureFormat(RenderTextureFormat f) => true; }
    public static class GL { public static Matrix4x4 GetGPUProjectionMatrix(Matrix4x4 m, bool texture) => m; }
    public static class Graphics
    {
        public static void ExecuteCommandBuffer(CommandBuffer b) { Drawn.All.AddRange(b.Orders); }
        public static void Blit(RenderTexture from, RenderTexture to, Material m, int pass) => Drawn.Add("blit", from.Id, m.name, pass, m.Copy());
    }
    /// <summary>All that's been drawn in this picture so far.</summary>
    public static class Drawn
    {
        public static readonly List<object[]> All = new List<object[]>(); public static readonly List<Mesh> Meshes = new List<Mesh>();
        public static void Add(params object[] o) => All.Add(o);
        public static float[] V(Vector4 v) => new[] { v.x, v.y, v.z, v.w };
        public static float[] M(Matrix4x4 m) => Enumerable.Range(0, 4).SelectMany(r => V(m.GetRow(r))).ToArray();
        public static int Of(Mesh m) { int i = Meshes.IndexOf(m); if (i < 0) { i = Meshes.Count; Meshes.Add(m); } return i; }
    }
}
namespace UnityEngine.Rendering
{
    public enum IndexFormat { UInt16, UInt32 }
    public enum LightProbeUsage { Off }
    public enum ReflectionProbeUsage { Off }
    public enum ShadowCastingMode { Off, On }
    public class CommandBuffer
    {
        public string name; public readonly List<object[]> Orders = new List<object[]>();
        void Say(params object[] o) => Orders.Add(o);
        static string N(int id) => Shader.Names[id];
        public void Clear() => Orders.Clear();
        public void Release() { }
        public void SetRenderTarget(RenderTexture t) => Say("target", t.Id);
        public void ClearRenderTarget(bool depth, bool colour, Color c) => Say("clear", depth, colour, new[] { c.r, c.g, c.b, c.a });
        public void SetViewport(Rect r) => Say("view", r.x, r.y, r.width, r.height);
        public void SetGlobalFloat(int id, float v) => Say("set", N(id), new[] { v });
        public void SetGlobalVector(int id, Vector4 v) => Say("set", N(id), Drawn.V(v));
        public void SetGlobalVectorArray(int id, Vector4[] v) => Say("set", N(id), v.SelectMany(Drawn.V).ToArray());
        public void SetGlobalMatrix(int id, Matrix4x4 m) => Say("set", N(id), Drawn.M(m));
        public void SetGlobalMatrixArray(int id, Matrix4x4[] m) => Say("set", N(id), m.SelectMany(Drawn.M).ToArray());
        public void SetGlobalTexture(int id, Texture t) => Say("set", N(id), t.Id);
        public void DrawMesh(Mesh mesh, Matrix4x4 at, Material m, int part, int pass) => Say("draw", Drawn.Of(mesh), m.name, pass, 1, m.Copy());
        public void DrawMeshInstancedProcedural(Mesh mesh, int part, Material m, int pass, int many, MaterialPropertyBlock b) { var all = m.Copy(); foreach (var k in b.All) all[k.Key] = k.Value; Say("draw", Drawn.Of(mesh), m.name, pass, many, all); }
    }
}

public static class Make
{
    public static readonly UnityEngine.Color[] PlayerColors = { new UnityEngine.Color(1.00f, 0.36f, 0.32f), new UnityEngine.Color(0.28f, 0.62f, 1.00f) }; // as in Core/Make.cs
    public static UnityEngine.Color Shade(UnityEngine.Color c, float k) => new UnityEngine.Color(c.r * k, c.g * k, c.b * k, c.a);
}
public static class UI { public static UnityEngine.Color Alpha(UnityEngine.Color c, float a) => new UnityEngine.Color(c.r, c.g, c.b, a); }
