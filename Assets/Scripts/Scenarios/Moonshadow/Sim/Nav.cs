using System.Collections.Generic;
using UnityEngine;

namespace Moon.Sim
{
    /// <summary>
    /// Where one can stand in the village, and how to get from one such spot to the next: walking, over or up something,
    /// down, or across a gap. Worked out once from the village itself, a spot every metre on every floor and roof.
    /// </summary>
    public sealed class Nav
    {
        public enum How { Walk, Over, Down, Leap, Line }

        public struct Edge { public int To; public How How; public float Cost; }

        const float Cell = 1f;
        const int Wide = 56, Deep = 44;

        public readonly List<Vector3> Spots = new List<Vector3>();
        public readonly List<Edge[]> Edges = new List<Edge[]>();
        /// <summary>The spots that can be got to from the street.</summary>
        public readonly List<int> Reached = new List<int>();
        /// <summary>Under a roof.</summary>
        public readonly List<bool> Inside = new List<bool>();
        readonly List<int>[] columns = new List<int>[Wide * Deep];

        static readonly Nav[] all = new Nav[Village.Count];
        public static Nav Of(Village place) => all[place.Index] ?? (all[place.Index] = new Nav(place));

        readonly Village place;

        Nav(Village place)
        {
            this.place = place;
            var world = new World(place);
            for (int z = 0; z < Deep; z++)
                for (int x = 0; x < Wide; x++)
                {
                    var c = columns[z * Wide + x] = new List<int>();
                    float px = -Village.X + (x + 0.5f) * Cell, pz = -Village.Z + (z + 0.5f) * Cell, from = 24f;
                    for (int k = 0; k < 12; k++)
                    {
                        float y = world.Top(px, pz, from, out var up, out _);
                        if (y < -50f) break;
                        var at = new Vector3(px, y, pz);
                        if (up.y > 0.6f && world.Free(at, Rules.Tall))
                        {
                            c.Add(Spots.Count);
                            Spots.Add(at);
                            Inside.Add(world.RoomAt(at + Vector3.up) >= 0);
                        }
                        from = y - 0.4f;
                    }
                }
            // Lines are ways across too: a spot every couple of metres.
            var lines = new List<(int, int, float)>();
            foreach (var l in place.Lines)
            {
                if (l.Perch || l.Kind == LineKind.Rail || l.Long < 4f) continue;
                int n = Mathf.Max(2, Mathf.RoundToInt(l.Long / 1.5f)), last = -1;
                for (int i = 0; i <= n; i++)
                {
                    Spots.Add(l.At((float)i / n));
                    Inside.Add(false);
                    if (last >= 0) lines.Add((last, Spots.Count - 1, l.Long / n));
                    last = Spots.Count - 1;
                }
                foreach (int end in new[] { last - n, last })
                {
                    int by = -1;
                    float near = 1.7f;
                    for (int s = 0; s < last - n; s++) { float d = (Spots[s] - Spots[end]).magnitude; if (d < near) { near = d; by = s; } }
                    if (by >= 0) lines.Add((by, end, near));
                }
            }
            var found = new List<Edge>();
            for (int i = 0; i < Spots.Count; i++)
            {
                found.Clear();
                foreach (var (a, b, d) in lines)
                {
                    if (a == i) found.Add(new Edge { To = b, How = How.Line, Cost = d * 1.3f + 0.5f });
                    if (b == i) found.Add(new Edge { To = a, How = How.Line, Cost = d * 1.3f + 0.5f });
                }
                Around(world, i, found);
                Edges.Add(found.ToArray());
            }
            from_ = new int[Spots.Count];
            cost = new float[Spots.Count];
            mark = new int[Spots.Count];

            // What can't be got to is no use to anybody.
            var seen = new bool[Spots.Count];
            Reached.Add(Nearest(place.Spawn(0)));
            seen[Reached[0]] = true;
            for (int k = 0; k < Reached.Count; k++)
                foreach (var e in Edges[Reached[k]]) if (!seen[e.To]) { seen[e.To] = true; Reached.Add(e.To); }
            foreach (var c in columns) c.RemoveAll(i => !seen[i]);
        }

