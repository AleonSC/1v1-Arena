using System;
using UnityEngine;

namespace Rainbow.Sim
{
    /// <summary>What a player does in one step. Move and Look are as in Controls.Fps.</summary>
    public struct Pad
    {
        public Vector2 Move, Look;
        /// <summary>Jump: pressed since the last step. Hug: held.</summary>
        public bool Jump, Hug, Glance;
    }

    public enum Doing : byte { Ground, Air, Climb, Mantle, Lost, Pour }

    /// <summary>One of the two on their own course: feet and hands. The sack only ever hears where it is held.</summary>
    public sealed class Runner
    {
        public readonly Course Course = new Course();
        public readonly Sack Sack = new Sack();

        public Doing Doing = Doing.Ground;
        public float DoingFor;
        /// <summary>The soles, in the course's own space.</summary>
        public Vector3 At, Vel;
        /// <summary>Which way they look (the camera) and which way the body faces, in degrees; 0 is along the course.</summary>
        public float Yaw, Pitch, Face;
        /// <summary>0 to 1: how tightly the sack is held.</summary>
        public float Hug;
        /// <summary>Seconds they can't do anything after a knock.</summary>
        public float Stunned;
        /// <summary>Steps taken, for the legs: one round is two of them. While climbing: hands.</summary>
        public float Stride;
        public bool Glance, Sliding, Braking;
        /// <summary>The last flag passed.</summary>
        public int Flag;
        /// <summary>Seconds the sack has been empty.</summary>
        public float EmptyFor;
        /// <summary>Emptied into the pot: how many coins there were, or -1.</summary>
        public int Banked = -1;
        public float Along => Doing == Doing.Pour ? 1f : Course.Along(At);

        public Action<Happening, Vector3, float> Tell = (a, b, c) => { };

        Solid ground;
        Climb wall;
        float side; // on a wall: x without the sway
        float since, wanted, lookedAgo = 9f, knockedAgo = 9f, lunge, lungeRest, lastGround, airborne;
        int kept;
        Vector2 lungeWay;
        Vector3 from;
        /// <summary>How the hands go from one hold to the next: carried overhead, on the back while climbing, over the pot.</summary>
        float climbing, pouring;
        Vector3 holdWas;

        /// <summary>Where the hands hold the sack, and how far it has gone from overhead to the back.</summary>
        public Vector3 Hold => holdWas;
        public float Climbing => climbing;
        public float Pouring => pouring;
        public Solid Ground => ground;

        public Runner()
        {
            At = Course.On(0);
            holdWas = At + Vector3.up * Overhead;
            Sack.Fill(holdWas);
            for (int i = 0; i < 120; i++) Sack.Step(holdWas, Vector3.zero, Vector3.up, 0f, 0f, 1f, false, Vector3.zero, Course, 1f / 60f);
            Sack.At = holdWas; Sack.Vel = Vector3.zero;
        }

        /// <summary>Puts them down somewhere, sack and all, with so many coins left at the most.</summary>
        public void Put(Vector3 at, int keep = Rules.Coins)
        {
            At = at; Vel = Vector3.zero;
            Face = Yaw = Pitch = Hug = Stunned = climbing = wanted = since = 0f;
            ground = null;
            lastGround = At.y;
            holdWas = At + Vector3.up * Overhead;
            Sack.Carry(holdWas, keep);
            Do(Doing.Ground);
        }

        static Vector3 Dir(float yaw) { float a = yaw * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); }

        void Do(Doing d) { Doing = d; DoingFor = 0f; }

        // ---------------------------------------------------------------- one step

