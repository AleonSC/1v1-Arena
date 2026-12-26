// Stands in for the bit of Unity that UI.cs, GameArt.cs and MenuArt need, so that tv.py can draw the menu's pictures without it.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using SkiaSharp;

namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float magnitude => MathF.Sqrt(x * x + y * y);
        public float sqrMagnitude => x * x + y * y;
        public Vector2 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static Vector2 zero => default;
        public static Vector2 one => new(1, 1);
        public static Vector2 up => new(0, 1);
        public static Vector2 down => new(0, -1);
        public static Vector2 left => new(-1, 0);
        public static Vector2 right => new(1, 0);
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector2 LerpUnclamped(Vector2 a, Vector2 b, float t) => a + (b - a) * t;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.x - b.x, a.y - b.y);
        public static Vector2 operator -(Vector2 a) => new(-a.x, -a.y);
        public static Vector2 operator *(Vector2 a, float k) => new(a.x * k, a.y * k);
        public static Vector2 operator *(float k, Vector2 a) => a * k;
        public static Vector2 operator /(Vector2 a, float k) => new(a.x / k, a.y / k);
        public static bool operator ==(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public override bool Equals(object o) => o is Vector2 v && v == this;
        public override int GetHashCode() => 0;
        public static implicit operator Vector2(Vector3 v) => new(v.x, v.y);
        public static implicit operator Vector3(Vector2 v) => new(v.x, v.y, 0);
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z = 0) { this.x = x; this.y = y; this.z = z; }
        public float sqrMagnitude => Dot(this, this);
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public void Normalize() => this = normalized;
        public static Vector3 zero => default;
        public static Vector3 one => new(1, 1, 1);
        public static Vector3 up => new(0, 1, 0);
        public static Vector3 down => new(0, -1, 0);
        public static Vector3 right => new(1, 0, 0);
        public static Vector3 left => new(-1, 0, 0);
        public static Vector3 forward => new(0, 0, 1);
        public static Vector3 back => new(0, 0, -1);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float k) => new(a.x * k, a.y * k, a.z * k);
        public static Vector3 operator *(float k, Vector3 a) => a * k;
        public static Vector3 operator /(Vector3 a, float k) => a * (1f / k);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public override bool Equals(object o) => o is Vector3 v && v == this;
        public override int GetHashCode() => 0;
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new(1, 1, 1);
        public static Color black => new(0, 0, 0);
        public static Color gray => new(.5f, .5f, .5f);
        public static Color clear => default;
        public static Color Lerp(Color a, Color b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Color operator +(Color a, Color b) => new(a.r + b.r, a.g + b.g, a.b + b.b, a.a + b.a);
        public static Color operator -(Color a, Color b) => new(a.r - b.r, a.g - b.g, a.b - b.b, a.a - b.a);
        public static Color operator *(Color a, Color b) => new(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
        public static Color operator *(Color a, float k) => new(a.r * k, a.g * k, a.b * k, a.a * k);
        public static Color operator *(float k, Color a) => a * k;
        public static Color operator /(Color a, float k) => a * (1 / k);
        public static bool operator ==(Color a, Color b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
        public static bool operator !=(Color a, Color b) => !(a == b);
        public override bool Equals(object o) => o is Color c && c == this;
        public override int GetHashCode() => 0;
        internal SKColor Sk => new(B(r), B(g), B(b), B(a));
        static byte B(float v) => (byte)MathF.Round(Mathf.Clamp01(v) * 255);
    }

    public static class ColorUtility { public static string ToHtmlStringRGB(Color c) { var s = c.Sk; return $"{s.Red:X2}{s.Green:X2}{s.Blue:X2}"; } }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static implicit operator Color32(Color c) { var s = c.Sk; return new(s.Red, s.Green, s.Blue, s.Alpha); }
        public static implicit operator Color(Color32 c) => new(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
        public static Rect MinMaxRect(float a, float b, float c, float d) => new(a, b, c - a, d - b);
        public float xMin { get => x; set { width += x - value; x = value; } }
        public float yMin { get => y; set { height += y - value; y = value; } }
        public float xMax { get => x + width; set => width = value - x; }
        public float yMax { get => y + height; set => height = value - y; }
        public Vector2 center => new(x + width / 2, y + height / 2);
        public Vector2 size => new(width, height);
        public Vector2 position => new(x, y);
        public bool Contains(Vector2 p) => p.x >= x && p.x < xMax && p.y >= y && p.y < yMax;
        public static bool operator ==(Rect a, Rect b) => a.x == b.x && a.y == b.y && a.width == b.width && a.height == b.height;
        public static bool operator !=(Rect a, Rect b) => !(a == b);
        public override bool Equals(object o) => o is Rect r && r == this;
        public override int GetHashCode() => 0;
        internal SKRect Sk => new(x, y, xMax, yMax);
    }

    public static class Mathf
    {
        public const float PI = MathF.PI, Deg2Rad = PI / 180, Rad2Deg = 180 / PI, Infinity = float.PositiveInfinity;
        public static float Sin(float v) => MathF.Sin(v);
        public static float Cos(float v) => MathF.Cos(v);
        public static float Tan(float v) => MathF.Tan(v);
        public static float Atan2(float a, float b) => MathF.Atan2(a, b);
        public static float Sqrt(float v) => MathF.Sqrt(v);
        public static float Pow(float a, float b) => MathF.Pow(a, b);
        public static float Exp(float v) => MathF.Exp(v);
        public static float Abs(float v) => MathF.Abs(v);
        public static int Abs(int v) => Math.Abs(v);
        public static float Sign(float v) => v >= 0 ? 1 : -1;
        public static float Floor(float v) => MathF.Floor(v);
        public static float Ceil(float v) => MathF.Ceiling(v);
        public static float Round(float v) => MathF.Round(v);
        public static int FloorToInt(float v) => (int)MathF.Floor(v);
        public static int CeilToInt(float v) => (int)MathF.Ceiling(v);
        public static int RoundToInt(float v) => (int)MathF.Round(v);
        public static float Min(params float[] v) => v.Min();
        public static float Max(params float[] v) => v.Max();
        public static int Min(int a, int b) => Math.Min(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static float InverseLerp(float a, float b, float v) => a == b ? 0 : Clamp01((v - a) / (b - a));
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3 - 2 * t); return a + (b - a) * t; }
        public static float Repeat(float t, float l) => Clamp(t - MathF.Floor(t / l) * l, 0, l);
        public static float PingPong(float t, float l) { t = Repeat(t, l * 2); return l - Abs(t - l); }
        public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + Sign(b - a) * d;
        public static float PerlinNoise(float x, float y) => 0.5f + 0.25f * (Sin(x * 2.1f + y) + Sin(y * 2.7f - x * 1.3f)); // near enough
    }

    /// <summary>Only what turns a flat picture.</summary>
    public struct Quaternion { internal float z; public static Quaternion identity => default; public static Quaternion Euler(float x, float y, float z) => new() { z = z }; }
    /// <summary>Only what moves, turns and scales a flat picture.</summary>
    public struct Matrix4x4
    {
        internal SKMatrix Sk;
        public static Matrix4x4 identity => Scale(Vector3.one);
        public static Matrix4x4 Scale(Vector3 s) => TRS(Vector3.zero, Quaternion.identity, s);
        public static Matrix4x4 Translate(Vector3 at) => TRS(at, Quaternion.identity, Vector3.one);
        public static Matrix4x4 TRS(Vector3 at, Quaternion turn, Vector3 s) => new() { Sk = SKMatrix.CreateScale(s.x, s.y).PostConcat(SKMatrix.CreateRotationDegrees(turn.z)).PostConcat(SKMatrix.CreateTranslation(at.x, at.y)) };
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => new() { Sk = b.Sk.PostConcat(a.Sk) };
    }

    [Flags] public enum HideFlags { None, HideAndDontSave = 61, DontUnloadUnusedAsset = 32 }
    public class Object { public string name; public HideFlags hideFlags; public static void Destroy(Object o) { } }
    public enum TextureFormat { RGBA32, RGB24 }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureWrapMode { Repeat, Clamp }
    public class Texture : Object
    {
        public int width, height;
        public FilterMode filterMode = FilterMode.Bilinear;
        public TextureWrapMode wrapMode;
        public float mipMapBias;
        internal SKImage image;
    }
    public class Texture2D : Texture
    {
        Color32[] pixels;
        static Texture2D plain;
        public static Texture2D whiteTexture { get { if (plain == null) { plain = new Texture2D(4, 4); plain.SetPixels32(Enumerable.Repeat((Color32)Color.white, 16).ToArray()); plain.Apply(); } return plain; } }
        public Texture2D(int w, int h, TextureFormat f = 0, bool mips = false) { width = w; height = h; pixels = new Color32[w * h]; }
        internal Texture2D(string file) { image = SKImage.FromEncodedData(file); width = image.Width; height = image.Height; }
        public void SetPixel(int x, int y, Color c) => pixels[y * width + x] = c;
        public void SetPixels(Color[] all) => pixels = all.Select(c => (Color32)c).ToArray();
        public void SetPixels32(Color32[] all) => pixels = all;
        public void Apply(bool mips = true, bool done = false)
        {
            var flat = new byte[width * height * 4];
            for (int y = 0; y < height; y++) // Unity's start at the bottom
                for (int x = 0; x < width; x++)
                {
                    var c = pixels[(height - 1 - y) * width + x];
                    int i = (y * width + x) * 4;
                    flat[i] = c.r; flat[i + 1] = c.g; flat[i + 2] = c.b; flat[i + 3] = c.a;
                }
            image = SKImage.FromPixelCopy(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul), flat);
        }
    }
    public class Font : Object { internal SKTypeface face; }

    public static class Resources
    {
        public static string Folder;
        public static T Load<T>(string name) where T : Object
        {
            bool font = typeof(T) == typeof(Font);
            string file = Path.Combine(Folder, name + (font ? ".ttf" : ".png"));
            if (!File.Exists(file)) return null;
            Object o = font ? new Font { face = SKTypeface.FromFile(file) } : new Texture2D(file) { filterMode = FilterMode.Trilinear };
            o.name = Path.GetFileName(name);
            return (T)o;
        }
    }

    public static class Time { public static float unscaledTime = 100, unscaledDeltaTime = 1 / 60f, time = 100, deltaTime = 1 / 60f; public static int frameCount = 1; }
    public static class Screen { public static int width = 1920, height = 1080; }
    public enum RuntimePlatform { WebGLPlayer, LinuxPlayer }
    public static class Application { public static RuntimePlatform platform = RuntimePlatform.WebGLPlayer; }
    public static class SystemInfo { public static int processorCount => Environment.ProcessorCount; }
    public static class Debug { public static void Log(object o) => Console.WriteLine(o); public static void LogException(Exception e) => throw e; }

    public enum EventType { Repaint, Layout, MouseDown, MouseUp, MouseDrag, KeyDown, Used }
    public class Event
    {
        public static Event current = new();
        public EventType type;
        public Vector2 mousePosition;
        public int button;
        public EventType GetTypeForControl(int id) => type;
        public void Use() => type = EventType.Used;
    }
    public enum FocusType { Passive }
    public static class GUIUtility { public static int keyboardControl, hotControl; public static int GetControlID(FocusType f) => 0; }

    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum FontStyle { Normal, Bold, Italic }
    public enum TextClipping { Overflow, Clip }
    public class RectOffset { public int left, right, top, bottom; public RectOffset(int l, int r, int t, int b) { left = l; right = r; top = t; bottom = b; } }
    public class GUIContent { public string text; public static GUIContent none = new(""); public GUIContent(string t) { text = t; } }
    public class GUIStyleState { public Texture2D background; public Color textColor = Color.white; }
    public class GUISkin { public GUIStyle label = new(), textField = new(); }
    public class GUIStyle
    {
        public static GUIStyle none = new();
        public GUIStyleState normal = new(), hover = new(), focused = new(), active = new();
        public RectOffset border = new(0, 0, 0, 0), padding = new(0, 0, 0, 0);
        public Font font;
        public int fontSize = 13;
        public TextAnchor alignment;
        public FontStyle fontStyle;
        public TextClipping clipping;
        public bool richText, wordWrap;
        static readonly SKTypeface plain = SKTypeface.Default;
        public GUIStyle() { }
        public GUIStyle(GUIStyle like) { alignment = like.alignment; }

        internal SKFont Sk => new(font?.face ?? plain, fontSize) { Edging = SKFontEdging.Antialias, Embolden = fontStyle == FontStyle.Bold && font == null, Subpixel = true, SkewX = fontStyle == FontStyle.Italic ? -0.2f : 0f };
        static readonly Regex tag = new("<color=#([0-9A-Fa-f]{6,8})>|</color>");
        public Vector2 CalcSize(GUIContent c) { using var f = Sk; return new(f.MeasureText(tag.Replace(c.text, "")), f.Metrics.Descent - f.Metrics.Ascent); }
        public float CalcHeight(GUIContent c, float width) => CalcSize(c).y;

        public void Draw(Rect r, bool a, bool b, bool c, bool d)
        {
            var t = normal.background;
            if (t == null) return;
            float w = t.width, h = t.height;
            float[] xs = { r.x, r.x + border.left, r.xMax - border.right, r.xMax }, ys = { r.y, r.y + border.top, r.yMax - border.bottom, r.yMax };
            float[] us = { 0, border.left, w - border.right, w }, vs = { 0, border.top, h - border.bottom, h };
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) GUI.Put(t, new SKRect(us[i], vs[j], us[i + 1], vs[j + 1]), new SKRect(xs[i], ys[j], xs[i + 1], ys[j + 1]));
        }

        internal void Write(Rect r, string text)
        {
            using var f = Sk;
            float wide = CalcSize(new GUIContent(text)).x, high = f.Metrics.Descent - f.Metrics.Ascent;
            float x = r.x + (int)alignment % 3 / 2f * (r.width - wide), y = r.y + (int)alignment / 3 / 2f * (r.height - high) - f.Metrics.Ascent;
            var color = GUI.color;
            int from = 0;
            void Bit(string s) { using var p = new SKPaint { Color = color.Sk, IsAntialias = true }; GUI.Canvas.DrawText(s, x, y, f, p); x += f.MeasureText(s); }
            foreach (Match m in richText ? tag.Matches(text) : Enumerable.Empty<Match>())
            {
                Bit(text[from..m.Index]);
                from = m.Index + m.Length;
                color = GUI.color;
                if (m.Groups[1].Success) { var c = SKColor.Parse(m.Groups[1].Value[..6]); color = new Color(c.Red / 255f, c.Green / 255f, c.Blue / 255f, GUI.color.a); }
            }
            Bit(text[from..]);
        }
    }

    public static class GUI
    {
        public static SKCanvas Canvas;
        public static Color color = Color.white;
        public static GUISkin skin = new();
        static Matrix4x4 at = Matrix4x4.identity;
        public static Matrix4x4 matrix { get => at; set { at = value; Canvas.SetMatrix(at.Sk); } }
        public static void BeginGroup(Rect r) => throw new NotSupportedException(); // no picture on the menu has one
        public static void EndGroup() => throw new NotSupportedException();

        internal static void Put(Texture t, SKRect from, SKRect to)
        {
            using var tint = SKColorFilter.CreateBlendMode(new Color(color.r, color.g, color.b).Sk, SKBlendMode.Modulate);
            using var p = new SKPaint { ColorFilter = tint, Color = new SKColor(255, 255, 255, color.Sk.Alpha) };
            Canvas.DrawImage(t.image, from, to, t.filterMode == FilterMode.Point ? new SKSamplingOptions(SKFilterMode.Nearest) : new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear), p);
        }
        public static void DrawTexture(Rect r, Texture t)
        {
            if (Event.current.type != EventType.Repaint || r.width <= 0 || r.height <= 0) return;
            if (t == Texture2D.whiteTexture) { using var p = new SKPaint { Color = color.Sk, IsAntialias = true }; Canvas.DrawRect(r.Sk, p); return; }
            Put(t, new SKRect(0, 0, t.width, t.height), r.Sk);
        }
        public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect uv)
        {
            if (Event.current.type != EventType.Repaint) return;
            Canvas.Save();
            Canvas.ClipRect(r.Sk);
            // The whole of it, as often as it repeats, so that only the wanted part lands in r.
            float w = r.width / uv.width, h = r.height / uv.height;
            Canvas.Translate(r.x - uv.x * w, r.yMax + uv.y * h);
            Canvas.Scale(w, h);
            float x0 = Mathf.Min(uv.x, uv.xMax), x1 = Mathf.Max(uv.x, uv.xMax), y0 = Mathf.Min(uv.y, uv.yMax), y1 = Mathf.Max(uv.y, uv.yMax);
            if (y1 - y0 > 8) // a pattern
            {
                using var tint = SKColorFilter.CreateBlendMode(color.Sk, SKBlendMode.Modulate);
                using var s = t.image.ToShader(SKShaderTileMode.Repeat, SKShaderTileMode.Repeat, new SKSamplingOptions(SKFilterMode.Linear), SKMatrix.CreateScale(1f / t.width, 1f / t.height));
                using var p = new SKPaint { Shader = s, ColorFilter = tint };
                Canvas.DrawRect(new SKRect(x0, -y1, x1, -y0), p);
            }
            else
                for (int x = Mathf.FloorToInt(x0); x < x1; x++) for (int y = Mathf.FloorToInt(y0); y < y1; y++) Put(t, new SKRect(0, 0, t.width, t.height), new SKRect(x, -y - 1, x + 1, -y));
            Canvas.Restore();
        }
        public static void Label(Rect r, string text, GUIStyle s) { if (Event.current.type == EventType.Repaint) s.Write(r, text); }
        public static bool Button(Rect r, GUIContent c, GUIStyle s) => false;
        public static void SetNextControlName(string n) { }
        public static void FocusControl(string n) { }
        public static string GetNameOfFocusedControl() => "";
        public static string TextField(Rect r, string v, int most, GUIStyle s) => v;
        public static void BeginClip(Rect r) { Canvas.Save(); Canvas.ClipRect(r.Sk); Canvas.Translate(r.x, r.y); }
        public static void EndClip() => Canvas.Restore();
    }
}

public enum Sound { Click }
public static class Sfx { public static void PlayLocal(Sound s, float volume = 1, float pitch = 1) { } }
