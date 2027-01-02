using System;
using UnityEngine;

namespace Cursed.Sim
{
    /// <summary>One of the two players.</summary>
    public sealed class Guest
    {
        public Vector2 At, Going;
        public float Yaw, Pitch;
        /// <summary>Seconds left of each.</summary>
        public float Lunge, LungeWait, Miss, Shock, Rush, Safe;
        public Vector2 LungeWay;
        /// <summary>Seconds left of what they can do now and then, and until they can do it again. Trick: freezing it, or sprinting.</summary>
        public float Pulse, PulseWait, Sprint, TrickWait;
        /// <summary>Where their pulse went out from.</summary>
        public Vector2 PulseFrom;
        /// <summary>How far they've got with breaking a door open, 0 to 1, and which one (-1: none).</summary>
        public float Push;
        public int Door = -1;
        internal float Stride;
        internal Pad Old;
    }

    /// <summary>
    /// The rules of The Curse, in steps of a 60th of a second. No scene objects: TheCurse feeds it the buttons, and
    /// CurseView draws what comes out.
    /// </summary>
    public sealed class CurseSim
    {
        /// <summary>How many of the latest Moments are remembered.</summary>
        public const int Kept = 16;

        public readonly System.Random Luck;
        public readonly Guest[] Guests = { new Guest(), new Guest() };
        /// <summary>Who has the curse, and for how long they've had it.</summary>
        public int Holder;
        public float Held;
        public int Passes;

        // It.
        public Vector2 It, ItGoing;
        public float ItYaw, Pause, ItSpeed;
        /// <summary>Seconds left that it can't move, because the cursed one froze it.</summary>
        public float Frozen;

        public readonly float[] Shut = new float[House.Doors.Length], Broken = new float[House.Doors.Length];
        readonly float[] shutFor = new float[House.Doors.Length];
        /// <summary>Which doors are on their way to being closed.</summary>
        readonly bool[] closing = new bool[House.Doors.Length];
        readonly float[] swing = new float[House.Doors.Length];

        public float Time, Clock = Rules.Seconds, Flash;
        /// <summary>0: still going. 1: it caught them. 2: midnight. Whoever is cursed has lost.</summary>
        public int Outcome;

        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        readonly Paths route = new Paths();
        float routeAge = 1f, nextFlash, itStride;

        public Guest Cursed => Guests[Holder];
        public Guest Free => Guests[1 - Holder];

        public CurseSim(int seed)
        {
            Luck = new System.Random(seed);
            Holder = Luck.Next(2);
            nextFlash = Range(6f, 11f);

            // Across the house from each other, and it further away still from the one it's after.
            var a = Cursed;
            var b = Free;
            a.At = Spot();
            route.Measure(a.At);
            b.At = Pick(p => -Mathf.Abs(route.To(p) - 15f));
            It = Pick(p => Mathf.Min(route.To(p), 24f) * 2f + Mathf.Min((p - b.At).magnitude, 7f) - ((p - a.At).magnitude < 9f ? 20f : 0f));
            a.Yaw = Away(a.At); b.Yaw = Away(b.At); ItYaw = Bearing(a.At - It);
            Pause = Rules.WakeTime;
        }

        float Range(float a, float b) => a + (b - a) * (float)Luck.NextDouble();
        Vector2 Spot() => Paths.Point(Paths.Floor[Luck.Next(Paths.Floor.Count)]);

        Vector2 Pick(Func<Vector2, float> worth)
        {
            Vector2 best = Spot();
            float most = float.MinValue;
            for (int i = 0; i < 60; i++)
            {
                var p = Spot();
                float w = worth(p) + Range(0f, 3f);
                if (w > most) { most = w; best = p; }
            }
            return best;
        }

