// What TinHud.cs and TinShow.cs need of Unity and of the rest of the game to be written down as well. press.py puts it over the picture.
using System;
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
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
    }
    public enum TextAnchor { MiddleLeft, MiddleCenter, MiddleRight }
}

/// <summary>Rectangles, circles and lettering, on a screen of 1080 lines.</summary>
public static class UI
{
    public static TextWriter Out = TextWriter.Null;
    public static float W = 1920f;
    static string S(params float[] v) => string.Join(" ", Array.ConvertAll(v, x => x.ToString("0.###", CultureInfo.InvariantCulture)));
    static void Put(string kind, Rect r, Color c, string more = "") => Out.WriteLine(kind + " " + S(r.x, r.y, r.width, r.height, c.r, c.g, c.b, Mathf.Clamp01(c.a)) + more);
    public static void Fill(Rect r, Color c) => Put("fill", r, c);
    public static void Circle(Vector2 at, float radius, Color c) => Put("circle", new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static void Pixels(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter) { if (text.Length > 0) Put("text", r, c, " " + size + " " + (int)align + " " + text); }
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
}
public static class Controls { public static bool SoloMachine; public static bool OnPad(int player) => false; }
