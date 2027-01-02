using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shapes that melt into each other, for whatever is alive in Until Sunrise: muscle over bone, a face, a hand round a torch, the
/// folds of a coat. Lay down limbs, balls and boxes, cut bits away, then Into() wraps one smooth skin around the lot, darker
/// where little light gets in. Nothing in here needs Unity's main thread.
/// </summary>
public sealed class NightFlesh
{
    enum Form : byte { Cone, Ball, Box }

    struct Part
    {
        public Form Form;
        public bool Cut;
        public float K, Reach;                       // how softly it melts in; nothing of it is further than this from its middle
        public float Mx, My, Mz;                     // that middle
        public float Ax, Ay, Az, Bx, By, Bz, Length2, R0, R1; // cone: from, along, how thick at both ends
        public Vector3 X, Y, Z;                      // ball and box: its own axes
        public float Sx, Sy, Sz, Round;              // and how far it reaches along them
        public Color From, To;
    }

    readonly List<Part> laid = new List<Part>();
    Part[] parts;    // all of it
    int[] every;     // their numbers
    float skinDeep;  // further than this from the skin, wrinkles don't matter
    readonly float cell;

    /// <summary>Wrinkles, folds, sinews: how far the skin stands out at a spot, in metres. Never more than `Rough`.</summary>
    public System.Func<Vector3, float> Skin;
    public float Rough = 0.006f;
    /// <summary>The last say on the colour of a spot: where it is, which way it faces, and what it would be.</summary>
    public System.Func<Vector3, Vector3, Color, Color> Paint;
    /// <summary>How dark the creases are: 0 not at all, 1 black.</summary>
    public float Shade = 0.75f;

    /// <summary>`cell`: the smallest thing the skin still shows, in metres.</summary>
    public NightFlesh(float cell) => this.cell = cell;

    // ---------------------------------------------------------------- what it's made of

    /// <summary>A bone or a muscle, thicker at one end. `k`: how softly it melts into what's there already.</summary>
    public NightFlesh Cone(Vector3 from, Vector3 to, float r0, float r1, Color c, float k = 0.02f, Color? tip = null, bool cut = false)
    {
        Vector3 along = to - from, middle = (from + to) * 0.5f;
        laid.Add(new Part
        {
            Form = Form.Cone, Cut = cut, K = k, Reach = along.magnitude * 0.5f + Mathf.Max(r0, r1), Mx = middle.x, My = middle.y, Mz = middle.z,
            Ax = from.x, Ay = from.y, Az = from.z, Bx = along.x, By = along.y, Bz = along.z, Length2 = Mathf.Max(along.sqrMagnitude, 1e-8f), R0 = r0, R1 = r1, From = c, To = tip ?? c,
        });
        return this;
    }

    /// <summary>A limb through these points, with rounded bends.</summary>
    public NightFlesh Limb(Vector3[] path, float[] radii, Color c, float k = 0.02f, Color? tip = null, bool cut = false, int steps = 3)
    {
        int last = path.Length - 1, n = last * steps;
        Vector3 was = path[0];
        float thick = radii[0];
        var end = tip ?? c;
        for (int i = 1; i <= n; i++)
        {
            int s = Mathf.Min(i / steps, last - 1);
            float t = i / (float)steps - s;
            Vector3 a = path[Mathf.Max(s - 1, 0)], b = path[s], d = path[s + 1], e = path[Mathf.Min(s + 2, last)];
            var at = 0.5f * (2f * b + (d - a) * t + (2f * a - 5f * b + 4f * d - e) * (t * t) + (3f * b - a - 3f * d + e) * (t * t * t));
            float r = Mathf.Lerp(radii[s], radii[s + 1], t * t * (3f - 2f * t));
            Cone(was, at, thick, r, Color.Lerp(c, end, (i - 1f) / n), k, Color.Lerp(c, end, i / (float)n), cut);
            was = at; thick = r;
        }
        return this;
    }

