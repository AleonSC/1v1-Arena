using UnityEngine;

namespace Moon.Sim
{
    /// <summary>
    /// Getting about: running, and everything a wall, a roof, a rope or a post is good for. The moves and much of their
    /// tuning come from RE4R's parkour: every move on a set course starts at the speed you come in with and hands its own
    /// back to your run, so nothing stops you on the way.
    /// </summary>
    public sealed partial class Ninja
    {
        float jumpAsked = 9f, duckAsked = 9f, offGround, breathWait, carry, regrab, wallAgain, slideEnded = 9f, vaultEnded = 9f;
        /// <summary>leapt: it has had its second jump, and has to touch something before the next.</summary>
        bool wallUsed, jumped, climbing, dashWas, dodges, leapt;
        /// <summary>crouched: down until the next tap. tapping: sneak was just pressed, and may turn out to be a tap. calledOff: that press ended a blink instead.</summary>
        bool crouched, tapping, calledOff;
        float sneakFor;
        int chain, passLine = -1;
        float slideSpeed, passFor;
        Vector3 lastWall, slideWay;

        // The course being followed
        Vector3 from, to, into, exit, bulge;
        float pathTime, rise, apex, lift;
        bool falls;

        // A leap that is meant to end somewhere
        float leapFor;

        /// <summary>How far on this side of the middle of the outer wall the world ends.</summary>
        const float Rim = 0.14f;

