using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Small immediate-mode UI kit on top of IMGUI: rounded panels, outlined text, buttons, bars.
/// Call UI.Begin() at the top of OnGUI; everything is then laid out on a virtual 1080-pixel-tall
/// screen (UI.W x UI.H) and scaled to the real resolution.
/// </summary>
public static class UI
{
    public static readonly Color Dark = new Color(0.07f, 0.08f, 0.11f, 0.92f);
    public static readonly Color Mid = new Color(0.16f, 0.18f, 0.24f, 0.95f);
    public static readonly Color Accent = new Color(1f, 0.78f, 0.25f);
    public static readonly Color Muted = new Color(0.72f, 0.75f, 0.82f);

    public static float Scale => Screen.height / 1080f;
    public static float W => Screen.width / Scale;
    public const float H = 1080f;

    static Texture2D roundBig, roundSmall, circle, vignette;
    static GUIStyle panelBig, panelSmall, fieldStyle;
    static readonly Dictionary<int, GUIStyle> textStyles = new Dictionary<int, GUIStyle>();

    public static void Begin()
    {
        Init();
        GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
    }

    static void Init()
    {
        if (roundBig != null) return;
        roundBig = Rounded(64, 18);
        roundSmall = Rounded(24, 8);
        circle = Rounded(64, 32);
        vignette = Vignette(128);
        panelBig = new GUIStyle { border = new RectOffset(20, 20, 20, 20) };
        panelBig.normal.background = roundBig;
        panelSmall = new GUIStyle { border = new RectOffset(10, 10, 10, 10) };
        panelSmall.normal.background = roundSmall;
    }

    static Texture2D Rounded(int size, int radius)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(radius - d + 0.5f)));
            }
        t.Apply();
        return t;
    }

    static Texture2D Vignette(int size)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x / (size - 1f) - 0.5f, y / (size - 1f) - 0.5f).magnitude * 2f; // 0 centre, ~1.4 corners
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.35f, d))));
            }
        t.Apply();
        return t;
    }

    // ---------------------------------------------------------------- drawing

    public static void Panel(Rect r, Color c)
    {
        if (Event.current.type != EventType.Repaint) return;
        var old = GUI.color; GUI.color = c;
        (r.height < 44f || r.width < 44f ? panelSmall : panelBig).Draw(r, false, false, false, false);
        GUI.color = old;
    }

    public static void Fill(Rect r, Color c) => Tex(r, Texture2D.whiteTexture, c);
    public static void Circle(Rect r, Color c) => Tex(r, circle, c);
    public static void Circle(Vector2 centre, float radius, Color c) => Circle(new Rect(centre.x - radius, centre.y - radius, radius * 2, radius * 2), c);
    public static void Vignette(Rect r, Color c) => Tex(r, vignette, c);

    static void Tex(Rect r, Texture t, Color c)
    {
        var old = GUI.color; GUI.color = c;
        GUI.DrawTexture(r, t);
        GUI.color = old;
    }

    public static void Text(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true, int outline = 2)
    {
        var st = Style(size, align, bold);
        var old = GUI.color;
        if (outline > 0)
        {
            GUI.color = new Color(0, 0, 0, color.a * 0.75f);
            string plain = StripTags(text);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0)
                        GUI.Label(new Rect(r.x + dx * outline, r.y + dy * outline, r.width, r.height), plain, st);
        }
        GUI.color = color;
        GUI.Label(r, text, st);
        GUI.color = old;
    }

    public static void Text(Rect r, string text, int size) => Text(r, text, size, Color.white);

    static GUIStyle Style(int size, TextAnchor align, bool bold)
    {
        int key = size * 64 + (int)align * 2 + (bold ? 1 : 0);
        if (!textStyles.TryGetValue(key, out var st))
        {
            st = new GUIStyle(GUI.skin.label)
            {
                fontSize = size, alignment = align, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                richText = true, wordWrap = true, clipping = TextClipping.Overflow,
            };
            st.normal.textColor = Color.white;
            textStyles[key] = st;
        }
        return st;
    }

    public static bool Button(Rect r, string label, Color accent, bool selected = false, int size = 28)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        var bg = selected ? accent : hover ? Color.Lerp(Mid, accent, 0.45f) : Mid;
        if (hover || selected) Panel(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(accent.r, accent.g, accent.b, 0.35f));
        Panel(r, bg);
        Text(r, label, size, selected ? Color.black : Color.white, TextAnchor.MiddleCenter, true, selected ? 0 : 1);
        bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
        if (clicked) Sfx.Play(Sound.Click);
        return clicked;
    }

    public static string TextField(Rect r, string value, int maxLength = 100)
    {
        if (fieldStyle == null)
        {
            fieldStyle = new GUIStyle(GUI.skin.textField) { fontSize = 28, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(18, 18, 0, 0) };
            foreach (var s in new[] { fieldStyle.normal, fieldStyle.hover, fieldStyle.focused, fieldStyle.active })
            {
                s.background = null;
                s.textColor = Color.white;
            }
        }
        Panel(r, new Color(0.03f, 0.04f, 0.06f, 0.95f));
        return GUI.TextField(r, value, maxLength, fieldStyle);
    }

    /// <summary>Rounded progress bar; `t` in 0..1.</summary>
    public static void Bar(Rect r, float t, Color fill)
    {
        Panel(r, new Color(0, 0, 0, 0.6f));
        t = Mathf.Clamp01(t);
        if (t <= 0f) return;
        var inner = new Rect(r.x + 3, r.y + 3, Mathf.Max(r.height - 6, (r.width - 6) * t), r.height - 6);
        Panel(inner, fill);
        Panel(new Rect(inner.x, inner.y, inner.width, inner.height * 0.45f), new Color(1, 1, 1, 0.18f)); // gloss
    }

    public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    public static string Colored(string text, Color c) => $"<color=#{Hex(c)}>{text}</color>";
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
    public static float Pulse(float speed = 4f) => 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed);

    static string StripTags(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<.*?>", "");
}
