// Lets two bots steal the sea and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Collections.Generic;
using System.Linq;
using Beach;
using Beach.Sim;
using UnityEngine;

static class Pictures
{
    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(args[1]);
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        int me = int.Parse(args[4]), seed = int.Parse(args[5]);
        float skill = float.Parse(args[6]);
        Resources.Folder = System.IO.Path.Combine(Environment.CurrentDirectory, "Assets/Resources");
        if (args[7] == "sounds") { Sounds(args[1]); Paper.End("Wish You Were Here"); return; }
        System.IO.File.Copy(System.IO.Path.Combine(Resources.Folder, "Fonts/Limelight-Regular.ttf"), System.IO.Path.Combine(args[1], "font.ttf"), true);
        Letters.Load(System.IO.Path.Combine(args[1], "font.ttf"));
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var g = new Game(seed);
        var brains = new[] { new Brain(skill, 3), new Brain(skill, 4) };
        var view = new BeachView(new GameObject("Game").transform);
        var hud = new BeachHud();
        view.Reset(g); hud.Reset(g);
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");

        var wanted = args.Skip(7).Select(w =>
        {
            var more = w.Split('+'); var which = more[0].Split(':');
            return (Name: w.Replace(':', '-'), What: which[0], Count: which.Length > 1 ? int.Parse(which[1]) : 1, After: more.Length > 1 ? float.Parse(more[1]) : 0f, IsTime: float.TryParse(which[0], out float t), Time: t);
        }).ToList();
        if (args[7].StartsWith("stage") || args[7].StartsWith("pose")) { foreach (var w in wanted) Stage(w.Name, view, hud); Paper.End("Wish You Were Here", true); return; }
        var due = wanted.Where(w => w.IsTime).Select(w => (w.Name, At: w.Time)).ToList();
        var counts = new Dictionary<string, int>();
        float now = 0f;
        var spent = new List<double>();
        var did = new bool[4];
        void Hear(string what) { counts[what] = counts.TryGetValue(what, out int n) ? n + 1 : 1; foreach (var w in wanted) if (w.What == what && w.Count == counts[what]) due.Add((w.Name, now + w.After)); }
        while (now < Rules.Seconds + 12f && (due.Count > 0 || wanted.Any(w => !w.IsTime && (!counts.TryGetValue(w.What, out int n) || n < w.Count))))
        {
            Stick a = Stick.Unpack(brains[0].Think(g, 0).Pack()), b = Stick.Unpack(brains[1].Think(g, 1).Pack());
            bool ended = g.Over;
            g.Step(ended ? default : a, ended ? default : b);
            view.Tick(g);
            foreach (var e in g.Events) { view.Happen(g, e, me); hud.Happen(g, e, me); Hear(e.Kind.ToString()); if (e.Who == me) Hear("My" + e.Kind); }
            for (int p = 0; p < 2; p++) { bool f = g.P[p].Fills, o = g.P[p].Pours; if (f && !did[p]) Hear("Fills"); if (o && !did[p + 2]) Hear("Pours"); did[p] = f; did[p + 2] = o; }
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
                Shoot(g, view, hud, me, d.Name, $"{now:F1} s  {g.P[0].Tank:0} : {g.P[1].Tank:0}");
            }
        }
        spent.Sort();
        Console.WriteLine($"the view takes {spent[spent.Count / 2]:F2} ms a frame, {spent[spent.Count * 99 / 100]:F2} at worst");
        Paper.End("Wish You Were Here", true);
    }

    static void Shoot(Game g, BeachView view, BeachHud hud, int me, string name, string about)
    {
        UI.Drawn.Clear(); GUI.matrix = Matrix4x4.identity;
        Letters.Board();
        hud.Draw(g, view, me, true);
        Paper.Shoot(view.Eye.World, name, about, GameObject.All.SelectMany(o => o.Parts).OfType<BeachPage>().First());
    }

    /// <summary>Scenes that are put up. "stage" is the menu's picture; "pose-Pot-run" shows both of them with that, doing one of walk, run, sprint, fill, pour, swing, poke, nap, wake, near, told.</summary>
    static void Stage(string name, BeachView view, BeachHud hud)
    {
        var g = new Game(5);
        Swimmer red = g.P[0], blue = g.P[1];
        var more = name.Split('-');
        void Give(Swimmer s, Kind what, float full) { s.Holds = (int)what; g.Items[s.Holds].By = s.Who; g.Items[s.Holds].Water = Shore.Vessels[s.Holds].Litres * full; }
        if (name == "stage")
        {
            for (int i = 0; i < 97; i++) g.Step(default, default);
            red.Tank = 190f; blue.Tank = 120f;
            for (int i = 0; i < g.Items.Length; i++) g.Items[i].Pos = new Vector2(-7f + i, 40f);
            g.Items[(int)Kind.Bucket].Pos = new Vector2(1.45f, -2.5f); g.Items[(int)Kind.Teapot].Pos = new Vector2(-1.6f, 1.2f);
            Give(red, Kind.Tub, 0.9f); Give(blue, Kind.Bowl, 0.9f);
            red.Pos = new Vector2(-1.5f, -1.5f); red.Yaw = -14f; red.Vel = new Vector2(2.4f, -0.6f);
            blue.Pos = new Vector2(1.45f, 0.5f); blue.Yaw = -40f; blue.Vel = new Vector2(3.4f, -2.8f);
        }
        else
        {
            var what = (Kind)Enum.Parse(typeof(Kind), more[1]);
            red.Pos = new Vector2(-1.4f, -1.2f); blue.Pos = new Vector2(1.4f, -1.2f); red.Yaw = 0f; blue.Yaw = -60f;
            for (int i = 0; i < g.Items.Length; i++) g.Items[i].Pos = new Vector2(-4f + 0.8f * i, 1.6f + i % 2);
            if (more.Length < 4) { Give(red, what, 0.8f); red.Tank = 60f; }
            switch (more[2])
            {
                case "walk": red.Vel = new Vector2(2f, 0f); blue.Vel = new Vector2(1f, -1.7f); break;
                case "run": red.Vel = new Vector2(4.2f, 0f); blue.Vel = new Vector2(2.1f, -3.6f); break;
                case "fill": red.Pos = new Vector2(-2f, Shore.Edge(-2f) + 0.7f); red.Yaw = 60f; red.Fills = true; g.Items[(int)what].Water *= 0.5f; blue.Pos = new Vector2(2f, Shore.Edge(2f) + 0.7f); break;
                case "pour": red.Pos = Shore.Tanks[0] + new Vector2(1.4f, 0.1f); red.Yaw = 180f; red.Pours = true; g.Items[(int)what].Water *= 0.6f; break;
                case "swing": red.Act = Act.Swing; red.T = 0.10f; blue.Act = Act.Stumble; blue.T = 0.2f; blue.Pos = new Vector2(-0.2f, -1.2f); blue.Yaw = 180f; break;
                case "poke": red.Act = Act.Poke; red.T = 0.13f; red.Holds = Swimmer.Nothing; blue.Yaw = -90f; Give(blue, what, 0.9f); blue.Pos = new Vector2(-0.2f, -1.2f); for (int i = 0; i < g.Items.Length; i++) { g.Items[i].Holed = true; if (i != (int)what) g.Items[i].Water = Shore.Vessels[i].Litres * 0.6f; } red.Pokes = 2; break;
                case "wake": red.Act = Act.Poke; red.T = 0.13f; red.Pos = Shore.Tower + new Vector2(-0.5f, -1.2f); red.Yaw = 67f; g.Woke = Rules.WokeFor - 0.13f; blue.Pos = new Vector2(3f, Shore.Edge(3f) + 0.7f); g.Gaze = 2f; break;
                case "nap": while (!g.Pelican.Dozes(g.Time - 0.5f)) g.Step(default, default); red.Pos = Shore.Tower + new Vector2(-0.5f, -1.2f); red.Yaw = 67f; blue.Pos = new Vector2(3f, Shore.Edge(3f) + 0.7f); break;
                case "near": red.Holds = Swimmer.Nothing; g.Items[(int)what].By = -1; g.Items[(int)what].Pos = red.Pos + new Vector2(0.8f, 0f); g.Items[(int)what].Water = 0f; break;
                case "sprint": red.Vel = new Vector2(Rules.Run, 0f); blue.Vel = new Vector2(0.5f, -0.87f) * Rules.Run; break;
                case "told": red.Act = blue.Act = Act.Told; red.T = blue.T = 0.5f; red.Yaw = -60f; break;
            }
        }
        view.Reset(g);
        for (int n = 0; n < 34; n++) { Time.time = Time.unscaledTime = n / 60f; view.Tick(g); view.Draw(g, 0, 1f, Rules.Frame); hud.Tick(g, 0, Rules.Frame); }
        if (name == "stage") Shader.SetGlobalVectorArray(Shader.PropertyToID("_BeachRing"), new Vector4[4]); // a poster has no rings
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
        System.Threading.Tasks.Parallel.For(0, (int)Snd.Count, k => Write(((Snd)k).ToString(), BeachSounds.Make((Snd)k)));
        var layers = BeachMusic.All();
        for (int k = 0; k < layers.Length; k++) Write("Music" + k, layers[k]);
    }
}
