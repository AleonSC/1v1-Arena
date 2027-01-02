// What the view of Floor Model needs of the rest of the game: see Stand.cs in ApexPress.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class Make
{
    public static Camera Cam(Transform parent, string name, Color back) { var go = new GameObject(name); go.transform.SetParent(parent, false); var c = go.AddComponent<Camera>(); c.backgroundColor = back; go.AddComponent<PostFx>(); return c; }
}
public static class Controls { public static string Say(string keys, string pad) => keys; }
public struct FpsInput { public Vector2 Move, Look; public bool Fire, Aim, Sprint; }

/// <summary>What the HUD draws: roughly where it is.</summary>
public static class UI
{
    public static readonly List<object[]> Drawn = new List<object[]>();
    public static float W => Screen.width / (Screen.height / 1080f);
    public const float H = 1080f;
    public static void Put(string what, Rect r, Color c, params object[] more) { if (c.a > 0.002f) Drawn.Add(new object[] { what, r.x, r.y, r.width, r.height, c.r, c.g, c.b, c.a }.Concat(more).ToArray()); }
    public static void Fill(Rect r, Color c) => Put("fill", r, c);
    public static void Circle(Vector2 at, float radius, Color c) => Put("circle", new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
}
namespace Showroom
{
    public static class ShowType
    {
        public static float Wide(string text, int size) => text.Length * size * 0.61f;
        public static void Write(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter) => UI.Put("label", r, c, size, (int)align, new[] { 1f, 0f, 0f, 1f, 0f, 0f }, text);
        public static void Brass(Rect r, float a = 1f) { for (int i = 0; i < 40; i++) UI.Fill(new Rect(r.x + r.width * i / 40f, r.y, r.width / 40f + 0.6f, r.height), UI.Alpha(ShowHud.Polish(i / 40f), a)); }
        public static void Squares(Rect r, bool up) { for (int i = 0; i < (up ? r.height : r.width) / 8f; i++) UI.Fill(up ? new Rect(r.x + 5f * (i % 2), r.y + i * 8f, 5f, 8f) : new Rect(r.x + i * 8f, r.y + 5f * (i % 2), 8f, 5f), ShowHud.Line); }
    }

    /// <summary>The flashlight's own picture is drawn by page.js: here it's only said from where.</summary>
    public sealed class ShowShade
    {
        public const int Size = 1024;
        public const float Angle = 38f;
        public ShowShade(Transform world) { }
        public void Draw(Vector3 at, Quaternion turn) => Paper.Map = new Paper.Aside { image = "_TorchMap", shader = "FloorModel/ShowDepth", size = Size, fov = Angle, near = 0.05f, far = 40f, eye = at, turn = turn, without = 1 << ShowView.Held };
        public void Destroy() { }
    }
}
