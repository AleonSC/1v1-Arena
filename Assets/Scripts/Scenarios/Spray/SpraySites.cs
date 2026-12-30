using System;
using UnityEngine;

/// <summary>
/// The four places of Spray Rush besides the rooftops: a train yard, docks, a funfair and a factory. Always the same, and each has
/// something that moves: trains, containers on a crane's hook, big wheels, and chimneys that puff. Mockups/SprayRush/maps.py is where
/// they were drawn first. (x, y, z) with y up, like everything in the game.
/// </summary>
public sealed partial class SprayMap
{
    const int C = Size / 2;

    SprayMap(SpraySite site)
    {
        Site = site;
        rng = new System.Random(5);
        switch (site)
        {
            case SpraySite.Yard: Yard(); Start(4, 8, 2); break;
            case SpraySite.Docks: Docks(); Start(4, 8, 2); break;
            case SpraySite.Funfair: Funfair(); Start(3, 7, 3); break;
            default: Factory(); Start(3, 7, 2); break;
        }
    }

    // ---------------------------------------------------------------- what they're built from

    /// <summary>A building with windows and a neon edge. y: from there up to h, where you stand.</summary>
    void House(int x, int z, int w, int d, int h, Block body, int y = 0, int pitch = 3, int sill = 1)
    {
        for (int k = y; k < h; k++)
            for (int j = z; j < z + d; j++)
                for (int i = x; i < x + w; i++)
                {
                    bool edgeX = i == x || i == x + w - 1, edgeZ = j == z || j == z + d - 1;
                    int along = edgeX ? j - z : i - x;
                    bool window = (edgeX || edgeZ) && !(edgeX && edgeZ) && k < h - 1 && k % 3 == sill && along % pitch != 0;
                    Put(i, k, j, k == h - 1 ? edgeX || edgeZ ? Block.Trim : Block.Concrete : window ? Block.Window : body);
                }
    }

    /// <summary>A slab to stand on at height `top`, with neon round the edge.</summary>
    void Deck(int x, int z, int w, int d, int top, int thick = 2)
    {
        for (int j = z; j < z + d; j++)
            for (int i = x; i < x + w; i++) Box(i, top - thick, j, 1, thick, 1, i == x || i == x + w - 1 || j == z || j == z + d - 1 ? Block.Trim : Block.Concrete);
    }

    /// <summary>A round one. block: by how far from the middle, along x, along z and at all.</summary>
    void Disc(int x, int z, float r, int y, int h, Func<int, int, float, Block> block)
    {
        int out_ = Mathf.CeilToInt(r);
        for (int i = -out_; i <= out_; i++)
            for (int j = -out_; j <= out_; j++)
            {
                float far = Mathf.Sqrt(i * i + j * j);
                if (far <= r) Box(x + i, y, z + j, 1, h, 1, block(i, j, far));
            }
    }

    void Disc(int x, int z, float r, int y, int h, Block block) => Disc(x, z, r, y, h, (i, j, far) => block);

    /// <summary>Put something moving in, and its twin on the other side.</summary>
    SprayMover Add(SprayMover mover)
    {
        Movers.Add(mover);
        Movers.Add(mover.Twin());
        return mover;
    }

    // ---------------------------------------------------------------- the train yard

    /// <summary>How long a carriage is and how far apart they come, how many, how fast they go, and where the last one is when they set off and when they're gone. That is in a tunnel, both times (see SprayNight).</summary>
    const int Carriage = 8, CarriageStep = 9, Carriages = 4;
    public const float TrainSpeed = 11f, TrainFrom = -72f, TrainTo = 79f;
    /// <summary>The tracks run on past the town, further than anyone can get.</summary>
    const int TrackPast = 14;

    static void CarriageInto(Action<int, int, int, int, int, int, Block> box, int x, int y, int z, int d, Block body)
    {
        box(x, y, z + 1, 3, 1, d - 2, Block.Metal);
        box(x, y + 1, z, 3, 3, d, body);
        box(x, y + 2, z + 1, 3, 1, d - 2, Block.Car);
        box(x, y + 3, z, 3, 1, d, Block.Trim);
        box(x + 1, y + 3, z, 1, 1, d, body);
    }