        static Vector3 Flat(Vector3 v) => World.Flat(v);
        static float Across(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// <summary>One step of moving. pad: what is asked for; when it can't do as it's told, that's nothing.</summary>
        public void Move(in Pad pad, float dt)
        {
            ModeFor += dt;
            jumpAsked = pad.Jump ? 0f : jumpAsked + dt;
            duckAsked = pad.Duck ? 0f : duckAsked + dt;
            regrab = Mathf.Max(0f, regrab - dt);
            wallAgain = Mathf.Max(0f, wallAgain - dt);
            passFor = Mathf.Max(0f, passFor - dt);
            slideEnded += dt;
            vaultEnded += dt;
            if (!Alive) { Fallen(dt); return; }

            Vector3 wish = Vector3.ClampMagnitude(Right * pad.Move.x + Forward * pad.Move.y, 1f), was = Pos;
            bool fresh = pad.Dash && !dashWas;
            dashWas = pad.Dash;
            Breathe(pad, wish, dt);
            if (fresh && pad.Guard) Dodge(wish);
            Crouch(pad, dt);
            switch (Mode)
            {
                case Mode.Ground: OnGround(pad, wish, dt); break;
                case Mode.Air: InAir(pad, wish, dt); break;
                case Mode.Path: OnPath(pad, dt); break;
                case Mode.WallUp: UpWall(pad, wish, dt); break;
                case Mode.Hang: Hanging(pad, wish, dt); break;
                case Mode.WallRun: AlongWall(pad, wish, dt); break;
                case Mode.WallSlide: DownWall(pad, wish, dt); break;
                case Mode.Slide: Sliding(pad, wish, dt); break;
                case Mode.Roll: Rolling(pad, wish, dt); break;
                case Mode.Line: Balancing(pad, wish, dt); break;
                case Mode.Hook: OnHook(pad, dt); break;
            }
            // The wall round the village can be stood on, but there is nothing beyond it: whoever comes too far falls back in, not into it.
            if (Mode != Mode.Line) Pos = Within(Pos);
            // However it was squeezed: never to the other side of anything.
            if (Mode != Mode.Path && Mode != Mode.Line && !Stays(was)) { Pos = was; Vel = Vector3.zero; }
            Turn(wish, dt);
        }

        static Vector3 Within(Vector3 p) => new Vector3(Mathf.Clamp(p.x, -Village.X + Rim, Village.X - Rim), p.y, Mathf.Clamp(p.z, -Village.Z + Rim, Village.Z - Rim));

        /// <summary>From where it was a step ago to where it is now, up or down first, without going through something solid.</summary>
        bool Stays(Vector3 was)
        {
            var stops = IsShadow ? Through.Paper : Through.Panels;
            Vector3 up = Vector3.up * (IsShadow ? 0.2f : 0.6f), a = was + up, b = Pos + up;
            if (World.Clear(a, b, stops)) return true;
            Vector3 over = new Vector3(a.x, b.y, a.z), under = new Vector3(b.x, a.y, b.z);
            return World.Clear(a, over, stops) && World.Clear(over, b, stops) || World.Clear(a, under, stops) && World.Clear(under, b, stops);
        }

        // ------------------------------------------------------------------ breath, and which way to face

        void Breathe(in Pad pad, Vector3 wish, float dt)
        {
            bool can = Poison <= 0f && Hobbled <= 0f && !IsShadow && !Guarding && !Attacking && Free;
            bool was = Dashing;
            Dashing = pad.Dash && can && wish.sqrMagnitude > 0.1f && (was ? Breath > 0f : Breath > Rules.DashCost * 1.5f);
            if (Dashing)
            {
                if (!was)
                {
                    Breath -= Rules.DashCost;
                    // The first stride is the quickest: enough to get out of the way of something.
                    if (Mode == Mode.Ground) { Vel = Flat(wish) * Mathf.Max(Across(Vel), Rules.Dash * 0.85f * Pace); sim.Cue(CueKind.Dash, Who, Pos); }
                }
                if (Mode == Mode.Ground || Mode == Mode.WallUp || Mode == Mode.Line) Breath -= dt / Rules.Breath;
                breathWait = Rules.BreathWait;
                Breath = Mathf.Max(0f, Breath);
            }
            else if ((breathWait -= dt) <= 0f) Breath = Mathf.Min(1f, Breath + dt / Rules.BreathBack);
        }

        /// <summary>
        /// A tap of sneak and it stays down, until the next tap; held any longer it's down for just as long as that.
        /// It gets up by itself to dash, or when it leaves the ground: also into a slide, so a tap that starts one only does that.
        /// </summary>
        void Crouch(in Pad pad, float dt)
        {
            sneakFor += dt;
            if (pad.Duck && !calledOff) { tapping = !crouched; crouched = false; sneakFor = 0f; }
            calledOff = false;
            if (Mode != Mode.Ground || Dashing || Held) crouched = tapping = false;
            if (!tapping || pad.Sneak) return;
            crouched = sneakFor < Rules.SneakTap;
            tapping = false;
        }

        void Turn(Vector3 wish, float dt)
        {
            Vector3 way;
            if (Mode == Mode.WallUp || Mode == Mode.Hang || Mode == Mode.WallSlide) way = -Wall;
            else if (Mode == Mode.Path) way = Flat(exit);
            else if (Mode == Mode.WallRun || Mode == Mode.Slide || Mode == Mode.Roll || Mode == Mode.Hook) way = Flat(Vel);
            else if (Attacking || Act == Act.Throw) way = strike;
            else if (Guarding || Aiming) way = Forward;
            else if (Held) way = Vector3.zero;
            else if (wish.sqrMagnitude > 0.02f) way = Squared() && !Dashing ? Forward : Flat(wish);
            else way = Squared() ? Forward : Vector3.zero;
            if (way == Vector3.zero) return;
            float to = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            Face = Mathf.MoveTowardsAngle(Face, to, (Attacking ? 1400f : 780f) * dt);
        }

        /// <summary>Close to somebody it can see: it keeps its front to where it looks, and steps sideways.</summary>
        bool Squared()
        {
            var other = sim.Ninjas[1 - Who];
            return other.Alive && other.Unseen < 0.5f && (other.Pos - Pos).sqrMagnitude < 36f && Vector3.Dot(Flat(other.Pos - Pos), Forward) > 0.3f;
        }

        // ------------------------------------------------------------------ shifting the body

        Vector3 touched;
        int touchedLeaf;
        bool bumped;

        /// <summary>Moves it by so much, round what is in the way. Velocity into a wall is lost.</summary>
        void Shift(Vector3 by, float over)
        {
            touched = Vector3.zero;
            touchedLeaf = -1;
            bumped = false;
            int n = Mathf.Max(1, Mathf.CeilToInt(by.magnitude / 0.14f));
            for (int i = 0; i < n; i++)
            {
                Pos += by / n;
                if (!World.Push(ref Pos, over, Size, Rules.Radius, IsShadow, out var wall, out int leaf, out bool head)) continue;
                if (wall != Vector3.zero)
                {
                    touched = wall;
                    if (leaf >= 0) touchedLeaf = leaf;
                    float against = Vector3.Dot(Vel, wall);
                    if (against < 0f) Vel -= new Vector3(wall.x, 0f, wall.z) * against;
                }
                if (head) { bumped = true; if (Vel.y > 0f) Vel.y = 0f; }
            }
            if (touchedLeaf >= 0) sim.Pressed(this, touchedLeaf, by);
        }

        /// <summary>Nobody hurries until somebody has been noticed.</summary>
        float Pace => sim.Combat ? 1f : Rules.Creep;

        float Speed(bool dash)
        {
            float s = IsShadow ? Rules.ShadowSpeed : Attacking || Act == Act.Throw ? Rules.Sneak : Guarding ? Rules.Guarding : Sneaking ? Rules.Sneak * (sim.Combat ? 1f : Rules.CreepSneak) : (dash ? Rules.Dash : Rules.Run) * Pace;
            if (Wading && !IsShadow) s *= Rules.Wade;
            if (Poison > 0f) s *= Rules.PoisonSlow;
            if (Hobbled > 0f) s *= Rules.SpikeSlow;
            return s;
        }

        // ------------------------------------------------------------------ on the ground

        void OnGround(in Pad pad, Vector3 wish, float dt)
        {
            Sneaking = (pad.Sneak || crouched) && !Dashing && !IsShadow;
            Wading = Pos.y < World.Place.Water - 0.1f;
            offGround = 0f;
            wallUsed = jumped = climbing = false;
            chain = 0;
            float v = Across(Vel);

            // Down into a slide, off a run; while they creep only off a dash
            if (duckAsked < 0.15f && v > (sim.Combat ? Rules.Run : Rules.Dash * Pace) * 0.85f && !Wading && !Attacking) { StartSlide(Flat(Vel), v, Mathf.Lerp(0.3f, 1f, slideEnded / 0.9f)); return; }

            float top = Speed(Dashing);
            Vector3 flat = new Vector3(Vel.x, 0f, Vel.z);
            if (lunge > 0f) { flat = strike * lunge; }
            else if (Held || Act == Act.Kill) flat = Vector3.MoveTowards(flat, Vector3.zero, 16f * dt);
            else
            {
                // What it came in with, off a roof or out of a slide, wears off slowly as long as it keeps going that way.
                if (carry > top && wish.sqrMagnitude > 0.3f && Vector3.Dot(wish, flat) > 0f && !Sneaking && !Guarding)
                {
                    carry -= (Dashing ? 2.5f : 9f) * dt;
                    top = Mathf.Max(top, carry);
                }
                else carry = 0f;
                Vector3 want = wish * top;
                flat = Vector3.MoveTowards(flat, want, (want.sqrMagnitude > flat.sqrMagnitude * 0.9f ? Rules.Accel : Rules.Brake) * dt);
            }
            Vel = new Vector3(flat.x, 0f, flat.z);

            if (Free && !Attacking)
            {
                bool asked = jumpAsked < 0.15f, pushes = wish.sqrMagnitude > 0.3f;
                Vector3 way = pushes ? Flat(wish) : Forward;
                // Over it, or up it. With Space or the dash held it does the low ones by itself.
                if (asked && Over(way, v, true)) return;
                if (pushes && v > 3f * Pace && (pad.JumpHeld || Dashing || IsShadow) && Over(way, v, IsShadow)) return;
                if (asked) { Leap(wish, v); return; }
                // Dashing, or as a shadow, straight at something tall: up it.
                if (pushes && (Dashing || IsShadow) && StartUp(way)) return;
            }

            Vector3 before = Pos;
            Shift(Vel * dt, Rules.Step);
            float y = World.Floor(Pos, Rules.Step + 0.05f, 0.5f, out _, out var stuff);
            if (y > before.y - 0.5f)
            {
                Pos.y = y;
                Under = Pos.y < World.Place.Water ? Stuff.Water : stuff;
                return;
            }
            // Nothing under its feet any more
            if (Sneaking && !Held)
            {
                // Careful steps stop at the edge; pushing on, it lets itself down and hangs there.
                Vector3 way = Flat(Pos - before);
                Pos = before;
                Vel = Vector3.zero;
                if (ModeFor > 0.25f && Vector3.Dot(way, wish) > 0.6f && y < before.y - 2f) LetDown(way);
                return;
            }
            if (OntoLine(Flat(Vel), 0.65f)) return;
            Go(Mode.Air);
        }

        /// <summary>Off the ground. Going for an edge close ahead it's a longer one; and one that all but reaches a post or a rope does reach it.</summary>
        void Leap(Vector3 wish, float v)
        {
            jumpAsked = 9f;
            bool lineBefore = Mode == Mode.Line;
            Vector3 way = wish.sqrMagnitude > 0.1f ? Flat(wish) : Vector3.zero;
            Vel.y = Rules.Jump * (Hobbled > 0f ? 0.7f : 1f);
            if (vaultEnded < 0.2f && way != Vector3.zero)
            {
                // Straight off the back of a vault: a launch.
                Vel = way * Mathf.Max(v, 9.4f) + Vector3.up * (Rules.Jump + 0.6f);
            }
            else if (way != Vector3.zero)
            {
                float speed = Mathf.Max(v, lineBefore ? 5.2f : 0f) * (Dashing ? 1.05f : 1f);
                if (EdgeAhead(way)) speed = Mathf.Max(speed, Mathf.Lerp(6f, 10.4f, Mathf.InverseLerp(Rules.Run * 0.5f, Rules.Dash * 0.9f, v)));
                Vel = way * Mathf.Min(speed, 11.5f) + Vector3.up * Vel.y;
                if (AimLeap(way, Mathf.Max(speed, 7.2f) + 1.4f, lineBefore ? 0.8f : 0.955f, out var to, out float time)) { Vel = to; leapFor = time; }
            }
            passLine = lineBefore ? LineOn : -1;
            passFor = 0.3f;
            jumped = true;
            Sneaking = false;
            offGround = 9f;
            Go(Mode.Air);
            sim.Cue(CueKind.Jump, Who, Pos);
        }

        /// <summary>The second jump: up, and wherever it wants to go now, whatever way it was going.</summary>
        void LeapAgain(Vector3 way, float v)
        {
            jumpAsked = 9f;
            leapFor = 0f;
            Vel.y = Rules.JumpAgain * (Hobbled > 0f ? 0.7f : 1f);
            if (way != Vector3.zero)
            {
                float speed = Mathf.Max(v * 0.9f, Speed(Dashing) * 0.8f);
                Vel = way * speed + Vector3.up * Vel.y;
                if (AimLeap(way, Mathf.Max(speed, 6f) + 1.2f, 0.955f, out var to, out float time)) { Vel = to; leapFor = time; }
            }
            leapt = jumped = true;
            offGround = 9f;
            sim.Cue(CueKind.Jump, Who, Pos, 1f);
        }

        /// <summary>The ground ends close ahead, with a real drop.</summary>
        bool EdgeAhead(Vector3 way)
        {
            float y = Pos.y;
            int open = 0;
            for (float d = 0.2f; d < 2.1f; d += 0.2f)
            {
                float at = World.Top(Pos.x + way.x * d, Pos.z + way.z * d, y + 0.5f);
                if (at > y - 1f) { y = at; open = 0; }
                else if (++open == 3) return true;
            }
            return false;
        }

        /// <summary>The jump that ends on a post, or on a rope or a pole it crosses, if one is about where this one is going.</summary>
        bool AimLeap(Vector3 way, float most, float narrow, out Vector3 vel, out float time)
        {
            vel = Vector3.zero;
            time = 0f;
            float best = float.MaxValue;
            for (int i = 0; i < World.Place.Lines.Count; i++)
            {
                var l = World.Place.Lines[i];
                if (i == LineOn && !l.Perch || l.Kind == LineKind.Rail) continue;
                int n = l.Perch ? 0 : Mathf.CeilToInt(l.Long * 1.5f);
                for (int k = 0; k <= n; k++)
                {
                    Vector3 p = l.At(n == 0 ? 0f : (float)k / n), off = p - Pos;
                    float far = Across(off), dot = Vector3.Dot(Flat(off), way);
                    if (far < 1.1f || far > 8.5f || dot < narrow || off.y < -4.5f || off.y > 1.25f) continue;
                    float score = far + (1f - dot) * 30f + Mathf.Abs(off.y) * 0.3f;
                    if (score >= best || !Reaches(off, most, out var u, out float t)) continue;
                    if (!World.Clear(Pos + Vector3.up * 1.2f, p + Vector3.up * 1f, Through.Lattice)) continue;
                    best = score;
                    vel = u;
                    time = t;
                }
            }
            return best < float.MaxValue;
        }

        /// <summary>The flattest jump that comes down there.</summary>
        static bool Reaches(Vector3 off, float most, out Vector3 vel, out float time)
        {
            vel = Vector3.zero;
            time = 0f;
            for (float up = 3.5f; up <= Rules.Jump + 0.05f; up += 0.6f)
            {
                float d = up * up - 2f * Rules.Gravity * off.y;
                if (d < 0f) continue;
                time = (up + Mathf.Sqrt(d)) / Rules.Gravity;
                vel = new Vector3(off.x, 0f, off.z) / time;
                if (vel.magnitude > most) continue;
                vel.y = up;
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ in the air

        void InAir(in Pad pad, Vector3 wish, float dt)
        {
            Sneaking = Wading = false;
            offGround += dt;
            leapFor -= dt;
            Vector3 flat = new Vector3(Vel.x, 0f, Vel.z);
            float v = flat.magnitude;
            if (leapFor <= 0f && Free)
            {
                // Speed above a run is kept while it pushes that way, and steering is slow.
                float top = Mathf.Max(Speed(Dashing), Dashing ? 0f : Rules.Run * 0.9f * Pace);
                Vector3 to = Vector3.MoveTowards(flat, wish * top, Rules.AirAccel * dt);
                if (v > top && Vector3.Dot(flat, wish) > 0f)
                {
                    float keep = Mathf.MoveTowards(v, top, 1.5f * dt);
                    if (to.magnitude < keep && to.sqrMagnitude > 0.01f) to = to.normalized * keep;
                }
                flat = to;
            }
            float g = Rules.Gravity * (IsShadow ? 0.8f : 1f);
            Vel = new Vector3(flat.x, Mathf.Max(Vel.y - g * dt, -Rules.Fall), flat.z);

            bool pushes = wish.sqrMagnitude > 0.2f;
            Vector3 way = pushes ? Flat(wish) : v > 1f ? flat / v : Forward;
            if (Free && !Attacking)
            {
                // Just off an edge it can still jump; and after a wall, off that.
                if (jumpAsked < 0.15f && !jumped && offGround < 0.15f) { Leap(wish, v); return; }
                bool wants = pad.JumpHeld || Dashing || IsShadow || Vel.y < 0f && pushes;
                if (wants && pushes && regrab <= 0f && !pad.Sneak)
                {
                    if (Over(way, v, true, 0.35f)) return;
                    if (v > 1f && Vector3.Dot(way, flat / v) < 0.98f && Over(flat / v, v, true, 0.35f)) return;
                    if ((pad.JumpHeld || Dashing) && StartAlong(flat, v)) return;
                    if (Vel.y > -9f && StartUp(way, pad.JumpHeld)) return;
                    if (Vel.y < -1f && StartDown(way)) return;
                }
                if (OntoLine(way, 0.5f)) return;
                // Once more, out of thin air. With the ground just below, the jump off that is the better one.
                if (jumpAsked < 0.15f && !leapt && !(Vel.y < 0f && Vel.y > -6f && World.Top(Pos.x, Pos.z, Pos.y + 0.1f) > Pos.y + Vel.y * 0.12f)) LeapAgain(pushes ? way : Vector3.zero, v);
            }

            float fall = -Vel.y, was = Pos.y;
            Shift(Vel * dt, 0.02f);
            if (Vel.y > 0f) return;
            float y = World.Floor(Pos, was - Pos.y + 0.35f, 0.02f, out _, out var stuff);
            if (y < Pos.y - 0.02f) return;
            Pos.y = y;
            Land(fall, stuff, pad, wish);
        }

        void Land(float fall, Stuff stuff, in Pad pad, Vector3 wish)
        {
            leapFor = 0f;
            Under = Pos.y < World.Place.Water ? Stuff.Water : stuff;
            Vector3 flat = new Vector3(Vel.x, 0f, Vel.z);
            float v = flat.magnitude;
            Vel = flat;
            Go(Mode.Ground);
            sim.Cue(Under == Stuff.Water ? CueKind.Splash : CueKind.Land, Who, Pos, fall);
            if (IsShadow) return;
            if (Under == Stuff.Straw) fall = Mathf.Min(fall, 6f);
            bool soft = pad.Sneak && v < Rules.Run * 0.8f;
            if (fall > 5f && !soft) sim.Noise(Who, Pos, Rules.HearLand * Mathf.InverseLerp(4f, 12f, fall));
            if (!Free) return;
            if (fall < 6f && jumpAsked < 0.15f) return; // straight up again
            if (duckAsked < 0.4f && v > 3.5f && fall < Rules.HardFrom && fall > 2.5f) { StartSlide(flat / v, v, 1f); return; }
            if (fall > Rules.RollFrom && (wish.sqrMagnitude > 0.1f || duckAsked < 0.4f))
            {
                // The roll takes the fall, and hands it on as speed.
                Vector3 way = v > 1f ? flat / v : wish.sqrMagnitude > 0.1f ? Flat(wish) : Forward;
                Vel = way * Mathf.Clamp(v, 5.5f, 9.5f);
                Go(Mode.Roll);
                sim.Cue(CueKind.Roll, Who, Pos);
                return;
            }
            if (fall > Rules.HardFrom) { Vel = flat * 0.2f; Daze(0.45f, Act.Stunned); return; }
            if (v > Rules.Run * Pace) carry = v;
        }

        /// <summary>Out of a guard and out of the way: nothing touches it for a moment.</summary>
        void Dodge(Vector3 wish)
        {
            if (Mode != Mode.Ground || Act != Act.None || IsShadow || Aiming || Wading || Poison > 0f || Hobbled > 0f || Breath < Rules.DodgeCost) return;
            Breath -= Rules.DodgeCost;
            breathWait = Rules.BreathWait;
            Guarding = Dashing = Sneaking = false;
            Vel = (wish.sqrMagnitude > 0.1f ? Flat(wish) : -Forward) * Rules.DodgeSpeed;
            safe = Mathf.Max(safe, Rules.DodgeSafe);
            Go(Mode.Roll);
            dodges = true;
            sim.Cue(CueKind.Dodge, Who, Pos, 1f, Flat(Vel));
            sim.Noise(Who, Pos, Rules.HearRun);
        }

        void Rolling(in Pad pad, Vector3 wish, float dt)
        {
            if (dodges)
            {
                if (!Slip(dt) || ModeFor < Rules.RollFor) return;
                Vel = Flat(Vel) * Rules.Guarding;
                Go(Mode.Ground);
                return;
            }
            float p = ModeFor / Rules.RollFor;
            Vector3 way = Flat(Vel);
            if (wish.sqrMagnitude > 0.1f) way = Vector3.RotateTowards(way, Flat(wish), 2.5f * dt, 0f);
            Vel = way * Mathf.Lerp(Mathf.Max(Across(Vel), 6f), 9f, p * 0.2f);
            if (!Slip(dt)) return;
            if (p < 1f) return;
            carry = 9f;
            Go(Mode.Ground);
        }

        /// <summary>Along the ground low down. False: there is none any more.</summary>
        bool Slip(float dt)
        {
            float was = Pos.y;
            Shift(Vel * dt, Rules.Step);
            float y = World.Floor(Pos, Rules.Step + 0.05f, 0.45f, out _, out var stuff);
            if (y < was - 0.45f) { Vel.y = 2.2f; jumped = true; offGround = 9f; Go(Mode.Air); return false; }
            Pos.y = y;
            Under = y < World.Place.Water ? Stuff.Water : stuff;
            return true;
        }

        void StartSlide(Vector3 way, float speed, float fresh)
        {
            duckAsked = 9f;
            slideWay = way;
            slideSpeed = Mathf.Min(speed + Mathf.Clamp(10.6f * Pace - speed, 0.4f, 2.6f) * fresh, 12.5f);
            Sneaking = false;
            Go(Mode.Slide);
            sim.Cue(CueKind.Slide, Who, Pos);
            sim.Noise(Who, Pos, Rules.HearRun);
        }

        void Sliding(in Pad pad, Vector3 wish, float dt)
        {
            if (wish.sqrMagnitude > 0.1f) slideWay = Vector3.RotateTowards(slideWay, Flat(wish), 1.6f * dt, 0f);
            // Roofs run away under you.
            float here = Pos.y, there = World.Top(Pos.x + slideWay.x * 0.5f, Pos.z + slideWay.z * 0.5f, Pos.y + 0.6f), grade = Mathf.Clamp((there - here) / 0.5f, -1f, 1f);
            if (there < here - 1f) grade = 0f;
            slideSpeed += (-grade * 16f - (ModeFor < 0.35f ? 2.2f : 7f)) * dt;
            slideSpeed = Mathf.Min(slideSpeed, 14f);
            bool under = !World.Free(Pos, Rules.Tall);
            if (under) slideSpeed = Mathf.Max(slideSpeed, 3.5f);
            Vel = slideWay * Mathf.Max(slideSpeed, 0f);
            if (jumpAsked < 0.15f && !under)
            {
                if (Over(slideWay, slideSpeed, true)) return;
                Leap(wish.sqrMagnitude > 0.1f ? wish : slideWay, slideSpeed + (ModeFor > 0.12f ? 0.8f : 0f));
                slideEnded = 9f;
                return;
            }
            if (!Slip(dt)) { slideEnded = 9f; return; }
            sim.SlideInto(this);
            bool stuck = touched != Vector3.zero && Vector3.Dot(touched, slideWay) < -0.7f;
            if (!under && (slideSpeed < (pad.Sneak ? 2.5f * Pace : Rules.Run * 0.95f * Pace) || ModeFor > 0.3f && !pad.Sneak && wish.sqrMagnitude > 0.1f && slideSpeed < Rules.Dash * 0.95f * Pace || stuck))
            {
                carry = slideSpeed;
                slideEnded = 0f;
                Go(Mode.Ground);
            }
        }

        // ------------------------------------------------------------------ on a set course

        static Vector3 Bend(Vector3 a, Vector3 va, Vector3 b, Vector3 vb, float u)
        {
            float u2 = u * u, u3 = u2 * u;
            return a * (2f * u3 - 3f * u2 + 1f) + va * (u3 - 2f * u2 + u) + b * (3f * u2 - 2f * u3) + vb * (u3 - u2);
        }

        static Vector3 Slope(Vector3 a, Vector3 va, Vector3 b, Vector3 vb, float u)
        {
            float u2 = u * u;
            return (b - a) * (6f * u - 6f * u2) + va * (3f * u2 - 4f * u + 1f) + vb * (3f * u2 - 2f * u);
        }

        /// <summary>
        /// Sets off for a spot, coming out at some speed. It takes up the speed it has now. high: how high the feet go; drop: fall off the far side.
        /// False: there is something in the way, and it stays as it is.
        /// </summary>
        bool Follow(Way way, Vector3 spot, Vector3 outAt, float high, float time, float up = 0f, bool drop = false, Vector3 round = default)
        {
            Way = way;
            from = Pos;
            to = spot;
            exit = outAt;
            bulge = round;
            falls = drop;
            pathTime = time;
            apex = Mathf.Max(high, to.y);
            rise = up > 0f ? up : time * 0.7f;
            // Any faster and the curve would overshoot and come back.
            float mean = Mathf.Max(Across(to - from), 0.05f) / time, ratio = exit.magnitude / mean;
            into = Vector3.ClampMagnitude(new Vector3(Vel.x, 0f, Vel.z), mean * Mathf.Sqrt(Mathf.Clamp(8.4f - ratio * ratio, 0f, 6.8f)));
            lift = Mathf.Clamp(Vel.y, -4f, 2.6f * Mathf.Max(0f, apex - from.y) / rise);
            if (!Passes())
            {
                // Too fast to get up before it's there: once more, from standing.
                into = Vector3.zero;
                if (!Passes()) return false;
            }
            Done = 0f;
            leapFor = 0f;
            jumpAsked = 9f;
            Go(Mode.Path);
            sim.Cue(way == Way.Vault ? CueKind.Vault : CueKind.Grab, Who, Grip);
            return true;
        }

        /// <summary>Nothing stops a body on a set course, so it only sets off if there's nothing in the way: no wall, no roof, no door.</summary>
        bool Passes()
        {
            if (Mathf.Abs(to.x) > Village.X + 0.1f || Mathf.Abs(to.z) > Village.Z + 0.1f) return false;
            // Every place it will be at, step by step
            int parts = Mathf.CeilToInt(pathTime / MoonSim.Dt);
            // The chest goes over an edge that the feet are still climbing up to.
            var stops = IsShadow ? Through.Paper : Through.Nothing;
            Vector3 up = Vector3.up * 0.95f, a = from + up;
            if (!World.Clear(from + Vector3.up * 0.2f, a, stops)) return false;
            for (int i = 1; i <= parts; i++)
            {
                Vector3 b = Within(Along(MoonSim.Dt * i, out _)) + up;
                if (!World.Clear(a, b, stops)) return false;
                a = b;
            }
            // And the legs don't end up on the other side of what the chest went over.
            return World.Clear(a, a + Vector3.down * 0.65f, stops);
        }

        Vector3 Along(float t, out Vector3 vel)
        {
            float u = Mathf.Clamp01(t / pathTime);
            Vector3 a = new Vector3(from.x, 0f, from.z), b = new Vector3(to.x, 0f, to.z);
            Vector3 p = Bend(a, into * pathTime, b, exit * pathTime, u) + bulge * Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.35f));
            vel = Slope(a, into * pathTime, b, exit * pathTime, u) / pathTime;
            t = Mathf.Min(t, pathTime);
            if (t < rise)
            {
                Vector3 lo = Vector3.up * from.y, hi = Vector3.up * apex, l = Vector3.up * (lift * rise);
                p.y = Bend(lo, l, hi, Vector3.zero, t / rise).y;
                vel.y = Slope(lo, l, hi, Vector3.zero, t / rise).y / rise;
            }
            else if (falls)
            {
                float f = t - rise;
                p.y = apex - 0.5f * Rules.Gravity * f * f;
                vel.y = -Rules.Gravity * f;
                if (p.y <= to.y) { p.y = to.y; vel.y = 0f; }
            }
            else
            {
                p.y = Mathf.Lerp(apex, to.y, Mathf.SmoothStep(0f, 1f, (t - rise) / Mathf.Max(pathTime - rise, 0.001f)));
                vel.y = 0f;
            }
            return p;
        }

        void OnPath(in Pad pad, float dt)
        {
            Done = Mathf.Clamp01(ModeFor / pathTime);
            Pos = Along(ModeFor, out Vel);
            // Space again on the way over: launch off it.
            if (Way == Way.Vault && jumpAsked < 0.15f && ModeFor > rise)
            {
                vaultEnded = 0f;
                Leap(Flat(exit), Across(exit));
                return;
            }
            if (ModeFor < pathTime) return;
            if (Way == Way.DropToHang) { Vel = Vector3.zero; Go(Mode.Hang); return; }
            Vector3 fast = exit;
            bool dropping = falls && Pos.y > to.y + 0.02f;
            float down = Vel.y;
            Vel = fast + Vector3.up * (dropping ? down : 0f);
            carry = fast.magnitude;
            if (Way == Way.Vault) vaultEnded = 0f;
            jumped = false;
            offGround = 9f;
            Go(dropping ? Mode.Air : Mode.Ground);
            if (!dropping) sim.Cue(CueKind.Land, Who, Pos, 2f);
        }

        /// <summary>Over whatever is ahead if it's low and thin, else up onto it if it can be reached (upToo).</summary>
        bool Over(Vector3 way, float speed, bool upToo, float more = 0f)
        {
            float reach = 0.55f + Rules.Radius + Mathf.Max(more, Mathf.Min(speed, 9f) * 0.09f), least = Mode == Mode.Air ? 0.25f : Rules.Step + 0.03f;
            if (!World.FindLedge(Pos, way, reach, least, upToo ? Rules.Reach + more : Rules.Vault, out var l)) return false;
            Grip = l.Lip;
            Wall = -l.In;
            float high = l.High;
            if (high <= Rules.Vault && speed > 2.5f && FarSide(l, speed, out var land, out float deep))
            {
                float far = Across(land - Pos), top = l.Lip.y + 0.1f, outAt = Mathf.Max(speed, 4.5f), time = 2f * far / (Mathf.Max(speed, 3f) + outAt);
                float up = time * Mathf.Clamp((l.Far + deep * 0.5f) / Mathf.Max(far, 0.1f), 0.25f, 0.8f), least2 = 0.1f + 0.1f * Mathf.Max(0f, top - Pos.y);
                if (up < least2) { time *= least2 / up; up = least2; }
                if (Follow(Way.Vault, land, Flat(l.In + way) * outAt, top, time, up, true)) return true;
            }
            if (!upToo && high > 0.95f) return false;
            // Coming at it fast it's quicker, and comes out over the top still running.
            float run = Mathf.Clamp01((speed - 3f) / 5f), keep = Mathf.Lerp(1f, 0.7f, Mathf.InverseLerp(0.6f, 2f, high));
            Vector3 on = l.In * Mathf.Max(1.6f, speed * keep);
            return Follow(Way.Climb, l.Stand, on, Mathf.Max(l.Lip.y, l.Stand.y), (0.22f + 0.14f * Mathf.Max(0f, high)) * Mathf.Lerp(1f, 0.72f, run) * (IsShadow ? 0.6f : 1f));
        }

        bool FarSide(in World.Ledge l, float speed, out Vector3 land, out float deep)
        {
            land = Vector3.zero;
            deep = 0f;
            for (float d = 0.2f; d <= 1.2f + 0.06f * speed; d += 0.15f)
            {
                Vector3 o = l.Lip + l.In * d;
                if (World.Top(o.x, o.z, l.Lip.y + 0.25f, true) > l.Lip.y - 0.3f) continue;
                deep = d;
                Vector3 p = o + l.In * 0.5f;
                p.y = World.Top(p.x, p.z, l.Lip.y);
                land = p;
                Vector3 above = p + Vector3.up * (l.Lip.y - p.y + 0.7f);
                return p.y < l.Lip.y - 0.35f && World.Free(p, Rules.Tall) && World.Clear(l.Lip + Vector3.up * 0.7f - l.In * 0.3f, above, Through.Nothing) && World.Clear(above, p + Vector3.up * 0.3f, Through.Nothing);
            }
            return false;
        }

        // ------------------------------------------------------------------ up a wall

        bool WallAhead(Vector3 way, float reach, out Hit wall, float high = 1.1f)
        {
            Vector3 a = Pos + Vector3.up * high;
            return World.Ray(a, a + way * reach, Through.Panels, out wall) && wall.Solid != null && Mathf.Abs(wall.Out.y) < 0.35f;
        }

        /// <summary>hands: it also takes hold of what is over a door or a paper wall.</summary>
        bool StartUp(Vector3 way, bool hands = false)
        {
            if (wallUsed || wallAgain > 0f && Vector3.Dot(lastWall, way) < -0.5f) return false;
            if (!WallAhead(way, Rules.Radius + 0.45f, out var w) && !(hands && WallAhead(way, Rules.Radius + 0.45f, out w, 1.95f))) return false;
            Vector3 o = Flat(w.Out);
            if (Vector3.Dot(-o, way) < 0.8f) return false;
            Vector3 high = Pos + Vector3.up * 2.1f;
            if (!World.Ray(high, high - o * (Rules.Radius + 0.9f), Through.Panels, out _) && !World.FindEave(Pos, -o, 3.2f, out _)) return false;
            Wall = o;
            Vel = Vector3.up * Mathf.Max(Vel.y, 1f);
            wallUsed = true;
            climbing = false;
            Go(Mode.WallUp);
            return true;
        }

        static readonly float[] holds = { 1f, 1.5f, 2f, 0.3f };

        void UpWall(in Pad pad, Vector3 wish, float dt)
        {
            Vector3 inward = -Wall;
            float push = Vector3.Dot(wish, inward);
            if (jumpAsked < 0.15f && ModeFor > 0.1f && push < 0.35f) { KickOff(wish); return; }
            if (pad.Duck || pad.Sneak && push < 0.1f || push < -0.4f) { LetGo(); return; }
            // The top, or the edge of a roof that sticks out: over it.
            if (World.FindLedge(Pos, inward, Rules.Radius + 0.5f, 0.3f, Rules.Reach, out var l))
            {
                Grip = l.Lip;
                if (pad.Sneak && World.Top(Pos.x, Pos.z, Pos.y + 0.3f) < l.Lip.y - 1.75f) { Pos.y = Mathf.MoveTowards(Pos.y, l.Lip.y - 1.75f, 3f * dt); Vel = Vector3.zero; if (Mathf.Abs(Pos.y - l.Lip.y + 1.75f) < 0.05f) Go(Mode.Hang); return; }
                float up = l.Lip.y - Pos.y;
                if (Follow(Way.Climb, l.Stand, inward * (Dashing ? 5f : 3f), Mathf.Max(l.Lip.y, l.Stand.y), (0.2f + 0.14f * up) * (Dashing || IsShadow ? 0.75f : 1f))) return;
            }
            if (World.FindEave(Pos, inward, IsShadow ? 3f : 2.75f, out l) && Round(l)) return;

            // Fast for the first few steps, then hand over hand, until the arms give out.
            float p = Mathf.Clamp01(ModeFor / Rules.RunUpFor), rate;
            climbing = p >= 1f;
            if (IsShadow) rate = Rules.ShadowSpeed * 0.8f;
            else if (!climbing) rate = Rules.RunUp * Mathf.Lerp(1.3f, 0.45f, p);
            else rate = push > 0.2f ? Rules.Climb : 0f;
            if (ModeFor > Rules.RunUpFor + Rules.ClimbFor && !IsShadow) { regrab = 0.5f; LetGo(); return; }
            Vector3 side = Vector3.Cross(Vector3.up, inward);
            // The wall in front of the chest, else of the hands (what is over a door), else of the feet.
            Hit h = default;
            float off = -1f;
            foreach (float y in holds)
            {
                Vector3 a = Pos + Vector3.up * y;
                if (!World.Ray(a, a + inward, Through.Panels, out h)) continue;
                off = Mathf.Max(0f, (h.At - a).magnitude) - Rules.Radius - 0.04f;
                break;
            }
            if (h.Solid == null) { LetGo(); return; }
            Vel = Vector3.up * rate + side * (Vector3.Dot(wish, side) * (climbing ? 1.6f : 2.4f)) + inward * Mathf.Clamp(off * 10f, -2f, 3f);
            Grip = h.At + Vector3.up * 0.9f;
            float low = Pos.y;
            Shift(Vel * dt, 0.02f);
            // Pushed down by what is overhead, it still doesn't go into the ground.
            if (Pos.y < low) Pos.y = Mathf.Max(Pos.y, World.Top(Pos.x, Pos.z, low + 0.1f));
            if (!bumped || World.FindEave(Pos, inward, 3.3f, out l) && Round(l) || ModeFor <= 0.12f) return;
            Vel.y = 0f;
            if (push < 0.5f || ModeFor > 1.2f) LetGo();
        }

        /// <summary>Out from under a roof and round its edge, if there's a way.</summary>
        bool Round(in World.Ledge l)
        {
            Grip = l.Lip;
            float up = Mathf.Max(0.4f, l.Lip.y - Pos.y);
            Vel.y = Mathf.Max(Vel.y, 2f);
            return Follow(Way.Eave, l.Stand, l.In * 2.6f, Mathf.Max(l.Stand.y, l.Lip.y + 0.05f), 0.3f + 0.13f * up + 0.1f * l.Far, 0f, false, -l.In * (l.Far + 0.55f));
        }

        void LetGo()
        {
            Vel = Wall * 0.8f + Vector3.up * Mathf.Min(Vel.y, 0f);
            jumped = true;
            offGround = 9f;
            Go(Mode.Air);
        }

        /// <summary>Off a wall, into the open or wherever it wants to go.</summary>
        void KickOff(Vector3 wish)
        {
            jumpAsked = 9f;
            Vector3 way = Flat(Wall + (Vector3.Dot(wish, Wall) > -0.2f ? wish : Vector3.zero));
            Vel = way * Rules.KickOut * 1.15f + Vector3.up * Rules.KickUp;
            if (AimLeap(way, 9f, 0.85f, out var aimed, out float time)) { Vel = aimed; leapFor = time; }
            lastWall = Wall;
            wallAgain = 0.7f;
            wallUsed = false;
            jumped = true;
            offGround = 9f;
            chain++;
            Go(Mode.Air);
            sim.Cue(CueKind.Kick, Who, Pos);
        }

        /// <summary>From the top of a wall down to hanging off its edge, face to it.</summary>
        void LetDown(Vector3 way)
        {
            Vector3 outside = Pos + way * 0.75f, y = Vector3.up * (Pos.y - 0.12f);
            Vector3 a = new Vector3(outside.x, y.y, outside.z);
            if (!World.Ray(a, a - way * 1.3f, Through.Panels, out var h) || h.Solid == null || Mathf.Abs(h.Out.y) > 0.4f) return;
            Wall = Flat(h.Out);
            Grip = new Vector3(h.At.x, Pos.y, h.At.z);
            Vector3 hang = Grip + Wall * (Rules.Radius + 0.04f) + Vector3.down * 1.75f;
            if (!World.Free(hang, 1.6f)) return;
            Follow(Way.DropToHang, hang, Vector3.zero, Pos.y, 0.42f, 0.02f, false, Wall * 0.25f);
        }

        void Hanging(in Pad pad, Vector3 wish, float dt)
        {
            Vector3 inward = -Wall;
            float push = Vector3.Dot(wish, inward);
            Vel = Vector3.zero;
            if (pad.Duck) { regrab = 0.45f; LetGo(); return; }
            if (ModeFor < 0.12f) return;
            if (jumpAsked < 0.15f && push < -0.2f) { KickOff(wish); return; }
            if ((jumpAsked < 0.15f || push > 0.5f && !pad.Sneak) && World.FindLedge(Pos, inward, 1.2f, 0.4f, 2.2f, out var l))
            {
                Grip = l.Lip;
                if (Follow(Way.Climb, l.Stand, inward * 2.2f, Mathf.Max(l.Lip.y, l.Stand.y), 0.4f)) return;
            }
            // Hand over hand along it
            Vector3 side = Vector3.Cross(Vector3.up, inward), to = Pos + side * (Vector3.Dot(wish, side) * 1.9f * dt);
            if (World.FindLedge(to, inward, 1.2f, 1.2f, 2.1f, out l) && Mathf.Abs(l.Lip.y - Grip.y) < 0.3f && World.Free(to + Vector3.up * 0.1f, 1.4f))
            {
                Vel = (to - Pos) / dt;
                Pos = new Vector3(to.x, l.Lip.y - 1.75f, to.z);
                Grip = l.Lip;
            }
        }

        // ------------------------------------------------------------------ along a wall, and down one

        bool StartAlong(Vector3 flat, float v)
        {
            if (v < Rules.WallRunMin || Vel.y < -7f || IsShadow) return false;
            Vector3 way = flat / v, side = Vector3.Cross(Vector3.up, way), chest = Pos + Vector3.up * 1.1f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 d = i == 0 ? side : i == 1 ? -side : (i == 2 ? way + side : way - side).normalized;
                if (!World.Ray(chest, chest + d * (Rules.Radius + 0.45f), Through.Panels, out var h) || h.Solid == null || Mathf.Abs(h.Out.y) > 0.2f) continue;
                Vector3 o = Flat(h.Out), along = Flat(way - o * Vector3.Dot(way, o));
                if (Vector3.Dot(along, way) < 0.55f || wallAgain > 0f && Vector3.Dot(o, lastWall) > 0.7f) continue;
                if (!World.Ray(Pos + Vector3.up * 1.7f, Pos + Vector3.up * 1.7f - o * 1f, Through.Panels, out _) || !World.Ray(chest + along * 0.7f, chest + along * 0.7f - o * 1f, Through.Panels, out _)) continue;
                Wall = o;
                Vel = along * Mathf.Min(Mathf.Max(v, 7f) + 0.6f * chain, 11f) + Vector3.up * Mathf.Clamp(Vel.y * 0.5f + 1.5f, 0.5f, 4f);
                Go(Mode.WallRun);
                sim.Cue(CueKind.Kick, Who, Pos);
                return true;
            }
            return false;
        }

