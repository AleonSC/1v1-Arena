using System.Collections.Generic;
using UnityEngine;

namespace Hushed.Sim
{
    /// <summary>
    /// The platform: an island between two tracks, 44 metres long. x goes across it, y along it. Art/Hush/base.py has the same
    /// numbers, as the models are made from them.
    /// </summary>
    public static class Station
    {
        /// <summary>The edge itself, and how close to it people walk.</summary>
        public const float Edge = 6.6f, HalfWidth = 6.15f, HalfLength = 22f, Ceiling = 3.9f;

        /// <summary>Something that stands on the platform. Tall ones can't be seen or shot through.</summary>
        public readonly struct Block
        {
            public readonly Vector2 At, Half;
            public readonly float High;
            public bool Tall => High > 1.6f;
            public Block(float x, float y, float hx, float hy, float high) { At = new Vector2(x, y); Half = new Vector2(hx, hy); High = high; }
        }

        public const float PillarX = 3.3f, PillarHalf = 0.38f;
        public static readonly float[] PillarZ = { -16f, -10.5f, -5f, 5f, 10.5f, 16f };
        /// <summary>The stairs up to the street. Their way in is at the far end from the middle, StairsOut from it.</summary>
        public const float StairsAt = 11.6f, StairsHalf = 3f, StairsWide = 1.35f, StairsOut = 15.4f;
        /// <summary>Somebody on the stairs: up = 0 at their foot, 1 out of sight. end: -1 or 1.</summary>
        public static Vector3 OnStairs(int end, float up)
        {
            float z = StairsOut + 0.35f - up * 6f;
            return new Vector3(0f, Mathf.Max(0f, (StairsAt + StairsHalf - z) * StairsSteep), end * z);
        }
        public const float StairsSteep = 0.66f;
        /// <summary>The news-stand in the middle.</summary>
        public const float KioskWide = 1.22f, KioskDeep = 1.22f;
        /// <summary>The middle of each bench, and which way it looks: 1 = towards +x.</summary>
        public static readonly Vector3[] Benches = { new Vector3(3.3f, 1f, 7.75f), new Vector3(-3.3f, -1f, -7.75f), new Vector3(-3.3f, -1f, 13.25f), new Vector3(3.3f, 1f, -13.25f) };
        public const float BenchDeep = 0.27f, BenchWide = 0.85f;

        public static readonly Vector2[] Bins = { new Vector2(3.3f, 9.81f), new Vector2(-3.3f, -9.81f), new Vector2(-3.3f, 11.19f), new Vector2(3.3f, -11.19f) };

        public static readonly Block[] Blocks = MakeBlocks();
        static Block[] MakeBlocks()
        {
            var all = new List<Block>();
            foreach (float z in PillarZ) for (int s = -1; s < 2; s += 2) all.Add(new Block(s * PillarX, z, PillarHalf, PillarHalf, 4f));
            all.Add(new Block(0f, 0f, KioskWide, KioskDeep, 2.4f));
            for (int s = -1; s < 2; s += 2)
            {
                all.Add(new Block(0f, s * StairsAt, StairsWide, StairsHalf, 4f));
                all.Add(new Block(0f, s * MachineAt, 1f, 0.44f, 1.92f));
            }
            foreach (var b in Benches) all.Add(new Block(b.x, b.z, BenchDeep, BenchWide, 0.93f));
            foreach (var b in Bins) all.Add(new Block(b.x, b.y, 0.31f, 0.31f, 1.14f));
            return all.ToArray();
        }

        /// <summary>A drinks and a ticket machine stand against each of the stairs and look at the middle.</summary>
        public const float MachineAt = 8.16f;

