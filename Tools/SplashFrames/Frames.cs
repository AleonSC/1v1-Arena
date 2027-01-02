// Pictures of Splash Page without Unity: the game's own rules, bot and drawing, and a renderer that does what Splash.shader does
// (parts by depth, then what lies exactly on its part, dots and all).
//
//     dotnet run -c Release --project Tools/SplashFrames -- out                  a sheet for every move, and the end of a round
//     dotnet run -c Release --project Tools/SplashFrames -- out film 300 600 2   every 2nd step of a fight between two bots
//     ... poses                                                                  every key drawing of both
//     ... menu                                                                   the game's pictures for the menu, see Art/SplashPage/menu.py
//     ... close                                                                  both of them and their faces, large
//     ... time                                                                   how much there is to draw, and how long it takes to
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using Splash;
using Splash.Sim;
using UnityEngine;

namespace UnityEngine
{
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
}

static class Frames
{
    static string dir;
    static int Wide = 1280, Fine = 2; // so many samples each way for every pixel
    static float Aspect => Wide / (Wide * 9f / 16f);

    static void Main(string[] args)
    {
        dir = args.Length > 0 ? args[0] : "out";
        Directory.CreateDirectory(dir);
        string root = AppContext.BaseDirectory;
        while (!Directory.Exists(System.IO.Path.Combine(root, "Assets"))) root = System.IO.Path.GetDirectoryName(root);
        Glyph.Load(File.ReadAllBytes(System.IO.Path.Combine(root, "Assets/Resources/SplashPage/Letters.bytes")));
        string what = args.Length > 1 ? args[1] : "moves";
        if (what == "film") Film(int.Parse(args[2]), int.Parse(args[3]), int.Parse(args[4]));
        else if (what == "poses") Poses();
        else if (what == "close") Close();
        else if (what == "time") Time();
        else if (what == "menu") Menu();
        else Moves(args.Length > 2 ? args[2] : "");
    }

    static Scene Show(Page page, Game g) => new Scene(page);

    // ---------------------------------------------------------------- moves

    static void Moves(string only)
    {
        var jobs = new List<(string, Scene)>();
        void Run(string name, int by, float gap, Func<int, int> keys, Func<int, int> other, int[] at, Action<Game> set = null)
        {
            if (only != "" && !name.StartsWith(only)) return;
            var g = new Game(); var page = new Page { Me = 0 }; page.Names[0] = "Player 1"; page.Names[1] = "Bot";
            g.P[0].X = -gap / 2f; g.P[1].X = gap / 2f; g.P[0].Meter = g.P[1].Meter = 300f; set?.Invoke(g);
            page.Reset(g);
            int told = 0;
            for (int t = 0; t <= at[at.Length - 1]; t++)
            {
                page.Before(g);
                if (by == 0) g.Step(keys(t), other(t)); else g.Step(other(t), keys(t));
                for (; told < g.Moments.Count; told++) page.Happen(g, g.Moments[told]);
                page.Draw(g, 1f, Rules.Frame, 1280f / 720f);
                if (Array.IndexOf(at, t) >= 0) jobs.Add(($"{name}-{t:000}", new Scene(page)));
            }
        }
        int Tap(int t, int at, int key) => t >= at && t < at + 4 ? key : 0;
        Func<int, int> none = t => 0;
        Run("hail", 0, 480, t => t > 20 && t < 90 ? Keys.Hail : 0, none, new[] { 10, 24, 29, 36, 45, 58, 78, 82, 95 });
        Run("crescent", 0, 460, t => Tap(t, 20, Keys.Crescent), none, new[] { 23, 32, 35, 38, 50, 56, 66 });
        Run("riser", 0, 380, t => Tap(t, 20, Keys.Riser), none, new[] { 28, 32, 36, 48, 58, 72, 90, 100 });
        Run("vanish", 0, 420, t => Tap(t, 20, Keys.Vanish), none, new[] { 26, 32, 45, 50, 53, 66, 80, 95 });
        Run("splash", 0, 600, t => Tap(t, 20, Keys.Splash), none, new[] { 28, 40, 56, 80, 97, 103, 106, 112, 126, 140, 170 });
        Run("asplash", 1, 600, t => Tap(t, 20, Keys.Splash), none, new[] { 28, 60, 90, 104, 110, 128 });
        Run("gozu", 1, 420, t => Tap(t, 20, Keys.Crescent) | Tap(t, 40, Keys.Riser), none, new[] { 10, 30, 37, 60, 70, 84 });
        Run("drop", 0, 330, t => Tap(t, 10, Keys.Up | Keys.Right) | Tap(t, 26, Keys.Crescent), none, new[] { 14, 28, 36, 44, 56 });
        Run("recover", 1, 360, t => Tap(t, 20, Keys.Riser), t => Tap(t, 84, Keys.Dash | Keys.Left), new[] { 44, 78, 84, 87, 89, 91, 93, 95, 98, 102, 110, 125 });
        Run("block", 0, 420, t => Tap(t, 40, Keys.Crescent), t => t > 20 && t < 90 ? Keys.Down : 0, new[] { 36, 56, 60, 70 });
        Run("sharp", 0, 420, t => Tap(t, 40, Keys.Crescent), t => t > 50 && t < 90 ? Keys.Down : 0, new[] { 56, 60, 70 });
        Run("walk", 0, 900, t => Keys.Right, t => t > 20 ? Keys.Left : 0, new[] { 8, 16, 24, 32, 40, 48 });
        Run("dash", 0, 900, t => Keys.Right | Tap(t, 6, Keys.Dash), t => Tap(t, 10, Keys.Dash) | Keys.Right, new[] { 9, 14, 18, 26 });
        Run("wall", 0, 460, t => Tap(t, 20, Keys.Crescent), none, new[] { 10, 38, 60 }, g => { g.P[0].X = 540; g.P[1].X = 1000; });
        Run("won", 0, 460, t => Tap(t, 20, Keys.Crescent), none, new[] { 36, 40, 70, 90, 130, 190 }, g => g.P[1].Hp = 60);
        Run("lost", 1, 460, t => Tap(t, 20, Keys.Crescent), none, new[] { 40, 80, 190 }, g => g.P[0].Hp = 60);
        Save(jobs);
    }

