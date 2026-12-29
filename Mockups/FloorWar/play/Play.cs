using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Toys.Sim;
using UnityEngine;

namespace Toys.Sim
{
    /// <summary>What Field.cs has numbers for in the game, out of a file.</summary>
    public static class Floor
    {
        public static Vector2[] Spots, Gates, Boxes;
        public static Cover[] Things;
        static Vector4[] wet;
        static bool[] under;

        public static void Read(string path)
        {
            var all = File.ReadAllLines(path).Select(l => l.Split(' ')).ToArray();
            float N(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            Vector2[] Points(string what) => all.Where(l => l[0] == what).Select(l => new Vector2(N(l[1]), N(l[2]))).ToArray();
            Spots = Points("spot"); Gates = Points("gate"); Boxes = Points("box");
            // Blocks can be broken, tape is low, and a video tape is too tall to see over.
            Things = all.Where(l => l[0] == "thing").Select((l, i) => new Cover
            {
                What = l[1] == "breaks" ? Prop.Blocks : l[1] == "low" ? Prop.Tape : Prop.Video, At = new Vector2(N(l[2]), N(l[3])), Turn = N(l[4]),
                Half = new Vector2(N(l[5]), N(l[6])), Round = l[7] == "1", Look = i
            }).ToArray();
            if (Things.Length > 31) throw new Exception("more things than War.Broken has bits for");
            wet = all.Where(l => l[0] == "wet").Select(l => new Vector4(N(l[1]), N(l[2]), N(l[3]), N(l[4]))).ToArray();
        }

        public static bool Wet(Vector2 p) { foreach (var w in wet) if (p.x > w.x && p.x < w.z && p.y > w.y && p.y < w.w) return true; return false; }
    }
}

static class Play
{
    static string N(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);

    static float Way(Paths paths, Vector2 a, Vector2 b)
    {
        var way = new List<Vector2>(); paths.Find(a, b, way);
        float far = 0f; foreach (var p in way) { far += (p - a).magnitude; a = p; }
        return far;
    }

    static void Main(string[] args)
    {
        Floor.Read(args[0]);
        int many = int.Parse(args[2]);
        var free = Field.Spots.Select(s => Paths.Free(s, 0)).ToArray();
        var gates = new[] { 0, 1 }.Select(s => Paths.Free(Field.Gate(s), 0)).ToArray();
        var walk = new[] { 0, 1 }.Select(s => string.Join(" ", Field.Spots.Select(p => Way(new Paths(), Field.Gate(s), p).ToString("0.00", CultureInfo.InvariantCulture)))).ToArray();
        int red = 0, blue = 0, wiped = 0, swaps = 0; float seconds = 0f, loser = 0f; var held = new float[3];
        string best = null; float most = -1f;
        for (int seed = 1; seed <= many; seed++)
        {
            // Each battle twice, with the bots' own dice changed over: otherwise one of the two sides has the luckier ones.
            int flip = seed % 2; var war = new War((seed + 1) / 2); war.Hush();
            General a = new General(war, 0, 0.8f, war.Seed * 7 + 1 + flip), b = new General(war, 1, 0.8f, war.Seed * 7 + 2 - flip);
            var was = new[] { -1, -1, -1 }; int n = 0;
            while (war.Winner < 0)
            {
                a.Think(War.Dt); b.Think(War.Dt); war.Step(); n++;
                for (int i = 0; i < 3; i++) { if (war.Owner[i] >= 0) held[i] += War.Dt; if (war.Owner[i] != was[i]) { if (was[i] >= 0) swaps++; was[i] = war.Owner[i]; } }
                // A good moment for a picture: nearly everybody there, a lot of them shooting, near each other, and at more than one of the spots.
                if (seed <= 24 && n > 1200 && n % 6 == 0)
                {
                    float good = war.Men.Count(m => m.Here) * 0.35f + war.Men.Count(m => m.Act == Act.Shoot && m.ActT < 0.25f) + war.Men.Count(m => m.Act == Act.Throw) * 2f
                        + war.Men.Count(m => m.Here && war.Men.Any(o => o.Here && o.Side != m.Side && (o.At - m.At).magnitude < 0.8f)) * 0.30f + war.Owner.Distinct().Count() * 1.0f - (war.Broken != 0 ? 0f : 0.5f)
                        + Field.Spots.Sum(p => new[] { 0, 1 }.All(k => war.Men.Any(m => m.Here && m.Side == k && (m.At - p).magnitude < 0.42f)) ? (p == Field.Spots[1] ? 5f : 3f) : 0f);
                    if (good > most) { most = good; best = Moment(war, seed, n / 60f); }
                }
            }
            if (war.Winner == 0) red++; else if (war.Winner == 1) blue++;
            if (war.WipedOut) wiped++;
            seconds += n / 60f; loser += Math.Min(war.Sides[0].Points, war.Sides[1].Points);
        }
        Console.WriteLine($"red {red} blue {blue} of {many}, {seconds / many:0} s, loser's points {loser / many:0}, wiped out {wiped}, spots held {string.Join(" ", held.Select(h => (h / seconds * 100f).ToString("0") + "%"))}, "
            + $"changed hands {swaps / (float)many:0.0} times, all free {free.All(f => f) && gates.All(g => g)}, walks: red {walk[0]}, blue {walk[1]}");
        File.WriteAllText(args[1], best);
    }

    static string Moment(War war, int seed, float t)
    {
        string men = string.Join(", ", war.Men.Where(m => m.Here).Select(m => $"[{m.Side}, {m.Squad}, {m.N}, {N(m.At.x)}, {N(m.At.y)}, {N(m.Yaw)}, \"{m.Act}\", {N(m.ActT)}, {(war.Covered(m.At, Field.Gate(1 - m.Side)) >= 0 ? 1 : 0)}]"));
        return $"{{\"seed\": {seed}, \"t\": {N(t)}, \"men\": [{men}], \"broken\": {war.Broken}, \"owner\": [{string.Join(", ", war.Owner)}], \"points\": [{N(war.Sides[0].Points)}, {N(war.Sides[1].Points)}]}}";
    }
}