        /// <summary>What breaks when it's shot: lamps first, then the machines and the news-stand's windows.</summary>
        public static readonly Vector3[] Fixtures = MakeFixtures();
        public const int Lamps = 16;
        static Vector3[] MakeFixtures()
        {
            var all = new List<Vector3>();
            foreach (float z in new[] { -13.3f, -7.9f, -2.6f, 2.6f, 7.9f, 13.3f }) for (int s = -1; s < 2; s += 2) all.Add(new Vector3(s * 4.9f, LampHigh, z));
            foreach (float z in new[] { -18.6f, -4.6f, 4.6f, 18.6f }) all.Add(new Vector3(0f, LampHigh, z));
            all.Add(new Vector3(0f, 1.15f, -(MachineAt - 0.44f))); all.Add(new Vector3(0f, 1.15f, MachineAt - 0.44f));
            all.Add(new Vector3(-KioskWide, 1.45f, 0f)); all.Add(new Vector3(KioskWide, 1.45f, 0f));
            return all.ToArray();
        }
        public const float LampHigh = 2.85f, LampSize = 0.24f;

        /// <summary>Where a ray from p along the unit vector d meets fixture i, or a big number.</summary>
        public static float FixtureHit(int i, Vector3 p, Vector3 d)
        {
            var c = Fixtures[i];
            if (i < Lamps)
            {
                var to = c - p;
                float t = Vector3.Dot(to, d);
                float off = (to - d * t).sqrMagnitude;
                return t > 0f && off < LampSize * LampSize ? t : Far;
            }
            bool machine = i < Lamps + 2;
            var h = machine ? new Vector3(0.95f, 0.6f, 0.06f) : new Vector3(0.06f, 0.5f, 0.9f);
            return BoxHit(c - h, c + h, p, d);
        }
        public const float Far = 1e6f;

        // ---------------------------------------------------------------- standing and walking

        public static Vector2 Settle(Vector2 p, float body = Rules.Body)
        {
            for (int round = 0; round < 2; round++)
            {
                p = new Vector2(Mathf.Clamp(p.x, -HalfWidth, HalfWidth), Mathf.Clamp(p.y, -HalfLength + body, HalfLength - body));
                foreach (var b in Blocks)
                {
                    float dx = p.x - b.At.x, dy = p.y - b.At.y, qx = b.Half.x + body - Mathf.Abs(dx), qy = b.Half.y + body - Mathf.Abs(dy);
                    if (qx <= 0f || qy <= 0f) continue;
                    if (qx < qy) p.x = b.At.x + (dx < 0f ? -1f : 1f) * (b.Half.x + body);
                    else p.y = b.At.y + (dy < 0f ? -1f : 1f) * (b.Half.y + body);
                }
            }
            return p;
        }

        public static bool Open(Vector2 p, float body = Rules.Body)
        {
            if (Mathf.Abs(p.x) > HalfWidth + 1e-3f || Mathf.Abs(p.y) > HalfLength - body + 1e-3f) return false;
            foreach (var b in Blocks) if (Mathf.Abs(p.x - b.At.x) < b.Half.x + body - 1e-3f && Mathf.Abs(p.y - b.At.y) < b.Half.y + body - 1e-3f) return false;
            return true;
        }

        /// <summary>Whether the straight way from a to b is free for somebody that wide.</summary>
        public static bool Walkable(Vector2 a, Vector2 b, float body = Rules.Body)
        {
            foreach (var k in Blocks) if (Crosses(k, a, b, body - 1e-3f)) return false;
            return true;
        }

        /// <summary>Whether nothing tall stands between a and b.</summary>
        public static bool Sight(Vector2 a, Vector2 b)
        {
            foreach (var k in Blocks) if (k.Tall && Crosses(k, a, b, 0f)) return false;
            return true;
        }

