using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tiny.Sim
{
    /// <summary>How to get about the town on tiny feet: over the ground, through doors and mouse holes, and along the cracks.</summary>
    public sealed class Paths
    {
        const float Step = 0.6f;

        public static readonly List<Vector2> Spots = new List<Vector2>();
        static readonly List<List<(int to, float far)>> links = new List<List<(int, float)>>();
        /// <summary>In a crack; under something that hides whoever is there, as long as it stands.</summary>
        static readonly List<bool> sunk = new List<bool>();
        static readonly List<int> under = new List<int>(), house = new List<int>();

        static Paths()
        {
            int across = Mathf.FloorToInt(2f * Town.East / Step), up = Mathf.FloorToInt(2f * Town.North / Step);
            var grid = new int[across + 1, up + 1];
            for (int x = 0; x <= across; x++)
                for (int y = 0; y <= up; y++)
                {
                    var p = new Vector2(x * Step - Town.East, y * Step - Town.North);
                    grid[x, y] = Town.Free(p, Rules.Radius + 0.03f) && Town.ToCrack(p, out _, out _) > Rules.CrackHalf + 0.12f ? Add(p, false) : -1;
                    if (grid[x, y] < 0) continue;
                    for (int k = 0; k < 4; k++) // the neighbours made before
                    {
                        int nx = x + (k < 3 ? -1 : 0), ny = y + (k < 3 ? k - 1 : -1);
                        if (nx < 0 || ny < 0 || ny > up || grid[nx, ny] < 0 || !Clear(p, Spots[grid[nx, ny]])) continue;
                        Join(grid[x, y], grid[nx, ny]);
                    }
                }
            int ground = Spots.Count;
            foreach (var h in Town.Houses)
                foreach (var g in h.Gaps)
                {
                    if (h.Fixed) continue;
                    var way = g.Across ? Vector2.right : Vector2.up;
                    int mid = Add(g.At, false), before = -1;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        before = Add(g.At + way * s * 0.6f, false);
                        Join(mid, before);
                        Near(before, ground, 1.1f);
                    }
                }
            foreach (var line in Town.Cracks)
            {
                int last = -1;
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    int n = Mathf.Max(1, Mathf.RoundToInt((line[i + 1] - line[i]).magnitude / 0.8f));
                    for (int k = i == 0 ? 0 : 1; k <= n; k++)
                    {
                        int now = Add(Vector2.Lerp(line[i], line[i + 1], (float)k / n), true);
                        if (last >= 0) Join(last, now);
                        last = now;
                        for (int g = 0; g < ground; g++)
                        {
                            Vector2 d = Spots[g] - Spots[now];
                            float far = d.magnitude;
                            if (far > 1.25f || far < 0.7f) continue;
                            var edge = Spots[now] + d / far * (Rules.CrackHalf + Rules.Radius + 0.1f);
                            if (Town.Free(edge, Rules.Radius) && Town.ToCrack(edge, out _, out _) > Rules.CrackHalf && Clear(edge, Spots[g])) Join(now, g, 1.1f);
                        }
                    }
                }
            }
        }

        static int Add(Vector2 p, bool crack)
        {
            Spots.Add(p); links.Add(new List<(int, float)>()); sunk.Add(crack);
            under.Add(crack ? -1 : Town.Under(p, null)); house.Add(crack ? -1 : Town.HouseAt(p));
            return Spots.Count - 1;
        }

        static void Join(int a, int b, float more = 0f)
        {
            float far = (Spots[a] - Spots[b]).magnitude + more;
            links[a].Add((b, far)); links[b].Add((a, far));
        }

        static void Near(int spot, int among, float reach)
        {
            for (int g = 0; g < among; g++) if ((Spots[g] - Spots[spot]).magnitude < reach && Clear(Spots[g], Spots[spot])) Join(spot, g);
        }

        /// <summary>Can someone walk straight from a to b?</summary>
        public static bool Clear(Vector2 a, Vector2 b)
        {
            int n = Mathf.CeilToInt((b - a).magnitude / 0.16f);
            for (int i = 0; i <= n; i++) if (!Town.Free(Vector2.Lerp(a, b, (float)i / Mathf.Max(1, n)), Rules.Radius - 0.02f)) return false;
            return true;
        }

        public const float Far = 1e6f;
        readonly float[] far = new float[Spots.Count];
        readonly int[] back = new int[Spots.Count];
        readonly List<int> way = new List<int>();
        int at;

        // A heap of (how far, spot).
        readonly List<(float far, int spot)> heap = new List<(float, int)>();

        void Push(float f, int s)
        {
            heap.Add((f, s));
            for (int i = heap.Count - 1; i > 0;)
            {
                int up = (i - 1) / 2;
                if (heap[up].far <= heap[i].far) break;
                var t = heap[up]; heap[up] = heap[i]; heap[i] = t;
                i = up;
            }
        }

        (float far, int spot) Pop()
        {
            var top = heap[0];
            heap[0] = heap[heap.Count - 1];
            heap.RemoveAt(heap.Count - 1);
            for (int i = 0; ;)
            {
                int a = i * 2 + 1, b = a + 1, least = i;
                if (a < heap.Count && heap[a].far < heap[least].far) least = a;
                if (b < heap.Count && heap[b].far < heap[least].far) least = b;
                if (least == i) return top;
                var t = heap[least]; heap[least] = heap[i]; heap[i] = t;
                i = least;
            }
        }

        public static int Nearest(Vector2 p, bool crack = false)
        {
            int best = 0;
            float least = float.MaxValue;
            for (int i = 0; i < Spots.Count; i++)
            {
                if (sunk[i] != crack) continue;
                float d = (Spots[i] - p).sqrMagnitude;
                if (d < least) { least = d; best = i; }
            }
            return best;
        }

        /// <summary>Is someone at that spot out of sight?</summary>
        public static bool Covered(int spot, TownSim sim) => sunk[spot] || house[spot] >= 0 && house[spot] != sim.Giant.Open || under[spot] >= 0 && !sim.Broken[under[spot]];

        /// <summary>How far everything is from there. shy: how much longer a way in the open seems than one under cover.</summary>
        public void Measure(Vector2 from, bool crack, float shy, TownSim sim)
        {
            for (int i = 0; i < far.Length; i++) { far[i] = Far; back[i] = -1; }
            heap.Clear();
            int start = Nearest(from, crack);
            far[start] = 0f;
            Push(0f, start);
            while (heap.Count > 0)
            {
                var (f, s) = Pop();
                if (f > far[s]) continue;
                foreach (var (to, d) in links[s])
                {
                    float cost = f + d * (sunk[to] ? 1.4f : sim != null && Covered(to, sim) ? 1f : 1f + shy);
                    if (cost >= far[to]) continue;
                    far[to] = cost; back[to] = s;
                    Push(cost, to);
                }
            }
        }

        public float To(Vector2 p) { int n = Nearest(p); return far[n] + ((Spots[n] - p).magnitude > 1.2f ? Far : 0f); }

        /// <summary>The nearest spot out of sight, or -1.</summary>
        public int Cover(TownSim sim, Func<int, float> also = null)
        {
            int best = -1;
            float least = Far;
            for (int i = 0; i < far.Length; i++)
            {
                if (far[i] >= least || !Covered(i, sim)) continue;
                float f = far[i] + (also?.Invoke(i) ?? 0f);
                if (f < least) { least = f; best = i; }
            }
            return best;
        }

        public void Take(int to)
        {
            way.Clear();
            for (int s = to; s >= 0; s = back[s]) way.Add(s);
            way.Reverse();
            at = 0;
        }

        /// <summary>How plainly the giant would see someone on the first stretch of the way there that isn't under cover.</summary>
        public float Barest(int to, TownSim sim)
        {
            way.Clear();
            for (int s = to; s >= 0; s = back[s]) way.Add(s);
            float most = 0f;
            for (int i = way.Count - 1, left = 9; i >= 0 && left > 0; i--)
            {
                if (Covered(way[i], sim)) continue;
                left--;
                most = Mathf.Max(most, sim.Watched(Spots[way[i]], 0.5f));
            }
            return most;
        }

        public bool Done => at >= way.Count;
        public void Drop() { way.Clear(); at = 0; }

        /// <summary>Where to walk now to get there.</summary>
        public Vector2 Next(Vector2 me, bool crack)
        {
            // Cut corners where the ground is open.
            if (!crack)
                for (int k = Mathf.Min(way.Count - 1, at + 5); k > at; k--)
                {
                    bool plain = true;
                    for (int j = at; j <= k && plain; j++) plain = !sunk[way[j]];
                    if (plain && Clear(me, Spots[way[k]])) { at = k; break; }
                }
            while (at < way.Count && (Spots[way[at]] - me).magnitude < 0.3f && sunk[way[at]] == crack) at++;
            return at < way.Count ? Spots[way[at]] : me;
        }
    }
}
