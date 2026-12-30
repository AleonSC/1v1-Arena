// Lets two bots race over the furniture of Small Wheels and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Wheels;
using Wheels.Sim;

static class Pictures
{
    static string into;

    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(into = args[1]);
        Resources.Folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/Resources"));
        Resources.Pictures = Read;
        Texture2D.whiteTexture.SetPixels32(new[] { new Color32(255, 255, 255, 255) });
        string[] fonts = { "Chango-Regular", "SedgwickAveDisplay-Regular", "PermanentMarker-Regular" };
        for (int i = 0; i < 3; i++) { string to = Path.Combine(into, "font" + (i > 0 ? (i + 1).ToString() : "") + ".ttf"); File.Copy(Path.Combine(Resources.Folder, "Fonts", fonts[i] + ".ttf"), to, true); WheelsType.Fonts[i] = new Letters(to); }
        Controls.OnPad = Environment.GetEnvironmentVariable("PAD") != null;
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        int who = int.Parse(args[4]), seed = int.Parse(args[5]);
        var g = new Game();
        var brains = new[] { new Brain(0.8f, seed), new Brain(0.8f, seed + 7) };
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var view = new WheelsView(new GameObject("Game").transform, g, who);
        var hud = new WheelsHud(who);
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");
        string after = null;
        int times = 0;
        float ended = 0f;
        void Frame(bool open = true)
        {
            view.Before(g);
            if (open)
            {
                g.Step(brains[0].Think(g, 0), brains[1].Think(g, 1));
                foreach (var m in g.Events) { view.Happen(m); hud.Happen(g, view, m); if (m.What.ToString() == after && m.Who == view.Watched) times++; }
                g.Events.Clear();
            }
            Time.deltaTime = Rules.Dt;
            Time.time = Time.unscaledTime = Time.time + Time.deltaTime;
            if (g.Over) ended += Rules.Dt;
            view.Draw(g, 1f, Rules.Dt);
            hud.Update(g, Rules.Dt);
        }
        void Picture(string name, bool open = true)
        {
            UI.Drawn.Clear();
            bool set = g.R[view.Watched].Crouch > 0f;
            hud.Draw(g, view, set ? new Vector2(0f, -0.9f) : Vector2.zero, set, open);
            WheelsPaint.Last.Dry();
            ref var r = ref g.R[view.Watched];
            Paper.Shoot(view.Camera, name, $"{g.Tick * Rules.Dt:F1} s {r.State} at {r.Pos.x:F0},{r.Pos.y:F1},{r.Pos.z:F0} {r.Speed:F0} m/s");
        }

        var wanted = args.Skip(6).ToList();
        if (wanted.Remove("ready")) { for (int i = 0; i < 60; i++) Frame(false); Picture("ready", false); }
        foreach (float at in wanted.Where(w => !w.Contains(':')).Select(float.Parse).OrderBy(w => w))
        {
            while (!g.Over && g.Tick * Rules.Dt < at) Frame();
            Picture(at.ToString());
        }
        foreach (string w in wanted.Where(w => w.Contains(':') && !w.StartsWith("over:")))
        {
            after = w.Split(':')[0]; times = 0;
            while (!g.Over && times < int.Parse(w.Split(':')[1])) Frame();
            for (int i = 0; i < 12; i++) Frame();
            Picture(w.Replace(':', '-'));
        }
        foreach (string w in wanted.Where(w => w.StartsWith("over:")))
        {
            while (!g.Over || ended < float.Parse(w.Split(':')[1])) Frame();
            Picture(w.Replace(':', '-'));
        }
        Paper.End("Small Wheels", true, 3);
    }

    static readonly System.Collections.Generic.Dictionary<string, Texture2D> read = new System.Collections.Generic.Dictionary<string, Texture2D>();

    /// <summary>A picture of the game, from the bottom up as Unity has them.</summary>
    static Texture2D Read(string path)
    {
        if (read.TryGetValue(path, out var known)) return known;
        string raw = Path.Combine(into, Path.GetFileName(path) + ".raw"), from = Path.Combine(Resources.Folder, path);
        var start = new System.Diagnostics.ProcessStartInfo("python3") { RedirectStandardOutput = true };
        foreach (string s in new[] { "-c", "import sys; from PIL import Image; p = Image.open(sys.argv[1]).convert('RGBA').transpose(Image.FLIP_TOP_BOTTOM); open(sys.argv[2], 'wb').write(p.tobytes()); print(p.width, p.height)", from + (File.Exists(from + ".jpg") ? ".jpg" : ".png"), raw }) start.ArgumentList.Add(s);
        using var run = System.Diagnostics.Process.Start(start);
        var size = run.StandardOutput.ReadToEnd().Split(' ').Select(int.Parse).ToArray();
        var all = File.ReadAllBytes(raw); File.Delete(raw);
        var px = new Color32[size[0] * size[1]];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(all[i * 4], all[i * 4 + 1], all[i * 4 + 2], all[i * 4 + 3]);
        var t = new Texture2D(size[0], size[1]) { name = Path.GetFileName(path) };
        t.SetPixels32(px);
        return read[path] = t;
    }
}
