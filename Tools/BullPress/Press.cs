// Lets two bots ride the bull and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Collections.Generic;
using System.Linq;
using Bull;
using Bull.Sim;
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
        if (args[7] == "sounds") { Sounds(args[1]); Paper.End("Tin Bull"); return; }
        string[] fonts = { "ElsieSwashCaps-Black", "IMFellEnglishSC-Regular" }, names = { "font.ttf", "font2.ttf" };
        for (int i = 0; i < 2; i++) { string to = System.IO.Path.Combine(args[1], names[i]); System.IO.File.Copy(System.IO.Path.Combine(Resources.Folder, "Fonts/" + fonts[i] + ".ttf"), to, true); Letters.Load("Fonts/" + fonts[i], to); }
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var g = new Match(seed);
        var brains = new[] { new Brain(skill, 3), new Brain(skill, 4) };
        var view = new BullView(new GameObject("Game").transform);
        var hud = new BullHud();
        view.Reset(g); hud.Reset(g);
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");
        if (args[7] == "stage") { Stage(view, seed); Paper.End("Tin Bull", true, 2); return; }

        var asked = args.Skip(7).ToList();
        if (asked[0] == "calls") asked = new[] { "Tap", "Hold", "Mash", "Lean", "Row", "Spin", "Dont", "Both" }.Select(k => k + "+0.7").ToList();
        var wanted = asked.Select(w =>
        {
            var more = w.Split('+'); var which = more[0].Split(':');
            return (Name: w.Replace(':', '-'), What: which[0], Count: which.Length > 1 ? int.Parse(which[1]) : 1, After: more.Length > 1 ? float.Parse(more[1]) : 0f, IsTime: float.TryParse(which[0], out float t), Time: t);
        }).ToList();
        var due = wanted.Where(w => w.IsTime).Select(w => (w.Name, At: w.Time)).ToList();
        var counts = new Dictionary<string, int>();
        float now = 0f;
        var spent = new List<double>();
        void Hear(string what) { counts[what] = counts.TryGetValue(what, out int n) ? n + 1 : 1; foreach (var w in wanted) if (w.What == what && w.Count == counts[what]) due.Add((w.Name, now + w.After)); }
        while (now < 420f && (due.Count > 0 || !g.Over && wanted.Any(w => !w.IsTime && (!counts.TryGetValue(w.What, out int n) || n < w.Count))))
        {
            Stick a = Stick.Unpack(brains[0].Think(g, 0).Pack()), b = Stick.Unpack(brains[1].Think(g, 1).Pack());
            bool ended = g.Over;
            g.Step(ended ? default : a, ended ? default : b);
            foreach (var e in g.Events)
            {
                view.Happen(g, e); hud.Happen(g, e, me);
                string what = e.Kind == Ev.Call ? e.N >= 8 ? "Both" : ((Kind)e.N).ToString() : e.Kind.ToString();
                Hear(what); Hear((e.Who == me ? "My" : "Their") + what);
            }
            g.Events.Clear();
            if (g.Over && !ended) Hear("over");
            now += Rules.Frame;
            Time.time = Time.unscaledTime = now; Time.deltaTime = Rules.Frame;
            clock.Restart();
            view.Draw(g, 1f, Rules.Frame);
            spent.Add(clock.Elapsed.TotalMilliseconds);
            hud.Tick(g, me, Rules.Frame);
            foreach (var d in due.Where(d => d.At <= now).ToList())
            {
                due.Remove(d);
                Shoot(view, () => hud.Draw(g, me), d.Name, $"{now:F1} s  {g.Total(0):0.0} : {g.Total(1):0.0}");
            }
        }
        spent.Sort();
        Console.WriteLine($"the view takes {spent[spent.Count / 2]:F2} ms a frame, {spent[spent.Count * 99 / 100]:F2} at worst");
        Paper.End("Tin Bull", true, 2);
    }

    static void Shoot(BullView view, Action hud, string name, string about)
    {
        UI.Drawn.Clear(); GUI.matrix = Matrix4x4.identity;
        if (hud != null) { Letters.Board(); hud(); Console.WriteLine($"{name}: the HUD is {UI.Drawn.Count} pieces"); }
        Paper.Shoot(view.Eye.World, name, about, GameObject.All.SelectMany(o => o.Parts).OfType<BullPage>().First());
    }

    /// <summary>For the menu: a furious bull on its hind legs, with red on it.</summary>
    static void Stage(BullView view, int seed)
    {
        var g = new Match(seed);
        var brains = new[] { new Brain(1f, 3), new Brain(1f, 4) };
        view.Reset(g);
        for (float now = 0f; now < 200f; now += Rules.Frame)
        {
            g.Step(Stick.Unpack(brains[0].Think(g, 0).Pack()), Stick.Unpack(brains[1].Think(g, 1).Pack()));
            foreach (var e in g.Events) view.Happen(g, e);
            g.Events.Clear();
            view.Draw(g, 1f, Rules.Frame);
            if (g.Phase == Phase.Ride && g.Rider == 0 && g.Ride > 16f && view.Beast.Pitch < -24f) break;
        }
        Shoot(view, null, "stage", $"after {g.Ride:F1} s");
    }

    static void Sounds(string into)
    {
        void Write(string name, float[] v)
        {
            using var w = new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(into, name + ".wav")));
            w.Write("RIFF".ToCharArray()); w.Write(36 + v.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(32000); w.Write(64000); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(v.Length * 2);
            foreach (float s in v) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32000f));
        }
        System.Threading.Tasks.Parallel.For(0, (int)Snd.Count, k => Write(((Snd)k).ToString(), BullSounds.Make((Snd)k)));
        var layers = BullMusic.All();
        for (int k = 0; k < layers.Length; k++) Write("Music" + k, layers[k]);
    }
}
