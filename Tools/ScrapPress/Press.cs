// Lets two bots fight in Spare Parts and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Linq;
using Scrap;
using Scrap.Sim;
using UnityEngine;

static class Pictures
{
    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(args[1]);
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        int who = GameManager.Who = int.Parse(args[4]), a = int.Parse(args[5]), b = int.Parse(args[6]);
        Resources.Folder = System.IO.Path.Combine(Environment.CurrentDirectory, Environment.GetEnvironmentVariable("SCRAP_ASSETS") ?? "Assets/Resources");
        var box = new Box(7);
        var brains = new[] { new Brain(3, 0.9f), new Brain(4, 0.9f) };
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var view = new ScrapView(new GameObject("Game").transform, who);
        var hud = new ScrapHud(who);
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");
        int seen = 0, blows = 0;
        float t = 0f;
        void Frame(bool still = false)
        {
            var pads = new Pad[2];
            if (!still && box.Phase >= Phase.Set) for (int p = 0; p < 2; p++) pads[p] = brains[p].Think(box, p);
            if (!still) box.Step(pads[0], pads[1]);
            view.Tick(box);
            for (; seen < box.Moments.Count; seen++) { var e = box.Moments[seen]; view.Happen(box, e); hud.Happen(box, e); if (e.Kind == Happening.Toll && e.What == 1) blows++; }
            Time.time = Time.unscaledTime = t += Rules.Frame;
            Time.deltaTime = Rules.Frame;
            view.Draw(box, 1f, Rules.Frame);
            hud.Update(box, Rules.Frame);
        }
        void Picture(string name) { UI.Drawn.Clear(); hud.Draw(box, view, true); Paper.Shoot(view.Camera, name, $"{box.Phase} {box.Age:F1}  {string.Join(" / ", box.Robots.Select(r => r.Condition.ToString("0.00")))}"); }

        for (int p = 0; p < 2; p++) { box.Robots[p].Build = Build.Presets[p == 0 ? a : b].Build; box.Robots[p].Repair(); box.Robots[p].Prepare(); }
        view.Jump(box);
        var wanted = args.Skip(7).ToList();
        foreach (string w in wanted.Where(w => w.StartsWith("build:")))
        {
            box.Robots[0].Row = box.Robots[1].Row = int.Parse(w.Split(':')[1]);
            for (int n = 0; n < 50; n++) Frame();
            Picture(w.Replace(':', '-'));
        }
        box.Robots[0].Row = box.Robots[1].Row = Build.Rows;
        box.Step(new Pad { Act = true }, new Pad { Act = true });
        foreach (string w in wanted.Where(w => w.StartsWith("set:")))
        {
            while (box.Phase == Phase.Set && box.Age < float.Parse(w.Split(':')[1])) Frame();
            Picture(w.Replace(':', '-'));
        }
        while (box.Phase == Phase.Set) Frame();
        foreach (string w in wanted.Where(w => w.StartsWith("blow:")))
        {
            while (box.Phase == Phase.Fight && blows < int.Parse(w.Split(':')[1])) Frame();
            for (int n = 0; n < 6; n++) Frame();
            Picture(w.Replace(':', '-'));
        }
        foreach (float at in wanted.Where(w => !w.Contains(':')).Select(float.Parse).OrderBy(w => w))
        {
            while (box.Phase == Phase.Fight && box.Age < at) Frame();
            Picture(at.ToString());
        }
        var ends = wanted.Where(w => w.StartsWith("over:")).ToList();
        if (ends.Count > 0) while (box.Phase == Phase.Fight) Frame();
        foreach (string w in ends)
        {
            while (box.Age < float.Parse(w.Split(':')[1])) Frame();
            Picture(w.Replace(':', '-'));
        }
        Paper.End("Spare Parts");
    }
}
