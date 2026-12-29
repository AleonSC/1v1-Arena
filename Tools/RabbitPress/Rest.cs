// What the view of Rabbit Hole needs of the rest of the game: see Stand.cs in ApexPress.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class Make
{
    public static readonly Color[] PlayerColors = { new Color(1.00f, 0.36f, 0.32f), new Color(0.28f, 0.62f, 1.00f) };
    public static Camera Cam(Transform parent, string name, Color back) { var go = new GameObject(name); go.transform.SetParent(parent, false); var c = go.AddComponent<Camera>(); c.backgroundColor = back; go.AddComponent<PostFx>(); return c; }
}
public static class Controls { public static string Say(string keys, string pad) => keys; }
public struct FpsInput { public Vector2 Move, Look; }

/// <summary>What the HUD draws: roughly where it is.</summary>
public static class UI
{
    public static readonly List<object[]> Drawn = new List<object[]>();
    public static float W => Screen.width / (Screen.height / 1080f);
    public const float H = 1080f;
    public static void Put(string what, Rect r, Color c, params object[] more) { if (c.a > 0.002f) Drawn.Add(new object[] { what, r.x, r.y, r.width, r.height, c.r, c.g, c.b, c.a }.Concat(more).ToArray()); }
    public static void Fill(Rect r, Color c) => Put("fill", r, c);
    public static void Vignette(Rect r, Color c) { }
    public static void Circle(Vector2 at, float radius, Color c) => Put("circle", new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static void Heart(Vector2 at, float size, Color c) => Put("text", new Rect(at.x - size, at.y - size, size * 2f, size * 2f), c, (int)(size * 1.6f), (int)TextAnchor.MiddleCenter, 0, "\u2665");
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
}
namespace Rabbit
{
    public static class RabbitType { public static void Write(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, float line = 2f) => UI.Put("text", r, c, size, (int)align, (int)line, text); }
}
