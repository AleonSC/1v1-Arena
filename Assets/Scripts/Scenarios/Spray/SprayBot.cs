using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The computer's Player 2 in Spray Rush. Legs and eyes work separately: it runs a route to somewhere with
/// plenty left to paint, and sprays whatever it can see on the way.
/// </summary>
public class SprayBot
{
    readonly SprayMap map;
    readonly VoxelGrid grid;
    readonly SprayNav nav;
    readonly SprayRunner me;
    readonly int player;
    readonly System.Random rng;

    readonly List<int> route = new List<int>(); // spots, starting with the one we set off from
    int leg;             // the spot we're heading for
    float stay, stuckFor, look, rest;
    Vector3 lastFeet, aim;
    int target = -1;     // the block we're about to paint
    int bounced = -1;    // the pad that last threw us up, until we land
    bool airborne;
    float rise;

    public SprayBot(SprayMap map, SprayRunner runner, int player, int seed)
    {
        this.map = map; grid = map.Grid; nav = map.Nav; me = runner; this.player = player;
        rng = new System.Random(seed);
    }

    /// <summary>Fell off: forget the route, and don't trust the move that did it again.</summary>
    public void Lost()
    {
        if (leg > 0 && leg < route.Count) { int to = route[leg]; nav.Edges[route[leg - 1]].RemoveAll(e => e.To == to); }
        NewRoute();
        stay = 0f;
        target = bounced = -1;
    }

    void NewRoute() { route.Clear(); leg = 0; }

    float Rand(float min, float max) => min + (float)rng.NextDouble() * (max - min);

    public FpsInput Think(Vector3 eye, float yaw, float pitch, float dt)
    {
        var input = new FpsInput();
        var wish = Legs(ref input, dt);
        float s = Mathf.Sin(yaw * Mathf.Deg2Rad), c = Mathf.Cos(yaw * Mathf.Deg2Rad);
        input.Move = Vector2.ClampMagnitude(new Vector2(c * wish.x - s * wish.z, s * wish.x + c * wish.z), 1f);
        Eyes(ref input, eye, yaw, pitch, wish, dt);
        return input;
    }

    // ---------------------------------------------------------------- legs

    /// <summary>Follow the route. Returns the way to push, in world directions.</summary>
    Vector3 Legs(ref FpsInput input, float dt)
    {
        // A pad never lets us stand on it, so being thrown up counts as being there.
        bool thrown = !me.Grounded && me.Velocity.y > SprayRunner.JumpSpeed + 2f && rise < me.Velocity.y;
        rise = me.Velocity.y;
        int here = me.Grounded || thrown ? nav.SpotUnder(me.Feet) : -1;
        if (me.Grounded) bounced = -1;
        else if (thrown)
        {
            if (here == bounced) NewRoute(); // came straight back down on it: go another way
            bounced = here;
        }
        if (here >= 0)
        {
            int at = route.Count > 0 ? route.IndexOf(here, Mathf.Max(0, leg - 1)) : -1;
            if (at >= 0) leg = at + 1;
            else if (airborne || thrown) NewRoute(); // came down somewhere else
            airborne = false;
        }
        else if (!me.Grounded) airborne = true;

        if (me.Grounded)
        {
            bool moving = Flat(me.Feet - lastFeet).magnitude > 1.5f * dt;
            lastFeet = me.Feet;
            stuckFor = moving || leg >= route.Count ? 0f : stuckFor + dt; // standing still is fine once we've arrived
            if (stuckFor > 0.8f) { stuckFor = 0f; NewRoute(); input.Jump = input.JumpHeld = true; }
        }

        if (route.Count == 0 || leg >= route.Count)
        {
            // Arrived: empty the can here for a while, then find somewhere better.
            stay -= dt;
            if (here >= 0 && (thrown || stay <= 0f || target < 0 || route.Count == 0)) Plan(here);
            if (leg >= route.Count) return Vector3.zero;
        }
        return Leg(ref input);
    }

