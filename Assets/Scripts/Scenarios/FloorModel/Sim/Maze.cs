using System.Collections.Generic;
using UnityEngine;

namespace Showroom.Sim
{
    /// <summary>The way through the store, for the bots: the floor in squares, and how far each of them is from somewhere.</summary>
    public sealed class Maze
    {
        const float Size = 0.25f;
        const int Across = (int)(Rules.HalfWide * 2f / Size), Deep = (int)(Rules.HalfDeep * 2f / Size);
        const int Never = 1 << 28;
        static readonly int[] dx = { 1, -1, 0, 0, 1, 1, -1, -1 }, dy = { 0, 0, 1, -1, 1, -1, 1, -1 };

        readonly Store store;
        readonly float wide;
        readonly bool[] free = new bool[Across * Deep];
        readonly int[] far = new int[Across * Deep];
        readonly List<int>[] rings = new List<int>[8];
        Vector2 goal = new Vector2(999f, 0f);

        /// <param name="wide">Whoever walks here, from the middle.</param>
        public Maze(Store store, float wide)
        {
            this.store = store; this.wide = wide;
            for (int i = 0; i < 8; i++) rings[i] = new List<int>();
            for (int i = 0; i < free.Length; i++) free[i] = store.Free(Mid(i), wide + 0.02f);
        }

        static Vector2 Mid(int i) => new Vector2((i % Across + 0.5f) * Size - Rules.HalfWide, (i / Across + 0.5f) * Size - Rules.HalfDeep);
        static int Of(Vector2 p) => Mathf.Clamp((int)((p.x + Rules.HalfWide) / Size), 0, Across - 1) + Across * Mathf.Clamp((int)((p.y + Rules.HalfDeep) / Size), 0, Deep - 1);

        /// <summary>The nearest square that somebody can stand in.</summary>
        int Near(Vector2 p)
        {
            int i = Of(p);
            if (free[i]) return i;
            int best = i;
            float least = 1e9f;
            int x = i % Across, y = i / Across;
            for (int v = Mathf.Max(0, y - 5); v <= Mathf.Min(Deep - 1, y + 5); v++)
                for (int u = Mathf.Max(0, x - 5); u <= Mathf.Min(Across - 1, x + 5); u++)
                {
                    int k = u + Across * v;
                    float d = (Mid(k) - p).sqrMagnitude;
                    if (free[k] && d < least) { least = d; best = k; }
                }
            return best;
        }

        /// <summary>Works out the way to there from everywhere.</summary>
        public void Lead(Vector2 to)
        {
            if ((to - goal).sqrMagnitude < 0.04f) return;
            goal = to;
            for (int i = 0; i < far.Length; i++) far[i] = Never;
            foreach (var r in rings) r.Clear();
            int start = Near(to), waiting = 1;
            far[start] = 0;
            rings[0].Add(start);
            for (int d = 0; waiting > 0; d++)
            {
                var ring = rings[d & 7];
                for (int n = 0; n < ring.Count; n++)
                {
                    int i = ring[n];
                    waiting--;
                    if (far[i] != d) continue;
                    int x = i % Across, y = i / Across;
                    for (int k = 0; k < 8; k++)
                    {
                        int u = x + dx[k], v = y + dy[k];
                        if (u < 0 || v < 0 || u >= Across || v >= Deep) continue;
                        int j = u + Across * v, cost = d + (k < 4 ? 5 : 7);
                        if (!free[j] || far[j] <= cost || k > 3 && (!free[x + Across * v] || !free[u + Across * y])) continue;
                        far[j] = cost;
                        rings[cost & 7].Add(j);
                        waiting++;
                    }
                }
                ring.Clear();
            }
        }

        /// <summary>How far it is from here to where Lead said, in metres, on foot.</summary>
        public float Far(Vector2 from) => far[Near(from)] * (Size / 5f);
        public bool Reaches(Vector2 from) => far[Near(from)] < Never;

        /// <summary>Which way to go from here: towards the furthest spot on the way that can be seen.</summary>
        public Vector2 Way(Vector2 from)
        {
            int i = Near(from);
            var to = Mid(i);
            for (int n = 0; n < 14 && far[i] > 0; n++)
            {
                int best = i, x = i % Across, y = i / Across;
                for (int k = 0; k < 8; k++)
                {
                    int u = x + dx[k], v = y + dy[k];
                    if (u < 0 || v < 0 || u >= Across || v >= Deep) continue;
                    int j = u + Across * v;
                    if (far[j] < far[best] && (k < 4 || free[x + Across * v] && free[u + Across * y])) best = j;
                }
                if (best == i) break;
                i = best;
                if (n > 0 && !Straight(from, Mid(i))) break;
                to = Mid(i);
            }
            if (far[i] == 0 && Straight(from, goal)) to = goal;
            var way = to - from;
            return way.sqrMagnitude > 1e-6f ? way.normalized : Vector2.zero;
        }

        bool Straight(Vector2 a, Vector2 b)
        {
            int n = Mathf.CeilToInt((b - a).magnitude / 0.12f);
            for (int i = 1; i <= n; i++) if (!free[Of(Vector2.Lerp(a, b, i / (float)n))]) return false;
            return true;
        }

        public bool Free(Vector2 p) => free[Of(p)];
    }
}
