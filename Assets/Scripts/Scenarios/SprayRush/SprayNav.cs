using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Everywhere you can stand in a VoxelGrid and how to get from one spot to the next with SprayRunner's moves,
/// a little under what a player can really do. Checks that a map can be crossed, and finds the bot's way.
/// </summary>
public class SprayNav
{
    public enum Move : byte { Walk, Jump, Drop, Pad }

    public struct Edge
    {
        public int To;
        public Move Move;
        public float Cost;
    }

    /// <summary>Middle of the floor of each spot.</summary>
    public readonly List<Vector3> Spots = new List<Vector3>();
    public readonly List<List<Edge>> Edges = new List<List<Edge>>();

    readonly VoxelGrid grid;
    readonly Dictionary<int, int> spotAt = new Dictionary<int, int>(); // cell -> spot
    static readonly Vector2Int[] Ways = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

    public SprayNav(VoxelGrid grid)
    {
        this.grid = grid;
        for (int y = Mathf.CeilToInt(SprayNet.Top) + 1; y < grid.H; y++)
            for (int z = 0; z < grid.D; z++)
                for (int x = 0; x < grid.W; x++)
                    if (grid.Solid(x, y - 1, z) && Free(x, z, y, y + 1))
                    {
                        spotAt[grid.Index(x, y, z)] = Spots.Count;
                        Spots.Add(new Vector3(x + 0.5f, y, z + 0.5f));
                    }
        foreach (var s in Spots) Edges.Add(EdgesFrom(Mathf.FloorToInt(s.x), Mathf.RoundToInt(s.y), Mathf.FloorToInt(s.z)));
    }

    /// <summary>Is there nothing in this column between these heights?</summary>
    public bool Free(int x, int z, int from, int to)
    {
        for (int y = from; y <= to; y++) if (grid.Solid(x, y, z)) return false;
        return true;
    }

    bool Spot(int x, int y, int z, out int spot)
    {
        spot = -1;
        return grid.Inside(x, y, z) && spotAt.TryGetValue(grid.Index(x, y, z), out spot);
    }

    List<Edge> EdgesFrom(int x, int y, int z)
    {
        var edges = new List<Edge>();
        void Add(int to, Move move, float cost) => edges.Add(new Edge { To = to, Move = move, Cost = cost });

        var under = grid.At(x, y - 1, z);
        if (under == Block.Pad || under == Block.Vent)
        {
            // Bounced about six blocks up, or puffed more than twice that: come down on anything near that has open sky.
            bool vent = under == Block.Vent;
            int high = vent ? 14 : 7, wide = vent ? 8 : 5;
            if (!Free(x, z, y, y + high)) return edges;
            for (int dz = -wide; dz <= wide; dz++)
                for (int dx = -wide; dx <= wide; dx++)
                    for (int dy = -2; dy <= (vent ? 12 : 5); dy++)
                    {
                        if (dx == 0 && dz == 0 || !Spot(x + dx, y + dy, z + dz, out int to) || !Free(x + dx, z + dz, y + dy, y + high)) continue;
                        if (ClearArc(x, z, x + dx, z + dz, y + Mathf.Max(dy, 0) + 1, y + high)) Add(to, Move.Pad, vent ? 3f : 1.5f);
                    }
            return edges;
        }

        foreach (var way in Ways)
        {
            int nx = x + way.x, nz = z + way.y;
            if (Spot(nx, y, nz, out int flat)) Add(flat, Move.Walk, 0.13f);
            else if (Free(nx, nz, y, y + 1))
                for (int down = y - 1; down > SprayNet.Top && !grid.Solid(nx, down, nz); down--) // step off
                    if (Spot(nx, down, nz, out int below)) { Add(below, Move.Drop, 0.3f + 0.08f * (y - down)); break; }

            // Jump: straight ahead, over open space, landing up to three blocks higher or well below.
            if (!Free(x, z, y, y + 3)) continue;
            for (int far = 1; far <= 6; far++)
            {
                int tx = x + way.x * far, tz = z + way.y * far;
                for (int dy = far <= 3 ? 3 : 2; dy >= -5; dy--)
                {
                    if (dy == 0 && far == 1 || dy < 0 && far < 3 || far > (dy > 0 ? 5 : 6)) continue;
                    if (!Spot(tx, y + dy, tz, out int to) || !Free(tx, tz, y + dy, y + 3)) continue;
                    if (dy < 2 || Free(tx - way.x, tz - way.y, y + 4, y + dy + 1)) Add(to, Move.Jump, 0.45f + far * 0.1f + Mathf.Max(0, dy) * 0.2f);
                }
                if (!Free(tx, tz, y, y + 3)) break; // can't carry on past this
            }
        }
        return edges;
    }

