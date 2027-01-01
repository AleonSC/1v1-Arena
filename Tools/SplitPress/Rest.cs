// What the view and HUD of Split the Party need of the rest of the game: see Stand.cs in ApexPress.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class Make
{
    public static string PlayerName(int player) => player == 0 ? "Red" : "Blue";
    public static Light Sun(Transform parent, Color c, float strength, Vector3 euler) { var go = new GameObject("Sun"); go.transform.SetParent(parent, false); go.transform.localRotation = Quaternion.Euler(euler); return go.AddComponent<Light>(); }
    public static Camera Cam(Transform parent, string name, Color back) { var go = new GameObject(name); go.transform.SetParent(parent, false); var c = go.AddComponent<Camera>(); c.backgroundColor = back; go.AddComponent<PostFx>(); return c; }
}
public static class Controls
{
    public static readonly bool OnPad = System.Environment.GetEnvironmentVariable("PAD") != null;
    public static string Say(string keys, string pad) => OnPad ? pad : keys;
    /// <summary>What Press.cs has the player do this frame.</summary>
    public static HandInput Now = new HandInput { Digit = -1 };
    public static bool Hurries;
    public static HandInput LocalHand(bool cross = false) => Now;
    public static bool HandHurries() => Hurries;
    public static Vector2 LocalSwing(bool q = true) => Vector2.zero;
}
public struct HandInput { public bool HasMouse, Hold, Grab, Cancel, Weapon, View; public Vector2 Mouse, Nudge, Pan; public int Step, Digit, Cross; public float Zoom; }
public struct FpsInput { }
public static class Bot { public static bool Active = true; public static float Skill = 0.6f; }
public static class GameManager { public static bool Paused, Touring; public static int LocalPlayer => NetSession.Mode == NetSession.Role.Client ? 1 : 0; }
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
    public static void Glow(Rect r, Color c) => Put("glow", r, c);
    public static void Triangle(Rect r, Color c) => Put("triangle", r, c);
    public static void Circle(Vector2 at, float radius, Color c) => Put("circle", new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static void Image(Rect r, Texture t, Color c) => Put("image", r, c, Paper.Image(t), 0, still, "");
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
    public static void Tome(Rect r, string text, int size, Color c, int weight = 0, TextAnchor align = TextAnchor.MiddleLeft)
    {
        float y = r.y + ((int)align / 3) * 0.5f * (r.height - size * 1.15f);
        Put("label", new Rect(r.x, y, r.width, size * 1.15f), c, size, (int)align, still, text, weight == 0 ? "" : (weight + 1).ToString());
    }
    public static float MeasureTome(string text, int size, int weight = 0) => Letters.All[weight].Wide(text, size);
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
    public sealed class Font : Object { }
    public sealed class AudioClip : Object { public static AudioClip Create(string name, int n, int channels, int rate, bool stream) => new AudioClip(); public void SetData(float[] v, int at) { } }
    public sealed class AudioSource : Behaviour { public AudioClip clip; public bool loop, playOnAwake, isPlaying; public float volume, spatialBlend, pitch, dopplerLevel, panStereo; public void Play() => isPlaying = true; public void Pause() => isPlaying = false; }
    public enum EventType { Repaint }
    public sealed class Event { public static readonly Event current = new Event(); public EventType type; }
}