        void AlongWall(in Pad pad, Vector3 wish, float dt)
        {
            Vector3 along = Flat(Vel);
            if (jumpAsked < 0.15f)
            {
                float v = Across(Vel);
                KickOff(Vector3.zero);
                if (leapFor <= 0f) Vel = along * (v * 0.85f) + Wall * 4.6f + Vector3.up * Rules.KickUp;
                return;
            }
            Vector3 chest = Pos + Vector3.up * 1.1f;
            bool there = World.Ray(chest, chest - Wall * 1f, Through.Panels, out var h) && h.Solid != null;
            if (!there || ModeFor > Rules.WallRunFor || Vector3.Dot(wish, along) < 0.1f || pad.Duck)
            {
                jumped = true;
                offGround = 9f;
                wallAgain = 0.4f;
                lastWall = Wall;
                Go(Mode.Air);
                return;
            }
            float p = ModeFor / Rules.WallRunFor, off = (h.At - chest).magnitude - Rules.Radius - 0.1f;
            Vel.y = Mathf.Max(Vel.y - Rules.Gravity * Mathf.Lerp(0.22f, 1f, p * p) * dt, -5f);
            Vector3 flat = along * Across(Vel) - Wall * Mathf.Clamp(off * 8f, -2.5f, 3f);
            float y = Vel.y;
            Vector3 keep = new Vector3(along.x, 0f, along.z) * Across(Vel);
            Vel = new Vector3(flat.x, y, flat.z);
            Shift(Vel * dt, 0.02f);
            bool blocked = touched != Vector3.zero && Vector3.Dot(touched, along) < -0.5f;
            Vel = keep + Vector3.up * y;
            Grip = h.At + Vector3.up * 0.3f;
            float floor = World.Floor(Pos, 0.3f, 0.02f, out _, out var stuff);
            if (Vel.y < 0f && floor > Pos.y - 0.02f) { Pos.y = floor; Land(-Vel.y, stuff, pad, wish); }
            else if (blocked) { Go(Mode.Air); wallUsed = false; }
        }