    Vector3 Leg(ref FpsInput input)
    {
        Vector3 from = nav.Spots[route[leg - 1]], to = nav.Spots[route[leg]], left = Flat(to - me.Feet);
        var move = SprayNav.Move.Walk;
        foreach (var e in nav.Edges[route[leg - 1]]) if (e.To == route[leg]) { move = e.Move; break; }
        if (move == SprayNav.Move.Walk) return left.normalized;

        var dir = Flat(to - from).normalized;
        if (!me.Grounded)
        {
            // In the air: push into a ledge we still have to climb, otherwise ease onto the landing spot.
            input.JumpHeld = move == SprayNav.Move.Jump && (to.y > from.y || Flat(to - from).magnitude > 3.5f);
            if (move == SprayNav.Move.Jump && to.y > from.y && me.Feet.y < to.y) return dir;
            return Vector3.ClampMagnitude(left * (3.5f / SprayRunner.RunSpeed), 1f);
        }
        if (move != SprayNav.Move.Jump) return left.sqrMagnitude > 0.01f ? left.normalized : Vector3.zero;

        // Line up with the middle of the lane, run at it, and take off from the very edge.
        var off = Flat(me.Feet - from);
        float along = Vector3.Dot(off, dir);
        var astray = off - dir * along;
        bool step = Flat(to - from).magnitude < 1.5f; // straight up the block in front
        if (astray.magnitude > 0.25f && along < 0.45f) return (-astray - dir * Mathf.Max(0f, along)).normalized;
        if (step || along > 0.5f) input.Jump = input.JumpHeld = true;
        return (dir - astray * 2f).normalized;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

    /// <summary>Pick the place with the most to paint for the time it takes to get there.</summary>
    void Plan(int here)
    {
        NewRoute();
        stay = Rand(0.6f, 2.2f);
        var time = nav.Travel(here, out var cameFrom);
        int best = -1;
        float bestScore = 0f;
        for (int i = Mathf.RoundToInt(Bot.BySkill(8f, 50f)); i > 0; i--)
        {
            int spot = rng.Next(nav.Spots.Count);
            if (float.IsInfinity(time[spot]) || spot == here) continue;
            float score = WorthAt(nav.Spots[spot]) / (time[spot] + 2f);
            if (score > bestScore) { bestScore = score; best = spot; }
        }
        for (int at = best; at >= 0; at = cameFrom[at]) route.Insert(0, at);
        leg = 1;
    }

    /// <summary>Blocks near a spot that aren't ours yet. A good bot counts the rival's as double, which they are.</summary>
    float WorthAt(Vector3 spot)
    {
        float worth = 0f;
        int x = Mathf.FloorToInt(spot.x), y = Mathf.FloorToInt(spot.y), z = Mathf.FloorToInt(spot.z);
        for (int dy = -2; dy <= 4; dy++)
            for (int dz = -4; dz <= 4; dz++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    if (!grid.Solid(x + dx, y + dy, z + dz) || !Bare(x + dx, y + dy, z + dz)) continue;
                    int index = grid.Index(x + dx, y + dy, z + dz), owner = grid.Owner(index);
                    if (owner != player && grid.Paintable(index)) worth += owner < 0 ? 1f : Bot.BySkill(1f, 2f);
                }
        return worth;
    }

    /// <summary>Has at least one side showing.</summary>
    bool Bare(int x, int y, int z) =>
        !grid.Solid(x, y + 1, z) || !grid.Solid(x + 1, y, z) || !grid.Solid(x - 1, y, z) || !grid.Solid(x, y, z + 1) || !grid.Solid(x, y, z - 1) || !grid.Solid(x, y - 1, z);

    // ---------------------------------------------------------------- eyes

    void Eyes(ref FpsInput input, Vector3 eye, float yaw, float pitch, Vector3 wish, float dt)
    {
        look -= dt;
        rest -= dt;
        if (target >= 0 && grid.Owner(target) == player) { target = -1; rest = Rand(0.5f, 1.3f) * Bot.BySkill(0.34f, 0.05f); }
        if (rest <= 0f && look <= 0f)
        {
            look = 0.15f;
            target = FindTarget(eye, Forward(yaw, pitch), out aim);
        }

        // Nothing to paint: look where we're going.
        var to = target >= 0 ? aim - eye : wish.sqrMagnitude > 0.1f ? wish + Vector3.down * 0.4f : Forward(yaw, -10f);
        float yawErr = Mathf.DeltaAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
        float pitchErr = Mathf.Atan2(to.y, Flat(to).magnitude) * Mathf.Rad2Deg - pitch;
        float turn = Bot.BySkill(170f, 560f) * dt, ease = 1f - Mathf.Exp(-Bot.BySkill(9f, 24f) * dt);
        input.Look = new Vector2(Mathf.Clamp(yawErr * ease, -turn, turn), Mathf.Clamp(pitchErr * ease, -turn, turn));
        input.Fire = target >= 0 && Mathf.Abs(yawErr) + Mathf.Abs(pitchErr) < 14f;
    }

    static Vector3 Forward(float yaw, float pitch)
    {
        float y = yaw * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(y) * Mathf.Cos(p), Mathf.Sin(p), Mathf.Cos(y) * Mathf.Cos(p));
    }

