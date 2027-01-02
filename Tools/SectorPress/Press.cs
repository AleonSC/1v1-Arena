// Lets two bots play Double Time and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.IO;
using System.Linq;
using Sector;
using Sector.Sim;
using UnityEngine;

static class Pictures
{
    static float Asked(string name, float other) => float.TryParse(Environment.GetEnvironmentVariable(name), out float v) ? v : other;

    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(args[1]);
        Resources.Folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/Resources"));
        Resources.Pictures = path => Read(path, args[1]);
        File.Copy(Path.Combine(Resources.Folder, "Fonts/Tektur-ExtraBold.ttf"), Path.Combine(args[1], "font.ttf"), true);
        Screen.width = int.Parse(args[2]); Screen.height = int.Parse(args[3]);
        int who = int.Parse(args[4]), seed = int.Parse(args[5]), eyes = Math.Max(0, who);
        float skill = Asked("SKILL", 0.8f), clumsy = Asked("CLUMSY", 0f);
        var world = new GameObject("Game").transform;
        var g = new Match(seed);
        var brains = new[] { new Brain(skill, seed), new Brain(skill, seed + 7) };
        var dice = new System.Random(seed);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var view = new SectorView(world, g, who);
        var hud = new SectorHud(who);
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");
        string after = null; int times = 0, frames = 0;
        clock.Restart();
        float still = 0f;
        Stick Think(int p)
        {
            var s = brains[p].Think(g, p);
            if (p != eyes) return s;
            if ((still -= Rules.Dt) <= 0f && s.Any && dice.NextDouble() < clumsy) still = 0.24f; // long enough to miss that one
            return still > 0f ? default : s;
        }
        void Frame(bool open = true)
        {
            for (int i = 0; open && i < 2; i++)
            {
                view.Before(g);
                g.Step(Think(0), Think(1));
                foreach (var m in g.Events) { view.Happen(g, m); hud.Happen(m); if (m.Kind.ToString() == after && m.Who == eyes) times++; }
                g.Events.Clear();
            }
            Time.deltaTime = 2f * Rules.Dt; Time.time = Time.unscaledTime = Time.time + Time.deltaTime;
            view.Draw(g, 1f, open, Time.deltaTime);
            hud.Update(g, open, Time.deltaTime);
            frames++;
        }
        void Picture(string name, bool open = true)
        {
            UI.Drawn.Clear();
            hud.Draw(g, view, open);
            Paper.Shoot(view.Camera, name, $"{g.Time:F1} s  " + string.Join("  ", g.P.Select(p => $"{p.Phase} {p.At:F0} m {p.Going:F0} m/s, speed {Rules.Tier(p.Speed)}, charge {p.Charge}")));
        }

        var wanted = args.Skip(6).ToList();
        if (wanted.Remove("menu")) // for Art/DoubleTime/menu.py: a moment before a shot, without the rings, and where the target is
        {
            while (true)
            {
                Frame();
                ref var me = ref g.P[eyes]; if (me.Phase != Phase.Run || g.Time < Asked("FROM", 8f)) continue;
                int n = me.First; while (me.Is(n)) n++;
                if (!g.Find(me, n, out var note) || Match.Until(me, note) > 0.03f) continue;
                foreach (var o in GameObject.All.Where(o => o.name == "When")) o.SetActive(false);
                var p = view.Seen(view.Target(g)); Console.WriteLine($"target {p.x:F4} {p.y:F4}"); Picture("menu"); break;
            }
        }
        if (wanted.Remove("ready")) { for (int i = 0; i < 60; i++) Frame(false); Picture("ready", false); }
        foreach (float at in wanted.Where(w => !w.Contains(':')).Select(float.Parse).OrderBy(w => w))
        {
            while (!g.Over && g.Time < at) Frame();
            Picture(at.ToString());
        }
        foreach (string w in wanted.Where(w => w.Contains(':') && !w.StartsWith("over:")))
        {
            var part = w.Split(':', '+'); after = part[0]; times = 0;
            while (!g.Over && times < int.Parse(part[1])) Frame();
            for (float t = part.Length > 2 ? float.Parse(part[2]) : 0.05f; t > 0f; t -= 1f / 60f) Frame();
            Picture(w.Replace(':', '-'));
        }
        after = null;
        foreach (string w in wanted.Where(w => w.StartsWith("over:")))
        {
            while (!g.Over || g.Since < float.Parse(w.Split(':')[1])) Frame();
            Picture(w.Replace(':', '-'));
        }
        Console.WriteLine($"{clock.ElapsedMilliseconds / (float)frames:F2} ms a frame");
        Paper.End("Double Time", true);
    }

    static Texture2D Read(string path, string into)
    {
        string raw = Path.Combine(into, Path.GetFileName(path) + ".raw"), from = Path.Combine(Resources.Folder, path + ".png");
        var start = new System.Diagnostics.ProcessStartInfo("python3") { RedirectStandardOutput = true };
        foreach (string s in new[] { "-c", "import sys; from PIL import Image; p = Image.open(sys.argv[1]).convert('RGBA').transpose(Image.FLIP_TOP_BOTTOM); open(sys.argv[2], 'wb').write(p.tobytes()); print(p.width, p.height)", from, raw }) start.ArgumentList.Add(s);
        using var run = System.Diagnostics.Process.Start(start);
        var size = run.StandardOutput.ReadToEnd().Split(' ').Select(int.Parse).ToArray();
        var all = File.ReadAllBytes(raw); File.Delete(raw);
        var px = new Color32[size[0] * size[1]];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(all[i * 4], all[i * 4 + 1], all[i * 4 + 2], 255);
        var t = new Texture2D(size[0], size[1]) { name = Path.GetFileName(path) };
        t.SetPixels32(px);
        return t;
    }
}
