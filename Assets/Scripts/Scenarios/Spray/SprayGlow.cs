using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The light that paint throws on the town around it in Spray Rush, kept up to date block by block: every painted side sheds light on
/// the air in front of it, as far as it can see. For each cell and each player it holds how much light there is and which way it
/// comes from. No scene objects: VoxelView shows it to the shaders, and SprayPlayer lights the players with it.
/// </summary>
public sealed class SprayGlow
{
    const int Reach = 6;

    /// <summary>A straight line from the cell in front of a painted side to another one, and what arrives at the end.</summary>
    struct Ray
    {
        public int X, Y, Z;   // from the first cell to the last
        public int[] Between; // steps through Cells to everything in between
        public Vector3 From;  // back towards the paint
        public float Much;
    }

    static readonly Vector3Int[] Sides = { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };

    readonly VoxelGrid grid;
    readonly Ray[][] rays = new Ray[6][];
    readonly Vector4[][] sum = new Vector4[2][];
    readonly byte[] lit; // whose light each block sheds in `sum`, plus 1

    /// <summary>Per player, four halves per cell, in the order of Cells: which way the light is, times how much, and how much.</summary>
    public readonly ushort[][] Halves = new ushort[2][];
    /// <summary>Two bytes per cell: is it air, and how much of the sky can be seen from it.</summary>
    public readonly byte[] Open;
    /// <summary>Per player: Halves is not what it was. Whoever looks sets it back.</summary>
    public readonly bool[] Changed = { true, true };

    public SprayGlow(VoxelGrid grid)
    {
        this.grid = grid;
        int n = grid.Cells.Length;
        lit = new byte[n];
        Open = new byte[n * 2];
        for (int p = 0; p < 2; p++) { sum[p] = new Vector4[n]; Halves[p] = new ushort[n * 4]; }
        for (int f = 0; f < 6; f++) rays[f] = Rays(Sides[f]);
        LookUp();
        for (int i = 0; i < n; i++) Repaint(i);
    }

    /// <summary>Light in a cell, as a colour, and which way most of it is.</summary>
    public Color At(Vector3 spot, Color red, Color blue, out Vector3 from)
    {
        int x = Mathf.FloorToInt(spot.x), y = Mathf.FloorToInt(spot.y), z = Mathf.FloorToInt(spot.z);
        from = Vector3.zero;
        if (!grid.Inside(x, y, z)) return Color.black;
        int i = grid.Index(x, y, z);
        Vector4 a = sum[0][i], b = sum[1][i];
        from = new Vector3(a.x + b.x, a.y + b.y, a.z + b.z) / Mathf.Max(a.w + b.w, 0.001f);
        return red * a.w + blue * b.w;
    }

    /// <summary>Call this once a block has a new owner.</summary>
    public void Repaint(int index)
    {
        int was = lit[index] - 1, now = grid.Owner(index);
        if (was == now) return;
        lit[index] = (byte)(now + 1);
        int x = index % grid.W, z = index / grid.W % grid.D, y = index / (grid.W * grid.D);
        for (int f = 0; f < 6; f++)
        {
            int fx = x + Sides[f].x, fy = y + Sides[f].y, fz = z + Sides[f].z;
            if (!grid.Inside(fx, fy, fz) || grid.Solid(fx, fy, fz)) continue;
            int front = grid.Index(fx, fy, fz);
            foreach (var ray in rays[f])
            {
                int tx = fx + ray.X, ty = fy + ray.Y, tz = fz + ray.Z;
                if (!grid.Inside(tx, ty, tz)) continue;
                int to = grid.Index(tx, ty, tz);
                if (Shut(to) || Blocked(front, ray.Between)) continue;
                if (was >= 0) Add(was, to, ray.From, -ray.Much);
                if (now >= 0) Add(now, to, ray.From, ray.Much);
            }
        }
        if (was >= 0) Changed[was] = true;
        if (now >= 0) Changed[now] = true;
    }

