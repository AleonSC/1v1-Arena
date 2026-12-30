using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Cubes.Sim;
using Den.Sim;
using UnityEngine;

/// <summary>
/// Plays Cube Rage to a few good moments and writes down where everything is then: every limb, both cubes and all their pieces, each
/// in its player's own frame. Art/CubeRage/look.py and menu.py make pictures of them. An argument sets how wide the picture is next
/// to its height, for where they look from (1.6).
/// </summary>
static class Poses
{
    static float aspect = 1.6f;

    static string List(params float[] v) => "[" + string.Join(",", v.Select(f => f.ToString("R", CultureInfo.InvariantCulture))) + "]";
    static string Spot(Vector3 p, Quaternion q) => List(p.x, p.y, p.z, q.x, q.y, q.z, q.w);

    static void Run(Table t, float seconds) { for (float s = 0f; s < seconds; s += 1f / 60f) t.Step(1f / 60f); }
    static void Fit(Table t, int who, int piece, int slot, int twist = 0)
    {
        t.Do(who, new Order { Verb = Verb.Take, What = piece });
        t.Do(who, new Order { Verb = Verb.Fit, What = slot, Twist = twist });
    }
    static void Act(Table t, int who) => t.Do(who, new Order { Verb = Verb.Act });

    /// <summary>Red has six in, one that's wrong and one in their hand. Blue has four.</summary>
    static void Halfway(Table t)
    {
        Run(t, 2.4f);
        foreach (int n in new[] { 2, 3, 6, 8, 9, 14 }) Fit(t, 0, n, n);
        Fit(t, 0, 12, 13, 1);
        foreach (int n in new[] { 0, 1, 4, 10 }) Fit(t, 1, n, n);
        t.Do(0, new Order { Verb = Verb.Take, What = 7 });
        t.Steer(0, new Hand { At = new Vector2(0.10f, 0.27f), High = 0.15f, Twist = 1 });
        t.Steer(1, new Hand { At = t.Sides[1].Pieces[17].At, High = 0.055f });
    }

    static void Finished(Table t)
    {
        Run(t, 2.4f);
        for (int n = 0; n < Puzzle.Pieces; n++) Fit(t, 0, n, n);
        foreach (int n in new[] { 0, 1, 4, 10 }) Fit(t, 1, n, n);
        Run(t, 1f);
    }

    /// <summary>thumped, hit, lefty: as in Body. The last two are red's.</summary>
    static string Scene(Action<Table> play, float thumped = 9f, float hit = 9f, float lefty = 0f)
    {
        var table = new Table(5);
        play(table);
        return "{\"sides\":[" + One(table, 0, thumped, hit, lefty) + "," + One(table, 1, thumped, 9f, 0f) + "]}";
    }

    static string One(Table table, int who, float thumped, float hit, float lefty)
    {
        var side = table.Sides[who];
        float time = 3.3f + who * 1.7f;
        Vector3 cube = Body.Cube(table, who, time, Puzzle.Held(side.Hand.View), thumped, out Quaternion turn);
        var tip = new Vector3(side.Hand.At.x, Rules.High + side.Hand.High, side.Hand.At.y);
        var stance = new Stance();
        var body = Body.Do(table, who, time, cube, tip, new Vector3(0f, 1.12f, 2f * Rules.Middle - 0.1f), hit, lefty);
        stance.Take(body);
        var eye = Body.Eye(table, who, aspect);
        var pieces = new List<string>();
        for (int n = 0; n < Puzzle.Pieces; n++)
        {
            var p = side.Pieces[n];
            if (p.Where == Where.Loose)
            {
                Vector3 at = Table.Path(p, table.Clock, out float tumble) + Vector3.up * Rules.High;
                pieces.Add(Spot(at, Q.Axis(tumble * 700f, 0.6f, 0.3f, 0.74f) * Puzzle.Rest(n, p.Twist, p.Yaw)));
            }
            else if (p.Where == Where.Held) pieces.Add(Spot(body.TipR + new Vector3(-0.004f, -0.012f, 0.016f), Puzzle.Rest(n, side.Hand.Twist, 0f)));
            else
            {
                int slot = p.Where == Where.Whole ? n : p.Slot;
                pieces.Add(Spot(cube + turn * (Puzzle.Cells[slot] * Rules.Unit), turn * Puzzle.Turn(slot, p.Where == Where.Whole ? 0 : p.Twist)));
            }
        }
        return "{\"eye\":" + List(eye.At.y, eye.At.z, eye.Down, eye.Wide)
             + ",\"limbs\":[" + string.Join(",", stance.At.Zip(stance.Turn, Spot)) + "],\"long\":" + List(stance.LongL, stance.LongR)
             + ",\"mouth\":\"" + stance.Mouth + "\",\"angry\":" + (stance.Angry ? "true" : "false")
             + ",\"core\":" + Spot(cube, turn) + ",\"pieces\":[" + string.Join(",", pieces) + "]}";
    }

    static void Main(string[] args)
    {
        if (args.Length > 0) aspect = float.Parse(args[0], CultureInfo.InvariantCulture);
        var scenes = new Dictionary<string, string>
        {
            ["ready"] = Scene(t => { }),
            ["lift"] = Scene(t => Run(t, 0.8f)),
            ["slam"] = Scene(t => Run(t, 0.97f)),
            ["burst"] = Scene(t => Run(t, 1.12f)),
            ["menu"] = Scene(t => Run(t, 1.24f)),
            ["free"] = Scene(t => Run(t, 2.3f)),
            ["build"] = Scene(Halfway),
            ["reach"] = Scene(t => { Halfway(t); t.Steer(0, new Hand { At = new Vector2(-0.33f, 0.4f), High = 0.05f }); t.Steer(1, new Hand { At = new Vector2(0.38f, 0.5f), High = 0.05f }); }, lefty: 1f),
            ["threat"] = Scene(t => { Halfway(t); t.Sides[1].Charge = 1f; Act(t, 1); Run(t, 0.3f); }),
            ["fist"] = Scene(t => { Halfway(t); t.Sides[1].Charge = 1f; Act(t, 1); Run(t, 0.3f); Act(t, 0); Run(t, 0.15f); }),
            ["thump"] = Scene(t => { Halfway(t); t.Sides[1].Charge = 1f; Act(t, 1); Run(t, Rules.WindUp + 0.08f); }, 0.08f, 0.08f),
            ["won"] = Scene(Finished),
        };
        string work = Path.Combine(Folder(), "..", "..", "Art", "CubeRage", "work");
        Directory.CreateDirectory(work);
        File.WriteAllText(Path.Combine(work, "scenes.json"), "{" + string.Join(",", scenes.Select(s => "\"" + s.Key + "\":" + s.Value)) + "}");
        Console.WriteLine(string.Join(" ", scenes.Keys));
    }

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);
}
