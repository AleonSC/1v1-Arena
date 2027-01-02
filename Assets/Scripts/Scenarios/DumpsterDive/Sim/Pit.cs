using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dump.Sim
{
    /// <summary>Something square that can't be walked or thrown through.</summary>
    public struct Block { public Vector3 Low, High; public Block(float x0, float x1, float y0, float y1, float z0, float z1) { Low = new Vector3(x0, y0, z0); High = new Vector3(x1, y1, z1); } }

    /// <summary>A heap of loose rubbish: where it is, how wide, and how many things are in it.</summary>
    public struct Drift { public float X, Z, Wide; public int Many; public Drift(float x, float z, float wide, int many) { X = x; Z = z; Wide = wide; Many = many; } }

    /// <summary>
    /// What doesn't move: the ground (packed rubbish, with everything that is stuck in it), the walls and the incinerator. The
    /// heights are measured from the very model that is drawn: Art/DumpsterDive/pit.py writes Resources/DumpsterDive/Ground.bytes.
    /// x goes right, z towards the incinerator, y up, in metres. The middle of the pit is at (0, 0).
    /// </summary>
    public sealed class Pit
    {
        public const float HalfX = 21f, HalfZ = 16f, Corner = 6f, Wall = 7f;

        // The incinerator, against the far wall. pit.py and furnace.py go by the same numbers.
        public static readonly Vector3 Button = new Vector3(0.85f, 1.08f, 13.92f), Mouth = new Vector3(-0.9f, 1.55f, 14.5f), Tray = new Vector3(-0.9f, 0.85f, 13.82f);
        public static readonly Vector3 AtButton = new Vector3(0.75f, 0f, 12.85f);
        const float TrayX = 0.85f, TrayFront = 13.3f, TrayBack = 14.3f, TrayRim = 1.08f;
        public static readonly Block[] Blocks =
        {
            new Block(-3f, 3f, 0f, 9f, TrayBack, 16.5f),
            new Block(Tray.x - TrayX, Tray.x + TrayX, 0f, 0.82f, TrayFront, TrayBack),
            new Block(Tray.x - TrayX, Tray.x + TrayX, 0.7f, TrayRim, TrayFront, TrayFront + 0.08f),
            new Block(Tray.x - TrayX, Tray.x - TrayX + 0.08f, 0.7f, TrayRim, TrayFront, TrayBack),
            new Block(Tray.x + TrayX - 0.08f, Tray.x + TrayX, 0.7f, TrayRim, TrayFront, TrayBack),
            new Block(0.4f, 1.3f, 0f, 1.02f, 13.72f, TrayBack),
        };
        public static bool InTray(Vector3 p) => Mathf.Abs(p.x - Tray.x) < TrayX + 0.05f && p.z > TrayFront - 0.02f && p.z < TrayBack + 0.1f && p.y > 0.75f && p.y < 1.75f;

        /// <summary>The loose heaps. The pit is the same left and right, so that nobody has the longer way.</summary>
        public static readonly Drift[] Drifts =
        {
            new Drift(0f, -3.6f, 1.7f, 70), new Drift(0f, 6.2f, 1.7f, 65), new Drift(0f, -13.4f, 1.8f, 70),
            new Drift(-9.2f, -11.2f, 1.9f, 75), new Drift(9.2f, -11.2f, 1.9f, 75),
            new Drift(-15.6f, 9.6f, 1.9f, 75), new Drift(15.6f, 9.6f, 1.9f, 75),
            new Drift(-6.6f, 9.0f, 1.7f, 65), new Drift(6.6f, 9.0f, 1.7f, 65),
            new Drift(-17.4f, -3.4f, 1.8f, 70), new Drift(17.4f, -3.4f, 1.8f, 70),
            new Drift(-5.0f, -0.6f, 1.6f, 62), new Drift(5.0f, -0.6f, 1.6f, 62),
            new Drift(-10.8f, -3.2f, 1.8f, 70), new Drift(10.8f, -3.2f, 1.8f, 70),
            new Drift(-14.8f, -10.6f, 1.6f, 62), new Drift(14.8f, -10.6f, 1.6f, 62),
        };
        /// <summary>Single things lying about between them.</summary>
        public const int Strewn = 150;

        /// <summary>Where each of the two is thrown in from, and where they come down.</summary>
        public static Vector3 Lip(int who) => new Vector3(who == 0 ? -22.3f : 22.3f, 7.6f, 2.6f);
        public static Vector3 Landing(int who) => new Vector3(who == 0 ? -12.4f : 12.4f, 0f, 3.2f);

        readonly int nx, nz;
        readonly float x0, z0, cell;
        readonly float[] up;

        public Pit(byte[] file)
        {
            nx = BitConverter.ToInt32(file, 0); nz = BitConverter.ToInt32(file, 4);
            x0 = BitConverter.ToSingle(file, 8); z0 = BitConverter.ToSingle(file, 12); cell = BitConverter.ToSingle(file, 16);
            up = new float[nx * nz];
            for (int i = 0; i < up.Length; i++) up[i] = BitConverter.ToInt16(file, 20 + i * 2) * 0.001f;
        }

        public float Ground(float x, float z)
        {
            float u = Mathf.Clamp((x - x0) / cell, 0f, nx - 1.001f), v = Mathf.Clamp((z - z0) / cell, 0f, nz - 1.001f);
            int i = (int)u, j = (int)v, n = j * nx + i;
            u -= i; v -= j;
            return (up[n] * (1f - u) + up[n + 1] * u) * (1f - v) + (up[n + nx] * (1f - u) + up[n + nx + 1] * u) * v;
        }
        public float Ground(Vector3 p) => Ground(p.x, p.z);

        /// <summary>The same, and which way is straight out of it.</summary>
        public float Ground(float x, float z, out Vector3 normal)
        {
            const float e = 0.12f;
            normal = new Vector3(Ground(x - e, z) - Ground(x + e, z), 2f * e, Ground(x, z - e) - Ground(x, z + e)).normalized;
            return Ground(x, z);
        }

        /// <summary>How far inside the walls a spot is, and which way is away from the nearest one.</summary>
        public static float Inside(float x, float z, out Vector3 away)
        {
            float qx = Mathf.Abs(x) - (HalfX - Corner), qz = Mathf.Abs(z) - (HalfZ - Corner), sx = x < 0f ? 1f : -1f, sz = z < 0f ? 1f : -1f;
            if (qx > 0f && qz > 0f)
            {
                float d = Mathf.Sqrt(qx * qx + qz * qz);
                away = new Vector3(sx * qx / d, 0f, sz * qz / d);
                return Corner - d;
            }
            if (qx > qz) { away = new Vector3(sx, 0f, 0f); return Corner - qx; }
            away = new Vector3(0f, 0f, sz);
            return Corner - qz;
        }

        /// <summary>Whether a thing flying through p has hit something that doesn't move.</summary>
        public bool Solid(Vector3 p, float r)
        {
            if (p.y - r < Ground(p) || Inside(p.x, p.z, out _) < r) return true;
            foreach (var b in Blocks)
                if (p.x > b.Low.x - r && p.x < b.High.x + r && p.y > b.Low.y - r && p.y < b.High.y + r && p.z > b.Low.z - r && p.z < b.High.z + r) return true;
            return false;
        }
    }

    /// <summary>One piece of rubbish lying where it was left.</summary>
    public struct Laid { public Kind Kind; public Vector3 At; public Quaternion Turn; }

    /// <summary>
    /// How the loose rubbish lies when a round begins. Every heap was dropped and left to settle beforehand, a few times over
    /// (see BakeThePiles in the tests), so a round starts at once and rarely looks like the last one. The first thing in every heap
    /// is as long and as bent as a banana, somewhere deep down: five of those become the bananas and the rest are rotten corn.
    /// </summary>
    public sealed class Piles
    {
        public const int Ways = 4;
        /// <summary>[heap][way]; the last heap is what is strewn between them.</summary>
        public readonly Laid[][][] All = new Laid[Pit.Drifts.Length + 1][][];

        public Piles() { for (int i = 0; i < All.Length; i++) All[i] = new Laid[Ways][]; }

        public Piles(byte[] file) : this()
        {
            int at = 0;
            short Next() { at += 2; return BitConverter.ToInt16(file, at - 2); }
            foreach (var heap in All)
                for (int w = 0; w < Ways; w++)
                {
                    heap[w] = new Laid[Next()];
                    for (int i = 0; i < heap[w].Length; i++)
                    {
                        heap[w][i].Kind = (Kind)Next();
                        heap[w][i].At = new Vector3(Next(), Next(), Next()) * 0.001f;
                        heap[w][i].Turn = Geo.Even(new Quaternion(Next(), Next(), Next(), Next()));
                    }
                }
        }

        public byte[] Save()
        {
            var o = new List<byte>();
            void Put(float v) => o.AddRange(BitConverter.GetBytes((short)Mathf.RoundToInt(v)));
            foreach (var heap in All)
                foreach (var way in heap)
                {
                    Put(way.Length);
                    foreach (var t in way)
                    {
                        Put((int)t.Kind);
                        for (int k = 0; k < 3; k++) Put(t.At[k] * 1000f);
                        for (int k = 0; k < 4; k++) Put(t.Turn[k] * 32000f);
                    }
                }
            return o.ToArray();
        }

        /// <summary>Which heaps hide a banana: two on each side and one in the middle, about as far to carry from either side.</summary>
        public static int[] Hide(ref Dice dice)
        {
            int[] best = null;
            float least = 1e9f;
            for (int n = 0; n < 12; n++)
            {
                // Heaps come in pairs from the fourth on: left, right.
                int pairs = (Pit.Drifts.Length - 3) / 2, a = dice.Below(pairs), b = dice.Below(pairs - 1), c = dice.Below(pairs), d = dice.Below(pairs - 1);
                if (b >= a) b++;
                if (d >= c) d++;
                float far(int pair) => Geo.FlatGap(new Vector3(Pit.Drifts[3 + pair * 2].X, 0f, Pit.Drifts[3 + pair * 2].Z), Pit.Landing(0)) + Geo.FlatGap(new Vector3(Pit.Drifts[3 + pair * 2].X, 0f, Pit.Drifts[3 + pair * 2].Z), Pit.Button);
                float odd = Mathf.Abs(far(a) + far(b) - far(c) - far(d)) + 3f * ((a == c || a == d ? 1 : 0) + (b == c || b == d ? 1 : 0));
                if (odd >= least) continue;
                least = odd;
                best = new[] { dice.Below(3), 3 + a * 2, 3 + b * 2, 4 + c * 2, 4 + d * 2 };
            }
            return best;
        }

        /// <summary>Everything for the round with this seed, the same on every machine. The bananas come first.</summary>
        public List<Laid> Deal(int seed)
        {
            var dice = new Dice(seed);
            var hidden = Hide(ref dice);
            var o = new List<Laid>(1200);
            var rest = new List<Laid>(1200);
            for (int i = 0; i < All.Length; i++)
            {
                var way = All[i][dice.Below(Ways)];
                int from = 0;
                if (Array.IndexOf(hidden, i) >= 0) { var b = way[0]; b.Kind = Kind.Banana; o.Add(b); from = 1; }
                for (int k = from; k < way.Length; k++) rest.Add(way[k]);
            }
            o.AddRange(rest);
            return o;
        }
    }
}
