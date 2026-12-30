using UnityEngine;

namespace Crash.Sim
{
    /// <summary>
    /// The room: a floor between barriers, and the dummies on it. Art/CrashTest/lab.py builds the same room, so a change
    /// here needs one there.
    /// </summary>
    public static class Lab
    {
        public const float Wide = 6.4f, Deep = 4.4f; // the barriers stand at ± these

        public struct Dummy
        {
            /// <summary>Where it stands, and which way it faces (degrees).</summary>
            public Vector2 At;
            public float Yaw;
            /// <summary>On a rail: how far it rides to and fro, and how long that takes. Otherwise zero.</summary>
            public Vector2 Ride;
            public float Lap;
        }

        public const float DummyRadius = 0.27f;
        public static readonly Dummy[] Dummies =
        {
            new Dummy { At = new Vector2(-2.7f, 2.2f), Yaw = 130f }, new Dummy { At = new Vector2(2.7f, -2.2f), Yaw = -50f },
            new Dummy { At = new Vector2(-5.2f, -2.9f), Yaw = 55f }, new Dummy { At = new Vector2(5.2f, 2.9f), Yaw = -125f },
            new Dummy { At = new Vector2(-1.2f, -3.5f), Yaw = 0f, Ride = new Vector2(2f, 0f), Lap = 13f },
            new Dummy { At = new Vector2(1.2f, 3.5f), Yaw = 180f, Ride = new Vector2(-2f, 0f), Lap = 13f },
        };

        /// <summary>Where the players start.</summary>
        public static Vector2 Start(int player) => new Vector2(player == 0 ? -2.6f : 2.6f, 0f);

        /// <summary>The rails carry their dummies to and fro, slowing down at the ends.</summary>
        public static Vector2 DummyAt(int i, float time)
        {
            var d = Dummies[i];
            return d.Lap <= 0f ? d.At : d.At + d.Ride * Mathf.Sin(time / d.Lap * Mathf.PI * 2f);
        }

        // ---------------------------------------------------------------- the sled

        /// <summary>
        /// The test car on its sled. It shoots across the middle of the floor from one end to the other, and the next time back.
        /// Where it is only depends on the time, so both machines agree without a word.
        /// </summary>
        public const float SledFirst = 12f, SledEvery = 15f, SledWarning = 2.4f, SledRun = 1.05f;
        /// <summary>Where it waits, outside the barriers, and its size: half of it, along the rails and across.</summary>
        public const float SledPark = 7.47f, SledLong = 0.8f, SledWide = 0.52f;
        const float SledPull = 0.22f; // the part of the run it takes to get up to speed

        /// <summary>The run that is on, or else the next one, counted from 0, and the seconds since it left: below 0 it still has to.</summary>
        public static int SledTurn(float time, out float since)
        {
            int n = Mathf.Max(0, Mathf.CeilToInt((time - SledFirst - SledRun) / SledEvery));
            since = time - SledFirst - n * SledEvery;
            return n;
        }
        /// <summary>1 if it goes towards +x that time, -1 if it comes back.</summary>
        public static int SledWay(int turn) => turn % 2 == 0 ? 1 : -1;
        public static bool SledGoes(float time) => SledTurn(time, out float since) >= 0 && since >= 0f;
        /// <summary>The alarm goes, or the sled itself.</summary>
        public static bool SledComes(float time) { SledTurn(time, out float since); return since > -SledWarning; }

        /// <summary>Its middle, along x. The rails lie at z = 0.</summary>
        public static float SledAt(float time)
        {
            int way = SledWay(SledTurn(time, out float since));
            float t = Mathf.Clamp01(since / SledRun), gone = (t < SledPull ? t * t / (2f * SledPull) : t - SledPull * 0.5f) / (1f - SledPull * 0.5f);
            return way * (gone * 2f - 1f) * SledPark;
        }

        /// <summary>How far the gates in the barriers have sunk into the floor, 0 to 1.</summary>
        public static float Gates(float time)
        {
            SledTurn(time, out float since);
            float open = Geo.Ease((since + SledWarning) / 0.45f);
            // The turn that has just ended closes them behind it.
            float shut = Geo.Ease((since + SledEvery - SledRun) / 0.7f);
            return time < SledFirst ? open : Mathf.Max(open, 1f - shut);
        }

        /// <summary>The shape of a dummy to a knife: from, to and how thick, standing at the origin and facing +z.</summary>
        static readonly (Vector3 a, Vector3 b, float r)[] Shape =
        {
            (new Vector3(0f, 1.6f, 0.01f), new Vector3(0f, 1.68f, 0.01f), 0.095f), (new Vector3(-0.06f, 1.36f, 0f), new Vector3(0.06f, 1.36f, 0f), 0.13f),
            (new Vector3(-0.05f, 1.2f, 0f), new Vector3(0.05f, 1.2f, 0f), 0.13f), (new Vector3(-0.06f, 1.0f, 0f), new Vector3(0.06f, 1.0f, 0f), 0.13f),
            (new Vector3(-0.2f, 1.42f, 0f), new Vector3(-0.3f, 1.17f, 0f), 0.052f), (new Vector3(-0.3f, 1.17f, 0f), new Vector3(-0.33f, 0.92f, 0.07f), 0.045f),
            (new Vector3(0.2f, 1.42f, 0f), new Vector3(0.3f, 1.17f, 0f), 0.052f), (new Vector3(0.3f, 1.17f, 0f), new Vector3(0.33f, 0.92f, 0.07f), 0.045f),
            (new Vector3(-0.1f, 0.9f, 0f), new Vector3(-0.13f, 0.52f, 0.02f), 0.078f), (new Vector3(-0.13f, 0.52f, 0.02f), new Vector3(-0.14f, 0.12f, 0f), 0.056f),
            (new Vector3(0.1f, 0.9f, 0f), new Vector3(0.13f, 0.52f, 0.02f), 0.078f), (new Vector3(0.13f, 0.52f, 0.02f), new Vector3(0.14f, 0.12f, 0f), 0.056f),
        };