    public NightFlesh Ball(Vector3 centre, Vector3 radii, Color c, float k = 0.02f, Quaternion? turn = null, bool cut = false) =>
        Solid(Form.Ball, centre, radii, 0f, c, k, turn, cut);

    /// <summary>`half`: from its middle to its faces. `round`: how rounded its edges are.</summary>
    public NightFlesh Box(Vector3 centre, Vector3 half, float round, Color c, float k = 0.005f, Quaternion? turn = null, bool cut = false) =>
        Solid(Form.Box, centre, half, round, c, k, turn, cut);

    NightFlesh Solid(Form form, Vector3 centre, Vector3 size, float round, Color c, float k, Quaternion? turn, bool cut)
    {
        var q = turn ?? Quaternion.identity;
        laid.Add(new Part
        {
            Form = form, Cut = cut, K = k, Reach = form == Form.Box ? size.magnitude : Mathf.Max(size.x, Mathf.Max(size.y, size.z)), Mx = centre.x, My = centre.y, Mz = centre.z,
            X = q * Vector3.right, Y = q * Vector3.up, Z = q * Vector3.forward, Sx = size.x, Sy = size.y, Sz = size.z, Round = round, From = c, To = c,
        });
        return this;
    }

    // ---------------------------------------------------------------- how far a spot is from its skin

    static float Root(float v) => (float)System.Math.Sqrt(v);

    float Far(float x, float y, float z, int[] of)
    {
        Color none = default;
        return Far(x, y, z, of, false, ref none);
    }

    /// <summary>The parts that can matter within `room` of a spot, in the order they were laid.</summary>
    int[] Around(float x, float y, float z, float room, List<int> found)
    {
        found.Clear();
        for (int i = 0; i < parts.Length; i++)
        {
            ref readonly var p = ref parts[i];
            float far;
            if (p.Form == Form.Cone)
            {
                float px = x - p.Ax, py = y - p.Ay, pz = z - p.Az, along = Mathf.Clamp01((px * p.Bx + py * p.By + pz * p.Bz) / p.Length2);
                px -= p.Bx * along; py -= p.By * along; pz -= p.Bz * along;
                far = Root(px * px + py * py + pz * pz) - Mathf.Max(p.R0, p.R1);
            }
            else
            {
                float dx = x - p.Mx, dy = y - p.My, dz = z - p.Mz;
                far = Root(dx * dx + dy * dy + dz * dz) - p.Reach;
            }
            if (far < room + p.K * 2f) found.Add(i);
        }
        return found.ToArray();
    }

    /// <summary>Below zero inside. `of`: which parts to look at. The colour is what the ones near the spot make together.</summary>
    float Far(float x, float y, float z, int[] of, bool coloured, ref Color c)
    {
        float d = 10f;
        for (int i = 0; i < of.Length; i++)
        {
            ref readonly var p = ref parts[of[i]];
            float dx = x - p.Mx, dy = y - p.My, dz = z - p.Mz, room = (p.Cut ? p.K - d : d + p.K) + p.Reach;
            if (room <= 0f || dx * dx + dy * dy + dz * dz > room * room) continue; // too far off to change anything
            float mine, along = 0f;
            if (p.Form == Form.Cone)
            {
                float px = x - p.Ax, py = y - p.Ay, pz = z - p.Az;
                along = (px * p.Bx + py * p.By + pz * p.Bz) / p.Length2;
                along = along < 0f ? 0f : along > 1f ? 1f : along;
                px -= p.Bx * along; py -= p.By * along; pz -= p.Bz * along;
                mine = Root(px * px + py * py + pz * pz) - (p.R0 + (p.R1 - p.R0) * along);
            }
            else
            {
                float u = dx * p.X.x + dy * p.X.y + dz * p.X.z, v = dx * p.Y.x + dy * p.Y.y + dz * p.Y.z, w = dx * p.Z.x + dy * p.Z.y + dz * p.Z.z;
                if (p.Form == Form.Ball)
                {
                    u /= p.Sx; v /= p.Sy; w /= p.Sz;
                    float k0 = Root(u * u + v * v + w * w);
                    u /= p.Sx; v /= p.Sy; w /= p.Sz;
                    float k1 = Root(u * u + v * v + w * w);
                    mine = k1 < 1e-6f ? -p.Sx : k0 * (k0 - 1f) / k1;
                }
                else
                {
                    u = System.Math.Abs(u) - p.Sx + p.Round; v = System.Math.Abs(v) - p.Sy + p.Round; w = System.Math.Abs(w) - p.Sz + p.Round;
                    float a = u > 0f ? u : 0f, b = v > 0f ? v : 0f, e = w > 0f ? w : 0f, most = u > v ? u > w ? u : w : v > w ? v : w;
                    mine = Root(a * a + b * b + e * e) + (most < 0f ? most : 0f) - p.Round;
                }
            }
            if (p.Cut) mine = -mine;
            // Where the two meet, a little is added or taken so that there's no seam.
            float h = p.K <= 0f ? (p.Cut ? mine > d : mine < d) ? 1f : 0f : 0.5f + 0.5f * (p.Cut ? mine - d : d - mine) / p.K;
            h = h < 0f ? 0f : h > 1f ? 1f : h;
            d += (mine - d) * h + (p.Cut ? p.K : -p.K) * h * (1f - h);
            if (coloured && h > 0f) c = Color.Lerp(c, Color.Lerp(p.From, p.To, along), h);
        }
        if (Skin != null && d < skinDeep && d > -skinDeep) d -= Skin(new Vector3(x, y, z));
        return d;
    }

