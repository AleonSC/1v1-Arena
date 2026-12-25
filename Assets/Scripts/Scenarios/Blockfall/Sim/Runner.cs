using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fall.Sim
{
    /// <summary>
    /// One player: running, jumping, catching edges, running along walls and kicking off them, among blocks that lie still and
    /// blocks that don't. FallSim moves the blocks; this makes sure nobody is inside one afterwards, if there's any way out.
    /// </summary>
    public sealed class Runner
    {
        [Flags] public enum Did { Nothing = 0, Jump = 1, Touch = 2, Kick = 4, Climb = 8, Dash = 16, Close = 32, Crushed = 64 }

        /// <summary>The middle of the feet.</summary>
        public Vector3 At, Going;
        public float Yaw, Pitch, Height = Rules.Tall;
        public bool Grounded;
        /// <summary>The wall being run along: 0 none, 1 to 4 as in `ways`.</summary>
        public int Wall;
        public float Climb, DashLeft, DashWait, ShoveWait, SinceShove = 9f, SinceShoved = 9f, Stagger, Stride;
        /// <summary>What a gold block has given them: a shape, or -1.</summary>
        public int Holds = -1;
        public bool Aiming;
        public int AimX, AimZ, AimWay;
        /// <summary>How long they have been under a roof, and whether they are walled in.</summary>
        public float Roof;
        public bool Sealed, Dead;
        /// <summary>How fast the last landing was.</summary>
        public float Impact;

        public static readonly Vector3[] Ways = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };

        public Vector3 Eye => At + Vector3.up * (Rules.Eye * Height / Rules.Tall);
        public Vector3 Look => Geo.Way(Yaw, Pitch);
        public Vector3 Chest => At + Vector3.up * (Height * 0.62f);
        public bool Pressed => Height < Rules.Tall - 0.05f;
        public float Speed => Mathf.Sqrt(Going.x * Going.x + Going.z * Going.z);

        int kicked, ran; // a bit for each wall: each can be used once until they land or use another
        float jumpWanted, coyote, wallLeft, climbTop, climbLeft;
        bool rising, dashHeld;
        Vector3 climbWay, dashWay;
        Body climbOn;
        int climbBlock;

        // ---------------------------------------------------------------- what's in the way

        /// <summary>
        /// How far somebody at `feet` gets along an axis (0 x, 1 y, 2 z) before something stops them. What they are inside of
        /// already doesn't count.
        /// </summary>
        static float Sweep(Pit pit, List<Body> bodies, Vector3 feet, float height, int axis, float by, out bool hit)
        {
            const float skin = 1e-3f;
            hit = false;
            if (by == 0f) return 0f;
            Vector3 low = feet + new Vector3(-Rules.Slim, 0f, -Rules.Slim), top = feet + new Vector3(Rules.Slim, height, Rules.Slim);
            float left = by, side = by > 0f ? 1f : -1f;

            // Walls and floor.
            float wall = axis == 1 ? (by > 0f ? 1e9f : -low.y) : by > 0f ? Rules.Half - top[axis] : -Rules.Half - low[axis];
            if (wall * side < left * side) { left = side * Mathf.Max(0f, wall * side); hit = true; }

            // Blocks that lie still.
            Vector3 a = low, b = top;
            if (by > 0f) b[axis] += by; else a[axis] += by;
            int x0 = Pit.Column(a.x + skin), x1 = Pit.Column(b.x - skin), z0 = Pit.Column(a.z + skin), z1 = Pit.Column(b.z - skin);
            int y0 = Mathf.Max(0, Mathf.FloorToInt((a.y + skin) / Rules.Cell)), y1 = Mathf.Min(Pit.High - 1, Mathf.FloorToInt((b.y - skin) / Rules.Cell));
            for (int y = y0; y <= y1; y++)
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                        if (pit.Cells[Pit.At(x, y, z)] != 0) Against(new Vector3(Pit.Side(x), y * Rules.Cell, Pit.Side(z)), low, top, axis, side, ref left, ref hit);

            // And those on their way down.
            foreach (var m in bodies)
            {
                if (m.Wait > 0f) continue;
                for (int i = 0; i < m.Count; i++) Against(new Vector3(Pit.Side(m.X + m.Xs[i]), (m.Y + m.Ys[i]) * Rules.Cell, Pit.Side(m.Z + m.Zs[i])), low, top, axis, side, ref left, ref hit);
            }
            return left;
        }

        static void Against(Vector3 block, Vector3 low, Vector3 top, int axis, float side, ref float left, ref bool hit)
        {
            const float skin = 1e-3f;
            for (int i = 0; i < 3; i++)
                if (i != axis && (block[i] >= top[i] - skin || block[i] + Rules.Cell <= low[i] + skin)) return;
            float gap = side > 0f ? block[axis] - top[axis] : low[axis] - (block[axis] + Rules.Cell);
            if (gap < -0.02f || gap >= left * side) return;
            left = side * Mathf.Max(0f, gap);
            hit = true;
        }

        /// <summary>Is there anything where somebody would be?</summary>
        static bool Blocked(Pit pit, List<Body> bodies, Vector3 feet, float height)
        {
            const float skin = 2e-3f;
            if (feet.y < -skin || Mathf.Abs(feet.x) > Rules.Half - Rules.Slim + skin || Mathf.Abs(feet.z) > Rules.Half - Rules.Slim + skin) return true;
            Vector3 low = feet + new Vector3(skin - Rules.Slim, skin, skin - Rules.Slim), top = feet + new Vector3(Rules.Slim - skin, height - skin, Rules.Slim - skin);
            int y0 = Mathf.Max(0, Mathf.FloorToInt(low.y / Rules.Cell)), y1 = Mathf.Min(Pit.High - 1, Mathf.FloorToInt(top.y / Rules.Cell));
            for (int y = y0; y <= y1; y++)
                for (int z = Pit.Column(low.z); z <= Pit.Column(top.z); z++)
                    for (int x = Pit.Column(low.x); x <= Pit.Column(top.x); x++)
                        if (pit.Cells[Pit.At(x, y, z)] != 0) return true;
            foreach (var m in bodies)
            {
                if (m.Wait > 0f) continue;
                for (int i = 0; i < m.Count; i++)
                {
                    float x = Pit.Side(m.X + m.Xs[i]), y = (m.Y + m.Ys[i]) * Rules.Cell, z = Pit.Side(m.Z + m.Zs[i]);
                    if (x < top.x && x + Rules.Cell > low.x && y < top.y && y + Rules.Cell > low.y && z < top.z && z + Rules.Cell > low.z) return true;
                }
            }
            return false;
        }

        /// <summary>The highest thing underneath to stand on.</summary>
        static float Under(Pit pit, List<Body> bodies, Vector3 feet)
        {
            const float skin = 1e-3f;
            float best = 0f;
            for (int z = Pit.Column(feet.z - Rules.Slim + skin); z <= Pit.Column(feet.z + Rules.Slim - skin); z++)
                for (int x = Pit.Column(feet.x - Rules.Slim + skin); x <= Pit.Column(feet.x + Rules.Slim - skin); x++)
                    for (int y = Mathf.Min(Pit.High, Mathf.FloorToInt((feet.y + 0.05f) / Rules.Cell)) - 1; y >= 0; y--)
                        if (pit.Cells[Pit.At(x, y, z)] != 0) { best = Mathf.Max(best, (y + 1) * Rules.Cell); break; }
            foreach (var m in bodies)
                for (int i = 0; i < m.Count; i++)
                {
                    float top = (m.Y + m.Ys[i] + 1) * Rules.Cell;
                    if (top <= feet.y + 0.05f && top > best && Over(m, i, feet)) best = top;
                }
            return best;
        }

        /// <summary>Would block i of a body come down on somebody standing there?</summary>
        static bool Over(Body m, int i, Vector3 feet)
        {
            const float skin = 1e-3f;
            float x = Pit.Side(m.X + m.Xs[i]), z = Pit.Side(m.Z + m.Zs[i]);
            return feet.x + Rules.Slim > x + skin && feet.x - Rules.Slim < x + Rules.Cell - skin && feet.z + Rules.Slim > z + skin && feet.z - Rules.Slim < z + Rules.Cell - skin;
        }

        // ---------------------------------------------------------------- after the blocks have moved

        /// <summary>Rides along on whatever is underfoot, and gets out from under whatever has come down.</summary>
        public Did Settle(Pit pit, List<Body> bodies, float dt, bool safe)
        {
            var did = Did.Nothing;
            if (Grounded)
            {
                // Something solid underfoot doesn't move. Otherwise go down with what does, unless it drops like a stone.
                float ride = -1f;
                foreach (var m in bodies)
                {
                    if (m.Wait > 0f || m.Moved * Rules.Cell < -Rules.MostFall * 0.7f * dt) continue;
                    for (int i = 0; i < m.Count; i++)
                    {
                        float top = (m.Y + m.Ys[i] + 1) * Rules.Cell;
                        if (Mathf.Abs(top - m.Moved * Rules.Cell - At.y) < 0.06f && Over(m, i, At)) ride = Mathf.Max(ride, top);
                    }
                }
                if (ride >= 0f && ride < At.y) At.y = Mathf.Max(ride, Under(pit, bodies, At));
            }

            float roof = 1e9f, speed = 0f;
            foreach (var m in bodies)
            {
                if (m.Wait > 0f) continue;
                for (int i = 0; i < m.Count; i++)
                {
                    float y = (m.Y + m.Ys[i]) * Rules.Cell;
                    if (y >= At.y + Height - 1e-3f || y + Rules.Cell <= At.y + 0.3f || !Over(m, i, At)) continue;
                    if (y < roof) { roof = y; speed = dt > 0f ? m.Moved * Rules.Cell / dt : 0f; }
                }
            }
            if (roof < 1e8f)
            {
                climbLeft = 0f;
                float floor = Under(pit, bodies, At), room = roof - floor;
                if (room >= Rules.Tall)
                {
                    // In the air: knocked down.
                    At.y = roof - Height;
                    Going.y = Mathf.Min(Going.y, speed);
                }
                else if (Squeeze(pit, bodies, safe)) did |= Did.Close;
                else if (room >= Rules.Low || safe) { Height = Mathf.Clamp(room, Rules.Low, Rules.Tall); At.y = floor; Going.y = 0f; }
                else { Dead = true; Height = Mathf.Max(0.1f, room); At.y = floor; return did | Did.Crushed; }
            }
            else if (Height < Rules.Tall)
            {
                float want = Mathf.Min(Rules.Tall, Height + 7f * dt), up = Sweep(pit, bodies, At, Height, 1, want - Height, out _);
                Height += up;
            }
            return did;
        }

        /// <summary>Only caught by the edge of it: pushed out of the way, sooner if they were going there anyway.</summary>
        bool Squeeze(Pit pit, List<Body> bodies, bool far)
        {
            float best = 1e9f;
            var to = At;
            int way = -1;
            for (int w = 0; w < 4; w++)
            {
                var n = Ways[w];
                float need = 0f;
                foreach (var m in bodies)
                {
                    if (m.Wait > 0f) continue;
                    for (int i = 0; i < m.Count; i++)
                    {
                        float y = (m.Y + m.Ys[i]) * Rules.Cell;
                        if (y >= At.y + Height || y + Rules.Cell <= At.y + 0.05f || !Over(m, i, At)) continue;
                        float x = Pit.Side(m.X + m.Xs[i]), z = Pit.Side(m.Z + m.Zs[i]);
                        float d = w == 0 ? x + Rules.Cell - (At.x - Rules.Slim) : w == 1 ? At.x + Rules.Slim - x : w == 2 ? z + Rules.Cell - (At.z - Rules.Slim) : At.z + Rules.Slim - z;
                        need = Mathf.Max(need, d);
                    }
                }
                float most = far ? 2.7f : Rules.Nudge + Mathf.Clamp(Vector3.Dot(Going, n) * 0.035f, 0f, 0.3f);
                if (need <= 0f || need > most || need >= best) continue;
                var spot = At + n * (need + 0.004f);
                if (Blocked(pit, bodies, spot, Height)) continue;
                best = need; to = spot; way = w;
            }
            if (way < 0) return false;
            At = to;
            float along = Vector3.Dot(Going, Ways[way]);
            Going += Ways[way] * Mathf.Max(0f, 3.5f - along);
            return true;
        }

        // ---------------------------------------------------------------- moving

        public Did Step(Pit pit, List<Body> bodies, Pad pad, float dt)
        {
            var did = Did.Nothing;
            DashWait = Mathf.Max(0f, DashWait - dt); ShoveWait = Mathf.Max(0f, ShoveWait - dt); Stagger = Mathf.Max(0f, Stagger - dt);
            SinceShove += dt; SinceShoved += dt;
            float m = Mathf.Sqrt(pad.Move.x * pad.Move.x + pad.Move.y * pad.Move.y), f = m > 1f ? 1f / m : 1f;
            var wish = (Geo.Right(Yaw) * pad.Move.x + Geo.Ahead(Yaw) * pad.Move.y) * f;
            float wishing = Vector3.Dot(wish, wish);
            if (pad.Jump) jumpWanted = 0.13f;
            coyote = Grounded ? 0.1f : coyote - dt;
            Wall = 0;

            if (pad.Dash && !dashHeld && DashWait <= 0f && Stagger <= 0f)
            {
                dashWay = wishing > 0.05f ? wish / Mathf.Sqrt(wishing) : Geo.Ahead(Yaw);
                DashLeft = Rules.DashTime; DashWait = Rules.DashEvery;
                climbLeft = 0f;
                did |= Did.Dash;
            }
            dashHeld = pad.Dash;
            if (DashLeft > 0f)
            {
                DashLeft -= dt;
                Going = dashWay * (DashLeft > 0f ? Rules.DashSpeed : Rules.Run * 1.15f);
                if (pad.Jump && coyote > 0f) { DashLeft = 0f; Going = dashWay * Rules.Run * 1.3f; } // a long jump
                else return did | Move(pit, bodies, dt);
            }

            if (climbLeft > 0f)
            {
                // Pulling up: straight up until the feet clear the edge, then on at full speed.
                climbLeft -= dt;
                if (climbOn != null && !climbOn.Down) climbTop = (climbOn.Y + climbOn.Ys[climbBlock] + 1) * Rules.Cell;
                Going = climbWay * 2f + Vector3.up * Rules.ClimbSpeed;
                Climb = Mathf.Clamp01((climbTop - At.y) / Rules.Reach) + 0.01f;
                if (At.y > climbTop + 0.02f) { climbLeft = 0f; Going = climbWay * (Rules.Run * 0.9f) + Vector3.up * 0.5f; }
                return did | Move(pit, bodies, dt);
            }
            Climb = 0f;

            var flat = Geo.Flat(Going);
            int wall = Grounded ? -1 : Touched(pit, bodies, wishing > 0.05f ? wish : flat);
            if (jumpWanted > 0f)
            {
                jumpWanted -= dt;
                if (coyote > 0f && !Pressed)
                {
                    jumpWanted = coyote = 0f;
                    Going.y = Rules.Jump;
                    Grounded = false; rising = true;
                    did |= Did.Jump;
                }
                else if (wall >= 0 && (kicked & 1 << wall) == 0)
                {
                    // Pushing into the wall goes up it; otherwise away from it. Speed along it is kept.
                    var n = Ways[wall];
                    bool up = Vector3.Dot(wish, n) < -0.7f;
                    flat -= n * Vector3.Dot(flat, n);
                    if (!up) flat += n * Rules.KickOut;
                    Going = flat + Vector3.up * (up ? Rules.KickClimb : Rules.KickUp);
                    kicked = ran = 1 << wall;
                    jumpWanted = 0f; rising = false;
                    did |= Did.Kick;
                }
            }

            if (!Grounded && wall >= 0 && Catch(pit, bodies, wish, -Ways[wall])) return did | Did.Climb;

            float push = (Grounded ? Rules.OnGround : wishing > 0.01f ? Rules.InAir : Rules.Drift) * (Stagger > 0f ? 0.12f : 1f);
            flat = Geo.Toward(flat, wish * (Rules.Run * (Pressed ? 0.6f : 1f)), push * dt);

            bool was = wallLeft > 0f && ran != 0 && wasOn;
            wasOn = false;
            if (wall >= 0 && CanRunAlong(pit, bodies, wall, wish, flat, was))
            {
                var n = Ways[wall];
                if (!was) { ran = 1 << wall; wallLeft = Rules.WallTime; Going.y = Mathf.Max(Going.y, 1.2f); }
                wallLeft -= dt;
                wasOn = true;
                Wall = wall + 1;
                var along = flat - n * Vector3.Dot(flat, n);
                float speed = Mathf.Sqrt(Vector3.Dot(along, along));
                along /= Mathf.Max(speed, 1e-4f);
                flat = along * Mathf.MoveTowards(speed, Rules.WallSpeed, 20f * dt) - n;
            }
            Going.x = flat.x; Going.z = flat.z;

            float pull = Wall > 0 ? Going.y > 0f ? 0.7f : 0.16f : rising && !pad.JumpHeld && Going.y > 0f ? 2.4f : 1f;
            if (Going.y <= 0f) rising = false;
            Going.y = Mathf.Max(Going.y - Rules.Gravity * pull * dt, -Rules.MostFall);
            return did | Move(pit, bodies, dt);
        }
        bool wasOn;

        Did Move(Pit pit, List<Body> bodies, float dt)
        {
            var did = Did.Nothing;
            bool was = Grounded;
            float falling = Going.y;
            // On something that sinks away a little, the feet stay down.
            At.y += Sweep(pit, bodies, At, Height, 1, Going.y * dt, out bool stopped);
            Grounded = stopped && falling <= 0f;
            if (stopped) Going.y = 0f;
            At.x += Sweep(pit, bodies, At, Height, 0, Going.x * dt, out bool side);
            if (side) Going.x = 0f;
            At.z += Sweep(pit, bodies, At, Height, 2, Going.z * dt, out side);
            if (side) Going.z = 0f;
            if (!Grounded) return did;
            wasOn = false; wallLeft = 0f; Wall = 0;
            kicked = ran = 0;
            Stride += Speed * dt;
            if (!was) { Impact = -falling; did |= Did.Touch; }
            return did;
        }

        /// <summary>Moved by somebody else, as far as there's room.</summary>
        public void Push(Pit pit, List<Body> bodies, Vector3 by)
        {
            At.x += Sweep(pit, bodies, At, Height, 0, by.x, out _);
            At.z += Sweep(pit, bodies, At, Height, 2, by.z, out _);
        }

        /// <summary>The wall within reach they are heading for, as an index into Ways, or -1.</summary>
        int Touched(Pit pit, List<Body> bodies, Vector3 heading)
        {
            int best = -1;
            float score = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                float s = -Vector3.Dot(heading, Ways[i]) + (wasOn && ran == 1 << i ? 10f : 0f);
                if (s <= score) continue;
                Sweep(pit, bodies, At + Vector3.up * 0.1f, Height - 0.4f, i < 2 ? 0 : 2, -Rules.WallGap * (i % 2 == 0 ? 1f : -1f), out bool hit);
                if (!hit) continue;
                best = i; score = s;
            }
            return best;
        }

        bool CanRunAlong(Pit pit, List<Body> bodies, int wall, Vector3 wish, Vector3 flat, bool running)
        {
            if (Grounded || Going.y > 5f || Stagger > 0f) return false;
            if (running ? wallLeft <= 0f || ran != 1 << wall : (ran & 1 << wall) != 0) return false;
            var n = Ways[wall];
            var along = flat - n * Vector3.Dot(flat, n);
            float speed = Mathf.Sqrt(Vector3.Dot(along, along));
            return speed > 4.5f && Vector3.Dot(wish, along) > 0.5f * speed && Vector3.Dot(wish, n) < 0.5f;
        }

        /// <summary>Takes hold of an edge within reach that way, if there's room to stand on it.</summary>
        bool Catch(Pit pit, List<Body> bodies, Vector3 wish, Vector3 way)
        {
            if (Vector3.Dot(wish, way) < 0.5f || Stagger > 0f) return false;
            var ahead = At + way * (Rules.Slim + 0.3f);
            if (Mathf.Abs(ahead.x) >= Rules.Half || Mathf.Abs(ahead.z) >= Rules.Half) return false;
            int x = Pit.Column(ahead.x), z = Pit.Column(ahead.z);
            for (int y = Mathf.FloorToInt((At.y + Rules.Reach) / Rules.Cell) - 1; y >= 0; y--)
            {
                float top = (y + 1) * Rules.Cell;
                if (top - At.y < 0.03f) break;
                if (pit.Solid(x, y, z) && !pit.Solid(x, y + 1, z) && Room(top, null, 0)) return true;
            }
            foreach (var m in bodies)
            {
                if (m.Wait > 0f || m.Slam || m.Loose) continue;
                for (int i = 0; i < 4; i++)
                {
                    float top = (m.Y + m.Ys[i] + 1) * Rules.Cell;
                    if (m.X + m.Xs[i] == x && m.Z + m.Zs[i] == z && top - At.y >= 0.03f && top - At.y <= Rules.Reach && Room(top, m, i)) return true;
                }
            }
            return false;

            bool Room(float top, Body on, int block)
            {
                var up = new Vector3(At.x, top + 0.05f, At.z);
                if (Blocked(pit, bodies, At, top - At.y + Rules.Tall + 0.05f) || Blocked(pit, bodies, up + way * 0.5f, Rules.Tall)) return false;
                climbTop = top; climbWay = way; climbOn = on; climbBlock = block; climbLeft = 0.45f;
                rising = wasOn = false;
                return true;
            }
        }
    }
}