    /// <summary>Moments without anything over them.</summary>
    static void Menu()
    {
        var jobs = new List<(string, Scene)>();
        void At(int n, float gap, int by, int key, int when)
        {
            var g = new Game(); var page = new Page { Bare = true };
            g.P[0].X = -gap / 2f; g.P[1].X = gap / 2f; g.P[0].Meter = g.P[1].Meter = 300f; page.Reset(g);
            for (int t = 0, told = 0; t <= when; t++)
            {
                page.Before(g);
                int k = t >= 30 && t < 34 ? key : 0;
                g.Step(by == 0 ? k : 0, by == 1 ? k : 0);
                for (; told < g.Moments.Count; told++) page.Happen(g, g.Moments[told]);
                page.Draw(g, 1f, Rules.Frame, 1280f / 720f);
            }
            jobs.Add(("menu" + n, new Scene(page)));
        }
        At(0, 400f, 0, 0, 24);
        At(1, 400f, 0, Keys.Crescent, 46);
        At(2, 400f, 0, Keys.Splash, 91);
        At(3, 400f, 0, Keys.Splash, 120);
        Fine = 3; Save(jobs);
    }

    static void Film(int from, int to, int every)
    {
        var g = new Game(); var page = new Page(); Brain a = new Brain(0.9f, 3), b = new Brain(0.8f, 8); page.Reset(g);
        var jobs = new List<(string, Scene)>();
        int told = 0;
        for (int t = 0; t < to; t++)
        {
            page.Before(g);
            g.Step(a.Think(g, 0), b.Think(g, 1));
            for (; told < g.Moments.Count; told++) { page.Happen(g, g.Moments[told]); if (g.Moments[told].Kind == Ev.Cut || g.Moments[told].Kind == Ev.Won) Console.WriteLine($"step {t}: {g.Moments[told].Kind}"); }
            page.Draw(g, 1f, Rules.Frame, 1280f / 720f);
            if (t >= from && (t - from) % every == 0) jobs.Add(($"film-{(t - from) / every:0000}", new Scene(page)));
            if (jobs.Count >= 24) { Save(jobs); jobs.Clear(); }
        }
        Save(jobs);
    }

