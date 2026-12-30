// Lets two bots play Loose Ball and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Collections.Generic;
using System.Linq;
using Giants;
using Giants.Sim;
using UnityEngine;

static class Pictures
{
    const string Title = "Loose Ball";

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
        string into = System.IO.Path.Combine(args[1], "font.ttf");
        System.IO.File.Copy(System.IO.Path.Combine(Resources.Folder, "Fonts/BarlowCondensed-SemiBold.ttf"), into, true);
        Letters.Narrow = new Letters(into);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var g = new Game(seed);
        var brains = new[] { new Brain(Mathf.Abs(skill), 3), new Brain(Mathf.Abs(skill), 4) };
        var view = new GiantsView(new GameObject("Game").transform);
        var hud = new GiantsHud();
        view.Reset(g); hud.Reset(g);
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");

        var wanted = args.Skip(7).Select(w =>
        {
            var more = w.Split('+'); var which = more[0].Split(':');
            return (Name: w.Replace(':', '-'), What: which[0], Count: which.Length > 1 ? int.Parse(which[1]) : 1, After: more.Length > 1 ? float.Parse(more[1]) : 0f, IsTime: float.TryParse(which[0], out float t), Time: t);
        }).ToList();
        if (args[7].StartsWith("pose") || args[7].StartsWith("stage")) { foreach (var w in wanted) Stage(w.Name, view, hud); Paper.End(Title, true); return; }
        var due = wanted.Where(w => w.IsTime).Select(w => (w.Name, At: w.Time)).ToList();
        var counts = new Dictionary<string, int>();
        float now = 0f;
        var spent = new List<double>();
        void Hear(string what) { counts[what] = counts.TryGetValue(what, out int n) ? n + 1 : 1; foreach (var w in wanted) if (w.What == what && w.Count == counts[what]) due.Add((w.Name, now + w.After)); }
        while (now < 170f && (due.Count > 0 || wanted.Any(w => !w.IsTime && (!counts.TryGetValue(w.What, out int n) || n < w.Count))))
        {
            Stick a = skill < 0f ? default : Stick.Unpack(brains[0].Think(g, 0).Pack()), b = Stick.Unpack(brains[1].Think(g, 1).Pack());
            g.Step(a, b);
            view.Tick(g);
            foreach (var e in g.Events) { view.Happen(g, e); hud.Happen(g, e, me); Hear(e.Kind.ToString()); if (e.Who == me) Hear("My" + e.Kind); }
            g.Events.Clear();
            now += Rules.Frame;
            Time.time = Time.unscaledTime = now; Time.deltaTime = Rules.Frame;
            clock.Restart();
            view.Draw(g, me, 1f, Rules.Frame);
            spent.Add(clock.Elapsed.TotalMilliseconds);
            hud.Tick(g, Rules.Frame);
            foreach (var d in due.Where(d => d.At <= now).ToList())
            {
                due.Remove(d);
                Shoot(g, view, hud, me, d.Name, $"{now:F1} s  turn {g.Turn + 1} {g.Phase} {g.Kicks[0]} : {g.Kicks[1]}");
            }
        }
        spent.Sort();
        Console.WriteLine($"the view takes {spent[spent.Count / 2]:F2} ms a frame, {spent[spent.Count * 99 / 100]:F2} at worst");
        Paper.End(Title, true);
    }

    static void Shoot(Game g, GiantsView view, GiantsHud hud, int me, string name, string about)
    {
        UI.Drawn.Clear(); GUI.matrix = Matrix4x4.identity;
        Letters.Board();
        hud.Draw(g, view, me);
        Paper.Shoot(view.Eye.World, name, about);
    }

    /// <summary>Scenes that are put up. "stage" is the menu's picture; "pose-kick" shows men doing one of run, wind, kick, hit, down, fall, stand.</summary>
    static void Stage(string name, GiantsView view, GiantsHud hud)
    {
        var g = new Game(5) { Phase = Phase.Live, T = 3f, Clock = 14f };
        g.Pos = new Vector2(0f, 0f); g.Last = new Vector2(1f, 0f);
        var held = new Stick { Move = new Vector2(0.8f, 0.2f) };
        void Put(int i, float x, float y, float face, Does does, float t, float speed = 0f) { var m = g.Men[i]; m.Pos = new Vector2(x, y); m.Face = m.Aim = face; m.Does = does; m.T = t; m.Wind = Rules.Wind; m.Vel = m.Way * speed; }
        for (int i = 0; i < 10; i++) Put(i, -30f + i * 6.6f, 21f, -90f, Does.Run, 1f);
        if (name == "stage")
        {
            g.Pos = new Vector2(1.5f, -1f); g.Vel = new Vector2(12f, 2f);
            Put(0, -5.4f, 4.6f, -42f, Does.Wind, 0.42f); Put(7, 8.6f, 9f, -140f, Does.Run, 1f, 10f); Put(2, -14f, 12f, -50f, Does.Run, 1f, 9f); Put(5, 17f, 17f, -120f, Does.Run, 1f, 9f);
        }
        else
        {
            string how = name.Split('-')[1];
            for (int k = 0; k < 4; k++)
            {
                int i = new[] { 0, 6, 3, 9 }[k]; float x = -13.5f + k * 9f, face = new[] { -90f, 0f, -50f, 90f }[k];
                Put(i, x, 9f, face, how == "wind" ? Does.Wind : how == "kick" ? Does.Kick : how == "down" ? Does.Down : Does.Run, how == "wind" ? 0.45f : how == "kick" ? 0.14f : how == "down" ? 0.4f : 1f, how == "run" ? 10f : 0f);
            }
        }
        g.Held[g.Who] = held;
        view.Reset(g);
        for (int n = 0; n < 34; n++)
        {
            Time.time = Time.unscaledTime = n / 60f;
            view.Tick(g);
            if (name == "pose-hit" && n == 22) foreach (int i in new[] { 0, 6, 3, 9 }) view.Men[i].Hit();
            view.Draw(g, 0, 1f, Rules.Frame); hud.Tick(g, Rules.Frame);
        }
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
        System.Threading.Tasks.Parallel.For(0, (int)Snd.Count, k => Write(((Snd)k).ToString(), GiantsSounds.Make((Snd)k)));
        var layers = GiantsMusic.All();
        for (int k = 0; k < layers.Length; k++) Write("Music" + k, layers[k]);

    }
}
