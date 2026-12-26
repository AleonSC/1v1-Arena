using System.Collections.Generic;
using UnityEngine;

namespace Gods.Sim
{
    /// <summary>
    /// A planet's surface: a football. 20 lots of land with six sides, and 12 little seas with five between them. Every lot
    /// borders on three others and on three seas. All of it as directions from the middle.
    /// </summary>
    public static class Globe
    {
        public const int Lots = 20, Seas = 12, All = Lots + Seas;

        /// <summary>The middle of every lot, then of every sea.</summary>
        public static readonly Vector3[] At = new Vector3[All];
        /// <summary>Their corners, going round.</summary>
        public static readonly Vector3[][] Corners = new Vector3[All][];
        /// <summary>For every lot, the three next to it. For every sea, the five.</summary>
        public static readonly int[][] Near = new int[All][];

        static Globe()
        {
            float g = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>();
            for (int i = 0; i < 4; i++)
            {
                float a = (i & 1) == 0 ? 1f : -1f, b = (i & 2) == 0 ? g : -g;
                v.Add(new Vector3(0f, a, b).normalized); v.Add(new Vector3(a, b, 0f).normalized); v.Add(new Vector3(b, 0f, a).normalized);
            }
            float side = 99f;
            for (int i = 1; i < v.Count; i++) side = Mathf.Min(side, (v[i] - v[0]).magnitude);
            bool Next(int i, int j) => i != j && (v[i] - v[j]).magnitude < side * 1.1f;
            Vector3 Third(int i, int j) => (v[i] * 2f + v[j]).normalized;

            var faces = new List<int[]>();
            for (int i = 0; i < v.Count; i++) for (int j = i + 1; j < v.Count; j++) for (int k = j + 1; k < v.Count; k++) if (Next(i, j) && Next(j, k) && Next(i, k)) faces.Add(new[] { i, j, k });
            for (int f = 0; f < Lots; f++)
            {
                int a = faces[f][0], b = faces[f][1], c = faces[f][2];
                At[f] = (v[a] + v[b] + v[c]).normalized;
                Corners[f] = Round(At[f], new List<Vector3> { Third(a, b), Third(b, a), Third(b, c), Third(c, b), Third(c, a), Third(a, c) });
                var near = new List<int>();
                for (int o = 0; o < Lots; o++) { int shared = 0; foreach (int x in faces[o]) if (x == a || x == b || x == c) shared++; if (shared == 2) near.Add(o); }
                Near[f] = near.ToArray();
            }
            for (int s = 0; s < Seas; s++)
            {
                At[Lots + s] = v[s];
                var round = new List<Vector3>(); var near = new List<int>();
                for (int j = 0; j < v.Count; j++) if (Next(s, j)) round.Add(Third(s, j));
                for (int f = 0; f < Lots; f++) if (faces[f][0] == s || faces[f][1] == s || faces[f][2] == s) near.Add(f);
                Corners[Lots + s] = Round(v[s], round);
                Near[Lots + s] = near.ToArray();
            }
        }

        /// <summary>Clockwise, for somebody who looks at it from outside.</summary>
        static Vector3[] Round(Vector3 middle, List<Vector3> corners)
        {
            Vector3 x = (corners[0] - middle * Vector3.Dot(corners[0], middle)).normalized, y = Vector3.Cross(middle, x);
            float Angle(Vector3 p) => Mathf.Repeat(Mathf.Atan2(Vector3.Dot(p, y), Vector3.Dot(p, x)), 2f * Mathf.PI);
            corners.Sort((a, b) => Angle(a).CompareTo(Angle(b)));
            return corners.ToArray();
        }

        /// <summary>Which lot (or sea, from Lots on) is in this direction from the middle.</summary>
        public static int Find(Vector3 way)
        {
            int best = 0; float most = -9f;
            for (int i = 0; i < All; i++) { float d = Vector3.Dot(At[i], way); if (d > most) { most = d; best = i; } }
            return best;
        }
    }

    /// <summary>Where everything is in the room. The two gods look at each other across a table, 0 towards +z.</summary>
    public static class Table
    {
        public const float Radius = 0.20f, High = 0.98f, Out = 0.46f, EyeHigh = 1.46f, EyeOut = 1.00f;

        /// <summary>-1 or 1: on which side of the table they sit.</summary>
        public static float Side(int who) => who == 0 ? -1f : 1f;
        public static Vector3 Planet(int who) => new Vector3(0f, High, Side(who) * Out);
        public static Vector3 Eye(int who) => new Vector3(0f, EyeHigh, Side(who) * EyeOut);
        public static Vector3 Ahead(int who) => new Vector3(0f, 0f, -Side(who));
        public static Vector3 Right(int who) => new Vector3(-Side(who), 0f, 0f);
        /// <summary>The hand with the cigarette, before the ash leaves it.</summary>
        public static Vector3 Ash(int who) => Eye(who) + Right(who) * 0.34f + Vector3.down * 0.16f + Ahead(who) * 0.30f;

        /// <summary>How they are turned. Yaw 0 is straight across the table, pitch goes up.</summary>
        public static Quaternion Facing(int who, float yaw, float pitch) => Quaternion.AngleAxis(yaw + (who == 0 ? 0f : 180f), Vector3.up) * Quaternion.AngleAxis(-pitch, Vector3.right);

        /// <summary>The other way round: which way to look to see something there.</summary>
        public static void Look(int who, Vector3 at, out float yaw, out float pitch)
        {
            Vector3 to = at - Eye(who);
            float right = Vector3.Dot(to, Right(who)), ahead = Vector3.Dot(to, Ahead(who));
            yaw = Mathf.Atan2(right, ahead) * Mathf.Rad2Deg;
            pitch = Mathf.Atan2(to.y, Mathf.Sqrt(right * right + ahead * ahead)) * Mathf.Rad2Deg;
        }
    }

    /// <summary>Luck that comes out the same for the same seed, on every machine.</summary>
    public struct Dice
    {
        uint state;
        public Dice(int seed) { state = (uint)seed * 2654435761u ^ 0x9E3779B9u; if (state == 0) state = 1; for (int i = 0; i < 3; i++) Next(); }
        uint Next() { state ^= state << 13; state ^= state >> 17; state ^= state << 5; return state; }
        /// <summary>0 up to, but not including, n.</summary>
        public int Below(int n) => (int)(Next() >> 8) % n;
        public float Any(float from, float to) => from + (to - from) * ((Next() >> 8) / 16777216f);
    }
}