        bool StartDown(Vector3 way)
        {
            if (!WallAhead(way, Rules.Radius + 0.3f, out var w) || Vector3.Dot(-Flat(w.Out), way) < 0.6f) return false;
            Wall = Flat(w.Out);
            Go(Mode.WallSlide);
            return true;
        }

        void DownWall(in Pad pad, Vector3 wish, float dt)
        {
            if (jumpAsked < 0.15f) { KickOff(wish); return; }
            if (Vector3.Dot(wish, -Wall) < 0.3f || pad.Sneak || !WallAhead(-Wall, Rules.Radius + 0.5f, out var w)) { regrab = 0.3f; LetGo(); return; }
            Vel = new Vector3(0f, Vel.y < -2f ? Mathf.MoveTowards(Vel.y, -2f, 25f * dt) : Mathf.Max(Vel.y - Rules.Gravity * dt, -2f), 0f);
            Grip = w.At + Vector3.up * 0.6f;
            Shift(Vel * dt - Wall * (0.8f * dt), 0.02f);
            float y = World.Floor(Pos, 0.3f, 0.02f, out _, out var stuff);
            if (y > Pos.y - 0.02f) { Pos.y = y; Land(2f, stuff, pad, wish); }
        }

        // ------------------------------------------------------------------ on something thin

