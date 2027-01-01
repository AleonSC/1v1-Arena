// Lets two bots play Big Crunch and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Linq;
using Crunch;
using Crunch.Sim;
using UnityEngine;

static class Pictures
{
    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(args[1]);
        Resources.Folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/Resources"));
        System.IO.File.Copy(System.IO.Path.Combine(Resources.Folder, "Fonts/BarlowCondensed-SemiBold.ttf"), System.IO.Path.Combine(args[1], "font.ttf"), true);
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        int who = int.Parse(args[4]), seed = int.Parse(args[5]);
        var world = new GameObject("Game").transform;
        new GameObject("Sun").transform.localRotation = Quaternion.Euler(50f, 0f, 0f);
        if (args[6] == "sounds") { Sounds(args[1]); Paper.End("Big Crunch"); return; }
        Letters.Load(System.IO.Path.Combine(args[1], "font.ttf"));
        CrunchEye.Fine = 2f;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        CrunchShapes.Get(0, true); CrunchShapes.Get(1, true);
        Console.WriteLine($"gods grown in {clock.ElapsedMilliseconds} ms: {CrunchShapes.Get(0).triangles.Length / 3} and {CrunchShapes.Get(1).triangles.Length / 3} triangles");
        var view = new CrunchView(world, who);
        var hud = new CrunchHud(who);
        var h = new Heavens();
        var s = new Swarm(seed);
        double step = 0, draw = 0; int frames = 0;
        void Frame(Stick a, Stick b)
        {
            view.Before(h);
            clock.Restart();
            h.Step(a, b);
            foreach (var m in h.Events) { s.Happen(h, m); view.Happen(h, m); hud.Happen(h, m); }
            h.Events.Clear();
            s.Step(h); s.Tell(h); hud.Hear(s);
            step += clock.Elapsed.TotalMilliseconds; clock.Restart();
            Time.deltaTime = Rules.Dt; Time.time = Time.unscaledTime = Time.time + Time.deltaTime;
            view.Draw(h, s, 1f, 1f, Time.deltaTime);
            hud.Update(h, true, Time.deltaTime);
            draw += clock.Elapsed.TotalMilliseconds; frames++;
        }
        void Picture(string name)
        {
            UI.Drawn.Clear();
            hud.Draw(h, view, true);
            Paper.Shoot(view.Eye.World, name, $"{h.Time:F1} s  " + string.Join("  ", h.G.Take(2).Select(g => $"{g.Count} planets, {g.Mass:F0}%")), view.Eye.Picture);
        }

        if (args[6].StartsWith("still:")) // the moments of the mock-up's pictures (main.js, still)
        {
            string kind = args[6].Substring(6);
            Galaxy a = h.G[0], b = h.G[1];
            a.Mass = 34f; b.Mass = 58f;
            float To(Galaxy x, Galaxy y) => Mathf.Atan2(y.At.y - x.At.y, y.At.x - x.At.x) * Mathf.Rad2Deg;
            for (int i = 0; i < (kind == "fight" ? 129 : kind == "aim" ? 124 : 260); i++) Frame(new Stick { Move = new Vector2(i < 70 ? 0.5f : -0.05f, 0f), Aim = To(a, b), Hold = i >= 60 && i < 125 }, new Stick { Move = new Vector2(i < 90 ? -0.3f : 0f, 0f), Aim = 180f, Hold = kind == "fight" && i > 114 });
            if (kind == "fight") b.On[(int)Power.Famine] = 3f;
            else if (kind == "aim") { }
            else { view.Close = kind == "god0" ? 0 : 1; h.G[view.Close].Held.Move = new Vector2(view.Close == 0 ? 0.8f : -0.7f, -0.15f); a.Wind = b.Wind = a.Threw = b.Threw = a.Cast = b.Cast = 0f; }
            for (int i = 0; i < 4; i++) view.Draw(h, s, 1f, 1f, i > 0 ? 0.016f : 0f, true);
            Picture(kind);
            Paper.End("Big Crunch", true);
            return;
        }

        if (args[6] == "menu") // the fire god winds up and throws; the last picture is when it arrives
        {
            Galaxy a = h.G[0], b = h.G[1];
            a.Mass = 30f; b.Mass = 44f;
            Vector2[] to = { new Vector2(-11f, -7f), new Vector2(11f, 6f), new Vector2(-9f, 20f) };
            for (int k = to.Length; k < Rules.Galaxies; k++) h.G[k].Into = 0;
            for (int i = 0; i < Rules.Planets; i++) if (s.All[i].Own >= to.Length) { s.All[i].Mode = Mode.Gone; s.All[i].Y = -999f; }
            for (int i = 0; i < 500; i++) // they glide there first, and their planets with them
            {
                float t = Mathf.SmoothStep(0f, 1f, i / 330f);
                for (int k = 0; k < to.Length; k++) { var now = Vector2.Lerp(Rules.Starts[k], to[k], t); h.G[k].V = (now - h.G[k].At) / Rules.Dt; h.G[k].At = now; }
                int n = i - 390;
                Frame(new Stick { Aim = 41f, Hold = n > 30 && n < 78 }, new Stick { Aim = 210f, Move = new Vector2(n > 66 ? 0.8f : 0.4f, 0.3f) });
                if (n >= 76 && (n - 76) % 4 == 0 && n <= 96) Picture("Menu" + (n - 76) / 4);
            }
            Paper.End("Big Crunch", true);
            return;
        }

        var brains = new[] { new Brain(0.7f, seed), new Brain(0.7f, seed + 7) };
        string after = null; int times = 0;
        void Play() { bool Hit(Moment m) => m.Kind.ToString() == after || m.Kind == Ev.Cast && Rules.Name(m.N).Replace(" ", "") == after; view.Before(h); var x = brains[0].Think(h, 0, s); var y = brains[1].Think(h, 1, s); int had = h.Moments.Count; Frame(x, y); for (int i = had; i < h.Moments.Count; i++) if (Hit(h.Moments[i % Heavens.Kept])) times++; }
        var wanted = args.Skip(6).ToList();
        foreach (float at in wanted.Where(w => !w.Contains(':')).Select(float.Parse).OrderBy(w => w))
        {
            while (!h.Over && h.Time < at) Play();
            Picture(at.ToString());
        }
        foreach (string w in wanted.Where(w => w.Contains(':') && !w.StartsWith("over:")))
        {
            after = w.Split(':')[0]; times = 0;
            while (!h.Over && times < int.Parse(w.Split(':')[1])) Play();
            for (int i = 0; i < 12; i++) Play();
            Picture(w.Replace(':', '-'));
        }
        foreach (string w in wanted.Where(w => w.StartsWith("over:")))
        {
            while (!h.Over) Play();
            for (int i = 0; i < 60f * float.Parse(w.Split(':')[1]); i++) Play();
            Picture(w.Replace(':', '-'));
        }
        if (frames > 0) Console.WriteLine($"{step / frames:F2} ms a step, {draw / frames:F2} ms to draw");
        Paper.End("Big Crunch", true);
    }

    static void Sounds(string into)
    {
        void Write(string name, float[] v)
        {
            using var w = new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(into, name + ".wav")));
            w.Write("RIFF".ToCharArray()); w.Write(36 + v.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(32000); w.Write(64000); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(v.Length * 2);
            foreach (float s in v) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32000f));
        }
        System.Threading.Tasks.Parallel.For(0, (int)Snd.Count, k => Write(((Snd)k).ToString(), CrunchSounds.Make((Snd)k)));
    }
}