    /// <summary>The same for a grid of its own, which has no other side.</summary>
    static Action<int, int, int, int, int, int, Block> Into(VoxelGrid grid) => (x, y, z, w, h, d, block) =>
    {
        for (int k = y; k < y + h; k++) for (int j = z; j < z + d; j++) for (int i = x; i < x + w; i++) grid.Set(i, k, j, block);
    };

    static void Track(Action<int, int, int, int, int, int, Block> box, int x, int y, int z, int d)
    {
        box(x, y, z, 5, 2, d, Block.Trim);
        box(x + 1, y + 1, z, 3, 1, d, Block.Wood);
        box(x + 1, y + 1, z, 1, 1, d, Block.Rail);
        box(x + 3, y + 1, z, 1, 1, d, Block.Rail);
    }

    void Yard()
    {
        // The viaduct.
        Track(Box, 10, 4, 0, Size);
        for (int z = 2; z < Size; z += 6) Box(11, 0, z, 3, 4, 2, Block.Brick);

        // The station in the middle, and the clock tower on it.
        Deck(17, 6, 9, 31, 7);
        foreach (int z in new[] { 8, 15 }) Box(18, 0, z, 7, 5, 3, Block.Brick);
        Box(18, 0, 21, 7, 5, 1, Block.Brick);
        foreach (int z in new[] { 8, 12, 16 }) Box(21, 7, z, 1, 3, 1, Block.Metal);
        Deck(18, 7, 7, 10, 11, 1);
        Box(19, 8, 5, 2, 1, 1, Block.Wood); Box(18, 7, 14, 1, 2, 2, Block.Wood); Box(24, 7, 9, 1, 1, 3, Block.Wood);
        House(18, 18, 7, 7, 12, Block.Brick, 7, 2, 2);
        Box(20, 12, 20, 3, 6, 3, Block.Brick);
        Box(20, 17, 20, 3, 1, 3, Block.Trim);
        Put(21, 15, 20, Block.Clock); Put(20, 15, 21, Block.Clock);
        Box(21, 18, 21, 1, 2, 1, Block.Metal);

        // A bridge over the trains, from a signal box.
        Deck(6, 20, 12, 3, 13, 1);
        Put(9, 13, 20, Block.Metal); Put(15, 13, 22, Block.Metal);
        House(1, 18, 6, 6, 12, Block.Plaster, 0, 2, 1);
        Prop(0, 1, 12, 19);

        // The shed, where you start.
        House(1, 1, 7, 13, 8, Block.Brick);
        Box(3, 8, 5, 3, 1, 6, Block.Window); Box(3, 9, 5, 3, 1, 6, Block.Trim);
        Prop(1, 4, 8, 11);
        Put(6, 7, 3, Block.Pad);

        // Sidings, with carriages that nobody has moved in years.
        Deck(1, 25, 7, 18, 6);
        Box(2, 0, 27, 5, 4, 3, Block.Brick); Box(2, 0, 37, 5, 4, 3, Block.Brick);
        CarriageInto(Box, 1, 6, 26, 8, Block.Rib2); CarriageInto(Box, 5, 6, 26, 6, Block.Rib3);
        CarriageInto(Box, 5, 6, 34, 8, Block.Rib); CarriageInto(Box, 1, 6, 36, 7, Block.Rib3);
        Put(2, 5, 34, Block.Pad);

        // A signal over the track: duck, up there on the roof.
        Box(10, 6, 15, 1, 7, 1, Block.Metal); Box(14, 6, 15, 1, 7, 1, Block.Metal);
        Box(10, 13, 15, 5, 1, 1, Block.Trim);
        Put(11, 12, 15, Block.Bulb); Put(13, 12, 15, Block.Bulb);

        // The trains, one each way.
        for (int n = 0; n < Carriages; n++)
        {
            var car = new VoxelGrid(3, 4, Carriage);
            CarriageInto(Into(car), 0, 0, 0, Carriage, new[] { Block.Rib2, Block.Rib, Block.Rib3, Block.Rib2 }[n]);
            if (n == Carriages - 1)
            {
                Into(car)(0, 2, Carriage - 1, 3, 1, 1, Block.Car);
                car.Set(0, 1, Carriage - 1, Block.Bulb); car.Set(2, 1, Carriage - 1, Block.Bulb);
            }
            float back = n * CarriageStep;
            Add(new SprayMover(car, t => new Vector3(11f, 6f, TrainFrom + back + Mathf.Repeat(t * TrainSpeed, TrainTo - TrainFrom))));
        }
        foreach (int z in new[] { -TrackPast, Size }) // these two stay where they are
        {
            var past = new VoxelGrid(5, 2, TrackPast);
            Track(Into(past), 0, 0, 0, TrackPast);
            Add(new SprayMover(past, t => new Vector3(10f, 4f, z)));
        }
    }