    static void Poses()
    {
        var all = new List<Pose>(); var names = new List<string>();
        foreach (var f in typeof(Pose).GetFields()) if (f.IsStatic && f.GetValue(null) is Pose p) { all.Add(p); names.Add(f.Name); }
        for (int who = 0; who < 2; who++)
        {
            var s = new Sheet(60f, 50f, 9000); var figure = new Figure(); int n = 0;
            var list = new List<Pose>(all); var called = new List<string>(names); list.Insert(0, Pose.Idle[who][0]); called.Insert(0, "Idle");
            s.Box(0, 0, 2560, 1440, Look.P);
            foreach (var p in list)
            {
                float x = 160 + n % 9 * 280, y = 330 + n / 9 * 350;
                s.Save(); s.Move(x, y); s.Size(.66f, .66f); figure.Draw(s, Look.Page, who, p, 0, 0, 1, Vector2.zero); s.Restore();
                s.Text(called[n], x, y + 22, 16, 0, Look.K); n++;
            }
            Png($"poses-{who}", new Scene(s, 2560, 1440), 2560, 1440);
        }
    }

    static void Close()
    {
        for (int who = 0; who < 2; who++)
        {
            var s = new Sheet(60f, 50f, 9000); var figure = new Figure();
            s.Box(0, 0, 2560, 1440, Look.P);
            var some = new[] { Pose.Idle[who][0], Pose.JabN, Pose.Guard };
            for (int i = 0; i < some.Length; i++) { s.Save(); s.Move(330 + i * 620, 900); s.Size(1.9f, 1.9f); figure.Draw(s, Look.Page, who, some[i], 0, 0, 1, Vector2.zero); s.Restore(); }
            for (int i = 0; i < 4; i++) { s.Save(); s.Move(260 + i * 480, 1390); s.Size(3f, 3f); figure.Head(s, Look.Page, who, (Face)i, 1.8f); s.Restore(); }
            for (int i = 0; i < 2; i++) { s.Save(); s.Move(2250, 1090 + i * 220); figure.Fist(s, Look.Page, i == 0 ? who : 1 - who, 6f); s.Restore(); }
            figure.Draw(s, Look.Flash, who, Pose.Kick, 2150, 900, 1, Vector2.zero);
            Png($"close-{who}", new Scene(s, 2560, 1440), 2560, 1440);
        }
    }

    static void Time()
    {
        var g = new Game(); var page = new Page(); Brain a = new Brain(1f, 3), b = new Brain(1f, 8); page.Reset(g);
        int off = 0, seen = 0; int told = 0, most = 0; double slowest = 0, sum = 0; long all = 0; const int N = 3000;
        long heap = 0;
        for (int t = 0; t < N; t++)
        {
            page.Before(g);
            if (g.Over) { g = new Game(); told = 0; page.Reset(g); }
            g.Step(a.Think(g, 0), b.Think(g, 1));
            if (t == 600) heap = GC.GetAllocatedBytesForCurrentThread();
            var w = Stopwatch.StartNew();
            for (; told < g.Moments.Count; told++) page.Happen(g, g.Moments[told]);
            page.Draw(g, 1f, Rules.Frame, 1280f / 720f);
            double ms = w.Elapsed.TotalMilliseconds;
            page.View(1f, out var at, out float size, out _);
            foreach (var p in g.P) { if (p.Gone) continue; seen++; float x = at.x + p.X * size, y = at.y + (p.Y - 180f) * size; if (x < 40f || x > page.W - 40f || y < 40f || y > Page.H - 40f) off++; }
            if (t < 600) continue;
            sum += ms; slowest = Math.Max(slowest, ms); all += page.Sheet.Count; most = Math.Max(most, page.Sheet.Count);
        }
        Console.WriteLine($"{all / (N - 600)} corners a frame, {most} at most; {sum / (N - 600):0.00} ms, {slowest:0.0} at most; {(GC.GetAllocatedBytesForCurrentThread() - heap) / (N - 600)} bytes of garbage a frame");
        Console.WriteLine($"somebody's middle is off the page, or nearly: {100f * off / seen:0.0} % of the time");
        foreach (var l in Place.Draw(100f)) Console.WriteLine($"layer: {l.Sheet.Count} corners");
        Console.WriteLine($"sky: {Place.Sky(100f, 1280f).Count}");
    }

