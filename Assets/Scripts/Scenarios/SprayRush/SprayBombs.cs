using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The paint bombs of Spray Rush: they lie about in the town, whoever walks into one has it, and thrown it bursts on the first thing it
/// hits and paints everything around that it can see. What's taken is back after a while. They lie fair for both players: each has a
/// twin on the other side of the map. Only what happens: SprayBombView is what it looks like, and SprayRush shows what has been painted.
/// </summary>
public sealed class SprayBombs
{
    /// <summary>How many a player can carry, and how far one paints.</summary>
    public const int Most = 2;
    public const float Radius = 3.2f;
    /// <summary>How long until there's another one where one was taken.</summary>
    public const float Back = 15f;
    const int Pairs = 2;
    const float Speed = 17f, Lift = 3f, Fall = 18f, Grab = 1.1f, Step = 1f / 60f, Life = 5f;

    /// <summary>Where one lies, or will again.</summary>
    public sealed class Place
    {
        /// <summary>The middle of the floor.</summary>
        public Vector3 At;
        /// <summary>Until it's back.</summary>
        public float Wait;
        public bool There => Wait <= 0f;
    }

    /// <summary>One that has been thrown.</summary>
    public sealed class Thrown
    {
        public int Player;
        public Vector3 At, Speed;
        public float Age;
    }

    public readonly List<Place> Places = new List<Place>();
    public readonly List<Thrown> InAir = new List<Thrown>();
    /// <summary>How many each player has on them.</summary>
    public readonly int[] Held = new int[2];

    /// <summary>A player has picked one up.</summary>
    public event Action<int, Place> Taken;
    /// <summary>A block has a new owner. The first is null if it's the town's, and not of something that moves.</summary>
    public event Action<SprayMover, int> Painted;
    /// <summary>One went off here, and painted this many blocks.</summary>
    public event Action<Thrown, int> Burst;

    static readonly Vector3Int[] Sides = { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };
    readonly SprayMap map;

    public SprayBombs(SprayMap map, int seed)
    {
        this.map = map;
        Scatter(new System.Random(seed));
    }

    // ---------------------------------------------------------------- where they lie

    static Vector3 Twin(Vector3 at) => new Vector3(SprayMap.Size - at.x, at.y, SprayMap.Size - at.z);

    void Scatter(System.Random rng)
    {
        var nav = map.Nav;
        float[] red = nav.Travel(nav.SpotUnder(map.Spawns[0]), out _), blue = nav.Travel(nav.SpotUnder(map.Spawns[1]), out _);
        var good = new List<Vector3>();
        for (int i = 0; i < nav.Spots.Count; i++)
        {
            var at = nav.Spots[i];
            int x = Mathf.FloorToInt(at.x), y = Mathf.RoundToInt(at.y), z = Mathf.FloorToInt(at.z);
            var under = map.Grid.At(x, y - 1, z);
            if (under == Block.Pad || under == Block.Vent || under == Block.Belt || under == Block.Rail) continue; // nobody can stop there
            if (float.IsInfinity(red[i]) || float.IsInfinity(blue[i]) || !nav.Free(x, z, y, y + 3)) continue;
            if ((at - map.Spawns[0]).magnitude < 7f || (at - map.Spawns[1]).magnitude < 7f) continue;
            good.Add(at);
        }
        for (int i = good.Count - 1; i > 0; i--) { int k = rng.Next(i + 1); var was = good[i]; good[i] = good[k]; good[k] = was; }

        for (float apart = 12f; Places.Count < Pairs * 2 && apart > 2f; apart -= 3f)
            foreach (var at in good)
            {
                if (Places.Count >= Pairs * 2) break;
                var twin = Twin(at);
                if ((at - twin).magnitude < apart || Places.Exists(p => (p.At - at).magnitude < apart || (p.At - twin).magnitude < apart) || Crossed(at)) continue;
                Places.Add(new Place { At = at });
                Places.Add(new Place { At = twin });
            }
    }

    /// <summary>Does anything that moves come through here?</summary>
    bool Crossed(Vector3 at)
    {
        var side = new Vector3(0.5f, 0f, 0.5f);
        foreach (var m in map.Movers) if (m.Solid && m.Passes(at - side, at + side + Vector3.up * SprayRunner.Height, 75f)) return true;
        return false;
    }

    // ---------------------------------------------------------------- every frame

    /// <summary>Everything that has been thrown goes on, and whoever stands at one takes it. Feet of both players.</summary>
    public void Move(float dt, Vector3 red, Vector3 blue)
    {
        foreach (var p in Places)
        {
            p.Wait -= dt;
            if (!p.There) continue;
            float a = Held[0] < Most ? Off(red, p.At) : Grab, b = Held[1] < Most ? Off(blue, p.At) : Grab;
            if (a >= Grab && b >= Grab) continue;
            int who = a <= b ? 0 : 1;
            Held[who]++;
            p.Wait = Back;
            Taken?.Invoke(who, p);
        }
        for (int i = InAir.Count - 1; i >= 0; i--)
        {
            var t = InAir[i];
            bool gone = false;
            for (float left = dt; left > 0f && !gone; left -= Step) gone = Fly(t, Mathf.Min(left, Step), t.Player == 0 ? blue : red, out bool burst) && (!burst || GoOff(t));
            if (gone) InAir.RemoveAt(i);
        }
    }

