using System;
using UnityEngine;

/// <summary>
/// Parkour movement through a VoxelGrid: run, jump, catch ledges, run along walls, kick off them, bounce on pads and in the net (SprayNet).
/// Pure movement — SprayPlayer adds the camera, model and sounds, and SprayBot steers one of these too.
/// </summary>
public class SprayRunner
{
    [Flags] public enum Did { Nothing = 0, Jump = 1, Land = 2, WallKick = 4, Bounce = 8, Vault = 16, WallRun = 32, Net = 64 }

    public const float Half = 0.3f, Height = 1.7f, RunSpeed = 8f, JumpSpeed = 9.2f, Gravity = 24f, PadSpeed = 17.5f;
    /// <summary>Highest ledge above the feet that can be pulled up onto.</summary>
    public const float VaultReach = 1.35f;
    const float GroundAccel = 80f, AirAccel = 26f, MaxFall = 28f, VaultSpeed = 8f, StepTime = 1f / 90f;
    const float WallRunTime = 1.1f, WallRunSpeed = 9f, KickUp = 9f, KickOut = 6.5f, ClimbUp = 8.6f, WallGap = 0.12f;

    /// <summary>Middle of the feet.</summary>
    public Vector3 Feet;
    public Vector3 Velocity;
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

    readonly VoxelGrid grid;
    static readonly Vector3[] WallNormals = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
    int wallsKicked, wallsRun; // bit per wall direction; each can be used once until we land or use another
    float jumpWanted, coyote, wallLeft, vaultLeft, vaultTop, spare, push; // push: how hard the net does, while we're in it
    bool rising; // from a jump, so letting go of the button cuts it short
    Vector3 vaultDir;

    public SprayRunner(VoxelGrid grid, Vector3 feet) { this.grid = grid; Place(feet); }

    public void Place(Vector3 feet)
    {
        Feet = feet;
        Velocity = Vector3.zero;
        Grounded = WallRunning = rising = false;
        jumpWanted = coyote = wallLeft = vaultLeft = push = 0f;
        Thrown = false;
        wallsKicked = wallsRun = 0;
    }

    /// <summary>Advance by dt in small fixed steps, so the parkour feels the same at any frame rate.</summary>
    public Did Step(FpsInput input, float yaw, float dt)
    {
        if (input.Jump) jumpWanted = 0.13f;
        float s = Mathf.Sin(yaw * Mathf.Deg2Rad), c = Mathf.Cos(yaw * Mathf.Deg2Rad);
        var move = Vector2.ClampMagnitude(input.Move, 1f);
        var wish = new Vector3(c * move.x + s * move.y, 0f, c * move.y - s * move.x);
        var did = Did.Nothing;
        for (spare = Mathf.Min(spare + dt, 0.1f); spare >= StepTime; spare -= StepTime) did |= Step(wish, input.JumpHeld);
        return did;
    }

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
            if (Feet.y > vaultTop + 0.02f)
            {
                vaultLeft = 0f;
                Velocity = vaultDir * RunSpeed * 0.9f + Vector3.up * 0.5f;
            }
            return did | Slide(dt);
        }

        int wall = Grounded ? -1 : TouchedWall(wish.sqrMagnitude > 0.05f ? wish : planar);
        if (jumpWanted > 0f)
        {
            jumpWanted -= dt;
            if (coyote > 0f)
            {
                jumpWanted = coyote = 0f;
                Velocity.y = JumpSpeed;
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
        bool stopped = grid.Slide(ref Feet, 1, Velocity.y * dt, Half, Height);
        Grounded = stopped && falling <= 0f;
        if (stopped) Velocity.y = falling > 0f && Thrown && Around(dt) ? falling + Gravity * dt : 0f;
        if (grid.Slide(ref Feet, 0, Velocity.x * dt, Half, Height)) Velocity.x = 0f;
        if (grid.Slide(ref Feet, 2, Velocity.z * dt, Half, Height)) Velocity.z = 0f;
        if (!Grounded) return did;

        WallRunning = Thrown = false;
        wallsKicked = wallsRun = 0;
        if (grid.At(Mathf.FloorToInt(Feet.x), Mathf.FloorToInt(Feet.y - 0.1f), Mathf.FloorToInt(Feet.z)) == Block.Pad)
        {
            Velocity.y = PadSpeed;
            Grounded = false;
            coyote = 0f;
            return did | Did.Bounce;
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
                if (grid.Blocked(Feet + way * far, Half, Height + 0.3f) || grid.Blocked(Feet + way * (far * 0.5f), Half, Height)) continue;
                int axis = way.x != 0f ? 0 : 2;
                grid.Slide(ref Feet, axis, way[axis] * Mathf.Min(far, speed * dt), Half, Height);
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
            if (score <= bestScore || !grid.Blocked(Feet - WallNormals[i] * WallGap + Vector3.up * 0.1f, Half, Height - 0.4f)) continue;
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
        return grid.Blocked(Feet - n * WallGap + Vector3.up * 0.8f, Half, 0.4f); // a proper wall beside us, not just a kerb
    }

    /// <summary>Start pulling up if there's a ledge within reach in this direction, with room to stand on it.</summary>
    bool TryVault(Vector3 wish, Vector3 dir)
    {
        if (Vector3.Dot(wish, dir) < 0.5f) return false;
        var ahead = Feet + dir * (Half + 0.3f);
        int x = Mathf.FloorToInt(ahead.x), z = Mathf.FloorToInt(ahead.z);
        for (int y = Mathf.FloorToInt(Feet.y + VaultReach) - 1; y >= Mathf.FloorToInt(Feet.y); y--)
        {
            float top = y + 1;
            if (!grid.Solid(x, y, z) || grid.Solid(x, y + 1, z) || top - Feet.y < 0.03f) continue;
            var up = new Vector3(Feet.x, top + 0.05f, Feet.z);
            if (grid.Blocked(Feet, Half, top - Feet.y + Height + 0.05f) || grid.Blocked(up + dir * 0.4f, Half, Height)) return false;
            vaultTop = top;
            vaultDir = dir;
            vaultLeft = 0.4f;
            WallRunning = rising = false;
            return true;
        }
        return false;
    }
}
