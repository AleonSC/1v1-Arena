// What the view and HUD of Tin Bull need of the rest of the game: see Stand.cs in ApexPress.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class Make
{
    public static readonly Color[] PlayerColors = { new Color(1.00f, 0.36f, 0.32f), new Color(0.28f, 0.62f, 1.00f) };
    public static string PlayerName(int player) => player == 0 ? "Red" : "Blue";
    public static Light Sun(Transform parent, Color c, float strength, Vector3 euler) { var go = new GameObject("Sun"); go.transform.SetParent(parent, false); go.transform.localRotation = Quaternion.Euler(euler); return go.AddComponent<Light>(); }
    public static Camera Cam(Transform parent, string name, Color back) { var go = new GameObject(name); go.transform.SetParent(parent, false); var c = go.AddComponent<Camera>(); c.backgroundColor = back; go.AddComponent<PostFx>(); return c; }
}
public static class Controls { public static readonly bool OnPad = System.Environment.GetEnvironmentVariable("PAD") != null; public static string Say(string keys, string pad) => OnPad ? pad : keys; public static bool MusicPressed() => false; }
public static class Sfx { public static bool MusicOff; public static float MusicVolume => 1f; }

/// <summary>What the HUD draws, for hud() in page.js of ApexPress.</summary>
public static class UI
{
    public static readonly List<object[]> Drawn = new List<object[]>();
    public static float W => Screen.width / (Screen.height / 1080f);
    static float[] M { get { var m = GUI.matrix; return new[] { m.m00, m.m10, m.m01, m.m11, m.m03, m.m13 }; } }
    static void Put(string what, Rect r, Color c, params object[] more) { if (c.a > 0.002f) Drawn.Add(new object[] { what, r.x, r.y, r.width, r.height, c.r, c.g, c.b, c.a }.Concat(more).ToArray()); }
    public static void Fill(Rect r, Color c) => Put("fill", r, c);
    public static void Circle(Vector2 at, float radius, Color c) => Put("circle", new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static void Image(Rect r, Texture t, Color c) => Put("image", r, c, Paper.Image(t), 0, M, "");
    public static void Label(Rect r, string text, int size, TextAnchor how, Font font) => Put("label", r, GUI.color, size, (int)how, M, text, Letters.Of(font).Name);
}

/// <summary>Player settings of Until Sunrise, whose film this shares.</summary>
public static class NightFilm { public static bool Flicker = true; }

/// <summary>How wide a font's letters are, from the font itself. page.js knows the first as "Theirs", the next as "Theirs2".</summary>
sealed class Letters
{
    static readonly Dictionary<string, Letters> known = new Dictionary<string, Letters>();
    public static Letters Of(Font f) => known[f.name];
    public string Name;
    byte[] all; int cmap, hmtx, count; float em = 1f;
    int S(int at) => all[at] << 8 | all[at + 1];
    int L(int at) => S(at) << 16 | S(at + 2);
    public static void Load(string path, string file) => known[path] = new Letters(file) { Name = known.Count == 0 ? "Theirs" : "Theirs" + (known.Count + 1) };
    Letters(string file)
    {
        all = System.IO.File.ReadAllBytes(file);
        var at = new Dictionary<string, int>();
        for (int i = 0; i < S(4); i++) at[System.Text.Encoding.ASCII.GetString(all, 12 + i * 16, 4)] = L(12 + i * 16 + 8);
        em = S(at["head"] + 18); count = S(at["hhea"] + 34); hmtx = at["hmtx"];
        for (int i = 0; i < S(at["cmap"] + 2); i++) { int t = at["cmap"] + L(at["cmap"] + 4 + i * 8 + 4); if (S(t) == 4) cmap = t; }
    }
    int Glyph(char c)
    {
        int n = S(cmap + 6) / 2;
        for (int i = 0; i < n; i++)
        {
            int end = S(cmap + 14 + i * 2), start = S(cmap + 16 + n * 2 + i * 2);
            if (c > end || c < start) continue;
            int off = cmap + 16 + n * 6 + i * 2;
            return S(off) == 0 ? c + S(cmap + 16 + n * 4 + i * 2) & 0xffff : S(off + S(off) + (c - start) * 2);
        }
        return 0;
    }
    public float Wide(string text, float size) => text.Sum(c => S(hmtx + 4 * System.Math.Min(Glyph(c), count - 1))) * size / em;

    /// <summary>Where the arena has its own scoreboard, so that nothing is put under it.</summary>
    public static void Board() { UI.Fill(new Rect(UI.W / 2 - 310, 18, 620, 64), new Color(0.05f, 0.04f, 0.12f, 0.92f)); }
}

namespace UnityEngine
{
    public sealed class Font : Object { }
    public sealed class AudioClip : Object { public static AudioClip Create(string name, int n, int channels, int rate, bool stream) => new AudioClip(); public void SetData(float[] v, int at) { } }
    public sealed class AudioSource : Behaviour { public AudioClip clip; public bool loop, playOnAwake; public float volume, spatialBlend, pitch; public void PlayScheduled(double when) { } }
    public static class AudioSettings { public static double dspTime; }
    public sealed class GUIContent { public string text; public GUIContent(string t) { text = t; } }
    public enum TextClipping { Overflow, Clip }
    public sealed class GUIStyleState { public Color textColor; }
    public sealed class GUIStyle
    {
        public Font font; public int fontSize; public TextAnchor alignment; public TextClipping clipping; public bool wordWrap, richText;
        public readonly GUIStyleState normal = new GUIStyleState();
        public Vector2 CalcSize(GUIContent c) => new Vector2(Letters.Of(font).Wide(c.text, fontSize), fontSize);
    }
    public static partial class GUI { public static Color color = Color.white; public static void Label(Rect r, GUIContent c, GUIStyle s) => UI.Label(r, c.text, s.fontSize, s.alignment, s.font); }
}
