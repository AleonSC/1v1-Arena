using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The computer's Player 2 in Spray Rush. Legs and eyes work separately: it runs a route to somewhere with
/// plenty left to paint, and sprays whatever it can see on the way. That can be a wall below the roofs: it jumps off, and lets
/// the net throw it back up. It fetches paint bombs and throws them where that's worth it. It doesn't ride what moves, but gets out of the way of trains and off whatever else has picked it up.
/// </summary>
public class SprayBot
{
    readonly SprayMap map;
    readonly VoxelGrid grid;
    readonly SprayNav nav;
    readonly SprayRunner me;
    readonly SprayBombs bombs;
    readonly int player;
    readonly System.Random rng;

    readonly List<int> route = new List<int>(); // spots, starting with the one we set off from
    int leg;             // the spot we're heading for
    float stay, stuckFor, look, rest;
    Vector3 lastFeet, aim;
    int target = -1;     // the block we're about to paint
    int bounced = -1;    // the pad that last threw us up, until we land
    bool airborne;
    float rise, lost;
    readonly bool wary;
    readonly List<(int Spot, Vector3 Way)> ledges = new List<(int, Vector3)>(); // where there's nothing but the net past the edge
    Vector3 dive;        // which way to jump off once we've arrived, zero = not
    Vector3 home;        // where to come down after the net has thrown us
    bool homing;
    float ponder, carried; // until we think about throwing again, and how long we've had a bomb

    public SprayBot(SprayMap map, SprayRunner runner, SprayBombs bombs, int player, int seed)
    {
        this.map = map; grid = map.Grid; nav = map.Nav; me = runner; this.bombs = bombs; this.player = player;
        rng = new System.Random(seed);
        wary = rng.NextDouble() < Bot.BySkill(0.3f, 1f);
        for (int i = 0; i < nav.Spots.Count; i++)
            foreach (var way in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            {
                var s = nav.Spots[i] + way;
                if (nav.Free(Mathf.FloorToInt(s.x), Mathf.FloorToInt(s.z), 1, Mathf.RoundToInt(s.y) + 1)) ledges.Add((i, way));
            }
    }

    void NewRoute() { route.Clear(); leg = 0; dive = Vector3.zero; }

    float Rand(float min, float max) => min + (float)rng.NextDouble() * (max - min);

    public FpsInput Think(Vector3 eye, float yaw, float pitch, float dt)
    {
        var input = new FpsInput();
        var wish = Legs(ref input, dt);
        float s = Mathf.Sin(yaw * Mathf.Deg2Rad), c = Mathf.Cos(yaw * Mathf.Deg2Rad);
        input.Move = Vector2.ClampMagnitude(new Vector2(c * wish.x - s * wish.z, s * wish.x + c * wish.z), 1f);
        Eyes(ref input, eye, yaw, pitch, wish, dt);
        input.Aim = Throws(eye, Forward(yaw + input.Look.x, pitch + input.Look.y), dt);
        return input;
    }

    /// <summary>Is this the moment for a bomb? The longer we've had it, the less we ask of it.</summary>
    bool Throws(Vector3 eye, Vector3 facing, float dt)
    {
        if (bombs.Held[player] == 0) { carried = 0f; ponder = Bot.BySkill(0.8f, 0.3f); return false; }
        carried += dt;
        ponder -= dt;
        if (ponder > 0f) return false;
        ponder = Bot.BySkill(0.5f, 0.2f);
        if (bombs.Worth(player, eye, facing) < Mathf.Max(8f, Bot.BySkill(16f, 34f) - carried * 3f)) return false;
        ponder = Rand(0.8f, 1.6f);
        return true;
    }

    // ---------------------------------------------------------------- legs

    /// <summary>Follow the route. Returns the way to push, in world directions.</summary>
    Vector3 Legs(ref FpsInput input, float dt)
    {
        if (me.Thrown) return Home();
        homing = false;
        if (me.Grounded && (me.On != null || nav.SpotUnder(me.Feet) < 0)) return Lost(ref input, dt);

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
            stuckFor = moving || leg >= route.Count && dive == Vector3.zero ? 0f : stuckFor + dt; // standing still is fine once we've arrived
            if (stuckFor > 0.8f) { stuckFor = 0f; NewRoute(); input.Jump = input.JumpHeld = true; }
        }

        if (route.Count == 0 || leg >= route.Count)
        {
            if (dive != Vector3.zero) // off we go, and then down the middle of the street
            {
                var over = Flat(nav.Spots[route[route.Count - 1]] - me.Feet);
                if (!me.Grounded) return Vector3.ClampMagnitude(over + dive * 2f, 1f);
                return (dive + (over - dive * Vector3.Dot(over, dive)) * 2f).normalized; // straight, not to catch on what's beside us
            }

            // Arrived: empty the can here for a while, then find somewhere better.
            stay -= dt;
            if (here >= 0 && (thrown || stay <= 0f || target < 0 || route.Count == 0)) Plan(here);
            if (leg >= route.Count) return Vector3.zero;
        }
        return Leg(ref input);
    }

