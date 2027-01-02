// What the view of Small Wheels needs of the rest of the game: see Stand.cs in ApexPress.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public static class Make
{
    public static Camera Cam(Transform parent, string name, Color back) { var go = new GameObject(name); go.transform.SetParent(parent, false); var c = go.AddComponent<Camera>(); c.backgroundColor = back; var post = go.AddComponent<PostFx>(); post.Bloom = post.Vignette = post.Contrast = 0f; post.Saturation = 1f; return c; } // the game turns PostFx off on this camera; here it passes the picture on as it is
    public static Light Sun(Transform parent, Color color, float intensity, Vector3 euler) { var go = new GameObject("Sun"); go.transform.SetParent(parent, false); go.transform.localRotation = Quaternion.Euler(euler); return go.AddComponent<Light>(); }
    public static string PlayerName(int p) => "Player " + (p + 1);
}
public static class Controls { public static bool OnPad; public static string Say(string keys, string pad) => OnPad ? pad : keys; }
public static class Bot { public static bool Active = true; }
public struct WheelsInput { public Vector2 Move, By, Tilt; public bool Jump, Kick, Heel, Shove, Left, Right, Grab, Manual, Reset, Drag; }

/// <summary>What the HUD draws: roughly where it is.</summary>
public static class UI
{
    public static readonly List<object[]> Drawn = new List<object[]>();
    public static float W => Screen.width / (Screen.height / 1080f);
    public const float H = 1080f;
    public static void Put(string what, Rect r, Color c, params object[] more) { if (c.a > 0.002f) Drawn.Add(new object[] { what, r.x, r.y, r.width, r.height, c.r, c.g, c.b, c.a }.Concat(more).ToArray()); }
    public static void Fill(Rect r, Color c) => Put("fill", r, c);
    public static void Panel(Rect r, Color c, bool tight = false) => Put("panel", r, c, tight ? 8f : 16f);
    public static void Slab(Rect r, Color c) => Put("slant", r, c, r.height * 0.3f);
    public static void Circle(Vector2 at, float radius, Color c) => Put("circle", new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
}

/// <summary>How wide the letters of a font are, straight from its file.</summary>
sealed class Letters
{
    readonly byte[] all; readonly int cmap, hmtx, count; readonly float em;
    int S(int at) => all[at] << 8 | all[at + 1];
    int L(int at) => S(at) << 16 | S(at + 2);
    public Letters(string file)
    {
        all = File.ReadAllBytes(file);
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
}

namespace Wheels
{
    public enum Pen { Fat, Tag, Marker }
    public static class WheelsType
    {
        internal static readonly Letters[] Fonts = new Letters[3];
        public static float Wide(string text, Pen pen, int size) => Fonts[(int)pen].Wide(text, size);
        public static void Write(string text, Vector2 at, Pen pen, int size, Color c, int side = 0, float edge = 0f, float turn = 0f, float grow = 1f) =>
            UI.Put("type", new Rect(at.x, at.y, 0f, 0f), c, size, side, edge, text, pen == Pen.Fat ? "" : ((int)pen + 1).ToString(), turn, grow, "#17101f");
    }

    /// <summary>The sheet of WheelsPaint.cs, mixed here point by point and half as fine.</summary>
    public sealed class WheelsPaint
    {
        public const float X = 61f, Z = 45f;
        public const int Dab = 2;
        const int Wide = 2048, High = 1511;
        readonly Texture2D sheet = new Texture2D(Wide, High) { name = "Sheet" };
        readonly Color[] mixed = new Color[Wide * High];
        readonly Texture2D stamps = Resources.Load<Texture2D>("SmallWheels/Stamps");
        bool changed = true;
        public static WheelsPaint Last;
        public WheelsPaint() { Last = this; Dry(); }
        public Texture Sheet => sheet;
        public void Destroy() { }
        public void Clear() { System.Array.Clear(mixed, 0, mixed.Length); changed = true; }
        public void Spray() { }

        public void Stamp(int kind, Color c, Vector3 where, float wide, float high, float turn, float thick = 1f)
        {
            float cos = Mathf.Cos(turn), sin = Mathf.Sin(turn), px = Wide / (2f * X), pz = High / (2f * Z), far = 0.71f * Mathf.Max(wide, high);
            for (int y = Mathf.Max(0, (int)((where.z - far + Z) * pz)); y < Mathf.Min(High, (where.z + far + Z) * pz); y++)
                for (int x = Mathf.Max(0, (int)((where.x - far + X) * px)); x < Mathf.Min(Wide, (where.x + far + X) * px); x++)
                {
                    float dx = (x + 0.5f) / px - X - where.x, dz = (y + 0.5f) / pz - Z - where.z, u = (dx * cos + dz * sin) / wide + 0.5f, v = (dz * cos - dx * sin) / high + 0.5f;
                    if (u < 0f || u >= 1f || v < 0f || v >= 1f) continue;
                    var s = stamps.Pixels[(int)(v * stamps.height) * stamps.width + (int)((kind + u) * stamps.width / 3f)];
                    float a = s.a / 255f * thick;
                    ref var m = ref mixed[y * Wide + x];
                    m = new Color(m.r * (1f - a) + s.r / 255f * c.r * a, m.g * (1f - a) + s.g / 255f * c.g * a, m.b * (1f - a) + s.b / 255f * c.b * a, m.a * (1f - a) + a);
                }
            changed = true;
        }

        /// <summary>Before a picture is taken.</summary>
        public void Dry() { if (changed) sheet.SetPixels32(System.Array.ConvertAll(mixed, c => (Color32)c)); changed = false; }
    }
}
