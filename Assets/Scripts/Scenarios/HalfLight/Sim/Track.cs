using System;
using System.Collections.Generic;
using UnityEngine;

namespace HalfPipe.Sim
{
    /// <summary>What stands in the way: blocks round the pipe, from the wall almost to the middle.</summary>
    public sealed class Gate
    {
        public float S, Middle, Spin;
        /// <summary>For each block, half as wide as it is, in degrees. They stand evenly round the pipe.</summary>
        public float[] Halves;

        /// <summary>Where a block is, this many seconds into the race.</summary>
        public float At(int block, float time) => Middle + Spin * time + block * 360f / Halves.Length;

        public bool Hits(float a, float time, float margin)
        {
            for (int i = 0; i < Halves.Length; i++) if (Mathf.Abs(Track.Wrap(a - At(i, time))) < Halves[i] + margin) return true;
            return false;
        }
    }

    /// <summary>An arrow on the floor.</summary>
    public struct Pad { public float S, A; }

    /// <summary>
    /// The track: a line through the air and a half pipe round it, which now and then closes over your head. Everything on it has a place:
    /// how far along, and which way round the pipe in degrees, where 0 is the bottom. It is always the same, and the same as in
    /// Art/HalfLight/source/track.js, number for number.
    /// </summary>
    public static class Track
    {
        public const float R = 16f, Long = 15600f, Step = 5f;
        /// <summary>How far up the walls reach where it is open, and how long they take to close.</summary>
        public const float Half = 92f, Curl = 240f;

        /// <summary>From and to.</summary>
        public static readonly Vector2[] Tunnels = { new Vector2(1500f, 2400f), new Vector2(3700f, 4900f), new Vector2(6500f, 7300f), new Vector2(9300f, 11000f), new Vector2(12400f, 13500f) };

        // From where, for how long, how far to the right and up in degrees. The 360 is a loop. It leans to the side on its way up, so that it comes down beside itself
        static readonly float[] turns =
        {
            250, 700, 38, 0,   900, 600, -30, -14,   1500, 800, -40, 10,   2300, 500, 0, 16,   2700, 800, 62, -14,   3500, 700, -30, -12,
            4100, 800, -55, 20,   5000, 1500, 0, 360,   5000, 700, 30, 0,   5800, 700, -16, 0,   6500, 700, 60, -8,   7200, 600, -45, 14,   7800, 700, 50, -20,   8500, 800, -70, 6,
            9400, 800, 50, 16,   10200, 800, -30, -24,   11000, 700, 56, 10,   11700, 700, -60, 8,   12500, 900, 40, -16,   13500, 800, -30, 12,   14300, 700, 25, -4,
        };

        /// <summary>Every five units: where it is, and which way is on, up and right.</summary>
        public static readonly Vector3[] P, T, U, N;
        public static readonly Gate[] Gates;
        public static readonly Pad[] Pads;

        static double Smooth(double t) { t = Math.Max(0, Math.Min(1, t)); return t * t * (3 - 2 * t); }
        public static float Ease(float t) => (float)Smooth(t);
        /// <summary>Between -180 and 180.</summary>
        public static float Wrap(float d) => Mathf.Repeat(d + 180f, 360f) - 180f;

        /// <summary>The dice of the mock-up.</summary>
        public static Func<double> Dice(int seed)
        {
            uint state = (uint)seed;
            return () =>
            {
                state += 0x6D2B79F5u;
                uint t = (state ^ state >> 15) * (1u | state);
                t = t + (t ^ t >> 7) * (61u | t) ^ t;
                return (t ^ t >> 14) / 4294967296.0;
            };
        }