    /// <summary>How far these feet are from one on the floor, or too far if it's above or below them.</summary>
    static float Off(Vector3 feet, Vector3 at) => feet.y - at.y > 1.4f || at.y - feet.y > SprayRunner.Height ? Grab : new Vector2(feet.x - at.x, feet.z - at.z).magnitude;

    /// <summary>A player throws one, if they have any.</summary>
    public Thrown Throw(int player, Vector3 from, Vector3 way)
    {
        if (Held[player] <= 0) return null;
        Held[player]--;
        var t = Launch(player, from, way);
        InAir.Add(t);
        return t;
    }

    static Thrown Launch(int player, Vector3 from, Vector3 way) => new Thrown { Player = player, At = from, Speed = way.normalized * Speed + Vector3.up * Lift };

    /// <summary>Nothing more will come down: the round is over.</summary>
    public void Stop() => InAir.Clear();

    /// <summary>A little further. True once that's the end of it, and burst if it hit something.</summary>
    bool Fly(Thrown t, float dt, Vector3? rival, out bool burst)
    {
        t.Age += dt;
        t.Speed += Vector3.down * (Fall * dt);
        var way = t.Speed * dt;
        burst = map.Raycast(t.At, way, way.magnitude, out var hit, out _);
        if (burst) { t.At = hit.Point + hit.Normal * 0.3f; return true; } // from just in front of it
        t.At += way;
        if (rival is Vector3 feet && t.At.y > feet.y && t.At.y < feet.y + SprayRunner.Height + 0.2f && new Vector2(t.At.x - feet.x, t.At.z - feet.z).magnitude < SprayRunner.Half + 0.3f) return burst = true;
        bool town = SprayNet.Outside(t.At.x, SprayMap.Size) < SprayNet.Reach && SprayNet.Outside(t.At.z, SprayMap.Size) < SprayNet.Reach;
        if (town && t.At.y < SprayNet.Height(t.At.x, t.At.z)) return burst = true;
        return t.At.y < -1f || t.Age > Life;
    }

    bool GoOff(Thrown t)
    {
        int n = Around(t.At, t.Player, true);
        Burst?.Invoke(t, n);
        return true;
    }

    /// <summary>
    /// Where would one thrown like this go off, and what would that be worth in blocks? The rival's count twice, as they do in the score.
    /// Goes by where everything is right now.
    /// </summary>
    public int Worth(int player, Vector3 from, Vector3 way)
    {
        var t = Launch(player, from, way);
        while (!Fly(t, Step * 2f, null, out bool burst)) { }
        return Around(t.At, player, false);
    }

    /// <summary>All blocks in reach that aren't this player's and have a side that can be seen from here. Painted, or else how much they'd be worth.</summary>
    int Around(Vector3 from, int player, bool paint)
    {
        int sum = Around(null, from, player, paint);
        var reach = Vector3.one * Radius;
        foreach (var m in map.Movers) if (m.Solid && m.Near(from - reach, from + reach)) sum += Around(m, from, player, paint);
        return sum;
    }

    int Around(SprayMover on, Vector3 from, int player, bool paint)
    {
        var grid = on != null ? on.Grid : map.Grid;
        var corner = on != null ? on.At : Vector3.zero;
        Vector3 own = from - corner;
        int sum = 0;
        for (int y = Mathf.FloorToInt(own.y - Radius); y <= Mathf.FloorToInt(own.y + Radius); y++)
            for (int z = Mathf.FloorToInt(own.z - Radius); z <= Mathf.FloorToInt(own.z + Radius); z++)
                for (int x = Mathf.FloorToInt(own.x - Radius); x <= Mathf.FloorToInt(own.x + Radius); x++)
                {
                    var middle = new Vector3(x + 0.5f, y + 0.5f, z + 0.5f);
                    if ((middle - own).sqrMagnitude > Radius * Radius || !grid.Solid(x, y, z)) continue;
                    int index = grid.Index(x, y, z), owner = grid.Owner(index);
                    if (owner == player || !grid.Paintable(index) || !Seen(on, grid, x, y, z, from, middle + corner)) continue;
                    sum += paint || owner < 0 ? 1 : 2;
                    if (paint && grid.Paint(index, player)) Painted?.Invoke(on, index);
                }
        return sum;
    }

    bool Seen(SprayMover on, VoxelGrid grid, int x, int y, int z, Vector3 from, Vector3 middle)
    {
        foreach (var side in Sides)
        {
            Vector3 n = side;
            if (Vector3.Dot(from - middle, n) <= 0.5f || grid.Solid(x + side.x, y + side.y, z + side.z)) continue;
            var way = middle + n * 0.5f - from;
            if (map.Raycast(from, way, way.magnitude + 0.1f, out var hit, out var by) && by == on && hit.X == x && hit.Y == y && hit.Z == z) return true;
        }
        return false;
    }
}
