using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Doodle;
using Doodle.Sim;
using UnityEngine;

/// <summary>
/// DoodlePress play folder seed seconds seconds ...   what the screen looks like at those moments, with two bots
/// DoodlePress menu folder                            the three layers of the menu's picture
/// Every picture is a .rgba file: width and height as two ints, and then the bytes. press.py makes them into .png.
/// </summary>
static class Press
{
    const int Fine = 3; // each way, for smooth edges

    static void Main(string[] a)
    {
        Directory.CreateDirectory(a[1]);
        if (a[0] == "menu") Menu(a[1]); else Play(a[1], int.Parse(a[2]), Array.ConvertAll(a[3..], float.Parse));
    }

    static void Play(string to, int seed, float[] at)
    {
        var g = new Game(seed);
        var ink = new Ink();
        var art = new DoodleArt(ink);
        art.Reset(g);
        Brain red = new Brain(1f, seed), blue = new Brain(1f, seed + 9);
        int next = 0;
        for (int i = 0; next < at.Length && i < 60 * 200; i++)
        {
            art.Before(g);
            g.Step(red.Think(g, 0), blue.Think(g, 1));
            foreach (var e in g.Events) art.Hear(g, e);
            g.Events.Clear();
            art.Advance(Rules.Frame);
            if (i < at[next] * 60f) continue;
            art.Draw(g);
            Save(Path.Combine(to, "play" + next + ".rgba"), ink, 1600, 900, art.Half.y, art.Up);
            Console.WriteLine($"{at[next]} s: {g.Now}, sheet {g.Page}, {g.Best:0.00} of it, {g.Strokes.Count} strokes, {ink.Count / 3} triangles");
            next++;
        }
    }

    static List<Vector2> Line(params float[] v)
    {
        var p = new List<Vector2>();
        for (int i = 0; i + 3 < v.Length; i += 2)
        {
            Vector2 x = new Vector2(v[i], v[i + 1]), y = new Vector2(v[i + 2], v[i + 3]);
            int n = Mathf.CeilToInt(Vector2.Distance(x, y) / 5f);
            for (int k = 0; k < n; k++) p.Add(Vector2.Lerp(x, y, k / (float)n));
        }
        return p;
    }

    /// <summary>A sheet with something of everything on it, somebody who runs for it, and the pencil, each by itself.</summary>
    static void Menu(string to)
    {
        int seed = 1;
        while (Sheet.Pile(seed)[0] != 0) seed++;
        var g = new Game(seed) { Pos = new Vector2(556f, 372f), Speed = new Vector2(140f, -30f), Pen = new Vector2(622f, 338f), Lead = 60f, Draft = new List<Vector2>() };
        var ring = new List<Vector2>();
        for (int i = 0; i < 40; i++) ring.Add(new Vector2(668f + Mathf.Cos(i / 40f * 6.283f) * 30f, 398f + Mathf.Sin(i / 40f * 6.283f) * 22f));
        g.Strokes.Add(new Stroke { Kind = Kind.Hole, Age = 2f, Points = ring });
        g.Strokes.Add(new Stroke { Kind = Kind.Wall, Age = 2f, Points = Line(610, 262, 617, 290, 614, 315, 622, 338) });
        g.Strokes.Add(new Stroke { Kind = Kind.Mud, Age = 2f, Points = Line(500, 262, 550, 266, 503, 272, 553, 278, 505, 284, 555, 290) });
        var ink = new Ink();
        var art = new DoodleArt(ink);
        art.Reset(g); art.Advance(0.12f);
        void Layer(int n) => Save(Path.Combine(to, "Menu" + n + ".rgba"), ink, 1024, 820, 100f, -14f, 98f);
        art.Empty(g); Layer(0);
        art.Alone(g, false); Layer(1);
        art.Alone(g, true); Layer(2);
    }

    /// <summary>half: how much of the sheet fits above and below the middle. up: how far above the middle of the sheet that is.</summary>
    static void Save(string path, Ink ink, int w, int h, float half, float up, float right = 0f)
    {
        int W = w * Fine, H = h * Fine;
        var all = new float[W * H * 4];
        float size = H / 2f / half;
        Vector2 On(Vector3 p) => new Vector2(W / 2f + (p.x - right) * size, H / 2f - (p.y - up) * size);
        Parallel.For(0, 16, part =>
        {
            int top = H * part / 16, end = H * (part + 1) / 16;
            for (int i = 0; i + 2 < ink.Count; i += 3)
            {
                Ink.Corner ka = ink.Corners[i], kb = ink.Corners[i + 1], kc = ink.Corners[i + 2];
                Vector2 a = On(ka.At), b = On(kb.At), c = On(kc.At);
                float whole = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                if (Mathf.Abs(whole) < 1e-6f) continue;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)))), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
                int y0 = Mathf.Max(top, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)))), y1 = Mathf.Min(end - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = x + 0.4871f, py = y + 0.5133f;
                        float u = ((b.x - px) * (c.y - py) - (b.y - py) * (c.x - px)) / whole, v = ((c.x - px) * (a.y - py) - (c.y - py) * (a.x - px)) / whole, t = 1f - u - v;
                        if (u < 0f || v < 0f || t < 0f) continue;
                        var tint = ka.Tint * u + kb.Tint * v + kc.Tint * t;
                        int o = (y * W + x) * 4;
                        float stay = 1f - tint.w;
                        all[o] = all[o] * stay + tint.x * tint.w; all[o + 1] = all[o + 1] * stay + tint.y * tint.w; all[o + 2] = all[o + 2] * stay + tint.z * tint.w; all[o + 3] = all[o + 3] * stay + tint.w;
                    }
            }
        });
        var bytes = new byte[8 + w * h * 4];
        BitConverter.GetBytes(w).CopyTo(bytes, 0); BitConverter.GetBytes(h).CopyTo(bytes, 4);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var sum = new float[4];
                for (int j = 0; j < Fine; j++) for (int i = 0; i < Fine; i++) for (int k = 0; k < 4; k++) sum[k] += all[((y * Fine + j) * W + x * Fine + i) * 4 + k];
                float alpha = sum[3] / (Fine * Fine);
                for (int k = 0; k < 3; k++) bytes[8 + (y * w + x) * 4 + k] = (byte)(Mathf.Clamp01(sum[3] > 0f ? sum[k] / sum[3] : 0f) * 255f + 0.5f);
                bytes[8 + (y * w + x) * 4 + 3] = (byte)(Mathf.Clamp01(alpha) * 255f + 0.5f);
            }
        File.WriteAllBytes(path, bytes);
    }
}
