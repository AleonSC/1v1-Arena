// Lets two bots play Hard Shoulder and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Shoulder;
using Shoulder.Sim;
using UnityEngine;

static class Pictures
{
    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(args[1]);
        if (args[7] == "sounds") { Sounds(args[1]); return; }
        Resources.Folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/Resources"));
        Resources.Pictures = Read;
        var fonts = new[] { "BarlowCondensed-SemiBold", "Anton-Regular", "NotoSansTC-Subtitles" };
        for (int i = 0; i < 3; i++) File.Copy(Path.Combine(Resources.Folder, "Fonts", fonts[i] + ".ttf"), Path.Combine(args[1], i == 0 ? "font.ttf" : $"font{i + 1}.ttf"), true);
        ShoulderType.Fonts = fonts.Select(f => new Letters(Path.Combine(Resources.Folder, "Fonts", f + ".ttf"))).ToArray();
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        int seed = int.Parse(args[5]), driver = 0, me = args[4] == "driver" ? 0 : args[4] == "killer" ? 1 : -1;
        GameManager.LocalPlayer = Math.Max(0, me);
        var world = new GameObject("Game").transform;
        var g = new Match(seed, driver);
        var brains = new[] { new Brain(0.7f, seed), new Brain(0.7f, seed + 7) };
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var view = new ShoulderView(world, args[6] == "rain", driver);
        var hands = me >= 0 ? new ShoulderHands() : null;
        var hud = new ShoulderHud(args[6] == "rain");
        view.Reset(g); hud.Reset();
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");
        Controls.OnPad = Environment.GetEnvironmentVariable("HARD_PAD") != null;
        var look = Environment.GetEnvironmentVariable("HARD_LOOK")?.Split(',').Select(float.Parse).ToArray();
        // Things that are to happen at once: place=z,s puts the assassin there; hold=slot; guard; heal; lean=x,y; calm: nobody does anything; stall: too slow for the EMP; shoot: the assassin does
        var set = (Environment.GetEnvironmentVariable("HARD_SET") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).ToDictionary(s => s.Split('=')[0], s => s.Contains('=') ? s.Split('=')[1].Split(',').Select(float.Parse).ToArray() : new float[0]);
        string after = null;
        int times = 0;
        bool started = false;
        float time = 0f;
        Stick Think(int i)
        {
            var s = set.ContainsKey("calm") ? Stick.Idle(g.P[i]) : brains[i].Think(g, i);
            if (i == driver && set.TryGetValue("guard", out _)) s.Guard = true;
            if (i != driver && set.ContainsKey("shoot")) s.Fire = g.Tick % 20 < 2;
            return s;
        }
        void Put()
        {
            if (set.ContainsKey("stall")) g.Speed = Mathf.Min(g.Speed, 8f); // too slow for the EMP
            if (set.ContainsKey("shoot")) g.Killer.Cool = 0f;
            if (set.TryGetValue("place", out var at)) { g.Killer.Place = Place.Truck; g.Killer.Z = at[0]; g.Killer.S = at[1]; }
            if (set.TryGetValue("aim", out var aim)) { g.Killer.Yaw = aim[0]; g.Killer.Pitch = aim[1]; }
            if (set.TryGetValue("look", out aim)) { g.Hero.Yaw = aim[0]; g.Hero.Pitch = aim[1]; }
            if (set.TryGetValue("slot", out var slot)) g.Hero.Slot = (int)slot[0];
            if (set.TryGetValue("arm", out slot)) g.Killer.Slot = (int)slot[0];
            if (set.TryGetValue("heal", out slot)) g.P[(int)slot[0]].Healing = 1f;
            if (set.TryGetValue("lean", out var lean)) g.Hero.Lean = new Vector2(lean[0], lean[1]);
            if (set.TryGetValue("raise", out slot)) g.P[(int)slot[0]].Raised = 0.5f;
        }
        void Frame(bool open = true)
        {
            if (open)
            {
                view.Before(g);
                g.Events.Clear();
                g.Step(Think(0), Think(1));
                time += Rules.Frame;
                foreach (var e in g.Events) { view.Happen(g, e, null); hud.Happen(g, e, me); if (e.Kind.ToString() == after) times++; }
                Put();
            }
            Time.deltaTime = Rules.Frame;
            Time.time = Time.unscaledTime = Time.time + Time.deltaTime;
            if (hands != null) hands.Reset(g.P[me]);
            view.Draw(g, hands, 1f, open, Time.deltaTime); hud.Tick(g, me, Time.deltaTime);
            started = open;
        }
        void Picture(string name, bool open = true)
        {
            if (look != null && me >= 0) { g.P[me].Yaw = look[0]; g.P[me].Pitch = look[1]; for (int i = 0; i < 20; i++) { view.Before(g); hands.Reset(g.P[me]); view.Draw(g, hands, 1f, open, Rules.Frame); } }
            UI.Drawn.Clear();
            if (view.Playing && me == driver && g.P[me].Place == Place.Seat) for (int i = 0; i < 2; i++) { view.Mirrors.Point(i, view.Rig, g.P[me].Eye); Paper.Shoot(view.Mirrors.Camera, name + "-mirror" + i, ""); }
            hud.Draw(g, view, me, started);
            string P(Fighter p) => $"{p.Place} {(p.Place == Place.Foot ? p.At.ToString() : $"z{p.Z:F1} s{p.S:F1}")} hp{p.Hp:F0} yaw{p.Yaw:F0},{p.Pitch:F0} {p.Arm}";
            Paper.Shoot(view.Camera, name, $"{time:F1} s {g.Phase} {g.Speed * Rules.Mph:F0} mph {g.Dist:F0} m  driver {P(g.Hero)}  assassin {P(g.Killer)}", view.Film);
        }

