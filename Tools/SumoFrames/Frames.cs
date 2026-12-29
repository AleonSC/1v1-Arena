using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Sumo;
using Sumo.Sim;
using UnityEngine;

namespace UnityEngine
{
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color Lerp(Color x, Color y, float t) => new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t);
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        static byte Of(float v) => (byte)(v < 0f ? 0f : v > 1f ? 255f : v * 255f + 0.5f);
        public static implicit operator Color32(Color c) => new Color32(Of(c.r), Of(c.g), Of(c.b), Of(c.a));
    }
}

// What SumoHud.cs needs besides: it writes down what it would draw, on a screen of 1080 lines, and print.html draws it.
namespace UnityEngine { public enum TextAnchor { MiddleLeft, MiddleCenter, MiddleRight } }
namespace Posts { static class PostsHud { public static void Stroke(Rect r, float much, Color c, bool back) { if (much > 0f) UI.Put("stroke", r, c, back ? "back" : "", Mathf.Clamp01(much)); } } }
static class Make { public static string PlayerName(int p) => "Player " + (p + 1); }
static class GameManager { public static int LocalPlayer = 0; }
static class Controls { public static bool SoloMachine => GameManager.LocalPlayer >= 0; public static bool OnPad(int player) => false; public static string Say(string key) => key; }
static class UI
{
    public static readonly List<string> Out = new List<string>();
    public static float W = 1920f, H = 1080f, Clock;
    public static void Put(string kind, Rect r, Color c, string text = "", float size = 0f, TextAnchor align = TextAnchor.MiddleCenter) =>
        Out.Add("[\"" + kind + "\"," + string.Join(",", new[] { r.x, r.y, r.width, r.height, c.r, c.g, c.b, c.a, size, (float)(int)align }.Select(v => v.ToString("0.###", CultureInfo.InvariantCulture))) + ",\"" + text + "\"]");
    public static void Fill(Rect r, Color c) => Put("fill", r, c);
    public static void Title(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter) => Put("title", r, c, text, size, align);
    public static void Note(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleLeft) => Put("note", r, c, text, size, align);
    public static void Text(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true, int outline = 2) => Put("text", r, c, text, size, align);
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
    public static float Pulse(float speed) => 0.5f + 0.5f * Mathf.Sin(Clock * speed);
}

/// <summary>Plays little scenes of Sumo Ring up to some moments, and writes down everything its shaders need to draw them. The game's own rules live in SumoRing.cs and need Unity's physics, so who does what here is made up.</summary>
static class Frames
{
    const float Frame = 1f / 60f;

    static string Num(float v) => (float.IsNaN(v) ? 0f : v).ToString("0.#####", CultureInfo.InvariantCulture);
    static float[] Of(Vector3 v, float w = 0f) => new[] { v.x, v.y, v.z, w };
    static float[] Of(Vector4 v) => new[] { v.x, v.y, v.z, v.w };
    static float[] Of(Matrix4x4 m) => new[] { m.m00, m.m10, m.m20, m.m30, m.m01, m.m11, m.m21, m.m31, m.m02, m.m12, m.m22, m.m32, m.m03, m.m13, m.m23, m.m33 };

    static float[] Times(float[] a, float[] b)
    {
        var r = new float[16];
        for (int c = 0; c < 4; c++) for (int i = 0; i < 4; i++) for (int k = 0; k < 4; k++) r[c * 4 + i] += a[k * 4 + i] * b[c * 4 + k];
        return r;
    }

    static void Main(string[] args)
    {
        string root = Path.Combine(Folder(), "..", ".."), work = Environment.GetEnvironmentVariable("SUMO_WORK") ?? Path.Combine(root, "Art", "Sumo", "work"), models = Path.Combine(root, "Assets", "Resources", "Sumo");
        Directory.CreateDirectory(work);
        File.WriteAllBytes(Path.Combine(work, "noise.bin"), Posts.PostsNoise.Make());
        foreach (string name in new[] { "Wrestler0", "Wrestler1", "Ring", "Still", "Floats", "Rice" }) Write(Path.Combine(work, name + ".bin"), SumoShapes.Read(File.ReadAllBytes(Path.Combine(models, name + ".bytes"))));
        var all = new List<string>();
        foreach (string arg in args)
        {
            var p = arg.Split(':');
            all.AddRange(Play(p[0], float.Parse(p[1], CultureInfo.InvariantCulture), p[2].Split(',').Select(int.Parse).ToArray(), p.Length > 3 ? p[3] : null));
        }
        File.WriteAllText(Path.Combine(work, "frames.json"), "[" + string.Join(",\n", all) + "]");
    }

