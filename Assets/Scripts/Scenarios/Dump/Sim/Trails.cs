using System.Collections.Generic;
using UnityEngine;

namespace Dump.Sim
{
    /// <summary>Finds the way over and round the packed rubbish, for the bot.</summary>
    public sealed class Trails
    {
        const float Cell = 0.75f;
        const int Columns = 56, Rows = 43;

        readonly Pit pit;
        readonly float[] high = new float[Columns * Rows], cost = new float[Columns * Rows];
        readonly bool[] shut = new bool[Columns * Rows];
        readonly int[] from = new int[Columns * Rows];
        readonly List<(float far, int at)> open = new List<(float, int)>();

        public Trails(Pit pit)
        {
            this.pit = pit;
            for (int i = 0; i < high.Length; i++)
            {
                var p = Spot(i);
                high[i] = pit.Ground(p);
                shut[i] = Pit.Inside(p.x, p.z, out _) < 0.5f;
                foreach (var b in Pit.Blocks) shut[i] |= p.x > b.Low.x - 0.35f && p.x < b.High.x + 0.35f && p.z > b.Low.z - 0.35f && p.z < b.High.z + 0.35f;
            }
        }

        static Vector3 Spot(int i) => new Vector3((i % Columns - (Columns - 1) * 0.5f) * Cell, 0f, (i / Columns - (Rows - 1) * 0.5f) * Cell);
        static int At(Vector3 p) => Mathf.Clamp(Mathf.RoundToInt(p.x / Cell + (Columns - 1) * 0.5f), 0, Columns - 1) + Columns * Mathf.Clamp(Mathf.RoundToInt(p.z / Cell + (Rows - 1) * 0.5f), 0, Rows - 1);

        /// <summary>Whether somebody can walk straight from a to b.</summary>
        public bool Clear(Vector3 a, Vector3 b)
        {
            float far = Geo.FlatGap(a, b), was = pit.Ground(a);
            int n = Mathf.CeilToInt(far / 0.25f);
            for (int i = 1; i <= n; i++)
            {
                var p = Vector3.Lerp(a, b, i / (float)n);
                float h = pit.Ground(p);
                if (h - was > 0.3f || was - h > 0.6f || shut[At(p)]) return false;
                was = h;
            }
            return true;
        }

        /// <summary>The way from a to b, without a itself. False if there isn't one.</summary>
        public bool Find(Vector3 a, Vector3 b, List<Vector3> way)
        {
            way.Clear();
            int start = At(a), end = At(b);
            for (int i = 0; i < cost.Length; i++) { cost[i] = 1e9f; from[i] = -1; }
            cost[start] = 0f;
            open.Clear();
            Push(0f, start);
            var goal = Spot(end);
            while (open.Count > 0)
            {
                int i = Pop();
                if (i == end) break;
                int x = i % Columns, z = i / Columns;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0 || x + dx < 0 || x + dx >= Columns || z + dz < 0 || z + dz >= Rows) continue;
                        int j = i + dx + dz * Columns;
                        if (shut[j] && j != end) continue;
                        float step = dx != 0 && dz != 0 ? 1.414f : 1f, up = high[j] - high[i];
                        if (up > 0.95f * Cell * step || up < -1.6f || step > 1.1f && (shut[i + dx] || shut[i + dz * Columns])) continue;
                        // The spot in between counts too: a barrel fits between two.
                        float mid = pit.Ground((Spot(i) + Spot(j)) * 0.5f);
                        if (mid - high[i] > 0.42f * step + 0.05f) continue;
                        float c = cost[i] + step * Cell * (1f + 1.3f * Mathf.Max(0f, up / Cell));
                        if (c >= cost[j] - 1e-4f) continue;
                        cost[j] = c; from[j] = i;
                        Push(c + Geo.FlatGap(Spot(j), goal), j);
                    }
            }
            if (start != end && from[end] < 0) return false;
            for (int i = end; i != start; i = from[i]) way.Add(Spot(i));
            way.Reverse();
            if (way.Count > 0) way[way.Count - 1] = b; else way.Add(b);
            return true;
        }

        void Push(float far, int at)
        {
            open.Add((far, at));
            for (int i = open.Count - 1; i > 0;)
            {
                int up = (i - 1) / 2;
                if (open[up].far <= open[i].far) break;
                (open[up], open[i]) = (open[i], open[up]);
                i = up;
            }
        }

        int Pop()
        {
            int best = open[0].at, last = open.Count - 1;
            open[0] = open[last];
            open.RemoveAt(last);
            for (int i = 0; ;)
            {
                int k = i * 2 + 1;
                if (k >= open.Count) break;
                if (k + 1 < open.Count && open[k + 1].far < open[k].far) k++;
                if (open[i].far <= open[k].far) break;
                (open[k], open[i]) = (open[i], open[k]);
                i = k;
            }
            return best;
        }
    }
}
