using System.Collections.Generic;
using UnityEngine;

namespace Doodle.Sim
{
    /// <summary>The way to the folded corner, on squares of 20. It tells how far a runner has come, and it's what the bots go by.</summary>
    public static class Route
    {
        public const int Cell = 20, Cols = 50, Rows = 32;

        public sealed class Map
        {
            /// <summary>What it costs from each square: 10 a square, 14 across a corner. MaxValue: there's no way.</summary>
            public readonly int[] Cost = new int[Cols * Rows];

            /// <summary>Right next to a wall your own square may be closed: then it's the best one beside it.</summary>
            public int At(Vector2 p)
            {
                int i = Square(p), c = Cost[i], u = i % Cols, v = i / Cols;
                if (c < int.MaxValue) return c;
                if (u > 0) c = Mathf.Min(c, Cost[i - 1]);
                if (u < Cols - 1) c = Mathf.Min(c, Cost[i + 1]);
                if (v > 0) c = Mathf.Min(c, Cost[i - Cols]);
                if (v < Rows - 1) c = Mathf.Min(c, Cost[i + Cols]);
                return c;
            }
        }

        static readonly Dictionary<Sheet, bool[]> closed = new Dictionary<Sheet, bool[]>();

        public static int Square(Vector2 p) => Mathf.Clamp((int)(p.y / Cell), 0, Rows - 1) * Cols + Mathf.Clamp((int)(p.x / Cell), 0, Cols - 1);
        public static Vector2 Middle(int i) => new Vector2((i % Cols + 0.5f) * Cell, (i / Cols + 0.5f) * Cell);

        /// <summary>Where the runner doesn't fit for what's printed.</summary>
        static bool[] Closed(Sheet s)
        {
            lock (closed)
            {
                if (closed.TryGetValue(s, out var c)) return c;
                c = new bool[Cols * Rows];
                for (int i = 0; i < c.Length; i++)
                    foreach (var w in s.Walls)
                        for (int k = 1; k < w.Length; k++)
                            if (Vector2.Distance(Middle(i), Shape.Near(Middle(i), w[k - 1], w[k])) < 14f) c[i] = true;
                return closed[s] = c;
            }
        }

        /// <summary>strokes: what's drawn makes a way dearer, but never closes it: there's an eraser, with that much left.</summary>
        public static Map Find(Sheet s, List<Stroke> strokes, float rubber)
        {
            var shut = Closed(s);
            var extra = new int[Cols * Rows];
            if (strokes != null)
                foreach (var k in strokes)
                {
                    if (k.Age < 0.25f) continue; // nobody is that quick
                    int dear = k.Kind == Kind.Hole ? 40 : 2;
                    if (k.Kind == Kind.Wall)
                    {
                        // As many seconds as it takes to rub through, with waiting for the eraser if there's too little of it, or until it has smudged away
                        float rub = Rules.Through(k.Firm), late = rub + Mathf.Max(0f, rub * Rules.RubWear - rubber) / Rules.RubBack;
                        dear = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(late, k.Left) * Rules.Speed / (2f * Cell)), 1, 40);
                    }
                    foreach (var p in k.Points)
                    {
                        int middle = Square(p), cu = middle % Cols, cv = middle / Cols;
                        for (int v = Mathf.Max(0, cv - 1); v <= Mathf.Min(Rows - 1, cv + 1); v++)
                            for (int u = Mathf.Max(0, cu - 1); u <= Mathf.Min(Cols - 1, cu + 1); u++)
                                if (Vector2.Distance(p, Middle(v * Cols + u)) <= 17f) extra[v * Cols + u] = Mathf.Max(extra[v * Cols + u], dear);
                    }
                    if (k.Kind == Kind.Hole) for (int i = 0; i < extra.Length; i++) if (Shape.Inside(Middle(i), k.Points)) extra[i] = dear;
                }

            // The costs are whole, so what's next to look at waits in a row of buckets
            var map = new Map();
            for (int i = 0; i < map.Cost.Length; i++) map.Cost[i] = int.MaxValue;
            var row = new List<List<int>> { new List<int> { Square(s.Exit) } };
            map.Cost[row[0][0]] = 0;
            for (int c = 0; c < row.Count; c++)
            {
                if (row[c] == null) continue;
                foreach (int i in row[c])
                {
                    if (map.Cost[i] != c) continue;
                    int u = i % Cols, v = i / Cols;
                    for (int dv = -1; dv < 2; dv++)
                        for (int du = -1; du < 2; du++)
                        {
                            int a = u + du, b = v + dv, j = b * Cols + a;
                            if (du == 0 && dv == 0 || a < 0 || b < 0 || a >= Cols || b >= Rows || shut[j]) continue;
                            if (du != 0 && dv != 0 && (shut[v * Cols + a] || shut[b * Cols + u])) continue;
                            int n = c + (du != 0 && dv != 0 ? 14 : 10) * (1 + extra[j]);
                            if (n >= map.Cost[j]) continue;
                            map.Cost[j] = n;
                            while (row.Count <= n) row.Add(null);
                            (row[n] ??= new List<int>()).Add(j);
                        }
                }
            }
            return map;
        }

        /// <summary>The next squares on the way, from where somebody stands.</summary>
        public static List<Vector2> Steps(Map map, Vector2 from, int most)
        {
            var way = new List<Vector2> { from };
            int i = Square(from);
            for (int n = 0; n < most && map.Cost[i] != 0; n++)
            {
                int best = i, cost = map.Cost[i], u = i % Cols, v = i / Cols;
                for (int dv = -1; dv < 2; dv++)
                    for (int du = -1; du < 2; du++)
                    {
                        int a = u + du, b = v + dv, j = b * Cols + a;
                        if (a < 0 || b < 0 || a >= Cols || b >= Rows || map.Cost[j] >= cost) continue;
                        if (du != 0 && dv != 0 && (map.Cost[v * Cols + a] == int.MaxValue || map.Cost[b * Cols + u] == int.MaxValue)) continue;
                        cost = map.Cost[j]; best = j;
                    }
                if (best == i) break;
                i = best;
                way.Add(Middle(i));
            }
            return way;
        }
    }
}