        /// <summary>Its feet are about on a rope, a pole or a post: onto it.</summary>
        bool OntoLine(Vector3 way, float reach)
        {
            if (Vel.y > 0.5f || duckAsked < 0.5f || IsShadow) return false;
            for (int i = 0; i < World.Place.Lines.Count; i++)
            {
                if (i == passLine && passFor > 0f) continue;
                var l = World.Place.Lines[i];
                float t = l.Nearest(Pos);
                Vector3 p = l.At(t), off = p - Pos;
                float r = l.Perch && leapFor > -0.2f ? reach + 0.15f : reach;
                if (Mathf.Abs(off.x) > r || Mathf.Abs(off.z) > r || Across(off) > r || off.y > 0.4f || off.y < Mathf.Min(-0.12f, Vel.y * 0.02f)) continue;
                if (World.Top(Pos.x, Pos.z, Pos.y + 0.3f) > p.y - 0.05f && !l.Perch) continue; // there's floor here anyway
                if (!World.Clear(Pos + Vector3.up * 0.9f, p + Vector3.up * 0.9f, Through.Panels)) continue; // some of them end in a wall
                // Rails and the tops of fences are only for those who mean to go along them.
                Vector3 going = new Vector3(Vel.x, 0f, Vel.z);
                if (l.Kind == LineKind.Rail && going.magnitude > 2.6f && Mathf.Abs(Vector3.Dot(going.normalized, Flat(l.B - l.A))) < 0.6f) continue;
                float along = l.Perch ? 0f : Vector3.Dot(going, Flat(l.B - l.A));
                LineOn = i;
                LineAt = t;
                Vel = Vector3.zero;
                lineSpeed = Mathf.Clamp(along, -Rules.Dash, Rules.Dash);
                onto = Pos - p;
                leapFor = 0f;
                Mode = Mode.Line;
                ModeFor = 0f;
                wallUsed = false;
                chain = 0;
                sim.Cue(CueKind.Perch, Who, p);
                return true;
            }
            return false;
        }

