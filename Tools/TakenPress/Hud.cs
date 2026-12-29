// What TakenHud.cs draws, written down as well: rectangles, circles, triangles and lettering, in the order they're drawn in, on a screen
// of 1080 lines. press.py puts them over the picture.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace UnityEngine
{
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight }
    public enum EventType { Repaint }
    public sealed class Event { public static Event current = new Event(); public EventType type = EventType.Repaint; }
    public static class GUI { public static Matrix4x4 matrix = Matrix4x4.identity; public static Color color = Color.white; }
    public static class GUIUtility
    {
        // They want real pixels, and what's drawn here is in those of a screen of 1080 lines.
        public static void RotateAroundPivot(float angle, Vector2 round) => Round(round / UI.Scale, Quaternion.Euler(0f, 0f, angle), Vector3.one);
        public static void ScaleAroundPivot(Vector2 by, Vector2 round) => Round(round / UI.Scale, Quaternion.identity, new Vector3(by.x, by.y, 1f));
        static void Round(Vector2 at, Quaternion turn, Vector3 size) => GUI.matrix = Matrix4x4.TRS(at, turn, size) * Matrix4x4.TRS(-at, Quaternion.identity, Vector3.one) * GUI.matrix;
    }
}

public static class UI
{
    public static TextWriter Out = TextWriter.Null;
    /// <summary>How wide every letter is, for a size of 1. Written by press.py.</summary>
    public static readonly Dictionary<string, float[]> Widths = new Dictionary<string, float[]>();
    public static float Scale => Screen.height / 1080f;
    public static float W => Screen.width / Scale;
    public const float H = 1080f;
    public static readonly Color Muted = new Color(0.72f, 0.75f, 0.82f), Accent = new Color(1f, 0.78f, 0.25f), Danger = new Color(1f, 0.32f, 0.27f);
    static string S(params float[] v) => string.Join(" ", v.Select(x => x.ToString("0.###", CultureInfo.InvariantCulture)));
    static void Put(string kind, Rect r, Color c, string more = "")
    {
        if (c.a <= 0.002f) return;
        // Only turned and grown round some spot, never bent
        var m = GUI.matrix;
        var at = m.MultiplyPoint3x4(new Vector3(r.x + r.width / 2f, r.y + r.height / 2f, 0f));
        var x = m.MultiplyVector(Vector3.right);
        Out.WriteLine(kind + " " + S(at.x, at.y, r.width, r.height, x.magnitude, Mathf.Atan2(x.y, x.x) * Mathf.Rad2Deg, c.r, c.g, c.b, Mathf.Clamp01(c.a)) + more);
    }
    public static void Fill(Rect r, Color c) => Put("fill", r, c);
    public static void Circle(Rect r, Color c) => Put("circle", r, c);
    public static void Circle(Vector2 at, float radius, Color c) => Put("circle", new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static void Triangle(Rect r, Color c) => Put(r.height < 0f ? "triangledown" : "triangle", r.height < 0f ? new Rect(r.x, r.y + r.height, r.width, -r.height) : r, c);
    public static void Vignette(Rect r, Color c) => Put("vignette", r, c);
    public static void Image(Rect r, Texture t, Color c) => Put("shape", r, c, " " + t.name);
    static void Word(string font, Rect r, string text, int size, Color c, TextAnchor align, float line) { if (text.Length > 0) Put(font, r, c, " " + size + " " + (int)align + " " + S(line) + " " + text); }
    public static void Comic(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, float line = 0f) => Word("comic", r, text, size, c, align, line);
    public static void Caption(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter) => Word("caption", r, text, size, c, align, 0f);
    static float Measure(string font, string text, int size) { var w = Widths[font]; float sum = 0f; foreach (char ch in StripTags(text)) sum += ch < w.Length ? w[ch] : 0.6f; return sum * size; }
    public static float MeasureComic(string text, int size) => Measure("comic", text, size);
    public static float MeasureCaption(string text, int size) => Measure("caption", text, size);
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
    public static string Colored(string text, Color c) => $"<color=#{Mathf.RoundToInt(c.r * 255f):X2}{Mathf.RoundToInt(c.g * 255f):X2}{Mathf.RoundToInt(c.b * 255f):X2}>{text}</color>";
    public static string StripTags(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<.*?>", "");
    public static float Pulse(float speed) => 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed);
}
public static class Controls
{
    public static bool Pad;
    public static string Say(int player, string first, string second, string pad) => Pad ? pad : GameManager.Who >= 0 || player == 0 ? first : second;
}
