using System;
using UnityEngine;

/// <summary>
/// Parkour movement through a SprayMap: run, jump, catch ledges, run along walls, kick off them, bounce on pads and in the net (SprayNet),
/// ride what moves (SprayMover) and get out of its way. Pure movement — SprayPlayer adds the camera, model and sounds, and SprayBot steers one of these too.
/// </summary>
public class SprayRunner
{
    [Flags] public enum Did { Nothing = 0, Jump = 1, Land = 2, WallKick = 4, Bounce = 8, Vault = 16, WallRun = 32, Net = 64, Knock = 128, Puff = 256 }

    public const float Half = 0.3f, Height = 1.7f, RunSpeed = 8f, JumpSpeed = 9.2f, Gravity = 24f, PadSpeed = 17.5f, VentSpeed = 26.5f;
    /// <summary>Highest ledge above the feet that can be pulled up onto.</summary>
    public const float VaultReach = 1.35f;
    const float GroundAccel = 80f, AirAccel = 26f, MaxFall = 28f, VaultSpeed = 8f, StepTime = 1f / 90f;
    const float WallRunTime = 1.1f, WallRunSpeed = 9f, KickUp = 9f, KickOut = 6.5f, ClimbUp = 8.6f, WallGap = 0.12f;
    const float KnockFrom = 7f, KnockUp = 9f, KnockOut = 7f; // what goes faster than that throws you off your feet

    /// <summary>Middle of the feet.</summary>
    public Vector3 Feet;
    /// <summary>Compared to what we stand on, if that moves.</summary>
    public Vector3 Velocity;
    /// <summary>What we stand on or pull ourselves up by, if it's something that moves.</summary>
    public SprayMover On { get; private set; }
    public bool Grounded { get; private set; }
    public bool WallRunning { get; private set; }
    /// <summary>Points away from the wall being run along.</summary>
    public Vector3 WallNormal { get; private set; }
    public bool Vaulting => vaultLeft > 0f;
    /// <summary>The net threw us up, and we haven't landed on anything since.</summary>
    public bool Thrown { get; private set; }
    /// <summary>How fast the last landing was.</summary>
    public float Impact { get; private set; }
    public float PlanarSpeed => new Vector2(Velocity.x, Velocity.z).magnitude;

    readonly SprayMap map;
    static readonly Vector3[] WallNormals = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
    int wallsKicked, wallsRun; // bit per wall direction; each can be used once until we land or use another
    float jumpWanted, coyote, wallLeft, vaultLeft, vaultTop, spare, push; // push: how hard the net does, while we're in it
    bool rising; // from a jump, so letting go of the button cuts it short
    Vector3 vaultDir;
    Vector3 ground;      // how fast what we stand on goes
    float knocked;       // how long until the next knock

    public SprayRunner(SprayMap map, Vector3 feet) { this.map = map; Place(feet); }

    public void Place(Vector3 feet)
    {
        Feet = feet;
        Velocity = ground = Vector3.zero;
        On = null;
        Grounded = WallRunning = rising = false;
        jumpWanted = coyote = wallLeft = vaultLeft = push = 0f;
        Thrown = false;
        wallsKicked = wallsRun = 0;
    }

    /// <summary>
    /// Advance by dt in small fixed steps, so the parkour feels the same at any frame rate. What moves has gone its way for this
    /// frame already (SprayMap.Move).
    /// </summary>
    public Did Step(FpsInput input, float yaw, float dt)
    {
        if (input.Jump) jumpWanted = 0.13f;
        float s = Mathf.Sin(yaw * Mathf.Deg2Rad), c = Mathf.Cos(yaw * Mathf.Deg2Rad);
        var move = Vector2.ClampMagnitude(input.Move, 1f);
        var wish = new Vector3(c * move.x + s * move.y, 0f, c * move.y - s * move.x);
        var did = Carry(dt);
        for (spare = Mathf.Min(spare + dt, 0.1f); spare >= StepTime; spare -= StepTime) did |= Step(wish, input.JumpHeld);
        return did;
    }

    // ---------------------------------------------------------------- what moves