        public void Step(Pad pad, float time, float dt)
        {
            DoingFor += dt; since += dt; knockedAgo += dt; lookedAgo += dt;
            Stunned = Mathf.Max(0f, Stunned - dt);
            lungeRest = Mathf.Max(0f, lungeRest - dt);
            Look(pad, dt);
            Course.Step(time, dt, Doing == Doing.Ground ? ground : null, At);

            bool hugs = pad.Hug && Doing != Doing.Pour && Doing != Doing.Lost;
            Hug = Mathf.MoveTowards(Hug, hugs ? 1f : 0f, dt / Rules.HugTime);
            wanted = pad.Jump ? Rules.JumpBuffer : Mathf.Max(0f, wanted - dt);
            Glance = pad.Glance;

            switch (Doing)
            {
                case Doing.Climb: OnWall(pad, time, dt); break;
                case Doing.Mantle: OverTheEdge(dt); break;
                case Doing.Lost: Rescued(); break;
                case Doing.Pour: Empty(dt); break;
                default: Free(pad, time, dt); break;
            }
            airborne = Doing == Doing.Air || Doing == Doing.Lost ? airborne + dt : 0f;
            Carry(time, dt);
        }

        void Look(Pad pad, float dt)
        {
            if (pad.Look.sqrMagnitude > 1e-6f) lookedAgo = 0f;
            Yaw = Mathf.Repeat(Yaw + pad.Look.x + 180f, 360f) - 180f;
            Pitch = Mathf.Clamp(Pitch + pad.Look.y, -35f, 40f);
            // Left alone, the view turns back along the course.
            if (lookedAgo < 1.3f) return;
            float back = Mathf.Clamp01((lookedAgo - 1.3f) / 0.6f) * 2.6f * dt;
            Yaw = Mathf.Lerp(Yaw, 0f, back);
            Pitch = Mathf.Lerp(Pitch, 0f, back);
        }

        // ---------------------------------------------------------------- on the ground and in the air

        void Free(Pad pad, float time, float dt)
        {
            Vector3 ahead = Dir(Yaw), right = Dir(Yaw + 90f);
            Vector3 wish = right * pad.Move.x + ahead * pad.Move.y;
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            if (Stunned > 0f) wish = Vector3.zero;
            bool on = Doing == Doing.Ground;
            float light = Mathf.Max(0f, 1f - Sack.Full), speed = Mathf.Lerp(Rules.Run + Rules.Lighter * light, on ? Rules.Hugging : Rules.HuggingInAir, Hug);

            float gust = on && At.z > Course.WindFrom && At.z < Course.WindTo ? Course.Wind(time) : 0f;
            if (on)
            {
                Vector3 floor = ground != null ? ground.VelAt(At) : Vector3.zero;
                floor.y = 0f;
                Sliding = ground != null && ground.Grip < 0.5f;
                if (Sliding) Slide(wish, dt);
                else
                {
                    Vector3 flat = new Vector3(Vel.x, 0f, Vel.z) - floor, need = wish * speed + new Vector3(gust * 1.9f, 0f, 0f) - flat;
                    float most = wish.sqrMagnitude < 0.01f ? Rules.Brake : Vector3.Dot(wish, flat) < -0.5f ? Rules.TurnBack : Rules.Accel;
                    if (Stunned > 0f) most *= 0.45f;
                    most *= 1f - 0.45f * Hug; // no sudden moves with the sack held tight
                    if (ground != null && ground.Way == Way.Roll)
                    {
                        // Small steps sideways, which cost nothing of what running takes, and feet that hold on the round side:
                        // or the log wins, whatever you press.
                        float grip = Rules.LogGrip * most / Rules.Accel * dt, lean = Mathf.Clamp((At.x - ground.At.x) / (ground.Half.x + Rules.Body), -0.8f, 0.8f);
                        need.x = Mathf.Clamp(Mathf.Clamp(wish.x * speed, -Rules.LogSide, Rules.LogSide) - flat.x, -grip, grip);
                        need.x -= Rules.Gravity * lean * Mathf.Sqrt(1f - lean * lean) * dt;
                        need.z = Mathf.Clamp(need.z, -most * dt, most * dt);
                    }
                    else
                    {
                        float n = need.magnitude;
                        if (n > most * dt) need *= most * dt / n;
                    }
                    Vel += need;
                    Stride += (new Vector3(Vel.x, 0f, Vel.z) - floor).magnitude * dt / 1.7f;
                }
            }
            else
            {
                Sliding = false;
                Vector3 flat = new Vector3(Vel.x, 0f, Vel.z), need = wish * speed - flat;
                float most = (wish.sqrMagnitude < 0.01f ? 0.35f : 1f) * Rules.AirAccel, n = need.magnitude;
                if (n > most * dt) need *= most * dt / n;
                Vel += need;
            }
            if (wish.sqrMagnitude > 0.04f)
            {
                float to = Mathf.Atan2(wish.x, wish.z) * Mathf.Rad2Deg;
                Face = Angle(Face, to, (on ? 620f : 260f) * dt);
            }

            if (wanted > 0f && Hug < 0.6f && Stunned <= 0f && (on || since < Rules.Coyote))
            {
                Vel.y = Rules.Jump + (ground != null ? Mathf.Max(0f, ground.VelAt(At).y) : 0f);
                wanted = 0f; since = 9f;
                Leave();
                Tell(Happening.Jump, At, 1f);
            }

            Vel.y -= Rules.Gravity * dt;
            float down = Vel.y;
            At += Vel * dt;
            Solid stand = Push(ref down);
            if (stand != null)
            {
                if (Doing == Doing.Air)
                {
                    if (stand.Bounce > 0f && down < -1f)
                    {
                        Vel.y = stand.Bounce;
                        since = 9f;
                        Tell(Happening.Bounce, At, stand.Bounce);
                        stand = null;
                    }
                    else if (down < -2f) Tell(Happening.Land, At, -down);
                }
                else if (stand.Bounce > 0f) { Vel.y = stand.Bounce; Tell(Happening.Bounce, At, stand.Bounce); stand = null; }
            }
            if (stand != null) { ground = stand; since = 0f; lastGround = At.y; if (Doing != Doing.Ground) Do(Doing.Ground); }
            else if (Doing == Doing.Ground) Leave();

            if (Doing == Doing.Ground) Notice();
            Grab(pad, time);
            if (At.y < lastGround - Rules.Lost) { Tell(Happening.Fall, At, 1f); Do(Doing.Lost); Vel = Vector3.zero; Toll(); }
        }

