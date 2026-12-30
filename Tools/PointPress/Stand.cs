// What the view and HUD of Pointed Out need of Unity and of the rest of the game. They draw with a list of commands and no objects, so that
// is what is written down here, for page.js to do again in a browser. Vectors and matrices are in Tools/Tests/Unity.cs.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using UnityEngine;

/// <summary>Everything that was drawn, in order.</summary>
static class Paper
{
    static BinaryWriter bytes;
    static string folder;
    static readonly Dictionary<string, object> meshes = new Dictionary<string, object>();
    static readonly Dictionary<(Texture, int), string> textures = new Dictionary<(Texture, int), string>();
    static readonly List<object> shots = new List<object>();
    public static List<object> Steps = new List<object>();

    public static void Begin(string into) { Directory.CreateDirectory(folder = into); bytes = new BinaryWriter(new BufferedStream(File.Create(Path.Combine(folder, "meshes.bin")))); }
    public static void End() { bytes.Dispose(); File.WriteAllText(Path.Combine(folder, "scene.json"), JsonSerializer.Serialize(new { meshes, shots, textures = textures.Values })); }
    public static void Shot(string name, string about) { shots.Add(new { name, about, width = Screen.width, height = Screen.height, steps = Steps, hud = UI.Drawn.ToList() }); Steps = new List<object>(); }

    public static float[] M(Matrix4x4 m) => new[] { m.m00, m.m10, m.m20, m.m30, m.m01, m.m11, m.m21, m.m31, m.m02, m.m12, m.m22, m.m32, m.m03, m.m13, m.m23, m.m33 }; // by column

    public static string Image(Texture t)
    {
        if (t == null) return null;
        if (t is RenderTexture r) return "film" + r.Number;
        var p = (Texture2D)t;
        if (textures.TryGetValue((t, p.Version), out string name)) return name;
        name = textures[(t, p.Version)] = $"texture{textures.Count}.{t.width}.{(p.Raw != null ? "float" : "bytes")}";
        File.WriteAllBytes(Path.Combine(folder, name), p.Raw ?? p.Pixels.SelectMany(c => new[] { c.r, c.g, c.b, c.a }).ToArray());
        return name;
    }

    /// <summary>In the way page.js of ApexPress reads them.</summary>
    public static string Keep(Mesh m)
    {
        string key = m.name;
        if (meshes.ContainsKey(key)) return key;
        long at = bytes.BaseStream.Position;
        int n = m.At.Length;
        foreach (var v in m.At.Concat(m.Normals)) { bytes.Write(v.x); bytes.Write(v.y); bytes.Write(v.z); }
        bytes.Write(new byte[n * 4]);
        foreach (var v in m.Marks) { bytes.Write(v.x); bytes.Write(v.y); bytes.Write(0f); bytes.Write(1f); }
        bytes.Write(new byte[n * 32]);
        foreach (int t in m.Triangles) bytes.Write(t);
        bytes.Flush();
        meshes[key] = new { at, vertices = n, indices = m.Triangles.Length };
        return key;
    }
}

public static class Controls { public static readonly bool OnPad = Environment.GetEnvironmentVariable("PAD") != null; public static string Say(string keys, string pad) => OnPad ? pad : keys; }
public struct FpsInput { public Vector2 Move, Look; public bool Fire, Aim, Extra, Sprint; }
public class PlayerView : MonoBehaviour { public int Player; }

/// <summary>What the HUD draws, for hud() in page.js of ApexPress.</summary>
public static class UI
{
    public const float H = 1080f;
    public static float W => Screen.width / (Screen.height / H);
    public static readonly List<object[]> Drawn = new List<object[]>();
    static readonly float[] one = { 1f, 0f, 0f, 1f, 0f, 0f };
    static void Put(string what, Rect r, Color c, params object[] more) { if (c.a > 0.002f) Drawn.Add(new object[] { what, r.x, r.y, r.width, r.height, c.r, c.g, c.b, c.a }.Concat(more).ToArray()); }
    public static Color Alpha(Color c, float a) { c.a *= a; return c; }
    public static void Fill(Rect r, Color c) => Put("fill", r, c);
    public static void Image(Rect r, Texture t, Color c) => Put("image", r, c, Paper.Image(t), 0, one, "");
    public static void Pixels(Rect r, string text, int size, Color c, TextAnchor how = TextAnchor.MiddleCenter) => Put("label", r, c, size, (int)how, one, text);
    public static float MeasurePixels(string text, int size) => Letters.Wide(text, size);
}