        static Track()
        {
            int n = (int)(Long / Step) + 260;
            P = new Vector3[n]; T = new Vector3[n]; U = new Vector3[n]; N = new Vector3[n];
            double x = 0, y = 0, z = 0;
            for (int i = 0; i < n; i++)
            {
                double yaw = 0, pitch = 0;
                for (int k = 0; k < turns.Length; k += 4) { double e = Smooth((i * (double)Step - turns[k]) / turns[k + 1]); yaw += turns[k + 2] * e; pitch += turns[k + 3] * e; }
                yaw *= Math.PI / 180; pitch *= Math.PI / 180;
                double sy = Math.Sin(yaw), cy = Math.Cos(yaw), sp = Math.Sin(pitch), cp = Math.Cos(pitch);
                P[i] = new Vector3((float)x, (float)y, (float)z);
                T[i] = new Vector3((float)(sy * cp), (float)sp, (float)(cy * cp));
                N[i] = new Vector3((float)cy, 0f, (float)-sy);
                U[i] = new Vector3((float)(-sy * sp), (float)cp, (float)(-cy * sp));
                x += sy * cp * Step; y += sp * Step; z += cy * cp * Step;
            }

            var gates = new List<Gate>(); var pads = new List<Pad> { new Pad { S = 260f, A = 0f }, new Pad { S = 430f, A = -30f } };
            var dice = Dice(41);
            double s = 620, last = 0;
            while (s < Long - 260)
            {
                double mph = Math.Min(1000, 330 + s * 0.11), gap = mph * 0.3 * (1.35 + dice() * 0.35);
                bool shut = Tunnel((float)s) > 0.99f, open = Tunnel((float)s) < 0.01f;
                if (shut || open)
                {
                    double k = dice(), c, spin = 0;
                    float[] halves;
                    if (shut && k < 0.34) { c = dice() * 360 - 180; halves = new[] { 88f }; }
                    else if (shut && k < 0.7) { c = dice() * 360; halves = new[] { 34f, 34f }; spin = dice() < 0.5 ? -1 : 1; spin *= 45 + dice() * 35; }
                    else if (shut) { c = dice() * 360; halves = new[] { 22f, 22f, 22f }; spin = (dice() < 0.5 ? -1 : 1) * 32; }
                    else if (k < 0.55) { c = Math.Max(-50, Math.Min(50, last + dice() * 70 - 35)); halves = new[] { (float)(24 + dice() * 12) }; }
                    else if (k < 0.8) { c = dice() < 0.5 ? -52 : 52; halves = new[] { 40f }; }
                    else { c = 0; halves = new[] { 40f }; }
                    gates.Add(new Gate { S = (float)s, Middle = (float)c, Halves = halves, Spin = (float)spin });
                    last = -c;
                    double at = shut ? Wrap((float)(c + 180 + dice() * 60 - 30)) : Math.Max(-70, Math.Min(70, c > 0 ? c - 62 : c + 62));
                    if (dice() < 0.72) pads.Add(new Pad { S = (float)(s + gap * 0.5), A = (float)at });
                }
                s += gap;
            }
            Gates = gates.ToArray(); Pads = pads.ToArray();
        }

        /// <summary>How far up the walls reach on each side: 180 is a tunnel.</summary>
        public static float Reach(float s) => Half + (180f - Half) * Tunnel(s);

        /// <summary>0 where it is open, 1 in a tunnel.</summary>
        public static float Tunnel(float s)
        {
            float c = 0f;
            foreach (var t in Tunnels) c = Mathf.Max(c, Mathf.Min(Ease((s - t.x + Curl) / Curl), Ease((t.y + Curl - s) / Curl)));
            return c;
        }

        static Vector3 Along(Vector3[] all, float s) { float f = Mathf.Clamp(s / Step, 0f, P.Length - 2); int i = (int)f; return Vector3.LerpUnclamped(all[i], all[i + 1], f - i); }

        /// <summary>The middle of the pipe, and which way is on, up and right there.</summary>
        public static void At(float s, out Vector3 p, out Vector3 t, out Vector3 u, out Vector3 n)
        {
            p = Along(P, s);
            if (s < 0f) p += T[0] * s;
            t = Along(T, s).normalized; u = Along(U, s).normalized; n = Along(N, s).normalized;
        }

        /// <summary>A place this far from the middle.</summary>
        public static Vector3 Point(float s, float a, float r)
        {
            At(s, out var p, out _, out var u, out var n);
            a *= Mathf.Deg2Rad;
            return p - u * (Mathf.Cos(a) * r) + n * (Mathf.Sin(a) * r);
        }

        /// <summary>From the wall there to the middle.</summary>
        public static Vector3 Inward(float s, float a)
        {
            At(s, out _, out _, out var u, out var n);
            a *= Mathf.Deg2Rad;
            return u * Mathf.Cos(a) - n * Mathf.Sin(a);
        }

        /// <summary>How sharply it turns to the right.</summary>
        public static float Bend(float s)
        {
            int i = Mathf.Clamp((int)(s / Step), 1, P.Length - 3);
            return Vector3.Dot(T[i + 2] - T[i - 1], N[i]) / (3f * Step);
        }
    }
}
