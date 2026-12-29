using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TrafficStop;
using TrafficStop.Sim;
using UnityEngine;

/// <summary>
/// Pictures of Probable Cause without Unity: the real rules, bots, poses, view and shaders, drawn by see.py.
///   python models.py                                 once, and after changing a model
///   dotnet run -- list [seed]                        what happens when in a round of two bots
///   dotnet run -- [seed] [seconds] [frames] [a second] [whose eyes: driver, officer or both]
///   python see.py [folder] [width]                   draws them
/// The driver is player 1 (red), the officer player 2 (blue).
/// </summary>
static class Frames
{
    const float Dt = 1f / 60f;

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        bool list = args.Length > 0 && args[0] == "list";
        if (list) args = args.Skip(1).ToArray();
        float A(int i, float or) => args.Length > i ? float.Parse(args[i]) : or;
        int seed = (int)A(0, 7f), count = (int)A(2, 1f);
        float from = A(1, 60f), rate = A(3, 12f);
        string whose = args.Length > 4 ? args[4] : "both";

        var sim = new StopSim(seed);
        var driver = new DriverBrain(sim, 0.8f, seed + 1);
        var officer = new OfficerBrain(sim, 0.8f, seed + 2);
        var now = new CauseState();
        var root = new GameObject("Round").transform;
        var view = list ? null : new CauseView(root, 1);
        now.Take(sim, 1, 0f);
        view?.Update(now, 0f);

        float after = 0f, next = from;
        int heard = 0, made = 0;
        string was = "";
        for (int n = 0; n < 60 * 260 && after < 8f && (list || made < count); n++)
        {
            if (sim.Outcome == 0) sim.Tick(driver.Think(Dt), officer.Think(Dt), Dt); else after += Dt;
            now.Take(sim, 1, 1f);
            if (sim.Outcome != 0) now.Time = sim.Time + after;
            float t = n * Dt;
            if (list)
            {
                for (; heard < sim.MomentCount; heard++) { var m = sim.Moments[heard % StopSim.Kept]; if (m.Kind != Happening.Step) Console.WriteLine($"{t,7:0.00}  {m.Kind} {m.What:0.##}"); }
                var o = now.Officer; var d = now.Driver;
                string state = $"{now.Phase} {now.Step} tool {now.Tool} | driver {d.Doing} {d.Which}{(d.Holding ? " holding" : "")}{(d.Low > 0.5f ? " low" : "")} | officer {now.Reach} aim {o.Aim}{(o.Low > 0.5f ? " low" : "")} {(o.At.x < 0f ? "left" : "right")} | {now.Trouble}";
                if (state != was) Console.WriteLine($"{t,7:0.00}      {was = state}");
                continue;
            }
            view.Update(now, Dt);
            if (t + 1e-4f < next) continue;
            next += 1f / rate; made++;
            foreach (var cam in GameObject.All.Select(g => g.GetComponent<Camera>()).Where(c => c != null && c.enabled).ToArray())
            {
                int player = cam.GetComponent<PlayerView>().Player;
                if (whose != "both" && whose != (player == 1 ? "officer" : "driver")) continue;
                GameManager.Whose = player;
                // The officer's torch shines from another spot for whoever holds it.
                if (whose != "driver") view.Update(now, 0f);
                var before = cam.GetComponent<CauseLens>().Before;
                before(); before(); // one mirror at a time
                var post = cam.GetComponent<PostFx>();
                Scene.Shoot(cam, $"\"out\":\"{made - 1:000}-{(player == 1 ? "officer" : "driver")}\",\"vignette\":{post.Vignette:0.###},\"grain\":{post.Grain:0.####},\"fringe\":{post.Fringe:0.###},");
            }
        }
        if (list) return;
        File.WriteAllText(Path.Combine(Scene.Folder, "frames.json"), "[" + string.Join(",\n", Scene.Shots) + "]");
        Console.WriteLine($"{made} moments, {Scene.Shots.Count} pictures to draw");
    }
}
