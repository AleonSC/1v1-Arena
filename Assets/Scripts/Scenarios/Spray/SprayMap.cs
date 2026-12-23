using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The rooftops for one round: nine buildings standing in the clouds, with things to climb on top and ways
/// across between them. Random every round, but always the same for both players: the map is unchanged when
/// turned half way round. Rejected and re-rolled until SprayNav finds a way between all the roofs.
/// </summary>
public class SprayMap
{
    const int Plot = 11, Street = 4, Margin = 1;
    public const int Size = Margin * 2 + Plot * 3 + Street * 2, Tall = 26;
    /// <summary>Feet below this have fallen into the clouds.</summary>
    public const float CloudTop = 0.6f;

    public readonly VoxelGrid Grid = new VoxelGrid(Size, Tall, Size);
    public SprayNav Nav { get; private set; }
    /// <summary>Where each player starts (feet). Both face the middle of the map.</summary>
    public readonly Vector3[] Spawns = new Vector3[2];

    readonly System.Random rng;
    readonly int[,] roof = new int[3, 3]; // height you stand at on each building

    public static SprayMap Build(int seed)
    {
        for (int i = 0; ; i++)
        {
            var map = new SprayMap(seed + i * 7919);
            if (map.Nav.Reachable(map.Spawns[0], map.Spawns[1]) >= 0.9f || i == 60) return map;
        }
    }

    SprayMap(int seed)
    {
        rng = new System.Random(seed);
        PickHeights();
        for (int j = 0; j < 3; j++)
            for (int i = 0; i < 3; i++)
                if (j * 3 + i <= 4) Building(i, j); // the other four are copies
        Streets();

        int h = roof[0, 0], at = Margin + Plot / 2;
        Box(at - 1, h, at - 1, 3, 4, 3, Block.Air); // room to start
        Box(at - 1, h - 1, at - 1, 3, 1, 3, Block.Trim);
        Spawns[0] = new Vector3(at + 0.5f, h, at + 0.5f);
        Spawns[1] = new Vector3(Size - Spawns[0].x, h, Size - Spawns[0].z);
        Nav = new SprayNav(Grid);
    }

    int Roll(int min, int max) => rng.Next(min, max + 1);
    bool Chance(double p) => rng.NextDouble() < p;

    /// <summary>Fill a box, and its twin on the far side of the map.</summary>
    void Box(int x, int y, int z, int w, int h, int d, Block block)
    {
        for (int k = y; k < y + h; k++)
            for (int j = z; j < z + d; j++)
                for (int i = x; i < x + w; i++) Put(i, k, j, block);
    }

    void Put(int x, int y, int z, Block block)
    {
        Grid.Set(x, y, z, block);
        Grid.Set(Size - 1 - x, y, Size - 1 - z, block);
    }

    void PickHeights()
    {
        void Pick(int i, int j, int h) => roof[i, j] = roof[2 - i, 2 - j] = h;
        Pick(0, 0, 6);
        Pick(1, 0, Roll(5, 9));
        Pick(2, 0, Roll(4, 10));
        Pick(0, 1, Roll(5, 9));
        Pick(1, 1, Roll(8, 10));
    }

    // ---------------------------------------------------------------- buildings

