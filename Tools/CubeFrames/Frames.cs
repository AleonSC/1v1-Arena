using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Cubes;
using Cubes.Sim;
using UnityEngine;

/// <summary>Plays Cube Rage to a few moments and writes down what its HUD draws over them, for frames.py.</summary>
static class Frames
{
    const float Dt = 1f / 60f;
    static Table table;
    static CubeHud hud;

    static void Run(float seconds)
    {
        for (float s = 0f; s < seconds; s += Dt)
        {
            table.Step(Dt);
            foreach (var m in table.Moments) hud.React(table, m);
            table.Moments.Clear();
            hud.Update(table, Dt);
            Time.time = Time.unscaledTime += Dt;
        }
    }
    static void Do(int who, Verb verb, int what = 0, int twist = 0) => table.Do(who, new Order { Verb = verb, What = what, Twist = twist });
    static void Fit(int who, params int[] pieces) { foreach (int n in pieces) { Do(who, Verb.Take, n); Do(who, Verb.Fit, n); } }

    /// <summary>As in Tools/CubePoses, which made what's behind it.</summary>
    static void Halfway()
    {
        Run(2.4f);
        Fit(0, 2, 3, 6, 8, 9, 14); Fit(1, 0, 1, 4, 10);
        Do(0, Verb.Take, 7);
        Run(2f);
    }
    static void Fist(int who) { table.Sides[who].Charge = 1f; Do(who, Verb.Act); }

    static readonly Dictionary<string, Action> moments = new Dictionary<string, Action>
    {
        ["smash"] = () => Run(1.45f),
        ["free"] = () => Run(4f),
        ["hold"] = () => { Run(4f); Do(0, Verb.Take, 7); Run(0.5f); },
        ["fitted"] = () => { Halfway(); table.Sides[0].Charge = 0.55f; Do(0, Verb.Fit, 7); Run(0.08f); },
        ["ready"] = () => { Halfway(); table.Sides[0].Charge = 1f; table.Sides[1].Charge = 1f; Run(0.1f); },
        ["threat"] = () => { Halfway(); Fist(1); Run(0.3f); },
        ["early"] = () => { Halfway(); table.Sides[0].Charge = 0.4f; Do(0, Verb.Act); Run(0.15f); },
        ["numb"] = () => { Halfway(); table.Sides[0].Charge = 0.4f; Do(0, Verb.Act); Run(0.1f); Fist(1); Run(0.3f); },
        ["braced"] = () => { Halfway(); Fist(1); Run(0.3f); Do(0, Verb.Act); Run(0.1f); },
        ["shaken"] = () => { Halfway(); Fist(1); Run(Rules.WindUp + 0.2f); },
        ["close"] = () => { Halfway(); Fit(1, Enumerable.Range(0, 17).ToArray()); Run(0.5f); },
        ["won"] = () => { Halfway(); Do(0, Verb.Fit, 7); Fit(0, Enumerable.Range(0, 20).ToArray()); Run(0.8f); },
        ["pad"] = () => { Run(4f); Do(0, Verb.Take, 12); Run(0.5f); },
    };

    static void Main(string[] args)
    {
        string to = args[0];
        Screen.width = int.Parse(args[1]); Screen.height = int.Parse(args[2]);
        foreach (var m in moments)
        {
            if (args.Length > 3 && !args.Skip(3).Contains(m.Key)) continue;
            Controls.OnPad = m.Key == "pad";
            Time.time = Time.unscaledTime = 12f;
            table = new Table(5); hud = new CubeHud(0);
            var hand = new Pointer(0);
            // The mouse has been moved, so that there is no cursor of the game's own.
            if (!Controls.OnPad) hand.Update(table, new Sight { Aspect = 1.6f }, new Cubes.Sim.Touch { HasMouse = true, Mouse = new Vector2(0.1f, 0.1f) }, o => false, Dt);
            m.Value();
            GUI.Shown.Clear();
            UI.Begin();
            hud.Draw(table, new[] { hand, null });
            File.WriteAllText(Path.Combine(to, m.Key + ".json"), "[" + string.Join(",\n", GUI.Shown) + "]");
        }
        File.WriteAllText(Path.Combine(to, "pictures.json"), JsonSerializer.Serialize(GUI.Pictures.Select(p => new { w = p.width, h = p.height, px = Convert.ToBase64String(p.Pixels.SelectMany(c => new[] { c.r, c.g, c.b, c.a }).ToArray()) })));
    }
}
