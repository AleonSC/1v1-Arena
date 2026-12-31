// Lets two bots shop and run and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dibs;
using Dibs.Sim;
using UnityEngine;

static class Pictures
{
    static string into;
    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(args[1]);
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        int me = int.Parse(args[4]), seed = int.Parse(args[5]);
        float skill = float.Parse(args[6]);
        Resources.Folder = Path.Combine(Environment.CurrentDirectory, "Assets/Resources");
        into = args[1]; Resources.Pictures = Read;
        if (args[7] == "sounds") { Sounds(args[1]); Paper.End("Shotgun"); return; }
        string[] fonts = { "Anton-Regular", "Outfit-SemiBold" };
        for (int i = 0; i < 2; i++)
        {
            string file = Path.Combine(args[1], i == 0 ? "font.ttf" : "font2.ttf");
            File.Copy(Path.Combine(Resources.Folder, "Fonts/" + fonts[i] + ".ttf"), file, true);
            Letters.Both[i] = new Letters(file);
        }
        var give = Environment.GetEnvironmentVariable("GIVE")?.Split(',');
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var g = new Game(seed);
        var brains = new[] { new Brain(skill, 3), new Brain(skill, 4) };
        var view = new DibsView(new GameObject("Game").transform);
        var hud = new DibsHud();
        view.Reset(g); hud.Reset(g);
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");