        void Leave() { if (Doing == Doing.Ground) Do(Doing.Air); }

        static float Angle(float a, float b, float most)
        {
            float d = Mathf.Repeat(b - a + 180f, 360f) - 180f;
            return Mathf.Repeat(a + Mathf.Clamp(d, -most, most) + 180f, 360f) - 180f;
        }

        /// <summary>Down the rainbow: gravity does the running. Steer with left and right, pull back to brake.</summary>
        void Slide(Vector3 wish, float dt)
        {
            Vector3 flat = Vel;
            float speed = flat.magnitude;
            Braking = wish.z < -0.3f || Hug > 0.5f;
            float slow = Rules.Gravity * (Braking ? Rules.SlideBrake : Rules.SlideFriction) + Rules.SlideDrag * speed * speed;
            if (speed > 0.01f) Vel -= flat / speed * Mathf.Min(speed, slow * dt);
            Vel.x += (wish.x * 4.5f - Vel.x) * Mathf.Min(1f, Rules.SlideSteer * 0.5f * dt);
            if (wish.z > 0.2f && Vel.z < 3.5f) Vel.z += Rules.Accel * 0.6f * dt;
        }

        /// <summary>Out of whatever the body has got into. Returns what it stands on, if anything. down: how fast it came down.</summary>
        Solid Push(ref float down)
        {
            Solid stand = null;
            float steepest = 0.62f;
            for (int round = 0; round < 3; round++)
            {
                bool touched = false;
                foreach (var s in Course.Near(At.z))
                {
                    if (!s.There) continue;
                    for (int ball = 0; ball < 3; ball++)
                    {
                        Vector3 mid = At + new Vector3(0f, ball == 0 ? Rules.Low : ball == 1 ? Rules.Middle : Rules.High, 0f);
                        float far = s.Distance(mid, out Vector3 n) - Rules.Body;
                        if (far >= 0f) continue;
                        touched = true;
                        if (s.Knocks) { Knock(s, n); continue; }
                        At -= n * far;
                        Vector3 v = Vel - s.VelAt(mid - n * Rules.Body);
                        float into = Vector3.Dot(v, n);
                        if (into < 0f)
                        {
                            if (into < -2.5f && n.y < 0.5f && ball > 0) Tell(Happening.Bump, mid - n * Rules.Body, -into);
                            Vel -= n * into;
                        }
                        if (ball == 0 && n.y > steepest) { stand = s; steepest = n.y; }
                    }
                }
                if (!touched) break;
            }
            // Down a slope or a sinking stone: keep the feet on it.
            if (stand == null && Doing == Doing.Ground && Vel.y <= 0.5f + (ground != null ? Mathf.Max(0f, ground.VelAt(At).y) : 0f))
            {
                Vector3 mid = At + new Vector3(0f, Rules.Low, 0f);
                foreach (var s in Course.Near(At.z))
                {
                    if (s.Knocks || !s.There) continue;
                    float far = s.Distance(mid, out Vector3 n) - Rules.Body;
                    if (far > 0.16f || n.y < 0.62f) continue;
                    At.y -= far / n.y;
                    Vector3 v = Vel - s.VelAt(At);
                    Vel -= n * Vector3.Dot(v, n);
                    stand = s;
                    break;
                }
            }
            return stand;
        }