    /// <summary>On something that moves, or out past the town: back to where we know our way.</summary>
    Vector3 Lost(ref FpsInput input, float dt)
    {
        if (route.Count > 0 || lost <= 0f)
        {
            NewRoute();
            home = nav.Spots[0];
            float nearest = float.MaxValue;
            foreach (var spot in nav.Spots)
            {
                var way = spot - me.Feet;
                float far = Flat(way).magnitude + (way.y > 1f ? 20f : Mathf.Abs(way.y) * 0.3f);
                if (far > 2f && far < nearest) { nearest = far; home = spot; }
            }
            lost = 1.5f;
        }
        lost -= dt;
        airborne = true; // so that we make a new plan once we're down
        if (lost < 0.8f) input.Jump = input.JumpHeld = true;
        return Flat(home - me.Feet).normalized;
    }

    /// <summary>Is something fast about to come through here?</summary>
    bool Danger(Vector3 spot)
    {
        const float soon = 1.1f;
        foreach (var m in map.Movers)
        {
            if (!m.Solid || Mathf.Abs(m.Speed.x) + Mathf.Abs(m.Speed.z) < 7f) continue;
            var side = new Vector3(0.8f, 0f, 0.8f);
            for (float t = 0f; t <= soon; t += 0.2f)
                if (m.Near(spot - side - m.Speed * t, spot + side + Vector3.up * SprayRunner.Height - m.Speed * t)) return true;
        }
        return false;
    }

    Vector3 Leg(ref FpsInput input)
    {
        Vector3 from = nav.Spots[route[leg - 1]], to = nav.Spots[route[leg]], left = Flat(to - me.Feet);
        var move = SprayNav.Move.Walk;
        foreach (var e in nav.Edges[route[leg - 1]]) if (e.To == route[leg]) { move = e.Move; break; }
        if (me.Grounded && wary && Danger(to) && !Danger(me.Feet)) { stuckFor = 0f; return Vector3.zero; } // let it pass
        if (move == SprayNav.Move.Walk) return left.normalized;
        if (move == SprayNav.Move.Pad && me.Grounded) { stuckFor = 0f; return Vector3.ClampMagnitude(Flat(from - me.Feet) * 2f, 1f); } // a vent: wait for the puff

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
        // Or a wall below, if that's worth the trip down and back up.
        var off = Vector3.zero;
        for (int i = Mathf.RoundToInt(Bot.BySkill(2f, 16f)); i > 0 && ledges.Count > 0; i--)
        {
            var (spot, way) = ledges[rng.Next(ledges.Count)];
            if (float.IsInfinity(time[spot])) continue;
            float score = WorthBelow(nav.Spots[spot] + way * 2f) / (time[spot] + DiveTime);
            if (score > bestScore) { bestScore = score; best = spot; off = way; }
        }
        // Or a paint bomb, if we can carry another.
        if (bombs.Held[player] < SprayBombs.Most)
            foreach (var bomb in bombs.Places)
            {
                int spot = bomb.There ? nav.SpotUnder(bomb.At) : -1;
                if (spot < 0 || spot == here || float.IsInfinity(time[spot])) continue;
                float score = (WorthAt(bomb.At) + Bot.BySkill(5f, 50f)) / (time[spot] + 2f);
                if (score > bestScore) { bestScore = score; best = spot; off = Vector3.zero; }
            }
        for (int at = best; at >= 0; at = cameFrom[at]) route.Insert(0, at);
        leg = 1;
        dive = off;
    }

