using System.Collections.Generic;
using UnityEngine;

namespace Standing.Sim
{
    /// <summary>Every spot on the street where one can stand, a metre apart, and how to get from one to the next. For the bot.</summary>
    public sealed class Paths
    {
        public struct Way
        {
            public int To;
            public float Cost;
            /// <summary>Only with a jump, or by climbing.</summary>
            public bool Jump;
        }

        public struct Step
        {
            public Vector3 At;
            public bool Jump;
        }

        const int Wide = 48, Long = 60;
        static Paths one;
        public static Paths One => one ?? (one = new Paths());

        public readonly List<Vector3> All = new List<Vector3>();
        readonly List<Way>[] ways;
        readonly List<int>[] at = new List<int>[Wide * Long];
        static readonly List<int> none = new List<int>();

        List<int> On(int i, int j) => i < 0 || j < 0 || i >= Wide || j >= Long ? none : at[i * Long + j];

        Paths()
        {
            var cell = new List<Vector2Int>();
            for (int i = 0; i < Wide; i++)
                for (int j = 0; j < Long; j++)
                {
                    float x = i - 23.5f, z = j - 29.5f;
                    var here = at[i * Long + j] = new List<int>();
                    var highs = new List<float> { 0f };
                    foreach (var s in Street.Near(x, z)) if (!s.Edge && x > s.Min.x && x < s.Max.x && z > s.Min.z && z < s.Max.z && s.Max.y < 6.6f && !highs.Contains(s.Max.y)) highs.Add(s.Max.y);
                    foreach (float y in highs) if (Street.Inside(x, y + 0.01f, z, 1.7f, 0.3f) < 0f) { here.Add(All.Count); All.Add(new Vector3(x, y, z)); cell.Add(new Vector2Int(i, j)); }
                }
            ways = new List<Way>[All.Count];
            for (int n = 0; n < ways.Length; n++)
            {
                var l = ways[n] = new List<Way>();
                Vector3 a = All[n];
                int i = cell[n].x, j = cell[n].y;
                for (int u = -1; u <= 1; u++)
                    for (int v = -1; v <= 1; v++)
                    {
                        if (u == 0 && v == 0) continue;
                        bool slant = u != 0 && v != 0;
                        foreach (int m in On(i + u, j + v))
                        {
                            Vector3 b = All[m];
                            float d = b.y - a.y;
                            void Add(float cost, bool jump) => l.Add(new Way { To = m, Cost = cost, Jump = jump });
                            if (Walk(a, b)) { Add(slant ? 1.414f : 1f, false); continue; }
                            if (slant) continue;
                            if (Mathf.Abs(d) <= Rules.Step) { if (Low(a, b) <= 1.35f) Add(2f, true); }
                            else if (d > 0f && d <= 4.2f) { if (Street.Inside(a.x, a.y + 0.05f, a.z, d + 1f, 0.3f) < 0f) Add(2.4f + d * 1.2f, true); }
                            else if (d < 0f && d > -6f) { if (Street.Inside(b.x, b.y + 0.05f, b.z, 1.2f - d, 0.3f) < 0f) Add(1.4f, false); else if (Low(a, b) <= 1.35f) Add(2.6f, true); }
                        }
                    }
                // Over a thin wall, two steps away: windows and low walls
                for (int k = 0; k < 4; k++)
                {
                    int u = k == 0 ? 1 : k == 1 ? -1 : 0, v = k == 2 ? 1 : k == 3 ? -1 : 0;
                    if (On(i + u, j + v).Exists(m => Mathf.Abs(All[m].y - a.y) < 0.1f)) continue;
                    foreach (int m in On(i + 2 * u, j + 2 * v)) if (Mathf.Abs(All[m].y - a.y) <= Rules.Step && Low(a, All[m]) <= 1.35f) l.Add(new Way { To = m, Cost = 2.8f, Jump = true });
                }
            }
            open = new float[All.Count]; from = new int[All.Count]; jumped = new bool[All.Count]; seen = new int[All.Count]; shut = new int[All.Count];
        }

        /// <summary>Straight on from one to the other, on foot.</summary>
        public static bool Walk(Vector3 a, Vector3 b)
        {
            float y = a.y;
            int n = Mathf.CeilToInt(new Vector2(b.x - a.x, b.z - a.z).magnitude / 0.12f);
            for (int k = 1; k <= n; k++)
            {
                float x = Mathf.Lerp(a.x, b.x, k / (float)n), z = Mathf.Lerp(a.z, b.z, k / (float)n), t = Street.Inside(x, y + 0.01f, z, 1.7f);
                if (t >= 0f) { if (t - y > Rules.Step || Street.Inside(x, t + 0.01f, z, 1.7f) >= 0f) return false; y = t; continue; }
                float q = Street.Inside(x, y - Rules.Step, z, 0.3f);
                if (q >= 0f && q <= y) y = q; else if (y <= Rules.Step) y = 0f; else return false;
            }
            return Mathf.Abs(y - b.y) < 0.1f;
        }