        var wanted = args.Skip(7).ToList();
        if (wanted.Remove("ready")) { for (int i = 0; i < 30; i++) Frame(false); Picture("ready", false); }
        foreach (float at in wanted.Where(w => !w.Contains(':')).Select(float.Parse).OrderBy(w => w))
        {
            while (g.Phase != Phase.Over && time < at) Frame();
            Picture(at.ToString());
        }
        foreach (string w in wanted.Where(w => w.Contains(':') && !w.StartsWith("over:")))
        {
            after = w.Split(':')[0]; times = 0;
            while (g.Phase != Phase.Over && times < int.Parse(w.Split(':')[1])) Frame();
            for (int i = 0; i < 2; i++) Frame();
            Picture(w.Replace(':', '-'));
        }
        foreach (string w in wanted.Where(w => w.StartsWith("over:")))
        {
            while (g.Phase != Phase.Over) Frame();
            for (int i = 0; i < float.Parse(w.Split(':')[1]) * 60f; i++) Frame();
            Picture(w.Replace(':', '-'));
        }
        Console.WriteLine($"{g.Phase} {g.Why} after {time:F0} s, battery {g.Battery:F0}");
        Paper.End("Hard Shoulder", true, 3);
    }

    /// <summary>Every sound as a wave, to listen to.</summary>
    static void Sounds(string into)
    {
        System.Threading.Tasks.Parallel.For(0, (int)ShoulderNoise.Count, k =>
        {
            var v = ShoulderSynth.Make((ShoulderNoise)k);
            using var w = new BinaryWriter(File.Create(Path.Combine(into, (ShoulderNoise)k + ".wav")));
            w.Write("RIFF".ToCharArray()); w.Write(36 + v.data.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)v.channels); w.Write(v.rate); w.Write(v.rate * v.channels * 2); w.Write((short)(v.channels * 2)); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(v.data.Length * 2);
            foreach (float s in v.data) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32000f));
        });
    }

    static Texture2D Read(string path)
    {
        string from = new[] { ".jpg", ".png" }.Select(e => Path.Combine(Resources.Folder, path + e)).First(File.Exists), raw = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".raw");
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