    /// <summary>Go along with what we stand on, and get pushed by everything else that has moved in the last frame.</summary>
    Did Carry(float dt)
    {
        knocked -= dt;
        var before = Feet;
        var did = Did.Nothing;
        if (On != null)
        {
            // Out past the town it slips away from under us.
            var way = On.Moved;
            for (int axis = 0; axis < 3; axis += 2)
                if (dt > 0f) way[axis] = SprayNet.Fence(way[axis] / dt, Feet[axis], Mathf.Abs(way[axis] / dt)) * dt;
            Shift(way);
            ground = On.Speed;
        }
        foreach (var m in map.Movers)
        {
            if (!m.Solid || m.Moved == Vector3.zero) continue;
            // From where it is, we're the one that has moved.
            Vector3 at = before - m.Was, past = Feet - before - m.Moved, end = at, side = new Vector3(Half, 0f, Half);
            if (past.sqrMagnitude < 1e-10f || !m.Near(Vector3.Min(at, at + past) + m.At - side, Vector3.Max(at, at + past) + m.At + side + Vector3.up * Height)) continue;
            bool hit = m.Grid.Slide(ref end, 1, past.y, Half, Height) | m.Grid.Slide(ref end, 0, past.x, Half, Height) | m.Grid.Slide(ref end, 2, past.z, Half, Height);
            if (!hit) continue;
            var push = end - at - past;
            Shift(push);
            for (int axis = 0; axis < 3; axis++)
                if (Mathf.Abs(push[axis]) > 1e-4f && (Velocity[axis] - m.Speed[axis]) * push[axis] < 0f && m != On) Velocity[axis] = m.Speed[axis];
            if (push.y > 1e-4f && m != On && !Vaulting && Velocity.y <= m.Speed.y) // it came up under our feet
            {
                if (!Grounded) { Impact = 0f; did |= Did.Land; }
                Velocity = new Vector3(Velocity.x + ground.x - m.Speed.x, 0f, Velocity.z + ground.z - m.Speed.z);
                On = m;
                ground = m.Speed;
                Grounded = true;
                WallRunning = Thrown = false;
                wallsKicked = wallsRun = 0;
            }
            if (knocked > 0f || m == On || Mathf.Abs(push.x) + Mathf.Abs(push.z) < 1e-4f || new Vector2(m.Speed.x, m.Speed.z).magnitude < KnockFrom) continue;

            // Run over: up, and off to the side we're on.
            knocked = 0.5f;
            bool alongX = Mathf.Abs(m.Speed.x) > Mathf.Abs(m.Speed.z);
            int off = alongX ? 2 : 0;
            float middle = m.At[off] + (alongX ? m.Grid.D : m.Grid.W) * 0.5f;
            Velocity = m.Speed + Vector3.up * KnockUp;
            Velocity[off] += Feet[off] < middle ? -KnockOut : KnockOut;
            On = null;
            ground = Vector3.zero;
            Grounded = WallRunning = rising = false;
            coyote = vaultLeft = 0f;
            did |= Did.Knock;
        }
        if (map.Blocked(Feet, Half, Height)) Squeeze();
        return did;
    }

    /// <summary>Pushed along, as far as there's room.</summary>
    void Shift(Vector3 way)
    {
        map.Grid.Slide(ref Feet, 1, way.y, Half, Height);
        map.Grid.Slide(ref Feet, 0, way.x, Half, Height);
        map.Grid.Slide(ref Feet, 2, way.z, Half, Height);
    }

