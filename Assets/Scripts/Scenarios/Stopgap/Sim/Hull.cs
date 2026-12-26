using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gap.Sim
{
    /// <summary>
    /// A solid without dents: a box, a drum, a slab. Junk is made of one or a few of them, and so are the rocks. The sides are
    /// loops of corners, counter-clockwise seen from outside.
    /// </summary>
    public sealed class Hull
    {
        public readonly Vector3[] Points;
        public readonly int[][] Sides;
        public readonly Vector3[] Normals;
        /// <summary>Which ways the edges run, each only once, and all the edges that run that way (two corners each).</summary>
        public readonly Vector3[] Ways;
        public readonly int[][] Edges;

        public Hull(Vector3[] points, int[][] sides)
        {
            Points = points;
            Sides = sides;
            Normals = new Vector3[sides.Length];
            var mid = Vector3.zero;
            foreach (var p in points) mid += p;
            mid /= points.Length;
            var ways = new List<Vector3>();
            var edges = new List<List<int>>();
            for (int s = 0; s < sides.Length; s++)
            {
                var loop = sides[s];
                var n = Vector3.zero;
                for (int i = 0; i < loop.Length; i++) n += Vector3.Cross(points[loop[i]] - mid, points[loop[(i + 1) % loop.Length]] - mid);
                n = Even(n);
                if (Vector3.Dot(n, points[loop[0]] - mid) < 0f) { Array.Reverse(loop); n = -n; }
                Normals[s] = n;
                for (int i = 0; i < loop.Length; i++)
                {
                    int a = loop[i], b = loop[(i + 1) % loop.Length];
                    if (a > b) continue; // the side next to this one has it the other way round
                    var way = Even(points[b] - points[a]);
                    int k = 0;
                    while (k < ways.Count && Mathf.Abs(Vector3.Dot(ways[k], way)) < 0.9999f) k++;
                    if (k == ways.Count) { ways.Add(way); edges.Add(new List<int>()); }
                    edges[k].Add(a);
                    edges[k].Add(b);
                }
            }
            Ways = ways.ToArray();
            Edges = new int[edges.Count][];
            for (int i = 0; i < Edges.Length; i++) Edges[i] = edges[i].ToArray();
        }

        static Vector3 Even(Vector3 v) { float m = v.magnitude; return m > 1e-9f ? v / m : Vector3.up; }

        /// <summary>A box, `half` to each side of its middle.</summary>
        public static Hull Box(Vector3 at, Vector3 half) => Taper(at, half, Vector2.one, Vector2.one);
        public static Hull Box(Vector3 at, Vector3 half, Quaternion turn) => Turned(Box(Vector3.zero, half), at, turn);

        /// <summary>A box whose top and bottom are that much of its width and length: tubs, boats, cones.</summary>
        public static Hull Taper(Vector3 at, Vector3 half, Vector2 bottom, Vector2 top)
        {
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                var by = (i & 2) == 0 ? bottom : top;
                p[i] = at + new Vector3((i & 1) == 0 ? -half.x * by.x : half.x * by.x, (i & 2) == 0 ? -half.y : half.y, (i & 4) == 0 ? -half.z * by.y : half.z * by.y);
            }
            return new Hull(p, new[] { new[] { 0, 1, 5, 4 }, new[] { 2, 3, 7, 6 }, new[] { 0, 1, 3, 2 }, new[] { 4, 5, 7, 6 }, new[] { 0, 2, 6, 4 }, new[] { 1, 3, 7, 5 } });
        }

        /// <summary>A drum of `n` sides. Its axis runs along x (0), y (1) or z (2); `flat` lays a side down instead of an edge.</summary>
        public static Hull Drum(Vector3 at, int axis, float radius, float half, int n, float end = 1f)
        {
            var p = new Vector3[n * 2];
            float r = radius / Mathf.Cos(Mathf.PI / n); // the sides are as far out as the round thing is, the edges a bit farther
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f) * 2f * Mathf.PI / n, u = Mathf.Sin(a) * r, v = Mathf.Cos(a) * r;
                p[i] = at + On(axis, u, v, -half);
                p[i + n] = at + On(axis, u * end, v * end, half);
            }
            return Prism(p, n);
        }
        static Vector3 On(int axis, float u, float v, float along) => axis == 0 ? new Vector3(along, v, u) : axis == 1 ? new Vector3(u, along, v) : new Vector3(u, v, along);

        /// <summary>A slab whose outline, seen from above, is these corners (x, z), without dents.</summary>
        public static Hull Slab(Vector2[] outline, float low, float high, float flare = 1f)
        {
            int n = outline.Length;
            var p = new Vector3[n * 2];
            var mid = Vector2.zero;
            foreach (var c in outline) mid += c / n;
            for (int i = 0; i < n; i++)
            {
                var foot = mid + (outline[i] - mid) * flare;
                p[i] = new Vector3(foot.x, low, foot.y);
                p[i + n] = new Vector3(outline[i].x, high, outline[i].y);
            }
            return Prism(p, n);
        }

        static Hull Prism(Vector3[] p, int n)
        {
            var sides = new int[n + 2][];
            sides[n] = new int[n];
            sides[n + 1] = new int[n];
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                sides[i] = new[] { i, j, j + n, i + n };
                sides[n][i] = i;
                sides[n + 1][i] = i + n;
            }
            return new Hull(p, sides);
        }

        public static Hull Turned(Hull h, Vector3 at, Quaternion turn)
        {
            var p = new Vector3[h.Points.Length];
            for (int i = 0; i < p.Length; i++) p[i] = at + turn * h.Points[i];
            var sides = new int[h.Sides.Length][];
            for (int i = 0; i < sides.Length; i++) sides[i] = (int[])h.Sides[i].Clone();
            return new Hull(p, sides);
        }
    }

    /// <summary>A hull where it is now: its corners and directions out in the world.</summary>
    public sealed class Shape
    {
        public readonly Hull Hull;
        public readonly Vector3[] P, N, W;
        public Vector3 Mid, Low, High;

        public Shape(Hull hull)
        {
            Hull = hull;
            P = new Vector3[hull.Points.Length];
            N = new Vector3[hull.Normals.Length];
            W = new Vector3[hull.Ways.Length];
        }

        public void Place(Vector3 at, Quaternion q)
        {
            // As a matrix: three times fewer sums than turning every corner by the quaternion.
            float x2 = q.x + q.x, y2 = q.y + q.y, z2 = q.z + q.z;
            float xx = q.x * x2, yy = q.y * y2, zz = q.z * z2, xy = q.x * y2, xz = q.x * z2, yz = q.y * z2, wx = q.w * x2, wy = q.w * y2, wz = q.w * z2;
            float a = 1f - yy - zz, b = xy - wz, c = xz + wy, d = xy + wz, e = 1f - xx - zz, f = yz - wx, g = xz - wy, h = yz + wx, i = 1f - xx - yy;
            Vector3 lo = new Vector3(1e9f, 1e9f, 1e9f), hi = -lo, sum = Vector3.zero;
            var from = Hull.Points;
            for (int k = 0; k < P.Length; k++)
            {
                var v = from[k];
                float x = at.x + a * v.x + b * v.y + c * v.z, y = at.y + d * v.x + e * v.y + f * v.z, z = at.z + g * v.x + h * v.y + i * v.z;
                P[k] = new Vector3(x, y, z);
                sum.x += x; sum.y += y; sum.z += z;
                if (x < lo.x) lo.x = x; if (y < lo.y) lo.y = y; if (z < lo.z) lo.z = z;
                if (x > hi.x) hi.x = x; if (y > hi.y) hi.y = y; if (z > hi.z) hi.z = z;
            }
            Low = lo; High = hi; Mid = sum / P.Length;
            from = Hull.Normals;
            for (int k = 0; k < N.Length; k++) { var v = from[k]; N[k] = new Vector3(a * v.x + b * v.y + c * v.z, d * v.x + e * v.y + f * v.z, g * v.x + h * v.y + i * v.z); }
            from = Hull.Ways;
            for (int k = 0; k < W.Length; k++) { var v = from[k]; W[k] = new Vector3(a * v.x + b * v.y + c * v.z, d * v.x + e * v.y + f * v.z, g * v.x + h * v.y + i * v.z); }
        }

        /// <summary>Where a ray first meets it: how far along, and which way that side faces. Not from the inside.</summary>
        public bool Cast(Vector3 from, Vector3 way, float far, out float at, out Vector3 normal)
        {
            at = 0f;
            normal = Vector3.zero;
            float leave = far;
            int through = -1;
            for (int s = 0; s < N.Length; s++)
            {
                var n = N[s];
                float gap = Vector3.Dot(n, from - P[Hull.Sides[s][0]]), rate = Vector3.Dot(n, way);
                if (rate > -1e-7f && rate < 1e-7f) { if (gap > 0f) return false; continue; }
                float t = -gap / rate;
                if (rate < 0f) { if (t > at) { at = t; through = s; } }
                else if (t < leave) leave = t;
                if (at > leave) return false;
            }
            if (through < 0) return false;
            normal = N[through];
            return true;
        }
    }

    /// <summary>How two hulls touch: at most four spots, all pushed apart along one direction (out of A, into B).</summary>
    public struct Spots
    {
        public const int Most = 4;
        public int Count;
        public Vector3 Normal;
        public Vector3 A, B, C, D;
        public Vector4 Gaps;
        public Vector3 this[int i]
        {
            get => i == 0 ? A : i == 1 ? B : i == 2 ? C : D;
            set { if (i == 0) A = value; else if (i == 1) B = value; else if (i == 2) C = value; else D = value; }
        }
    }

    /// <summary>
    /// Finds how two hulls touch by looking for the direction in which they overlap least: out of a side of the one, out of a side
    /// of the other, or square to an edge of each. One of these per world: it has scratch paper.
    /// </summary>
    public sealed class Feeler
    {
        Vector3[] poly = new Vector3[64], clipped = new Vector3[64];
        readonly float[] gaps = new float[64];

        static float Lowest(Vector3[] p, Vector3 n)
        {
            float low = float.MaxValue;
            for (int i = 0; i < p.Length; i++) { float d = p[i].x * n.x + p[i].y * n.y + p[i].z * n.z; if (d < low) low = d; }
            return low;
        }
        static float Highest(Vector3[] p, Vector3 n)
        {
            float high = float.MinValue;
            for (int i = 0; i < p.Length; i++) { float d = p[i].x * n.x + p[i].y * n.y + p[i].z * n.z; if (d > high) high = d; }
            return high;
        }

        static float SideGap(Shape a, Shape b, int s)
        {
            var n = a.N[s];
            return Lowest(b.P, n) - Vector3.Dot(n, a.P[a.Hull.Sides[s][0]]);
        }
        static bool EdgeGap(Shape a, Shape b, int i, int j, out Vector3 n, out float gap)
        {
            n = Vector3.Cross(a.W[i], b.W[j]);
            gap = 0f;
            float m = n.sqrMagnitude;
            if (m < 1e-3f) return false; // side by side: the sides themselves have been tried
            n /= Mathf.Sqrt(m);
            if (Vector3.Dot(n, b.Mid - a.Mid) < 0f) n = -n;
            gap = Lowest(b.P, n) - Highest(a.P, n);
            return true;
        }

        /// <summary>`last`: what kept them apart the last time, which mostly still does. Nothing when they are farther apart than `margin`.</summary>
        public bool Touch(Shape a, Shape b, float margin, ref int last, out Spots spots)
        {
            spots = default;
            int na = a.N.Length, nb = b.N.Length, wa = a.W.Length, wb = b.W.Length;
            if (last > 0)
            {
                int k = last - 1;
                if (k < na) { if (SideGap(a, b, k) > margin) return false; }
                else if (k < na + nb) { if (SideGap(b, a, k - na) > margin) return false; }
                else { k -= na + nb; if (EdgeGap(a, b, k / wb, k % wb, out _, out float g) && g > margin) return false; }
                last = 0;
            }

            float bestA = float.MinValue, bestB = float.MinValue, bestEdge = float.MinValue;
            int sideA = 0, sideB = 0, ea = 0, eb = 0;
            Vector3 edgeWay = Vector3.up;
            for (int s = 0; s < na; s++)
            {
                float g = SideGap(a, b, s);
                if (g > margin) { last = 1 + s; return false; }
                if (g > bestA) { bestA = g; sideA = s; }
            }
            for (int s = 0; s < nb; s++)
            {
                float g = SideGap(b, a, s);
                if (g > margin) { last = 1 + na + s; return false; }
                if (g > bestB) { bestB = g; sideB = s; }
            }
            for (int i = 0; i < wa; i++) for (int j = 0; j < wb; j++)
            {
                if (!EdgeGap(a, b, i, j, out var n, out float g)) continue;
                if (g > margin) { last = 1 + na + nb + i * wb + j; return false; }
                if (g > bestEdge) { bestEdge = g; ea = i; eb = j; edgeWay = n; }
            }

            // Sides make steadier contacts than edges, and the same side as last time is steadier than another as good.
            if (bestEdge > Mathf.Max(bestA, bestB) + 0.004f) { Cross(a, b, ea, eb, edgeWay, bestEdge, ref spots); return true; }
            bool byA = bestA >= bestB - 0.002f;
            Lay(byA ? a : b, byA ? b : a, byA ? sideA : sideB, margin, ref spots);
            if (!byA) spots.Normal = -spots.Normal;
            return spots.Count > 0;
        }

        static void Cross(Shape a, Shape b, int ea, int eb, Vector3 n, float gap, ref Spots spots)
        {
            Outermost(a, ea, n, out var a0, out var a1);
            Outermost(b, eb, -n, out var b0, out var b1);
            Vector3 u = a1 - a0, v = b1 - b0, w = a0 - b0;
            float uu = Vector3.Dot(u, u), uv = Vector3.Dot(u, v), vv = Vector3.Dot(v, v), uw = Vector3.Dot(u, w), vw = Vector3.Dot(v, w), den = uu * vv - uv * uv;
            float s = den > 1e-9f ? Mathf.Clamp01((uv * vw - vv * uw) / den) : 0.5f, t = vv > 1e-9f ? Mathf.Clamp01((uv * s + vw) / vv) : 0.5f;
            spots.Normal = n;
            spots.Count = 1;
            spots.A = (a0 + u * s + b0 + v * t) * 0.5f;
            spots.Gaps = new Vector4(gap, 0f, 0f, 0f);
        }
        static void Outermost(Shape a, int way, Vector3 n, out Vector3 p, out Vector3 q)
        {
            var edges = a.Hull.Edges[way];
            float best = float.MinValue;
            int at = 0;
            for (int i = 0; i < edges.Length; i += 2)
            {
                float d = Vector3.Dot(n, a.P[edges[i]] + a.P[edges[i + 1]]);
                if (d > best) { best = d; at = i; }
            }
            p = a.P[edges[at]];
            q = a.P[edges[at + 1]];
        }

        /// <summary>`b` lies against side `s` of `a`: the part of b's nearest side that is within a's outline.</summary>
        void Lay(Shape a, Shape b, int s, float margin, ref Spots spots)
        {
            var n = a.N[s];
            float least = float.MaxValue;
            int other = 0;
            for (int i = 0; i < b.N.Length; i++) { float d = Vector3.Dot(b.N[i], n); if (d < least) { least = d; other = i; } }
            var loop = b.Hull.Sides[other];
            int count = loop.Length;
            for (int i = 0; i < count; i++) poly[i] = b.P[loop[i]];

            var rim = a.Hull.Sides[s];
            for (int i = 0; i < rim.Length && count > 0; i++)
            {
                Vector3 p = a.P[rim[i]], q = a.P[rim[(i + 1) % rim.Length]];
                var outward = Vector3.Cross(q - p, n);
                int kept = 0;
                var before = poly[count - 1];
                float was = Vector3.Dot(outward, before - p);
                for (int k = 0; k < count; k++)
                {
                    var here = poly[k];
                    float now = Vector3.Dot(outward, here - p);
                    if (now <= 0f != was <= 0f && kept < clipped.Length) clipped[kept++] = before + (here - before) * (was / (was - now));
                    if (now <= 0f && kept < clipped.Length) clipped[kept++] = here;
                    before = here;
                    was = now;
                }
                var swap = poly; poly = clipped; clipped = swap;
                count = kept;
            }

            var start = a.P[rim[0]];
            int left = 0;
            for (int i = 0; i < count; i++)
            {
                float gap = Vector3.Dot(n, poly[i] - start);
                if (gap > margin) continue;
                poly[left] = poly[i] - n * (gap * 0.5f);
                gaps[left++] = gap;
            }
            spots.Normal = n;
            Pick(left, n, ref spots);
        }

        /// <summary>At most four of the spots: the deepest, the one farthest from it, and the widest to each side.</summary>
        void Pick(int count, Vector3 n, ref Spots spots)
        {
            if (count <= Spots.Most)
            {
                for (int i = 0; i < count; i++) { spots[i] = poly[i]; spots.Gaps[i] = gaps[i]; }
                spots.Count = count;
                return;
            }
            int one = 0, two = 0, three = -1, four = -1;
            for (int i = 1; i < count; i++) if (gaps[i] < gaps[one] - 1e-4f) one = i;
            float far = -1f;
            for (int i = 0; i < count; i++) { float d = (poly[i] - poly[one]).sqrMagnitude; if (d > far) { far = d; two = i; } }
            float most = 1e-6f, least = -1e-6f;
            var across = Vector3.Cross(n, poly[two] - poly[one]);
            for (int i = 0; i < count; i++)
            {
                float d = Vector3.Dot(across, poly[i] - poly[one]);
                if (d > most) { most = d; three = i; }
                if (d < least) { least = d; four = i; }
            }
            Add(ref spots, one); Add(ref spots, two);
            if (three >= 0) Add(ref spots, three);
            if (four >= 0) Add(ref spots, four);
        }
        void Add(ref Spots spots, int i) { spots[spots.Count] = poly[i]; spots.Gaps[spots.Count++] = gaps[i]; }
    }
}
