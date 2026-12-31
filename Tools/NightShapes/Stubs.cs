// The little that the graveyard's code needs of Unity and of the rest of the game, besides Tools/Tests/Unity.cs. Nothing here draws or moves.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine
{
    public struct Color : IEquatable<Color>
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color black => new Color(0f, 0f, 0f);
        public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k);
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
        public bool Equals(Color o) => (r, g, b, a).Equals((o.r, o.g, o.b, o.a));
        public override bool Equals(object o) => o is Color c && Equals(c);
        public override int GetHashCode() => (r, g, b, a).GetHashCode();
    }

    public enum HideFlags { DontUnloadUnusedAsset }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
    namespace Rendering { public enum IndexFormat { UInt16, UInt32 } public enum ShadowCastingMode { Off, On } }

    public class Object
    {
        public string name = ""; public HideFlags hideFlags;
        public static T Instantiate<T>(T what) => what;
        public static void Destroy(Object o) { }
        public static void DestroyImmediate(Object o) { }
    }
    public class Mesh : Object
    {
        public readonly List<Vector3> Verts = new List<Vector3>(), Normals = new List<Vector3>(); public readonly List<Color> Colors = new List<Color>(); public readonly List<int> Tris = new List<int>();
        public Rendering.IndexFormat indexFormat;
        public void SetVertices(List<Vector3> v) => Verts.AddRange(v);
        public void SetNormals(List<Vector3> v) => Normals.AddRange(v);
        public void SetTangents(List<Vector4> v) { }
        public void SetColors(List<Color> v) => Colors.AddRange(v);
        public void SetTriangles(List<int> v, int part) => Tris.AddRange(v);
        public void RecalculateBounds() { }
    }
    public class Material : Object { public Looks.Kind kind; public Color color; public int renderQueue; public void SetFloat(string name, float v) { } }

    public class Component : Object
    {
        public GameObject gameObject; public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
    }
    public class MonoBehaviour : Component { }
    public class MeshFilter : Component { public Mesh sharedMesh { get => gameObject.Mesh; set => gameObject.Mesh = value; } }
    public class Renderer : Component { public Material sharedMaterial { get => gameObject.Paint; set => gameObject.Paint = value; } public Material material { get => gameObject.Paint; set => gameObject.Paint = value; } public Rendering.ShadowCastingMode shadowCastingMode; }
    public class MeshRenderer : Renderer { }
    public class Light : Component { public float intensity; public bool enabled; }
    public class Collider : Component { }
    public class BoxCollider : Collider { public Vector3 size; }
    public class CapsuleCollider : Collider { public float radius, height; }
    public class CharacterController : Collider { }
    public struct RaycastHit { public Collider collider; }
    public static class Physics
    {
        public static void SyncTransforms() { }
        public static Collider[] OverlapCapsule(Vector3 a, Vector3 b, float r) => new Collider[0];
        public static bool Raycast(Vector3 from, Vector3 way, out RaycastHit hit, float far) { hit = default; return false; }
    }
    public static class Time { public static float time = 3f, deltaTime = 0f; }
    public static class Random { static readonly System.Random r = new System.Random(1); public static float value => (float)r.NextDouble(); public static int Range(int a, int b) => r.Next(a, b); public static float Range(float a, float b) => a + (b - a) * value; }
    public static class RenderSettings { public static Color fogColor = new Color(0.055f, 0.07f, 0.11f); }

    public class Transform : Component
    {
        public Transform Parent; public Vector3 localPosition = Vector3.zero, localScale = Vector3.one; public Quaternion localRotation = Quaternion.identity;
        public Quaternion rotation => Parent == null ? localRotation : Parent.rotation * localRotation;
        public void SetParent(Transform p, bool stay) => Parent = p;
        public bool IsChildOf(Transform t) => this == t || Parent != null && Parent.IsChildOf(t);
        public Transform Root => Parent == null ? this : Parent.Root;
        public Vector3 Out(Vector3 v) { v = localPosition + localRotation * Vector3.Scale(v, localScale); return Parent == null ? v : Parent.Out(v); }
        public Matrix4x4 ToWorld { get { var o = Out(Vector3.zero); return new Matrix4x4 { At = o, X = Out(Vector3.right) - o, Y = Out(Vector3.up) - o, Z = Out(Vector3.forward) - o }; } }
    }
    public class GameObject : Object
    {
        public static readonly List<GameObject> All = new List<GameObject>();
        readonly List<Component> parts = new List<Component>(); public Transform transform; public Mesh Mesh; public Material Paint = new Material(); public int layer;
        public GameObject(string name = "") { this.name = name; transform = new Transform { gameObject = this }; All.Add(this); }
        public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this }; parts.Add(c); return c; }
        public T GetComponent<T>() where T : Component { foreach (var c in parts) if (c is T t) return t; return null; }
        public void SetActive(bool on) { }
        public static GameObject CreatePrimitive(PrimitiveType t) { var go = new GameObject(t.ToString()); go.AddComponent<MeshFilter>().sharedMesh = new Mesh(); go.AddComponent<MeshRenderer>(); return go; }
    }
}

public static class Looks
{
    public enum Kind : byte { Lit, Unlit, Glow, Smoke, Mist, Beam, Sky, Stone, Blocks, Earth, Wood, Hedge, Hide, Plants }
    public static bool Solid(Kind k) => k == Kind.Lit || k >= Kind.Stone;
    public static Material New(Kind k, Color c) => new Material { kind = k, color = c };
    public static GameObject Glow(Transform parent, Vector3 pos, float size, Color c, string name) => new GameObject(name);
    public static GameObject Effect(Kind k, Transform parent, Vector3 pos, Vector3 size, Color c, string name) { var go = new GameObject(name); go.AddComponent<MeshRenderer>(); return go; }
}
public static class UI { public static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a); }
public class Flicker : MonoBehaviour { public Light Lamp; public GameObject[] Glows; }
public static class Make
{
    public static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
    public static GameObject Look(GameObject go, float gloss, float metallic) => go;
    public static GameObject NoShadow(GameObject go) => go;
    public static Light Sun(Transform parent, Color c, float power, Vector3 turn) => new GameObject("Sun").AddComponent<Light>();
    public static Light Lamp(Transform parent, Vector3 at, Color c, float far, float power) => new GameObject("Lamp").AddComponent<Light>();
    public static GameObject Glow(PrimitiveType t, Transform parent, Vector3 at, Vector3 size, Color c, string name) => new GameObject(name);
    public static void Atmosphere(Color sky, Color side, Color ground, Color fog, float thick) { }
}
