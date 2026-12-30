// Lets two bots play Pointed Out and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Pointed;
using Pointed.Sim;
using UnityEngine;

static class Pictures
{
    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        string folder = args[1], root = Path.Combine(Environment.CurrentDirectory, "Assets/Resources");
        Directory.CreateDirectory(folder);
        if (args[2] == "sounds") { Sounds(folder); return; }
        Screen.width = int.Parse(args[2]); Screen.height = int.Parse(args[3]);
        bool hides = args[4] == "hider";
        int seed = int.Parse(args[5]);
        float skill = float.Parse(args[6]);
        File.Copy(Path.Combine(root, "Fonts/Jersey10-Regular.ttf"), Path.Combine(folder, "font.ttf"), true);
        Letters.Load(Path.Combine(folder, "font.ttf"));
        Paper.Begin(folder);

        var clock = System.Diagnostics.Stopwatch.StartNew();
        var g = new Match(seed, hides ? 1 : 0); // player 0 is whose screen it is
        Console.WriteLine($"the crowd takes {clock.ElapsedMilliseconds} ms"); clock.Restart();
        var view = new PointView(new Transform()); var hud = new PointHud(); var hands = new Hands();
        PointShapes.Make();
        Console.WriteLine($"the shapes take {clock.ElapsedMilliseconds} ms, the hall has {PointShapes.Hall.At.Length} corners, visitors {PointShapes.Near.Average(m => m.At.Length):0} and {PointShapes.Far.Average(m => m.At.Length):0}");
        var brains = new[] { new Brain(skill, 3), new Brain(skill, 4) };
        view.Reset(g); hud.Reset(); hands.Reset(g, 0);
        var wanted = args.Skip(7).Select(w => { var p = w.Split('+'); var q = p[0].Split(':'); return (Name: w.Replace(':', '-'), What: q[0], Count: q.Length > 1 ? int.Parse(q[1]) : 1, After: p.Length > 1 ? float.Parse(p[1]) : 0f, IsTime: float.TryParse(q[0], out float t), Time: t); }).ToList();
        var heard = new Dictionary<string, int>(); var due = new List<(string Name, float At)>(); var spent = new List<double>();
        foreach (var w in wanted) if (w.IsTime) due.Add((w.Name, w.Time));
        int left = wanted.Count;
        float now = 0f;
        for (int n = 0; left > 0 && n < 60 * 200; n++)
        {
            var s = new[] { Stick.Unpack(brains[0].Think(g, 0).Pack()), Stick.Unpack(brains[1].Think(g, 1).Pack()) };
            // PLACE=x,z holds the pointer over a place, as somebody sees it who hides and stands still (z: ahead). CLICK=wrong or right: after two seconds
            if (Environment.GetEnvironmentVariable("PLACE") is string place)
            {
                var to = place.Split(',').Select(float.Parse).ToArray();
                float yaw = place.Length > 0 && to.Length > 2 ? to[2] : g.Yaw, a = yaw * Mathf.Deg2Rad;
                int click = Environment.GetEnvironmentVariable("CLICK") switch { "right" => Match.Hider, "wrong" => Enumerable.Range(0, view.All.Length).OrderBy(i => (view.All[i].At - g.Pointer).sqrMagnitude).First(), _ => Match.Nobody };
                s[g.Seeks] = Stick.Unpack(new Stick { Seeks = true, Hand = g.At + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * to[0] + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * to[1], Click = n == 120 && click != Match.Nobody, Who = click }.Pack());
                s[g.Hides] = Stick.Unpack(new Stick { Yaw = yaw, Pitch = to.Length > 3 ? to[3] : 8f, Copy = n == 60, Wear = n == 90 && Environment.GetEnvironmentVariable("WEAR") != null }.Pack());
            }
            view.Before(g);
            g.Step(s[0], s[1]);
            now += Rules.Frame;
            foreach (var e in g.Events)
            {
                view.Happen(e); hud.Happen(g, e, hides);
                string k = e.Kind.ToString(); heard[k] = heard.TryGetValue(k, out int c) ? c + 1 : 1;
                foreach (var w in wanted) if (w.What == k && w.Count == heard[k]) due.Add((w.Name, now + w.After));
            }
            g.Events.Clear();
            // The hands at this screen do as the bot does
            if (hides) hands.Look(new FpsInput { Look = new Vector2(Mathf.DeltaAngle(hands.Yaw, g.Yaw), g.Pitch - hands.Pitch) });
            else if (view.Lens != null)
            {
                var on = (Vector2)view.Lens.On(new Vector3(g.Pointer.x, 0.9f, g.Pointer.y));
                hands.Point(new FpsInput { Look = (on - hands.Cursor) / 0.0093f, Aim = Environment.GetEnvironmentVariable("ZOOM") != null }, view, false, true, Rules.Frame);
            }
            if (!hides && Environment.GetEnvironmentVariable("MIDDLE") != null) view.Middle = g.Pointer; // the pointer in the middle of the picture
            clock.Restart();
            view.Tick(g, hands, 1f, Rules.Frame);
            spent.Add(clock.Elapsed.TotalMilliseconds);
            hud.Tick(g, hides, Rules.Frame);
            foreach (var d in due.Where(d => d.At <= now + 0.001f).ToList())
            {
                due.Remove(d); left--;
                UI.Drawn.Clear();
                typeof(PointEye).GetMethod("OnRenderImage", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(view.Eye, new object[] { new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear), null });
                UI.Fill(new Rect(UI.W / 2f - 310f, 18f, 620f, 64f), new Color(0.05f, 0.04f, 0.12f, 0.92f)); // where the arena's scoreboard is
                hud.Draw(g, view, hands, true);
                Paper.Shot(d.Name, $"{now:F1} s, {g.Got} tickets, {(g.At - g.Pointer).magnitude:F1} m, fear {view.Fear:F2} {g.End}");
            }
        }
        if (left > 0) Console.WriteLine(left + " of these never happened. What did: " + string.Join(" ", heard.Select(p => p.Key + ":" + p.Value)));
        spent.Sort();
        Console.WriteLine($"the view takes {spent[spent.Count / 2]:F2} ms a frame, {spent[spent.Count * 99 / 100]:F2} at worst");
        Paper.End();
    }

    static void Sounds(string folder)
    {
        System.Threading.Tasks.Parallel.For(0, (int)Snd.Count, k =>
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var v = PointSounds.Make((Snd)k);
            float most = v.Max(Math.Abs); double all = Math.Sqrt(v.Average(x => (double)x * x));
            using (var f = new BinaryWriter(File.Create(Path.Combine(folder, (Snd)k + ".wav"))))
            {
                f.Write("RIFF".ToCharArray()); f.Write(36 + v.Length * 2); f.Write("WAVEfmt ".ToCharArray()); f.Write(16); f.Write((short)1); f.Write((short)1); f.Write(32000); f.Write(64000); f.Write((short)2); f.Write((short)16); f.Write("data".ToCharArray()); f.Write(v.Length * 2);
                foreach (float x in v) f.Write((short)(Math.Max(-1f, Math.Min(1f, x)) * 32000));
            }
            Console.WriteLine($"{(Snd)k,-8} {v.Length / 32000f:F2} s  peak {most:F2}  loud {all:F3}  ends {Math.Abs(v[v.Length - 1]):F3}  {clock.ElapsedMilliseconds} ms{(v.Any(float.IsNaN) ? "  NOT A NUMBER" : "")}");
        });
    }
}
