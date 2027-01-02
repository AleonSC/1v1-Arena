using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Den.Sim;
using UnityEngine;

/// <summary>
/// Some moments out of Sold Separately, limb by limb, each standing at the origin and looking along +z: Art/SoldSeparately/work/poses.json.
/// Art/SoldSeparately/menu.py makes the menu's picture of two of them, without Unity.
/// </summary>
static class Poses
{
    static string List(params float[] v) => "[" + string.Join(",", v.Select(f => f.ToString("R", CultureInfo.InvariantCulture))) + "]";
    static string Spot(Vector3 p, Quaternion q) => List(p.x, p.y, p.z, q.x, q.y, q.z, q.w);

    static string One(Dodger d)
    {
        var s = new Stance();
        s.Take(d);
        return "{\"limbs\":[" + string.Join(",", Enumerable.Range(0, Frame.Limbs).Select(i => Spot(s.At[i], s.Turn[i]))) + "],\"gun\":" + Spot(s.Gun, s.GunTurn) + ",\"size\":" + Stance.GunSize.ToString(CultureInfo.InvariantCulture)
            + ",\"eyes\":" + s.Eyes.ToString(CultureInfo.InvariantCulture) + ",\"mouth\":\"" + s.Mouth + "\",\"angry\":" + (s.Angry ? "true" : "false") + "}";
    }

    static void Main()
    {
        var eyes = new Vector3(0f, 0.95f, 5.4f);
        var all = new Dictionary<string, string>
        {
            ["shoot"] = One(new Dodger { T = 1f, Holds = 1f, Aiming = 1f, Yaw = 1f, Pitch = 1.5f, Kick = 0.25f, Squeeze = 0.6f, Eyes = eyes }),
            ["bend"] = One(new Dodger { T = 1f, Now = Dodge.Plant, For = 1f, Lean = new Vector2(0.12f, -1.05f), Eyes = eyes }),
            ["sway"] = One(new Dodger { T = 1f, Now = Dodge.Plant, For = 1f, Lean = new Vector2(1f, 0f), Eyes = eyes }),
            ["duck"] = One(new Dodger { T = 1f, Low = 1f, Eyes = eyes }),
            ["ready"] = One(new Dodger { T = 1f, Eyes = eyes }),
        };
        string work = Environment.GetEnvironmentVariable("FOAM_WORK") ?? Path.Combine(Folder(), "..", "..", "Art", "SoldSeparately", "work");
        Directory.CreateDirectory(work);
        File.WriteAllText(Path.Combine(work, "poses.json"), "{\n" + string.Join(",\n", all.Select(p => "\"" + p.Key + "\":" + p.Value)) + "\n}\n");
        Console.WriteLine(string.Join(" ", all.Keys));
    }

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);
}