/// <summary>How wide the font's letters are, from the font itself.</summary>
static class Letters
{
    static byte[] all; static int cmap, hmtx, count; static float em = 1f;
    static int S(int at) => all[at] << 8 | all[at + 1];
    static int L(int at) => S(at) << 16 | S(at + 2);
    public static void Load(string file)
    {
        all = File.ReadAllBytes(file);
        var at = new Dictionary<string, int>();
        for (int i = 0; i < S(4); i++) at[System.Text.Encoding.ASCII.GetString(all, 12 + i * 16, 4)] = L(12 + i * 16 + 8);
        em = S(at["head"] + 18); count = S(at["hhea"] + 34); hmtx = at["hmtx"];
        for (int i = 0; i < S(at["cmap"] + 2); i++) { int t = at["cmap"] + L(at["cmap"] + 4 + i * 8 + 4); if (S(t) == 4) cmap = t; }
    }
    static int Glyph(char c)
    {
        int n = S(cmap + 6) / 2;
        for (int i = 0; i < n; i++)
        {
            int end = S(cmap + 14 + i * 2), start = S(cmap + 16 + n * 2 + i * 2);
            if (c > end || c < start) continue;
            int off = cmap + 16 + n * 6 + i * 2;
            return S(off) == 0 ? c + S(cmap + 16 + n * 4 + i * 2) & 0xffff : S(off + S(off) + (c - start) * 2);
        }
        return 0;
    }
    public static float Wide(string text, float size) => text.Sum(c => S(hmtx + 4 * Math.Min(Glyph(c), count - 1))) * size / em;
}

namespace UnityEngine.Rendering
{
    public enum IndexFormat { UInt16, UInt32 }
    public struct RenderTargetIdentifier { public RenderTexture Of; public static implicit operator RenderTargetIdentifier(RenderTexture t) => new RenderTargetIdentifier { Of = t }; public static implicit operator RenderTargetIdentifier(RenderBuffer t) => new RenderTargetIdentifier { Of = t.Of }; }
    public sealed class CommandBuffer
    {
        public string name;
        public readonly List<object> Steps = new List<object>();
        public void Clear() => Steps.Clear();
        public void Release() { }
        public void SetGlobalMatrix(string name, Matrix4x4 m) => Steps.Add(new { what = "set", name, value = Paper.M(m) });
        public void SetGlobalVector(string name, Vector4 v) => Steps.Add(new { what = "set", name, value = new[] { v.x, v.y, v.z, v.w } });
        static object T(RenderTexture t) => new { name = Paper.Image(t), t.width, t.height, format = t.Format.ToString() };
        public void SetRenderTarget(RenderTexture t) => Steps.Add(new { what = "onto", to = new[] { T(t) } });
        public void SetRenderTarget(RenderTargetIdentifier[] all, RenderTargetIdentifier depth) => Steps.Add(new { what = "onto", to = all.Select(t => T(t.Of)).ToArray() });
        public void ClearRenderTarget(bool depth, bool color, Color c) => Steps.Add(new { what = "clear", color = new[] { c.r, c.g, c.b, c.a } });
        public void DrawMesh(Mesh mesh, Matrix4x4 at, Material m, int part, int pass, MaterialPropertyBlock own) => Draw(mesh, at, m, pass, 1, own);
        public void DrawMeshInstancedProcedural(Mesh mesh, int part, Material m, int pass, int count, MaterialPropertyBlock own) { if (count <= 0) throw new ArgumentException("nobody to draw"); Draw(mesh, Matrix4x4.identity, m, pass, count, own); }
        void Draw(Mesh mesh, Matrix4x4 at, Material m, int pass, int count, MaterialPropertyBlock own) => Steps.Add(new { what = "draw", shader = m.shader.name, mesh = Paper.Keep(mesh), at = Paper.M(at), pass, count, own = own.Values.ToDictionary(p => p.Key, p => p.Value), of = m });
    }
}

