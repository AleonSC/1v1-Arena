using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Racing.Sim;
using UnityEngine;

/// <summary>Whether a circuit can be raced: the game's own drivers do three laps of it, several times over.</summary>
static class Check
{
    public static string Shape(Track t)
    {
        float tightest = t.Frames.Max(f => Math.Abs(f.curve)), low = t.Frames.Min(f => f.pos.y), high = t.Frames.Max(f => f.pos.y), steep = t.Frames.Max(f => Math.Abs(f.forward.y));
        // Where two parts of the lap come close: they need a wall's room beside each other, or a car's height above each other.
        float near = 999; string where = "";
        int n = t.Frames.Length;
        for (int i = 0; i < n; i += 3)
            for (int j = i + 60; j < n; j += 3)
            {
                if (n - j + i < 60) continue;
                Vector3 d = t.Frames[i].pos - t.Frames[j].pos;
                if (Math.Abs(d.y) > 11f) continue;
                float flat = Mathf.Sqrt(d.x * d.x + d.z * d.z);
                if (flat < near) { near = flat; where = $"{(float)i / n:F2}/{(float)j / n:F2}"; }
            }
        // Side lanes come near other parts of the lap too.
        float side = 999; string sideAt = "";
        foreach (var fork in t.Forks)
            for (float s = fork.Nose + 5; s < fork.Rejoin - 5; s += 6)
            {
                Vector3 p = t.At(fork.Lane, s).pos;
                for (int j = 0; j < n; j += 3)
                {
                    float at = j * t.Step;
                    if (Math.Abs(t.Gap(at, s)) < 120) continue;
                    Vector3 d = p - t.Frames[j].pos;
                    if (Math.Abs(d.y) > 11f) continue;
                    float flat = Mathf.Sqrt(d.x * d.x + d.z * d.z);
                    if (flat < side) { side = flat; sideAt = $"{fork.Name} {s / t.Length:F2} to {(float)j / n:F2}"; }
                }
            }
        return $"{t.Length:F0} m, tightest bend {1 / tightest:F0} m (57 is the least), {low:F0}-{high:F0} m high, steepest {steep * 100:F0}%, roads {near:F0} m apart at {where}, side lanes {side:F0} m at {sideAt}, jumps {string.Join(" ", t.Forks.Select(f => (int)(f.Rejoin - f.Nose)))}";
    }

    public static string Races(Track track, int count)
    {
        var laps = new float[count];
        var stuck = new string[count];
        var air = new float[count];
        var top = new float[count];
        var lanes = new int[count];
        var last = new float[count];
        Parallel.For(0, count, k =>
        {
            var race = new Race(track, 1f, k + 1);
            race.Computer[0] = race.Computer[1] = true;
            var idle = new CarInput[Race.Players];
            string wrong = "";
            var used = new HashSet<int>();
            while (race.Time < 240 && race.Cars.Any(c => c.finishTime < 0))
            {
                race.Step(idle);
                foreach (var c in race.Cars)
                {
                    if (c.Inside) continue;
                    track.Walls(c.pose.lane, c.pose.progress, c.pose.x, out float left, out float right, out _, out _);
                    if (c.pose.x < left - 0.01f || c.pose.x > right + 0.01f || float.IsNaN(c.pose.progress)) wrong = "through a wall";
                    used.Add(c.pose.lane);
                    if (c.airborne) air[k] += Race.Dt / Race.CarCount;
                    top[k] = Math.Max(top[k], c.along * 3.6f);
                }
            }
            int late = race.Cars.Count(c => c.finishTime < 0);
            stuck[k] = wrong + (late > 0 ? $" {late} never finished" : "");
            laps[k] = race.Cars.Where(c => c.finishTime > 0).Select(c => c.finishTime).DefaultIfEmpty(0).Min();
            lanes[k] = used.Count;
            last[k] = race.Time;
        });
        string bad = string.Join(";", stuck.Where(s => s != ""));
        return $"winner's race {laps.Min():F0}-{laps.Max():F0} s, in the air {air.Average():F1} s, top {top.Max():F0} km/h, last car home by {last.Max():F0} s of the game's 240, roads used {string.Join(" ", lanes)}, {(bad == "" ? "every car finished every race" : bad)}";
    }
}
