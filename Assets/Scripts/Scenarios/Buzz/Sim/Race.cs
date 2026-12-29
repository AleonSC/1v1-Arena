using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Buzz.Sim
{
    /// <summary>What a pilot does with their hands.</summary>
    public struct Stick
    {
        /// <summary>x: turn right, y: nose up. No longer than 1 each way.</summary>
        public Vector2 Fly;
        public bool Boost, Brake;

        /// <summary>Those that count even if they were only pressed for a moment: none, both are held.</summary>
        public const long Taps = 0;

        void Do(ref Press p) { p.Do(ref Boost); p.Do(ref Brake); p.Do(ref Fly, 16); }

        /// <summary>For the way to the host.</summary>
        public long Pack() { var p = Press.Packing(); Do(ref p); return p.All; }
        public static Stick Unpack(long all) { var s = new Stick(); var p = Press.Unpacking(all); s.Do(ref p); return s; }
    }

    /// <summary>What has become of a drone.</summary>
    public enum State { Flying, Tumbling, Held }

    /// <summary>One drone and all that is going on with it.</summary>
    public struct Drone
    {
        public Vector3 Pos, Vel;
        /// <summary>Which way its nose points: degrees to the right of +z, and up.</summary>
        public float Yaw, Pitch;
        public Vector2 Turning;
        public float Speed, Charge;
        /// <summary>How far along the course it is, laps and all, and the furthest it has been.</summary>
        public float S, Best;
        public State State;
        /// <summary>Seconds left of that, and of being safe from things that move.</summary>
        public float Left, Safe;
        public float Lost, Stuck, Shaving, Shaved, Fizz, Finished;
        public int Hoop, Crashes, Lap;
        public float HoopAt;
        public bool Boosting, Towing;
        public Stick Held;

        public bool Done => Finished > 0f;
        public bool Flying => State == State.Flying;
        public Vector3 Nose => Race.Way(Yaw, Pitch);

        public void Sync(Tape t)
        {
            t.Do(ref Pos); t.Do(ref Vel); t.Do(ref Yaw); t.Do(ref Pitch); t.Do(ref Speed); t.Do(ref Charge); t.Do(ref S); t.Do(ref Best);
            // Its state, the last hoop, laps and crashes, all in one number
            int all = (int)State | Hoop + 1 << 2 | Lap << 7 | Mathf.Min(Crashes, 255) << 10;
            t.Do(ref all);
            State = (State)Mathf.Min(all & 3, 2); Hoop = Mathf.Min(all >> 2 & 31, Course.Hoops) - 1; Lap = all >> 7 & 7; Crashes = all >> 10 & 255;
            t.Open();
            t.Rare(ref Turning); t.Rare(ref Left); t.Rare(ref Safe); t.Rare(ref Lost); t.Rare(ref Stuck); t.Rare(ref Shaving); t.Rare(ref Shaved); t.Rare(ref Fizz); t.Rare(ref Finished); t.Rare(ref HoopAt);
            t.Rare(ref Boosting); t.Rare(ref Towing); t.Rare(ref Held.Fly); t.Rare(ref Held.Boost); t.Rare(ref Held.Brake);
            t.Close();
        }
    }

    public enum Happening { Crash, Back, Scrape, Bump, Shave, Hoop, Lap, Finish, Drip, Reach, Swat, Lost, Steal }

    /// <summary>Something that has just happened, for whoever draws it and makes it heard.</summary>
    public struct Moment : IMoment
    {
        public Happening Kind;
        public int Who;
        public Vector3 At;
        /// <summary>How hard, or which: the hoop, the lap, the Kind of thing they hit.</summary>
        public float What;

        public void Sync(Tape t)
        {
            int all = (int)Kind << 1 | Who;
            t.Do(ref all);
            Kind = (Happening)Mathf.Clamp(all >> 1, 0, (int)Happening.Steal); Who = all & 1;
            t.Do(ref At); t.Do(ref What);
        }
    }

    /// <summary>
    /// The race itself: two drones, the house, and what moves about in it. No scene objects and no dice, so the same sticks always lead
    /// to the same race. That is what lets the joiner's machine run one of its own, a little ahead of the host's: see Online.cs.
    /// </summary>
    public sealed class Race : ITold<Moment>
    {
        const float Dt = Rules.Dt, Rad = Mathf.PI / 180f;
        /// <summary>That many of the latest events go over the line with the race.</summary>
        public const int Kept = 16;

        public readonly Drone[] D = new Drone[2];
        public readonly List<Moment> Events = new List<Moment>();
        /// <summary>The latest of them once more, numbered.</summary>
        public Moments<Moment> Moments { get; } = new Moments<Moment>(Kept);
        public readonly Solid House;
        public Cat Cat;
        public int Tick { get; private set; }
        public int Winner = -1;
        /// <summary>Time has run out: nobody steers any more.</summary>
        public bool HandsOff;
        /// <summary>It is about to begin, or has: for whoever draws it.</summary>
        public bool Soon;
        /// <summary>
        /// Whose race this is: -1 on the host's machine, where everything is decided. Anywhere else it is a guess of what the host's
        /// will be like in a moment, good for the player who sits there: 1 for the joiner, 2 for somebody who only watches. Then a
        /// drone that isn't theirs never crashes, gets wet or lost or is pushed aside, and nobody has won, before the host says so.
        /// </summary>
        public int Led = -1;
        bool Known(int i) => Led < 0 || Led == i;
        readonly List<Thing> near = new List<Thing>();

        public float Time => Tick * Dt;
        /// <summary>Who's ahead, or -1 while it's too close to tell.</summary>
        public int Leader => Winner >= 0 ? Winner : Mathf.Abs(D[0].Best - D[1].Best) < 0.05f ? -1 : D[0].Best > D[1].Best ? 0 : 1;

        public Race(Solid house)
        {
            House = house;
            for (int i = 0; i < 2; i++)
            {
                ref var d = ref D[i];
                d.S = d.Best = -1.6f;
                Course.Across(d.S, out var right, out _);
                d.Pos = Course.At(d.S) + right * (i == 0 ? -0.6f : 0.6f);
                Point(Course.Way(0f), out d.Yaw, out d.Pitch);
                d.Charge = Rules.StartCharge;
                d.Hoop = -1;
            }
        }

        // ---------------------------------------------------------------- little helpers

        public static Vector3 Way(float yaw, float pitch)
        {
            float c = Mathf.Cos(pitch * Rad);
            return new Vector3(Mathf.Sin(yaw * Rad) * c, Mathf.Sin(pitch * Rad), Mathf.Cos(yaw * Rad) * c);
        }

        public static void Point(Vector3 way, out float yaw, out float pitch)
        {
            yaw = Mathf.Atan2(way.x, way.z) / Rad;
            pitch = Mathf.Asin(Mathf.Clamp(way.y, -1f, 1f)) / Rad;
        }

        /// <summary>From a to b the short way round, -180 to 180.</summary>
        public static float Apart(float a, float b) { float d = Mathf.Repeat(b - a, 360f); return d > 180f ? d - 360f : d; }

        static float Ease(float speed) => 1f - Mathf.Exp(-speed * Dt);

        void Say(Happening kind, int who, Vector3 at, float what = 0f)
        {
            var m = new Moment { Kind = kind, Who = who, At = at, What = what };
            Events.Add(m); Moments.Add(m);
        }

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            Tick++;
            D[0].Held = HandsOff ? default : a; D[1].Held = HandsOff ? default : b;
            Prowl();
            for (int i = 0; i < 2; i++)
            {
                ref var d = ref D[i];
                d.Safe = Mathf.Max(0f, d.Safe - Dt);
                d.Fizz = Mathf.Max(0f, d.Fizz - Dt);
                switch (d.State)
                {
                    case State.Flying: Fly(i); break;
                    case State.Tumbling: Tumble(i); break;
                    default:
                        d.Vel = Vector3.zero; d.Speed = 0f;
                        if ((d.Left -= Dt) > 0f) break;
                        d.State = State.Flying; d.Speed = Rules.RestartSpeed; d.Vel = d.Nose * d.Speed; d.Safe = Rules.SafeTime;
                        break;
                }
            }
            Meet();
            for (int i = 0; i < 2; i++) Count(i);
        }

        void Fly(int i)
        {
            ref var d = ref D[i];
            var stick = d.Done ? default : d.Held;
            if (d.Done) stick.Brake = true;
            float x = Mathf.Clamp(stick.Fly.x, -1f, 1f), y = Mathf.Clamp(stick.Fly.y, -1f, 1f);

            // How fast.
            bool boost = stick.Boost && !stick.Brake && d.Charge > (d.Boosting ? 0f : 0.04f) && d.Fizz <= 0f;
            d.Boosting = boost;
            if (boost) d.Charge = Mathf.Max(0f, d.Charge - Rules.BoostUse * Dt);
            else d.Charge = Mathf.Min(1f, d.Charge + Rules.Trickle * Dt);
            float want = boost ? Rules.Boosted : stick.Brake || d.Fizz > 0f ? Rules.Braked : Rules.Cruise;
            var nose = d.Nose;
            want -= nose.y * Rules.Dive;
            Tow(i, ref want);
            d.Speed += (want - d.Speed) * Ease(want > d.Speed ? Rules.SpeedUp : Rules.SlowDown);
            if (Thick(d.Pos, d.S)) d.Speed -= d.Speed * Rules.Thicket * Dt;

            // Which way.
            Point(Wanted(d, new Vector2(x, y), stick.Brake, boost), out float toYaw, out float toPitch);
            float steep = 1f / Mathf.Max(0.36f, Mathf.Cos(d.Pitch * Rad)); // nose up, it has to turn further to look as far aside
            float most = stick.Brake ? Rules.BrakeTurn : 1f;
            var turn = new Vector2(Mathf.Clamp(Apart(d.Yaw, toYaw) * Rules.Follow, -Rules.Yaw * steep, Rules.Yaw * steep), Mathf.Clamp((toPitch - d.Pitch) * Rules.Follow, -Rules.Pitch, Rules.Pitch)) * most;
            d.Turning = Vector2.Lerp(d.Turning, turn, Ease(Rules.Answer));
            d.Yaw = Mathf.Repeat(d.Yaw + d.Turning.x * Dt, 360f);
            d.Pitch = Mathf.Clamp(d.Pitch + d.Turning.y * Dt, -Rules.Steepest, Rules.Steepest);

            d.Vel = Vector3.Lerp(d.Vel, d.Nose * d.Speed, Ease(Rules.Grip));
            d.Pos += d.Vel * Dt;
            Touch(i);
        }

        /// <summary>How far the stick turns it away from the course, as slopes: to the side and up.</summary>
        static Vector2 Reach(float s, bool brake, bool boost)
        {
            float a = Mathf.Lerp(Rules.Swing, Rules.SwingWide, (Course.Wide(s) - 3f) / 6f) * (brake ? Rules.BrakeTurn : boost ? Rules.BoostTurn : 1f) * Rad;
            return new Vector2(Mathf.Tan(a), Mathf.Tan(a * Rules.Lift));
        }

        static float Look(in Drone d) => d.S + 0.4f + d.Speed * Rules.Ahead;

        /// <summary>Where the nose should point, for a stick held like this.</summary>
        static Vector3 Wanted(in Drone d, Vector2 stick, bool brake, bool boost)
        {
            var way = Course.Way(Look(d));
            Course.Across(way, out var right, out var up);
            var reach = Reach(d.S, brake, boost);
            var off = d.Pos - Course.At(d.S);
            float far = off.magnitude, wide = Course.Wide(d.S);
            // Back to the line: gently with nobody steering, and firmly where it's about to get lost.
            float home = Rules.Home * (1f - Mathf.Clamp01(stick.magnitude * 2f)) + Rules.Edge * Mathf.Clamp01((far - wide * 0.6f) / (wide * 0.4f));
            var back = Vector2.ClampMagnitude(new Vector2(Vector3.Dot(off, right), Vector3.Dot(off, up)) * -home, 1f);
            return (way + right * (stick.x * reach.x + back.x) + up * (stick.y * reach.y + back.y)).normalized;
        }

        /// <summary>The stick that makes it fly that way, for the bot.</summary>
        public static Vector2 Steer(in Drone d, Vector3 to, bool brake, bool boost)
        {
            var way = Course.Way(Look(d));
            Course.Across(way, out var right, out var up);
            var reach = Reach(d.S, brake, boost);
            float along = Mathf.Max(0.2f, Vector3.Dot(to, way));
            return new Vector2(Mathf.Clamp(Vector3.Dot(to, right) / along / reach.x, -1f, 1f), Mathf.Clamp(Vector3.Dot(to, up) / along / reach.y, -1f, 1f));
        }

        /// <summary>In among the branches, where nobody was meant to fly.</summary>
        public static bool Thick(Vector3 p, float s)
        {
            const float x = 36f, z = 31f, top = 22.4f;
            if (p.y < 2.6f || p.y > top) return false;
            float r = 0.46f * (top - p.y);
            r = Mathf.Min(r, 7.4f);
            if ((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) > r * r) return false;
            return (p - Course.At(s)).sqrMagnitude > 1.25f * 1.25f; // a tunnel is cut through it for them
        }

        /// <summary>Right behind the rival there's less air in the way, and their charge comes over.</summary>
        void Tow(int i, ref float want)
        {
            ref var d = ref D[i]; ref var o = ref D[1 - i];
            float gap = o.S - d.S;
            if (!d.Done && !o.Done) want *= 1f + Mathf.Clamp((gap - Rules.ChaseFrom) * Rules.ChaseEach, 0f, Rules.ChaseMost);
            bool towed = d.Flying && o.Flying && !d.Done && !o.Done && gap > Rules.TowNear && gap < Rules.TowFar;
            if (towed)
            {
                Course.Across(d.S, out var right, out var up);
                var off = o.Pos - d.Pos;
                off -= Course.Way(d.S) * Vector3.Dot(off, Course.Way(d.S)) + (Course.At(o.S) - Course.At(d.S) - Course.Way(d.S) * Vector3.Dot(Course.At(o.S) - Course.At(d.S), Course.Way(d.S)));
                towed = off.sqrMagnitude < Rules.TowWide * Rules.TowWide;
            }
            if (towed)
            {
                want *= 1f + Rules.TowSpeed;
                float take = Mathf.Min(Rules.TowSteal * Dt, o.Charge);
                o.Charge -= take; d.Charge = Mathf.Min(1f, d.Charge + take);
                if (!d.Towing) Say(Happening.Steal, i, d.Pos);
            }
            d.Towing = towed;
        }

        // ---------------------------------------------------------------- hitting things

        /// <summary>How far to the nearest thing that stands still, and the way out. The house is only known near the course, but there's a floor everywhere.</summary>
        float Wall(Vector3 p, out Vector3 away)
        {
            float far = House.At(p, out away);
            if (p.y >= far) return far;
            away = Vector3.up;
            return p.y;
        }

        void Touch(int i)
        {
            ref var d = ref D[i];
            float gap = float.MaxValue;
            for (int n = 0; n < 3; n++)
            {
                float far = Wall(d.Pos, out var away) - Rules.Body;
                if (n == 0) gap = far;
                if (far >= 0f || away == Vector3.zero) break;
                d.Pos -= away * far;
                if (Knock(i, away, Vector3.zero, -1f)) return;
            }
            near.Clear();
            Things.Near(d.Pos, Time, Cat, near);
            foreach (var t in near)
            {
                float far = t.Far(d.Pos, out var away) - Rules.Body;
                gap = Mathf.Min(gap, far);
                if (far >= 0f || d.Safe > 0f) continue;
                if (t.Kind == Kind.Drip)
                {
                    if (d.Fizz > 0f || !Known(i)) continue;
                    d.Fizz = Rules.DripTime; d.Charge = Mathf.Max(0f, d.Charge - Rules.DripCharge); d.Boosting = false;
                    Say(Happening.Drip, i, t.A);
                    continue;
                }
                d.Pos -= away * far;
                if (Known(i) && t.Kind == Kind.Paw && Cat.T > Cat.Strike && Cat.T < Cat.Through) { Say(Happening.Swat, i, d.Pos); Crash(i, d.Vel * 0.3f + t.GoingAt(d.Pos) * 0.8f + Vector3.up * 2f, (float)t.Kind); return; }
                if (Knock(i, away, t.GoingAt(d.Pos), (float)t.Kind)) return;
            }

            // So close, and not a scratch.
            bool shave = gap >= 0f && gap < Rules.ShaveNear && d.Vel.sqrMagnitude > Rules.ShaveFrom * Rules.ShaveFrom && !d.Done;
            d.Shaved = shave ? 0.12f : Mathf.Max(0f, d.Shaved - Dt);
            if (d.Shaved > 0f)
            {
                if (d.Shaving == 0f) Say(Happening.Shave, i, d.Pos);
                d.Shaving += Dt;
                if (shave) d.Charge = Mathf.Min(1f, d.Charge + Rules.ShaveCharge * Dt);
            }
            else d.Shaving = 0f;
        }

        /// <summary>Runs into something that moves by itself at `going`. True if that was the end of it.</summary>
        bool Knock(int i, Vector3 away, Vector3 going, float what)
        {
            ref var d = ref D[i];
            float into = -Vector3.Dot(d.Vel - going, away);
            if (into <= 0f) return false;
            if (into > Rules.CrashAt && Known(i)) { Crash(i, d.Vel + away * (into * 1.4f), what); return true; }
            d.Vel += away * (into * (1f + Rules.Bounce));
            d.Speed = Mathf.Max(0f, d.Speed * (1f - Rules.KnockCosts * into) - Rules.ScrapeCosts * Dt);
            // The cage slides along: turn the nose away from the wall.
            var nose = d.Nose;
            float at = -Vector3.Dot(nose, away);
            if (at > 0f)
            {
                nose = (nose + away * (at * Mathf.Min(1f, 0.12f + into * 0.09f))).normalized;
                Point(nose, out d.Yaw, out d.Pitch);
                d.Pitch = Mathf.Clamp(d.Pitch, -Rules.Steepest, Rules.Steepest);
            }
            if (into > 0.6f) Say(Happening.Scrape, i, d.Pos - away * Rules.Body, into);
            return false;
        }

        void Crash(int i, Vector3 vel, float what)
        {
            ref var d = ref D[i];
            Say(Happening.Crash, i, d.Pos, what);
            d.State = State.Tumbling; d.Left = Rules.TumbleTime; d.Vel = vel; d.Crashes++;
            d.Boosting = d.Towing = false; d.Shaving = d.Shaved = 0f; d.Turning = Vector2.zero;
        }

        void Tumble(int i)
        {
            ref var d = ref D[i];
            d.Vel.y -= Rules.Gravity * Dt;
            d.Pos += d.Vel * Dt;
            for (int n = 0; n < 2; n++)
            {
                float far = Wall(d.Pos, out var away) - Rules.Body;
                if (far >= 0f || away == Vector3.zero) break;
                d.Pos -= away * far;
                float into = -Vector3.Dot(d.Vel, away);
                if (into > 0f) d.Vel = (d.Vel + away * (into * 1.4f)) * 0.86f;
            }
            if ((d.Left -= Dt) <= 0f) SetBack(i);
        }

        /// <summary>Puts it back on the course, a little before where it was.</summary>
        void SetBack(int i)
        {
            ref var d = ref D[i];
            d.S = Mathf.Max(-1.6f, d.S - Rules.SetBack);
            d.Pos = Course.At(d.S); d.Vel = Vector3.zero; d.Speed = 0f; d.Turning = Vector2.zero;
            Point(Course.Way(d.S + 0.8f), out d.Yaw, out d.Pitch);
            d.State = State.Held; d.Left = Rules.HoldTime; d.Safe = Rules.HoldTime + Rules.SafeTime;
            d.Lost = d.Stuck = 0f; d.Boosting = d.Towing = false;
            Say(Happening.Back, i, d.Pos);
        }

        /// <summary>The two of them, when they touch.</summary>
        void Meet()
        {
            ref var a = ref D[0]; ref var b = ref D[1];
            if (!a.Flying || !b.Flying || a.Safe > 0f || b.Safe > 0f) return;
            var ab = b.Pos - a.Pos;
            float far = ab.magnitude, room = Rules.Body * 2.1f;
            if (far >= room || far < 1e-4f) return;
            ab /= far;
            if (Known(0)) a.Pos -= ab * ((room - far) / 2f);
            if (Known(1)) b.Pos += ab * ((room - far) / 2f);
            float into = Vector3.Dot(a.Vel - b.Vel, ab);
            if (into <= 0f) return;
            if (Known(0)) a.Vel -= ab * (into * 0.9f + 0.8f);
            if (Known(1)) b.Vel += ab * (into * 0.9f + 0.8f);
            if (into > 0.3f) Say(Happening.Bump, 0, (a.Pos + b.Pos) / 2f, into);
        }

        // ---------------------------------------------------------------- the course

        void Count(int i)
        {
            ref var d = ref D[i];
            if (!d.Flying) return;
            float was = d.S;
            d.S = Mathf.Clamp(Course.Near(d.Pos, d.S), was - 0.4f, was + 0.4f);
            if (d.Done) return;
            if (d.S > d.Best + 0.02f) { d.Best = d.S; d.Stuck = 0f; } else d.Stuck += Dt;

            for (int h = 0; h < Course.Hoops; h++)
            {
                float at = Course.HoopS(h), from = Mathf.Repeat(d.S - at + 2f, Course.Length) - 2f;
                if (from < -1f || from > 1.5f || h == d.Hoop && Time - d.HoopAt < Rules.HoopAgain) continue;
                var mid = Course.Hoop(h, out var way);
                var off = d.Pos - mid;
                float through = Vector3.Dot(off, way);
                if (through < 0f || through > 0.3f || (off - way * through).magnitude > Rules.HoopSize) continue;
                d.Hoop = h; d.HoopAt = Time; d.Charge = Mathf.Min(1f, d.Charge + Rules.HoopCharge);
                Say(Happening.Hoop, i, mid, h);
            }

            int lap = Mathf.FloorToInt(d.Best / Course.Length);
            if (lap > d.Lap)
            {
                d.Lap = lap;
                if (lap >= Rules.Laps)
                {
                    d.Finished = Time;
                    if (Winner < 0 && Led < 0) Winner = i == 0 && D[1].S > d.S && D[1].S >= Rules.Laps * Course.Length ? 1 : i;
                    Say(Happening.Finish, i, d.Pos);
                    return;
                }
                Say(Happening.Lap, i, d.Pos, lap);
            }

            // Lost it, or stuck in a corner.
            d.Lost = (d.Pos - Course.At(d.S)).magnitude > Course.Wide(d.S) ? d.Lost + Dt : 0f;
            if ((d.Lost > Rules.LostTime || d.Stuck > Rules.StuckTime) && Known(i)) { Say(Happening.Lost, i, d.Pos); SetBack(i); }
        }

        /// <summary>The cat reaches for whoever comes by, if it feels like it. It strikes where they'd be if they just flew on.</summary>
        void Prowl()
        {
            if (Cat.T < 0f) { Cat.T = Mathf.Min(0f, Cat.T + Dt); return; }
            if (Cat.T > 0f) { Cat.T += Dt; if (Cat.T > Cat.Over) Cat.T = -1.6f; return; }
            for (int i = 0; i < 2; i++)
            {
                ref var d = ref D[i];
                float to = Mathf.Repeat(Things.PawS - d.S, Course.Length);
                if (!d.Flying || d.Done || d.Safe > 0f || to > Things.CatSees || to < Things.CatSees - 1f) continue;
                Cat.T = Dt; Cat.Side = Cat.Swats++ % 2 == 0 ? 1 : -1;
                Say(Happening.Reach, i, Things.Shoulder);
                return;
            }
        }

        // ---------------------------------------------------------------- for the network

        /// <summary>Everything that has a say in what comes next, and what has just happened.</summary>
        public void Sync(Tape t)
        {
            int tick = Tick, all = Winner + 1 | Cat.Side + 1 << 2 | (HandsOff ? 16 : 0) | (Soon ? 32 : 0) | (Cat.Swats & 1023) << 6;
            t.Do(ref tick); t.Do(ref all); t.Do(ref Cat.T);
            Tick = Mathf.Max(0, tick);
            Winner = Mathf.Min(all & 3, 2) - 1; Cat.Side = Mathf.Min(all >> 2 & 3, 2) - 1; HandsOff = (all & 16) != 0; Soon = (all & 32) != 0; Cat.Swats = all >> 6 & 1023;
            for (int i = 0; i < 2; i++) D[i].Sync(t);
            Moments.Sync(t);
        }
    }
}
