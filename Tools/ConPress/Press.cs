// Plays Say Cheese up to a moment and writes down, as JSON, who stands where, what the player sees and what is on the screen: see.mjs
// draws it. First what CosplayHud.cs and CosplayLook.cs need of Unity and of the rest of the game.
//   dotnet run --project Tools/ConPress -- widths.json moment seed out.json      moments: see Main
//   dotnet run --project Tools/ConPress -- film seconds seed out.json            only the crowd, 15 times a second
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Cosplay;
using Cosplay.Sim;
using UnityEngine;

namespace UnityEngine
{
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color black => new Color(0f, 0f, 0f);
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
    }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight }
    public enum HideFlags { DontUnloadUnusedAsset }
    public enum MeshTopology { Triangles }
    public class Texture { public string Name; public int width, height; }
    public class Texture2D : Texture { }
    public class TextAsset { public byte[] bytes; }
    public class Shader { }
    public struct Bounds { public void Expand(float by) { } }
    public class Material { public string name; public void SetTexture(string n, Texture t) { } public bool enableInstancing; public HideFlags hideFlags; public Texture mainTexture; public Material(Shader s) { } }
    public class Mesh
    {
        public string name; public Rendering.IndexFormat indexFormat; public HideFlags hideFlags; public Vector3[] vertices, normals; public Vector2[] uv; public Color32[] colors32; public int[] triangles; public Bounds bounds;
        public void SetIndices(int[] all, MeshTopology t, int part) { } public void UploadMeshData(bool gone) { }
    }
    public static class Resources
    {
        public static T Load<T>(string name) where T : class
        {
            string file = Path.Combine(Application.dataPath, "Resources", name);
            if (typeof(T) == typeof(TextAsset)) return new TextAsset { bytes = File.ReadAllBytes(file + ".bytes") } as T;
            var head = File.ReadAllBytes(file + ".png"); // its size is in there
            return new Texture2D { Name = Path.GetFileName(name), width = head[18] << 8 | head[19], height = head[22] << 8 | head[23] } as T;
        }
    }
    public static class GUI
    {
        public static Color color = Color.white;
        public static Matrix4x4 matrix = Matrix4x4.identity;
        public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect of) => UI.Put("part", r, color, t.Name, of.x, of.y, of.width, of.height);
    }
}
namespace UnityEngine.Rendering { public enum IndexFormat { UInt16, UInt32 } }

public static class UI
{
    public static readonly List<object[]> All = new List<object[]>();
    public static readonly Dictionary<string, float> Wide = new Dictionary<string, float>();
    public const float H = 1080f;
    public static float W = 1920f, Scale = 1f;
    public static void Put(string kind, Rect r, Color c, params object[] more)
    {
        var m = GUI.matrix;
        All.Add(new object[] { kind, new[] { m.m00, m.m10, m.m01, m.m11, m.m03, m.m13 }, new[] { r.x, r.y, r.width, r.height }, new[] { c.r, c.g, c.b, Mathf.Clamp01(c.a) } }.Concat(more).ToArray());
    }
    public static void Fill(Rect r, Color c) => Put("fill", r, c);
    public static void Circle(Vector2 at, float radius, Color c) => Put("circle", new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static void Image(Rect r, Texture t, Color c) => Put("image", r, c, t.Name);
    public static void Note(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleLeft) => Put("text", r, c, text, size, (int)align % 3);
    public static float MeasureNote(string text, int size) => Mathf.Ceil(text.Sum(ch => Wide[ch.ToString()]) * size);
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
}
public static class Controls { public static bool Pad; public static string Say(string keys, string pad) => Pad ? pad : keys; }
public static class Make { public static string PlayerName(int p) => p == 0 ? "Player 1" : "Bot"; }
public static class NetSession { public enum Role { Offline, Host, Client } public static Role Mode => Role.Offline; public static bool Watching => false; }

static class Press
{
    static Vector2 Toward(Shoot s, int who, float up) { Vector3 d = s.At(who) + Vector3.up * up - s.Venue.Eye; return new Vector2(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg); }

