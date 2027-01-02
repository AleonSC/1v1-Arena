using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Posts;
using Posts.Sim;
using UnityEngine;

namespace UnityEngine
{
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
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

/// <summary>Plays a fight up to some moments, and writes down everything the shaders of Post Haste need to draw them.</summary>
static class Frames
{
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
        string root = Path.Combine(Folder(), "..", ".."), work = Environment.GetEnvironmentVariable("POSTS_WORK") ?? Path.Combine(root, "Art", "PostHaste", "work"), models = Path.Combine(root, "Assets", "Resources", "PostHaste");
        Directory.CreateDirectory(work);
        File.WriteAllBytes(Path.Combine(work, "noise.bin"), PostsNoise.Make());
        for (int i = 0; i < 2; i++) Write(Path.Combine(work, "man" + i + ".bin"), PostsShapes.Master(File.ReadAllBytes(Path.Combine(models, "Master" + i + ".bytes"))));
        Write(Path.Combine(work, "posts.bin"), PostsShapes.Posts());
        Write(Path.Combine(work, "lake.bin"), PostsShapes.Lake());

        var all = new List<string>();
        foreach (string arg in args)
        {
            var p = arg.Split(':');
            var steps = p[3].Split(',').Select(int.Parse).ToArray();
            all.AddRange(Fight(p[0], p[1], float.Parse(p[2], CultureInfo.InvariantCulture), steps));
        }
        File.WriteAllText(Path.Combine(work, "frames.json"), "[" + string.Join(",\n", all) + "]");
    }