        void Around(World world, int i, List<Edge> found)
        {
            Vector3 a = Spots[i];
            int cx = Mathf.FloorToInt((a.x + Village.X) / Cell), cz = Mathf.FloorToInt((a.z + Village.Z) / Cell);
            for (int dz = -4; dz <= 4; dz++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    int x = cx + dx, z = cz + dz;
                    if (dx == 0 && dz == 0 || x < 0 || z < 0 || x >= Wide || z >= Deep) continue;
                    bool next = Mathf.Abs(dx) <= 1 && Mathf.Abs(dz) <= 1;
                    // Further than a step it's only straight on, and only over a gap.
                    if (!next && dx != 0 && dz != 0) continue;
                    foreach (int j in columns[z * Wide + x])
                    {
                        Vector3 b = Spots[j];
                        float up = b.y - a.y, far = new Vector2(b.x - a.x, b.z - a.z).magnitude;
                        if (next)
                        {
                            if (Mathf.Abs(up) <= 0.95f && Smooth(world, a, b)) { found.Add(new Edge { To = j, How = How.Walk, Cost = far * (a.y < place.Water ? 1.8f : 1f) }); continue; }
                            if (dx != 0 && dz != 0) continue;
                            if (up > 0.4f && up < 2.9f && (!Inside[i] || world.Clear(a + Vector3.up * 0.9f, new Vector3(a.x, b.y + 0.9f, a.z), Through.Nothing)) && Open(world, new Vector3(a.x, b.y, a.z), b) && world.Free(new Vector3(a.x, b.y - 0.6f, a.z), 1.6f)) found.Add(new Edge { To = j, How = How.Over, Cost = far + 1f + up * 1.2f });
                            else if (up < -0.3f && up > -7.5f && Open(world, a, new Vector3(b.x, a.y, b.z)) && Open(world, new Vector3(b.x, a.y, b.z), b)) found.Add(new Edge { To = j, How = How.Down, Cost = far + 0.4f - up * 0.25f });
                        }
                        else if (up < 0.9f && up > -3.5f && far <= 4.1f && a.y > 1f && Gap(world, a, b)) found.Add(new Edge { To = j, How = How.Leap, Cost = far * 1.2f + 1.5f });
                    }
                }
        }

        static bool Open(World w, Vector3 a, Vector3 b) => w.Clear(a + Vector3.up * 0.9f, b + Vector3.up * 0.9f, Through.Nothing) || w.Clear(a + Vector3.up * 0.9f, b + Vector3.up * 0.9f, Through.Paper) && Doorway(w, a, b);

        /// <summary>What is in the way slides.</summary>
        static bool Doorway(World w, Vector3 a, Vector3 b) => w.Ray(a + Vector3.up * 0.9f, b + Vector3.up * 0.9f, Through.Nothing, out var h) && h.Panel >= 0 && w.Place.Panels[h.Panel].Slides != 0;

        static bool Smooth(World w, Vector3 a, Vector3 b)
        {
            float y = a.y;
            for (int i = 1; i <= 5; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / 5f);
                float t = w.Top(p.x, p.z, y + Rules.Step);
                if (Mathf.Abs(t - y) > Rules.Step || !w.Free(new Vector3(p.x, t, p.z), Rules.Tall, 0.2f)) return false;
                y = t;
            }
            if (Mathf.Abs(y - b.y) > 0.1f) return false;
            Vector3 u = Vector3.up * 0.9f;
            return !w.Ray(a + u, b + u, Through.Nothing, out var h) || h.Panel >= 0 && w.Place.Panels[h.Panel].Slides != 0;
        }

