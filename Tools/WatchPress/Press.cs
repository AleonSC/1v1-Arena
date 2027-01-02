// Lets two bots play a round and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Watch;
using Watch.Sim;

static class Pictures
{
    static string into;

    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(into = args[1]);
        Resources.Folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/Resources"));
        Resources.Pictures = Read;
        File.Copy(Path.Combine(Resources.Folder, "Fonts/SpecialElite-Regular.ttf"), Path.Combine(into, "font.ttf"), true);
        Letters.Load(Path.Combine(into, "font.ttf"));
        Screen.width = int.Parse(args[2]); Screen.height = int.Parse(args[3]);
        int who = int.Parse(args[4]), seed = int.Parse(args[5]), me = Math.Max(0, who);
        var world = new GameObject("Game").transform;
        new GameObject("Sun"); // Paper wants one
        var g = new Match(seed);
        if (Environment.GetEnvironmentVariable("WATCH_AT") is string place) { var p = place.Split(',').Select(int.Parse).ToArray(); g.At = p[0]; g.After = p[1]; }
        var script = Environment.GetEnvironmentVariable("WATCH_SCRIPT")?.Split(';').Select(s => s.Split(',').Select(b => { var q = b.Split(':', '-'); return (Down: q[0] == "down", From: float.Parse(q[1]), To: float.Parse(q[2])); }).ToList()).ToArray();
        var look = (Environment.GetEnvironmentVariable("WATCH_LOOK") ?? "0,0").Split(',').Select(float.Parse).ToArray();
        var brains = new[] { new Brain(0.7f, seed), new Brain(0.7f, seed + 7) };
        var view = new WatchView(world, g, who);
        var hud = new WatchHud(who);
        var counts = new Dictionary<string, int>();
        var wanted = args.Skip(6).Where(w => w != "ready").Select(w => { var more = w.Split('+'); var which = more[0].Split(':'); return (Name: w.Replace(':', '-'), What: which[0], Count: which.Length > 1 && which[0] != "over" ? int.Parse(which[1]) : 1, After: which[0] == "over" ? float.Parse(which[1]) : more.Length > 1 ? float.Parse(more[1]) : 0.05f); }).ToList();
        var due = new List<(string Name, float At)>();
        foreach (var w in wanted.ToList()) if (float.TryParse(w.What, out float at)) { due.Add((w.Name, at)); wanted.Remove(w); }
        float now = 0f;
        void Hear(string what) { counts[what] = counts.TryGetValue(what, out int n) ? n + 1 : 1; foreach (var w in wanted.Where(w => w.What == what && w.Count == counts[what]).ToList()) { due.Add((w.Name, now + w.After)); wanted.Remove(w); } }
        Stick Hand(int i) => script == null ? brains[i].Think(g, i) : new Stick { Down = script[i].Any(b => b.Down && now >= b.From && now < b.To) };
        void Frame(bool open)
        {
            if (open)
            {
                view.Before(g);
                var a = Hand(0); var b = Hand(1);
                g.Step(a, b);
                now += Rules.Frame;
                foreach (var e in g.Events) { view.Happen(g, e); hud.Happen(g, e); string what = e.Kind == Ev.Over ? "over" : e.Kind.ToString(); if (e.Kind == Ev.Over) Console.WriteLine($"over after {now:F1} s: {e.Who} {(End)e.N}"); Hear(what); if (e.Who == me) Hear("My" + what); }
                g.Events.Clear();
            }
            Time.deltaTime = Rules.Frame;
            Time.time = Time.unscaledTime = Time.time + Time.deltaTime;
            view.Draw(g, new Vector2(look[0], look[1]), 1f, open, Time.deltaTime);
            hud.Update(g, view, Time.deltaTime);
        }
        void Picture(string name, bool open = true)
        {
            UI.Drawn.Clear();
            hud.Draw(g, view, open);
            Paper.Shoot(view.Camera, name, $"{now:F1} s  at {g.At} after {g.After}  " + string.Join("  ", g.P.Select(p => $"head {p.Head:F1} pins {p.Pins + p.Pin:F1}")), view.Camera.GetComponent<WatchFilm>());
        }
        if (args.Contains("ready")) { for (int i = 0; i < 20; i++) Frame(false); Picture("ready", false); }
        while (now < 60f && due.Count + wanted.Count > 0)
        {
            Frame(true);
            foreach (var d in due.Where(d => d.At <= now).ToList()) { due.Remove(d); Picture(d.Name); }
        }
        Paper.End("You Watch It", true);
    }

    static Texture2D Read(string path)
    {
        string from = new[] { ".png", ".jpg" }.Select(e => Path.Combine(Resources.Folder, path + e)).FirstOrDefault(File.Exists), raw = Path.Combine(into, Path.GetFileName(path) + ".raw");
        if (from == null) { Console.WriteLine("missing: " + path); var none = new Texture2D(1, 1) { name = path }; none.SetPixels32(new Color32[1]); return none; }
        var start = new System.Diagnostics.ProcessStartInfo("python3") { RedirectStandardOutput = true };
        foreach (string s in new[] { "-c", "import sys; from PIL import Image; p = Image.open(sys.argv[1]).convert('RGBA').transpose(Image.FLIP_TOP_BOTTOM); open(sys.argv[2], 'wb').write(p.tobytes()); print(p.width, p.height)", from, raw }) start.ArgumentList.Add(s);
        using var run = System.Diagnostics.Process.Start(start);
        var size = run.StandardOutput.ReadToEnd().Split(' ').Select(int.Parse).ToArray();
        var all = File.ReadAllBytes(raw); File.Delete(raw);
        var px = new Color32[size[0] * size[1]];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(all[i * 4], all[i * 4 + 1], all[i * 4 + 2], all[i * 4 + 3]);
        var t = new Texture2D(size[0], size[1]) { name = Path.GetFileName(path), filterMode = FilterMode.Trilinear };
        t.SetPixels32(px);
        return t;
    }
}