    static void Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        static float Short(float x) => (float)Math.Round(x, 3);
        float[] Somebody(Shoot of, Person p) => new[] { p.Look, p.At.x, p.At.y, p.Yaw, p.Size, p.Coat, p.Legs, p.Lamp.x, p.Lamp.y, p.Lamp.z, p.Lamp.w, p.Step, p.Going, of.Venue.Stride(p.Look), 0f, p.Home.x, p.Home.y, Crowd.Bob(p) }.Select(Short).ToArray();
        if (a[0] == "film")
        {
            var film = new Shoot(CosplayLook.Venue, int.Parse(a[2]));
            var frames = new List<float[][]>();
            for (int i = 0; i < 100; i++) film.Life.Move(0.1f);
            for (int i = 0; i < float.Parse(a[1]) * 15f; i++) { film.Life.Move(1f / 15f); frames.Add(film.People.Select(p => Somebody(film, p)).ToArray()); }
            File.WriteAllText(a[3], JsonSerializer.Serialize(frames));
            return;
        }
        foreach (var w in JsonSerializer.Deserialize<Dictionary<string, float>>(File.ReadAllText(a[0]))) UI.Wide[w.Key] = w.Value;
        var s = new Shoot(CosplayLook.Venue, int.Parse(a[2]));
        var g = new Gaze(); g.Reset(0f);
        var hud = new CosplayHud(); hud.Reset();
        void Go(float seconds) { for (float t = 0f; t < seconds; t += 0.05f) { s.Step(0.05f); s.Life.Move(0.05f); g.Turn(0.05f); hud.Tick(s, g, true, 0.05f); } }
        void Aim(int who, float zoom) { var w = Toward(s, who, 1.05f); g.Yaw = w.x; g.Pitch = w.y; g.Zoom = zoom; }
        int Decoy() => Enumerable.Range(0, s.People.Length).First(i => s.People[i].Look < s.Venue.Costumes && s.Entry(i) < 0 && s.At(i).magnitude < 34f && Mathf.Abs(Toward(s, i, 1f).x) < 25f && Is(i));
        bool Is(int i) { Aim(i, 5f); return g.At(s, out _) == i; }
        switch (a[1])
        {
            case "start": Go(1f); g.Zoom = 3f; break;
            case "focus": Go(8f); s.Try(1, s.List[2]); hud.Found(2); Go(9f); Aim(s.List[0], 3.4f); Go(1f); break;
            case "found": Go(8f); s.Try(1, s.List[2]); hud.Found(2); Go(9f); Aim(s.List[0], 3.4f); Go(1f); s.Try(0, s.List[0]); hud.Found(0); hud.Snapped(Photo.Found, s.Name(0)); Go(0.4f); break;
            case "wrong": Go(8f); s.Try(1, s.List[2]); hud.Found(2); Go(9f); { int d = Decoy(); Aim(d, 4f); Go(1f); s.Try(0, d); hud.Snapped(Photo.Wrong, s.Venue.Name(s.People[d].Look)); } Go(0.5f); break;
            case "called": Go(3f); s.Try(0, s.List[1]); hud.Found(1); Go(Rules.Quiet + 6f); s.Spotlight(out var at, out _); { var w = new Vector2(Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg, -12f); g.Yaw = w.x + 4f; g.Pitch = w.y; g.Zoom = 2.6f; } Controls.Pad = true; Go(0.1f); break;
        }
        int hit = g.At(s, out float big);
        hud.Draw(s, g, new Texture { Name = "picture" }, 0, true, big >= Rules.Big ? hit : -1, Mathf.Clamp01(s.Wait[0] / Rules.Wait));
        s.Spotlight(out var spot, out float round);
        var crowd = new Crowd(s.Venue);
        int Drawn(float tall, float aspect, float px)
        {
            crowd.Look(s, tall > 20f ? g.ViewYaw : g.Yaw, tall > 20f ? g.ViewPitch : g.Pitch, tall, aspect, px); int sum = 0;
            for (int l = 0; l < s.Venue.Looks; l++) for (int v = 0; v < Venue.Levels; v++) for (int i = crowd.First[l * Venue.Levels + v]; i >= 0; i = crowd.Next[i]) sum += (l < s.Venue.Costumes ? s.Venue.Heads[l / 10].Levels[v].Corners.Length + s.Venue.Bodies[l % 10].Levels[v].Corners.Length : s.Venue.Visitors[l - s.Venue.Costumes][v].Corners.Length) / 3;
            return sum;
        }
        Console.WriteLine($"{a[1]}: triangles of people on the screen {Drawn(Rules.Tall, 16f / 9f, 1080f)}, on the phone {Drawn(g.Tall, Rules.PhoneWide, CosplayHud.PictureHigh)}");
        File.WriteAllText(a[3], JsonSerializer.Serialize(new { people = s.People.Select(p => Somebody(s, p)), yaw = g.ViewYaw, pitch = g.ViewPitch, aim = new[] { g.Yaw, g.Pitch }, tall = Rules.Tall, phone = g.Tall, wide = Rules.PhoneWide, spot = s.Called >= 0 ? new[] { spot.x, spot.z, round, 1f } : null, hud = UI.All }));
    }
}
