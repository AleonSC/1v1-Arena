// Lets two bots rob the house and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Collections.Generic;
using System.Linq;
using Robbers;
using Robbers.Sim;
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
        System.IO.File.Copy(System.IO.Path.Combine(Resources.Folder, "Fonts/FontdinerSwanky-Regular.ttf"), System.IO.Path.Combine(args[1], "font.ttf"), true);
        Letters.Load(System.IO.Path.Combine(args[1], "font.ttf"));
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var g = new Game(seed);
        var brains = new[] { new Brain(skill, 3), new Brain(skill, 4) };
        var view = new RobbersView(new GameObject("Game").transform);
        var hud = new RobbersHud();
        view.Reset(g); hud.Reset(g);
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");

        var wanted = args.Skip(7).Select(w =>
        {
            var more = w.Split('+'); var which = more[0].Split(':');
            return (Name: w.Replace(':', '-'), What: which[0], Count: which.Length > 1 ? int.Parse(which[1]) : 1, After: more.Length > 1 ? float.Parse(more[1]) : 0f, IsTime: float.TryParse(which[0], out float t), Time: t);
        }).ToList();
        var due = wanted.Where(w => w.IsTime).Select(w => (w.Name, At: w.Time)).ToList();
        var counts = new Dictionary<string, int>();
        float now = 0f;
        void Hear(string what) { counts[what] = counts.TryGetValue(what, out int n) ? n + 1 : 1; foreach (var w in wanted) if (w.What == what && w.Count == counts[what]) due.Add((w.Name, now + w.After)); }
        while (now < Rules.Seconds + 12f && (due.Count > 0 || wanted.Any(w => !w.IsTime && (!counts.TryGetValue(w.What, out int n) || n < w.Count))))
        {
            Stick a = Stick.Unpack(brains[0].Think(g, 0).Pack()), b = Stick.Unpack(brains[1].Think(g, 1).Pack());
            bool ended = g.Over;
            g.Step(ended ? default : a, ended ? default : b);
            view.Tick(g);
            foreach (var e in g.Events) { view.Happen(g, e, me); hud.Happen(g, e, me); Hear(e.Kind.ToString()); if (e.Kind.ToString() == "Shove" && e.Who == me) Hear("MyShove"); }
            g.Events.Clear();
            if (g.Over && !ended) Hear("over");
            now += Rules.Frame;
            Time.time = Time.unscaledTime = now; Time.deltaTime = Rules.Frame;
            var stick = me == 1 ? b : a;
            view.Draw(g, me, stick.Aim, 1f, true, Rules.Frame);
            hud.Tick(g, me, Rules.Frame);
            foreach (var d in due.Where(d => d.At <= now).ToList())
            {
                due.Remove(d);
                UI.Drawn.Clear(); GUI.matrix = Matrix4x4.identity;
                Letters.Board();
                hud.Draw(g, view, me, now > 3f);
                Paper.Shoot(view.Eye.World, d.Name, $"{now:F1} s  ${g.P[0].Banked} : ${g.P[1].Banked}", GameObject.All.SelectMany(o => o.Parts).OfType<RobbersPage>().First());
            }
        }
        Paper.End("Robbers and Robbers", true);
    }
}