    void Building(int i, int j)
    {
        bool middle = i == 1 && j == 1;
        int x0 = Margin + i * (Plot + Street), z0 = Margin + j * (Plot + Street), x1 = x0 + Plot, z1 = z0 + Plot, h = roof[i, j];
        if (!middle) { x0 += Roll(0, 1); z0 += Roll(0, 1); x1 -= Roll(0, 1); z1 -= Roll(0, 1); }

        var body = new[] { Block.Plaster, Block.Brick, Block.Plaster, Block.Metal }[Roll(0, 3)];
        int pitch = Roll(2, 4), sill = Roll(0, 2);
        for (int y = 0; y < h; y++)
            for (int z = z0; z < z1; z++)
                for (int x = x0; x < x1; x++)
                {
                    bool edgeX = x == x0 || x == x1 - 1, edgeZ = z == z0 || z == z1 - 1;
                    int along = edgeX ? z - z0 : x - x0;
                    bool window = (edgeX || edgeZ) && !(edgeX && edgeZ) && y < h - 1 && y % 3 == sill && along % pitch != 0;
                    Put(x, y, z, y == h - 1 ? edgeX || edgeZ ? Block.Trim : Block.Concrete : window ? Block.Window : body);
                }

        // Low walls along parts of the edge: something to vault, and to stop a skid.
        for (int side = 0; side < 4; side++)
        {
            if (!Chance(0.5)) continue;
            int len = Roll(3, 5), from = Roll(1, Plot - 3 - len);
            if (side < 2) Box(side == 0 ? x0 : x1 - 1, h, z0 + from, 1, 1, len, Block.Trim);
            else Box(x0 + from, h, side == 2 ? z0 : z1 - 1, len, 1, 1, Block.Trim);
        }

        if (middle) { Tower(x0, h, z0); return; }

        // One thing in each corner of the roof, leaving a cross-shaped path between them.
        var props = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7 };
        for (int q = 0; q < 4; q++)
        {
            if (Chance(0.12)) continue;
            int pick = Roll(0, props.Count - 1);
            Prop(props[pick], q % 2 == 0 ? x0 + 1 : x1 - 5, h, q < 2 ? z0 + 1 : z1 - 5);
            props.RemoveAt(pick);
        }
    }

    /// <summary>A rooftop prop inside the 4x4 square at x, z, standing at height y.</summary>
    void Prop(int kind, int x, int y, int z)
    {
        bool turn = Chance(0.5);
        switch (kind)
        {
            case 0: // stair hut, with a crate to get on top of it
                Box(x, y, z, 3, 3, 3, Block.Plaster);
                Box(x, y + 2, z, 3, 1, 3, Block.Trim);
                Put(x + 1, y + 1, z, Block.Window); Put(x + 1, y + 1, z + 2, Block.Window);
                Put(x + 3, y, z + 1, Block.Wood);
                break;
            case 1: // water tank on legs
                foreach (int a in new[] { 0, 2 }) foreach (int b in new[] { 0, 2 }) Put(x + a, y, z + b, Block.Metal);
                Box(x, y + 1, z, 3, 3, 3, Block.Wood);
                Put(x + 1, y + 4, z + 1, Block.Metal);
                Box(x + 3, y, z, 1, 2, 1, Block.Wood);
                break;
            case 2: // air conditioners
                Box(x, y, z, 2, 1, 2, Block.Metal);
                Box(x + 2, y, z + 2, 2, 2, 2, Block.Metal);
                break;
            case 3: // garden with a tree
                Box(x, y, z, 4, 1, 4, Block.Trim);
                Box(x + 1, y, z + 1, 2, 1, 2, Block.Leaves);
                Box(x + 1, y + 1, z + 1, 1, 3, 1, Block.Wood);
                Box(x, y + 4, z, 3, 2, 3, Block.Leaves);
                break;
            case 4: // crates
                Box(x, y, z, 2, 2, 2, Block.Wood);
                Put(x, y + 2, z, Block.Wood);
                Box(x + 2, y, z, 1, 1, 2, Block.Wood);
                break;
            case 5: // billboard
                for (int a = 0; a < 4; a++)
                    for (int up = 0; up < 5; up++)
                        if (up > 0 || a == 0 || a == 3) Put(turn ? x + 1 : x + a, y + up, turn ? z + a : z + 1, up == 0 ? Block.Metal : Block.Plaster);
                break;
            case 6: // chimneys
                Box(x, y, z, 2, 3, 2, Block.Brick);
                Box(x + 2, y, z + 2, 1, 2, 1, Block.Brick);
                break;
            case 7: // bounce pad beside a tall mast
                Put(x + 1, y - 1, z + 1, Block.Pad);
                Box(x + 3, y, z + 3, 1, 6, 1, Block.Metal);
                break;
        }
    }

    /// <summary>The middle building steps up to a lookout everyone can see.</summary>
    void Tower(int x, int y, int z)
    {
        Box(x + 2, y, z + 2, 7, 3, 7, Block.Plaster);
        for (int a = 1; a < 6; a += 2) { Put(x + 2 + a, y + 1, z + 2, Block.Window); Put(x + 2, y + 1, z + 2 + a, Block.Window); }
        Box(x + 2, y + 2, z + 2, 7, 1, 7, Block.Trim);
        Box(x + 4, y + 3, z + 4, 3, 4, 3, Block.Brick);
        Box(x + 4, y + 6, z + 4, 3, 1, 3, Block.Trim);
        Box(x + 5, y + 7, z + 5, 1, 3, 1, Block.Metal);
        // Up to the first step by crates or pad, and to the top by a block at half height.
        Put(x + 1, y, z + 4, Block.Wood);
        Put(x + 9, y - 1, z + 1, Block.Pad);
        Box(x + 3, y + 3, z + 5, 1, 2, 1, Block.Wood);
    }

    // ---------------------------------------------------------------- between buildings

    void Streets()
    {
        // Each street between two neighbours, once per mirrored pair: across x, then across z.
        for (int j = 0; j < 3; j++)
            for (int i = 0; i < 2; i++)
            {
                if (j * 2 + i > 2) continue;
                Crossing(i, j, true);
                Crossing(j, i, false);
            }
    }

    /// <summary>Two ways across the street after building i, j: one towards each end of it.</summary>
    void Crossing(int i, int j, bool alongX)
    {
        int here = roof[i, j], there = alongX ? roof[i + 1, j] : roof[i, j + 1];
        int start = Margin + (alongX ? i : j) * (Plot + Street) + Plot, side = Margin + (alongX ? j : i) * (Plot + Street);
        int low = Mathf.Min(here, there), climb = Mathf.Abs(here - there);

        // Across = position in the street, away from the first building. Lane = position along it.
        void Slab(int across, int lane, int y, int w, int d, int h, Block b)
        {
            if (alongX) Box(start + across, y, side + lane, w, h, d, b);
            else Box(side + lane, y, start + across, d, h, w, b);
        }

        if (climb > 2)
        {
            // Too high to jump: floating steps up the middle of the street.
            int steps = (climb + 1) / 2, dir = Chance(0.5) ? 1 : -1;
            for (int s = 0; s < steps; s++) Slab(1, 5 + dir * (s * 3 - 3), low - 1 + s * 2, 2, 2, 1, s % 2 == 0 ? Block.Metal : Block.Wood);
            return;
        }
        int first = Roll(0, 3);
        for (int k = 0; k < 2; k++)
        {
            int lane = k == 0 ? Roll(1, 3) : Roll(7, 8);
            switch ((first + k * Roll(1, 3)) % 4)
            {
                case 0: Slab(-1, lane, low - 1, Street + 2, 2, 1, Block.Wood); break; // plank bridge
                case 1: Slab(1, lane, low - 1 + Roll(0, 1), 2, 2, 1, Block.Concrete); break; // stepping block
                case 2: Slab(-1, lane, low + 1, Street + 2, 1, 3, Block.Plaster); break; // hoarding to run along
                case 3: Slab(-1, lane, low - 1, Street + 2, 1, 1, Block.Metal); break; // pipe
            }
        }
    }
}