        /// <summary>How high what is between them stands. 99: too high, or no way through above it.</summary>
        static float Low(Vector3 a, Vector3 b)
        {
            float t = 0f;
            for (int k = 0; k <= 8; k++)
            {
                float x = Mathf.Lerp(a.x, b.x, k / 8f), z = Mathf.Lerp(a.z, b.z, k / 8f), y = a.y + 0.05f;
                for (int n = 0; n < 5; n++) { float q = Street.Inside(x, y, z, 1f, 0.3f, true); if (q < 0f) break; y = q; }
                if (Street.Inside(x, y, z, 1f, 0.3f) >= 0f) return 99f;
                t = Mathf.Max(t, y - a.y);
            }
            return t;
        }

        /// <summary>The spot they stand on, or -1.</summary>
        public int Nearest(Vector3 p)
        {
            int best = -1, i = Mathf.FloorToInt(p.x + 24f), j = Mathf.FloorToInt(p.z + 30f);
            float m = 1e9f;
            for (int r = 0; r < 4 && best < 0; r++)
                for (int u = -r; u <= r; u++)
                    for (int v = -r; v <= r; v++)
                        foreach (int n in On(i + u, j + v))
                        {
                            var d = All[n] - p;
                            d.y *= 2.5f;
                            if (d.sqrMagnitude < m && ways[n].Count > 0) { m = d.sqrMagnitude; best = n; }
                        }
            return best;
        }

        readonly float[] open;
        readonly int[] from, seen, shut;
        readonly bool[] jumped;
        readonly List<KeyValuePair<float, int>> heap = new List<KeyValuePair<float, int>>();
        int search;

        void Push(float cost, int n)
        {
            heap.Add(new KeyValuePair<float, int>(cost, n));
            for (int i = heap.Count - 1; i > 0;) { int k = (i - 1) / 2; if (heap[k].Key <= heap[i].Key) break; var s = heap[k]; heap[k] = heap[i]; heap[i] = s; i = k; }
        }

        int Pop()
        {
            int r = heap[0].Value, last = heap.Count - 1;
            heap[0] = heap[last]; heap.RemoveAt(last);
            for (int i = 0; ;)
            {
                int k = 2 * i + 1;
                if (k >= last) break;
                if (k + 1 < last && heap[k + 1].Key < heap[k].Key) k++;
                if (heap[i].Key <= heap[k].Key) break;
                var s = heap[k]; heap[k] = heap[i]; heap[i] = s; i = k;
            }
            return r;
        }

        /// <summary>The way from here to there, into the list. False: there is none.</summary>
        /// <param name="taste">What makes one go round one side and the next one round the other.</param>
        public bool Find(Vector3 p, Vector3 q, Vector2 taste, List<Step> into) { lock (heap) return Search(p, q, taste, into); } // the tests let several fights go on at once

        bool Search(Vector3 p, Vector3 q, Vector2 taste, List<Step> into)
        {
            into.Clear();
            int s = Nearest(p), e = Nearest(q);
            if (s < 0 || e < 0) return false;
            search++; heap.Clear();
            open[s] = 0f; seen[s] = search; Push(0f, s);
            while (heap.Count > 0)
            {
                int n = Pop();
                if (n == e) break;
                if (shut[n] == search) continue;
                shut[n] = search;
                foreach (var w in ways[n])
                {
                    var b = All[w.To];
                    float v = open[n] + w.Cost + 0.5f + 0.5f * Mathf.Sin(b.x * 0.3f + taste.x) * Mathf.Cos(b.z * 0.25f + taste.y);
                    if (seen[w.To] == search && v >= open[w.To]) continue;
                    seen[w.To] = search; open[w.To] = v; from[w.To] = n; jumped[w.To] = w.Jump;
                    Push(v + new Vector2(b.x - All[e].x, b.z - All[e].z).magnitude, w.To);
                }
            }
            if (seen[e] != search) return false;
            for (int n = e; n != s; n = from[n]) into.Add(new Step { At = All[n], Jump = jumped[n] });
            into.Reverse();
            return true;
        }
    }
}
