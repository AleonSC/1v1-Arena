using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Racing.Procedural;
using Racing.Sim;
using UnityEngine;

/// <summary>Land that makes way for the road: cut away above it, filled up below it, and left alone further out.</summary>
sealed class Ground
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
        bool close = false;
        foreach (var f in tube) if (Mathf.Abs(f.pos.x - a.x) < 24f && Mathf.Abs(f.pos.z - a.z) < 24f) { close = true; break; }
        if (!close) return false;
        const int n = 6;
        for (int i = 0; i <= n; i++) for (int k = 0; k <= n - i; k++) if (Inside(a + (b - a) * ((float)i / n) + (c - a) * ((float)k / n))) return true;
        return false;
    }

    IEnumerable<Spot> Around(float x, float z, float reach)
    {
        int x0 = Mathf.FloorToInt((x - reach) / Bin), x1 = Mathf.FloorToInt((x + reach) / Bin), z0 = Mathf.FloorToInt((z - reach) / Bin), z1 = Mathf.FloorToInt((z + reach) / Bin);
        for (int i = x0; i <= x1; i++)
            for (int k = z0; k <= z1; k++)
                if (bins.TryGetValue((i, k), out var list))
                    foreach (var spot in list) yield return spot;
    }

    /// <summary>Metres to the edge of the nearest road, up to 210.</summary>
    public float Near(float x, float z, bool free = true)
    {
        float near = Reach;
        foreach (var p in Around(x, z, Reach))
        {
            if (!free && !p.low) continue;
            float dx = x - p.pos.x, dz = z - p.pos.z;
            near = Mathf.Min(near, Mathf.Sqrt(dx * dx + dz * dz) - p.half);
        }
        return near;
    }

    public float Height(float x, float z) => Height(x, z, out _, out _);

    /// <param name="at">Where this is beside the nearest road, for its lamps: right of it, above it, along it, half its width (0 when far away).</param>
    public float Height(float x, float z, out float near, out Vector4 at)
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
        foreach (var p in Around(x, z, Reach))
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

    /// <summary>The whole of it, in squares: fine by the road, coarse further out.</summary>
    public List<MeshData> Build(float margin, float fine = 4f, float coarse = 24f, float drop = -9999f)
    {
        const float Square = 96f;
        Vector3 min = track.Frames[0].pos, max = min;
        foreach (var f in track.Frames) { min = Vector3.Min(min, f.pos); max = Vector3.Max(max, f.pos); }
        int x0 = Mathf.FloorToInt((min.x - margin) / Square), x1 = Mathf.CeilToInt((max.x + margin) / Square), z0 = Mathf.FloorToInt((min.z - margin) / Square), z1 = Mathf.CeilToInt((max.z + margin) / Square);
        int w = x1 - x0, d = z1 - z0;
        var all = new MeshData[w * d];
        Parallel.For(0, w * d, k =>
        {
            float ox = (x0 + k % w) * Square, oz = (z0 + k / w) * Square, near = Near(ox + Square / 2, oz + Square / 2) - Square * 0.7f;
            float step = near < 34f ? fine : near < 130f ? fine * 2 : coarse;
            foreach (var f in tube) if (Mathf.Abs(f.pos.x - ox - Square / 2) < Square / 2 + 8 && Mathf.Abs(f.pos.z - oz - Square / 2) < Square / 2 + 8) { step = fine / 2; break; }
            var mesh = all[k] = new MeshData();
            int n = Mathf.RoundToInt(Square / step), row = n + 3; // and a hem all round that hides the seams
            bool any = false;
            for (int j = -1; j <= n + 1; j++)
                for (int i = -1; i <= n + 1; i++)
                {
                    float x = ox + Mathf.Clamp(i, 0, n) * step, z = oz + Mathf.Clamp(j, 0, n) * step;
                    float h = Height(x, z, out float far, out Vector4 at), e = Mathf.Min(step, 4f);
                    var normal = new Vector3(Height(x - e, z) - Height(x + e, z), 2 * e, Height(x, z - e) - Height(x, z + e)).normalized;
                    if (h > drop) any = true;
                    bool hem = i < 0 || j < 0 || i > n || j > n;
                    mesh.Raw(new Vector3(x, hem ? h - step * 0.8f : h, z), normal, new Color32(255, 255, 255, 255), at, new Vector4(far, 0, 0, 0));
                }
            for (int j = 0; j < n + 2; j++)
                for (int i = 0; i < n + 2; i++)
                {
                    int a = j * row + i;
                    if (Inside(mesh.Vertices[a], mesh.Vertices[a + row], mesh.Vertices[a + row + 1]) || Inside(mesh.Vertices[a], mesh.Vertices[a + row + 1], mesh.Vertices[a + 1])) continue;
                    mesh.Quad(a, a + row, a + row + 1, a + 1);
                }
            if (!any) all[k] = null;
        });
        var list = new List<MeshData>();
        foreach (var mesh in all) if (mesh != null) list.Add(mesh);
        return list;
    }
}