        /// <summary>The way to look from here with the most open floor in front.</summary>
        static float Away(Vector2 at)
        {
            float best = 0f, far = -1f;
            for (int i = 0; i < 16; i++)
            {
                float yaw = i * 22.5f, d = 0.5f;
                while (d < 8f && Paths.Straight(at, at + Heading(yaw) * d)) d += 0.5f;
                if (d > far) { far = d; best = yaw; }
            }
            return best;
        }

        public static Vector2 Heading(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        public static float Bearing(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        public static Vector3 Up(Vector2 p, float y) => new Vector3(p.x, y, p.y);

        void Note(Happening kind, Vector2 at, float what = 0f)
        {
            Moments[MomentCount % Kept] = new Moment { Kind = kind, At = at, What = what };
            MomentCount++;
        }

        // ---------------------------------------------------------------- every step

        public void Step(Pad first, Pad second, float dt)
        {
            if (Outcome != 0) return;
            float before = Clock;
            Time += dt;
            Clock -= dt;
            Held += dt;
            // The clock in the hall strikes every half minute, and for each of the last three seconds.
            if (Crossed(before, 90f) || Crossed(before, 60f) || Crossed(before, 30f) || Crossed(before, 10f) || Crossed(before, 3f) || Crossed(before, 2f) || Crossed(before, 1f))
                Note(Happening.Chime, new Vector2(House.Clock.x, House.Clock.z), Mathf.Ceil(Clock));

            Flash = Mathf.Max(0f, Flash - dt);
            if ((nextFlash -= dt) <= 0f)
            {
                nextFlash = Rules.LightningEvery + Range(-4f, 5f);
                Flash = Rules.LightningTime;
                Note(Happening.Lightning, Vector2.zero, Range(0f, 1f));
            }

            Doors(dt);
            Move(0, first, dt);
            Move(1, second, dt);
            Part();
            Grab();
            Walk(dt);

            if (Outcome == 0 && Clock <= 0f)
            {
                Outcome = 2;
                Clock = 0f;
                // It doesn't have to walk any more.
                var c = Cursed;
                It = InFront(c);
                ItYaw = Bearing(c.At - It);
                Note(Happening.Midnight, c.At, Holder);
            }
        }

        /// <summary>As close to in front of them as there's room to stand.</summary>
        Vector2 InFront(Guest g)
        {
            for (int k = 0; k < 24; k++)
            {
                var spot = g.At + Heading(g.Yaw + (k % 2 == 0 ? 1f : -1f) * ((k + 1) / 2) * 15f) * 1.1f;
                if (House.Sees(g.At, spot, Shut) && (House.Settle(spot, 0.3f, Shut) - spot).sqrMagnitude < 1e-4f) return spot;
            }
            return House.Settle(g.At + Heading(g.Yaw) * 0.8f, 0.3f, Shut);
        }

        bool Crossed(float before, float mark) => before > mark && Clock <= mark;

        void Move(int who, Pad pad, float dt)
        {
            var g = Guests[who];
            bool cursed = who == Holder;
            g.Lunge = Mathf.Max(0f, g.Lunge - dt); g.LungeWait = Mathf.Max(0f, g.LungeWait - dt);
            g.Pulse = Mathf.Max(0f, g.Pulse - dt); g.PulseWait = Mathf.Max(0f, g.PulseWait - dt);
            g.Sprint = Mathf.Max(0f, g.Sprint - dt); g.TrickWait = Mathf.Max(0f, g.TrickWait - dt);
            g.Shock = Mathf.Max(0f, g.Shock - dt); g.Rush = Mathf.Max(0f, g.Rush - dt); g.Safe = Mathf.Max(0f, g.Safe - dt);
            if (pad.Pulse && !g.Old.Pulse && g.PulseWait <= 0f)
            {
                g.Pulse = Rules.PulseTime;
                g.PulseWait = Rules.PulseWait;
                g.PulseFrom = g.At;
                Note(Happening.Pulse, g.At, who);
            }
            if (pad.Trick && !g.Old.Trick) Trick(who);
            bool missing = g.Miss > 0f;
            g.Miss = Mathf.Max(0f, g.Miss - dt);
            g.Yaw = Mathf.Repeat(g.Yaw + pad.Look.x, 360f);
            g.Pitch = Mathf.Clamp(g.Pitch + pad.Look.y, -80f, 80f);

            Vector2 ahead = Heading(g.Yaw), right = new Vector2(ahead.y, -ahead.x), move = Vector2.ClampMagnitude(pad.Move, 1f);
            var wish = right * move.x * Rules.Sideways + ahead * move.y * (move.y < 0f ? Rules.Backwards : 1f);
            float speed = cursed ? Mathf.Min(Rules.CursedSpeed + Held * Rules.CursedPerSecond, Rules.CursedMost) : Rules.FreeSpeed;
            // It takes hold slowly, so that they don't stay on the heels of whoever gave it to them.
            if (cursed && Passes > 0) speed *= Mathf.Lerp(Rules.DazedFactor, 1f, Held / Rules.SafeTime);
            float rush = g.Rush > 0f ? Mathf.Lerp(1f, Rules.RushFactor, g.Rush / Rules.RushTime * 2f) : 1f;
            speed *= g.Sprint > 0f ? Mathf.Max(rush, Rules.SprintFactor) : rush;
            if (g.Shock > 0f) speed *= Rules.ShockFactor;
            else if (missing) speed *= Rules.MissFactor;

            if (cursed && pad.Fire && !g.Old.Fire && g.LungeWait <= 0f && g.Shock <= 0f && !missing)
            {
                g.LungeWay = ahead;
                g.Lunge = Rules.LungeTime;
                g.LungeWait = Rules.LungeWait;
                Note(Happening.Lunge, g.At, who);
            }
            if (g.Lunge > 0f) g.Going = g.LungeWay * Rules.LungeSpeed;
            else g.Going = Vector2.MoveTowards(g.Going, wish * speed, (wish.sqrMagnitude > 0.01f ? 42f : 34f) * dt);

            Push(who, wish, dt);
            if (pad.Jump && !g.Old.Jump) Slam(g);
            g.Old = pad;

            var from = g.At;
            var step = g.Going * dt;
            int parts = Mathf.Max(1, Mathf.CeilToInt(step.magnitude / 0.1f));
            for (int i = 0; i < parts; i++) g.At = House.Settle(g.At + step / parts, Rules.Radius, Shut);
            // Against a wall, they really are slower.
            var gone = (g.At - from) / dt;
            if (gone.sqrMagnitude < g.Going.sqrMagnitude) g.Going = Vector2.Lerp(g.Going, gone, 0.5f);
            g.Stride += gone.magnitude * dt;
            if (g.Stride > 1.75f) { g.Stride = 0f; Note(Happening.Footstep, g.At, who); }
        }

        /// <summary>Whether the cursed one could freeze it right now.</summary>
        public bool CanFreeze => Cursed.TrickWait <= 0f && Pause <= 0f && Frozen <= 0f && (It - Cursed.At).magnitude < Rules.FreezeReach;

        void Trick(int who)
        {
            var g = Guests[who];
            if (who == Holder)
            {
                if (!CanFreeze) return;
                Frozen = Rules.FreezeTime;
                g.TrickWait = Rules.FreezeWait;
                Note(Happening.Freeze, It, who);
            }
            else if (g.TrickWait <= 0f)
            {
                g.Sprint = Rules.SprintTime;
                g.TrickWait = Rules.SprintWait;
                Note(Happening.Sprint, g.At, who);
            }
        }

        /// <summary>How well a pulse with this many seconds left shows something at a place, 0 to 1: not before it has got there.</summary>
        public static float Shows(float pulse, Vector2 from, Vector2 at) =>
            pulse <= 0f ? 0f : Mathf.Clamp01(((Rules.PulseTime - pulse) * Rules.PulseSpeed - (at - from).magnitude) * 0.5f) * Mathf.Clamp01(pulse * 2f);

        /// <summary>They can't stand in the same spot.</summary>
        void Part()
        {
            Guest a = Guests[0], b = Guests[1];
            var off = b.At - a.At;
            float gap = off.magnitude, least = Rules.Radius * 1.7f;
            if (gap >= least) return;
            var way = gap > 1e-4f ? off / gap : Vector2.up;
            a.At = House.Settle(a.At - way * (least - gap) / 2f, Rules.Radius, Shut);
            b.At = House.Settle(b.At + way * (least - gap) / 2f, Rules.Radius, Shut);
        }

        /// <summary>Passing the curse on: whoever has it lunges, and what they touch has it next.</summary>
        void Grab()
        {
            Guest me = Cursed, you = Free;
            if (me.LungeWait <= 0f || me.Miss > 0f) return;
            bool last = me.Lunge <= 0f;
            var to = you.At - me.At;
            float gap = to.magnitude;
            if (you.Safe <= 0f && gap < Rules.Reach && (gap < 0.8f || Vector2.Dot(to / gap, me.LungeWay) > 0.35f) && me.LungeWait > Rules.LungeWait - Rules.LungeTime - 0.05f && House.Sees(me.At, you.At, Shut))
            {
                Holder = 1 - Holder;
                Held = 0f;
                Passes++;
                me.Safe = Rules.SafeTime; me.Rush = Rules.RushTime; me.Lunge = 0f; me.LungeWait = 0f;
                you.Shock = Rules.ShockTime; you.LungeWait = Rules.ShockTime; you.Lunge = you.Miss = 0f;
                // The new one can freeze it at once. The other one can't sprint until they can be caught again.
                me.TrickWait = Rules.SafeTime; you.TrickWait = 0f; you.Sprint = Frozen = 0f;
                Pause = Rules.PauseTime;
                routeAge = 1f;
                Note(Happening.Passed, you.At, Holder);
            }
            else if (last && me.LungeWait > 0f && me.LungeWait < Rules.LungeWait - Rules.LungeTime && me.LungeWait > Rules.LungeWait - Rules.LungeTime - 0.05f)
            {
                me.Miss = Rules.MissTime;
                Note(Happening.Missed, me.At, Holder);
            }
        }

        // ---------------------------------------------------------------- doors

        void Doors(float dt)
        {
            for (int i = 0; i < Shut.Length; i++)
            {
                Broken[i] = Mathf.Max(0f, Broken[i] - dt);
                if (closing[i])
                {
                    Shut[i] = Mathf.Min(1f, Shut[i] + dt / Rules.SlamTime);
                    shutFor[i] += dt;
                    if (shutFor[i] > Rules.StaysShut) { closing[i] = false; swing[i] = Rules.SwingTime; Note(Happening.Swing, House.Doors[i].At, i); }
                }
                else Shut[i] = Mathf.Max(0f, Shut[i] - dt / Mathf.Max(swing[i], 0.05f));
            }
        }

        /// <summary>Where a point is in front of a door: x along the wall, y away from it.</summary>
        static Vector2 Before(int door, Vector2 p)
        {
            var off = p - House.Doors[door].At;
            return House.Doors[door].Across ? new Vector2(off.y, off.x) : off;
        }

        static bool InOpening(int door, Vector2 p)
        {
            var off = Before(door, p);
            return Mathf.Abs(off.x) < House.DoorHalf + 0.1f && Mathf.Abs(off.y) < Rules.Radius + 0.06f;
        }

        /// <summary>The open door that this guest could slam from here, or -1.</summary>
        public int DoorInReach(Vector2 at)
        {
            int best = -1;
            float near = Rules.SlamReach;
            for (int i = 0; i < Shut.Length; i++)
            {
                float far = (House.Doors[i].At - at).magnitude;
                if (closing[i] || Broken[i] > 0f || far > near || Shut[i] > 0.3f) continue;
                if (InOpening(i, Guests[0].At) || InOpening(i, Guests[1].At) || InOpening(i, It)) continue;
                near = far; best = i;
            }
            return best;
        }

        void Slam(Guest g)
        {
            int d = DoorInReach(g.At);
            if (d < 0) return;
            closing[d] = true;
            shutFor[d] = 0f;
            Note(Happening.Slam, House.Doors[d].At, d);
        }

        /// <summary>A shut door gives way to someone who keeps running into it.</summary>
        void Push(int who, Vector2 wish, float dt)
        {
            var g = Guests[who];
            int at = -1;
            for (int i = 0; i < Shut.Length && at < 0; i++)
            {
                if (!House.Blocks(Shut[i])) continue;
                var off = Before(i, g.At);
                var way = House.Doors[i].Across ? wish.x : wish.y;
                if (Mathf.Abs(off.x) < House.DoorHalf + 0.15f && Mathf.Abs(off.y) < Rules.Radius + 0.16f && way * -Mathf.Sign(off.y) > 0.35f) at = i;
            }
            if (at < 0 || at != g.Door) { g.Push = 0f; if (at >= 0) Note(Happening.Rattle, House.Doors[at].At, at); g.Door = at; return; }
            g.Push += dt / Rules.PushTime;
            if (g.Push < 1f) return;
            Open(at, Rules.BurstTime, Happening.Burst);
            g.Push = 0f; g.Door = -1;
        }

        void Open(int door, float time, Happening how)
        {
            closing[door] = false;
            swing[door] = time;
            Broken[door] = Rules.BrokenTime;
            Note(how, House.Doors[door].At, door);
        }

        // ---------------------------------------------------------------- it

        void Walk(float dt)
        {
            var c = Cursed;
            float want = Mathf.Min(Rules.ItMost, Mathf.Lerp(Rules.ItSlow, Rules.ItFast, Time / Rules.Seconds) + Held * Rules.ItPerSecond);
            Pause = Mathf.Max(0f, Pause - dt);
            Frozen = Mathf.Max(0f, Frozen - dt);
            bool stands = Pause > 0f || Frozen > 0f;
            ItSpeed = Frozen > 0f ? 0f : Mathf.MoveTowards(ItSpeed, stands ? 0f : want, dt * (stands ? 12f : 4f));
            if ((routeAge += dt) > 0.2f) { routeAge = 0f; route.Measure(c.At); }

            var to = c.At - It;
            var next = to.magnitude < 3f && Paths.Straight(It, c.At) ? c.At : route.Next(It, 2.4f);
            if ((next - It).sqrMagnitude < 0.02f) next = c.At;
            var way = (next - It).normalized;
            ItGoing = Vector2.Lerp(ItGoing, way * ItSpeed, 1f - Mathf.Exp(-9f * dt));
            if (stands) ItGoing = Vector2.zero;
            It = House.Settle(It + ItGoing * dt, 0.28f, null);
            // It keeps its face to its victim when it's close, and turns to a new one while it waits.
            float face = Bearing(Pause > 0f || to.magnitude < 4f ? to : way);
            if (Frozen <= 0f) ItYaw = Mathf.MoveTowardsAngle(ItYaw, face, (Pause > 0f ? 200f : 260f) * dt);
            itStride += ItGoing.magnitude * dt;
            if (itStride > 0.95f) { itStride = 0f; Note(Happening.ItStep, It); }

            for (int i = 0; i < Shut.Length; i++)
                if (closing[i] && (House.Doors[i].At - It).magnitude < 1.25f && ItSpeed > 0.5f) Open(i, 0.45f, Happening.Creak);

            if (!stands && to.magnitude < Rules.ItReach && House.Sees(It, c.At, null))
            {
                Outcome = 1;
                ItYaw = Bearing(to);
                Note(Happening.Caught, c.At, Holder);
            }
        }
    }
}
