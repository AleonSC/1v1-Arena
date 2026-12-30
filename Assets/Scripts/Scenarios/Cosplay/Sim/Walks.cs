using System.Collections.Generic;
using UnityEngine;

namespace Cosplay.Sim
{
    /// <summary>
    /// Where people walk through the hall. The aisles are a net of lines; everybody keeps to the right, turns right wherever they can and
    /// comes back at the end of an aisle. So every lane is a closed loop, and no two of them ever cross.
    /// </summary>
    public sealed class Walks
    {
        /// <summary>One of the loops: a point every Step metres, the light there, and how fast everybody on it walks.</summary>
        public sealed class Lane
        {
            public Vector2[] At; public Vector4[] Lamp; public float Speed;
            public float Length => At.Length * Step;

            /// <summary>So many metres along it, round and round.</summary>
            public void Find(float along, out Vector2 at, out Vector2 ahead, out Vector4 lamp)
            {
                float f = Mathf.Repeat(along, Length) / Step;
                int n = At.Length, i = Mathf.Min((int)f, n - 1), j = (i + 1) % n;
                f -= i;
                at = Vector2.Lerp(At[i], At[j], f);
                ahead = (Vector2.Lerp(At[(i + 2) % n], At[(i + 3) % n], f) - Vector2.Lerp(At[(i + n - 2) % n], At[(i + n - 1) % n], f)).normalized;
                lamp = Lamp[i] * (1f - f) + Lamp[j] * f;
            }
        }

        public const float Step = 0.25f;
        const float Turned = 28f;    // the hall, to whoever looks down from the balcony: see hall.py
        const float Bucket = 2.5f;

        // In metres along the hall's own walls, as in hall.py: round whatever stands in the way, with room for 1.6 m on both sides
        static readonly Vector2[] Corners =
        {
            V(8.7f, 6f), V(8.7f, 11f), V(9.6f, 15.5f), V(9.5f, 18.5f), V(7.6f, 24f), V(7.6f, 33f), V(6.4f, 36f), V(5.1f, 40f), V(5.3f, 49f),   // 0-8: the aisle in the middle
            V(5f, 54f), V(8.5f, 58f), V(10f, 63f), V(9.6f, 68f), V(9.4f, 73f),                                                               // 9-13: and its far end
            V(33f, 6f), V(33f, 18f), V(33.6f, 24f), V(33f, 31f), V(33f, 42f), V(32.4f, 50.2f),                                               // 14-19: the one on the right
            V(32.8f, 54f), V(35.2f, 58.5f), V(35.2f, 64.5f), V(33.4f, 69f), V(33f, 87f),                                                         // 20-24: and its far end
            V(40f, 50.2f), V(82f, 50.2f),                                                                                                    // 25-26: across, to the right
            V(-3f, 49.2f), V(-10f, 48.2f), V(-39f, 47.8f),                                                                                   // 27-29: across, to the left
            V(-10f, 40f), V(-11f, 24f),                                                                                                      // 30-31: in front of the music stage
        };
        static readonly int[][] Lines =
        {
            new[] { 13, 12, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1, 0, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24 },
            new[] { 19, 25, 26 }, new[] { 8, 27, 28, 29 }, new[] { 7, 30, 28 }, new[] { 30, 31 },
        };
        static readonly float[] Aside = { 0.5f, 1.25f }, Speeds = { 1.18f, 0.98f };

        public readonly Lane[] Lanes;
        /// <summary>For each of the venue's spots: people come by too close to stand there, and somebody walks in front of whoever does.</summary>
        public readonly bool[] Taken, Passed;

        static Vector2 V(float u, float v) => new Vector2(u, v);
        static Vector2 Right(Vector2 way) => new Vector2(way.y, -way.x);

        public Walks(Venue venue)
        {
            var all = new List<Lane>();
            foreach (var loop in Loops())
                for (int k = 0; k < Aside.Length; k++) all.Add(new Lane { At = Smooth(Beside(loop, Aside[k])), Speed = Speeds[k] });
            Lanes = all.ToArray();

            var spots = venue.Spots;
            var near = new Dictionary<(int, int), List<int>>();
            for (int i = 0; i < spots.Length; i++)
            {
                var k = Key(spots[i].At);
                if (!near.TryGetValue(k, out var l)) near[k] = l = new List<int>();
                l.Add(i);
            }
            Taken = new bool[spots.Length]; Passed = new bool[spots.Length];
            foreach (var lane in Lanes)
            {
                lane.Lamp = new Vector4[lane.At.Length];
                for (int i = 0; i < lane.At.Length; i++) lane.Lamp[i] = Light(spots, near, lane.At[i]);
                foreach (var p in lane.At)
                    foreach (int i in Around(near, p, 1)) if ((spots[i].At - p).sqrMagnitude < 0.8f * 0.8f) Taken[i] = true;
            }
            for (int i = 0; i < spots.Length; i++)
            {
                float far = spots[i].At.magnitude;
                if (far < Rules.Nearest || far > Rules.Furthest || spots[i].Shows < Rules.Shows) continue; // only those on the list have to be seen all the time
                Vector2 way = spots[i].At / far;
                foreach (var lane in Lanes)
                    for (int j = 0; j < lane.At.Length && !Passed[i]; j += 2)
                    {
                        Vector2 d = spots[i].At - lane.At[j];
                        float along = Vector2.Dot(d, way);
                        Passed[i] = along > -0.5f && along < far * Rules.InFront + 0.3f && Mathf.Abs(d.x * way.y - d.y * way.x) < 0.85f;
                    }
            }
        }

