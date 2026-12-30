using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Wheels.Sim
{
    public enum What { Push, Hop, Launch, Land, Sloppy, Kick, Shove, Spin, Grab, Grind, Off, Manual, Trick, Used, Bank, Tag, Crash, Lost, Finish, Bounce, Knock, Time }

    /// <summary>Something that has just happened.</summary>
    public struct Moment : IMoment
    {
        public What What;
        public int Who;
        public Vector3 At;
        /// <summary>Points it was worth; for a launch, how long the flight will be.</summary>
        public float Much;
        public Kind Kind;
        /// <summary>How many of them at once.</summary>
        public int Times;
        /// <summary>Off the rival's paint, or their spot taken; home first.</summary>
        public bool Extra;
        /// <summary>Which spot, or -1.</summary>
        public int Spot;

        public void Sync(Tape t)
        {
            int all = (int)What | Who << 5 | (int)Kind << 6 | Times << 10 | (Extra ? 1 << 13 : 0) | Spot + 1 << 14;
            t.Do(ref all); t.Do(ref At); t.Do(ref Much);
            What = (What)Mathf.Min(all & 31, (int)What.Time); Who = all >> 5 & 1; Kind = (Kind)Mathf.Min(all >> 6 & 15, (int)Kind.Air); Times = all >> 10 & 7; Extra = (all >> 13 & 1) != 0; Spot = Mathf.Min((all >> 14 & 31) - 1, Park.Spots.Length - 1);
        }
    }

    /// <summary>
    /// The whole game: two hands on fingerboards race over the furniture. Only somebody who gets there can win; if both do, points decide. No
    /// scene objects and no dice, so the same hands always lead to the same run: that is what lets the joiner's machine play ahead (Online.cs).
    /// </summary>
    public sealed class Game : ITold<Moment>
    {
        const float Dt = Rules.Dt;
        /// <summary>That many of the latest events go over the line with the game.</summary>
        public const int Kept = 20;

        public readonly Rider[] R = new Rider[2];
        public int Tick { get; private set; }
        /// <summary>Seconds left of the run.</summary>
        public float Left = Rules.Seconds;
        /// <summary>-1 until it's over.</summary>
        public int Winner { get; private set; } = -1;
        public bool Over => Winner >= 0;
        /// <summary>Who was home first, or -1.</summary>
        public int First { get; private set; } = -1;
        /// <summary>This isn't the host's machine: nobody is shoved and nobody wins here until the host says so.</summary>
        public bool Led;
        /// <summary>Whose colour each spot wears, two bits each: 0 nobody's, 1 the first's, 2 the second's.</summary>
        long owners;

        public readonly List<Moment> Events = new List<Moment>();
        public Moments<Moment> Moments { get; } = new Moments<Moment>(Kept);

        public Game()
        {
            for (int p = 0; p < 2; p++)
                R[p] = new Rider { Pos = new Vector3(p == 0 ? -49.2f : -44.8f, Park.Tops[Park.Case].Y, -35f), PopAs = 1f, KickWay = 1, ShoveWay = 1, TurnWay = 1, RailWay = 1, From = -1, Safe = 9f, Held = Stick.Unpack(0), Marks = new int[Rider.MostMarks] };
        }

        public int Owner(int spot) => (int)(owners >> spot * 2 & 3) - 1;
        public void Paint(int spot, int who) => owners = owners & ~(3L << spot * 2) | (long)(who + 1) << spot * 2;
        public int Leader => R[0].Score == R[1].Score ? -1 : R[0].Score > R[1].Score ? 0 : 1;

        void Say(What what, int who, float much = 0f, Kind kind = Kind.None, int times = 0, bool extra = false, int spot = -1) => Say(what, who, R[who].Pos, much, kind, times, extra, spot);
        void Say(What what, int who, Vector3 at, float much, Kind kind, int times, bool extra, int spot)
        {
            var m = new Moment { What = what, Who = who, At = at, Much = much, Kind = kind, Times = times, Extra = extra, Spot = spot };
            Events.Add(m); Moments.Add(m);
        }

        // ---------------------------------------------------------------- a step

        public void Step(in Stick a, in Stick b)
        {
            Tick++;
            if (Over) { for (int p = 0; p < 2; p++) One(p, new Stick { Move = new Vector2(0f, R[p].State == State.Ride ? -1f : 0f), Pop = 1f }); return; }
            if (Left > 0f && (Left -= Dt) <= 0f) { Left = 0f; Say(What.Time, 0); }
            One(0, a); One(1, b);
            if (Led) return;
            Meet(); Judge();
        }

        /// <summary>Only who gets there can win; if both do, or nobody, it's points. Level: whoever was quicker.</summary>
        void Judge()
        {
            ref var a = ref R[0]; ref var b = ref R[1];
            if (Left > 0f && !(a.Done && b.Done)) return;
            Clear(ref a); Clear(ref b);
            Winner = a.Done != b.Done ? a.Done ? 0 : 1 : a.Score != b.Score ? a.Score > b.Score ? 0 : 1 : a.Done ? First : a.Far >= b.Far ? 0 : 1;
        }

        public void Finish(int p)
        {
            ref var r = ref R[p];
            OffTwo(p);
            if (r.Pot > 0) Bank(p);
            r.Done = true; r.Took = Tick * Dt;
            r.Extra = Tens(Mathf.Max(0f, Rules.Seconds - r.Took) * Rules.SecondLeft);
            r.Score += r.Extra;
            bool first = First < 0;
            Say(What.Finish, p, r.Extra, extra: first);
            if (!first) return;
            First = p;
            Left = Mathf.Min(Left, Rules.After);
        }

        static int Tens(float v) => Mathf.FloorToInt(v / 10f + 0.5f) * 10;
        static float Less(float v) => Mathf.Max(0f, v - Dt);
        static float Wrap(float degrees) => Mathf.Repeat(degrees + 180f, 360f) - 180f;
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void One(int p, Stick now)
        {
            ref var r = ref R[p];
            var was = r.Held;
            if (r.Done) now = new Stick { Move = new Vector2(0f, -1f), Pop = 1f };
            r.Held = now;
            r.Safe = Less(r.Safe); r.NoRail = Less(r.NoRail); r.PopLeft = Less(r.PopLeft); r.AskKick = Less(r.AskKick); r.AskShove = Less(r.AskShove); r.AskTurn = Less(r.AskTurn);
            bool kick = now.Kick != 0 && was.Kick == 0, shove = now.Shove != 0 && was.Shove == 0, turn = now.Turn != 0 && was.Turn == 0, jump = now.Jump && !was.Jump;
            if (kick || shove || jump) r.PopAs = now.Pop;
            if (kick) { r.AskKick = Rules.Waits; if (r.Kick <= 0f) r.KickWay = now.Kick; }
            if (shove) { r.AskShove = Rules.Waits; if (r.Shove <= 0f) r.ShoveWay = now.Shove; }
            if (turn) { r.AskTurn = Rules.Waits; r.TurnWay = now.Turn; }
            if (r.State == State.Down) { Tumble(ref r); if ((r.DownFor -= Dt) <= 0f) GetUp(ref r); return; }
            if (r.State == State.Off)
            {
                r.Pos += r.Vel * Dt; r.Vel.y -= Rules.Gravity * 1.6f * Dt;
                if (r.Pos.y < 0.3f) { r.Pos.y = 0.3f; r.Vel = Vector3.zero; }
                if ((r.DownFor -= Dt) <= 0f) Again(ref r);
                return;
            }
            if (now.Reset && !was.Reset && !r.Done) { Lose(p); return; }
            // An ollie goes the moment it's asked for. A trick asked for on the ground pops the board as well
            if (jump || r.State == State.Ride && now.Grab && !was.Grab) r.PopLeft = Rules.PopLasts;
            if (r.State == State.Ride && (r.AskKick > 0f || r.AskShove > 0f || r.AskTurn > 0f))
            {
                r.PopLeft = Mathf.Max(r.PopLeft, 0.05f);
                if (r.AskKick > 0f) r.AskKick = Mathf.Max(r.AskKick, 0.12f);
                if (r.AskShove > 0f) r.AskShove = Mathf.Max(r.AskShove, 0.12f);
                if (r.AskTurn > 0f) r.AskTurn = Mathf.Max(r.AskTurn, 0.12f);
            }
            r.Crouch = Mathf.MoveTowards(r.Crouch, r.State == State.Ride && (r.PopLeft > 0f || now.Crouch) ? 1f : 0f, Dt * 7f);
            for (int k = 0; k < 2; k++)
                switch (r.State)
                {
                    case State.Ride: Roll(p, Dt / 2f); break;
                    case State.Air: Fly(p, Dt / 2f); break;
                    case State.Grind: Slide(p, Dt / 2f); break;
                }
            if (r.State == State.Air) Fingers(p);
            if (r.State != State.Ride) return;
            TwoWheels(p);
            var t = Park.Under(r.Pos.x, r.Pos.z);
            r.Far = Park.Along(r.Pos, r.Far);
            if (t != null && t.Starts && t.Number > r.Back && t.Number < r.Back + 6) r.Back = t.Number;
            if (!r.Done && t == Park.Rug && r.Pos.x > Park.FinishX) Finish(p);
            if (r.Linking && !r.OnTwo && r.Pot > 0 && ((r.LinkLeft -= Dt) <= 0f || Left <= 0f)) Bank(p);
        }

        /// <summary>A manual: on two wheels the combo stays open, for so long.</summary>
        void TwoWheels(int p)
        {
            ref var r = ref R[p];
            if (r.Held.Manual && r.ManualLeft > 0f && r.Speed > 3f && Park.Normal(r.Pos.x, r.Pos.z).y > 0.99f)
            {
                if (!r.OnTwo) { r.OnTwo = true; r.Manual = 0f; Say(What.Manual, p); }
                r.Manual += Dt; r.ManualLeft -= Dt;
            }
            else if (r.OnTwo) OffTwo(p);
        }

        void OffTwo(int p)
        {
            ref var r = ref R[p];
            if (!r.OnTwo) return;
            r.OnTwo = false;
            if (r.Manual > 0.25f) { Add(p, Kind.Manual, Rules.ManualPays + Rules.ManualSecond * r.Manual, -1); r.Linking = true; r.LinkLeft = Rules.ManualLink; }
        }

        // ---------------------------------------------------------------- rolling

        void Roll(int p, float dt)
        {
            ref var r = ref R[p];
            var m = r.Held;
            if (r.Done)
            {
                r.Speed = Mathf.MoveTowards(r.Speed, 0f, 30f * dt);
                r.Pos += r.Vel * dt;
                r.Pos.x = Mathf.Min(r.Pos.x, 30.4f); r.Pos.y = Park.Height(r.Pos.x, r.Pos.z);
                r.Vel = Park.Ahead(r.Yaw, Vector3.up) * r.Speed;
                return;
            }
            var n = Park.Normal(r.Pos.x, r.Pos.z);
            r.Hopped = false;
            r.Steer = Mathf.MoveTowards(r.Steer, m.Move.x, dt / Rules.Steer);
            r.Yaw = Wrap(r.Yaw + r.Steer * Mathf.Lerp(Rules.Turn, Rules.FastTurn, r.Speed / Rules.Sprint) * dt);
            var t = Park.Ahead(r.Yaw, n);
            if (m.Move.y < -0.35f) { r.Speed = Mathf.Max(0f, r.Speed - Rules.Brake * dt); r.Stroke = 0f; }
            else if (m.Move.y > 0.35f && !m.Crouch && !r.OnTwo && r.Stroke <= 0f && r.Speed < Rules.Sprint * 0.96f) { r.Stroke = Rules.Stroke; Say(What.Push, p); }
            if (r.Stroke > 0f)
            {
                if (r.Stroke > Rules.Stroke - Rules.Kicking) r.Speed += Rules.Push * Mathf.Max(0f, 1.12f - r.Speed / Rules.Sprint) * dt;
                r.Stroke = Mathf.Max(0f, r.Stroke - dt);
            }
            r.Speed -= (r.Speed * Rules.Coast + Mathf.Max(0f, r.Speed - Rules.Sprint) * Rules.Drag) * dt;
            r.Speed -= Rules.Gravity * Rules.Climb * t.y * dt;
            if (r.Speed < 1.6f && t.y > 0.1f) // too slow to get up there: it turns and rolls back down
            {
                r.Yaw = Wrap(r.Yaw + Mathf.Clamp(Mathf.DeltaAngle(r.Yaw, Park.Yaw(n)), -420f * dt, 420f * dt));
                r.Speed = 1.6f; t = Park.Ahead(r.Yaw, n); r.PopLeft = 0f;
            }
            if (t.y >= 0.2f && r.PopLeft > 0f && r.PopLeft < 0.05f) r.PopLeft = 0.05f; // on the way up a ramp it waits for the top

            var last = r.Vel;
            var to = r.Pos + t * (r.Speed * dt);
            float high = Park.Height(to.x, to.z), step = high - r.Pos.y;
            if (step > Rules.Step) { Fall(p); return; } // into the side of something
            float soon = 0.2f / Mathf.Max(1f, r.Speed);
            var ahead = r.Pos + last * soon;
            if (ahead.y - 0.5f * Rules.Gravity * soon * soon - Park.Height(ahead.x, ahead.z) > 0.03f)
            {
                var up = last; up.y += Popped(r);
                if (Flight(r.Pos, up, out _, out _) > Rules.Glued) { Leave(p, last, up); return; }
            }
            if (step < -0.5f) { Leave(p, last, new Vector3(last.x, Mathf.Max(last.y, 0f) + Popped(r), last.z)); return; }
            to.y = high;
            r.Pos = to; r.Vel = Park.Ahead(r.Yaw, Park.Normal(to.x, to.z)) * r.Speed;
            if (r.PopLeft > 0f && t.y < 0.2f)
            {
                var up = r.Vel; up.y = Mathf.Max(up.y, 0f) + Rules.Hop * r.PopAs;
                r.PopLeft = 0f; r.Hopped = true; Say(What.Hop, p);
                Leave(p, r.Vel, up);
            }
        }

        static float Popped(in Rider r) => r.PopLeft > 0f ? Rules.Pop * r.PopAs : 0f;

        // ---------------------------------------------------------------- flying

        const int Under = -2;

        public void Leave(int p, Vector3 was, Vector3 v, int from = Under)
        {
            ref var r = ref R[p];
            OffTwo(p);
            r.State = State.Air; r.AirTime = 0f; r.LeftAt = r.Pos;
            r.From = from != Under ? from : Park.Spot(r.Pos - was * 0.02f);
            r.FromAhead = was.magnitude > 0.1f ? was.normalized : Park.Ahead(r.Yaw, Vector3.up);
            r.FromUp = Vector3.Cross(r.FromAhead, Vector3.Cross(Vector3.up, r.FromAhead).normalized).normalized;
            r.Vel = v; r.Drift = 0f; r.Pace = Flat(v).magnitude;
            Foresee(ref r);
            r.Spin = r.SpinSpeed = 0f; r.Halves = 0; r.Stroke = 0f; r.Heel = false;
            r.Kick = r.Shove = 0f; r.Kicks = r.Shoves = r.Mixes = 0; r.Stretch = r.Grabs = 0f; r.Mixing = r.Grabbing = false;
            if (r.PopLeft > 0f) r.Hopped = true;
            r.PopLeft = 0f; r.Linking = false;
            Say(What.Launch, p, r.AirLong, extra: Stealing(p, r.From));
        }

        /// <summary>Where this flight ends, and how to stand there.</summary>
        static void Foresee(ref Rider r)
        {
            r.AirLong = r.AirTime + Flight(r.Pos, r.Vel, out var to, out var how);
            r.ToUp = Park.Normal(to.x, to.z);
            var down = how - r.ToUp * Vector3.Dot(how, r.ToUp);
            r.ToAhead = down.magnitude > 0.22f ? down.normalized : Park.Ahead(r.Yaw, r.ToUp);
        }

        /// <summary>Steering in the air moves the hand across, on or back a little; it leans, it doesn't turn.</summary>
        static void Waft(ref Rider r, float dt)
        {
            var m = r.Held.Move;
            if (!r.Hopped && r.PopLeft > 0f && r.AirTime < Rules.Late) { r.Vel.y = Mathf.Max(r.Vel.y, 0f) + (r.Vel.y > 1f ? Rules.Pop : Rules.Hop); r.Hopped = true; r.PopLeft = 0f; Foresee(ref r); }
            var go = Flat(r.Vel);
            float fast = go.magnitude;
            if (fast < 1f || Mathf.Abs(m.x) < 0.2f && Mathf.Abs(m.y) < 0.35f) return;
            Vector3 on = go / fast, side = new Vector3(on.z, 0f, -on.x);
            float was = r.Drift;
            r.Drift = Mathf.Clamp(was + m.x * Rules.DriftPush * dt, -Rules.Drift, Rules.Drift);
            float push = Mathf.Abs(m.y) < 0.35f ? 0f : Mathf.Clamp(fast + Mathf.Sign(m.y) * Rules.Reaching * dt, r.Pace * 0.65f, Mathf.Max(fast, r.Pace * 1.15f)) - fast;
            r.Vel += side * (r.Drift - was) + on * push;
            Foresee(ref r);
        }

        /// <summary>Half turns, one after the other for as long as the button is held and the jump has room; they always square up by themselves.</summary>
        void Rotate(int p)
        {
            ref var r = ref R[p];
            float left = r.AirLong - r.AirTime, rest = Mathf.Abs(r.Goal - r.Spin);
            int turn = r.Held.Turn, way = turn != 0 ? turn : r.TurnWay;
            if (r.Halves == 0) { if ((turn != 0 || r.AskTurn > 0f) && left > Rules.First) { r.Halves = way; r.AskTurn = 0f; Say(What.Spin, p); } }
            else if (turn != 0 && way == (r.Halves > 0 ? 1 : -1) && rest < 70f && Mathf.Abs(r.Halves) < Rules.MostHalves && left > Rules.Next + rest / Rules.Spin) r.Halves += way;
            float to = r.Goal - r.Spin;
            if (to == 0f) return;
            r.SpinSpeed = Mathf.MoveTowards(r.SpinSpeed, Mathf.Sign(to) * Mathf.Min(Rules.Spin, Mathf.Sqrt(2f * Rules.SpinPush * Mathf.Abs(to)) + 12f), Rules.SpinPush * Dt * 1.2f);
            r.Spin = Mathf.MoveTowards(r.Spin, r.Goal, Mathf.Abs(r.SpinSpeed) * Dt);
            if (r.Spin == r.Goal) r.SpinSpeed = 0f;
        }

        const float Begun = 1e-4f;

        /// <summary>The tricks in the fingers.</summary>
        void Fingers(int p)
        {
            ref var r = ref R[p];
            var m = r.Held;
            Rotate(p);
            // Kick and shove run side by side: both at once is a tre flip
            if (r.Kick > 0f && (r.Kick += Dt) >= Rules.Kick) { r.Kick = 0f; r.Kicks = Mathf.Min(7, r.Kicks + 1); }
            if (r.Shove > 0f && (r.Shove += Dt) >= Rules.Shove) { r.Shove = 0f; r.Shoves = Mathf.Min(7, r.Shoves + 1); }
            if (r.Kick <= 0f && r.Shove <= 0f) r.Mixing = false;
            r.Stretch = Mathf.MoveTowards(r.Stretch, r.Grabbing && m.Grab ? 1f : 0f, Dt / Rules.Reach);
            if (r.Stretch > 0.99f) r.Grabs += Dt;
            if (r.Grabbing && !m.Grab && r.Stretch <= 0f) r.Grabbing = false;
            if (r.Grabbing) return;
            float left = r.AirLong - r.AirTime;
            if (Starts(ref r, ref r.AskKick, r.Kick, Rules.Kick, r.Shove, Rules.Shove, left)) { r.Kick = Begun; r.Heel = r.KickWay < 0; Say(What.Kick, p); }
            if (Starts(ref r, ref r.AskShove, r.Shove, Rules.Shove, r.Kick, Rules.Kick, left)) { r.Shove = Begun; Say(What.Shove, p); }
            if (m.Grab && r.Kick <= 0f && r.Shove <= 0f && left > Rules.Reach * 2f) { r.Grabbing = true; Say(What.Grab, p); }
        }

        static bool Starts(ref Rider r, ref float ask, float mine, float mineLong, float other, float otherLong, float left)
        {
            if (ask <= 0f || mine > 0f || left < mineLong * Rules.Slack + 0.05f) return false;
            if (other > 0f)
            {
                if (r.Mixing || other > otherLong * Rules.Mix) return false;
                r.Mixing = true; r.Mixes = Mathf.Min(7, r.Mixes + 1);
            }
            ask = 0f;
            return true;
        }

        void Fly(int p, float dt)
        {
            ref var r = ref R[p];
            r.AirTime += dt;
            Waft(ref r, dt);
            Move(ref r.Pos, ref r.Vel, dt);
            if (r.NoRail <= 0f && r.Vel.y < 2.5f && Catch(p)) return;
            float h = Park.Height(r.Pos.x, r.Pos.z);
            if (r.Pos.y > h || r.Vel.y >= 4f && r.Pos.y > h - 0.3f) return;
            if (h <= 0f || r.Pos.y < h - Rules.Ledge) { Lose(p); return; }
            r.Pos.y = h;
            int l = Lands(r);
            if (l == 0) { Fall(p); return; }
            Tricks(p, l == 1);
            if ((Mathf.RoundToInt(r.Spin / 180f) & 1) != 0) r.Fakie = !r.Fakie; // and rides on backwards
            var n = Park.Normal(r.Pos.x, r.Pos.z);
            var f = r.Vel - n * Vector3.Dot(r.Vel, n);
            float along = f.magnitude, air = r.AirTime;
            r.Yaw = Park.Yaw(along > 0.55f ? f / along : r.ToAhead);
            r.Speed = Mathf.Clamp(Mathf.Max(along, r.Vel.magnitude * 0.82f), 4f, 15f) * (l == 1 ? 0.8f : 1f);
            r.State = State.Ride; r.Vel = Park.Ahead(r.Yaw, n) * r.Speed;
            Still(ref r);
            r.Linking = true; r.LinkLeft = Rules.Link; r.ManualLeft = Rules.Manual;
            Say(l == 1 ? What.Sloppy : What.Land, p, air);
        }

        /// <summary>The flight is over: nothing of it goes on.</summary>
        static void Still(ref Rider r)
        {
            r.Kick = r.Shove = r.Stretch = r.AskKick = r.AskShove = 0f; r.Grabbing = false;
            r.AirTime = r.AirLong = r.Drift = r.Pace = r.Spin = r.SpinSpeed = r.Grabs = 0f; r.Halves = 0;
            r.FromAhead = r.FromUp = r.ToAhead = r.ToUp = r.LeftAt = Vector3.zero;
        }

        /// <summary>0: a fall, for holding on to the board right to the ground. 1: caught late. 2: clean.</summary>
        static int Lands(in Rider r)
        {
            float s = Mathf.Abs(r.Spin - Mathf.RoundToInt(r.Spin / 180f) * 180f);
            if (r.Stretch > 0.45f || s > Rules.SpinSlack) return 0;
            return s > Rules.Sloppy || r.Kick > 0.08f && r.Kick < Rules.Kick * Rules.Slack || r.Shove > 0.08f && r.Shove < Rules.Shove * Rules.Slack ? 1 : 2;
        }

        static void Move(ref Vector3 at, ref Vector3 v, float dt)
        {
            at += v * dt; at.y -= 0.5f * Rules.Gravity * dt * dt;
            v.y -= Rules.Gravity * dt;
        }

        static float Flight(Vector3 at, Vector3 v, out Vector3 to, out Vector3 how)
        {
            const float d = Dt / 2f;
            float t = 0f;
            while (t < 6f)
            {
                Move(ref at, ref v, d); t += d;
                if (v.y < 4f && at.y <= 24f + Kicked && at.y <= Park.Height(at.x, at.z)) break;
            }
            to = at; how = v;
            return t;
        }
        /// <summary>Nothing on the course is higher than the bookcase by more than this.</summary>
        const float Kicked = 1.5f;

        // ---------------------------------------------------------------- rails

        bool Catch(int p)
        {
            ref var r = ref R[p];
            for (int i = 0; i < Park.Rails.Length; i++)
            {
                var rail = Park.Rails[i];
                float s = rail.Closest(r.Pos, out float apart);
                if (apart > Rules.Near || s < 0.05f || s > rail.Long - 0.05f) continue;
                var at = rail.At(s, out var way);
                var go = Flat(r.Vel);
                float high = r.Pos.y - at.y, a = Vector3.Dot(go, way), speed = go.magnitude;
                if (high > Rules.Above || high < -Rules.Below || speed < 1f || Mathf.Abs(a) < 0.6f * speed) continue;
                int l = Lands(r);
                if (l == 0) return false;
                Tricks(p, l == 1);
                if ((Mathf.RoundToInt(r.Spin / 180f) & 1) != 0) r.Fakie = !r.Fakie;
                Still(ref r);
                r.State = State.Grind; r.Rail = i; r.RailAt = s; r.RailWay = a < 0f ? -1 : 1; r.RailTime = 0f; r.Speed = Mathf.Max(6f, speed); r.Pos = at; r.Linking = false; r.Crouch = r.PopLeft = 0f;
                r.Yaw = Park.Yaw(way * r.RailWay); r.Vel = way * (r.RailWay * r.Speed);
                Say(What.Grind, p, spot: rail.Spot);
                return true;
            }
            return false;
        }

        void Slide(int p, float dt)
        {
            ref var r = ref R[p];
            var rail = Park.Rails[r.Rail];
            r.RailTime += dt; r.Speed = Mathf.MoveTowards(r.Speed, Rules.GrindSpeed, 3f * dt); r.RailAt += r.RailWay * r.Speed * dt;
            bool end = r.RailAt <= 0f || r.RailAt >= rail.Long, hop = r.PopLeft > 0f;
            r.Pos = rail.At(Mathf.Clamp(r.RailAt, 0f, rail.Long), out var way);
            way *= r.RailWay;
            r.Vel = way * r.Speed; r.Yaw = Park.Yaw(way);
            if (!end && !hop) return;
            float worth = Rules.GrindPays + Rules.GrindSecond * r.RailTime;
            Add(p, rail.Along ? Kind.Phones : Kind.Grind, rail.Along ? worth * 2f : worth, rail.Spot);
            Say(What.Off, p);
            var v = r.Vel;
            v.y = Mathf.Max(0f, v.y * 0.5f) + (hop ? Rules.OffHop : Rules.OffRail);
            r.NoRail = 0.45f; r.Hopped = true; r.RailAt = r.RailTime = 0f;
            Leave(p, Flat(r.Vel), v, rail.Spot);
        }

        // ---------------------------------------------------------------- points

        bool Stealing(int p, int spot) => spot >= 0 && Owner(spot) == 1 - p;

        void Tricks(int p, bool sloppy)
        {
            ref var r = ref R[p];
            float k = sloppy ? 0.5f : 1f;
            if (r.Kick >= Rules.Kick * Rules.Slack) r.Kicks = Mathf.Min(7, r.Kicks + 1);
            if (r.Shove >= Rules.Shove * Rules.Slack) r.Shoves = Mathf.Min(7, r.Shoves + 1);
            int halves = Mathf.Abs(Mathf.RoundToInt(r.Spin / 180f)), tre = Mathf.Min(r.Mixes, Mathf.Min(r.Kicks, r.Shoves)), kicks = r.Kicks - tre, shoves = r.Shoves - tre, from = r.From;
            bool any = halves > 0 || r.Kicks > 0 || r.Shoves > 0 || r.Grabs > 0f;
            if (!any) return;
            if (r.Use(from) > Rules.Uses) { Say(What.Used, p, spot: from); return; }
            if (halves > 0) Add(p, halves == 1 ? Kind.Half : Kind.Full, k * Rules.HalfPays * halves * (1f + 0.5f * (halves - 1)), from);
            if (tre > 0) Add(p, r.Heel ? Kind.Laser : Kind.Tre, k * Rules.TrePays * tre, from, tre);
            if (kicks > 0) Add(p, r.Heel ? Kind.Heelflip : Kind.Kickflip, k * Rules.KickPays * kicks * (1f + 0.25f * (kicks - 1)), from, kicks);
            if (shoves > 0) Add(p, Kind.Shove, k * Rules.ShovePays * shoves * (1f + 0.25f * (shoves - 1)), from, shoves);
            if (r.Grabs > 0f) Add(p, Kind.Grab, k * (Rules.GrabPays + Rules.GrabSecond * r.Grabs), from);
            if (r.AirTime > Rules.AirFrom) Add(p, Kind.Air, k * Rules.AirSecond * r.AirTime, from);
        }

        public void Add(int p, Kind kind, float points, int spot, int times = 0)
        {
            if (Over) return;
            ref var r = ref R[p];
            bool steal = Stealing(p, spot);
            if (spot >= 0) r.Mark(spot, r.State == State.Air ? r.LeftAt : r.Pos);
            if (steal) points *= Rules.Steal;
            if (kind != Kind.Air)
            {
                points *= r.Fresh(kind);
                r.Old = r.Old << 4 | (uint)kind;
                if ((r.Kinds >> (int)kind & 1) == 0) { r.Kinds |= 1 << (int)kind; r.Times = Mathf.Min(Rules.MostTimes, r.Times + 1); }
            }
            int whole = Mathf.Max(10, Tens(points));
            r.Pot += whole;
            Say(What.Trick, p, whole, kind, times, steal, spot);
        }

        void Bank(int p)
        {
            if (Over) return;
            ref var r = ref R[p];
            int got = r.Worth;
            r.Score += got; r.Best = Mathf.Max(r.Best, got);
            for (int i = 0; i < r.Marked; i++)
            {
                int spot = r.Marks[i] & 31, whose = Owner(spot);
                if (whose == p) continue;
                Say(What.Tag, p, Rider.Place(r.Marks[i]), 0f, Kind.None, 0, whose >= 0, spot);
                Paint(spot, p);
            }
            Clear(ref r);
            Say(What.Bank, p, got);
        }

        static void Clear(ref Rider r)
        {
            r.Pot = r.Times = r.Kinds = r.Marked = 0; r.LinkLeft = 0f; r.Linking = false;
            System.Array.Clear(r.Marks, 0, r.Marks.Length);
        }

        // ---------------------------------------------------------------- falling, and each other

        void Fall(int p)
        {
            ref var r = ref R[p];
            int lost = r.Worth;
            r.State = State.Down; r.DownFor = Rules.Down; r.Vel = Flat(r.Vel) * 0.4f;
            Drop(ref r);
            Say(What.Crash, p, lost);
        }

        /// <summary>Off the course, or stuck: back to the last thing they got to.</summary>
        void Lose(int p)
        {
            ref var r = ref R[p];
            int lost = r.Worth;
            r.State = State.Off; r.DownFor = Rules.Lost; r.Vel = new Vector3(r.Vel.x * 0.3f, Mathf.Min(0f, r.Vel.y), r.Vel.z * 0.3f);
            Drop(ref r);
            Say(What.Lost, p, lost);
        }

        static void Drop(ref Rider r)
        {
            r.Falls = Mathf.Min(255, r.Falls + 1); r.Crouch = r.PopLeft = r.Stroke = 0f; r.OnTwo = false; r.RailAt = r.RailTime = 0f;
            Clear(ref r); Still(ref r);
        }

        static void Again(ref Rider r)
        {
            var t = Park.Tops[r.Back];
            r.State = State.Ride; r.DownFor = 0f; r.Pos = new Vector3(t.BackX, t.High(t.BackX, t.BackZ), t.BackZ); r.Yaw = Wrap(t.BackYaw); r.Speed = 8f; r.Fakie = false; r.Safe = Rules.Safe;
            r.Vel = Park.Ahead(r.Yaw, Vector3.up) * 8f;
            r.Far = Park.Along(r.Pos, r.Far);
        }

        static void Tumble(ref Rider r)
        {
            r.Vel.y -= Rules.Gravity * Dt;
            var to = r.Pos + r.Vel * Dt;
            var t = Park.Under(to.x, to.z);
            if (t == null || t.High(to.x, to.z) > r.Pos.y + 0.6f) { r.Vel.x = r.Vel.z = 0f; to.x = r.Pos.x; to.z = r.Pos.z; } // they lie where the edge is
            r.Pos = to;
            float h = Park.Height(to.x, to.z);
            if (r.Pos.y > h + 0.08f) return;
            r.Pos.y = h; r.Vel = Flat(r.Vel) * Mathf.Exp(-3.5f * Dt);
        }

        static void GetUp(ref Rider r)
        {
            if (Park.Height(r.Pos.x, r.Pos.z) < 0.3f) { Again(ref r); return; }
            r.Yaw = Park.Yaw(Park.On(Park.Along(r.Pos, r.Far) + 6f) - r.Pos); // facing the way on
            r.Pos.y = Park.Height(r.Pos.x, r.Pos.z);
            r.State = State.Ride; r.DownFor = 0f; r.Speed = 7f; r.Fakie = false; r.Safe = Rules.Safe;
            r.Vel = Park.Ahead(r.Yaw, Park.Normal(r.Pos.x, r.Pos.z)) * 7f;
        }

        static bool Touchable(in Rider r) => r.State != State.Down && r.State != State.Off && !r.Done && r.Safe <= 0f;

        /// <summary>They run into each other: the faster one takes half of what the other had open.</summary>
        void Meet()
        {
            ref var a = ref R[0]; ref var b = ref R[1];
            if (!Touchable(a) || !Touchable(b)) return;
            var d = Flat(a.Pos - b.Pos);
            if (d.sqrMagnitude > Rules.Touch * Rules.Touch || Mathf.Abs(a.Pos.y - b.Pos.y) > Rules.TouchHigh) return;
            float fa = a.Vel.magnitude, fb = b.Vel.magnitude;
            a.Safe = b.Safe = 1f;
            if (Mathf.Abs(fa - fb) < Rules.Faster)
            {
                var apart = d.normalized * 0.25f;
                if (a.State == State.Ride) a.Yaw = Park.Yaw(a.Vel.normalized + apart);
                if (b.State == State.Ride) b.Yaw = Park.Yaw(b.Vel.normalized - apart);
                Say(What.Bounce, 0);
                return;
            }
            int win = fa > fb ? 0 : 1, got = Tens(R[1 - win].Worth * Rules.Taken);
            Fall(1 - win);
            R[win].Score += got;
            Say(What.Knock, win, got);
        }

        // ---------------------------------------------------------------- how they stand, and the line

        /// <summary>Which way is ahead for a hand, and which way is up.</summary>
        public static void Stand(in Rider r, out Vector3 ahead, out Vector3 up)
        {
            if (r.State == State.Air && r.AirLong > 0f)
            {
                float s = Mathf.SmoothStep(0f, 1f, r.AirTime / r.AirLong);
                up = Vector3.LerpUnclamped(r.FromUp, r.ToUp, s).normalized;
                ahead = Vector3.LerpUnclamped(r.FromAhead, r.ToAhead, s + 1e-4f);
                ahead = (ahead - up * Vector3.Dot(ahead, up)).normalized;
                return;
            }
            if (r.State == State.Grind)
            {
                Park.Rails[r.Rail].At(Mathf.Clamp(r.RailAt, 0f, Park.Rails[r.Rail].Long), out ahead);
                ahead *= r.RailWay;
                up = (Vector3.up - ahead * ahead.y).normalized;
                return;
            }
            up = Park.Normal(r.Pos.x, r.Pos.z);
            ahead = Park.Ahead(r.Yaw, up);
        }

        public void Sync(Tape t)
        {
            int tick = Tick, all = Winner + 1 | First + 1 << 2;
            t.Do(ref tick); t.Do(ref all); t.Do(ref Left);
            Tick = tick; Winner = Mathf.Min((all & 3) - 1, 1); First = Mathf.Min((all >> 2 & 3) - 1, 1);
            Rider.Bits(t, ref owners);
            R[0].Sync(t); R[1].Sync(t);
            Moments.Sync(t);
        }
    }
}