        float lineSpeed;
        Vector3 onto;

        void Balancing(in Pad pad, Vector3 wish, float dt)
        {
            var l = World.Place.Lines[LineOn];
            Sneaking = pad.Sneak;
            offGround = 0f;
            onto *= Mathf.Exp(-14f * dt);
            if (Held) { passLine = LineOn; passFor = 1f; Vel = Vector3.zero; jumped = true; offGround = 9f; Go(Mode.Air); return; }
            if (jumpAsked < 0.15f) { float v = Mathf.Abs(lineSpeed); Leap(wish, v); return; }
            if (pad.Duck)
            {
                passLine = LineOn;
                passFor = 0.6f;
                jumped = true;
                offGround = 9f;
                Vel = (wish.sqrMagnitude > 0.1f ? Flat(wish) : Forward) * 2.4f;
                Go(Mode.Air);
                return;
            }
            if (l.Perch) { lineSpeed = 0f; Vel = Vector3.zero; Pos = l.At(0f) + onto; return; }

            Vector3 way = Flat(l.B - l.A);
            float along = Vector3.Dot(wish, way), top = Rules.Line * Pace * (Dashing ? 1.4f : Sneaking ? 0.45f : 1f) * (Poison > 0f ? Rules.PoisonSlow : 1f);
            if (Guarding || Attacking) top *= 0.4f;
            lineSpeed = Mathf.MoveTowards(lineSpeed, Mathf.Abs(along) > 0.25f ? Mathf.Sign(along) * top * Mathf.Min(1f, Mathf.Abs(along) * 1.4f) : 0f, 26f * dt);
            float len = Mathf.Max(0.1f, Across(l.B - l.A)), before = LineAt;
            LineAt = LineAt + lineSpeed * dt / len;
            if (LineAt < 0f || LineAt > 1f)
            {
                // Off the end: onto whatever is there, else it stops, unless it means to go on.
                int s = LineAt < 0f ? -1 : 1;
                LineAt = Mathf.Clamp01(LineAt);
                Vector3 end = l.At(LineAt) + way * (0.4f * s);
                float y = World.Top(end.x, end.z, Pos.y + Rules.Step + 0.35f);
                if (along * s > 0.25f && NextLine(l, s)) return;
                if (along * s > 0.25f && y > Pos.y - 0.7f && World.Free(new Vector3(end.x, y, end.z), Rules.Low))
                {
                    Vel = way * lineSpeed;
                    Pos = new Vector3(end.x, y, end.z);
                    carry = Mathf.Abs(lineSpeed);
                    Go(Mode.Ground);
                    return;
                }
                if (along * s > 0.6f && l.Kind == LineKind.Rail) { Vel = way * lineSpeed; passLine = LineOn; passFor = 0.3f; Go(Mode.Air); return; }
                lineSpeed = 0f;
            }
            Vector3 p = l.At(LineAt), chest = Vector3.up * 0.9f;
            // Some of them end in a wall.
            if (lineSpeed != 0f && !World.Clear(l.At(before) + chest, p + chest + way * (0.25f * Mathf.Sign(lineSpeed)), Through.Panels)) { LineAt = before; lineSpeed = 0f; p = l.At(before); }
            Vel = (p - l.At(before)) / dt;
            Pos = p + onto;
            Under = l.Kind == LineKind.Rope ? Stuff.Straw : Stuff.Wood;
        }