        void Knock(Solid s, Vector3 away)
        {
            if (knockedAgo < 0.9f) return;
            knockedAgo = 0f;
            Vector3 way = s.Vel.sqrMagnitude > 1f ? new Vector3(s.Vel.x, 0f, s.Vel.z).normalized + away * 0.3f : away;
            float hard = Mathf.Lerp(1f, 0.42f, Hug);
            if (Doing == Doing.Climb)
            {
                Tell(Happening.Hit, At + Vector3.up, hard);
                if (Hug > 0.6f) { Vel = Vector3.down * 2f; return; } // holding on tight
                Do(Doing.Air);
                Vel = new Vector3(0f, -1f, -2.4f);
                Stunned = 0.45f;
                return;
            }
            Vel = new Vector3(way.x * 6.2f * hard, 3.6f * hard, way.z * 3f * hard + Mathf.Min(0f, Vel.z));
            Stunned = 0.55f * hard;
            Leave();
            Tell(Happening.Hit, At + Vector3.up, hard);
        }

        /// <summary>Flags, coins on the ground, the pot.</summary>
        void Notice()
        {
            if (Flag + 1 < Course.Flags.Count && At.z > Course.Flags[Flag + 1].z - 0.8f && At.y > Course.Flags[Flag + 1].y - 1f)
            {
                Flag++;
                Sack.Give(Course.On(Flag) + new Vector3(0f, 0.3f, 0.4f), Rules.FlagCoins);
                Tell(Happening.Flag, Course.On(Flag), Flag);
            }
            if (Hug < 0.5f && Stunned <= 0f) { int n = Sack.Pick(At); if (n > 0) Tell(Happening.Pick, At, n); }
            Vector3 d = Course.Pot - At; d.y = 0f;
            if (d.magnitude > 2.9f || Banked >= 0) return;
            Banked = Sack.Count;
            Do(Doing.Pour);
            from = At;
            Tell(Happening.Home, Course.Pot, Banked);
        }

        // ---------------------------------------------------------------- climbing

        void Grab(Pad pad, float time)
        {
            if (pad.Move.y < 0.25f || Stunned > 0f || knockedAgo < 0.5f) return;
            foreach (var c in Course.Climbs)
            {
                if (At.z < c.Z - 0.62f || At.z > c.Z + 0.2f || At.y < c.Bottom - 0.2f || At.y > c.Top - 0.5f) continue;
                float x = At.x - c.SwayAt(At.y, time);
                if (x < c.Left - 0.25f || x > c.Right + 0.25f) continue;
                x = Mathf.Clamp(x, c.Left, c.Right);
                if (!c.Holds(x, At.y + 0.7f)) continue;
                wall = c; side = x;
                lunge = 0f; Sliding = false;
                Do(Doing.Climb);
                Tell(Happening.Grab, At, 1f);
                return;
            }
        }