    const float DiveTime = 6f; // more than it takes, as it paints less on the way than it would up on the roofs

    /// <summary>On the way up from the net: over to a good place to land.</summary>
    Vector3 Home()
    {
        bool again = me.Velocity.y > rise + 5f;
        rise = me.Velocity.y;
        if (!homing || again)
        {
            // If we didn't mean to come down here, don't trust the move that did it again.
            if (dive == Vector3.zero && leg > 0 && leg < route.Count) { int to = route[leg]; nav.Edges[route[leg - 1]].RemoveAll(e => e.To == to); }
            NewRoute();
            stay = 0f;
            bounced = -1;
            airborne = false;
            homing = true;
            home = WayUp();
        }
        return Vector3.ClampMagnitude(Flat(home - me.Feet) * (3.5f / SprayRunner.RunSpeed), 1f);
    }

    /// <summary>Somewhere to land that the net throws us to from here, with plenty to paint. If there's something overhead: out from under it.</summary>
    Vector3 WayUp()
    {
        const int high = 12;
        int x = Mathf.FloorToInt(me.Feet.x), z = Mathf.FloorToInt(me.Feet.z), n = nav.Spots.Count;
        Vector3 best = new Vector3(SprayMap.Size * 0.5f, 0f, SprayMap.Size * 0.5f);
        float bestScore = float.MinValue;
        if (!nav.Free(x, z, 1, high + 1))
        {
            for (int dz = -4; dz <= 4; dz++)
                for (int dx = -4; dx <= 4; dx++)
                    if (nav.Free(x + dx, z + dz, 1, high + 1) && -(dx * dx + dz * dz) > bestScore) { bestScore = -(dx * dx + dz * dz); best = new Vector3(x + dx + 0.5f, 0f, z + dz + 0.5f); }
            return best;
        }
        int looked = 0, enough = Mathf.RoundToInt(Bot.BySkill(3f, 16f)), from = rng.Next(n);
        for (int i = 0; i < n && looked < enough; i++)
        {
            var spot = nav.Spots[(int)((from + i * 7919L) % n)]; // all over the place, but every one of them once
            int y = Mathf.RoundToInt(spot.y), sx = Mathf.FloorToInt(spot.x), sz = Mathf.FloorToInt(spot.z);
            float far = Flat(spot - me.Feet).magnitude;
            if (y > high - 2 || far > 11f - y * 0.5f || !nav.Free(sx, sz, y, high + 1) || !nav.ClearArc(x, z, sx, sz, y + 1, high + 1)) continue;
            looked++;
            float score = WorthAt(spot) - far * 2f;
            if (score > bestScore) { bestScore = score; best = spot; }
        }
        return best;
    }

    /// <summary>What there is to paint on the walls on the way down here.</summary>
    float WorthBelow(Vector3 spot)
    {
        float worth = 0f;
        int x = Mathf.FloorToInt(spot.x), z = Mathf.FloorToInt(spot.z);
        for (int y = Mathf.RoundToInt(spot.y); y >= 0; y--) worth += WorthOf(x, y, z);
        return worth;
    }

    /// <summary>Blocks near a spot that aren't ours yet. A good bot counts the rival's as double, which they are.</summary>
    float WorthAt(Vector3 spot)
    {
        float worth = 0f;
        int x = Mathf.FloorToInt(spot.x), y = Mathf.FloorToInt(spot.y), z = Mathf.FloorToInt(spot.z);
        for (int dy = -2; dy <= 4; dy++) worth += WorthOf(x, y + dy, z);
        return worth;
    }

    /// <summary>One layer of that.</summary>
    float WorthOf(int x, int y, int z)
    {
        float worth = 0f;
        for (int dz = -4; dz <= 4; dz++)
            for (int dx = -4; dx <= 4; dx++)
            {
                if (!grid.Solid(x + dx, y, z + dz) || !Bare(x + dx, y, z + dz)) continue;
                int index = grid.Index(x + dx, y, z + dz), owner = grid.Owner(index);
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
