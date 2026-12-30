// What the view of Hard Shoulder needs of the rest of the game: see Stand.cs in ApexPress.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class Make
{
    public static Camera Cam(Transform parent, string name, Color back) { var go = new GameObject(name); go.transform.SetParent(parent, false); var c = go.AddComponent<Camera>(); c.backgroundColor = back; go.AddComponent<PostFx>(); return c; }
    public static Light Sun(Transform parent, Color color, float intensity, Vector3 euler) { var go = new GameObject("Sun"); go.transform.SetParent(parent, false); go.transform.localRotation = Quaternion.Euler(euler); return go.AddComponent<Light>(); }
}
public static class Controls { public static bool OnPad; public static string Say(string keys, string pad) => OnPad ? pad : keys; public static string Say(string keys) => keys; }
public static class GameManager { public static int LocalPlayer; }
public sealed class PlayerView : MonoBehaviour { public int Player; public float LookScale = 1f; }
public struct StandInput { public Vector2 Move, Look; public bool Fire, Aim, Jump, Crouch, Dive, Sprint, Reload, Punch, First, Second; public int Slot, Turn; }

/// <summary>What the HUD draws: roughly where it is.</summary>
public static class UI
{
    public static readonly List<object[]> Drawn = new List<object[]>();
    public static float W => Screen.width / (Screen.height / 1080f);
    public const float H = 1080f;
    public static void Put(string what, Rect r, Color c, params object[] more) { if (c.a > 0.002f) Drawn.Add(new object[] { what, r.x, r.y, r.width, r.height, c.r, c.g, c.b, c.a }.Concat(more).ToArray()); }
    public static void Fill(Rect r, Color c) => Put("fill", r, c);
    public static void Vignette(Rect r, Color c) { }
    public static readonly float[] Still = { 1f, 0f, 0f, 1f, 0f, 0f };
    public static void HurtArc(Vector2 centre, float angle, float strength) { for (int k = -9; k <= 9; k++) { float a = (angle + k * 2.6f) * Mathf.Deg2Rad; Circle(centre + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 150f, 7f - Mathf.Abs(k) * 0.55f, new Color(1f, 0.32f, 0.27f, Mathf.Clamp01(strength) * 0.75f)); } }
    public static void HitMarker(Vector2 centre, float left, float kind) { if (left > 0f) for (int k = 0; k < 4; k++) for (int step = 0; step < 5; step++) { float reach = 12f + step * 3.5f; Circle(centre + new Vector2(k % 2 == 0 ? reach : -reach, k < 2 ? reach : -reach), 2.6f, Color.white); } }
    public static void Image(Rect r, Texture t, Color c) => Put("image", r, c, Paper.Image(t), 0, Still);
    public static void Circle(Rect r, Color c) => Put("circle", r, c);
    public static void Circle(Vector2 at, float radius, Color c) => Put("circle", new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
}

namespace Shoulder
{
    public static class ShoulderType
    {
        public static Letters[] Fonts;
        public static float Wide(string text, int size, int kind = 0) => Fonts[kind % 3].Wide(text, size);
        public static void Write(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, int kind = 0, float line = 0f)
        {
            float[] lean = kind == 3 ? new[] { 1f, 0f, -0.2f, 1f, 0.2f * (r.y + r.height / 2f), 0f } : UI.Still;
            void Put(float x, float y, Color o) => UI.Put("label", new Rect(r.x + x, r.y + y, r.width, r.height), o, size, (int)align, lean, text, kind % 3 == 0 ? "" : (kind + 1).ToString());
            if (line > 0f) for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; Put(Mathf.Cos(a) * line, Mathf.Sin(a) * line, new Color(0f, 0f, 0f, 0.85f * c.a)); }
            Put(0f, 0f, c);
        }
        /// <summary>In strips, since the page draws whole pictures only: what is empty is painted over a little.</summary>
        public static void Filled(Rect r, Texture2D picture, Color c, float full) { if (full > 0f) UI.Put("image", r, c, Paper.Image(picture), 0, UI.Still, "", "", Mathf.Clamp01(full)); }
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

namespace UnityEngine
{
    public enum RuntimePlatform { LinuxPlayer, WebGLPlayer }
    public static class SystemInfo { public static int processorCount = 4; }
    public static partial class Application { public static RuntimePlatform platform; }
    public static partial class Debug { public static void LogException(System.Exception e) => System.Console.WriteLine(e); }
    public sealed class AudioClip : Object { public static AudioClip Create(string name, int n, int channels, int rate, bool stream) => new AudioClip(); public void SetData(float[] v, int at) { } }
}
