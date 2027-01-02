using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Neon.Sim;
using UnityEngine;

/// <summary>
/// Two moments out of Ricochet, bone by bone: red bends over backwards, and blue has just thrown. Art/Ricochet/menu.py makes the menu's
/// picture of them, without Unity.
/// </summary>
static class Poses
{
    static string Num(float v) => Math.Round(v, 5).ToString(CultureInfo.InvariantCulture);

    /// <summary>For every bone where it is, and which way its own x, y and z have been turned.</summary>
    static string Write(Runner r)
    {
        var p = new Neon.Sim.Pose();
        Stance.Set(r, p);
        IEnumerable<float> Of(Vector3 v) => new[] { v.x, v.y, v.z };
        return "[" + string.Join(",\n  ", Enumerable.Range(0, Stance.Bones).Select(k => "[" + string.Join(",", Of(p.At[k]).Concat(Of(p.Turn[k] * Vector3.right)).Concat(Of(p.Turn[k] * Vector3.up)).Concat(Of(p.Turn[k] * Vector3.forward)).Select(Num)) + "]")) + "]";
    }

    static void Main()
    {
        string work = Environment.GetEnvironmentVariable("NEON_WORK") ?? Path.Combine(Folder(), "..", "..", "Art", "Ricochet", "work");
        Directory.CreateDirectory(work);
        var red = new Runner(0) { Pos = new Vector2(0f, -2.2f), Act = Act.Plant, T = 1f, Lean = new Vector2(0.10f, -1f) };
        var blue = new Runner(1) { Pos = new Vector2(-0.9f, 1.1f), Yaw = 14f, Pitch = -4f, SinceThrow = 0.05f, Flow = new Vector2(0f, 3f), Vel = new Vector2(0f, -3f), Stride = 0.2f };
        File.WriteAllText(Path.Combine(work, "poses.json"), "{\"red\":" + Write(red) + ",\n\"blue\":" + Write(blue) + "}");
    }

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);
}