    readonly List<(float cost, int index, Vector3 point)> seen = new List<(float, int, Vector3)>();

    /// <summary>The handiest block in reach that isn't ours: little turning, close by, in plain sight.</summary>
    int FindTarget(Vector3 eye, Vector3 facing, out Vector3 point)
    {
        const int reach = 5;
        seen.Clear();
        int ex = Mathf.FloorToInt(eye.x), ey = Mathf.FloorToInt(eye.y), ez = Mathf.FloorToInt(eye.z);
        for (int y = ey - reach; y <= ey + reach; y++)
            for (int z = ez - reach; z <= ez + reach; z++)
                for (int x = ex - reach; x <= ex + reach; x++)
                {
                    if (!grid.Solid(x, y, z)) continue;
                    int index = grid.Index(x, y, z), owner = grid.Owner(index);
                    if (owner == player || !grid.Paintable(index)) continue;
                    // The middle of the side that faces us most squarely.
                    Vector3 mid = new Vector3(x + 0.5f, y + 0.5f, z + 0.5f), d = eye - mid, face = Vector3.zero;
                    float most = 0.5f;
                    for (int axis = 0; axis < 3; axis++)
                    {
                        if (Mathf.Abs(d[axis]) <= most) continue;
                        var n = Vector3.zero;
                        n[axis] = Mathf.Sign(d[axis]);
                        if (grid.Solid(x + (int)n.x, y + (int)n.y, z + (int)n.z)) continue;
                        most = Mathf.Abs(d[axis]);
                        face = n;
                    }
                    if (face == Vector3.zero) continue;
                    var at = mid + face * 0.5f;
                    float dist = (at - eye).magnitude;
                    if (dist > SprayPlayer.Range - 0.5f) continue;
                    float cost = Vector3.Angle(facing, at - eye) + dist * 4f + Rand(0f, Bot.BySkill(40f, 6f)) - (owner >= 0 ? Bot.BySkill(0f, 25f) : 0f);
                    seen.Add((cost, index, at));
                }
        seen.Sort((a, b) => a.cost.CompareTo(b.cost));
        for (int i = 0; i < Mathf.Min(8, seen.Count); i++)
        {
            point = seen[i].point;
            if (grid.Raycast(eye, point - eye, SprayPlayer.Range, out var hit) && hit.Index == seen[i].index) return hit.Index;
        }
        point = Vector3.zero;
        return -1;
    }
}