        /// <summary>How far along a line (0 to 1) it goes into dummy i, or 2 if it doesn't.</summary>
        public static float Touch(int i, float time, Vector3 from, Vector3 to)
        {
            var at = DummyAt(i, time);
            if (Geo.ToLine(new Vector2(from.x, from.z), new Vector2(to.x, to.z), at) > 0.5f) return 2f;
            Vector3 a = Local(i, at, from), b = Local(i, at, to);
            float first = 2f;
            foreach (var (p, q, r) in Shape) first = Mathf.Min(first, Geo.Pierce(a, b, p, q, r));
            return first;
        }

        /// <summary>A point as the dummy sees it.</summary>
        public static Vector3 Local(int i, Vector2 at, Vector3 p)
        {
            float y = Dummies[i].Yaw * Mathf.Deg2Rad, s = Mathf.Sin(y), c = Mathf.Cos(y), x = p.x - at.x, z = p.z - at.y;
            return new Vector3(x * c - z * s, p.y, x * s + z * c);
        }
    }

    /// <summary>A little geometry.</summary>
    public static class Geo
    {
        public static Vector3 Heading(float yaw) => new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));
        /// <summary>The way someone looks. A pitch above 0 is up.</summary>
        public static Vector3 Way(float yaw, float pitch)
        {
            float c = Mathf.Cos(pitch * Mathf.Deg2Rad);
            return new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad) * c, Mathf.Sin(pitch * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad) * c);
        }
        public static float YawOf(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        public static float PitchOf(Vector3 way) => Mathf.Atan2(way.y, Mathf.Sqrt(way.x * way.x + way.z * way.z)) * Mathf.Rad2Deg;
        public static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        /// <summary>How far p is from the line a–b, on the floor.</summary>
        public static float ToLine(Vector2 a, Vector2 b, Vector2 p)
        {
            var d = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-8f, d.sqrMagnitude));
            return (a + d * t - p).magnitude;
        }

        /// <summary>How far along from–to (0 to 1) the line first goes into a round bar from a to b, or 2 if it misses. 0 if it starts inside.</summary>
        public static float Pierce(Vector3 from, Vector3 to, Vector3 a, Vector3 b, float r)
        {
            Vector3 rd = to - from, ba = b - a, oa = from - a;
            float len = rd.magnitude;
            if (len < 1e-6f) return 2f;
            rd /= len;
            float baba = Mathf.Max(1e-8f, Vector3.Dot(ba, ba)), t0 = Mathf.Clamp01(Vector3.Dot(oa, ba) / baba);
            if ((from - (a + ba * t0)).sqrMagnitude <= r * r) return 0f;
            float bard = Vector3.Dot(ba, rd), baoa = Vector3.Dot(ba, oa), rdoa = Vector3.Dot(rd, oa), oaoa = Vector3.Dot(oa, oa);
            float qa = baba - bard * bard, qb = baba * rdoa - baoa * bard, qc = baba * oaoa - baoa * baoa - r * r * baba, h = qb * qb - qa * qc;
            float best = float.MaxValue;
            if (h >= 0f && qa > 1e-8f)
            {
                float t = (-qb - Mathf.Sqrt(h)) / qa, y = baoa + t * bard;
                if (t >= 0f && y > 0f && y < baba) best = t;
            }
            for (int k = 0; k < 2; k++) // the round ends
            {
                var oc = k == 0 ? oa : from - b;
                float bb = Vector3.Dot(rd, oc), cc = Vector3.Dot(oc, oc) - r * r, hh = bb * bb - cc;
                if (hh < 0f) continue;
                float t = -bb - Mathf.Sqrt(hh);
                if (t >= 0f && t < best) best = t;
            }
            return best <= len ? best / len : 2f;
        }

        /// <summary>How close two lines come to each other; s is how far along the first (0 to 1).</summary>
        public static float Apart(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2, out float s)
        {
            Vector3 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2;
            float a = Mathf.Max(1e-8f, Vector3.Dot(d1, d1)), e = Mathf.Max(1e-8f, Vector3.Dot(d2, d2)), f = Vector3.Dot(d2, r), c = Vector3.Dot(d1, r), b = Vector3.Dot(d1, d2), denom = a * e - b * b;
            s = denom > 1e-8f ? Mathf.Clamp01((b * f - c * e) / denom) : 0f;
            float t = (b * s + f) / e;
            if (t < 0f) { t = 0f; s = Mathf.Clamp01(-c / a); }
            else if (t > 1f) { t = 1f; s = Mathf.Clamp01((b - c) / a); }
            return (p1 + d1 * s - (p2 + d2 * t)).magnitude;
        }

        public static Vector3 Square(Vector3 v, Vector3 to)
        {
            v -= to * Vector3.Dot(v, to);
            float m = v.magnitude;
            if (m > 1e-4f) return v / m;
            var other = Mathf.Abs(to.y) < 0.9f ? Vector3.up : Vector3.forward;
            return (other - to * Vector3.Dot(other, to)).normalized;
        }

        /// <summary>A wavering between about -1 and 1 that never quite repeats.</summary>
        public static float Waver(float t, float seed) => 0.5f * Mathf.Sin(t * 1.7f + seed) + 0.32f * Mathf.Sin(t * 3.9f + seed * 2.3f) + 0.18f * Mathf.Sin(t * 7.7f + seed * 5.1f);
        public static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    }
}