        var wanted = args.Skip(7).Select(w =>
        {
            var more = w.Split('+'); var which = more[0].Split(':');
            return (Name: w.Replace(':', '-'), What: which[0], Count: which.Length > 1 ? int.Parse(which[1]) : 1, After: more.Length > 1 ? float.Parse(more[1]) : 0f, IsTime: float.TryParse(which[0], out float t), Time: t);
        }).ToList();
        if (args[7].StartsWith("stage")) { foreach (var w in wanted) Stage(w.Name, view, hud); Paper.End("Shotgun", fonts: 2); return; }
        var due = wanted.Where(w => w.IsTime).Select(w => (w.Name, At: w.Time)).ToList();
        var counts = new Dictionary<string, int>();
        float now = 0f;
        var spent = new List<double>();
        void Hear(string what) { counts[what] = counts.TryGetValue(what, out int n) ? n + 1 : 1; foreach (var w in wanted) if (w.What == what && w.Count == counts[what]) due.Add((w.Name, now + w.After)); }
        while (now < Rules.Seconds + 12f && (due.Count > 0 || wanted.Any(w => !w.IsTime && (!counts.TryGetValue(w.What, out int n) || n < w.Count))))
        {
            Stick a = Stick.Unpack(brains[0].Think(g, 0).Pack()), b = Stick.Unpack(brains[1].Think(g, 1).Pack());
            bool ended = g.Over;
            g.Step(ended ? default : a, ended ? default : b);
            view.Tick(g);
            foreach (var e in g.Events)
            {
                view.Happen(g, e, me); hud.Happen(g, e, me);
                string more = e.Kind == Ev.Use || e.Kind == Ev.Splat ? ((Good)e.N).ToString() : e.Kind == Ev.Hurt ? ((Hit)e.N).ToString() : "";
                if (e.Kind == Ev.Paid && give != null) for (int k = 0; k < 8; k++) g.P[k / 4].Bag[k % 4] = (int)(Good)Enum.Parse(typeof(Good), give[k % 4]);
                Hear(e.Kind.ToString()); if (more != "") Hear(e.Kind + "." + more); if (e.Who == me) Hear("My" + e.Kind);
            }
            g.Events.Clear();
            if (g.Over && !ended) Hear("over");
            now += Rules.Frame;
            Time.time = Time.unscaledTime = now; Time.deltaTime = Rules.Frame;
            clock.Restart();
            view.Draw(g, me, 1f, Rules.Frame);
            spent.Add(clock.Elapsed.TotalMilliseconds);
            hud.Tick(g, me, Rules.Frame);
            foreach (var d in due.Where(d => d.At <= now).ToList())
            {
                due.Remove(d);
                Shoot(g, view, hud, me, d.Name, $"{now:F1} s, {g.Away(0):0} m and {g.Away(1):0} m");
            }
        }
        spent.Sort();
        Console.WriteLine($"the view takes {spent[spent.Count / 2]:F2} ms a frame, {spent[spent.Count * 99 / 100]:F2} at worst");
        Paper.End("Shotgun", fonts: 2);
    }

    static void Shoot(Game g, DibsView view, DibsHud hud, int me, string name, string about)
    {
        UI.Drawn.Clear(); GUI.matrix = Matrix4x4.identity;
        hud.Draw(g, view, me, true);
        Letters.Board();
        Paper.Shoot(view.Eye.Camera, name, about);
    }

    /// <summary>A scene that is put up: "stage" is the menu's picture.</summary>
    static void Stage(string name, DibsView view, DibsHud hud)
    {
        var g = new Game(5);
        Runner red = g.P[0], blue = g.P[1];
        for (int i = 0; i < Mathf.RoundToInt((Rules.Shop + 3f) / Rules.Frame); i++) g.Step(default, default);
        g.Events.Clear();
        bool menu = name == "stage menu"; // both of them from the front, and what they run from behind them
        red.Pos = menu ? new Vector2(0.55f, 33.6f) : new Vector2(-2.6f, 65.5f); blue.Pos = menu ? new Vector2(-0.75f, 34.4f) : new Vector2(0.3f, 62.4f); red.Vel = blue.Vel = new Vector2(0f, 6f); red.Fast = 2f; blue.Shield = menu ? 0f : 5f;
        view.Reset(g);
        for (int n = 0; n < (menu ? 73 : 80); n++)
        {
            Time.time = Time.unscaledTime = n / 60f;
            if (n == (menu ? 40 : 58)) view.Boom(menu ? new Vector3(1.5f, 0.3f, 22f) : new Vector3(-9.6f, 0.2f, 84f), menu ? 4.2f : 6.5f, true);
            view.Tick(g); view.Draw(g, 1, 1f, Rules.Frame); hud.Tick(g, 1, Rules.Frame);
        }
        Shoot(g, view, hud, 1, name, "");
    }

    static void Sounds(string into)
    {
#if SOUNDS
        void Write(string name, float[] v)
        {
            using var w = new BinaryWriter(File.Create(Path.Combine(into, name + ".wav")));
            w.Write("RIFF".ToCharArray()); w.Write(36 + v.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(32000); w.Write(64000); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(v.Length * 2);
            foreach (float s in v) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32000f));
        }
        System.Threading.Tasks.Parallel.For(0, (int)Snd.Count, k => Write(((Snd)k).ToString(), DibsSounds.Make((Snd)k)));
        var layers = DibsMusic.All();
        for (int k = 0; k < layers.Length; k++) Write("Music" + k, layers[k]);
#endif
    }

    /// <summary>A picture from Resources, as Unity would have it: its first row at the bottom. Large ones at half their size, for speed.</summary>
    static Texture2D Read(string path)
    {
        string from = new[] { ".jpg", ".png" }.Select(e => Path.Combine(Resources.Folder, path + e)).First(File.Exists), raw = Path.Combine(into, Path.GetFileName(path) + ".raw");
        var start = new System.Diagnostics.ProcessStartInfo("python3") { RedirectStandardOutput = true };
        foreach (string s in new[] { "-c", "import sys; from PIL import Image; p = Image.open(sys.argv[1]).convert('RGBA'); p = p.resize((1024, 1024)) if p.width > 1600 else p; p = p.transpose(Image.FLIP_TOP_BOTTOM); open(sys.argv[2], 'wb').write(p.tobytes()); print(p.width, p.height)", from, raw }) start.ArgumentList.Add(s);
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
