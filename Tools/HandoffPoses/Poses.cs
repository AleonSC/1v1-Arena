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
/// them. Art/TheHandoff/look.py and menu.py make pictures of them. An argument sets how wide the picture is next to its height (1.778).
/// With "film" as the argument it writes down whole handoffs, picture by picture, one for each way it can end.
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
        float[] keen = { eager, eager }, still = new float[2];
        return Picture(deal, deal.Since + (int)stage * 23.2f, keen, still, new[] { new Stance(), new Stance() });
    }

    static string Picture(Deal deal, float time, float[] eager, float[] fresh, Stance[] bodies)
    {
        var eye = Bridge.Sim.Scene.Eye(deal, time, aspect);
        string One(int who)
        {
            var stance = bodies[who];
            stance.Take(Bridge.Sim.Scene.Act(deal, who, time, Q.Ease(eager[who]), fresh[who]));
            return "{\"root\":" + Spot(Bridge.Sim.Scene.At(deal, who), Bridge.Sim.Scene.Facing(deal, who))
                 + ",\"limbs\":[" + string.Join(",", stance.At.Zip(stance.Turn, Spot)) + "],\"long\":" + List(stance.LongL, stance.LongR)
                 + ",\"mouth\":\"" + stance.Mouth + "\",\"angry\":" + Yes(stance.Angry) + ",\"eyes\":" + List(stance.Eyes) + "}";
        }
        string Bag(int whose)
        {
            var c = Bridge.Sim.Scene.Case(deal, whose, time, Q.Ease(eager[whose]), fresh[whose]);
            Vector3 moth = Bridge.Sim.Scene.Moth(deal, whose, time);
            return "{\"at\":" + Spot(c.At, c.Turn) + ",\"lid\":" + List(c.Lid) + ",\"full\":" + Yes(deal.Sides[whose].Full) + ",\"open\":" + Yes(deal.Open) + ",\"moth\":" + List(moth.x, moth.y, moth.z) + "}";
        }
        return "{\"time\":" + List(time) + ",\"after\":" + List(deal.Open ? deal.Since - Rules.OpenAt : 0f) + ",\"eye\":" + List(eye.At.x, eye.At.y, eye.At.z, eye.Down, eye.Wide)
             + ",\"sides\":[" + One(0) + "," + One(1) + "],\"cases\":[" + Bag(0) + "," + Bag(1) + "]}";
    }

    /// <summary>All of it, with a short talk, as BridgeView.cs shows it. from: the first moment of the swap that's wanted; before 0, everything.</summary>
    static string Film(bool red, bool blue, float from, float rate)
    {
        var deal = new Deal(4);
        float[] eager = new float[2], fresh = new float[2];
        int[] picks = new int[2];
        var bodies = new[] { new Stance { Steadies = true }, new Stance { Steadies = true } };
        var pictures = new List<string>();
        // When somebody does something, in seconds since the talk began.
        var script = new List<(float at, int who, Press press)> { (1.0f, 0, Press.Promise), (2.6f, 1, red ? Press.Full : Press.Empty), (3.2f, 1, Press.Doubt), (6.6f, 0, Press.Ready), (8.2f, 1, Press.Ready), (8.9f, 1, Press.Promise) };
        float time = 0f, due = 0f;
        while (!deal.Over)
        {
            while (deal.Stage == Stage.Talk && script.Count > 0 && deal.Since >= script[0].at) { deal.Do(script[0].who, script[0].press); script.RemoveAt(0); }
            if (deal.Stage != Stage.Walk) { deal.Sides[0].Full = red; deal.Sides[1].Full = blue; }
            deal.Step(Dt); time += Dt;
            for (int p = 0; p < 2; p++)
            {
                ref var side = ref deal.Sides[p];
                eager[p] = Mathf.MoveTowards(eager[p], side.Ready && deal.Stage != Stage.Walk || deal.Stage == Stage.Swap ? 1f : 0f, Dt * 2.6f);
                fresh[p] = Mathf.MoveTowards(fresh[p], 0f, Dt * 3.2f);
                if (side.Picks != picks[p]) { picks[p] = side.Picks; fresh[p] = 1f; }
            }
            string now = Picture(deal, time, eager, fresh, bodies);
            if (time + 1e-4f < due) continue;
            due += 1f / rate;
            if (from < 0f || deal.Stage == Stage.Swap && deal.Since >= from) pictures.Add(now);
        }
        return "[" + string.Join(",", pictures) + "]";
    }

    static void Main(string[] args)
    {
        string work = Path.Combine(Folder(), "..", "..", "Art", "TheHandoff", "work");
        Directory.CreateDirectory(work);
        if (args.Length > 0 && args[0] == "film")
        {
            float rate = args.Length > 1 ? float.Parse(args[1], CultureInfo.InvariantCulture) : 15f, open = Rules.OpenAt - 0.5f;
            File.WriteAllText(Path.Combine(work, "film.json"), "{\"rate\":" + List(rate) + ",\"trust\":" + Film(true, true, -1f, rate) + ",\"sold\":" + Film(true, false, open, rate) + ",\"none\":" + Film(false, false, open, rate) + "}");
            return;
        }
        if (args.Length > 0) aspect = float.Parse(args[0], CultureInfo.InvariantCulture);
        Action<Deal> say = d => { d.Do(0, Press.Promise); d.Do(1, Press.Doubt); };
        var scenes = new Dictionary<string, string>
        {
            ["start"] = Scene(Stage.Walk, 0f),
            ["walk"] = Scene(Stage.Walk, 1.5f),
            ["talk"] = Scene(Stage.Talk, 0.6f, talk: say),
            ["ready"] = Scene(Stage.Talk, 17.5f, eager: 1f),
            ["trade"] = Scene(Stage.Swap, Rules.MeetAt + 0.35f, eager: 1f),
            ["leave"] = Scene(Stage.Swap, Rules.LeaveAt + 0.45f, eager: 1f),
            ["wait"] = Scene(Stage.Swap, Rules.OpenAt - 0.2f, eager: 1f),
            ["trust"] = Scene(Stage.Swap, Rules.OpenAt + 1.8f, eager: 1f),
            ["sold"] = Scene(Stage.Swap, Rules.OpenAt + 1.3f, true, false, eager: 1f),
            ["sulk"] = Scene(Stage.Swap, Rules.OpenAt + 2.9f, true, false, eager: 1f),
            ["none"] = Scene(Stage.Swap, Rules.OpenAt + 2.5f, false, false, eager: 1f),
        };
        File.WriteAllText(Path.Combine(work, "scenes.json"), "{" + string.Join(",", scenes.Select(s => "\"" + s.Key + "\":" + s.Value)) + "}");
        Console.WriteLine(string.Join(" ", scenes.Keys));
    }

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);
}