    static void Write(string file, Solid s)
    {
        using var w = new BinaryWriter(File.Create(file));
        w.Write(s.At.Length); w.Write(s.Triangles.Length);
        foreach (var part in new[] { s.At, s.Facing }) foreach (var v in part) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        foreach (var c in s.Color) { w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a); }
        foreach (var part in new[] { s.More, s.Bone ?? new Vector4[s.At.Length], s.Much ?? new Vector4[s.At.Length] }) foreach (var v in part) { w.Write(v.x); w.Write(v.y); w.Write(v.z); w.Write(v.w); }
        foreach (int t in s.Triangles) w.Write(t);
    }

    // ---------------------------------------------------------------- what they do

    static Stick Press(int n, Blow kind, int hand)
    {
        var s = new Stick();
        n -= 20;
        if (kind != Blow.Jab && n >= 0 && n < 3) { s.High = kind == Blow.Hook; s.Low = kind == Blow.Kick; }
        int at = kind == Blow.Jab ? 0 : 3;
        if (n >= at && n < at + 3) { s.Left = hand == 0; s.Right = hand == 1; }
        return s;
    }

    static Stick Hold(float x, float y, bool dodge) => new Stick { Move = dodge ? new Vector2(x, y) : default, Arms = dodge ? default : new Vector2(x, y), Dodge = dodge };

    static Stick Does(string what, int n)
    {
        switch (what)
        {
            case "still": case "out": return default; // out: one blow is enough
            case "jabl": return Press(n, Blow.Jab, 0);
            case "jabr": return Press(n, Blow.Jab, 1);
            case "hookl": return Press(n, Blow.Hook, 0);
            case "hookr": return Press(n, Blow.Hook, 1);
            case "kickl": return Press(n, Blow.Kick, 0);
            case "kickr": return Press(n, Blow.Kick, 1);
            case "left": return Hold(-1f, 0f, true);
            case "right": return Hold(1f, 0f, true);
            case "footl": return Hold(0.7f, 0.7f, true);
            case "footr": return Hold(-0.7f, 0.7f, true);
            case "duck": return Hold(0f, -1f, true);
            case "hop": return new Stick { Dodge = n > 30, Move = new Vector2(0f, n > 32 ? 1f : 0f) };
            case "block": return Hold(0f, 1f, false);
            case "aiml": return Hold(-1f, 0f, false);
            case "aimr": return Hold(1f, 0f, false);
            case "aimd": return Hold(0f, -1f, false);
            case "leanl": return new Stick { Dodge = true, Move = new Vector2(-1f, 0f), Arms = new Vector2(1f, 0f) }; // out of the way, and the arms up as well
            case "low": return new Stick { Dodge = true, Move = new Vector2(0f, -1f), Arms = new Vector2(0f, 1f) };
            case "test": return new Stick { Test = n > 17 && n < 23, Left = n > 19 && n < 23 };
            case "upper": return new Stick { Dodge = n < 26, Move = new Vector2(0f, n < 26 ? -1f : 0f), Right = n > 21 && n < 25 }; // out of a duck
            case "fly": return new Stick { Dodge = n > 10 && n < 24, Move = new Vector2(0f, n > 10 && n < 24 ? 1f : 0f), Right = n > 18 && n < 22 }; // out of a hop
            case "clinch": return new Stick { Left = n > 19 && n < 23, Right = n > 20 && n < 23 };
            case "breaks": return new Stick { Left = n > 59 && n < 63, Right = n > 59 && n < 63, Arms = new Vector2(0f, n < 40 ? 1f : 0f) }; // held, and out of it
            case "catches": return new Stick { Arms = new Vector2(0f, n < 56 ? -1f : 0f), Right = n > 57 && n < 61, High = n > 74 && n < 78, Left = n > 76 && n < 80 }; // a left kick, its leg, and a hook
            case "fake": return n < 30 ? Press(n, Blow.Jab, 0) : new Stick { Fake = true, High = n > 32 && n < 36 }; // a left jab turns into a right hook
        }
        throw new ArgumentException("What is " + what + "?");
    }

    static IEnumerable<string> Fight(string name, string eyes, float aspect, int[] steps)
    {
        var g = new Game();
        var both = name.Split('-');
        var bots = name == "bots" ? new[] { new Brain(0.9f, 5), new Brain(0.8f, 6) } : null;
        for (int i = 0; i < 2 && bots == null; i++) { if (both[i] == "out") g.F[i].Health = 1f; if (both[i] == "fake") g.F[i].Trick = 1f; }
        bool menu = eyes == "menu", film = eyes == "film";
        int who = menu || film ? 0 : int.Parse(eyes);
        var bodies = new[] { new PostsBody(), new PostsBody() };
        var marks = new PostsMarks();
        var eye = new PostsEye(who);
        float mood = 0f;
        for (int n = 0; n <= steps.Max(); n++)
        {
            Stick a = bots != null ? bots[0].Think(g, 0) : Does(both[0], n), b = bots != null ? bots[1].Think(g, 1) : Does(both[1], n);
            int still = g.Stop;
            if (film) g.Wait(); else g.Step(a, b);
            foreach (var e in g.Events)
            {
                marks.Happen(e);
                if (e.Kind == Ev.Out) mood = 1f;
                if (e.Kind != Ev.Hit) continue;
                mood = Game.Kind(e.N) == Blow.Hook || e.M == 1 ? 1f : 0.5f;
                eye.Bump(e.Way * (e.Who == who ? 0.9f : 0.5f), 0.7f);
            }
            g.Events.Clear();
            if (film && n == Mathf.RoundToInt(PostsFilm.Cut / Rules.Frame)) { mood = 1f; eye.Bump(Vector3.zero, 0.7f); } // the cut
            float dt = still > 0 ? 0f : Rules.Frame;
            if (still == 0) mood *= 0.86f;
            for (int i = 0; i < 2; i++) bodies[i].Set(g.Poses[i], dt);
            marks.Tick(g, g.Poses, dt);
            if (menu) eye.Look(new Vector3(3.0f, 1.12f, -1.05f), new Vector3(0f, 0.86f, 0.02f), 0.50f, aspect); // from the side: Art/PostHaste/menu.py
            else if (film && n * Rules.Frame < PostsFilm.Cut) PostsFilm.Look(eye, g.Poses[0], g.Poses[1], n * Rules.Frame, aspect);
            else eye.Tick(g, aspect, Rules.Frame);
            marks.Fill(eye);
            if (steps.Contains(n)) yield return Numbers(name + "-" + eyes + "-" + n, g, bodies, marks, eye, who, aspect, menu ? 0f : mood, n, film && n * Rules.Frame < PostsFilm.Cut);
        }
    }

    static string Numbers(string name, Game g, PostsBody[] bodies, PostsMarks marks, PostsEye eye, int who, float aspect, float mood, int n, bool film)
    {
        var s = new StringBuilder("{\"name\":\"" + name + "\",\"aspect\":" + Num(aspect));
        void Put(string key, IEnumerable<float> v) => s.Append(",\"" + key + "\":[" + string.Join(",", v.Select(Num)) + "]");
        var sun = film ? new PostsSun(PostsFilm.Light(n * Rules.Frame), aspect, PostsFilm.Disc) : new PostsSun(who, aspect);
        float[] view = Of(eye.View), picture = Times(Of(eye.Projection), view);
        Put("_PostsLook", view); Put("_PostsPicture", picture); Put("_PostsPlain", picture);
        Put("_PostsSunPicture", Times(Of(PostsSun.Projection), Of(sun.View))); Put("_PostsMap", Of(sun.ToMap)); Put("_PostsSun", Of(sun.Way)); Put("_PostsDisc", eye.At.y == 1.12f ? new[] { Mathf.Atan2(eye.Ahead.x, eye.Ahead.z) - 0.02f, 0.13f, 0.135f, 0f } : Of(sun.Disc));
        Put("_PostsRound", new[] { film ? PostsFilm.Round(eye, n * Rules.Frame) : 0f });
        Put("_PostsEye", Of(eye.At)); Put("_PostsAhead", Of(eye.Ahead)); Put("_PostsRight", Of(eye.Right * eye.Wide)); Put("_PostsUp", Of(eye.Up * eye.High));
        Put("_Stakes", PostsShapes.Stakes.SelectMany(v => Of(v)));
        Put("_Men", Enumerable.Range(0, 2).SelectMany(i => Of(new Vector4(g.Poses[i].At[0].x, g.Poses[i].At[0].z, g.Poses[i].Face.y, i == 0 ? 0.2f : -0.2f))));
        Put("_Rings", marks.Rings.SelectMany(v => Of(v)));
        Put("_PostsMood", new[] { mood, g.F[who].Health < 25f ? 1f - g.F[who].Health / 25f : 0f, 0f, 0f });
        Put("_PostsTime", new[] { n / 60f + 3f }); Put("_PostsLake", new[] { Rules.Water });
        for (int i = 0; i < 2; i++) { Put("bones" + i, bodies[i].Rows.SelectMany(v => Of(v))); Put("who" + i, new[] { i * 0.4f + 0.05f, g.F[i].SinceHurt < 0.5f ? 1f : 0f, 0f, 0f }); Put("lit" + i, Of(PostsMarks.Lit(g.F[i]))); Put("hooks" + i, Of(PostsMarks.Hooks(g.F[i]))); }
        Put("at", marks.At.SelectMany(v => new[] { v.x, v.y, v.z }));
        Put("color", marks.Colors.SelectMany(c => new[] { c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f }));
        Put("spot", marks.Spot.SelectMany(v => Of(v))); Put("more", marks.More.SelectMany(v => Of(v))); Put("corners", marks.Triangles.Select(t => (float)t));
        return s.Append('}').ToString();
    }

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);
}
