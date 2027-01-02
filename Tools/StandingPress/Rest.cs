// What the view of Last Two Standing needs of the rest of the game: see Stand.cs in ApexPress.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class Make
{
    public static Camera Cam(Transform parent, string name, Color back) { var go = new GameObject(name); go.transform.SetParent(parent, false); var c = go.AddComponent<Camera>(); c.backgroundColor = back; go.AddComponent<PostFx>(); return c; }
    public static Light Sun(Transform parent, Color color, float intensity, Vector3 euler) { var go = new GameObject("Sun"); go.transform.SetParent(parent, false); go.transform.localRotation = Quaternion.Euler(euler); return go.AddComponent<Light>(); }
}
public sealed class PlayerView : MonoBehaviour { public int Player; }
public static class GameManager { public static int LocalPlayer; }
public static class NetSession { public static bool Watching; }
public struct PointerEvent { public Vector2 Pos; public bool Down; }
public static class Controls
{
    public const int Up = 0, Down = 1, Left = 2, Right = 3, Action = 4;
    public static bool OnPad;
    public static string Say(string keys, string pad) => OnPad ? pad : keys;
    public static bool LocalPressed(int button) => false;
    public static bool LocalPointer(out Vector2 at, List<PointerEvent> all) { at = default; return false; }
}
public struct StandInput { public Vector2 Move, Look; public bool Fire, Aim, Jump, Crouch, Dive, Sprint, Reload, Punch, First, Second; public int Slot, Turn; }
public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }

/// <summary>What the HUD draws: roughly where it is.</summary>
public static class UI
{
    public static readonly List<object[]> Drawn = new List<object[]>();
    public static float W => Screen.width / (Screen.height / 1080f);
    public const float H = 1080f;
    static readonly float[] still = { 1f, 0f, 0f, 1f, 0f, 0f };
    public static void Put(string what, Rect r, Color c, params object[] more) { if (c.a > 0.002f) Drawn.Add(new object[] { what, r.x, r.y, r.width, r.height, c.r, c.g, c.b, c.a }.Concat(more).ToArray()); }
    public static void Fill(Rect r, Color c) => Put("fill", r, c);
    public static void Vignette(Rect r, Color c) => Put("vignette", r, c);
    public static void Glow(Rect r, Color c) => Put("glow", r, c);
    public static void Spatter(Rect r, Color c) => Put("spatter", r, c);
    public static void Scope(Rect r) => Put("scope", r, Color.black);
    public static void Circle(Vector2 at, float radius, Color c) => Put("circle", new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static void HurtArc(Vector2 centre, float angle, float strength) { for (int k = -9; k <= 9; k++) { float a = (angle + k * 2.6f) * Mathf.Deg2Rad; Circle(centre + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 150f, 7f - Mathf.Abs(k) * 0.55f, new Color(0.95f, 0.25f, 0.2f, Mathf.Clamp01(strength) * 0.75f)); } }
    public static void HitMarker(Vector2 centre, float left, float kind) { if (left > 0f) for (int k = 0; k < 4; k++) for (int step = 0; step < 5; step++) { float reach = 12f + step * 3.5f; Circle(centre + new Vector2(k % 2 == 0 ? reach : -reach, k < 2 ? reach : -reach), 2.6f, Color.white); } }
    public static void Image(Rect r, Texture t, float alpha) => Put("image", r, new Color(1f, 1f, 1f, alpha), Paper.Image(t), 0, still);
    public static void Label(Rect r, string text, int size, Color c, TextAnchor align, string pen) => Put("label", r, c, size, (int)align, still, text, pen);
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
}
namespace Standing
{
    public static class StandingType
    {
        public static Letters Plain, Stencil;
        public static float Wide(string text, int size, bool big = false) => (big ? Stencil : Plain).Wide(text, size);
        public static void Write(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, bool big = false, float shade = 0.75f, float grown = 1f)
        {
            size = Mathf.RoundToInt(size * grown);
            if (shade > 0f) UI.Label(new Rect(r.x + 1.5f, r.y + 2.5f, r.width, r.height), text, size, new Color(0.04f, 0.03f, 0.02f, shade * c.a), align, big ? "2" : "");
            UI.Label(r, text, size, c, align, big ? "2" : "");
        }
    }
}

/// <summary>How wide letters are, read from the font itself.</summary>
public sealed class Letters
{
    readonly byte[] all; readonly int cmap, hmtx, count; readonly float em;
    int S(int at) => all[at] << 8 | all[at + 1];
    int L(int at) => S(at) << 16 | S(at + 2);
    public Letters(string file)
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
}