    /// <summary>Is the space between two columns open from height `low` to `high`?</summary>
    public bool ClearArc(int x0, int z0, int x1, int z1, int low, int high)
    {
        int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(z1 - z0)) * 2;
        for (int i = 1; i < steps; i++)
            if (!Free(Mathf.RoundToInt(Mathf.Lerp(x0, x1, i / (float)steps)), Mathf.RoundToInt(Mathf.Lerp(z0, z1, i / (float)steps)), low, high)) return false;
        return true;
    }

    /// <summary>The spot these feet are on or just above, or -1.</summary>
    public int SpotUnder(Vector3 feet)
    {
        int x = Mathf.FloorToInt(feet.x), z = Mathf.FloorToInt(feet.z), y = Mathf.FloorToInt(feet.y + 0.1f);
        if (Spot(x, y, z, out int spot) || Spot(x, y - 1, z, out spot)) return spot;
        // Hanging over an edge: the nearest neighbour that holds us up.
        float best = 1.2f;
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (!Spot(x + dx, y, z + dz, out int near)) continue;
                float d = Vector3.Distance(Spots[near], feet);
                if (d < best) { best = d; spot = near; }
            }
        return spot;
    }

    /// <summary>Quickest time from one spot to every other (infinity if there's no way), and the edge each was reached by.</summary>
    public float[] Travel(int from, out int[] cameFrom)
    {
        var time = new float[Spots.Count];
        cameFrom = new int[Spots.Count];
        for (int i = 0; i < time.Length; i++) { time[i] = float.PositiveInfinity; cameFrom[i] = -1; }
        time[from] = 0f;

        // Costs are small multiples of a few hundredths of a second, so buckets of time do for a queue.
        var buckets = new List<List<int>>();
        void Push(int spot)
        {
            int b = (int)(time[spot] * 20f);
            while (buckets.Count <= b) buckets.Add(null);
            (buckets[b] ??= new List<int>()).Add(spot);
        }
        Push(from);
        for (int b = 0; b < buckets.Count; b++)
        {
            var bucket = buckets[b];
            for (int i = 0; bucket != null && i < bucket.Count; i++)
            {
                int at = bucket[i];
                if ((int)(time[at] * 20f) != b) continue; // reached sooner another way
                foreach (var e in Edges[at])
                {
                    if (time[at] + e.Cost >= time[e.To] - 1e-4f) continue;
                    time[e.To] = time[at] + e.Cost;
                    cameFrom[e.To] = at;
                    Push(e.To);
                }
            }
        }
        return time;
    }

    /// <summary>
    /// How much of the map can be reached from a and left again (0..1), or 0 if there's no way from a to b and back.
    /// </summary>
    public float Reachable(Vector3 a, Vector3 b)
    {
        int from = SpotUnder(a), to = SpotUnder(b);
        if (from < 0 || to < 0) return 0f;
        var there = Travel(from, out _);

        var into = new List<int>[Spots.Count];
        for (int i = 0; i < into.Length; i++) into[i] = new List<int>();
        for (int i = 0; i < Spots.Count; i++) foreach (var e in Edges[i]) into[e.To].Add(i);
        var back = new bool[Spots.Count];
        var open = new Stack<int>();
        open.Push(from);
        back[from] = true;
        while (open.Count > 0)
            foreach (int i in into[open.Pop()])
                if (!back[i]) { back[i] = true; open.Push(i); }

        if (float.IsInfinity(there[to]) || !back[to]) return 0f;
        int both = 0;
        for (int i = 0; i < Spots.Count; i++) if (back[i] && !float.IsInfinity(there[i])) both++;
        return both / (float)Spots.Count;
    }
}
