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
///   dotnet run -- menu [seed] [seconds] [eye x y z] [at x y z] [angle]   the menu's picture, for python see.py menu
/// The driver is player 1 (red), the officer player 2 (blue).
/// </summary>
static class Frames
{
    const float Dt = 1f / 60f;

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        bool list = args.Length > 0 && args[0] == "list";
        bool menu = args.Length > 0 && args[0] == "menu";
        if (list || menu) args = args.Skip(1).ToArray();
        float A(int i, float or) => args.Length > i ? float.Parse(args[i]) : or;
        int seed = (int)A(0, 7f), count = (int)A(2, 1f);
        float from = A(1, 60f), rate = A(3, 12f);
        string whose = args.Length > 4 ? args[4] : "both";
        if (menu) count = 1;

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
            if (menu) { Cover(view, now, root, new Vector3(A(2, -0.62f), A(3, 1.50f), A(4, 3.4f)), new Vector3(A(5, -0.62f), A(6, 1.42f), A(7, 0f)), A(8, 35f)); continue; }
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

    /// <summary>
    /// The two of them from in front of the car, with a light on them. Layers: what's behind, the car with its driver, the officer;
    /// and what's behind once more in the red and in the blue of the strobes.
    /// </summary>
    static void Cover(CauseView view, CauseState now, Transform root, Vector3 eye, Vector3 at, float angle)
    {
        var cam = GameObject.All.Select(g => g.GetComponent<Camera>()).First(c => c != null && c.GetComponent<PlayerView>()?.Player == 0);
        GameManager.Whose = 0;
        const System.Reflection.BindingFlags own = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var night = typeof(CauseView).GetField("night", own).GetValue(view); var beat = typeof(CauseNight).GetField("beat", own);
        foreach (float strobe in new[] { 0.01f, 0.2f, 0.7f })
        {
        beat.SetValue(night, strobe);
        view.Update(now, 0f);
        cam.GetComponent<CauseLens>().Before(); // the officer, whole
        foreach (var r in root.gameObject.GetComponentsInChildren<MeshRenderer>(true))
        {
            var top = r.transform; while (top.parent != root && top.parent != null) top = top.parent;
            if (top.name.StartsWith("Driver")) { if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off) r.enabled = false; else r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
            if (r.name == "Dice" || r.name == "MirrorGlass" || r.name == "Lid" + Car.Mirror) r.enabled = false; // they'd hang right in front of the package
            Scene.Layers[r.gameObject] = top.name.StartsWith("Officer") || top.name == "Lost hat" ? 2 : top.name.StartsWith("Driver") || top.name == "Wagon" ? 1 : 0;
        }
        void Lamp(string name, float x, float y, float z, float w) { var all = Shader.Globals[name]; all[40] = x; all[41] = y; all[42] = z; all[43] = w; }
        Lamp("_CauseLamp", -0.9f, 2.3f, 4.2f, 9f); Lamp("_CauseLampLook", 0f, 0f, 9f, 0f); // the one that's there for an arrest
        cam.transform.position = eye; cam.transform.rotation = Quaternion.LookRotation(at - eye); cam.fieldOfView = angle; cam.aspect = 1f;
        Scene.Shoot(cam, "\"out\":\"Menu\",\"vignette\":0,\"grain\":0.035,\"fringe\":0,");
        }
    }
}
