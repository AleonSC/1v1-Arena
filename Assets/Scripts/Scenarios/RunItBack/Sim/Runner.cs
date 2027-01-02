using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Tapes.Sim
{
    public enum Mode { Run, Air, Slide, Vault, Mantle, Up, Wall, Rail, Roll, Bail }

    /// <summary>What there is to put on a tape.</summary>
    public enum Kind { None, Vault, Climb, Slide, Roll, Gap, Rail, WallRun, WallKick, FrontFlip, BackFlip, SideFlip, WallFlip }

    /// <summary>What whoever runs wants in one step.</summary>
    public struct Pad
    {
        /// <summary>Where to, across the yard (x, z), no longer than 1.</summary>
        public Vector2 Move;
        /// <summary>The button for jumping is down.</summary>
        public bool Hold;
        /// <summary>Pressed in this very step.</summary>
        public bool Jump, Slide, Flip;
        /// <summary>Which flip, or None: whichever way they are going.</summary>
        public Kind Which;
    }

    /// <summary>A move somebody has just made, and when it began.</summary>
    public struct Made { public Kind Kind; public int Step; public Vector3 At; }

    /// <summary>
    /// Whoever is running: over, along, up and under everything in the yard. One step at a time and without a scene, so that a
    /// tape is always the same however fast the machine is. Angles are in radians here; 0 looks along z.
    /// </summary>
    public sealed class Runner
    {
        const float Dt = Rules.Frame, Round = Mathf.PI * 2f;

        /// <summary>What there is under them when they leave the ground, for gaps.</summary>
        struct Lift { public Vector3 At; public int Step, On; public float Stand; public bool Set; }
        /// <summary>Over or up something: from here to there.</summary>
        struct Way { public Vector3 From; public float ToX, ToZ, Top, Long, DirX, DirZ, Speed, In, High; }

        public Vector3 At, Vel;
        public float Yaw;
        public Mode Mode;
        /// <summary>How long they've been at it.</summary>
        public float Since;
        /// <summary>Where they are in their stride, in radians.</summary>
        public float Stride;
        /// <summary>Which side the wall is on, or which way a side flip goes: 1 is right.</summary>
        public int Side;
        /// <summary>How much of a flip is done, or below 0.</summary>
        public float Flip = -1f;
        public Kind FlipKind;
        /// <summary>Steps since they started.</summary>
        public int Step;
        /// <summary>How hard they last came down.</summary>
        public float Thud;

        float coyote, jumpBuf, rollBuf, air, wallOff;
        int wall = -1, last = -1; // which side of which box: see Near
        bool walled, cut, gapLater;
        Lift lift;
        Way way;
        int rail;
        float railAt, railSpeed, railDir;

        /// <summary>What happened in the last step.</summary>
        public readonly List<Made> Events = new List<Made>();
        public bool Bailed;

        public Runner() { Reset(Yard.Start, 0f); }

        public void Reset(Vector3 at, float yaw, Vector3 vel = default)
        {
            At = at; Vel = vel; Vel.y = 0f; Yaw = yaw; Mode = Mode.Run; Since = Stride = 0f; Side = 0; Flip = -1f; FlipKind = Kind.None; Thud = 0f;
            coyote = jumpBuf = rollBuf = air = wallOff = 0f; wall = last = -1; walled = cut = gapLater = false; lift = default; way = default; rail = 0; railAt = railSpeed = railDir = 0f;
            Bailed = false; Events.Clear();
        }

        public float Speed => Mathf.Sqrt(Vel.x * Vel.x + Vel.z * Vel.z);

        /// <summary>How they look right now, for a tape.</summary>
        public Frame Frame => new Frame { At = At, Vel = Vel, Yaw = Yaw, Mode = Mode, Since = Since, Stride = Stride, Side = Side, Flip = Flip, FlipKind = FlipKind, Long = way.Long, High = way.High };

        /// <summary>Somebody else moves them: the computer, copying a tape.</summary>
        public void Pose(in Frame f)
        {
            At = f.At; Vel = f.Vel; Yaw = f.Yaw; Mode = f.Mode; Since = f.Since; Stride = f.Stride; Side = f.Side; Flip = f.Flip; FlipKind = f.FlipKind; way.Long = f.Long; way.High = f.High;
            Events.Clear();
        }

        public void Sync(Tape t)
        {
            int what = (int)Mode | (Side + 1) << 4 | (int)FlipKind << 6 | wall + 1 << 10 | (walled ? 1 << 17 : 0) | (cut ? 1 << 18 : 0) | (gapLater ? 1 << 19 : 0) | (Bailed ? 1 << 20 : 0) | (lift.Set ? 1 << 21 : 0) | rail << 22;
            int more = last + 1 | lift.On + 1 << 7;
            t.Do(ref what); t.Do(ref more); t.Do(ref Step); t.Do(ref At); t.Do(ref Vel); t.Do(ref Yaw); t.Do(ref Since); t.Do(ref Stride); t.Do(ref Flip);
            Mode = (Mode)Mathf.Clamp(what & 15, 0, (int)Mode.Bail); Side = (what >> 4 & 3) - 1; FlipKind = (Kind)Mathf.Clamp(what >> 6 & 15, 0, (int)Kind.WallFlip);
            wall = Known((what >> 10 & 127) - 1); walled = (what >> 17 & 1) != 0; cut = (what >> 18 & 1) != 0; gapLater = (what >> 19 & 1) != 0; Bailed = (what >> 20 & 1) != 0; lift.Set = (what >> 21 & 1) != 0; rail = what >> 22 & 1;
            last = Known((more & 127) - 1); lift.On = Mathf.Min((more >> 7 & 63) - 1, Yard.Boxes.Length - 1);
            if (wall < 0 && (Mode == Mode.Wall || Mode == Mode.Up)) Mode = Mode.Air; // nonsense
            t.Open();
            t.Rare(ref coyote); t.Rare(ref jumpBuf); t.Rare(ref rollBuf); t.Rare(ref air); t.Rare(ref wallOff); t.Rare(ref Thud);
            t.Rare(ref lift.At); t.Rare(ref lift.Stand); t.Rare(ref railAt); t.Rare(ref railSpeed); t.Rare(ref railDir);
            t.Close();
            t.Do(ref lift.Step);
            t.Open();
            t.Rare(ref way.From); t.Rare(ref way.ToX); t.Rare(ref way.ToZ); t.Rare(ref way.Top); t.Rare(ref way.Long); t.Rare(ref way.DirX); t.Rare(ref way.DirZ); t.Rare(ref way.Speed); t.Rare(ref way.In); t.Rare(ref way.High);
            t.Close();
        }

        static int Known(int side) => side < Yard.Boxes.Length * 4 ? side : -1;

        // ---------------------------------------------------------------- one step

        public void Go(in Pad pad)
        {
            Step++; Since += Dt;
            Events.Clear();
            jumpBuf = pad.Jump ? Rules.Buffer : Mathf.Max(0f, jumpBuf - Dt);
            rollBuf = pad.Slide ? Rules.RollEarly : Mathf.Max(0f, rollBuf - Dt);
            wallOff = Mathf.Max(0f, wallOff - Dt); coyote = Mathf.Max(0f, coyote - Dt);
            if (Flip >= 0f && (Flip += Dt / Rules.FlipTime) >= 1f) Flip = -1f;
            switch (Mode)
            {
                case Mode.Run: Running(pad); break;
                case Mode.Air: Flying(pad); break;
                case Mode.Slide: Sliding(); break;
                case Mode.Vault: Vaulting(); break;
                case Mode.Mantle: Climbing(); break;
                case Mode.Up: GoingUp(pad); break;
                case Mode.Wall: OnTheWall(pad); break;
                case Mode.Rail: OnTheRail(); break;
                case Mode.Roll: Rolling(); break;
                default: Down(); break;
            }
            At.x = Mathf.Clamp(At.x, -Yard.EndX, Yard.EndX); At.z = Mathf.Clamp(At.z, -Yard.EndZ, Yard.EndZ);
            Yaw = Turned(Yaw);
        }

        void Say(Kind kind) => Events.Add(new Made { Kind = kind, Step = Step, At = At });
        void Be(Mode mode) { Mode = mode; Since = 0f; }

        /// <summary>From -π to π.</summary>
        public static float Turned(float a) => Mathf.Repeat(a + Mathf.PI, Round) - Mathf.PI;

        void Face(float rate) { if (Speed > 0.6f) Yaw += Mathf.Clamp(Turned(Mathf.Atan2(Vel.x, Vel.z) - Yaw), -rate * Dt, rate * Dt); }

        void Steer(in Pad pad, float accel)
        {
            float x = pad.Move.x * Rules.Run - Vel.x, z = pad.Move.y * Rules.Run - Vel.z, d = Mathf.Sqrt(x * x + z * z), a = accel * Dt;
            if (d > a) { x *= a / d; z *= a / d; }
            Vel.x += x; Vel.z += z;
        }

        /// <summary>Sideways, bumping into things. up: steps that high are walked up.</summary>
        void Slip(float tall, float up)
        {
            for (int axis = 0; axis < 3; axis += 2)
            {
                float old = At[axis];
                At[axis] += Vel[axis] * Dt;
                int i = Yard.Hit(At.x, At.y, At.z, Rules.Half, tall);
                if (i < 0) continue;
                float top = Yard.Boxes[i].Y1;
                if (up > 0f && top - At.y <= up && Yard.Free(At.x, top, At.z, tall)) { At.y = top; continue; }
                At[axis] = old; Vel[axis] = 0f;
            }
        }

        // ---------------------------------------------------------------- on the ground

        void Running(in Pad pad)
        {
            Steer(pad, pad.Move.magnitude > 0.1f ? Rules.Accel : Rules.Brake);
            Face(14f);
            Slip(Rules.Tall, Rules.Step);
            Stride = Mathf.Repeat(Stride + Speed * Dt * 1.9f, Round);
            float f = Yard.Floor(At.x, At.z, At.y);
            if (At.y - f > Rules.Step) { Leave(); coyote = Rules.Coyote; return; }
            At.y = f; Vel.y = 0f; last = -1;
            if (jumpBuf > 0f) { jumpBuf = 0f; if (!Vault(pad)) Jump(); }
            else if (pad.Slide && Speed > 3f) Slide();
        }

        void TakeOff() { lift = new Lift { At = At, Step = Step, On = Yard.On(At.x, At.y, At.z), Stand = At.y, Set = true }; walled = false; }
        /// <summary>Over an edge.</summary>
        void Leave() { TakeOff(); air = 0f; Vel.y = 0f; Be(Mode.Air); }
        void Jump() { TakeOff(); Vel.y = Rules.Jump; At.y += 0.02f; coyote = air = rollBuf = 0f; cut = false; Be(Mode.Air); }

        void Slide()
        {
            Hurry(Mathf.Max(Speed, Rules.Slide)); rollBuf = 0f;
            Be(Mode.Slide); Say(Kind.Slide);
        }

        /// <summary>The same way, this fast.</summary>
        void Hurry(float to) { float s = Mathf.Max(Speed, 0.1f); Vel.x *= to / s; Vel.z *= to / s; }

        void Sliding()
        {
            bool covered = !Yard.Free(At.x, At.y, At.z);
            if (covered && Speed < 1.5f) { Vel.x = 0f; Vel.z = At.z > 2.7f ? 2f : -2f; } // stopped under the trailer: out the nearest side
            Hurry(Mathf.Max(covered ? 4.5f : 0f, Speed - (covered ? 4f : 5f) * Dt));
            Slip(Rules.SlideHeight, 0.2f);
            float f = Yard.Floor(At.x, At.z, At.y);
            if (At.y - f > Rules.Step) { Leave(); return; }
            At.y = f;
            if (covered) return;
            if (jumpBuf > 0f) { jumpBuf = 0f; Jump(); }
            else if (Since > Rules.SlideTime || Speed < 2f) Be(Mode.Run);
        }

        void Rolling()
        {
            Slip(0.8f, Rules.Step);
            float f = Yard.Floor(At.x, At.z, At.y);
            if (At.y - f > Rules.Step) { Leave(); return; }
            At.y = f; last = -1;
            if (Since > Rules.RollFor) Be(Yard.Free(At.x, At.y, At.z) ? Mode.Run : Mode.Slide);
        }

        void Bail() { Flip = -1f; Vel.x *= 0.35f; Vel.z *= 0.35f; Bailed = true; Be(Mode.Bail); }

        void Down()
        {
            Vel.x *= 0.93f; Vel.z *= 0.93f; Slip(0.6f, 0.2f);
            float f = Yard.Floor(At.x, At.z, At.y);
            Vel.y -= Rules.Gravity * Dt; At.y += Vel.y * Dt;
            if (At.y <= f) { At.y = f; Vel.y = 0f; }
            if (Since > Rules.BailTime) { jumpBuf = rollBuf = 0f; Be(Yard.Free(At.x, At.y, At.z) ? Mode.Run : Mode.Slide); }
        }

        // ---------------------------------------------------------------- over things

        /// <summary>Straight ahead: the first thing in the way, where it starts and where it ends.</summary>
        int Ahead(float dx, float dz, float far, out float t0, out float t1)
        {
            int best = -1; t0 = far; t1 = 0f;
            for (int i = 0; i < Yard.Boxes.Length; i++)
            {
                var b = Yard.Boxes[i];
                if (b.Y1 <= At.y + 0.05f || b.Y0 > At.y + 0.6f) continue;
                float a = 0f, z = 99f;
                if (!Yard.Between(At.x, At.x + dx, b.X0, b.X1, ref a, ref z) || !Yard.Between(At.z, At.z + dz, b.Z0, b.Z1, ref a, ref z)) continue;
                if (a < z && a <= far && (best < 0 || a < t0)) { best = i; t0 = a; t1 = z; }
            }
            return best;
        }

        bool Vault(in Pad pad)
        {
            float w = pad.Move.magnitude;
            if (w < 0.3f) return false;
            float dx = pad.Move.x / w, dz = pad.Move.y / w;
            int i = Ahead(dx, dz, 1.7f, out float t0, out float t1);
            if (i < 0 || Yard.Boxes[i].Soft) return false;
            float top = Yard.Boxes[i].Y1, high = top - At.y, far = t1 + 0.55f;
            if (high < 0.42f || high > Rules.VaultHigh || t1 - t0 > Rules.VaultDeep) return false;
            float x = At.x + dx * far, z = At.z + dz * far;
            if (!Yard.Free(x, top + 0.02f, z)) return false;
            float fast = Mathf.Max(Speed, 6.4f);
            TakeOff();
            way = new Way { From = At, ToX = x, ToZ = z, Top = top + 0.12f, Long = far / fast, DirX = dx, DirZ = dz, Speed = fast, In = t0 / far, High = high };
            Vel = new Vector3(dx * fast, 0f, dz * fast);
            Yaw = Mathf.Atan2(dx, dz);
            Be(Mode.Vault); Say(Kind.Vault);
            return true;
        }

        void Vaulting()
        {
            float k = Mathf.Min(1f, Since / way.Long), up = 1f - Mathf.Min(1f, k / Mathf.Max(0.25f, way.In));
            At = new Vector3(Mathf.Lerp(way.From.x, way.ToX, k), Mathf.Lerp(way.From.y, way.Top, 1f - up * up), Mathf.Lerp(way.From.z, way.ToZ, k));
            if (k < 1f) return;
            Vel = new Vector3(way.DirX * way.Speed, 0f, way.DirZ * way.Speed);
            walled = true; air = 0.2f; Be(Mode.Air);
        }

        // ---------------------------------------------------------------- in the air

        /// <summary>The wall within reach, or -1: four times the number of the box, and which side of it. 0 looks along x, 1 against it, 2 along z, 3 against that.</summary>
        int Near()
        {
            int best = -1; float least = 0.32f;
            for (int i = 0; i < Yard.Boxes.Length; i++)
            {
                var b = Yard.Boxes[i];
                if (b.Soft || b.Y1 < At.y + 1f || b.Y0 > At.y + 0.5f) continue;
                bool x = At.x > b.X0 && At.x < b.X1, z = At.z > b.Z0 && At.z < b.Z1;
                for (int s = 0; s < 4; s++)
                {
                    float gap = s == 0 ? At.x - b.X1 : s == 1 ? b.X0 - At.x : s == 2 ? At.z - b.Z1 : b.Z0 - At.z;
                    gap -= Rules.Half;
                    if ((s < 2 ? z : x) && gap > -0.05f && gap < least) { least = gap; best = i * 4 + s; }
                }
            }
            return best;
        }
        static Vector2 Out(int side) { switch (side & 3) { case 0: return new Vector2(1f, 0f); case 1: return new Vector2(-1f, 0f); case 2: return new Vector2(0f, 1f); default: return new Vector2(0f, -1f); } }
        static float Top(int side) => Yard.Boxes[side >> 2].Y1;

        void Flying(in Pad pad)
        {
            air += Dt;
            if (jumpBuf > 0f && coyote > 0f) { jumpBuf = 0f; if (!Vault(pad)) Jump(); return; }
            if (jumpBuf > 0f && wallOff > 0f && wall >= 0) { jumpBuf = 0f; Kick(Kind.WallKick); return; }
            if (!pad.Hold && Vel.y > Rules.CutShort && !cut && !walled && lift.Set && lift.At.y < At.y) { Vel.y = Rules.CutShort; cut = true; }
            float wish = pad.Move.magnitude;
            Steer(pad, Rules.AirAccel * (wish > 0.1f ? 1f : 0.2f));
            Face(5f);
            Vel.y = Mathf.Max(Vel.y - Rules.Gravity * Dt, -24f);
            if (pad.Flip && Flip < 0f) Spin(pad);

            float px = Vel.x, pz = Vel.z, fast = Speed;
            Slip(Rules.Tall, 0f);
            int w = Near();
            if (w >= 0 && wish > 0.3f)
            {
                var n = Out(w);
                float into = -Vector2.Dot(pad.Move, n) / wish, going = -(px * n.x + pz * n.y) / Mathf.Max(fast, 0.1f), high = Top(w) - At.y;
                if (into > 0.62f && high > 0.3f && high <= Rules.Reach && Vel.y < 4.5f && Flip < 0f && PullUp(w)) return;
                if (pad.Hold && air > 0.06f && Flip < 0f && last != w && Vel.y > -7f)
                {
                    if (Mathf.Max(into, going) > 0.8f && into > 0.6f) { Catch(w, true, px, pz); return; }
                    if (into > -0.35f && fast > 3f) { Catch(w, false, px, pz); return; }
                }
            }
            if (Grind()) return;

            float was = At.y;
            At.y += Vel.y * Dt;
            if (Vel.y > 0f)
            {
                if (!Yard.Free(At.x, At.y, At.z)) { At.y = was; Vel.y = 0f; }
                return;
            }
            float f = Yard.Floor(At.x, At.z, was);
            if (At.y <= f) Land(f);
        }

        void Spin(in Pad pad)
        {
            float s = Mathf.Sin(Yaw), c = Mathf.Cos(Yaw), ahead = pad.Move.x * s + pad.Move.y * c, right = pad.Move.x * c - pad.Move.y * s;
            FlipKind = pad.Which != Kind.None ? pad.Which : ahead < -0.5f ? Kind.BackFlip : Mathf.Abs(right) > 0.65f ? Kind.SideFlip : Kind.FrontFlip;
            Flip = 0f; Side = right < 0f ? -1 : 1;
            Say(FlipKind);
        }

        void Land(float f)
        {
            float hard = -Vel.y;
            var from = lift;
            At.y = f; Vel.y = 0f; Thud = hard;
            if (Flip >= 0f && Flip < Rules.FlipDone) { Bail(); return; }
            Flip = -1f;
            if (rollBuf > 0f && hard > Rules.RollFrom)
            {
                Gap(from);
                float to = Mathf.Max(6.4f, Speed);
                if (Speed < 0.6f) { Vel.x = Mathf.Sin(Yaw) * to; Vel.z = Mathf.Cos(Yaw) * to; } else Hurry(to);
                rollBuf = 0f; Be(Mode.Roll); Say(Kind.Roll);
                return;
            }
            if (hard > Rules.HardFall) { Bail(); return; }
            Gap(from);
            if (hard > 9.4f) { Vel.x *= 0.45f; Vel.z *= 0.45f; }
            Be(Mode.Run);
            if (rollBuf > 0f && Speed > 3f) Slide(); // asked for just before landing
        }

        /// <summary>From the top of one thing to the top of another: a move that began when they left.</summary>
        void Gap(in Lift l)
        {
            int on = Yard.On(At.x, At.y, At.z);
            float x = At.x - l.At.x, z = At.z - l.At.z;
            if (on >= 0 && l.Set && l.On >= 0 && !walled && l.On != on && l.Stand >= 1f && At.y >= 1f && x * x + z * z > 4f) Events.Add(new Made { Kind = Kind.Gap, Step = l.Step, At = l.At });
        }

        // ---------------------------------------------------------------- walls

        void Catch(int w, bool up, float px, float pz)
        {
            var b = Yard.Boxes[w >> 2]; var n = Out(w);
            wall = last = w; walled = true;
            const float h = Rules.Half + 0.02f;
            switch (w & 3) { case 0: At.x = b.X1 + h; break; case 1: At.x = b.X0 - h; break; case 2: At.z = b.Z1 + h; break; default: At.z = b.Z0 - h; break; }
            if (up)
            {
                Vel = new Vector3(0f, Mathf.Max(Vel.y, Rules.UpSpeed), 0f);
                Yaw = Mathf.Atan2(-n.x, -n.y);
                Be(Mode.Up);
                return;
            }
            float ax = Mathf.Abs(n.y), az = Mathf.Abs(n.x), s = px * ax + pz * az < 0f ? -1f : 1f;
            Vel = new Vector3(ax * s * Rules.WallSpeed, Mathf.Clamp(Vel.y * 0.4f + 1.3f, 0.8f, 3f), az * s * Rules.WallSpeed);
            Yaw = Mathf.Atan2(Vel.x, Vel.z);
            Side = -n.x * Mathf.Cos(Yaw) + n.y * Mathf.Sin(Yaw) < 0f ? -1 : 1;
            Be(Mode.Wall); Say(Kind.WallRun);
        }

        void OnTheWall(in Pad pad)
        {
            if (jumpBuf > 0f && Since > 0.08f) { jumpBuf = 0f; Kick(Kind.WallKick); return; }
            Vel.y -= Rules.WallFall * Dt;
            Slip(Rules.Tall, 0f);
            At.y += Vel.y * Dt; Stride = Mathf.Repeat(Stride + Rules.WallSpeed * Dt * 1.9f, Round);
            float f = Yard.Floor(At.x, At.z, At.y + 0.3f);
            if (At.y <= f) { At.y = f; Vel.y = 0f; Be(Mode.Run); return; }
            if (pad.Hold && Since <= Rules.WallTime && Near() == wall && Speed >= 2f) return;
            var n = Out(wall);
            Vel.x += n.x * 1.2f; Vel.z += n.y * 1.2f; Vel.y = Mathf.Max(Vel.y, 1.5f);
            wallOff = 0.16f; air = coyote = 0f; Be(Mode.Air);
        }

        void GoingUp(in Pad pad)
        {
            if (pad.Flip) { Kick(Kind.WallFlip); return; }
            if (jumpBuf > 0f && Since > 0.1f) { jumpBuf = 0f; Kick(Kind.WallKick); return; }
            Vel.y -= Rules.UpFall * Dt; Stride = Mathf.Repeat(Stride + 7f * Dt * 1.9f, Round);
            if (Yard.Free(At.x, At.y + Vel.y * Dt, At.z)) At.y += Vel.y * Dt; else Vel.y = 0f;
            if (Top(wall) - At.y <= Rules.Reach && Since > 0.1f && -Vector2.Dot(pad.Move, Out(wall)) > 0.4f && PullUp(wall)) return;
            if (Since > Rules.UpTime || !pad.Hold) { wallOff = 0.2f; air = coyote = 0f; Be(Mode.Air); }
        }

        /// <summary>Away from the wall. A wall flip goes over backwards.</summary>
        void Kick(Kind kind)
        {
            var n = Out(wall);
            float keep = Mode == Mode.Wall || Speed > 3f ? 0.92f : 0f;
            Vel = new Vector3(Vel.x * keep + n.x * Rules.KickOut, Rules.KickUp, Vel.z * keep + n.y * Rules.KickOut);
            last = wall; wallOff = air = coyote = 0f; walled = cut = true;
            Yaw = Mathf.Atan2(Vel.x, Vel.z);
            if (kind == Kind.WallFlip) { Flip = 0f; FlipKind = Kind.BackFlip; Yaw += Mathf.PI; }
            Be(Mode.Air); Say(kind);
        }

        bool PullUp(int w)
        {
            var n = Out(w);
            float top = Top(w), x = At.x - n.x * 0.75f, z = At.z - n.y * 0.75f, high = top - At.y;
            if (!Yard.Free(x, top + 0.02f, z)) return false;
            way = new Way { From = At, ToX = x, ToZ = z, Top = top, Long = 0.16f + 0.15f * high, DirX = -n.x, DirZ = -n.y, High = high };
            Yaw = Mathf.Atan2(-n.x, -n.y); Flip = -1f; Vel = default; Be(Mode.Mantle);
            if (top - (lift.Set ? lift.Stand : 0f) >= 1.2f) Say(Kind.Climb);
            else if (lift.Set && lift.On >= 0 && lift.On != w >> 2 && !walled && lift.Stand >= 1f) gapLater = true;
            return true;
        }

        void Climbing()
        {
            float k = Mathf.Min(1f, Since / way.Long), up = Mathf.Min(1f, k / 0.75f), on = Mathf.Clamp01((k - 0.55f) / 0.45f);
            At = new Vector3(Mathf.Lerp(way.From.x, way.ToX, on), Mathf.Lerp(way.From.y, way.Top + 0.01f, up), Mathf.Lerp(way.From.z, way.ToZ, on));
            if (k < 1f) return;
            Vel = new Vector3(way.DirX * 4.5f, 0f, way.DirZ * 4.5f); At.y = way.Top; Be(Mode.Run);
            if (gapLater) { gapLater = false; Gap(lift); }
        }

        // ---------------------------------------------------------------- rails

        bool Grind()
        {
            if (Vel.y > 1.5f || Flip >= 0f && Flip < Rules.FlipDone || Since < 0.1f) return false;
            for (int i = 0; i < Yard.Rails.Length; i++)
            {
                var r = Yard.Rails[i]; var d = r.B - r.A;
                float len = Mathf.Sqrt(d.x * d.x + d.z * d.z), k = ((At.x - r.A.x) * d.x + (At.z - r.A.z) * d.z) / (len * len);
                if (k < -0.03f || k > 0.97f) continue;
                float ox = At.x - r.A.x - d.x * k, oz = At.z - r.A.z - d.z * k, y = r.A.y + d.y * k, along = (Vel.x * d.x + Vel.z * d.z) / len;
                if (ox * ox + oz * oz > 0.45f * 0.45f || At.y - y > 0.2f || At.y - y < -0.45f || Mathf.Abs(along) < 2f) continue;
                rail = i; railAt = Mathf.Clamp01(k); railDir = along < 0f ? -1f : 1f; railSpeed = Mathf.Max(6.2f, Mathf.Abs(along));
                Flip = -1f; walled = true; last = -1; Yaw = Mathf.Atan2(d.x * railDir, d.z * railDir);
                Be(Mode.Rail); Say(Kind.Rail);
                return true;
            }
            return false;
        }

        void OnTheRail()
        {
            var r = Yard.Rails[rail]; var d = r.B - r.A;
            float len = Mathf.Sqrt(d.x * d.x + d.z * d.z);
            railSpeed = Mathf.Clamp(railSpeed - railDir * d.y / len * 6f * Dt, 3f, 9.5f);
            railAt += railDir * railSpeed * Dt / len;
            At = r.A + d * Mathf.Clamp01(railAt);
            Vel = new Vector3(d.x / len * railDir * railSpeed, 0f, d.z / len * railDir * railSpeed);
            bool off = jumpBuf > 0f;
            if (!off && railAt > 0f && railAt < 1f) return;
            TakeOff(); walled = cut = true; lift.Stand = 0f;
            jumpBuf = air = coyote = 0f; Vel.y = off ? 6.4f : 1.5f; At.y += 0.05f; Be(Mode.Air);
        }
    }
}
