using System.Collections.Generic;
using UnityEngine;

namespace Moon.Sim
{
    /// <summary>What something is made of: how a step on it sounds, and what flies off when it's hit.</summary>
    public enum Stuff { Earth, Stone, Wood, Plaster, Tile, Straw, Paper, Water, Snow }

    /// <summary>A convex block: everything behind all of its faces.</summary>
    public sealed class Solid
    {
        readonly Vector3[] n;
        readonly float[] d;
        readonly Vector3[] corners;
        public readonly Vector3 Min, Max;
        public readonly Stuff Stuff;
        /// <summary>You can see, and be seen, through it (lattice).</summary>
        public bool Open;
        /// <summary>Too thin on top to be a floor: it's balanced on, or climbed over.</summary>
        public bool Thin;

        Solid(Vector3[] corners, Stuff stuff)
        {
            Stuff = stuff;
            this.corners = corners;
            Min = Max = corners[0];
            foreach (var c in corners) { Min = Vector3.Min(Min, c); Max = Vector3.Max(Max, c); }
            var ns = new List<Vector3>();
            var ds = new List<float>();
            // Every plane through three corners that has all the others behind it is a face.
            for (int i = 0; i < corners.Length; i++)
                for (int j = i + 1; j < corners.Length; j++)
                    for (int k = j + 1; k < corners.Length; k++)
                    {
                        var m = Vector3.Cross(corners[j] - corners[i], corners[k] - corners[i]);
                        if (m.sqrMagnitude < 1e-8f) continue;
                        m = m.normalized;
                        Side(corners, m, Vector3.Dot(m, corners[i]), ns, ds);
                        Side(corners, -m, -Vector3.Dot(m, corners[i]), ns, ds);
                    }
            n = ns.ToArray();
            d = ds.ToArray();
        }

        static void Side(Vector3[] corners, Vector3 m, float at, List<Vector3> ns, List<float> ds)
        {
            foreach (var c in corners) if (Vector3.Dot(m, c) > at + 0.002f) return;
            for (int i = 0; i < ns.Count; i++) if (Vector3.Dot(ns[i], m) > 0.9995f) return;
            ns.Add(m);
            ds.Add(at);
        }

        /// <summary>The same thing half a turn round the middle of the village.</summary>
        public Solid HalfTurn()
        {
            var c = new Vector3[corners.Length];
            for (int i = 0; i < c.Length; i++) c[i] = new Vector3(-corners[i].x, corners[i].y, -corners[i].z);
            return new Solid(c, Stuff) { Open = Open, Thin = Thin };
        }

        public static Solid Hull(Stuff stuff, params Vector3[] corners) => new Solid(corners, stuff);

        public static Solid Box(Vector3 a, Vector3 b, Stuff stuff) => new Solid(new[]
        {
            new Vector3(a.x, a.y, a.z), new Vector3(b.x, a.y, a.z), new Vector3(a.x, b.y, a.z), new Vector3(b.x, b.y, a.z),
            new Vector3(a.x, a.y, b.z), new Vector3(b.x, a.y, b.z), new Vector3(a.x, b.y, b.z), new Vector3(b.x, b.y, b.z),
        }, stuff);

        /// <summary>A box standing at foot, turned by yaw degrees.</summary>
        public static Solid Turned(Vector3 foot, Vector3 size, float yaw, Stuff stuff)
        {
            Vector3 x = Dir(yaw + 90f) * (size.x * 0.5f), z = Dir(yaw) * (size.z * 0.5f), y = Vector3.up * size.y;
            return new Solid(new[] { foot - x - z, foot + x - z, foot - x + z, foot + x + z, foot - x - z + y, foot + x - z + y, foot - x + z + y, foot + x + z + y }, stuff);
        }

        /// <summary>A post or a trunk with this many sides.</summary>
        public static Solid Post(Vector3 foot, float r, float top, float high, int sides, Stuff stuff)
        {
            var c = new Vector3[sides * 2];
            for (int i = 0; i < sides; i++)
            {
                var o = Dir(360f * (i + 0.5f) / sides);
                c[i] = foot + o * r;
                c[i + sides] = foot + o * top + Vector3.up * high;
            }
            return new Solid(c, stuff);
        }

        /// <summary>A sheet of roof or ramp: its upper side, and how thick it is straight down.</summary>
        public static Solid Sheet(Vector3 a, Vector3 b, Vector3 c, Vector3 e, float thick, Stuff stuff)
        {
            var t = Vector3.down * thick;
            return new Solid(new[] { a, b, c, e, a + t, b + t, c + t, e + t }, stuff);
        }