        static bool Gap(World w, Vector3 a, Vector3 b)
        {
            Vector3 m = (a + b) * 0.5f;
            float mid = w.Top(m.x, m.z, Mathf.Max(a.y, b.y) + 0.5f);
            if (mid > Mathf.Min(a.y, b.y) - 1f) return false;
            Vector3 u = Vector3.up;
            return w.Clear(a + u, m + u * 2.2f, Through.Nothing) && w.Clear(m + u * 2.2f, b + u, Through.Nothing);
        }

        public int Nearest(Vector3 p)
        {
            int best = 0, cx = Mathf.Clamp(Mathf.FloorToInt((p.x + Village.X) / Cell), 0, Wide - 1), cz = Mathf.Clamp(Mathf.FloorToInt((p.z + Village.Z) / Cell), 0, Deep - 1);
            float near = float.MaxValue;
            for (int r = 1; r < 6 && near == float.MaxValue; r += 2)
                for (int z = Mathf.Max(0, cz - r); z <= Mathf.Min(Deep - 1, cz + r); z++)
                    for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(Wide - 1, cx + r); x++)
                        foreach (int i in columns[z * Wide + x])
                        {
                            Vector3 off = Spots[i] - p;
                            float d = off.x * off.x + off.z * off.z + off.y * off.y * 6f;
                            if (d < near) { near = d; best = i; }
                        }
            return best;
        }

        // ------------------------------------------------------------------ finding a way

        readonly int[] from_, mark;
        readonly float[] cost;
        int stamp;
        readonly List<(float, int)> heap = new List<(float, int)>();

        /// <summary>From one spot to another. extra: what it costs on top to be at a spot (to keep out of the light, or out of sight).</summary>
        public bool Find(int a, int b, List<int> path, System.Func<int, float> extra = null)
        {
            path.Clear();
            stamp++;
            heap.Clear();
            cost[a] = 0f;
            mark[a] = stamp;
            from_[a] = -1;
            Push(0f, a);
            int looked = 0;
            while (heap.Count > 0 && looked++ < 9000)
            {
                var (f, i) = Pop();
                if (i == b)
                {
                    for (int k = b; k >= 0; k = from_[k]) path.Add(k);
                    path.Reverse();
                    return true;
                }
                if (f > cost[i] + Far(i, b) + 0.01f) continue;
                foreach (var e in Edges[i])
                {
                    float c = cost[i] + e.Cost + (extra?.Invoke(e.To) ?? 0f);
                    if (mark[e.To] == stamp && c >= cost[e.To]) continue;
                    mark[e.To] = stamp;
                    cost[e.To] = c;
                    from_[e.To] = i;
                    Push(c + Far(e.To, b), e.To);
                }
            }
            return false;
        }

        public How Between(int a, int b)
        {
            foreach (var e in Edges[a]) if (e.To == b) return e.How;
            return How.Walk;
        }

        float Far(int a, int b) => (Spots[a] - Spots[b]).magnitude * 0.98f;

        void Push(float f, int i)
        {
            heap.Add((f, i));
            for (int k = heap.Count - 1; k > 0;)
            {
                int up = (k - 1) / 2;
                if (heap[up].Item1 <= heap[k].Item1) break;
                (heap[up], heap[k]) = (heap[k], heap[up]);
                k = up;
            }
        }

        (float, int) Pop()
        {
            var top = heap[0];
            heap[0] = heap[heap.Count - 1];
            heap.RemoveAt(heap.Count - 1);
            for (int k = 0; ;)
            {
                int l = k * 2 + 1, r = l + 1, m = k;
                if (l < heap.Count && heap[l].Item1 < heap[m].Item1) m = l;
                if (r < heap.Count && heap[r].Item1 < heap[m].Item1) m = r;
                if (m == k) break;
                (heap[m], heap[k]) = (heap[k], heap[m]);
                k = m;
            }
            return top;
        }
    }
}
