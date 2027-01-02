// What No Picnic needs of the rest of the game: see Stand.cs in ApexPress.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class Make
{
    public static Light Sun(Transform parent, Color c, float strength, Vector3 euler) { var go = new GameObject("Sun"); go.transform.SetParent(parent, false); go.transform.localRotation = Quaternion.Euler(euler); return go.AddComponent<Light>(); }
    public static Camera Cam(Transform parent, string name, Color back) { var go = new GameObject(name); go.transform.SetParent(parent, false); var c = go.AddComponent<Camera>(); c.backgroundColor = back; go.AddComponent<PostFx>(); return c; }
}
public static class Controls
{
    public static readonly bool OnPad = System.Environment.GetEnvironmentVariable("PAD") != null;
    public static string Say(string keys) => keys;
    public static string Say(string keys, string pad) => OnPad ? pad : keys;
    /// <summary>What Press.cs has the player do this frame.</summary>
    public static PicnicInput Now = new PicnicInput { Build = -1, Bug = -1 };
    public static PicnicInput LocalPicnic() => Now;
}
public struct PicnicInput { public bool HasMouse; public Vector2 Mouse, Nudge; public bool Click, Cancel, Stronger, Remove, Send; public int Build, Bug, Step, Cross; }
public struct FpsInput { }
public static class Bot { public static bool Active = true; public static float Skill = 0.5f; }
public static class GameManager { public static bool Paused; public static int LocalPlayer => NetSession.Mode == NetSession.Role.Client ? 1 : 0; }
public static class SlowMo { public static void Play(float speed, float seconds) { } }
public static class NetSession
{
    public enum Role { None, Host, Client }
    public static Role Mode;
    public static bool Watching;
    public static readonly List<Siege.Sim.Order> Sent = new List<Siege.Sim.Order>(), RemoteOrders = new List<Siege.Sim.Order>();
    public static void Send(Siege.Sim.Order o) => Sent.Add(o);
}
public static class Sfx { public static float Volume = 1f; }

/// <summary>What the HUD draws, for hud() in page.js of ApexPress.</summary>
public static class UI
{
    public static readonly List<object[]> Drawn = new List<object[]>();
    public static float W => Screen.width / (Screen.height / 1080f);
    public const float H = 1080f;
    static readonly float[] still = { 1, 0, 0, 1, 0, 0 };
    static void Put(string what, Rect r, Color c, params object[] more) { if (c.a > 0.002f) Drawn.Add(new object[] { what, r.x, r.y, r.width, r.height, c.r, c.g, c.b, c.a }.Concat(more).ToArray()); }
    public static void Fill(Rect r, Color c) => Put("fill", r, c);
    public static void Panel(Rect r, Color c, bool tight = false) => Put("panel", r, c, tight ? 6 : 14);
    public static void Circle(Vector2 at, float radius, Color c) => Put("circle", new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static void Image(Rect r, Texture t, float alpha = 1f) => Put("image", r, new Color(1f, 1f, 1f, alpha), Paper.Image(t), 0, still, "");
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
    public static void Type(float x, float y, string text, int size, bool big, Color c, int side, float edge, string ink) => Put("type", new Rect(x, y, 0f, 0f), c, size, side, edge, text, big ? "" : "2", 0, 1, ink);
}
namespace Picnic
{
    /// <summary>In place of the game's own, which asks Unity how wide letters are.</summary>
    public static class PicnicType
    {
        static IEnumerable<string> Lines(string text, float width, int size)
        {
            string line = "";
            foreach (string word in text.Split(' '))
            {
                string more = line == "" ? word : line + " " + word;
                if (line != "" && Wide(more, size, false) > width) { yield return line; line = word; } else line = more;
            }
            yield return line;
        }
        public static float Wide(string text, int size, bool big) => Letters.All[big ? 0 : 1].Wide(text, size);
        public static float High(string text, float width, int size) => Lines(text, width, size).Count() * size * 1.26f;
        public static void Write(Rect r, string text, int size, bool big, Color c, TextAnchor align = TextAnchor.MiddleCenter, float edge = 0f, bool wraps = false)
        {
            int across = (int)align % 3, down = (int)align / 3, n = 0;
            string ink = $"rgb({(int)(PicnicLook.Ink.r * 255f)},{(int)(PicnicLook.Ink.g * 255f)},{(int)(PicnicLook.Ink.b * 255f)})";
            float high = size * 1.26f;
            foreach (string line in wraps ? Lines(text, r.width, size) : new[] { text }) UI.Type(r.x + r.width * across * 0.5f, r.y + (r.height - high) * down * 0.5f + high * (0.5f + n++), line, size, big, c, across - 1, edge, ink);
        }
    }
}

/// <summary>How wide a font's letters are, from the font itself. page.js calls the first one nothing, the next one 2.</summary>
sealed class Letters
{
    public static readonly List<Letters> All = new List<Letters>();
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
    public sealed class AudioClip : Object { public static AudioClip Create(string name, int n, int channels, int rate, bool stream) => new AudioClip(); public void SetData(float[] v, int at) { } }
    public sealed class AudioSource : Behaviour { public AudioClip clip; public bool loop, playOnAwake; public float volume, spatialBlend, pitch, dopplerLevel, panStereo; public void Play() { } }
    public enum RuntimePlatform { WebGLPlayer }
    public static partial class Debug { public static void LogException(System.Exception e) => LogError(e); }
    public static partial class Application { public const RuntimePlatform platform = (RuntimePlatform)(-1); }
}