    Vector3 Slope(Vector3 p, float e, int[] of)
    {
        float a = Far(p.x + e, p.y - e, p.z - e, of), b = Far(p.x - e, p.y - e, p.z + e, of), c = Far(p.x - e, p.y + e, p.z - e, of), d = Far(p.x + e, p.y + e, p.z + e, of);
        return new Vector3(a - b - c + d, -a - b + c + d, -a + b - c + d) / (4f * e);
    }

    // ---------------------------------------------------------------- the skin

    /// <summary>Wraps it up and adds it to a model.</summary>
    public Sculpt Into(Sculpt s)
    {
        parts = laid.ToArray();
        every = new int[parts.Length];
        for (int i = 0; i < every.Length; i++) every[i] = i;
        skinDeep = Rough * 2f + cell * 3f;
        Vector3 low = Vector3.one * 99f, high = -low;
        foreach (var p in parts)
        {
            if (p.Cut) continue;
            var m = new Vector3(p.Mx, p.My, p.Mz);
            low = Vector3.Min(low, m - Vector3.one * p.Reach);
            high = Vector3.Max(high, m + Vector3.one * p.Reach);
        }
        float room = cell * 2f + Rough;
        low -= Vector3.one * room; high += Vector3.one * room;
        const int block = 4;
        int Cells(float wide) => (Mathf.CeilToInt(wide / cell) / block + 1) * block;
        int nx = Cells(high.x - low.x), ny = Cells(high.y - low.y), nz = Cells(high.z - low.z);
        var far = new float[nx * ny * nz];
        int At(int x, int y, int z) => (z * ny + y) * nx + x;

        // Look roughly first, and closely only where the skin may be.
        float middle = (block - 1) * 0.5f * cell, near = (block + 1) * 0.5f * cell * 1.75f * 1.3f + Rough;
        var close = new int[nx / block * (ny / block) * (nz / block)][]; // the parts that matter in each block
        int Block(int x, int y, int z) => (z / block * (ny / block) + y / block) * (nx / block) + x / block;
        var found = new List<int>();
        for (int z = 0; z < nz; z += block)
            for (int y = 0; y < ny; y += block)
                for (int x = 0; x < nx; x += block)
                {
                    float rough = Far(low.x + x * cell + middle, low.y + y * cell + middle, low.z + z * cell + middle, every);
                    bool closely = rough < near && rough > -near;
                    var mine = closely ? close[Block(x, y, z)] = Around(low.x + x * cell + middle, low.y + y * cell + middle, low.z + z * cell + middle, near * 2f, found) : null;
                    for (int k = z; k < z + block; k++)
                        for (int j = y; j < y + block; j++)
                            for (int i = x; i < x + block; i++)
                                far[At(i, j, k)] = closely ? Far(low.x + i * cell, low.y + j * cell, low.z + k * cell, mine) : rough;
                }

        // One corner of the skin in every cell it runs through, and a face across every edge it cuts.
        var at = new List<Vector3>();
        var who = new List<int[]>();
        var of = new int[far.Length];
        for (int z = 0; z < nz - 1; z++)
            for (int y = 0; y < ny - 1; y++)
                for (int x = 0; x < nx - 1; x++)
                {
                    int me = At(x, y, z), inside = 0;
                    for (int i = 0; i < 8; i++) if (far[At(x + (i & 1), y + (i >> 1 & 1), z + (i >> 2))] < 0f) inside++;
                    of[me] = -1;
                    if (inside == 0 || inside == 8) continue;
                    var sum = Vector3.zero;
                    int cuts = 0;
                    for (int i = 0; i < 8; i++)
                        for (int axis = 0; axis < 3; axis++)
                        {
                            if ((i >> axis & 1) != 0) continue;
                            int j = i | 1 << axis;
                            float a = far[At(x + (i & 1), y + (i >> 1 & 1), z + (i >> 2))], b = far[At(x + (j & 1), y + (j >> 1 & 1), z + (j >> 2))];
                            if (a < 0f == b < 0f) continue;
                            var q = new Vector3(i & 1, i >> 1 & 1, i >> 2);
                            q[axis] += a / (a - b);
                            sum += q;
                            cuts++;
                        }
                    of[me] = at.Count;
                    who.Add(close[Block(x, y, z)] ?? every);
                    at.Add(low + (sum / cuts + new Vector3(x, y, z)) * cell);
                }

        var normals = new Vector3[at.Count];
        var colors = new Color[at.Count];
        for (int i = 0; i < at.Count; i++)
        {
            var p = at[i];
            var mine = who[i];
            var g = Slope(p, cell * 0.4f, mine);
            p -= Vector3.ClampMagnitude(g * (Far(p.x, p.y, p.z, mine) / Mathf.Max(g.sqrMagnitude, 0.2f)), cell * 0.7f);
            at[i] = p;
            var n = normals[i] = Slope(p, cell * 0.4f, mine).normalized;
            Color c = default;
            Far(p.x, p.y, p.z, mine, true, ref c);
            float open = 0f; // how much of what's around it is air
            for (int k = 1; k <= 3; k++) { float off = cell * k * k * 0.9f; open += Mathf.Clamp01(Far(p.x + n.x * off, p.y + n.y * off, p.z + n.z * off, every) / off) / 3f; }
            c = Make.Shade(c, Mathf.Lerp(1f - Shade, 1f, open));
            if (Paint != null) c = Paint(p, n, c);
            c.a = 1f;
            colors[i] = c;
        }

        var faces = new List<int>();
        for (int z = 1; z < nz - 1; z++)
            for (int y = 1; y < ny - 1; y++)
                for (int x = 1; x < nx - 1; x++)
                {
                    bool here = far[At(x, y, z)] < 0f;
                    if (here != far[At(x + 1, y, z)] < 0f) Add(At(x, y - 1, z - 1), At(x, y, z - 1), At(x, y, z), At(x, y - 1, z));
                    if (here != far[At(x, y + 1, z)] < 0f) Add(At(x - 1, y, z - 1), At(x, y, z - 1), At(x, y, z), At(x - 1, y, z));
                    if (here != far[At(x, y, z + 1)] < 0f) Add(At(x - 1, y - 1, z), At(x, y - 1, z), At(x, y, z), At(x - 1, y, z));
                }
        void Add(int a, int b, int c, int d) { faces.Add(of[a]); faces.Add(of[b]); faces.Add(of[c]); faces.Add(of[d]); }
        return s.Patch(at.ToArray(), normals, colors, faces.ToArray());
    }
}