namespace UnityEngine
{
    using Rendering;
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color clear => new Color(0f, 0f, 0f, 0f);
    }
    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        static byte B(float v) => (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(v));
        public static implicit operator Color32(Color c) => new Color32(B(c.r), B(c.g), B(c.b), B(c.a));
        public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
    }
    public struct Bounds { public Bounds(Vector3 center, Vector3 size) { } }
    public enum HideFlags { None, HideAndDontSave, DontUnloadUnusedAsset }
    public class Object { public string name = ""; public HideFlags hideFlags; public static void Destroy(Object o) { } }
    public class Component : Object { public GameObject gameObject; public Transform transform => gameObject.transform; public T GetComponent<T>() where T : class => gameObject.Parts.OfType<T>().FirstOrDefault(); }
    public class MonoBehaviour : Component { }
    public sealed class Transform { public void SetParent(Transform to, bool stay) { } }
    public sealed class GameObject : Object
    {
        public readonly List<Component> Parts = new List<Component>();
        public readonly Transform transform = new Transform();
        public GameObject(string name) { this.name = name; }
        public T AddComponent<T>() where T : Component, new() { var t = new T { gameObject = this }; Parts.Add(t); return t; }
    }
    public enum CameraClearFlags { SolidColor }
    public sealed class Camera : Component { public CameraClearFlags clearFlags; public Color backgroundColor; public int cullingMask; public bool allowHDR, allowMSAA; }

    public sealed class Mesh : Object
    {
        public Vector3[] At, Normals; public Vector2[] Marks; public int[] Triangles;
        public Bounds bounds; public IndexFormat indexFormat;
        public void SetVertices(List<Vector3> v) => At = v.ToArray();
        public void SetNormals(List<Vector3> v) => Normals = v.ToArray();
        public void SetUVs(int n, List<Vector2> v) => Marks = v.ToArray();
        public void SetTriangles(List<int> v, int part) => Triangles = v.ToArray();
        public void UploadMeshData(bool forget) { }
    }

    public enum FilterMode { Point, Bilinear }
    public enum TextureWrapMode { Clamp, Repeat }
    public enum TextureFormat { RGBA32, RGBAFloat }
    public class Texture : Object { public int width, height; public FilterMode filterMode; public TextureWrapMode wrapMode; }
    public sealed class Texture2D : Texture
    {
        public Color32[] Pixels; public byte[] Raw; public int Version;
        public Texture2D(int w, int h, TextureFormat f, bool mips, bool linear) { width = w; height = h; Pixels = new Color32[w * h]; }
        public void SetPixel(int x, int y, Color c) => Pixels[x + y * width] = c;
        public void SetPixels32(Color32[] c) => Pixels = c;
        public void SetPixelData<T>(T[] all, int mip) where T : struct => Raw = MemoryMarshal.AsBytes(all.AsSpan()).ToArray();
        public void Apply(bool mips) => Version++;
    }
    public enum RenderTextureFormat { ARGB32, RFloat }
    public enum RenderTextureReadWrite { Linear, sRGB }
    public struct RenderBuffer { public RenderTexture Of; }
    public sealed class RenderTexture : Texture
    {
        static int count; public readonly int Number; public readonly RenderTextureFormat Format;
        static readonly Stack<RenderTexture> free = new Stack<RenderTexture>();
        public RenderTexture(int w, int h, int depth, RenderTextureFormat f, RenderTextureReadWrite way) { width = w; height = h; Format = f; Number = count++; }
        public RenderBuffer colorBuffer => new RenderBuffer { Of = this };
        public RenderBuffer depthBuffer => new RenderBuffer { Of = this };
        public bool IsCreated() => true;
        public void Release() { }
        static readonly List<RenderTexture> kept = new List<RenderTexture>();
        public static RenderTexture GetTemporary(int w, int h, int depth, RenderTextureFormat f, RenderTextureReadWrite way) { var t = kept.Find(k => k.width == w && k.height == h && k.Format == f); if (t != null) { kept.Remove(t); return t; } return new RenderTexture(w, h, depth, f, way); }
        public static void ReleaseTemporary(RenderTexture t) => kept.Add(t);
    }
    public static class GL { public static Matrix4x4 GetGPUProjectionMatrix(Matrix4x4 m, bool film) => m; }
    public sealed class Shader : Object { }
    public static class Resources { public static T Load<T>(string name) where T : Object => new Shader { name = name } as T; }
    public class MaterialPropertyBlock { public readonly Dictionary<string, float[]> Values = new Dictionary<string, float[]>(); public void SetVector(string name, Vector4 v) => Values[name] = new[] { v.x, v.y, v.z, v.w }; }
    public sealed class Material : Object
    {
        public readonly Shader shader; readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Dictionary<string, Texture> textures = new Dictionary<string, Texture>();
        public Material(Shader s) { shader = s; }
        public void SetVector(string name, Vector4 v) => block.SetVector(name, v);
        public void SetTexture(string name, Texture t) => textures[name] = t;
        public object Now() => new { what = "ink", values = block.Values.ToDictionary(p => p.Key, p => p.Value), images = textures.Where(p => p.Value != null).ToDictionary(p => p.Key, p => Paper.Image(p.Value)) };
    }
    public static class Graphics
    {
        public static void ExecuteCommandBuffer(CommandBuffer b)
        {
            var m = b.Steps.Select(s => s.GetType().GetProperty("of")?.GetValue(s) as Material).FirstOrDefault(s => s != null);
            if (m != null) Paper.Steps.Add(m.Now());
            Paper.Steps.AddRange(b.Steps.Select(s => { var draw = s.GetType(); return draw.GetProperty("of") == null ? s : draw.GetProperties().Where(p => p.Name != "of").ToDictionary(p => p.Name, p => p.GetValue(s)); }));
        }
        public static void Blit(Texture from, RenderTexture to) { }
        public static void Blit(Texture from, RenderTexture to, Material m, int pass) { Paper.Steps.Add(m.Now()); Paper.Steps.Add(new { what = "blit", shader = m.shader.name, pass, to = to == null ? null : new { name = Paper.Image(to), to.width, to.height, format = to.Format.ToString() } }); }
    }

    public static class Time { public static float unscaledDeltaTime = Pointed.Sim.Rules.Frame; }
    public static class Screen { public static int width = 1920, height = 1080; }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight }
    public sealed class AudioClip : Object { public static AudioClip Create(string name, int n, int channels, int rate, bool stream) => new AudioClip(); public void SetData(float[] v, int at) { } }
}
