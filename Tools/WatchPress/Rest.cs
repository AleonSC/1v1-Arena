// What the view of You Watch It needs of the rest of the game: see Stand.cs in ApexPress.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class Make
{
    public static string PlayerName(int player) => player == 0 ? "Player 1" : "Player 2";
    public static Camera Cam(Transform parent, string name, Color back) { var go = new GameObject(name); go.transform.SetParent(parent, false); var c = go.AddComponent<Camera>(); c.backgroundColor = back; go.AddComponent<PostFx>(); return c; }
}
public static class Controls { public static string Say(string keys, string pad) => System.Environment.GetEnvironmentVariable("PAD") != null ? pad : keys; }
public static class NightFilm { public static bool Flicker = true; }
public struct WatchInput { public Vector2 Look; public bool Down; }

/// <summary>What the HUD draws, for hud() in page.js of ApexPress.</summary>
public static class UI
{
    public static readonly List<object[]> Drawn = new List<object[]>();
    public const float H = 1080f;
    public static float W => Screen.width / (Screen.height / 1080f);
    public static Matrix4x4 Now = Matrix4x4.identity;
    public static void Put(string what, Rect r, Color c, params object[] more) { if (c.a > 0.002f) Drawn.Add(new object[] { what, r.x, r.y, r.width, r.height, c.r, c.g, c.b, c.a }.Concat(more).ToArray()); }
    public static float[] Turned => new[] { Now.m00, Now.m10, Now.m01, Now.m11, Now.m03, Now.m13 };
}
namespace Watch
{
    public static class WatchType
    {
        public static float Wide(string text, int size) => Letters.Wide(text, size);
        public static void Write(Rect r, string text, int size, Color c) => UI.Put("label", r, c, size, 3, UI.Turned, text);
        public static void Picture(Rect r, Texture t, Color c) { if (t != null) UI.Put("image", r, c, Paper.Image(t), 0, UI.Turned, ""); }
        public static Matrix4x4 Turn(Vector2 at, float degrees)
        {
            var was = UI.Now;
            UI.Now = was * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, degrees), Vector3.one) * Matrix4x4.TRS(-at, Quaternion.identity, Vector3.one);
            return was;
        }
        public static void Back(Matrix4x4 was) => UI.Now = was;
    }
}

/// <summary>How wide the font's letters are, from the font itself.</summary>
static class Letters
{
    static byte[] all; static int cmap, hmtx, count; static float em = 1f;
    static int S(int at) => all[at] << 8 | all[at + 1];
    static int L(int at) => S(at) << 16 | S(at + 2);
    public static void Load(string file)
    {
        all = System.IO.File.ReadAllBytes(file);
        var at = new Dictionary<string, int>();
        for (int i = 0; i < S(4); i++) at[System.Text.Encoding.ASCII.GetString(all, 12 + i * 16, 4)] = L(12 + i * 16 + 8);
        em = S(at["head"] + 18); count = S(at["hhea"] + 34); hmtx = at["hmtx"];
        for (int i = 0; i < S(at["cmap"] + 2); i++) { int t = at["cmap"] + L(at["cmap"] + 4 + i * 8 + 4); if (S(t) == 4) cmap = t; }
    }
    static int Glyph(char c)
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
    public static float Wide(string text, float size) => text.Sum(c => S(hmtx + 4 * System.Math.Min(Glyph(c), count - 1))) * size / em;
}

namespace UnityEngine { public readonly struct RectInt { public readonly int x, y, width, height; public RectInt(int x, int y, int w, int h) { this.x = x; this.y = y; width = w; height = h; } } }