    static void Save(List<(string Name, Scene Scene)> jobs)
    {
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) }, j => Png(j.Name, j.Scene, Wide, Wide * 9 / 16));
        Console.WriteLine(jobs.Count + " pictures");
    }

    // ---------------------------------------------------------------- the renderer

    sealed class Copy
    {
        public Vector3[] V, D; public Color32[] C; public int[] Solid, Inside;
        public Copy(Sheet s)
        {
            V = s.Verts.AsSpan(0, s.Count).ToArray(); D = s.Dots.AsSpan(0, s.Count).ToArray(); C = s.Cols.AsSpan(0, s.Count).ToArray();
            Solid = s.Solid.AsSpan(0, s.SolidCount).ToArray(); Inside = s.Inside.AsSpan(0, s.InsideCount).ToArray();
        }
    }
    static readonly Lazy<Place.Layer[]> layers = new Lazy<Place.Layer[]>(() => Place.Draw(94f));
    static readonly Lazy<Copy> sky = new Lazy<Copy>(() => new Copy(Place.Sky(100f, 1280f)));
    static readonly Lazy<Copy[]> behind = new Lazy<Copy[]>(() => Array.ConvertAll(layers.Value, l => new Copy(l.Sheet)));

    /// <summary>All there is to see in one frame.</summary>
    sealed class Scene
    {
        public readonly List<(Copy What, Vector2 At, float Size, float Turn)> All = new List<(Copy, Vector2, float, float)>();
        public readonly float W, H;
        public Scene(Sheet s, float w, float h) { W = w; H = h; All.Add((new Copy(s), Vector2.zero, 1f, 0f)); }
        public Scene(Page p)
        {
            W = p.W; H = Page.H;
            if (!p.Flashing)
            {
                All.Add((sky.Value, Vector2.zero, 1f, 0f));
                for (int i = 0; i < layers.Value.Length; i++)
                {
                    var l = layers.Value[i];
                    p.View(l.Moves, out var at, out float size, out float turn);
                    int first = Mathf.FloorToInt((p.Cam.x * l.Moves - W / 2f / size - 60f) / Place.Tile), last = Mathf.FloorToInt((p.Cam.x * l.Moves + W / 2f / size + 60f) / Place.Tile);
                    for (int k = first; k <= last; k++)
                    {
                        float x = k * Place.Tile * size, y = l.Y * size, c = Mathf.Cos(turn * Mathf.Deg2Rad), s = Mathf.Sin(turn * Mathf.Deg2Rad);
                        All.Add((behind.Value[i], at + new Vector2(x * c - y * s, x * s + y * c), size, turn));
                    }
                }
            }
            All.Add((new Copy(p.Sheet), Vector2.zero, 1f, 0f));
        }
    }

    static void Png(string name, Scene scene, int wide, int high)
    {
        int w = wide * Fine, h = high * Fine; float k = w / scene.W;
        var depth = new float[w * h]; var col = new float[w * h * 3];
        Array.Fill(depth, 1e9f);
        for (int pass = 0; pass < 2; pass++)
            foreach (var (m, at, size, turn) in scene.All)
            {
                var tris = pass == 0 ? m.Solid : m.Inside;
                float c = Mathf.Cos(turn * Mathf.Deg2Rad) * size * k, s = Mathf.Sin(turn * Mathf.Deg2Rad) * size * k;
                Vector2 P(int i) => new Vector2(at.x * k + m.V[i].x * c - m.V[i].y * s, at.y * k + m.V[i].x * s + m.V[i].y * c);
                for (int t = 0; t < tris.Length; t += 3)
                {
                    int ia = tris[t], ib = tris[t + 1], ic = tris[t + 2];
                    Vector2 a = P(ia), b = P(ib), d = P(ic);
                    float area = (b.x - a.x) * (d.y - a.y) - (b.y - a.y) * (d.x - a.x);
                    if (Mathf.Abs(area) < 1e-4f) continue;
                    int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, d.x)))), x1 = Mathf.Min(w - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, d.x))));
                    int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, d.y)))), y1 = Mathf.Min(h - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, d.y))));
                    if (x0 > x1 || y0 > y1) continue;
                    float z = m.V[ia].z, inv = 1f / area; Color32 f = m.C[ia];
                    Vector3 da = m.D[ia], db = m.D[ib], dc = m.D[ic];
                    Vector3 ddx = ((db - da) * (d.y - a.y) - (dc - da) * (b.y - a.y)) * inv, ddy = ((dc - da) * (b.x - a.x) - (db - da) * (d.x - a.x)) * inv;
                    bool dots = da.z > .001f || db.z > .001f || dc.z > .001f;
                    float soft = .7f * Mathf.Max(new Vector2(ddx.x, ddx.y).magnitude, new Vector2(ddy.x, ddy.y).magnitude), even = Mathf.Clamp01(soft * 3.2f / Fine - 1f);
                    float cr = f.r / 255f, cg = f.g / 255f, cb = f.b / 255f; bool light = cr + cg + cb > 1.5f;
                    float or = light ? .055f : .969f, og = light ? .051f : .969f, ob = light ? .063f : .957f, going = f.a > 254 ? 1f : .52f * Mathf.Sqrt(f.a / 255f);
                    for (int y = y0; y <= y1; y++)
                    {
                        float py = y + .5f;
                        for (int x = x0; x <= x1; x++)
                        {
                            float px = x + .5f;
                            float u = ((px - a.x) * (d.y - a.y) - (py - a.y) * (d.x - a.x)) * inv, v = ((b.x - a.x) * (py - a.y) - (b.y - a.y) * (px - a.x)) * inv;
                            if (u < 0f || v < 0f || u + v > 1f) continue;
                            int at1 = y * w + x;
                            if (pass == 0 ? z > depth[at1] : z != depth[at1]) continue;
                            float mix = 0f;
                            if (dots || f.a < 255)
                            {
                                float qx = da.x + ddx.x * (px - a.x) + ddy.x * (py - a.y), qy = da.y + ddx.y * (px - a.x) + ddy.y * (py - a.y), r = da.z + ddx.z * (px - a.x) + ddy.z * (py - a.y);
                                qx = Mathf.Abs(qx - Mathf.Floor(qx) - .5f); qy = Mathf.Abs(qy - Mathf.Floor(qy) - .5f);
                                float far = Mathf.Min(Mathf.Sqrt(qx * qx + qy * qy), Mathf.Sqrt((.5f - qx) * (.5f - qx) + (.5f - qy) * (.5f - qy)));
                                if (f.a < 255 && far > going) continue;
                                if (r > .001f) mix = Mathf.Lerp(Mathf.Clamp01((r - far) / Mathf.Max(soft, 1e-4f) + .5f), Mathf.Min(1f, 6.2832f * r * r), even);
                            }
                            depth[at1] = z;
                            col[at1 * 3] = cr + (or - cr) * mix; col[at1 * 3 + 1] = cg + (og - cg) * mix; col[at1 * 3 + 2] = cb + (ob - cb) * mix;
                        }
                    }
                }
            }
        var raw = new byte[(wide * 3 + 1) * high];
        for (int y = 0; y < high; y++)
            for (int x = 0; x < wide; x++)
                for (int c = 0; c < 3; c++)
                {
                    float sum = 0f;
                    for (int j = 0; j < Fine; j++) for (int i = 0; i < Fine; i++) { float v = col[((y * Fine + j) * w + x * Fine + i) * 3 + c]; sum += v * v; }
                    raw[y * (wide * 3 + 1) + 1 + x * 3 + c] = (byte)(Mathf.Sqrt(sum / (Fine * Fine)) * 255f + .5f);
                }
        using var file = File.Create(System.IO.Path.Combine(dir, name + ".png"));
        file.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        void Chunk(string type, byte[] data)
        {
            var b = new byte[data.Length + 4]; System.Text.Encoding.ASCII.GetBytes(type).CopyTo(b, 0); data.CopyTo(b, 4);
            file.Write(Big(data.Length)); file.Write(b); uint crc = 0xffffffff;
            foreach (byte q in b) { crc ^= q; for (int i = 0; i < 8; i++) crc = (crc & 1) != 0 ? crc >> 1 ^ 0xedb88320 : crc >> 1; }
            file.Write(Big((int)~crc));
        }
        byte[] Big(int v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
        var head = new List<byte>(); head.AddRange(Big(wide)); head.AddRange(Big(high)); head.AddRange(new byte[] { 8, 2, 0, 0, 0 });
        Chunk("IHDR", head.ToArray());
        var packed = new MemoryStream(); using (var z = new ZLibStream(packed, CompressionLevel.Fastest, true)) z.Write(raw);
        Chunk("IDAT", packed.ToArray()); Chunk("IEND", Array.Empty<byte>());
    }
}