    /// <summary>Caught between two things: out to the nearest place there's room.</summary>
    void Squeeze()
    {
        for (float far = 0.1f; far < 6f; far += 0.1f)
            foreach (var way in new[] { Vector3.up, Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            {
                if (way.y > 0f && far > 1.5f || map.Blocked(Feet + way * far, Half, Height)) continue;
                Feet += way * far;
                return;
            }
    }

    /// <summary>What we stood on doesn't hold us any more: keep its speed.</summary>
    void Leave()
    {
        Velocity += new Vector3(ground.x, Mathf.Max(0f, ground.y), ground.z);
        ground = Vector3.zero;
        On = null;
    }

    // ---------------------------------------------------------------- one step

    Did Step(Vector3 wish, bool jumpHeld)
    {
        const float dt = StepTime;
        var did = Did.Nothing;
        coyote = Grounded ? 0.1f : coyote - dt;
        var planar = new Vector3(Velocity.x, 0, Velocity.z);
        if (Feet.y < SprayNet.Height(Feet.x, Feet.z)) return InNet(wish, planar, dt);

        if (vaultLeft > 0f)
        {
            // Pulling up: straight up the wall until the feet clear the ledge, then on at full speed.
            vaultLeft -= dt;
            Velocity = vaultDir * 2f + Vector3.up * VaultSpeed;
            if (Feet.y > vaultTop + (On != null ? On.At.y : 0f) + 0.02f)
            {
                vaultLeft = 0f;
                Velocity = vaultDir * RunSpeed * 0.9f + Vector3.up * 0.5f;
                Leave();
            }
            return did | Slide(dt);
        }
        if (!Grounded && On != null) { Leave(); planar = new Vector3(Velocity.x, 0, Velocity.z); }

        int wall = Grounded ? -1 : TouchedWall(wish.sqrMagnitude > 0.05f ? wish : planar);
        if (jumpWanted > 0f)
        {
            jumpWanted -= dt;
            if (coyote > 0f)
            {
                jumpWanted = coyote = 0f;
                Velocity.y = 0f;
                Leave();
                planar = new Vector3(Velocity.x, 0, Velocity.z);
                Velocity.y += JumpSpeed;
                Grounded = false;
                rising = true;
                did |= Did.Jump;
            }
            else if (wall >= 0 && (wallsKicked & 1 << wall) == 0)
            {
                // Pushing into the wall climbs it; otherwise kick away from it. Speed along it is kept, and so is flying up faster than that.
                var n = WallNormals[wall];
                bool climb = Vector3.Dot(wish, n) < -0.75f;
                planar -= n * Vector3.Dot(planar, n);
                planar += n * (climb ? 0f : KickOut);
                Velocity = planar + Vector3.up * Mathf.Max(Velocity.y, climb ? ClimbUp : KickUp);
                wallsKicked = wallsRun = 1 << wall;
                jumpWanted = 0f;
                WallRunning = rising = false;
                did |= Did.WallKick;
            }
        }

        // Ledges are caught on their own when moving into them in the air.
        if (!Grounded && wall >= 0 && TryVault(wish, -WallNormals[wall])) return did | Did.Vault;

        // Speed: snappy on the ground, looser in the air. With no input in the air, momentum carries.
        float accel = Grounded ? GroundAccel : wish.sqrMagnitude > 0.01f ? AirAccel : 4f;
        planar = Vector3.MoveTowards(planar, wish * RunSpeed, accel * dt);

        bool wasRunning = WallRunning;
        WallRunning = CanWallRun(wall, wish, planar);
        if (WallRunning)
        {
            var n = WallNormals[wall];
            if (!wasRunning)
            {
                wallsRun = 1 << wall;
                wallLeft = WallRunTime;
                WallNormal = n;
                Velocity.y = Mathf.Max(Velocity.y, 1.2f);
                did |= Did.WallRun;
            }
            wallLeft -= dt;
            var along = (planar - n * Vector3.Dot(planar, n)).normalized;
            planar = along * Mathf.MoveTowards(Vector3.Dot(planar, along), WallRunSpeed, 20f * dt) - n;
        }
        Velocity.x = SprayNet.Fence(planar.x, Feet.x, RunSpeed); Velocity.z = SprayNet.Fence(planar.z, Feet.z, RunSpeed);

        float pull = WallRunning ? Velocity.y > 0f ? 0.7f : 0.16f : rising && !jumpHeld && Velocity.y > 0f ? 2.4f : 1f;
        if (Velocity.y <= 0f) rising = false;
        Velocity.y = Mathf.Max(Velocity.y - Gravity * pull * dt, -MaxFall);
        return did | Slide(dt);
    }

    /// <summary>In the net: it gives way, and then throws us up, however hard we came down.</summary>
    Did InNet(Vector3 wish, Vector3 planar, float dt)
    {
        var did = Did.Nothing;
        if (push <= 0f)
        {
            Leave();
            push = Mathf.Max(SprayNet.Push, Velocity.y * Velocity.y / (2f * SprayNet.Give));
            Grounded = WallRunning = rising = false;
            Thrown = true;
            coyote = vaultLeft = 0f;
            wallsKicked = wallsRun = 0;
            did = Did.Net;
        }
        planar = Vector3.MoveTowards(planar, wish * RunSpeed, AirAccel * dt);
        Velocity = new Vector3(SprayNet.Fence(planar.x, Feet.x, RunSpeed), Velocity.y + push * dt, SprayNet.Fence(planar.z, Feet.z, RunSpeed));
        did |= Slide(dt);
        if (Feet.y < SprayNet.Height(Feet.x, Feet.z)) return did;
        push = 0f;
        Velocity += new Vector3(SprayNet.Back(Feet.x), 0f, SprayNet.Back(Feet.z));
        Velocity.y = SprayNet.Throw;
        return did;
    }

    Did Slide(float dt)
    {
        var did = Did.Nothing;
        bool was = Grounded;
        float falling = Velocity.y;
        bool stopped = map.Slide(ref Feet, 1, Velocity.y * dt, Half, Height, out var by);
        Grounded = stopped && falling <= 0f;
        if (stopped) Velocity.y = falling > 0f && Thrown && Around(dt) ? falling + Gravity * dt : 0f;
        if (map.Slide(ref Feet, 0, Velocity.x * dt, Half, Height)) Velocity.x = 0f;
        if (map.Slide(ref Feet, 2, Velocity.z * dt, Half, Height)) Velocity.z = 0f;
        if (!Grounded)
        {
            if (was) Leave();
            return did;
        }

        // What are we on? Take over how fast it goes.
        var under = by != null ? Block.Air : map.Grid.At(Mathf.FloorToInt(Feet.x), Mathf.FloorToInt(Feet.y - 0.1f), Mathf.FloorToInt(Feet.z));
        var goes = by != null ? by.Speed : under == Block.Belt ? SprayMap.Drift(Mathf.FloorToInt(Feet.x), Mathf.FloorToInt(Feet.z)) : Vector3.zero;
        if (by != On || by == null && goes != ground) Velocity += new Vector3(ground.x - goes.x, 0f, ground.z - goes.z);
        On = by;
        ground = goes;
        if (by == null && goes != Vector3.zero) // a conveyor
        {
            map.Slide(ref Feet, 0, goes.x * dt, Half, Height);
            map.Slide(ref Feet, 2, goes.z * dt, Half, Height);
        }

        WallRunning = Thrown = false;
        wallsKicked = wallsRun = 0;
        if (under == Block.Pad || under == Block.Vent && map.Puffing)
        {
            Velocity.y = under == Block.Pad ? PadSpeed : VentSpeed;
            Grounded = false;
            coyote = 0f;
            return did | (under == Block.Pad ? Did.Bounce : Did.Puff);
        }
        if (!was) { Impact = -falling; did |= Did.Land; }
        return did;
    }

    /// <summary>Thrown up against the underside of a bridge or the like: slip out past the nearest edge of it, to carry on up from there.</summary>
    bool Around(float dt)
    {
        const float step = 0.15f, speed = 12f;
        for (float far = step; far <= 2.4f; far += step)
            foreach (var way in WallNormals)
            {
                if (map.Blocked(Feet + way * far, Half, Height + 0.3f) || map.Blocked(Feet + way * (far * 0.5f), Half, Height)) continue;
                int axis = way.x != 0f ? 0 : 2;
                map.Slide(ref Feet, axis, way[axis] * Mathf.Min(far, speed * dt), Half, Height);
                if (Velocity[axis] * way[axis] < 0f) Velocity[axis] = 0f;
                return true;
            }
        return false;
    }

    /// <summary>Which wall (index into WallNormals) is within reach, preferring the one we're heading into. -1 = none.</summary>
    int TouchedWall(Vector3 heading)
    {
        int best = -1;
        float bestScore = float.MinValue;
        for (int i = 0; i < 4; i++)
        {
            float score = -Vector3.Dot(heading, WallNormals[i]) + (WallRunning && WallNormals[i] == WallNormal ? 10f : 0f);
            if (score <= bestScore || !map.Blocked(Feet - WallNormals[i] * WallGap + Vector3.up * 0.1f, Half, Height - 0.4f)) continue;
            best = i;
            bestScore = score;
        }
        return best;
    }

    bool CanWallRun(int wall, Vector3 wish, Vector3 planar)
    {
        if (Grounded || wall < 0 || Velocity.y > 5f) return false;
        var n = WallNormals[wall];
        if (WallRunning ? wallLeft <= 0f || n != WallNormal : (wallsRun & 1 << wall) != 0) return false;
        var along = planar - n * Vector3.Dot(planar, n);
        if (along.magnitude < 4.5f || Vector3.Dot(wish, along.normalized) < 0.5f || Vector3.Dot(wish, n) > 0.5f) return false;
        return map.Blocked(Feet - n * WallGap + Vector3.up * 0.8f, Half, 0.4f); // a proper wall beside us, not just a kerb
    }

    /// <summary>Start pulling up if there's a ledge within reach in this direction, with room to stand on it.</summary>
    bool TryVault(Vector3 wish, Vector3 dir)
    {
        if (Vector3.Dot(wish, dir) < 0.5f) return false;
        if (TryVault(map.Grid, null, dir)) return true;
        var reach = new Vector3(1f, VaultReach, 1f);
        foreach (var m in map.Movers) if (m.Solid && m.Near(Feet - reach, Feet + reach) && TryVault(m.Grid, m, dir)) return true;
        return false;
    }

    bool TryVault(VoxelGrid grid, SprayMover on, Vector3 dir)
    {
        var from = on != null ? on.At : Vector3.zero;
        Vector3 at = Feet - from, ahead = at + dir * (Half + 0.3f);
        int x = Mathf.FloorToInt(ahead.x), z = Mathf.FloorToInt(ahead.z);
        for (int y = Mathf.FloorToInt(at.y + VaultReach) - 1; y >= Mathf.FloorToInt(at.y); y--)
        {
            float top = y + 1;
            if (!grid.Solid(x, y, z) || grid.Solid(x, y + 1, z) || top - at.y < 0.03f) continue;
            var up = new Vector3(Feet.x, from.y + top + 0.05f, Feet.z);
            if (map.Blocked(Feet, Half, top - at.y + Height + 0.05f) || map.Blocked(up + dir * 0.4f, Half, Height)) return false;
            vaultTop = top;
            vaultDir = dir;
            vaultLeft = 0.4f;
            WallRunning = rising = false;
            On = on;
            ground = on != null ? on.Speed : Vector3.zero;
            return true;
        }
        return false;
    }
}
