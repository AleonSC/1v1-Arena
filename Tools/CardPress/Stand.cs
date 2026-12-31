// What the window's code needs of Unity and of the rest of the game. Shapes are written down as SVG, lettering as HTML over it.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace UnityEngine
{
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color clear => new Color(0f, 0f, 0f, 0f);
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
    }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum TextureFormat { RGBA32 }
    public enum TextureWrapMode { Clamp }
    public enum FilterMode { Point }
    public enum HideFlags { HideAndDontSave }
    public class Texture2D
    {
        public readonly int width, height;
        /// <summary>For a picture out of Resources: press.py knows what's in it.</summary>
        public readonly string name;
        public Texture2D(string name) { this.name = name; }
        readonly Color[] dots;
        public TextureWrapMode wrapMode; public FilterMode filterMode; public HideFlags hideFlags;
        public Texture2D(int w, int h, TextureFormat f, bool mips) { width = w; height = h; dots = new Color[w * h]; }
        public void SetPixel(int x, int y, Color c) => dots[y * width + x] = c;
        public Color At(int x, int y) => dots[y * width + x];
        public void Apply() { }
    }
    public static class Resources { public static T Load<T>(string name) where T : class => new Texture2D(name) as T; }
    public enum EventType { Repaint }
    public class Event { public static readonly Event current = new Event(); public EventType type => EventType.Repaint; }
    public static class Time { public static float deltaTime => 0f; public static float unscaledTime => 0f; }
    public static class GUI
    {
        public static Color color = Color.white;
        public static void BeginClip(Rect r) => UI.Shapes.Append($"<svg x=\"{UI.N(r.x)}\" y=\"{UI.N(r.y)}\" width=\"{UI.N(r.width)}\" height=\"{UI.N(r.height)}\">");
        public static void EndClip() => UI.Shapes.Append("</svg>");
        public static void DrawTextureWithTexCoords(Rect r, Texture2D t, Rect part)
        {
            if (t.name != null) UI.Pictures.Add((r, t.name, part)); else UI.Dots(r, t, color, Mathf.RoundToInt(part.x * t.width), Mathf.RoundToInt(part.width * t.width));
        }
    }
}

public static class UI
{
    public static readonly StringBuilder Shapes = new StringBuilder();
    public sealed class Text { public string Said, Html; public float X, Y, W, H, Line; public int Size; public Color Color; public TextAnchor Align; public bool Block, Ghost; }
    public static readonly List<(Rect Box, string Name, Rect Part)> Pictures = new List<(Rect, string, Rect)>();
    public static readonly List<Text> Texts = new List<Text>();
    /// <summary>How wide each letter is, for a size of 1: press.py reads them from the font.</summary>
    public static readonly Dictionary<char, float> Wide = new Dictionary<char, float>();

    public const float H = 1080f, High = 1500f / 1400f;
    public static readonly Color Accent = new Color(1f, 0.78f, 0.25f);

    public static string N(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
    public static string Hex(Color c) { string B(float v) => Mathf.RoundToInt(Mathf.Clamp01(v) * 255f).ToString("X2"); return B(c.r) + B(c.g) + B(c.b); }
    public static string Colored(string text, Color c) => $"<color=#{Hex(c)}>{text}</color>";
    public static string StripTags(string text) => Regex.Replace(text, "<[^>]+>", "");
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
    static string Ink(Color c) => $"fill=\"#{Hex(c)}\"" + (c.a < 1f ? $" fill-opacity=\"{N(c.a)}\"" : "");

    public static Vector2 Fit(float wide) => new Vector2(1920f, H);
    public static bool Hit(Rect r, out bool hot) { hot = false; return false; }
    /// <summary>Those are the tabs: press.py makes them work.</summary>
    public static readonly List<Rect> Clicks = new List<Rect>();
    public static bool Click(Rect r, out bool hot) { Clicks.Add(r); return hot = false; }

    public static void Fill(Rect r, Color c) => Shapes.Append($"<path {Ink(c)} d=\"M{N(r.x)} {N(r.y)}h{N(r.width)}v{N(r.height)}h{N(-r.width)}z\"/>");
    public static void Image(Rect r, Texture2D t, float alpha = 1f) => Dots(r, t, new Color(1f, 1f, 1f, alpha), 0, t.width);
    public static void Image(Rect r, Texture2D t, Color c) => Dots(r, t, c, 0, t.width);

    /// <summary>A small picture, as squares: a path for every colour in it.</summary>
    public static void Dots(Rect r, Texture2D t, Color tint, int from, int count)
    {
        float w = r.width / count, h = r.height / t.height;
        var paths = new Dictionary<string, StringBuilder>();
        for (int y = 0; y < t.height; y++)
            for (int x = 0; x < count;)
            {
                var c = t.At(from + x, t.height - 1 - y);
                int end = x + 1;
                while (end < count && t.At(from + end, t.height - 1 - y).Equals(c)) end++;
                if (c.a > 0f)
                {
                    string ink = Ink(new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a * tint.a));
                    if (!paths.TryGetValue(ink, out var d)) paths[ink] = d = new StringBuilder();
                    d.Append($"M{N(r.x + x * w)} {N(r.y + y * h)}h{N((end - x) * w)}v{N(h)}h{N((x - end) * w)}z");
                }
                x = end;
            }
        foreach (var pair in paths) Shapes.Append($"<path {pair.Key} d=\"{pair.Value}\"/>");
    }