        /// <summary>Rails and beams come in pieces: on to the next one.</summary>
        bool NextLine(Line on, int s)
        {
            Vector3 end = s < 0 ? on.A : on.B;
            for (int i = 0; i < World.Place.Lines.Count; i++)
            {
                var l = World.Place.Lines[i];
                if (l == on || l.Perch) continue;
                bool a = (l.A - end).sqrMagnitude < 0.02f, b = (l.B - end).sqrMagnitude < 0.02f;
                if (!a && !b) continue;
                LineOn = i;
                LineAt = a ? 0f : 1f;
                lineSpeed = Mathf.Abs(lineSpeed) * (a ? 1f : -1f);
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ on the hook

        Vector3 hookTo, hookIn;
        bool hookLedge;
        float hookStuck;

        /// <summary>Off along the line to where the hook bit. inward: into the wall there, or nothing.</summary>
        public void Reel(Vector3 at, bool ledge, Vector3 inward)
        {
            hookTo = at;
            hookIn = inward;
            hookLedge = ledge;
            hookStuck = 0f;
            Grip = at;
            LineOn = -1;
            Sneaking = false;
            Vel.y = Mathf.Max(Vel.y, 4f);
            Go(Mode.Hook);
        }

        void OnHook(in Pad pad, float dt)
        {
            Vector3 hand = Pos + Vector3.up * 1.5f, off = hookTo - hand;
            float far = off.magnitude;
            bool off2 = jumpAsked < 0.15f || pad.Duck;
            if (off2 || far < 1.15f || hookStuck > 0.25f || ModeFor > 2.2f)
            {
                jumped = true;
                offGround = 9f;
                wallUsed = false;
                Vector3 way = Flat(off);
                jumpAsked = 9f;
                // Up onto it: the way it came, or straight in where it hangs.
                for (int i = 0; i < 2 && !off2; i++, way = hookIn)
                {
                    if (way == Vector3.zero) continue;
                    Vector3 fast = Vel;
                    if (World.FindLedge(Pos, way, 1.9f, 0.1f, 2.7f, out var l))
                    {
                        Grip = l.Lip;
                        Vel = Vector3.ClampMagnitude(Vel, 6f);
                        if (Follow(Way.Climb, l.Stand, l.In * 5f, Mathf.Max(l.Lip.y, l.Stand.y), 0.34f)) return;
                    }
                    if (World.FindEave(Pos, way, 3f, out l) && Round(l)) return;
                    Vel = fast;
                }
                Vel = Vector3.ClampMagnitude(Vel, 12f) * 0.8f + Vector3.up * (off2 ? 4f : 2f);
                Go(Mode.Air);
                return;
            }
            Vel = Vector3.MoveTowards(Vel, off / far * Rules.HookSpeed, 75f * dt);
            Vector3 was = Pos, want = Vel;
            Shift(Vel * dt, 0.02f);
            hookStuck = (Pos - was).magnitude < want.magnitude * dt * 0.35f ? hookStuck + dt : 0f;
        }

        // ------------------------------------------------------------------ down for good

        void Fallen(float dt)
        {
            if (Mode == Mode.Path || Mode == Mode.Hook || Mode == Mode.Line || Mode == Mode.WallUp || Mode == Mode.Hang) Go(Mode.Air);
            Vel = new Vector3(Vel.x, 0f, Vel.z) * Mathf.Exp(-4f * dt) + Vector3.up * Mathf.Max(Vel.y - Rules.Gravity * dt, -Rules.Fall);
            float was = Pos.y;
            Shift(Vel * dt, 0.3f);
            float y = World.Floor(Pos, was - Pos.y + 0.4f, 0.02f, out _, out _);
            if (y >= Pos.y - 0.02f) { Pos.y = y; Vel.y = 0f; if (Mode != Mode.Ground) Go(Mode.Ground); }
            else if (Mode != Mode.Air) Go(Mode.Air);
        }
    }
}
