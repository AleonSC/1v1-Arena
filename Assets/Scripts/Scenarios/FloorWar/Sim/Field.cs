using System.Collections.Generic;
using UnityEngine;

namespace Toys.Sim
{
    /// <summary>What stands on the battlefield. The first two come apart. All before Video can be shot over, and protect whoever is right behind them; nobody sees through the others.</summary>
    public enum Prop : byte
    {
        Blocks, Weak,
        Tape, Crayons, Pencils, Car, Shell, Spade, Rake,
        Video, Can, Comics, Lamp, Box, Pizza, Books, Ball, Teddy, Tunnel, Tower, Wall, Bucket, Truck,
    }

    /// <summary>Something to hide behind. Turn: degrees clockwise. Half: before it's turned; a round one's x is how far it reaches.</summary>
    public struct Cover
    {
        public Prop What;
        public Vector2 At, Half;
        public float Turn;
        public bool Round;
        /// <summary>Which of its kind it is, from 0: colours and letters go by it.</summary>
        public int Look;

        public bool Tall => What >= Prop.Video;
        public bool Breaks => What <= Prop.Weak;
    }

    /// <summary>
    /// How large a battlefield is, in the living room's own metres (see Den/Sim/Floor.cs): x to the right, y towards the far end. All of
    /// them are the same size; what stands on them is in Map.cs.
    /// </summary>
    public static class Field
    {
        public const float Mid = -0.1f, Left = Mid - 1.8f, Right = Mid + 1.8f, Near = -1.95f, Far = 0.85f;
        /// <summary>How close to a spot somebody has to be to hold it.</summary>
        public const float Reach = 0.27f;

        // ---------------------------------------------------------------- shapes

        public static Vector2 Turned(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return new Vector2(v.x * c + v.y * s, v.y * c - v.x * s); // clockwise from above
        }

        public static float YawOf(Vector2 v) => Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
        public static Vector2 Way(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));

        /// <summary>How far p is from the edge of it, below 0 inside, and the way out.</summary>
        public static float Off(in Cover c, Vector2 p, out Vector2 way)
        {
            if (c.Round)
            {
                Vector2 to = p - c.At;
                float far = to.magnitude;
                way = far > 1e-5f ? to / far : Vector2.up;
                return far - c.Half.x;
            }
            Vector2 q = Turned(p - c.At, -c.Turn), near = new Vector2(Mathf.Clamp(q.x, -c.Half.x, c.Half.x), Mathf.Clamp(q.y, -c.Half.y, c.Half.y)), off = q - near;
            float d = off.magnitude;
            if (d > 1e-5f) { way = Turned(off / d, c.Turn); return d; }
            float sx = c.Half.x - Mathf.Abs(q.x), sy = c.Half.y - Mathf.Abs(q.y);
            way = Turned(sx < sy ? new Vector2(Mathf.Sign(q.x), 0f) : new Vector2(0f, Mathf.Sign(q.y)), c.Turn);
            return -Mathf.Min(sx, sy);
        }

