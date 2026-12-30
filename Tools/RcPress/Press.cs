// Lets two bots race and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Rc;
using Rc.Sim;
using UnityEngine;

static class Pictures
{
    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(args[1]);
        Texture2D.whiteTexture.SetPixels32(new[] { new Color32(255, 255, 255, 255) });
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        int me = int.Parse(args[4]), seed = int.Parse(args[5]), place = int.Parse(args[7]);
        float skill = float.Parse(args[6]);
        Resources.Folder = Path.Combine(Environment.CurrentDirectory, "Assets/Resources");
        Resources.Pictures = path => Read(path, args[1]);
        if (args[8] == "sounds") { Sounds(args[1]); Paper.End("Short Circuit"); return; }
        string font = new[] { "LilitaOne-Regular", "BarlowCondensed-SemiBold", "CaveatBrush-Regular" }[Environment.GetEnvironmentVariable("FONT") is string f ? int.Parse(f) : place];
        File.Copy(Path.Combine(Resources.Folder, "Fonts", font + ".ttf"), Path.Combine(args[1], "font.ttf"), true);
        Letters.Load(Path.Combine(args[1], "font.ttf"));
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var g = new Game(seed, place);
        var brains = new[] { new Brain(skill, 3), new Brain(skill, 4) };
        if (Environment.GetEnvironmentVariable("CARS") is string cars) for (int p = 0; p < 2; p++) g.Cars[p].Model = (Model)(cars[p] - '0');
        var view = new RcView(new GameObject("Game").transform, (Place)place);
        var hud = new RcHud((Place)place);
        view.Reset(g); hud.Reset(g);
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");

        if (args[8] == "stage") { Stage(g, view); Paper.End("Short Circuit", true); return; }
        var wanted = args.Skip(8).Select(w =>
        {
            var more = w.Split('+'); var which = more[0].Split(':');
            return (Name: w.Replace(':', '-'), What: which[0], Count: which.Length > 1 ? int.Parse(which[1]) : 1, After: more.Length > 1 ? float.Parse(more[1]) : 0f, IsTime: float.TryParse(which[0], out float t), Time: t);
        }).ToList();
        var due = wanted.Where(w => w.IsTime).Select(w => (w.Name, At: w.Time)).ToList();
        var counts = new Dictionary<string, int>();
        float now = 0f;
        var spent = new List<double>();
        void Hear(string what) { counts[what] = counts.TryGetValue(what, out int n) ? n + 1 : 1; foreach (var w in wanted) if (w.What == what && w.Count == counts[what]) due.Add((w.Name, now + w.After)); }
        while (now < 190f && (due.Count > 0 || wanted.Any(w => !w.IsTime && (!counts.TryGetValue(w.What, out int n) || n < w.Count))))
        {
            Stick a = Stick.Unpack(brains[0].Think(g, 0).Pack()), b = Stick.Unpack(brains[1].Think(g, 1).Pack());
            bool ended = g.Over;
            if (g.Phase == Phase.Pick && now < 4f) a = b = default; // time to look at them
            g.Step(ended ? default : a, ended ? default : b);
            view.Tick(g);
            foreach (var e in g.Events) { view.Happen(g, e, me); hud.Happen(g, e, me); Hear(e.Kind.ToString()); if (e.Who == me) Hear("My" + e.Kind); }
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
                UI.Drawn.Clear(); GUI.matrix = Matrix4x4.identity;
                Letters.Board();
                hud.Draw(g, view, me, true);
                Paper.Shoot(view.Eye.World, d.Name, $"{now:F1} s  lap {g.LapOf(0)} : {g.LapOf(1)}", GameObject.All.SelectMany(o => o.Parts).OfType<RcPage>().First());
            }
        }
        spent.Sort();
        Console.WriteLine($"the view takes {spent[spent.Count / 2]:F2} ms a frame, {spent[spent.Count * 99 / 100]:F2} at worst");
        Paper.End("Short Circuit", true);
    }

    /// <summary>For the menu's picture: red over the ramp on the rug, blue after it.</summary>
    static void Stage(Game g, RcView view)
    {
        Car red = g.Cars[0], blue = g.Cars[1];
        while (g.Phase != Phase.Race) g.Step(new Stick { Ok = g.Since % 2 == 1 }, new Stick { Ok = g.Since % 2 == 1 });
        g.Events.Clear();
        red.Model = Model.Buggy; blue.Model = Model.Rally;
        for (int i = 0; i < 26; i++)
        {
            float t = i / 25f;
            red.Pos = new Vector2(-1.0f + 0.9f * t, -3.60f); red.Yaw = 4f; red.Vel = new Vector2(5f, 0.4f); red.High = 0.35f + 0.30f * t; red.Up = 3.2f; red.Flies = true;
            blue.Pos = new Vector2(-3.7f + 2.1f * t, -4.62f + 0.1f * t); blue.Yaw = 14f; blue.Vel = new Vector2(5f, 0.6f); blue.Wheel = 0.5f; blue.Fast = true;
            if (i == 0) view.Reset(g);
            Time.time = Time.unscaledTime = i / 60f; Time.deltaTime = Rules.Frame;
            view.Tick(g); view.Draw(g, -1, 1f, Rules.Frame);
        }
        UI.Drawn.Clear();
        Paper.Shoot(view.Eye.World, "stage", "", GameObject.All.SelectMany(o => o.Parts).OfType<RcPage>().First());
    }

    /// <summary>A .jpg from Resources, as Unity would have it: its first row at the bottom.</summary>
    static Texture2D Read(string path, string into)
    {
        string raw = Path.Combine(into, Path.GetFileName(path) + ".raw"), from = Path.Combine(Resources.Folder, path + ".jpg");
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

    static void Sounds(string into)
    {
        void Write(string name, float[] v)
        {
            using var w = new BinaryWriter(File.Create(Path.Combine(into, name + ".wav")));
            w.Write("RIFF".ToCharArray()); w.Write(36 + v.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(32000); w.Write(64000); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(v.Length * 2);
            foreach (float s in v) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32000f));
        }
        System.Threading.Tasks.Parallel.For(0, (int)Snd.Count, k => Write(((Snd)k).ToString(), RcSounds.Make((Snd)k)));
        var layers = RcMusic.All();
        for (int k = 0; k < layers.Length; k++) Write("Music" + k, layers[k]);
    }
}