    public static float MeasurePixels(string text, int size)
    {
        float sum = 0f;
        foreach (char c in StripTags(text)) sum += Wide.TryGetValue(c, out float w) ? w * size : throw new Exception("No such letter: " + c);
        return Mathf.Ceil(sum);
    }

    /// <summary>In lines that fit the width.</summary>
    static List<string> Wrap(string text, float width, int size)
    {
        var lines = new List<string>();
        foreach (string whole in text.Split('\n'))
        {
            string line = "";
            foreach (string word in Regex.Split(whole, @" (?![^<]*>)"))
            {
                string more = line == "" ? word : line + " " + word;
                if (line != "" && MeasurePixels(more, size) > width) { lines.Add(line); line = word; }
                else line = more;
            }
            lines.Add(line);
        }
        return lines;
    }

    static float LineOf(int size) => Mathf.Ceil(size * High);
    const float Edge = 3f; // Unity's labels have some room over and under them
    public static float PixelHeight(string text, float width, int size) => Wrap(text, width, size).Count * LineOf(size) + Edge * 2f;

    static string Html(string text) => Regex.Replace(WebUtility.HtmlEncode(text), "&lt;color=(#[0-9A-F]+)&gt;", "<b style=\"color:$1\">").Replace("&lt;/color&gt;", "</b>");
    static void Add(Rect r, string text, string html, int size, Color c, TextAnchor align, bool block, float line)
    {
        if (text != "") Texts.Add(new Text { Said = text, Html = html, X = r.x, Y = r.y, W = r.width, H = r.height, Size = size, Color = c, Align = align, Block = block, Line = line });
    }
    public static void Pixels(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter) => Add(r, text, Html(text), size, c, align, false, LineOf(size));
    public static void PixelText(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.UpperLeft) => Add(new Rect(r.x, r.y + Edge, r.width, r.height), text, string.Join(" <br>", Wrap(text, r.width, size).ConvertAll(Html)), size, c, align, false, LineOf(size));
    public static void Blocks(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter) { r.y += size * 0.06f; Add(r, text, Html(text), size, c, align, true, size); }
}

public static class Make
{
    public static readonly int[] Seats = { 0, 1 };
    public static string PlayerName(int p) => p == 0 ? "You" : "Bot";
    public static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
}
public enum Sound { Beep, Pickup, Click, Growl, Snap }
public static class Sfx { public static void Play(Sound s, float volume = 1f, float pitch = 1f) { } }
public static class Bot { public static bool Active = true; }
public static class NetSession { public static bool Watching => false; public static void Press(int button) { } }
public static class Controls
{
    public const int Up = 1, Down = 2, Action = 3;
    public static int Pads => 1;
    public static bool OnPad;
    public static string Say(string keys) => keys;
    public static bool AnyWentDown() => false;
    public static int TabPressed() => 0;
    public static bool UpPressed(int p) => false;
    public static bool ActionPressed(int p) => false;
    public static bool Pressed(int p, int button) => false;
}

/// <summary>What there is to say about a game. Its own file has the rest, of which press.py takes over what the window asks for.</summary>
public abstract class Scenario
{
    public abstract string Title { get; }
    public abstract Briefing Briefing { get; }
    public virtual int WinsNeeded => 1;
    public virtual float TimeLimit => 60f;
    public virtual bool Endless => false;
    public virtual bool OwnCountdown => false;
    public virtual void DrawCountdown(float left) { }
    public virtual float Intro => 0f;
    public virtual void DrawIntro(string round) { }
    public virtual float IntroSkipsTo => 0f;
    public bool Hard { get; set; }
    public bool CountingDown { get; set; }
}

public partial class GameManager
{
    enum Phase { Briefing, Countdown }
    Phase phase; float phaseTimer; int round = 1;
    Scenario hudScenario, current;
    readonly Bouts bouts = new Bouts();
    readonly int[] Scores = { 0, 0 };
    public int RoundsToWin => 25;
    bool Wild, Paused = false, IsClient = false;
    public static int LocalPlayer => 0;
    static Den.Sim.Keymap KeysFor(Type game) => new Den.Sim.Keymap();
    static int Popping(float t, int size) => size;
    static string Dots() => "...";
    bool MaySwap(int p) => false;
    void SwapGame(int p) { }
    // GameManager.Intro.cs: nothing here gets past the window.
    const float IntroDeaf = 0.5f;
    void OpenRound() { }
    void DrawSkip(float w, float h) { }
    /// <summary>press.py puts the moving picture there.</summary>
    public static Rect Picture;
    static void Cover(Rect r, Type game, float t) => Picture = r;

    /// <summary>The window as it is against the bot, before the first round. hard: both want hard mode.</summary>
    public void Press(Scenario game, bool wild, bool hard)
    {
        hudScenario = current = game; Wild = wild;
        ready[0] = ready[1] = false;
        dares[0] = hard; dares[1] = true;
        FollowTabs();
        DrawBriefing();
    }
}