        /// <summary>Whether the way from a to b goes through it.</summary>
        public static bool Cuts(in Cover c, Vector2 a, Vector2 b)
        {
            if (c.Round)
            {
                Vector2 way = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(c.At - a, way) / Mathf.Max(1e-8f, way.sqrMagnitude));
                return (a + way * t - c.At).sqrMagnitude < c.Half.x * c.Half.x;
            }
            a = Turned(a - c.At, -c.Turn); b = Turned(b - c.At, -c.Turn);
            float from = 0f, to = 1f;
            return Clip(a.x, b.x - a.x, c.Half.x, ref from, ref to) && Clip(a.y, b.y - a.y, c.Half.y, ref from, ref to);
        }

        static bool Clip(float at, float way, float half, ref float from, ref float to)
        {
            if (Mathf.Abs(way) < 1e-7f) return Mathf.Abs(at) < half;
            float a = (-half - at) / way, b = (half - at) / way;
            if (a > b) (a, b) = (b, a);
            from = Mathf.Max(from, a); to = Mathf.Min(to, b);
            return from < to;
        }

        public static Vector2 Clamp(Vector2 p, float room = Rules.Body) => new Vector2(Mathf.Clamp(p.x, Left + room, Right - room), Mathf.Clamp(p.y, Near + room, Far - room));
    }

    /// <summary>Finds ways round everything, on a grid of squares of 4 cm.</summary>
    public sealed class Paths
    {
        const float Cell = 0.04f;
        readonly Map map;
        readonly int wide, deep;
        readonly bool[] shut;
        readonly float[] cost;
        readonly int[] from, mark;
        readonly List<int> open = new List<int>();
        readonly float[] guess;
        int round;

        public Paths(Map map)
        {
            this.map = map;
            wide = Mathf.CeilToInt((Field.Right - Field.Left) / Cell);
            deep = Mathf.CeilToInt((Field.Far - Field.Near) / Cell);
            int n = wide * deep;
            shut = new bool[n]; cost = new float[n]; guess = new float[n]; from = new int[n]; mark = new int[n];
            Survey(0);
        }

        Vector2 Middle(int i) => new Vector2(Field.Left + (i % wide + 0.5f) * Cell, Field.Near + (i / wide + 0.5f) * Cell);
        // Right between two squares, which the spots are, red gets the one that is for them what blue's is for blue.
        Vector2 tilt = new Vector2(1e-4f, 1e-4f);
        int At(Vector2 p) => Mathf.Clamp((int)((p.x + tilt.x - Field.Left) / Cell), 0, wide - 1) + wide * Mathf.Clamp((int)((p.y + tilt.y - Field.Near) / Cell), 0, deep - 1);

        /// <summary>broken: which of the things are gone, a bit for each. also: what stands in the way besides, for now.</summary>
        public void Survey(int broken, Cover[] also = null)
        {
            for (int i = 0; i < shut.Length; i++)
            {
                var p = Middle(i);
                // A hair less room than they need, so that what fits exactly fits on both sides.
                const float room = Map.Room - 1e-4f;
                shut[i] = !map.Free(p, broken, room);
                if (also != null) foreach (var c in also) shut[i] |= Field.Off(c, p, out _) < room;
            }
        }

        bool Straight(Vector2 a, Vector2 b)
        {
            float far = (b - a).magnitude;
            int steps = Mathf.CeilToInt(far / (Cell * 0.5f));
            for (int i = 1; i < steps; i++) if (shut[At(Vector2.Lerp(a, b, i / (float)steps))]) return false;
            return true;
        }

        /// <summary>
        /// Fills `way` with the corners from a to b, b last. Straight there if there's no way round. side: of two ways that are equally
        /// long blue takes the one that is for them what the other one is for red, or one of them would have the better corners.
        /// </summary>
        public void Find(Vector2 a, Vector2 b, List<Vector2> way, int side = 0)
        {
            int flipX = side == 0 ? 1 : -1, flipY = side == 1 && map.Turned ? -1 : 1;
            tilt = new Vector2(flipX, flipY) * 1e-4f;
            way.Clear();
            int start = At(a), goal = At(b);
            if (start == goal || Straight(a, b)) { way.Add(b); return; }
            round++;
            open.Clear();
            Visit(start, 0f, -1, goal);
            bool found = false;
            while (open.Count > 0)
            {
                int best = Pop();
                if (best == goal) { found = true; break; }
                if (mark[best] == -round) continue; // done with it
                mark[best] = -round;
                int x = best % wide, y = best / wide;
                for (int ky = -1; ky <= 1; ky++)
                    for (int kx = -1; kx <= 1; kx++)
                    {
                        int dx = kx * flipX, dy = ky * flipY;
                        if (dx == 0 && dy == 0 || x + dx < 0 || y + dy < 0 || x + dx >= wide || y + dy >= deep) continue;
                        int next = best + dx + dy * wide;
                        if (mark[next] == -round || shut[next] && next != goal) continue;
                        if (dx != 0 && dy != 0 && (shut[best + dx] || shut[best + dy * wide])) continue; // not round a corner
                        Visit(next, cost[best] + (dx != 0 && dy != 0 ? 1.4142f : 1f), best, goal);
                    }
            }
            way.Add(b);
            if (!found) return;
            // Back from the goal, and only where it has to bend.
            Vector2 last = b;
            int i = from[goal], before = goal;
            while (i >= 0 && i != start)
            {
                if (!Straight(Middle(i), last)) { last = Middle(before); way.Insert(0, last); }
                before = i;
                i = from[i];
            }
            if (!Straight(a, last) && before != goal) way.Insert(0, Middle(before));
        }

        void Visit(int n, float c, int parent, int goal)
        {
            if (mark[n] == round && cost[n] <= c) return;
            mark[n] = round; cost[n] = c; from[n] = parent;
            float dx = Mathf.Abs(n % wide - goal % wide), dy = Mathf.Abs(n / wide - goal / wide);
            guess[n] = c + Mathf.Max(dx, dy) + 0.4142f * Mathf.Min(dx, dy);
            // A heap, the shortest on top.
            open.Add(n);
            for (int i = open.Count - 1; i > 0;)
            {
                int up = (i - 1) / 2;
                if (guess[open[up]] <= guess[open[i]]) break;
                (open[up], open[i]) = (open[i], open[up]);
                i = up;
            }
        }

        int Pop()
        {
            int top = open[0], end = open.Count - 1;
            open[0] = open[end];
            open.RemoveAt(end);
            for (int i = 0; ;)
            {
                int least = i, l = i * 2 + 1, r = l + 1;
                if (l < end && guess[open[l]] < guess[open[least]]) least = l;
                if (r < end && guess[open[r]] < guess[open[least]]) least = r;
                if (least == i) break;
                (open[least], open[i]) = (open[i], open[least]);
                i = least;
            }
            return top;
        }
    }
}
