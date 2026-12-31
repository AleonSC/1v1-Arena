// What the models of Zombie Survival need of Unity and of the rest of the game. Vectors and turns are in Tools/Tests/Unity.cs.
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
        static byte B(float v) => (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(v));
        public static implicit operator Color32(Color c) => new Color32 { r = B(c.r), g = B(c.g), b = B(c.b), a = B(c.a) };
    }
    public struct Bounds { public Vector3 center, size; public Bounds(Vector3 c, Vector3 s) { center = c; size = s; } }
    [Flags] public enum HideFlags { None = 0, HideAndDontSave = 61 }
    public class Object { public string name { get; set; } = ""; public HideFlags hideFlags; }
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
    public class MaterialPropertyBlock { public void SetColor(int id, Color c) { } public void SetVector(int id, Vector4 v) { } }
    public class Material : Object { public bool enableInstancing; public Material(Shader s) { } public void SetFloat(string n, float v) { } }
    public class Shader : Object { public static Texture2D Noise; public static int PropertyToID(string n) => 0; public static Shader Find(string n) => new Shader(); public static void SetGlobalTexture(string n, Texture2D t) => Noise = t; }
    public static class Resources { public static T Load<T>(string n) where T : class, new() => new T(); }
    public enum TextureFormat { RGBA32 }
    public enum TextureWrapMode { Repeat }
    public enum FilterMode { Trilinear }
    public class Texture2D : Object
    {
        public TextureWrapMode wrapMode; public FilterMode filterMode; public int anisoLevel; public Color32[] Pixels;
        public Texture2D(int w, int h, TextureFormat f, bool mips, bool linear) { }
        public void SetPixels32(Color32[] p) => Pixels = p;
        public void Apply(bool mips, bool forget) { }
    }
}
namespace UnityEngine.Rendering
{
    public enum IndexFormat { UInt16, UInt32 }
    public enum LightProbeUsage { Off }
    public enum ReflectionProbeUsage { Off }
    public enum ShadowCastingMode { Off, On }
}

public static class Make
{
    public static readonly UnityEngine.Color[] PlayerColors = { new UnityEngine.Color(1.00f, 0.36f, 0.32f), new UnityEngine.Color(0.28f, 0.62f, 1.00f) }; // as in Core/Make.cs
    public static UnityEngine.Color Shade(UnityEngine.Color c, float k) => new UnityEngine.Color(c.r * k, c.g * k, c.b * k, c.a);
}
public static class UI { public static UnityEngine.Color Alpha(UnityEngine.Color c, float a) => new UnityEngine.Color(c.r, c.g, c.b, a); }
