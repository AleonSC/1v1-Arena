using System.Collections.Generic;
using UnityEngine;

namespace Robbers.Sim
{
    /// <summary>
    /// Finding one's way about the house. Nothing in here belongs to a game: the way from one spot to another is always the same,
    /// as long as the vault is (open or not), so nobody has to remember where they were going, or send it over the line.
    /// </summary>
    public static class Paths
    {
        const float Cell = 0.25f, Wide = 0.31f;
        static readonly int w = Mathf.RoundToInt((House.East - House.West) / Cell) + 1, h = Mathf.RoundToInt((House.North - House.South) / Cell) + 1;
        const int Kept = 160;
        const ushort None = ushort.MaxValue;

        sealed class Map
        {
            public bool[] Free;
            public readonly Dictionary<int, ushort[]> Fields = new Dictionary<int, ushort[]>();
            public readonly Queue<int> Order = new Queue<int>();
        }
        static readonly bool[][] free = { Grid(false), Grid(true) };
        /// <summary>What has been worked out so far. Tests run side by side, so each thread keeps its own.</summary>
        [System.ThreadStatic] static Map[] maps;
        [System.ThreadStatic] static List<int>[] round;

        static bool[] Grid(bool open)
        {
            var all = new bool[w * h];
            for (int i = 0; i < all.Length; i++) all[i] = House.Free(At(i), Wide, open);
            return all;
        }
        static Map Of(bool open)
        {
            if (maps == null) maps = new[] { new Map { Free = free[0] }, new Map { Free = free[1] } };
            return maps[open ? 1 : 0];
        }

        static Vector2 At(int i) => new Vector2(House.West + i % w * Cell, House.South + i / w * Cell);

        /// <summary>The nearest spot of the grid that one can stand on.</summary>
        static int Near(Map m, Vector2 p)
        {
            int x = Mathf.Clamp(Mathf.RoundToInt((p.x - House.West) / Cell), 0, w - 1), y = Mathf.Clamp(Mathf.RoundToInt((p.y - House.South) / Cell), 0, h - 1);
            if (m.Free[y * w + x]) return y * w + x;
            for (int r = 1; r < 10; r++)
            {
                int best = -1;
                float least = float.MaxValue;
                for (int j = -r; j <= r; j++)
                    for (int i = -r; i <= r; i++)
                    {
                        if (Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)) != r) continue;
                        int a = x + i, b = y + j;
                        if (a < 0 || b < 0 || a >= w || b >= h || !m.Free[b * w + a]) continue;
                        float far = (At(b * w + a) - p).sqrMagnitude;
                        // Not on the other side of a wall
                        if (!House.Sees(p, At(b * w + a), false, m.Free == free[1])) far += 4f;
                        if (far < least) { least = far; best = b * w + a; }
                    }
                if (best >= 0) return best;
            }
            return y * w + x;
        }

        /// <summary>A spot one can stand on, near this one.</summary>
        public static Vector2 Stand(Vector2 p, bool open) => House.Free(p, Wide, open) ? p : At(Near(Of(open), p));

        static readonly int[] stepX = { 1, -1, 0, 0, 1, 1, -1, -1 }, stepY = { 0, 0, 1, -1, 1, -1, 1, -1 };

        /// <summary>How far every spot is from this one, in fifths of a step.</summary>
        static ushort[] Field(Map m, int to)
        {
            if (m.Fields.TryGetValue(to, out var f)) return f;
            if (m.Order.Count >= Kept) { f = m.Fields[m.Order.Peek()]; m.Fields.Remove(m.Order.Dequeue()); }
            else f = new ushort[w * h];
            for (int i = 0; i < f.Length; i++) f[i] = None;
            f[to] = 0;
            if (round == null) { round = new List<int>[8]; for (int i = 0; i < 8; i++) round[i] = new List<int>(); }
            foreach (var r in round) r.Clear();
            round[0].Add(to);
            int left = 1;
            for (int d = 0; left > 0; d++)
            {
                var now = round[d & 7];
                for (int n = 0; n < now.Count; n++)
                {
                    int i = now[n], x = i % w, y = i / w;
                    left--;
                    if (f[i] != d) continue;
                    for (int k = 0; k < 8; k++)
                    {
                        int a = x + stepX[k], b = y + stepY[k];
                        if (a < 0 || b < 0 || a >= w || b >= h) continue;
                        int j = b * w + a;
                        if (!m.Free[j] || k > 3 && (!m.Free[y * w + a] || !m.Free[b * w + x])) continue;
                        int far = d + (k > 3 ? 7 : 5);
                        if (far >= f[j]) continue;
                        f[j] = (ushort)far;
                        round[far & 7].Add(j);
                        left++;
                    }
                }
                now.Clear();
            }
            m.Fields[to] = f;
            m.Order.Enqueue(to);
            return f;
        }

        /// <summary>How far it is to walk. A lot, if there is no way.</summary>
        public static float Far(Vector2 a, Vector2 b, bool open)
        {
            var m = Of(open);
            ushort d = Field(m, Near(m, b))[Near(m, a)];
            return d == None ? 999f : Mathf.Max(d * Cell / 5f, (a - b).magnitude);
        }

        /// <summary>Can one walk straight from one to the other?</summary>
        static bool Straight(Map m, Vector2 a, Vector2 b)
        {
            float far = (b - a).magnitude;
            int n = Mathf.CeilToInt(far / 0.12f);
            for (int i = 1; i <= n; i++)
            {
                var p = Vector2.Lerp(a, b, (float)i / n);
                int x = Mathf.RoundToInt((p.x - House.West) / Cell), y = Mathf.RoundToInt((p.y - House.South) / Cell);
                if (x < 0 || y < 0 || x >= w || y >= h || !m.Free[y * w + x]) return false;
            }
            return true;
        }

        /// <summary>Which way to walk to get there: a spot that can be walked to in a straight line.</summary>
        public static Vector2 Next(Vector2 from, Vector2 to, bool open)
        {
            var m = Of(open);
            if ((to - from).sqrMagnitude < 0.05f || Straight(m, from, to)) return to;
            int goal = Near(m, to), at = Near(m, from);
            var f = Field(m, goal);
            if (f[at] == None) return from;
            Vector2 best = At(at);
            for (int n = 0; n < 40 && at != goal; n++)
            {
                int next = at, x = at % w, y = at / w;
                for (int k = 0; k < 8; k++)
                {
                    int a = x + stepX[k], b = y + stepY[k];
                    if (a < 0 || b < 0 || a >= w || b >= h) continue;
                    int j = b * w + a;
                    if (k > 3 && (!m.Free[y * w + a] || !m.Free[b * w + x])) continue;
                    if (f[j] < f[next]) next = j;
                }
                if (next == at) break;
                at = next;
                if (n > 0 && !Straight(m, from, At(at))) break;
                best = At(at);
            }
            return best;
        }
    }
}