        void OnWall(Pad pad, float time, float dt)
        {
            Face = Angle(Face, 0f, 500f * dt);
            Vector2 want = Vector2.zero;
            if (Hug < 0.3f) want = new Vector2(pad.Move.x * Rules.ClimbSide, pad.Move.y * (pad.Move.y > 0f ? Rules.ClimbUp : Rules.ClimbDown));
            if (wanted > 0f && lungeRest <= 0f && Hug < 0.3f)
            {
                wanted = 0f;
                if (pad.Move.y < -0.5f) { Do(Doing.Air); Vel = new Vector3(0f, 1f, -2.6f); Tell(Happening.Jump, At, 0.5f); return; }
                lungeWay = Mathf.Abs(pad.Move.x) > 0.5f && pad.Move.y < 0.5f ? new Vector2(Mathf.Sign(pad.Move.x) * 0.85f, 0.15f) : new Vector2(pad.Move.x * 0.35f, 1f);
                lunge = Rules.LungeTime; lungeRest = Rules.LungeTime + Rules.LungeRest;
                Tell(Happening.Lunge, At, 1f);
            }
            var now = new Vector2(Vel.x, Vel.y);
            if (lunge > 0f)
            {
                lunge -= dt;
                now = lungeWay * Rules.Lunge;
                if (lunge <= 0f) { now *= 0.25f; if (!wall.Holds(side, At.y + 0.7f)) { Do(Doing.Air); Vel = new Vector3(0f, -0.5f, -1.2f); Tell(Happening.Slip, At, 1f); return; } }
            }
            else
            {
                if (want.sqrMagnitude > 0.01f)
                {
                    Stride += want.magnitude * dt / 1.25f;
                    float reach = Mathf.Sin(Stride * Mathf.PI * 2f); // hand over hand
                    want *= 0.5f + reach * reach;
                }
                now = Vector2.MoveTowards(now, want, 16f * dt);
            }

            float x = side + now.x * dt, y = At.y + now.y * dt;
            if (lunge <= 0f)
            {
                if (!wall.Holds(x, At.y + 0.7f)) { x = side; now.x = 0f; }
                if (!wall.Holds(x, y + 0.7f)) { y = At.y; now.y = 0f; }
            }
            side = Mathf.Clamp(x, wall.Left, wall.Right);
            Vector3 was = At;
            At = new Vector3(side + wall.SwayAt(y, time), y, Mathf.Lerp(At.z, wall.Z - Rules.Body - 0.04f, 1f - Mathf.Exp(-14f * dt)));
            Vel = new Vector3(now.x, now.y, 0f);
            lastGround = Mathf.Max(lastGround, At.y - 4f);
            foreach (var s in Course.Near(At.z))
                if (s.Knocks && s.There)
                    for (int ball = 0; ball < 3 && Doing == Doing.Climb; ball++)
                    {
                        float far = s.Distance(At + new Vector3(0f, 0.35f + 0.4f * ball, 0f), out Vector3 n) - Rules.Body;
                        if (far < 0f) Knock(s, n);
                    }
            if (Doing != Doing.Climb) return;
            if (At.y < wall.Bottom && now.y <= 0f && pad.Move.y < 0f) { At.y = wall.Bottom; Do(Doing.Air); Vel = new Vector3(0f, 0f, -1f); return; }
            if (At.y > wall.Top - 0.75f) { from = At; Do(Doing.Mantle); Tell(Happening.Mantle, At, 1f); }
        }

