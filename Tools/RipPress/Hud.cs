// What is drawn over the picture, written down piece by piece for press.py, which draws it.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace UnityEngine
{
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum EventType { Repaint, Layout, MouseDown, MouseDrag, MouseUp }
    public sealed class Event { public static Event current = new Event(); public EventType type; public Vector2 mousePosition; public int button; public void Use() { } public EventType GetTypeForControl(int id) => type; }
    public enum TextClipping { Overflow, Clip } public enum FontStyle { Normal, Bold, Italic }
    public sealed class Font : Object
    {
        readonly Dictionary<char, float> wide = new Dictionary<char, float>();
        public float Wide(string text) => text.Sum(k => wide.TryGetValue(k, out float w) ? w : 0.55f);
        public static Font Read(string path)
        {
            var f = new Font { name = Path.GetFileName(path) };
            string file = Path.Combine(Resources.Models, f.name + ".widths");
            if (File.Exists(file)) { var all = File.ReadAllText(file).Split(' '); for (int i = 0; i < all.Length; i++) f.wide[(char)i] = float.Parse(all[i], CultureInfo.InvariantCulture); }
            return f;
        }
        static Font plain; public static Font Plain => plain = plain ?? Read("Plain");
    }
    public sealed class GUIContent { public static readonly GUIContent none = new GUIContent(""); public string text; public GUIContent(string t) => text = t; }
    public sealed class RectOffset { public int left, right, top, bottom; public RectOffset(int l, int r, int t, int b) { left = l; right = r; top = t; bottom = b; } }
    public sealed class GUIStyleState { public Color textColor; public Texture2D background; }
    public sealed class GUIStyle
    {
        public static readonly GUIStyle none = new GUIStyle();
        public int fontSize; public TextAnchor alignment; public bool richText, wordWrap; public TextClipping clipping; public FontStyle fontStyle; public Font font; public GUIStyleState normal = new GUIStyleState(), hover = new GUIStyleState(), focused = new GUIStyleState(), active = new GUIStyleState(); public RectOffset padding, margin, border;
        public GUIStyle() { } public GUIStyle(GUIStyle s) { }
        public Vector2 CalcSize(GUIContent c) => new Vector2((font ?? Font.Plain).Wide(Regex.Replace(c.text, "<.*?>", "")) * fontSize, fontSize * 1.2f);
        public float CalcHeight(GUIContent c, float width) => Mathf.Ceil(CalcSize(c).x / width) * fontSize * 1.2f;
        /// <summary>Its corners stay as large as they are, what is between them is stretched.</summary>
        public void Draw(Rect r, bool a, bool b, bool c, bool d)
        {
            var t = normal.background; if (t == null) return;
            float[] x = { 0f, border.left, t.width - border.right, t.width }, y = { 0f, border.top, t.height - border.bottom, t.height }, u = { r.x, r.x + border.left, r.xMax - border.right, r.xMax }, v = { r.y, r.y + border.top, r.yMax - border.bottom, r.yMax };
            for (int i = 0; i < 3; i++) for (int k = 0; k < 3; k++) if (u[i + 1] > u[i] && v[k + 1] > v[k])
                GUI.DrawTextureWithTexCoords(new Rect(u[i], v[k], u[i + 1] - u[i], v[k + 1] - v[k]), t, new Rect(x[i] / t.width, 1f - y[k + 1] / t.height, (x[i + 1] - x[i]) / t.width, (y[k + 1] - y[k]) / t.height));
        }
    }
    public sealed class GUISkin { public GUIStyle label = new GUIStyle(), textField = new GUIStyle(); }
    public static class GUIUtility
    {
        public static int hotControl, keyboardControl; public static int GetControlID(FocusType f, Rect r) => 0; public static int GetControlID(FocusType f) => 0; public static int GetControlID(int a, FocusType f, Rect r) => 0;
        /// <summary>Whatever the matrix was before still counts.</summary>
        public static void RotateAroundPivot(float angle, Vector2 at)
        {
            var p = GUI.matrix.MultiplyPoint3x4(new Vector3(at.x, at.y, 0f));
            GUI.matrix = Matrix4x4.TRS(p, Quaternion.Euler(0f, 0f, angle), Vector3.one) * Matrix4x4.TRS(-p, Quaternion.identity, Vector3.one) * GUI.matrix;
        }
    }
    public enum FocusType { Passive, Keyboard }
    public static class GUI
    {
        public static readonly List<object> Done = new List<object>();
        public static Matrix4x4 matrix = Matrix4x4.identity; public static Color color = Color.white; public static GUISkin skin = new GUISkin();
        static float[] Way => new[] { matrix.m00, matrix.m01, matrix.m03, matrix.m10, matrix.m11, matrix.m13 };
        static float[] Hue => new[] { Mathf.Clamp01(color.r), Mathf.Clamp01(color.g), Mathf.Clamp01(color.b), Mathf.Clamp01(color.a) };
        static float[] Box(Rect r) => new[] { r.x, r.y, r.width, r.height };
        public static void DrawTexture(Rect r, Texture t) => DrawTextureWithTexCoords(r, t, new Rect(0f, 0f, 1f, 1f));
        public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect uv) { if (color.a > 0f && t != null) Done.Add(new { image = Written.Name(t), way = Way, box = Box(r), color = Hue, uv = Box(uv) }); }
        public static void Label(Rect r, string text, GUIStyle s) { if (color.a > 0f && !string.IsNullOrEmpty(text)) Done.Add(new { words = text, font = s.font == null ? "Plain" : s.font.name, slant = s.fontStyle == FontStyle.Italic, bold = s.fontStyle == FontStyle.Bold, wrap = s.wordWrap, size = s.fontSize, align = (int)s.alignment, way = Way, box = Box(r), color = Hue }); }
        public static bool Button(Rect r, GUIContent c, GUIStyle s) => false; public static void FocusControl(string s) { } public static string GetNameOfFocusedControl() => ""; public static void SetNextControlName(string s) { } public static string TextField(Rect r, string v, int n, GUIStyle s) => v;
    }
}
