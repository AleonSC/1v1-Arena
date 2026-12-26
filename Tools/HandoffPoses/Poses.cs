using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Bridge.Sim;
using Den.Sim;
using UnityEngine;

/// <summary>
/// Plays the Handoff to a few good moments and writes down where everything is then: the camera, every limb, both cases and what's in
/// them. Art/Handoff/look.py and menu.py make pictures of them. An argument sets how wide the picture is next to its height (1.778).
/// </summary>
static class Poses
{
    const float Dt = 1f / 60f;
    static float aspect = 16f / 9f;

    static string List(params float[] v) => "[" + string.Join(",", v.Select(f => f.ToString("R", CultureInfo.InvariantCulture))) + "]";
    static string Spot(Vector3 p, Quaternion q) => List(p.x, p.y, p.z, q.x, q.y, q.z, q.w);
    static string Yes(bool b) => b ? "true" : "false";

    /// <summary>until: seconds from the start of the last stage it gets to.</summary>
    static string Scene(Stage stage, float until, bool red = true, bool blue = true, Action<Deal> talk = null, float eager = 0f)
    {
        var deal = new Deal(4);
        while (deal.Stage == Stage.Walk && stage != Stage.Walk) deal.Step(Dt);
        if (stage != Stage.Walk) { deal.Do(0, red ? Press.Full : Press.Empty); deal.Do(1, blue ? Press.Full : Press.Empty); }
        talk?.Invoke(deal);
        while (deal.Stage != stage || deal.Since < until) deal.Step(Dt);
        float time = deal.Since + (int)stage * 23.2f;
        var eye = Bridge.Sim.Scene.Eye(deal, time, aspect);
        string One(int who)
        {
            var stance = new Stance();
            stance.Take(Bridge.Sim.Scene.Act(deal, who, time, eager, 0f));
            return "{\"root\":" + Spot(Bridge.Sim.Scene.At(deal, who), Bridge.Sim.Scene.Facing(deal, who))
                 + ",\"limbs\":[" + string.Join(",", stance.At.Zip(stance.Turn, Spot)) + "],\"long\":" + List(stance.LongL, stance.LongR)
                 + ",\"mouth\":\"" + stance.Mouth + "\",\"angry\":" + Yes(stance.Angry) + ",\"eyes\":" + List(stance.Eyes) + "}";
        }
        string Bag(int whose)
        {
            var c = Bridge.Sim.Scene.Case(deal, whose, time, eager, 0f);
            Vector3 moth = Bridge.Sim.Scene.Moth(deal, whose, time);
            return "{\"at\":" + Spot(c.At, c.Turn) + ",\"lid\":" + List(c.Lid) + ",\"full\":" + Yes(deal.Sides[whose].Full) + ",\"open\":" + Yes(deal.Open) + ",\"moth\":" + List(moth.x, moth.y, moth.z) + "}";
        }
        return "{\"time\":" + List(time) + ",\"after\":" + List(deal.Open ? deal.Since - Rules.OpenAt : 0f) + ",\"eye\":" + List(eye.At.x, eye.At.y, eye.At.z, eye.Down, eye.Wide)
             + ",\"sides\":[" + One(0) + "," + One(1) + "],\"cases\":[" + Bag(0) + "," + Bag(1) + "]}";
    }

    static void Main(string[] args)
    {
        if (args.Length > 0) aspect = float.Parse(args[0], CultureInfo.InvariantCulture);
        Action<Deal> say = d => { d.Do(0, Press.Promise); d.Do(1, Press.Doubt); };
        var scenes = new Dictionary<string, string>
        {
            ["start"] = Scene(Stage.Walk, 0f),
            ["walk"] = Scene(Stage.Walk, 1.5f),
            ["talk"] = Scene(Stage.Talk, 0.6f, talk: say),
            ["ready"] = Scene(Stage.Talk, 17.5f, eager: 1f),
            ["trade"] = Scene(Stage.Swap, 1.5f, eager: 1f),
            ["leave"] = Scene(Stage.Swap, 2.4f, eager: 1f),
            ["wait"] = Scene(Stage.Swap, 4.1f, eager: 1f),
            ["trust"] = Scene(Stage.Swap, 6.1f, eager: 1f),
            ["sold"] = Scene(Stage.Swap, 5.6f, true, false, eager: 1f),
            ["sulk"] = Scene(Stage.Swap, 6.9f, true, false, eager: 1f),
            ["none"] = Scene(Stage.Swap, 6.2f, false, false, eager: 1f),
        };
        string work = Path.Combine(Folder(), "..", "..", "Art", "Handoff", "work");
        Directory.CreateDirectory(work);
        File.WriteAllText(Path.Combine(work, "scenes.json"), "{" + string.Join(",", scenes.Select(s => "\"" + s.Key + "\":" + s.Value)) + "}");
        Console.WriteLine(string.Join(" ", scenes.Keys));
    }

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);
}
