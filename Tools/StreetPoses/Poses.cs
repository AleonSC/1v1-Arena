using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Den.Sim;

/// <summary>Writes down who's out in the street at one moment, for Art/Den/streetlook.py: Art/Den/work/street.json (or in DEN_WORK).</summary>
static class Poses
{
    static string N(double v) => v.ToString("0.####", CultureInfo.InvariantCulture);

    static void Main(string[] args)
    {
        double time = 1_700_000_000.0 + (args.Length > 0 ? double.Parse(args[0], CultureInfo.InvariantCulture) : 0.0);
        var all = new List<Traffic.Mover>();
        Traffic.Now(time, all);
        string One(Traffic.Mover m)
        {
            var gait = Traffic.Gait(m.Model, m.Gone);
            return $"{{\"model\":\"{m.Model}\",\"kind\":{m.Kind},\"at\":[{N(m.At.x)},{N(m.At.y)},{N(m.At.z)}],\"turn\":{N(m.Turn)},\"climb\":{N(m.Climb)},\"there\":{N(m.There)},\"brake\":{N(m.Brake)},\"seed\":{N(m.Seed)},\"tint\":\"#{m.Tint:x6}\",\"trim\":\"#{m.Trim:x6}\","
                + $"\"rolled\":{N(m.Gone / Traffic.Wheel(m.Model) % (Math.PI * 2.0))},\"step\":{N(gait.x)},\"swing\":{N(gait.y)},\"elbow\":{N(gait.z)}}}";
        }
        string folder = Environment.GetEnvironmentVariable("DEN_WORK") ?? Path.Combine("..", "..", "Art", "Den", "work");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "street.json"), "{\"cars\":[" + string.Join(",\n", all.Where(m => m.Kind == 1).Select(One)) + "],\n\"folk\":[" + string.Join(",\n", all.Where(m => m.Kind != 1).Select(One)) + "]}\n");
        Console.WriteLine($"{all.Count} on their way");
        foreach (var m in all.Where(m => Math.Abs(m.At.x) < 30 && m.At.z < 30)) Console.WriteLine($"{m.Model} {m.At} {m.Turn:0}");
    }
}