        static (int, int) Key(Vector2 at) => (Mathf.FloorToInt(at.x / Bucket), Mathf.FloorToInt(at.y / Bucket));

        static IEnumerable<int> Around(Dictionary<(int, int), List<int>> near, Vector2 at, int wide)
        {
            var (x, y) = Key(at);
            for (int i = -wide; i <= wide; i++) for (int j = -wide; j <= wide; j++) if (near.TryGetValue((x + i, y + j), out var l)) foreach (int k in l) yield return k;
        }

        /// <summary>What falls on people who stand near there.</summary>
        static Vector4 Light(Spot[] spots, Dictionary<(int, int), List<int>> near, Vector2 at)
        {
            Vector4 sum = Vector4.zero;
            float all = 0f;
            for (int wide = 1; wide < 12 && all == 0f; wide++)
                foreach (int i in Around(near, at, wide)) { float k = 1f / (0.5f + (spots[i].At - at).sqrMagnitude); sum += spots[i].Lamp * k; all += k; }
            if (all == 0f) return new Vector4(0f, 1f, 0f, 0.5f);
            sum *= 1f / all;
            Vector3 from = new Vector3(sum.x, sum.y, sum.z).normalized;
            return new Vector4(from.x, from.y, from.z, sum.w);
        }

        /// <summary>Along every line on both sides, always taking the first turn to the right.</summary>
        static List<List<Vector2>> Loops()
        {
            float s = Mathf.Sin(Turned * Mathf.Deg2Rad), c = Mathf.Cos(Turned * Mathf.Deg2Rad);
            var at = new Vector2[Corners.Length];
            for (int i = 0; i < at.Length; i++) at[i] = new Vector2(Corners[i].x * c - Corners[i].y * s, Corners[i].x * s + Corners[i].y * c);
            var next = new List<int>[at.Length];
            for (int i = 0; i < next.Length; i++) next[i] = new List<int>();
            foreach (var l in Lines) for (int i = 1; i < l.Length; i++) { next[l[i - 1]].Add(l[i]); next[l[i]].Add(l[i - 1]); }

            var been = new HashSet<(int, int)>();
            var loops = new List<List<Vector2>>();
            for (int i = 0; i < next.Length; i++)
                foreach (int first in next[i])
                {
                    if (been.Contains((i, first))) continue;
                    var loop = new List<Vector2>();
                    int from = i, to = first;
                    while (been.Add((from, to)))
                    {
                        loop.Add(at[from]);
                        int turn = from;
                        float best = 999f;
                        Vector2 way = at[to] - at[from];
                        foreach (int n in next[to])
                        {
                            if (n == from) continue;
                            Vector2 then = at[n] - at[to];
                            float left = Mathf.Atan2(way.x * then.y - way.y * then.x, Vector2.Dot(way, then));
                            if (left < best) { best = left; turn = n; }
                        }
                        from = to; to = turn;
                    }
                    loops.Add(loop);
                }
            return loops;
        }

        /// <summary>The same loop so many metres to the right.</summary>
        static List<Vector2> Beside(List<Vector2> loop, float off)
        {
            var to = new List<Vector2>();
            for (int i = 0; i < loop.Count; i++)
            {
                Vector2 p = loop[i], a = (p - loop[(i + loop.Count - 1) % loop.Count]).normalized, b = (loop[(i + 1) % loop.Count] - p).normalized, ra = Right(a), rb = Right(b);
                float same = Vector2.Dot(ra, rb);
                if (same < -0.9f) { to.Add(p + (a + ra) * off); to.Add(p + (a + rb) * off); } // the end of an aisle: round and back
                else to.Add(p + (ra + rb) * (off / (1f + same)));
            }
            return to;
        }

        /// <summary>A point every Step metres, and no sharp corners.</summary>
        static Vector2[] Smooth(List<Vector2> loop)
        {
            var a = Even(loop);
            foreach (int wide in new[] { 3, 2 })
            {
                var b = new Vector2[a.Length];
                for (int i = 0; i < a.Length; i++)
                {
                    Vector2 sum = Vector2.zero;
                    for (int j = -wide; j <= wide; j++) sum += a[(i + j + a.Length) % a.Length];
                    b[i] = sum * (1f / (2 * wide + 1));
                }
                a = b;
            }
            return Even(a);
        }

        static Vector2[] Even(IList<Vector2> loop)
        {
            float all = 0f;
            for (int i = 0; i < loop.Count; i++) all += (loop[(i + 1) % loop.Count] - loop[i]).magnitude;
            var to = new Vector2[Mathf.RoundToInt(all / Step)];
            float each = all / to.Length, done = 0f;
            for (int i = 0, n = 0; i < loop.Count; i++)
            {
                Vector2 p = loop[i], q = loop[(i + 1) % loop.Count];
                float l = (q - p).magnitude;
                for (; n < to.Length && n * each <= done + l; n++) to[n] = Vector2.Lerp(p, q, (n * each - done) / Mathf.Max(l, 0.0001f));
                done += l;
                if (i == loop.Count - 1) for (; n < to.Length; n++) to[n] = q;
            }
            return to;
        }
    }
}
