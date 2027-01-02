using System;
using UnityEngine;

/// <summary>
/// A piece of a Spray Rush map that moves: a carriage, a container on its hook, a gondola. It has blocks of its own, to stand on and to
/// paint like all the others, and goes where the clock says. It never turns, unless it's only there to be looked at.
/// SprayRunner is carried and pushed by it, and SprayRush gives it a VoxelView.
/// </summary>
public sealed class SprayMover
{
    public readonly VoxelGrid Grid;
    /// <summary>False: only for show.</summary>
    public readonly bool Solid;
    /// <summary>Where its low corner is, and where that was a frame ago.</summary>
    public Vector3 At { get; private set; }
    public Vector3 Was { get; private set; }
    public Vector3 Moved => At - Was;
    /// <summary>In blocks per second.</summary>
    public Vector3 Speed { get; private set; }
    /// <summary>For show: how far it has turned round its middle, in degrees round the z axis.</summary>
    public float Turned { get; private set; }

    const float Far = 5f; // more than that in a frame, and it's back at the start of its way
    readonly Func<float, Vector3> way;
    readonly Func<float, float> turn;

    /// <summary>way: where its low corner is at a time. turn: only for what isn't solid.</summary>
    public SprayMover(VoxelGrid grid, Func<float, Vector3> way, Func<float, float> turn = null)
    {
        Grid = grid; this.way = way; this.turn = turn;
        Solid = turn == null;
        Move(0f, 0f);
    }

    /// <summary>The same thing on the other side of the map, for the other player.</summary>
    public SprayMover Twin()
    {
        var g = new VoxelGrid(Grid.W, Grid.H, Grid.D);
        for (int y = 0; y < g.H; y++)
            for (int z = 0; z < g.D; z++)
                for (int x = 0; x < g.W; x++) g.Set(g.W - 1 - x, y, g.D - 1 - z, Grid.At(x, y, z));
        Func<float, float> back = null;
        if (turn != null) back = time => -turn(time);
        return new SprayMover(g, time => { var at = way(time); return new Vector3(SprayMap.Size - at.x - g.W, at.y, SprayMap.Size - at.z - g.D); }, back);
    }

    /// <summary>Go to where it is at this time.</summary>
    public void Move(float time, float dt)
    {
        Was = At;
        At = way(time);
        if (dt <= 0f || (At - Was).sqrMagnitude > Far * Far) Was = At; // as fast as before, though
        else Speed = (At - Was) / dt;
        if (turn != null) Turned = turn(time);
    }

    /// <summary>Is it ever in this box, in the first so many seconds?</summary>
    public bool Passes(Vector3 min, Vector3 max, float seconds)
    {
        for (float t = 0f; t < seconds; t += 0.05f) if (Near(way(t), min, max)) return true;
        return false;
    }

    /// <summary>Whether it could be of any interest to something in this box.</summary>
    public bool Near(Vector3 min, Vector3 max) => Near(At, min, max);

    bool Near(Vector3 at, Vector3 min, Vector3 max) =>
        max.x > at.x && max.y > at.y && max.z > at.z && min.x < at.x + Grid.W && min.y < at.y + Grid.H && min.z < at.z + Grid.D;
}