    static void Write(string file, Solid s)
    {
        using var w = new BinaryWriter(File.Create(file));
        w.Write(s.At.Length); w.Write(s.Triangles.Length);
        foreach (var part in new[] { s.At, s.Facing }) foreach (var v in part) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        foreach (var c in s.Color) { w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a); }
        foreach (var part in new[] { s.More, s.Bone, s.Much }) foreach (var v in part) { w.Write(v.x); w.Write(v.y); w.Write(v.z); w.Write(v.w); }
        foreach (int t in s.Triangles) w.Write(t);
    }

    // ---------------------------------------------------------------- what they do

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    /// <summary>Puts one of them somewhere, and works out how fast that is and, unless told, where they look.</summary>
    static void Stand(Ball b, Vector3 at, float? yaw = null)
    {
        var to = at + Vector3.up * (Ball.Radius * b.Grow);
        b.Speed = (to - b.At) / Frame;
        if (b.Speed.magnitude > 40f) b.Speed = Vector3.zero;
        b.At = to;
        if (yaw is float y) b.Yaw = y; else if (new Vector2(b.Speed.x, b.Speed.z).magnitude > 0.5f) b.Yaw = Mathf.LerpAngle(b.Yaw, Mathf.Atan2(b.Speed.x, b.Speed.z) * Mathf.Rad2Deg, 0.16f);
        b.Squash *= 0.87f;
    }

    static float Slide(float t, float fast, float slows) => fast * (1f - Mathf.Exp(-slows * Mathf.Max(0f, t))) / slows;

    static void Scene(string name, SumoState s, float t, int n)
    {
        Ball a = s.Balls[0], b = s.Balls[1];
        s.Stage = Stage.Playing; s.Since = t; s.Progress = 0.12f;
        switch (name)
        {
            case "count":
                s.Stage = Stage.Counting; s.Progress = 0f;
                Stand(a, V(-2.6f, 0f, 0f), 90f); Stand(b, V(2.6f, 0f, 0f), -90f);
                break;
            case "run": // round each other
                s.Rice = t > 0.4f; s.RiceAt = V(1.6f, 0.75f + 0.12f * Mathf.Sin(t * 4f), 3.2f);
                if (n == 24) s.Happen(Happening.Rice, 0, 0f, s.RiceAt, Vector3.up);
                Stand(a, V(-3.2f + 5.5f * t * 0.8f, 0f, -1.6f - Mathf.Sin(t * 1.5f)));
                Stand(b, V(3.6f - 4f * t, 0f, 2.8f - 3f * t));
                break;
            case "dash": // red charges, blue plants, and they grapple
                s.Progress = 0.3f;
                bool goes = t > 0.45f;
                if (n == 27) s.Happen(Happening.Dash, 0, 1f, V(-3.6f, 0.1f, -1f), V(0.97f, 0f, 0.24f));
                a.Dash = goes && t < 0.78f ? 0.78f - t : 0f;
                float x = goes ? -3.6f + Slide(t - 0.45f, 14f, 1.2f) : -4.6f + 2.2f * t;
                Stand(a, V(Mathf.Min(x, 0.32f), 0f, -1f + (Mathf.Min(x, 0.32f) + 3.6f) * 0.24f));
                if (n == 20) s.Happen(Happening.Plant, 1, 1f, V(1.45f, 0.1f, 0.2f), Vector3.up);
                b.Planted = n >= 20; b.PlantReady = 0.6f; a.DashReady = goes ? Mathf.Clamp01((t - 0.45f) / 0.9f) : 1f;
                Stand(b, V(1.45f, 0f, 0.2f), -100f);
                break;
            case "hit": // a clean one in the side, and off they fly
                s.Progress = 0.7f;
                a.Dash = t < 0.3f ? 0.3f - t : 0f;
                float at = 0.26f;
                Stand(a, t < at ? V(-3.1f + 14f * t, 0f, 0.6f) : V(0.54f + Slide(t - at, 5f, 3f), 0f, 0.6f));
                var way = V(0.96f, 0f, -0.28f);
                Stand(b, t < at ? V(1.6f, 0f, 0.3f + 2f * t) : V(1.6f, 0f, 0.82f) + way * Slide(t - at, 15f, 1.0f) + (b.At.x > Radius(s.Progress) ? V(0f, -9.8f * Mathf.Pow(Mathf.Max(0f, t - 0.60f), 2f), 0f) : Vector3.zero), t < at ? 10f : (float?)null);
                if (n == 16) { s.Happen(Happening.Hit, 0, 14f, V(1.1f, 0.6f, 0.7f), way); b.Squash = 0.3f; a.Squash = 0.2f; }
                break;
            case "hold": case "beat": // the grapple: waiting, and then red's push gets the better of it
                s.Progress = 0.35f;
                var h = s.Hold; h.On = true; h.Axis = new Vector2(0.94f, 0.34f); h.Lead = name == "beat" && t > 0.6f ? 0.4f : 0f; h.Left = 1f - t * 0.6f; h.Showing = name == "beat" && t > 0.6f; h.Played = h.Showing ? 1 : 0; h.Won = h.Showing ? 0 : -1; h.Did[0] = 1; h.Did[1] = 0; h.Will[0] = 1;
                float off = h.Showing ? Slide(t - 0.6f, 4.5f, 5f) : 0f;
                Stand(a, V(-0.56f + off * 0.94f, 0f, -0.2f + off * 0.34f), 70f); Stand(b, V(0.56f + off * 0.94f, 0f, 0.2f + off * 0.34f), 250f);
                if (n == 1) s.Happen(Happening.Lock, 0, 1f, V(0f, 0.6f, 0f), V(0.94f, 0f, 0.34f));
                if (name == "beat" && n == 37) { s.Happen(Happening.Beat, 0, 1f, V(0f, 0.1f, 0f), V(0.94f, 0f, 0.34f)); b.Squash = 0.3f; }
                break;
            case "giant":
                s.Progress = 0.5f;
                a.Grow = Mathf.Min(1.4f, 1f + t * 2.5f); a.Giant = 0.8f;
                if (n == 1) s.Happen(Happening.Grow, 0, 1f, V(-1f, 0.7f, 0f), Vector3.up);
                Stand(a, V(-1f + 3f * t, 0f, 0f + t)); Stand(b, V(2.4f + 2.4f * t, 0f, 2f));
                break;
            case "over": case "win": // blue goes over the edge, and red stamps
                s.Progress = 0.85f; s.Stage = t > 0.55f ? Stage.Over : Stage.Playing; s.Since = t > 0.55f ? t - 0.55f : t; s.Winner = 0;
                Stand(a, V(1.6f + Slide(t, 3f, 4f), 0f, 0f), 90f);
                float fall = Mathf.Max(0f, t - 0.12f);
                Stand(b, V(3.5f + Mathf.Min(5.5f * t, 6.2f), -9.8f * fall * fall, -0.8f - 1.4f * Mathf.Min(t, 1.1f)), t < 0.1f ? 70f : (float?)null);
                if (n == 0) { a.Yaw = 90f; b.Yaw = 100f; }
                if (b.At.y < -5.6f && s.Moments.All(m => m.Kind != Happening.Splash)) s.Happen(Happening.Splash, 1, 1f, b.At, Vector3.up);
                if (n == 1) s.Happen(Happening.Shove, 0, 1f, V(3.4f, 0.6f, -0.6f), V(0.97f, 0f, -0.24f));
                break;
            case "menu": // for the picture in the menu: they charge at each other, clash, and blue flies
                s.Progress = 0.75f;
                bool met = t > 0.5f;
                if (n == 0) { a.Yaw = 90f; b.Yaw = -90f; }
                a.Dash = met ? 0f : 0.3f; b.Dash = a.Dash;
                Stand(a, met ? V(-0.45f + Slide(t - 0.5f, 2.4f, 5f), 0f, 0f) : V(-0.45f - 9f * (0.5f - t), 0f, 0f), 90f);
                Stand(b, V(met ? 0.45f + Slide(t - 0.5f, 11f, 2.2f) : 0.45f + 9f * (0.5f - t), met ? 0.12f * Mathf.Sin(Mathf.Clamp01((t - 0.5f) * 3f) * 3.14f) : 0f, 0f), -90f);
                if (n == 31) { s.Happen(Happening.Hit, 0, 15.5f, V(0f, 0.75f, -0.2f), V(1f, 0f, 0f)); a.Squash = b.Squash = 0.2f; }
                break;
            default: throw new ArgumentException("What is " + name + "?");
        }
        s.Radius = Radius(s.Progress);
    }

    static float Radius(float progress) => Mathf.Lerp(8f, 3f, progress);

    /// <summary>near: 0 or 1 for a look at that one from close by, or "both". Otherwise it is what the players see.</summary>
    static IEnumerable<string> Play(string name, float aspect, int[] steps, string near)
    {
        var s = new SumoState();
        var figures = new[] { new SumoFigure(0), new SumoFigure(1) };
        var marks = new SumoMarks();
        var eye = new SumoEye();
        int heard = 0;
        s.Balls[0].Yaw = 90f; s.Balls[1].Yaw = -90f;
        for (int n = 0; n <= steps.Max(); n++)
        {
            float t = n * Frame;
            s.Time = t;
            Scene(name, s, t, n);
            for (; heard < s.Count; heard++)
            {
                var e = s.Moments[heard % SumoState.Kept];
                marks.Happen(s, e);
                eye.Happen(e);
                for (int i = 0; i < 2; i++) figures[i].Happen(e);
            }
            for (int i = 0; i < 2; i++) { figures[i].Set(s, Frame); if (figures[i].Stamped) marks.Stamp(figures[i].Feet); }
            marks.Tick(s, figures, t, Frame);
            for (int k = 0; k < (n == 0 ? 240 : 1); k++) eye.Tick(s, aspect, Frame, Frame);
            if (!steps.Contains(n)) continue;
            if (near != null)
            {
                if (near == "menu") eye.Look(V(-0.2f, 5.6f, -6.6f), V(0.25f, 1.05f, 0.9f), 0.48f, aspect);
                else
                {
                Vector3 who = near == "both" ? (figures[0].Skull + figures[1].Skull) * 0.5f : figures[int.Parse(near)].Skull;
                eye.Look(who + V(0.4f, 2.1f, -5.4f), who + V(0f, -0.55f, 0f), near == "both" ? 0.34f : 0.24f, aspect);
                }
            }
            marks.Fill(s, figures, eye, t);
            yield return Numbers(name + "-" + n + (near != null ? "-" + near : ""), s, figures, marks, eye, aspect, t);
        }
    }

    static string Numbers(string name, SumoState s, SumoFigure[] figures, SumoMarks marks, SumoEye eye, float aspect, float t)
    {
        var to = new StringBuilder("{\"name\":\"" + name + "\",\"aspect\":" + Num(aspect));
        void Put(string key, IEnumerable<float> v) => to.Append(",\"" + key + "\":[" + string.Join(",", v.Select(Num)) + "]");
        float[] view = Of(eye.View), picture = Times(Of(eye.Projection), view);
        Put("_SumoLook", view); Put("_SumoPicture", picture); Put("_SumoPlain", picture);
        Put("_SumoMoonPicture", Times(Of(SumoMoon.Projection), Of(SumoMoon.View))); Put("_SumoMap", Of(SumoMoon.ToMap)); Put("_SumoMoon", Of(SumoMoon.Way));
        Put("_SumoEye", Of(eye.At)); Put("_SumoAhead", Of(eye.Ahead)); Put("_SumoRight", Of(eye.Right * eye.Wide)); Put("_SumoUp", Of(eye.Up * eye.High));
        Put("_SumoRing", Of(SumoScene.Ring(s, t))); Put("_SumoTime", new[] { t + 5f });
        var lamps = new Vector4[SumoScene.Lamps]; SumoScene.Shine(t + 5f, lamps); Put("_SumoLamps", lamps.SelectMany(v => Of(v)));
        Put("_SumoRipples", marks.Ripples.SelectMany(v => Of(v)));
        Put("_SumoFeet", Enumerable.Range(0, 2).SelectMany(i => Of(SumoScene.Feet(s, i)))); Put("_SumoGuard", Enumerable.Range(0, 2).SelectMany(i => Of(SumoScene.Guard(s, i))));
        Put("_SumoOwn", SumoMarks.Players.SelectMany(c => new[] { c.r, c.g, c.b, 1f }));
        for (int i = 0; i < 2; i++) { var rows = new Vector4[72]; figures[i].Rows.CopyTo(rows, 0); Put("bones" + i, rows.SelectMany(v => Of(v))); Put("who" + i, new[] { 0.1f + 0.2f * i, figures[i].Strain, 1f, 0f }); }
        var floats = new Vector4[72]; SumoScene.Rows(t + 5f, floats); Put("floats", floats.SelectMany(v => Of(v)));
        var rice = new Vector4[72]; SumoScene.Rice(s, t, s.Rice ? 1f : 0f, rice); Put("rice", rice.SelectMany(v => Of(v)));
        UI.Out.Clear(); UI.W = 1080f * aspect; UI.Clock = t; if (s.Stage != Stage.Counting) SumoHud.Draw(s);
        to.Append(",\"hud\":[" + string.Join(",", UI.Out) + "]");
        Put("at", marks.At.SelectMany(v => new[] { v.x, v.y, v.z }));
        Put("color", marks.Colors.SelectMany(c => new[] { c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f }));
        Put("spot", marks.Spot.SelectMany(v => Of(v))); Put("more", marks.More.SelectMany(v => Of(v))); Put("corners", marks.Triangles.Select(i => (float)i));
        return to.Append('}').ToString();
    }

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);
}
