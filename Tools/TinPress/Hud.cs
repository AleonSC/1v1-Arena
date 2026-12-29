// What TinHud.cs and TinShow.cs need of Unity and of the rest of the game to be written down as well. press.py puts it over the picture.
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
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
    }
    public enum TextAnchor { MiddleLeft, MiddleCenter, MiddleRight }
}

/// <summary>Lettering, on a screen of 1080 lines.</summary>
public static class UI
{
    public static TextWriter Out = TextWriter.Null;
    public static float W = 1920f;
    static string S(params float[] v) => string.Join(" ", Array.ConvertAll(v, x => x.ToString("0.###", CultureInfo.InvariantCulture)));
    static void Put(string kind, Rect r, Color c, string more = "") => Out.WriteLine(kind + " " + S(r.x, r.y, r.width, r.height, c.r, c.g, c.b, Mathf.Clamp01(c.a)) + more);
    public static void Comic(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, float line = 0f) { if (text.Length > 0) Put("text", r, c, " " + size + " " + (int)align + " " + text); }
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
    /// <summary>Near enough: bold letters are about this wide on average.</summary>
    public static int Fits(string text, float width, int size) { while (text.Length > 1 && size > 9 && text.Length * size * 0.42f > width) size--; return size; }
}
/// <summary>Everybody is on the keyboard, and nobody moved a key.</summary>
public static class Controls { public static bool SoloMachine; public static bool OnPad(int player) => false; public static string Say(string keys) => keys; }

namespace Tin
{
    /// <summary>In the game this one draws (Scenarios/Tin/TinSigns.cs).</summary>
    public static class TinSigns
    {
        static readonly Dictionary<string, float> wide = new Dictionary<string, float>();
        public static void Read(string list) { foreach (string line in File.ReadAllLines(list)) { var q = line.Split(' '); if (q.Length > 4) wide[q[0]] = float.Parse(q[3], CultureInfo.InvariantCulture); } }
        public static float Wide(string name) => wide[name];
        public static void Put(string name, float x, float y, float big, Color own) => UI.Out.WriteLine(string.Join(" ", "sign", name, x.ToString("0.###"), y.ToString("0.###"), big.ToString("0.###"), own.r.ToString("0.###"), own.g.ToString("0.###"), own.b.ToString("0.###"), own.a.ToString("0.###")));
    }
}
