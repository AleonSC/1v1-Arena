// What the view of Double Time needs of the rest of the game: see Stand.cs in ApexPress.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class Make
{
    public static Camera Cam(Transform parent, string name, Color back) { var go = new GameObject(name); go.transform.SetParent(parent, false); var c = go.AddComponent<Camera>(); c.backgroundColor = back; go.AddComponent<PostFx>(); return c; }
    public static Light Sun(Transform parent, Color color, float intensity, Vector3 euler) { var go = new GameObject("Sun"); go.transform.SetParent(parent, false); go.transform.localRotation = Quaternion.Euler(euler); return go.AddComponent<Light>(); }
    public static string PlayerName(int p) => "Player " + (p + 1);
}
public static class Controls { public static string Say(string keys, string pad) => keys; }
public struct SectorInput { public bool Fire, Left, Right, Up, Down; }

/// <summary>What the HUD draws: roughly where it is.</summary>
public static class UI
{
    public static readonly List<object[]> Drawn = new List<object[]>();
    public static float W => Screen.width / (Screen.height / 1080f);
    public const float H = 1080f;
    public static void Put(string what, Rect r, Color c, params object[] more) { if (c.a > 0.002f) Drawn.Add(new object[] { what, r.x, r.y, r.width, r.height, c.r, c.g, c.b, c.a }.Concat(more).ToArray()); }
    public static void Fill(Rect r, Color c) => Put("fill", r, c);
    public static void Triangle(Rect r, Color c) => Put("circle", r, c);
    public static void Vignette(Rect r, Color c) { float e = 46f; c.a *= 0.4f; Fill(new Rect(r.x, r.y, r.width, e), c); Fill(new Rect(r.x, r.yMax - e, r.width, e), c); Fill(new Rect(r.x, r.y, e, r.height), c); Fill(new Rect(r.xMax - e, r.y, e, r.height), c); }
    public static void Circle(Vector2 at, float radius, Color c) => Put("circle", new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
}
namespace Sector
{
    public static class SectorType
    {
        public static float Wide(string text, int size) => text.Length * size * 0.64f;
        public static void Write(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, float line = 3f, Color? edge = null) => UI.Put("text", r, c, size, (int)align, (int)line, text);
        public static Matrix4x4 Turn(Vector2 at, float degrees, float size) => default;
    }
}