    // ---------------------------------------------------------------- the docks

    static void ContainerInto(Action<int, int, int, int, int, int, Block> box, int x, int y, int z, int w, int d, int high, int first)
    {
        for (int k = 0; k < high; k++) box(x, y + k * 3, z, w, 3, d, new[] { Block.Rib, Block.Rib2, Block.Rib3 }[(k + first) % 3]);
        for (int i = 0; i < w; i++)
            for (int j = 0; j < d; j++)
                if (i == 0 || i == w - 1 || j == 0 || j == d - 1) box(x + i, y + high * 3 - 1, z + j, 1, 1, 1, Block.Trim);
    }

    void Containers(int x, int y, int z, int high = 1, bool alongX = true, int first = 0) => ContainerInto(Box, x, y, z, alongX ? 8 : 3, alongX ? 3 : 8, high, first);

    void Docks()
    {
        // The quay.
        Deck(0, 0, 19, 11, 5, 5); Deck(24, 0, 19, 11, 5, 5);
        Containers(1, 5, 1); Containers(1, 5, 6, 2, true, 1); Containers(11, 5, 1, 2, true, 2); Containers(11, 5, 6); Containers(14, 11, 0, 1, false, 1);
        Containers(24, 5, 1, 2, false, 2); Containers(36, 5, 1, 1, false, 1); Containers(40, 5, 1, 2, false);
        Put(33, 4, 6, Block.Pad); Put(9, 4, 4, Block.Pad);
        Prop(4, 33, 5, 3);

        // The crane, and the way up it.
        foreach (int x in new[] { 28, 34 })
        {
            foreach (int z in new[] { 1, 9 }) Box(x, 5, z, 1, 13, 1, Block.Metal);
            Box(x, 18, 0, 1, 1, 28, Block.Trim); Box(x, 11, 1, 1, 1, 9, Block.Trim);
        }
        Box(29, 18, 0, 5, 1, 2, Block.Metal); Box(29, 18, 26, 5, 1, 2, Block.Metal);
        for (int z = 5; z < 26; z += 5) Box(29, 18, z, 5, 1, 1, Block.Metal);
        Box(29, 11, 9, 5, 1, 1, Block.Trim);
        Box(29, 14, 1, 2, 1, 1, Block.Wood); Box(32, 16, 1, 2, 1, 1, Block.Wood); Put(29, 12, 3, Block.Wood); Put(29, 13, 2, Block.Wood); Box(35, 8, 4, 1, 1, 2, Block.Wood);
        Box(30, 19, 7, 3, 3, 3, Block.Plaster); Put(31, 20, 9, Block.Window);

        // The ship in between.
        for (int x = 3; x < 22; x++)
        {
            int out_ = C - x;
            float half = out_ < 11 ? 6f : 6f - (out_ - 10) * 0.62f;
            for (int z = 0; z < Size; z++)
            {
                int off = Mathf.Abs(z - C);
                if (off > half) continue;
                bool edge = off > half - 1f || x == 3;
                Box(x, 0, z, 1, 7, 1, edge ? Block.Metal : Block.Concrete);
                Put(x, 6, z, edge ? Block.Trim : Block.Wood);
            }
        }
        Containers(9, 7, 16); Containers(9, 7, 20, 2, true, 1); Containers(9, 7, 24, 1, true, 2);
        Box(5, 7, 20, 2, 1, 2, Block.Metal); Put(4, 7, 21, Block.Metal); Put(7, 6, 23, Block.Pad);
        House(18, 17, 7, 9, 13, Block.Plaster, 7, 2, 2);
        Box(20, 13, 19, 3, 3, 5, Block.Metal); Box(20, 15, 19, 3, 1, 5, Block.Trim);
        Box(21, 16, 21, 1, 4, 1, Block.Metal); Box(20, 18, 21, 3, 1, 1, Block.Metal); Put(18, 13, 21, Block.Wood);

        // On the hook: a container that goes from the quay to the ship and back, over what stands on it.
        var box = new VoxelGrid(8, 3, 3);
        ContainerInto(Into(box), 0, 0, 0, 8, 3, 1, 1);
        Add(new SprayMover(box, t => new Vector3(27f, Hook(t).y, Hook(t).z)));
        var trolley = new VoxelGrid(5, 1, 1);
        Into(trolley)(0, 0, 0, 5, 1, 1, Block.Metal);
        Add(new SprayMover(trolley, t => new Vector3(29f, 17f, Hook(t).z + 1f)));
    }

