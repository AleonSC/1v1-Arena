// Lets two bots race to the moon and back and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Collections.Generic;
using System.Linq;
using Lunar;
using Lunar.Sim;
using UnityEngine;

static class Pictures
{
    const string Title = "Moon Race";

    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(args[1]);
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        int me = int.Parse(args[4]), seed = int.Parse(args[5]);
        float skill = float.Parse(args[6]);
        Resources.Folder = System.IO.Path.Combine(Environment.CurrentDirectory, "Assets/Resources");
        if (args[7] == "sounds") { Sounds(args[1]); Paper.End(Title); return; }
        Letters Font(string name, string into) { into = System.IO.Path.Combine(args[1], into); System.IO.File.Copy(System.IO.Path.Combine(Resources.Folder, "Fonts", name + ".ttf"), into, true); return new Letters(into); }
        Letters.Marker = Font("PermanentMarker-Regular", "font.ttf"); Letters.Pen = Font("GochiHand-Regular", "font2.ttf");
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var g = new Game(seed);
        var brains = new[] { new Brain(Mathf.Abs(skill), 3), new Brain(Mathf.Abs(skill), 4) };
        var view = new LunarView(new GameObject("Game").transform);
        var hud = new LunarHud();
        view.Reset(g, me); hud.Reset(g);
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");

        var wanted = args.Skip(7).Select(w =>
        {
            var more = w.Split('+'); var which = more[0].Split(':');
            return (Name: w.Replace(':', '-'), What: which[0], Count: which.Length > 1 ? int.Parse(which[1]) : 1, After: more.Length > 1 ? float.Parse(more[1]) : 0f, IsTime: float.TryParse(which[0], out float t), Time: t);
        }).ToList();
        if (args[7].StartsWith("stage") || args[7].StartsWith("pose")) { foreach (var w in wanted) Stage(w.Name, view, hud); Paper.End(Title, true, 2); return; }
        var due = wanted.Where(w => w.IsTime).Select(w => (w.Name, At: w.Time)).ToList();
        var counts = new Dictionary<string, int>();
        float now = 0f;
        var spent = new List<double>();
        void Hear(string what) { counts[what] = counts.TryGetValue(what, out int n) ? n + 1 : 1; foreach (var w in wanted) if (w.What == what && w.Count == counts[what]) due.Add((w.Name, now + w.After)); }
        while (now < Rules.Seconds + 12f && (due.Count > 0 || wanted.Any(w => !w.IsTime && (!counts.TryGetValue(w.What, out int n) || n < w.Count))))
        {
            Stick a = skill < 0f ? default : Stick.Unpack(brains[0].Think(g, 0).Pack()), b = Stick.Unpack(brains[1].Think(g, 1).Pack());
            bool ended = g.Over;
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
                Shoot(g, view, hud, me, d.Name, $"{now:F1} s  {g.P[0].Stage} {g.Points(0)} : {g.P[1].Stage} {g.Points(1)}");
            }
        }
        spent.Sort();
        Console.WriteLine($"the view takes {spent[spent.Count / 2]:F2} ms a frame, {spent[spent.Count * 99 / 100]:F2} at worst");
        Paper.End(Title, true, 2);
    }

    static void Shoot(Game g, LunarView view, LunarHud hud, int me, string name, string about)
    {
        UI.Drawn.Clear(); GUI.matrix = Matrix4x4.identity;
        Letters.Board();
        hud.Draw(g, view, me, true);
        Paper.Shoot(view.Eye.World, name, about);
    }

    /// <summary>Scenes that are put up. "stage" is the menu's picture; "pose-run" shows both children doing one of stand, run, hop, dig, plant, down, out, in, won.</summary>
    static void Stage(string name, LunarView view, LunarHud hud)
    {
        var g = new Game(5);
        Racer red = g.P[0], blue = g.P[1];
        void Down(Racer r) { r.Site = Luna.Pads[r.Who]; r.Stage = Lunar.Sim.Stage.Foot; r.Vel = default; r.Lean = default; r.Smooth = 88; r.Gas = 60; r.Ring = 50; }
        void Take(int who, int n) { for (int i = 0, k = 0; i < g.Samples.Length && k < n; i++) if (g.Samples[i].By < 0) { g.Samples[i].By = who; g.Samples[i].Nth = k++; } }
        void Stand(Racer r, float x, float z, float yaw) { r.Pos = new Vector3(x, Luna.At(new Vector2(x, z)), z); r.Yaw = yaw; }
        Down(red); Down(blue); Take(0, 3); Take(1, 2);
        if (name == "stage")
        {
            red.Stage = Lunar.Sim.Stage.Lift; red.Burns = true; red.Pos = new Vector3(red.Site.x + 0.5f, Luna.At(red.Site) + 3.1f, red.Site.y); red.Vel = new Vector3(0.6f, 3f, 0f); red.Lean = new Vector2(7f, -4f);
            Stand(blue, -13.4f, 3.4f, -45f); blue.Vel = new Vector3(3.2f, 0f, -1.2f);
        }
        else
        {
            Stand(red, -6.2f, -9f, -60f); Stand(blue, -3.6f, -9f, -100f);
            switch (name.Split('-')[1])
            {
                case "run": red.Vel = new Vector3(1.7f, 0f, -2.9f); blue.Vel = new Vector3(-0.6f, 0f, -3.3f); break;
                case "hop": red.Vel = new Vector3(2f, 1.5f, -3f); red.Pos.y += 0.9f; blue.Vel = new Vector3(0f, -1.5f, -4f); blue.Pos.y += 0.7f; break;
                case "dig": red.Stage = blue.Stage = Lunar.Sim.Stage.Dig; red.Digs = 8; blue.Digs = 9; g.Samples[8].By = g.Samples[9].By = -1; g.Samples[8].Pos = red.Flat + red.Ahead * 0.9f; g.Samples[9].Pos = blue.Flat + blue.Ahead * 0.9f; red.T = 0.6f; blue.T = 0.8f; break;
                case "plant": red.Stage = blue.Stage = Lunar.Sim.Stage.Plant; red.T = 0.5f; blue.T = 0.95f; break;
                case "fell": red.Stage = Lunar.Sim.Stage.Fell; red.T = 1f; red.Pos = new Vector3(-10f, Luna.At(new Vector2(-10f, 1f)), 1f); blue.Pos.x += 40f; break;
                case "down": red.Stage = Lunar.Sim.Stage.Down; red.T = 0.5f; break;
            }
        }
        view.Reset(g, 0);
        if (name == "stage") view.Happen(g, new Lunar.Sim.Event { Kind = Ev.Lift, Who = 0, N = -1, At = new Vector3(red.Site.x, Luna.At(red.Site) + 1f, red.Site.y) }, 0);
        for (int n = 0; n < 40; n++) { Time.time = Time.unscaledTime = n / 60f; view.Tick(g); view.Draw(g, 0, 1f, Rules.Frame); hud.Tick(g, 0, Rules.Frame); }
        Shoot(g, view, hud, 0, name, "");
    }

    static void Sounds(string into)
    {
        void Write(string name, float[] v)
        {
            using var w = new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(into, name + ".wav")));
            w.Write("RIFF".ToCharArray()); w.Write(36 + v.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(32000); w.Write(64000); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(v.Length * 2);
            foreach (float s in v) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32000f));
        }
        System.Threading.Tasks.Parallel.For(0, (int)Snd.Count, k => Write(((Snd)k).ToString(), LunarSounds.Make((Snd)k)));
        var layers = LunarMusic.All();
        for (int k = 0; k < layers.Length; k++) Write("Music" + k, layers[k]);
    }
}