        void OverTheEdge(float dt)
        {
            const float takes = 0.5f;
            float t = Mathf.Min(1f, DoingFor / takes), up = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t * 1.5f)), on = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.7f - 0.7f));
            var to = new Vector3(Mathf.Clamp(from.x, -2.4f, 2.4f), wall.Top + 0.01f, wall.Z + 0.75f);
            Vector3 was = At;
            At = new Vector3(Mathf.Lerp(from.x, to.x, on), Mathf.Lerp(from.y, to.y, up), Mathf.Lerp(from.z, to.z, on));
            Vel = (At - was) / dt;
            if (t < 1f) return;
            Vel = new Vector3(0f, 0f, 1.5f);
            lastGround = At.y; ground = null; since = 0f;
            Do(Doing.Air);
        }

        // ---------------------------------------------------------------- down in the clouds, and at the pot

        /// <summary>What flew out on the way down goes back in: a fall costs the toll and no more.</summary>
        void Toll()
        {
            Sack.Gather(airborne);
            kept = Mathf.Max(1, Sack.Count - Rules.FallToll);
            Sack.Carry(holdWas, kept);
        }

        void Rescued()
        {
            if (DoingFor < Rules.Rescue) return;
            Sack.Gather(airborne);
            Put(Course.On(Flag), kept);
            Tell(Happening.Back, At, 1f);
        }

        void Empty(float dt)
        {
            Vector3 way = new Vector3(from.x - Course.Pot.x, 0f, Mathf.Min(-0.5f, from.z - Course.Pot.z)).normalized;
            Vector3 stand = Course.Pot + way * (Course.PotRadius + 0.42f), was = At;
            float t = Mathf.SmoothStep(0f, 1f, DoingFor / 0.55f);
            At = new Vector3(Mathf.Lerp(from.x, stand.x, t), Mathf.Lerp(from.y, stand.y, Mathf.Min(1f, t * 2f)), Mathf.Lerp(from.z, stand.z, t));
            Vel = (At - was) / dt;
            Face = Angle(Face, Mathf.Atan2(-way.x, -way.z) * Mathf.Rad2Deg, 420f * dt);
        }

        // ---------------------------------------------------------------- the hands

        /// <summary>Held on the hands above the head. Hugging it only changes the grip: pulled down in the air, it would leave its coins behind.</summary>
        const float Overhead = 1.42f;

        void Carry(float time, float dt)
        {
            if (Doing == Doing.Lost) return;
            bool wallNow = Doing == Doing.Climb || Doing == Doing.Mantle && DoingFor < 0.2f;
            climbing = Mathf.MoveTowards(climbing, wallNow ? 1f : 0f, dt / 0.6f);
            if (Doing == Doing.Pour) pouring = Mathf.MoveTowards(pouring, DoingFor > 0.45f ? 1f : 0f, dt / 1.5f);
            float c = Mathf.SmoothStep(0f, 1f, climbing), p = Mathf.SmoothStep(0f, 1f, pouring);

            Vector3 ahead = Dir(Face), hold = Vector3.up * Overhead;
            // On the back, by the neck, over one shoulder.
            Vector3 back = -ahead * 0.52f + Vector3.up * Mathf.Lerp(0.62f, 0.55f, Hug);
            hold = Vector3.Lerp(hold, back, c) + -ahead * (0.2f * Mathf.Sin(c * Mathf.PI));
            Vector3 up = Vector3.Normalize(Vector3.up - ahead * (0.12f * c));
            if (Doing == Doing.Pour)
            {
                hold = Vector3.Lerp(hold, ahead * 0.56f + Vector3.up * 1.44f, Mathf.Min(1f, p * 2f));
                up = Spun.Round(Dir(Face + 90f), Mathf.Clamp01(p * 1.6f - 0.35f) * 2.35f) * Vector3.up;
            }
            else if (Sliding) up = Vector3.Normalize(up - ahead * 0.22f); // leaning back

            Vector3 at = At + hold, vel = (at - holdWas) / dt;
            holdWas = at;
            Vector3 wind = Vector3.zero;
            if (At.z > Course.WindFrom && At.z < Course.WindTo && Doing != Doing.Climb) wind.x = Course.Wind(time) * 7f;
            int n = Sack.Step(at, vel, up, Hug, c, Doing == Doing.Pour ? 1.25f : (1f - 0.4f * c - 0.5f * Mathf.Sin(climbing * Mathf.PI)) * (1f - Mathf.Min(1f, Hug * 1.6f)), Doing == Doing.Air, wind, Course, dt);
            if (n > 0 && Doing != Doing.Pour) Tell(Happening.Spill, Sack.At + Sack.Up * Sack.High, n);
            if (n > 0 && Doing == Doing.Pour) Tell(Happening.Clink, Course.Pot, n);
        }
    }
}