    bool Shut(int cell) => VoxelGrid.BlockOf(grid.Cells[cell]) != Block.Air;

    bool Blocked(int front, int[] between)
    {
        foreach (int step in between) if (Shut(front + step)) return true;
        return false;
    }

    void Add(int player, int cell, Vector3 from, float much)
    {
        var v = sum[player][cell] + new Vector4(from.x * much, from.y * much, from.z * much, much);
        if (v.w < 1e-4f) v = Vector4.zero; // nothing left but rounding
        sum[player][cell] = v;
        var to = Halves[player];
        for (int k = 0; k < 4; k++) to[cell * 4 + k] = Mathf.FloatToHalf(v[k]);
    }

    /// <summary>Everywhere the light of one side of a block could get to.</summary>
    Ray[] Rays(Vector3Int side)
    {
        var all = new List<Ray>();
        Vector3 facing = side;
        for (int y = -Reach; y <= Reach; y++)
            for (int z = -Reach; z <= Reach; z++)
                for (int x = -Reach; x <= Reach; x++)
                {
                    var to = new Vector3(x, y, z) + facing * 0.5f; // from the middle of the side
                    float ahead = Vector3.Dot(to, facing), far = to.magnitude;
                    if (ahead <= 0f || far > Reach) continue;
                    float fade = 1f - far * far / (Reach * Reach);
                    all.Add(new Ray { X = x, Y = y, Z = z, Between = Between(x, y, z), From = -to / far, Much = ahead / far / (far * far + 0.35f) * fade * fade });
                }
        return all.ToArray();
    }

    int[] Between(int x, int y, int z)
    {
        var steps = new List<int>();
        int n = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y), Mathf.Abs(z)) * 3, last = Step(x, y, z);
        for (int k = 1; k < n; k++)
        {
            float t = (float)k / n;
            int at = Step(Mathf.RoundToInt(x * t), Mathf.RoundToInt(y * t), Mathf.RoundToInt(z * t));
            if (at != 0 && at != last && !steps.Contains(at)) steps.Add(at);
        }
        return steps.ToArray();
    }

    int Step(int x, int y, int z) => x + grid.W * (z + grid.D * y);

    /// <summary>How much sky there is over every cell that touches something. Never changes: blocks stay where they are.</summary>
    void LookUp()
    {
        var ways = new List<Vector3> { Vector3.up };
        for (int k = 0; k < 8; k++)
        {
            float a = k * Mathf.PI / 4f;
            ways.Add(new Vector3(Mathf.Cos(a), 1f, Mathf.Sin(a)).normalized);
            ways.Add(new Vector3(Mathf.Cos(a + 0.4f), 0.35f, Mathf.Sin(a + 0.4f)).normalized);
        }
        for (int y = 0; y < grid.H; y++)
            for (int z = 0; z < grid.D; z++)
                for (int x = 0; x < grid.W; x++)
                {
                    int i = grid.Index(x, y, z);
                    if (Shut(i)) continue;
                    int seen = 0;
                    if (!Touches(x, y, z)) seen = ways.Count;
                    else
                        foreach (var way in ways)
                        {
                            bool clear = true;
                            for (float far = 1f; clear && far < 9f; far += 0.8f)
                                clear = !grid.Solid(Mathf.FloorToInt(x + 0.5f + way.x * far), Mathf.FloorToInt(y + 0.5f + way.y * far), Mathf.FloorToInt(z + 0.5f + way.z * far));
                            if (clear) seen++;
                        }
                    Open[i * 2] = 255;
                    Open[i * 2 + 1] = (byte)(255 * seen / ways.Count);
                }
    }

    bool Touches(int x, int y, int z)
    {
        for (int b = -1; b <= 1; b++)
            for (int c = -1; c <= 1; c++)
                for (int a = -1; a <= 1; a++)
                    if (grid.Solid(x + a, y + b, z + c)) return true;
        return false;
    }
}