    /// <summary>Where the ropes of the crane are across, from the trolley down to the container on them.</summary>
    public static readonly float[] Ropes = { 29.5f, 33.5f };

    const float HookLow = 10f, HookHigh = 13f, HookNear = 10f, HookFar = 24f, HookTurn = 9f;

    /// <summary>The low corner of the container: it stands still, goes up, across, down, and back.</summary>
    static Vector3 Hook(float t)
    {
        t = Mathf.PingPong(t, HookTurn);
        float up = Mathf.SmoothStep(0f, 1f, (t - 1.2f) / 1.4f) * Mathf.SmoothStep(0f, 1f, (HookTurn - 1.2f - t) / 1.4f), along = Mathf.SmoothStep(0f, 1f, (t - 2.2f) / (HookTurn - 4.4f));
        return new Vector3(0f, Mathf.Lerp(HookLow, HookHigh, up), Mathf.Lerp(HookNear, HookFar, along));
    }

    // ---------------------------------------------------------------- the funfair

    const float WheelReach = 8.5f, WheelSpeed = 0.21f, WheelFrom = 0.2f; // radians
    const int Gondolas = 8;
    static readonly Vector3Int Hub = new Vector3Int(33, 16, 5);

    void Funfair()
    {
        // The big top.
        Disc(C, C, 10.3f, 4, 2, (x, z, far) => far > 9.3f ? Block.Trim : Block.Concrete);
        Disc(C, C, 6.5f, 0, 4, Block.Brick);
        Block Stripe(int x, int z, float far) => (int)((Mathf.Atan2(z, x) + Mathf.PI) / (Mathf.PI / 6f) + 0.5f) % 2 == 0 ? Block.Cloth : Block.Cloth2;
        Disc(C, C, 7.4f, 6, 2, Stripe);
        for (int k = 0; k < 7; k++) Disc(C, C, 7.4f - k, 8 + k, 1, Stripe);
        Box(21, 15, 21, 1, 4, 1, Block.Metal); Box(20, 18, 21, 3, 1, 1, Block.Bulb);
        for (int k = 0; k < 8; k++) Put(Mathf.RoundToInt(C + 7.4f * Mathf.Cos(k * Mathf.PI / 4f)), 8, Mathf.RoundToInt(C + 7.4f * Mathf.Sin(k * Mathf.PI / 4f)), Block.Bulb);
        Put(13, 5, 21, Block.Pad); Put(29, 5, 21, Block.Pad);

        // Stalls, and the slide.
        House(0, 0, 13, 12, 7, Block.Plaster);
        foreach (var (x, z) in new[] { (0, 8), (7, 0) })
        {
            Box(x, 7, z, 4, 2, 1, Block.Wood); Box(x, 7, z + 1, 4, 1, 2, Block.Wood);
            for (int i = 0; i < 5; i++) Box(x + i, 9, z, 1, 1, 4, i % 2 == 1 ? Block.Cloth : Block.Cloth2);
            Box(x + 4, 7, z + 3, 1, 2, 1, Block.Bulb); Box(x, 7, z + 3, 1, 2, 1, Block.Bulb);
        }
        Disc(9, 8, 1.5f, 7, 9, Block.Cloth); Disc(9, 8, 1.5f, 15, 1, Block.Trim); Disc(9, 8, 1f, 16, 1, Block.Cloth2); Put(9, 17, 8, Block.Bulb);
        for (int k = 0; k < 32; k++)
        {
            float a = k * Mathf.PI / 8f - 2.2f;
            foreach (float r in new[] { 2.3f, 3f }) Put(Mathf.RoundToInt(9f + r * Mathf.Cos(a)), 7 + k / 4, Mathf.RoundToInt(8f + r * Mathf.Sin(a)), Block.Trim);
        }

        // The roller coaster, all the way round.
        for (int k = 0; k < 720; k++)
        {
            float a = k * Mathf.PI / 360f;
            int y = Mathf.RoundToInt(9.5f + 2.5f * Mathf.Cos(2f * a + 0.9f));
            foreach (float r in new[] { 12.3f, 13f, 13.7f }) Put(Mathf.RoundToInt(C + r * Mathf.Cos(a)), y, Mathf.RoundToInt(C + r * Mathf.Sin(a)), r == 13f ? Block.Metal : Block.Tube);
            if (k % 45 == 20) Box(Mathf.RoundToInt(C + 13f * Mathf.Cos(a)), 0, Mathf.RoundToInt(C + 13f * Mathf.Sin(a)), 1, y, 1, Block.Metal);
        }

        // What the big wheel stands on.
        House(25, 0, 18, 11, 6, Block.Plaster);
        foreach (int z in new[] { Hub.z - 3, Hub.z + 3 })
        {
            for (int k = 0; k < Hub.y - 5; k++)
            {
                int in_ = Mathf.RoundToInt(k * 0.45f);
                Put(Hub.x - 5 + in_, 6 + k, z, Block.Metal); Put(Hub.x + 5 - in_, 6 + k, z, Block.Metal);
            }
            Put(Hub.x, Hub.y, z, Block.Bulb);
        }
        Box(Hub.x, Hub.y, Hub.z - 3, 1, 1, 7, Block.Metal);
        Box(40, 6, 8, 3, 3, 3, Block.Wood); Box(40, 8, 8, 3, 1, 3, Block.Trim); Put(27, 5, 9, Block.Pad);

        // The wheel itself is only for show. What hangs in it isn't.
        const int m = 10;
        var wheel = new VoxelGrid(m * 2 + 1, m * 2 + 1, 5);
        foreach (int z in new[] { 0, 4 })
        {
            for (int k = 0; k < 360; k++) wheel.Set(Mathf.RoundToInt(m + WheelReach * Mathf.Cos(k * Mathf.Deg2Rad)), Mathf.RoundToInt(m + WheelReach * Mathf.Sin(k * Mathf.Deg2Rad)), z, Block.Tube);
            for (int k = 0; k < Gondolas; k++)
            {
                float a = k * 2f * Mathf.PI / Gondolas, x = Mathf.Cos(a), y = Mathf.Sin(a);
                for (int q = 1; q < 8; q++) wheel.Set(Mathf.RoundToInt(m + q * x), Mathf.RoundToInt(m + q * y), z, Block.Metal);
                wheel.Set(Mathf.RoundToInt(m + WheelReach * x), Mathf.RoundToInt(m + WheelReach * y), z, Block.Bulb);
            }
        }
        Add(new SprayMover(wheel, t => new Vector3(Hub.x - m, Hub.y - m, Hub.z - 2), t => (WheelFrom + t * WheelSpeed) * Mathf.Rad2Deg));
        for (int k = 0; k < Gondolas; k++)
        {
            var seat = new VoxelGrid(3, 2, 3);
            Into(seat)(0, 0, 0, 3, 1, 3, Block.Wood);
            Into(seat)(2, 1, 0, 1, 1, 3, Block.Cloth);
            float from = WheelFrom + k * 2f * Mathf.PI / Gondolas;
            Add(new SprayMover(seat, t => new Vector3(Hub.x - 1f + WheelReach * Mathf.Cos(from + t * WheelSpeed), Hub.y - 1f + WheelReach * Mathf.Sin(from + t * WheelSpeed), Hub.z - 1f)));
        }
    }