        public static Vector3 Dir(float yaw) => new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));

        public bool Near(Vector3 lo, Vector3 hi) =>
            lo.x < Max.x && hi.x > Min.x && lo.z < Max.z && hi.z > Min.z && lo.y < Max.y && hi.y > Min.y;

        /// <summary>Where a line straight down at x, z goes in at the top, and which way that faces. False: it misses, or starts inside.</summary>
        public bool Top(float x, float z, float from, out float y, out Vector3 up)
        {
            float hi = float.MaxValue, lo = float.MinValue;
            up = Vector3.up;
            y = 0f;
            for (int i = 0; i < n.Length; i++)
            {
                float left = d[i] - n[i].x * x - n[i].z * z;
                if (n[i].y > 1e-4f) { float at = left / n[i].y; if (at < hi) { hi = at; up = n[i]; } }
                else if (n[i].y < -1e-4f) lo = Mathf.Max(lo, left / n[i].y);
                else if (left < 0f) return false;
            }
            y = hi;
            return hi >= lo && hi <= from;
        }

        /// <summary>Where a line from a along way (of any length) goes in, as a part of way.</summary>
        public bool Ray(Vector3 a, Vector3 way, float before, out float t, out Vector3 face)
        {
            float into = float.MinValue, outof = before;
            face = Vector3.up;
            t = 0f;
            for (int i = 0; i < n.Length; i++)
            {
                float off = d[i] - Vector3.Dot(n[i], a), along = Vector3.Dot(n[i], way);
                if (along < -1e-7f) { float at = off / along; if (at > into) { into = at; face = n[i]; } }
                else if (along > 1e-7f) outof = Mathf.Min(outof, off / along);
                else if (off < 0f) return false;
                if (into > outof) return false;
            }
            t = into;
            return into >= 0f;
        }

        /// <summary>How far a body (a ball of radius r drawn from low to high) is from it: less than nothing means inside. face: the way out.</summary>
        public float Gap(Vector3 low, Vector3 high, float r, out Vector3 face)
        {
            float most = float.MinValue;
            face = Vector3.up;
            for (int i = 0; i < n.Length; i++)
            {
                float g = Mathf.Min(Vector3.Dot(n[i], low), Vector3.Dot(n[i], high)) - d[i] - r;
                if (g > most) { most = g; face = n[i]; }
            }
            return most;
        }
    }

    public enum LineKind { Rope, Pole, Beam, Rail, Branch, Perch }

    /// <summary>Something thin to balance on, from A to B. A perch is only as big as a foot: A and B are the same.</summary>
    public sealed class Line
    {
        public Vector3 A, B;
        public LineKind Kind;
        /// <summary>How far a rope hangs down in the middle.</summary>
        public float Sag;
        public float Long => Vector3.Distance(A, B);
        public bool Perch => Kind == LineKind.Perch;

        public Vector3 At(float t) => Vector3.Lerp(A, B, t) + Vector3.down * (Sag * 4f * t * (1f - t));

        /// <summary>How far along it the nearest point is, seen from above.</summary>
        public float Nearest(Vector3 p)
        {
            Vector3 w = B - A;
            float l = w.x * w.x + w.z * w.z;
            return l < 1e-4f ? 0f : Mathf.Clamp01(((p.x - A.x) * w.x + (p.z - A.z) * w.z) / l);
        }
    }

    /// <summary>One leaf of a paper wall, or a sliding door. It stands on a house's grid, a metre wide.</summary>
    public sealed class Panel
    {
        /// <summary>The middle of its foot when shut.</summary>
        public Vector3 Foot;
        public bool AlongX;
        /// <summary>It slides: this way along the wall. 0: it doesn't.</summary>
        public int Slides;
        /// <summary>Wood, not paper: no light, no blade and no one comes through.</summary>
        public bool Wood;
        public float High;
        public int House;
        public const float Thick = 0.05f;

        /// <summary>The leaf next to it that opens with it, or -1.</summary>
        public int Pair = -1;

        public Vector3 Way => AlongX ? Vector3.right : Vector3.forward;
        public Vector3 Out => AlongX ? Vector3.forward : Vector3.right;
        public Vector3 At(float open) => Foot + Way * (open * Slides * 0.94f);
    }
}
