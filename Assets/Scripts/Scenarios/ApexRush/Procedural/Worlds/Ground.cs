using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Racing.Sim;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>Land that makes way for the road: cut away above it, filled up below it, and left alone further out.</summary>
    public sealed class Ground
    {
        struct Spot
        {
            public Vector3 pos, right;
            public float half, s, tilt;
            public bool low, high, roof; // holds the land up, keeps it down, or runs through the inside of it
            public int lane;
        }

        const float Reach = 210f, Bin = 70f;
        readonly Dictionary<(int, int), List<Spot>> bins = new Dictionary<(int, int), List<Spot>>();
        readonly List<Spot> few = new List<Spot>();
        /// <summary>The inside of the tunnel, where no land may be.</summary>
        readonly List<Frame> tube = new List<Frame>();
        readonly Vector3 tubeMin, tubeMax;
        readonly Track track;
        /// <summary>What the land would be without a road. Given: x, z, metres to the nearest road's edge, the height of the roads around.</summary>
        public Func<float, float, float, float, float> Natural;
        public float Bank = 0.62f, Cut = 1.1f, Under = 0.95f, Verge = 2.6f;

        /// <param name="bridge">Whether the road hangs free here, above the land.</param>
        public Ground(Track track, Func<int, float, bool> bridge)
        {
            this.track = track;
            void Add(int lane, float s, bool roof)
            {
                Frame f = track.At(lane, s);
                Vector3 flat = new Vector3(f.right.x, 0, f.right.z).normalized;
                bool free = bridge(lane, s);
                var spot = new Spot { pos = f.pos, right = flat, tilt = f.right.y / Mathf.Max(0.3f, new Vector2(f.right.x, f.right.z).magnitude), half = lane == 0 ? Track.HalfWidth : Fork.HalfWidth, s = track.Wrap(s), low = !free, high = true, roof = roof, lane = lane };
                var key = (Mathf.FloorToInt(f.pos.x / Bin), Mathf.FloorToInt(f.pos.z / Bin));
                if (!bins.TryGetValue(key, out var list)) bins[key] = list = new List<Spot>();
                list.Add(spot);
                if (lane == 0 && Mathf.Repeat(s, 40f) < 4f) few.Add(spot);
            }
            for (float s = 0; s < track.Length; s += 4f) Add(0, s, false);
            // As long as TrackMesh.cs builds it.
            for (float s = track.Forks[0].Nose + 45.5f; s < track.Forks[0].Rejoin - 45f; s += 1.5f) tube.Add(track.At(1, s));
            tubeMin = tubeMax = tube[0].pos;
            foreach (var f in tube) { tubeMin = Vector3.Min(tubeMin, f.pos); tubeMax = Vector3.Max(tubeMax, f.pos); }
            foreach (var fork in track.Forks)
                for (float s = fork.From + 20; s < fork.To - 20; s += 4f)
                    Add(fork.Lane, s, fork.Lane == 1 && s > fork.Nose + 50 && s < fork.Rejoin - 50);
        }

        bool Inside(Vector3 p)
        {
            foreach (var f in tube)
            {
                Vector3 d = p - f.pos;
                if (d.x * d.x + d.z * d.z > 60f || Mathf.Abs(Vector3.Dot(d, f.forward)) > 0.9f) continue;
                float up = Vector3.Dot(d, f.up);
                if (Mathf.Abs(Vector3.Dot(d, f.right)) < 6.2f && up > -0.6f && up < 6.7f) return true;
            }
            return false;
        }

        /// <summary>Whether this bit of land, or anything else, sticks into the tunnel.</summary>
        public bool Inside(Vector3 a, Vector3 b, Vector3 c)
        {
            if (a.x < tubeMin.x - 24f || a.x > tubeMax.x + 24f || a.z < tubeMin.z - 24f || a.z > tubeMax.z + 24f || a.y > tubeMax.y + 40f) return false;
            bool close = false;
            foreach (var f in tube) if (Mathf.Abs(f.pos.x - a.x) < 24f && Mathf.Abs(f.pos.z - a.z) < 24f) { close = true; break; }
            if (!close) return false;
            const int n = 6;
            for (int i = 0; i <= n; i++) for (int k = 0; k <= n - i; k++) if (Inside(a + (b - a) * ((float)i / n) + (c - a) * ((float)k / n))) return true;
            return false;
        }

        [ThreadStatic] static List<Spot> one, other; // so that a question about one place needs no list of its own

        List<Spot> Around(float x, float z, float reach, List<Spot> found)
        {
            found.Clear();
            int x0 = Mathf.FloorToInt((x - reach) / Bin), x1 = Mathf.FloorToInt((x + reach) / Bin), z0 = Mathf.FloorToInt((z - reach) / Bin), z1 = Mathf.FloorToInt((z + reach) / Bin);
            for (int i = x0; i <= x1; i++)
                for (int k = z0; k <= z1; k++)
                    if (bins.TryGetValue((i, k), out var list)) found.AddRange(list);
            return found;
        }

        /// <summary>Metres to the edge of the nearest road, up to 210.</summary>
        public float Near(float x, float z, bool free = true)
        {
            float near = Reach;
            foreach (var p in Around(x, z, Reach, one = one ?? new List<Spot>()))
            {
                if (!free && !p.low) continue;
                float dx = x - p.pos.x, dz = z - p.pos.z;
                near = Mathf.Min(near, Mathf.Sqrt(dx * dx + dz * dz) - p.half);
            }
            return near;
        }

        /// <summary>Metres to the main road, roughly, however far away.</summary>
        float Away(float x, float z)
        {
            float best = float.MaxValue;
            foreach (var p in few) best = Mathf.Min(best, (x - p.pos.x) * (x - p.pos.x) + (z - p.pos.z) * (z - p.pos.z));
            return Mathf.Sqrt(best);
        }

        public float Height(float x, float z) => Height(x, z, Around(x, z, Reach, other = other ?? new List<Spot>()), out _, out _);

        /// <param name="at">Where this is beside the nearest road, for its lamps: right of it, above it, along it, half its width (0 when far away).</param>
        float Height(float x, float z, List<Spot> spots, out float near, out Vector4 at)
        {
            float low = -9999, high = 9999, best = Reach, sum = 0, weights = 0;
            near = Reach;
            Spot closest = default;
            foreach (var p in few)
            {
                float dx = x - p.pos.x, dz = z - p.pos.z, w = 1f / (dx * dx + dz * dz + 900f);
                w *= w;
                sum += p.pos.y * w;
                weights += w;
            }
            foreach (var p in spots)
            {
                float dx = x - p.pos.x, dz = z - p.pos.z, d = Mathf.Sqrt(dx * dx + dz * dz) - p.half;
                if (d > Reach) continue;
                float across = dx * p.right.x + dz * p.right.z, y = p.pos.y + Mathf.Clamp(across, -p.half - 1, p.half + 1) * p.tilt - Under;
                if (p.roof)
                {
                    // Inside the hill: the land has to cover the tube.
                    if (d < 40) low = Mathf.Max(low, y + 9.5f - Mathf.Max(0, d - 2.5f) * 1.5f);
                }
                else
                {
                    float past = Mathf.Max(0, d - Verge);
                    if (p.low) low = Mathf.Max(low, y - past * Bank);
                    high = Mathf.Min(high, y + past * Cut + past * past * 0.02f);
                }
                if (d < near) near = d;
                if (d < best) { best = d; closest = p; }
            }
            float h = Mathf.Clamp(Natural(x, z, near, sum / weights), low, Mathf.Max(high, low));
            h = Mathf.Min(h, high);
            at = default;
            if (best < 45f)
            {
                float dx = x - closest.pos.x, dz = z - closest.pos.z;
                at = new Vector4(dx * closest.right.x + dz * closest.right.z, h - closest.pos.y, closest.s + dz * closest.right.x - dx * closest.right.z, closest.half);
            }
            return h;
        }

        const float Square = 96f;

        /// <summary>The whole of it: squares that are fine by the road and coarse further out, put together into bigger blocks.</summary>
        /// <param name="drop">Squares that are nowhere higher than this are left out.</param>
        public List<MeshData> Build(float margin, float fine = 4f, float coarse = 24f, float drop = -9999f)
        {
            Vector3 min = track.Frames[0].pos, max = min;
            foreach (var f in track.Frames) { min = Vector3.Min(min, f.pos); max = Vector3.Max(max, f.pos); }
            int x0 = Mathf.FloorToInt((min.x - margin) / Square), x1 = Mathf.CeilToInt((max.x + margin) / Square), z0 = Mathf.FloorToInt((min.z - margin) / Square), z1 = Mathf.CeilToInt((max.z + margin) / Square);
            int w = x1 - x0, d = z1 - z0;
            var all = new MeshData[w * d];
            var far = new bool[w * d];
            void One(int k)
            {
                float ox = (x0 + k % w) * Square, oz = (z0 + k / w) * Square, near = Near(ox + Square / 2, oz + Square / 2) - Square * 0.7f;
                bool tunnel = false;
                foreach (var f in tube) if (Mathf.Abs(f.pos.x - ox - Square / 2) < Square / 2 + 8 && Mathf.Abs(f.pos.z - oz - Square / 2) < Square / 2 + 8) { tunnel = true; break; }
                far[k] = near >= 130f;
                all[k] = Lay(ox, oz, tunnel ? fine / 2 : near < 34f ? fine : near < 130f ? fine * 2 : Away(ox + Square / 2, oz + Square / 2) < 420f ? coarse : coarse * 2, tunnel, drop);
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            for (int k = 0; k < all.Length; k++) One(k); // has no threads
#else
            Parallel.For(0, all.Length, One);
#endif

            var blocks = new Dictionary<(bool, int, int), MeshData>();
            for (int k = 0; k < all.Length; k++)
            {
                if (all[k] == null) continue;
                int size = far[k] ? 6 : 2;
                var key = (far[k], k % w / size, k / w / size);
                if (blocks.TryGetValue(key, out var block)) block.Add(all[k]);
                else blocks[key] = all[k];
            }
            return new List<MeshData>(blocks.Values);
        }

        MeshData Lay(float ox, float oz, float step, bool tunnel, float drop)
        {
            int n = Mathf.RoundToInt(Square / step), row = n + 3; // and a hem all round that hides the seams
            var spots = Around(ox + Square / 2, oz + Square / 2, Reach + Square, new List<Spot>());
            var heights = new float[row * row];
            var nears = new float[row * row];
            var places = new Vector4[row * row];
            bool any = false;
            for (int k = 0; k < heights.Length; k++)
            {
                heights[k] = Height(ox + (k % row - 1) * step, oz + (k / row - 1) * step, spots, out nears[k], out places[k]);
                any |= heights[k] > drop;
            }
            if (!any) return null;
            var mesh = new MeshData();
            for (int j = 0; j < row; j++)
                for (int i = 0; i < row; i++)
                {
                    int x = Mathf.Clamp(i, 1, n + 1), z = Mathf.Clamp(j, 1, n + 1), k = z * row + x;
                    var normal = new Vector3(heights[k - 1] - heights[k + 1], 2 * step, heights[k - row] - heights[k + row]).normalized;
                    mesh.Raw(new Vector3(ox + (x - 1) * step, heights[k] - (x != i || z != j ? step * 0.8f : 0), oz + (z - 1) * step), normal, new Color32(255, 255, 255, 255), places[k], new Vector4(nears[k], 0, 0, 0));
                }
            for (int j = 0; j < row - 1; j++)
                for (int i = 0; i < row - 1; i++)
                {
                    int a = j * row + i;
                    if (tunnel && (Inside(mesh.Vertices[a], mesh.Vertices[a + row], mesh.Vertices[a + row + 1]) || Inside(mesh.Vertices[a], mesh.Vertices[a + row + 1], mesh.Vertices[a + 1]))) continue;
                    mesh.Quad(a, a + row, a + row + 1, a + 1);
                }
            return mesh;
        }
    }
}