    // ---------------------------------------------------------------- the factory

    void Factory()
    {
        // The hall with the saw-tooth roof, where you start.
        House(1, 1, 16, 12, 7, Block.Brick, 0, 4, 1);
        Box(1, 3, 1, 16, 1, 12, Block.Brick);
        for (int t = 0; t < 4; t++)
            for (int k = 0; k < 3; k++)
            {
                Box(1 + t * 4 + k, 7, 5, 1, 3 - k, 8, k == 0 ? Block.Window : Block.Metal);
                Box(1 + t * 4 + k, 9 - k, 5, 1, 1, 8, k == 0 ? Block.Trim : Block.Metal);
            }
        Prop(2, 12, 7, 1);

        // The boiler house, its two flues and the tall chimney.
        House(28, 1, 14, 11, 8, Block.Brick, 0, 3, 1);
        Disc(38, 4, 1.5f, 8, 16, Block.Brick); Disc(38, 4, 1.5f, 23, 1, Block.Trim); Put(38, 23, 4, Block.Vent);
        foreach (int y in new[] { 13, 18 }) { Disc(38, 4, 2.9f, y, 1, Block.Trim); Disc(38, 4, 1.5f, y, 1, Block.Brick); }
        Box(33, 13, 3, 3, 1, 3, Block.Trim); Put(34, 13, 4, Block.Pad);
        Put(40, 20, 2, Block.Wood); Put(40, 21, 3, Block.Wood);
        foreach (var (x, z) in new[] { (30, 3), (32, 8) }) { Box(x, 8, z, 3, 2, 3, Block.Metal); Box(x, 9, z, 3, 1, 3, Block.Trim); Put(x + 1, 9, z + 1, Block.Vent); }

        // Silos.
        Func<int, int, float, Block> Lid(float r) => (x, z, far) => far > r - 1f ? Block.Trim : Block.Concrete;
        Disc(C, C, 4.3f, 0, 11, Block.Plaster); Disc(C, C, 4.3f, 11, 1, Lid(4.3f)); Disc(C, C, 2.5f, 12, 1, Block.Metal); Disc(C, C, 1.5f, 13, 1, Block.Trim);
        Box(21, 14, 21, 1, 5, 1, Block.Metal);
        Disc(12, 21, 3.5f, 0, 8, Block.Metal); Disc(12, 21, 3.5f, 8, 1, Lid(3.5f)); Put(12, 8, 21, Block.Pad);
        Disc(20, 12, 2.9f, 0, 9, Block.Metal); Disc(20, 12, 2.9f, 9, 1, Lid(2.9f)); Box(19, 10, 11, 2, 1, 2, Block.Wood);

        // Conveyors: one along the side, over a hump, and one between the houses (see Drift).
        for (int z = 13; z < 31; z++)
        {
            int y = Mathf.RoundToInt(7f + 4f * Mathf.Sin((z - 12) / 19f * Mathf.PI));
            Put(2, y, z, Block.Trim); Box(3, y, z, 2, 1, 1, Block.Belt); Put(5, y, z, Block.Trim);
            if (z % 6 == 3) Box(3, 0, z, 2, y, 1, Block.Metal);
        }
        for (int x = 17; x < 28; x++)
        {
            int y = x > 22 ? 8 : 7;
            Put(x, y, 3, Block.Trim); Put(x, y, 4, Block.Belt); Put(x, y, 5, Block.Trim);
        }
        Box(22, 0, 4, 1, 7, 1, Block.Metal);

        // Pipes.
        Box(8, 5, 13, 2, 2, 9, Block.Pipe); Box(12, 9, 13, 1, 1, 5, Block.Pipe); Box(15, 6, 13, 1, 1, 3, Block.Pipe); Box(15, 6, 15, 4, 1, 1, Block.Pipe);
        Put(16, 8, 21, Block.Pipe); Box(24, 7, 12, 4, 1, 2, Block.Pipe); Box(20, 8, 15, 2, 1, 2, Block.Pipe); Box(27, 7, 11, 1, 1, 3, Block.Pipe);

        for (int y = 0; y < Tall; y++)
            for (int z = 0; z < Size; z++)
                for (int x = 0; x < Size; x++)
                    if (Grid.At(x, y, z) == Block.Vent) Vents.Add(new Vector3(x + 0.5f, y + 1f, z + 0.5f));
    }

    const float BeltSpeed = 3.5f;

    /// <summary>Which way a conveyor carries whoever stands on this block of it. Town.shader works out the same.</summary>
    public static Vector3 Drift(int x, int z) =>
        z == 4 ? Vector3.right * BeltSpeed : z == Size - 5 ? Vector3.left * BeltSpeed : x < C ? Vector3.forward * BeltSpeed : Vector3.back * BeltSpeed;
}
