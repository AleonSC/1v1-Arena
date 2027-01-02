// What FairHud.cs needs of Unity and of the rest of the game to be written down as well: rectangles, circles and lettering, in the order
// they're drawn in, on a screen of 1080 lines. press.py puts them over the picture.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace UnityEngine
{
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color Lerp(Color x, Color y, float t) => new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t);
    }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public enum TextAnchor { MiddleLeft, MiddleCenter, MiddleRight }
    public enum TextureFormat { RGBA32 }
    public enum TextureWrapMode { Clamp }
    public enum FilterMode { Trilinear }
    public enum HideFlags { DontUnloadUnusedAsset }
    public class Texture { }
    public class Texture2D : Texture
    {
        static int count;
        public readonly int Number = count++, Size;
        public TextureWrapMode wrapMode; public FilterMode filterMode; public HideFlags hideFlags;
        public Texture2D(int w, int h, TextureFormat f, bool mips) { Size = w; }
        public void SetPixels32(Color32[] px) { var v = new byte[px.Length]; for (int i = 0; i < v.Length; i++) v[i] = px[i].a; File.WriteAllBytes(Path.Combine(UI.Folder, "shape" + Number + ".raw"), v); }
        public void Apply() { }
    }
    public static class GUI
    {
        static readonly Stack<Vector2> groups = new Stack<Vector2>();
        public static Matrix4x4 matrix = Matrix4x4.identity;
        public static Vector2 At;
        public static Rect Clip = new Rect(0f, 0f, 99999f, 99999f);
        public static void BeginGroup(Rect r) { groups.Push(At); At += new Vector2(r.x, r.y); Clip = new Rect(At.x, At.y, r.width, r.height); }
        public static void EndGroup() { At = groups.Pop(); Clip = new Rect(0f, 0f, 99999f, 99999f); }
    }
}

public static class UI
{
    public static TextWriter Out = TextWriter.Null;
    public static string Folder = ".";
    public static float W = 1920f, Clock;
    public const float H = 1080f;
    static string S(params float[] v) => string.Join(" ", Array.ConvertAll(v, x => x.ToString("0.###", CultureInfo.InvariantCulture)));
    static void Put(string kind, Rect r, Color c, string more = "")
    {
        // Only turned and grown round its own middle, which is all the HUD does
        var m = GUI.matrix;
        var at = m.MultiplyPoint3x4(new Vector3(r.x + r.width / 2f, r.y + r.height / 2f, 0f));
        var x = m.MultiplyVector(Vector3.right);
        Out.WriteLine(kind + " " + S(at.x + GUI.At.x, at.y + GUI.At.y, r.width, r.height, x.magnitude, Mathf.Atan2(x.y, x.x) * Mathf.Rad2Deg, c.r, c.g, c.b, Mathf.Clamp01(c.a), GUI.Clip.x, GUI.Clip.x + GUI.Clip.width) + more);
    }
    public static void Fill(Rect r, Color c) => Put("fill", r, c);
    public static void Circle(Vector2 at, float radius, Color c) => Put("circle", new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static void Image(Rect r, Texture t, Color c) => Put("shape", r, c, " " + ((Texture2D)t).Number);
    public static void Comic(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, float line = 0f) { if (text.Length > 0) Put("text", r, c, " " + size + " " + S(line) + " " + text); }
    /// <summary>Near enough: the letters are about this wide on average.</summary>
    public static float MeasureComic(string text, int size) => text.Length * size * 0.42f;
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
    public static float Pulse(float speed) => 0.5f + 0.5f * Mathf.Sin(Clock * speed);
}
/// <summary>Everybody is on the keyboard, and nobody moved a key.</summary>
public static class Controls { public static bool OnPad => false; public static string Say(string keys) => keys; public static string Say(string keys, string pad) => keys; }
public static class Make { public static string PlayerName(int p) => p == 0 ? "Red" : "Blue"; }

namespace Fair
{
    /// <summary>In the game this one has cameras (Scenarios/PopEm/FairEye.cs).</summary>
    public sealed class FairEye { public bool On; public Rect Part = new Rect(0f, 0f, 1f, 1f); public Seen Seen; }
}