        static bool Crosses(Block k, Vector2 a, Vector2 b, float grow)
        {
            float from = 0f, to = 1f;
            for (int i = 0; i < 2; i++)
            {
                float d = b[i] - a[i], lo = k.At[i] - k.Half[i] - grow - a[i], hi = k.At[i] + k.Half[i] + grow - a[i];
                if (Mathf.Abs(d) < 1e-7f) { if (lo > 0f || hi < 0f) return false; continue; }
                float t0 = lo / d, t1 = hi / d;
                if (t0 > t1) { float t = t0; t0 = t1; t1 = t; }
                from = Mathf.Max(from, t0); to = Mathf.Min(to, t1);
                if (from >= to) return false;
            }
            return true;
        }

        // ---------------------------------------------------------------- shots

        static float BoxHit(Vector3 lo, Vector3 hi, Vector3 p, Vector3 d)
        {
            float from = 0f, to = Far;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(d[i]) < 1e-7f) { if (p[i] < lo[i] || p[i] > hi[i]) return Far; continue; }
                float t0 = (lo[i] - p[i]) / d[i], t1 = (hi[i] - p[i]) / d[i];
                if (t0 > t1) { float t = t0; t0 = t1; t1 = t; }
                from = Mathf.Max(from, t0); to = Mathf.Min(to, t1);
                if (from > to) return Far;
            }
            return from;
        }

        /// <summary>How far a ray gets before it meets something that never moves. d has length 1.</summary>
        public static float WallHit(Vector3 p, Vector3 d)
        {
            float t = 60f;
            if (d.y < -1e-5f) { float f = p.y / -d.y; if (f > 0f && Mathf.Abs(p.x + d.x * f) < Edge) t = Mathf.Min(t, f); }
            if (d.y > 1e-5f) t = Mathf.Min(t, Mathf.Max(0f, (Ceiling - p.y) / d.y));
            if (Mathf.Abs(d.x) > 1e-5f) t = Mathf.Min(t, ((d.x > 0f ? Tunnel : -Tunnel) - p.x) / d.x);
            if (Mathf.Abs(d.z) > 1e-5f) t = Mathf.Min(t, Mathf.Max(0f, ((d.z > 0f ? EndWall : -EndWall) - p.z) / d.z));
            foreach (var b in Blocks) t = Mathf.Min(t, BoxHit(new Vector3(b.At.x - b.Half.x, 0f, b.At.y - b.Half.y), new Vector3(b.At.x + b.Half.x, b.High, b.At.y + b.Half.y), p, d));
            return t;
        }
        /// <summary>The walls beyond the tracks, and at both ends of the platform.</summary>
        public const float Tunnel = 10.2f, EndWall = 22.3f;

        /// <summary>How far along a ray an upright person is, or a big number.</summary>
        public static float PersonHit(Vector2 at, float radius, float tall, Vector3 p, Vector3 d)
        {
            Vector2 f = new Vector2(d.x, d.z), o = new Vector2(p.x, p.z) - at;
            float a = f.sqrMagnitude;
            if (a < 1e-8f) return Far;
            float b = Vector2.Dot(o, f), c = o.sqrMagnitude - radius * radius, q = b * b - a * c;
            if (q <= 0f) return Far;
            float t = (-b - Mathf.Sqrt(q)) / a;
            if (t < 0f) return Far;
            float h = p.y + d.y * t;
            return h > 0f && h < tall ? t : Far;
        }

        // ---------------------------------------------------------------- finding the way

        const float Cell = 0.5f;
        const int Wide = 25, Long = 88;
        static readonly bool[] free = MakeFree();
        static readonly float[] cost = new float[Wide * Long];
        static readonly int[] came = new int[Wide * Long];
        static readonly List<(float, int)> heap = new List<(float, int)>();

        static Vector2 Middle(int i) => new Vector2((i % Wide - (Wide - 1) * 0.5f) * Cell, (i / Wide - (Long - 1) * 0.5f) * Cell);
        static bool[] MakeFree()
        {
            var f = new bool[Wide * Long];
            for (int i = 0; i < f.Length; i++) f[i] = Open(Middle(i), 0.3f);
            return f;
        }

        static int CellOf(Vector2 p)
        {
            int cx = Mathf.Clamp(Mathf.RoundToInt(p.x / Cell + (Wide - 1) * 0.5f), 0, Wide - 1), cy = Mathf.Clamp(Mathf.RoundToInt(p.y / Cell + (Long - 1) * 0.5f), 0, Long - 1);
            int best = cy * Wide + cx;
            if (free[best]) return best;
            float near = Far;
            for (int y = Mathf.Max(0, cy - 3); y <= Mathf.Min(Long - 1, cy + 3); y++)
                for (int x = Mathf.Max(0, cx - 3); x <= Mathf.Min(Wide - 1, cx + 3); x++)
                {
                    int i = y * Wide + x;
                    if (!free[i]) continue;
                    float d = (Middle(i) - p).sqrMagnitude;
                    if (d < near) { near = d; best = i; }
                }
            return best;
        }

        /// <summary>The corners to walk by from a to b, the last of them b itself. dear: how much extra a spot costs, or null.</summary>
        public static void Path(Vector2 a, Vector2 b, List<Vector2> into, System.Func<Vector2, float> dear = null)
        {
            into.Clear();
            b = Settle(b);
            if (dear == null && Walkable(a, b)) { into.Add(b); return; }
            int start = CellOf(a), goal = CellOf(b);
            for (int i = 0; i < cost.Length; i++) { cost[i] = Far; came[i] = -1; }
            heap.Clear();
            cost[start] = 0f;
            Push(0f, start);
            var end = Middle(goal);
            while (heap.Count > 0)
            {
                var (_, i) = Pop();
                if (i == goal) break;
                float here = cost[i];
                int x = i % Wide, y = i / Wide;
                for (int dy = -1; dy < 2; dy++)
                    for (int dx = -1; dx < 2; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (dx == 0 && dy == 0 || nx < 0 || ny < 0 || nx >= Wide || ny >= Long) continue;
                        int j = ny * Wide + nx;
                        if (!free[j] || dx != 0 && dy != 0 && (!free[y * Wide + nx] || !free[ny * Wide + x])) continue;
                        float c = here + (dx != 0 && dy != 0 ? 1.414f : 1f) * Cell;
                        if (dear != null) c += dear(Middle(j)) * Cell;
                        if (c >= cost[j] - 1e-5f) continue;
                        cost[j] = c; came[j] = i;
                        Push(c + (Middle(j) - end).magnitude, j);
                    }
            }
            if (came[goal] < 0 && goal != start) { into.Add(b); return; }
            into.Add(b);
            for (int i = goal; i != start && i >= 0; i = came[i]) into.Add(Middle(i));
            into.Reverse();
            // Straighten it: skip every corner that can be seen past.
            var from = a;
            for (int i = 0; i < into.Count - 1;)
            {
                if (dear == null && Walkable(from, into[i + 1], 0.3f)) { into.RemoveAt(i); continue; }
                from = into[i]; i++;
            }
        }

        static void Push(float f, int i)
        {
            heap.Add((f, i));
            int k = heap.Count - 1;
            while (k > 0) { int up = (k - 1) / 2; if (heap[up].Item1 <= heap[k].Item1) break; (heap[up], heap[k]) = (heap[k], heap[up]); k = up; }
        }

        static (float, int) Pop()
        {
            var top = heap[0];
            heap[0] = heap[heap.Count - 1]; heap.RemoveAt(heap.Count - 1);
            for (int k = 0; ;)
            {
                int a = 2 * k + 1, b = a + 1, s = k;
                if (a < heap.Count && heap[a].Item1 < heap[s].Item1) s = a;
                if (b < heap.Count && heap[b].Item1 < heap[s].Item1) s = b;
                if (s == k) return top;
                (heap[s], heap[k]) = (heap[k], heap[s]); k = s;
            }
        }
    }

    /// <summary>Somebody who rides along: where they stand or sit, and which way they look.</summary>
    public readonly struct Rider
    {
        public readonly Vector2 At;
        public readonly float Yaw;
        public readonly bool Sits;
        /// <summary>Tall enough to hold on to the loops over the aisle.</summary>
        public readonly bool Holds;
        public Rider(float x, float y, float yaw, bool sits, bool holds) { At = new Vector2(x, y); Yaw = yaw; Sits = sits; Holds = holds; }
    }

    /// <summary>
    /// Inside the train, packed: every seat is taken, and people stand back to back in the aisle. The two of them have what little
    /// room is left between the middle doors. x across, y along.
    /// </summary>
    public static class Carriage
    {
        public const float HalfWidth = 1.22f, HalfLength = 5.9f, Ceiling = 2.3f, DoorHalf = 0.7f;
        /// <summary>How far the two get along the carriage and, by the doors and between the seats, across it.</summary>
        public const float FightHalf = 0.85f, Bay = 0.36f, Aisle = 0.24f;
        public static readonly float[] Doors = { -4f, 0f, 4f };

        /// <summary>Everybody else. They have seen worse on this line, and look at anything but each other.</summary>
        public static readonly Rider[] Riders = MakeRiders();
        static Rider[] MakeRiders()
        {
            var all = new List<Rider>();
            float Own(int i, float k) => (i * k + 0.17f) % 1f - 0.5f; // -0.5 to 0.5, different for everybody
            // The seats, along both walls.
            for (int side = -1; side < 2; side += 2)
                for (int end = -1; end < 2; end += 2)
                    for (int k = 0; k < SeatsEach; k++) all.Add(new Rider(side * SeatAt, end * (SeatFrom + k * SeatWide), -90f * side + Own(all.Count, 0.618f) * 16f, true, false));
            // The aisle: two rows, each facing whoever sits there.
            for (int end = -1; end < 2; end += 2)
                for (int k = 0; k < Rows; k++)
                    for (int side = -1; side < 2; side += 2)
                    {
                        int i = all.Count;
                        float y = RowFrom + k * RowDeep + (side > 0 ? 0.2f : 0f);
                        all.Add(new Rider(side * 0.29f, end * (y + Own(i, 0.755f) * 0.08f), 90f * side + Own(i, 0.569f) * 50f, false, Mathf.Abs(y - 4f) > DoorHalf + 0.1f));
                    }
            // And in the corners by the middle doors, looking out at the dark.
            for (int side = -1; side < 2; side += 2)
                for (int end = -1; end < 2; end += 2) all.Add(new Rider(side * 0.93f, end * 0.43f, side * (90f - end * 28f), false, false));
            return all.ToArray();
        }
        const int SeatsEach = 5, Rows = 6;
        const float SeatAt = 0.97f, SeatFrom = 1.02f, SeatWide = 0.49f, RowFrom = 1.92f, RowDeep = 0.58f;

        /// <summary>How far from the middle one can stand at y.</summary>
        public static float Room(float y) => Mathf.Lerp(Bay, Aisle, (Mathf.Abs(y) - 0.5f) / 0.3f);

        public static Vector2 Settle(Vector2 p)
        {
            p.y = Mathf.Clamp(p.y, -FightHalf, FightHalf);
            float r = Room(p.y);
            p.x = Mathf.Clamp(p.x, -r, r);
            return p;
        }

        /// <summary>How the carriage rocks: across and along, about -1 to 1. Everybody on board goes with it.</summary>
        public static Vector2 Rock(float time) => new Vector2(
            Mathf.Sin(time * 1.13f) * 0.55f + Mathf.Sin(time * 2.71f + 1.3f) * 0.3f + Mathf.Sin(time * 6.1f + 0.4f) * 0.15f,
            Mathf.Sin(time * 0.67f + 2f) * 0.6f + Mathf.Sin(time * 1.9f) * 0.3f);
    }
}
