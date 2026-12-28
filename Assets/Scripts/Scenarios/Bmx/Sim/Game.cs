using System.Collections.Generic;
using UnityEngine;
using Tape = Hockey.Sim.Tape;

namespace Bmx.Sim
{
    /// <summary>
    /// Big Air, in steps of a sixtieth of a second. Two bikes in a park: jumps, spins, flips and grinds add up to a combo, which is
    /// theirs once they have ridden on for a moment, and gone if they fall before. Same sticks, same game: there is no luck in it.
    /// </summary>
    public sealed partial class Game
    {
        public readonly Rider[] R = new Rider[2];
        public readonly List<Moment> Events = new List<Moment>();
        public int Tick, Seed;
        public float Left = Rules.Seconds, Late;
        /// <summary>The gold spot, and how long it stays.</summary>
        public Spot Hot = Spot.None;
        public float HotLeft = Rules.HotFirst;
        public int Hots;
        public int Winner = -1;
        public bool Over;
        /// <summary>Time is up and it's level: the next points win.</summary>
        public bool Sudden;

        public Game(int seed) { Seed = seed; Reset(); }

        public void Reset()
        {
            for (int p = 0; p < 2; p++)
            {
                float side = p == 0 ? -1f : 1f;
                R[p] = new Rider { Pos = new Vector3(side * 10.5f, 0f, side * -7.5f), Yaw = p == 0 ? 0f : 180f, Rail = 0, From = Spot.None, ToUp = Vector3.up, FromUp = Vector3.up, ToAhead = Vector3.forward, FromAhead = Vector3.forward };
            }
        }

        public int Leader => R[0].Score == R[1].Score ? -1 : R[0].Score > R[1].Score ? 0 : 1;

        // ---------------------------------------------------------------- one step

        public void Step(in Stick a, in Stick b)
        {
            Tick++;
            if (Over)
            {
                // Nothing counts any more, but nobody freezes: they roll to a crawl
                for (int p = 0; p < 2; p++) One(p, new Stick { Move = new Vector2(0f, R[p].State == State.Ride ? -1f : 0f) });
                return;
            }
            Clock();
            for (int p = 0; p < 2; p++) One(p, p == 0 ? a : b);
            Touch();
            Judge();
        }

        void Say(Happening what, int who, int much = 0, Kind kind = Kind.None, bool gold = false, int turns = 0, int flips = 0) =>
            Events.Add(new Moment { What = what, Who = who, Much = much, Kind = kind, At = R[Mathf.Clamp(who, 0, 1)].Pos, Gold = gold, Turns = turns, Flips = flips });

        void Clock()
        {
            if (Left > 0f)
            {
                Left -= Rules.Dt;
                if (Left <= 0f) { Left = 0f; Say(Happening.Time, 0); }
            }
            else Late += Rules.Dt;
            HotLeft -= Rules.Dt;
            if (HotLeft > 0f) return;
            // Never the same twice in a row, and the same on both machines
            int n = (int)Spot.Count, next = (Hots * 7 + Seed % 97 * 3 + Hots * Hots) % n;
            if (next == (int)Hot) next = (next + 3) % n;
            Hot = (Spot)next; Hots++; HotLeft = Rules.HotLasts;
            Say(Happening.Hot, 0, next);
        }

        /// <summary>Once time is up, whatever is still going on counts; then it's whoever has more.</summary>
        void Judge()
        {
            if (Left > 0f) return;
            if (!Sudden)
            {
                bool still = false;
                for (int p = 0; p < 2; p++) still |= R[p].State == State.Air || R[p].State == State.Grind || R[p].Combo;
                if (still && Late < Rules.Grace) return;
            }
            if (Leader >= 0) { Winner = Leader; Over = true; }
            else Sudden = true;
        }

        // ---------------------------------------------------------------- one rider

        public static Vector3 Along(float yaw, Vector3 up)
        {
            float a = yaw * Mathf.Deg2Rad;
            var h = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            return (h - up * Vector3.Dot(h, up)).normalized;
        }

        static float YawOf(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;

        void One(int p, in Stick now)
        {
            ref var r = ref R[p];
            var before = r.Held;
            r.Held = now;
            float dt = Rules.Dt;
            r.Safe = Mathf.Max(0f, r.Safe - dt); r.NoRail = Mathf.Max(0f, r.NoRail - dt); r.PopLeft = Mathf.Max(0f, r.PopLeft - dt);
            r.Swing = Mathf.MoveTowards(r.Swing, 0f, 560f * dt);
            int pressed = now.Buttons & ~before.Buttons & (Stick.Bars | Stick.Whip | Stick.Super);
            if (pressed != 0) { r.Next = (pressed & Stick.Bars) != 0 ? Stick.Bars : (pressed & Stick.Whip) != 0 ? Stick.Whip : Stick.Super; r.NextFor = 0f; }
            else if (r.Next != 0 && (r.NextFor += dt) > Rules.Waits && !now.Has(r.Next)) r.Next = 0;
            if (r.State == State.Down)
            {
                Tumble(ref r, dt);
                if ((r.DownFor -= dt) <= 0f) GetUp(p);
                return;
            }

            // Crouch, and let go to jump
            bool held = now.Has(Stick.Jump), let = !held && before.Has(Stick.Jump);
            if (held) r.Crouch = Mathf.Min(1f, r.Crouch + dt / Rules.Charge);
            if (let) { r.Pop = Mathf.Max(0.35f, r.Crouch); r.PopLeft = Rules.PopLasts; }
            if (!held) r.Crouch = Mathf.MoveTowards(r.Crouch, 0f, dt * 6f);
            // A bunny hop needs none of that: one press, and up. On a ramp it waits for the lip like any other jump
            if (now.Has(Stick.Hop) && !before.Has(Stick.Hop)) { r.Pop = Mathf.Max(Rules.Bunny, r.Crouch); r.PopLeft = Rules.PopLasts; }

            for (int k = 0; k < Rules.Fine; k++)
            {
                float d = dt / Rules.Fine;
                if (r.State == State.Ride) Roll(p, d);
                else if (r.State == State.Air) Fly(p, d);
                else if (r.State == State.Grind) Slide(p, d);
            }
            if (r.State == State.Air) Hands(p);

            if (r.Linking && r.State == State.Ride && r.Combo && ((r.LinkLeft -= dt) <= 0f || Left <= 0f)) Bank(p);
        }

        void Roll(int p, float dt)
        {
            ref var r = ref R[p];
            var n = Park.Normal(r.Pos.x, r.Pos.z);
            var move = r.Held.Move;
            r.Yaw += Mathf.Clamp(move.x, -1f, 1f) * Mathf.Lerp(Rules.Turn, Rules.FastTurn, r.Speed / Rules.Sprint) * dt;
            var t = Along(r.Yaw, n);

            bool hard = r.Held.Has(Stick.Pedal);
            float want = hard ? Rules.Hard : move.y > 0.35f ? Rules.Sprint : Rules.Cruise;
            if (move.y < -0.35f) { if (r.Speed > Rules.Slow) r.Speed = Mathf.Max(Rules.Slow, r.Speed - Rules.Brake * dt); }
            else if (r.Speed < want) r.Speed += (hard ? Rules.HardPush : Rules.Push) * (1.15f - r.Speed / want) * dt;
            else r.Speed -= (r.Speed - want) * Rules.Drag * dt;
            r.Speed -= Rules.Gravity * Rules.Climb * t.y * dt;
            if (r.Speed < 1.6f && t.y > 0.1f)
            {
                // Not enough to get up there: round it goes, and down again
                float down = YawOf(n);
                r.Yaw = Mathf.MoveTowardsAngle(r.Yaw, down, 420f * dt);
                r.Speed = 1.6f;
                t = Along(r.Yaw, n);
                r.PopLeft = 0f;
            }
            // Let go too early on the way up: it isn't lost, but there's less of it
            if (t.y >= 0.2f && r.PopLeft > 0f && r.PopLeft < 0.05f) { r.PopLeft = 0.05f; r.Pop = Mathf.Min(r.Pop, Rules.EarlyPop); }

            // Off the top of something the ground falls away quicker than the bike does. It looks a hand's breadth ahead for that: right at the edge the ground no longer says how steep the ramp was.
            var last = r.Vel;
            var to = r.Pos + t * (r.Speed * dt);
            float inside = Park.Inside(to.x, to.z), h = Park.Height(to);
            if (inside < 0.12f)
            {
                var inward = Park.In(r.Pos.x, r.Pos.z);
                float outward = -Vector3.Dot(last, inward);
                if (last.y > 2.6f) { OffWall(p, last, inward); return; }
                if (outward > 0f) r.Yaw = YawOf(t + inward * (2f * -Vector3.Dot(t, inward) + 0.2f)); // too slow for the lip: turn on it
                float back = 0.16f - inside;
                to = new Vector3(to.x, 0f, to.z) + inward * back;
                r.Pos = new Vector3(to.x, Park.Height(to), to.z);
                r.Vel = Along(r.Yaw, Park.Normal(to.x, to.z)) * r.Speed;
                return;
            }
            float soon = 0.2f / Mathf.Max(1f, r.Speed);
            var ahead = r.Pos + last * soon;
            if (ahead.y - 0.5f * Rules.Gravity * soon * soon - Park.Height(ahead) > 0.03f)
            {
                var up = last; up.y += Popped(ref r);
                if (Flight(r.Pos, up, out _, out _) > Rules.Glued) { Leave(p, last, up, false); return; }
            }
            to.y = h;
            r.Pos = to;
            r.Vel = Along(r.Yaw, Park.Normal(to.x, to.z)) * r.Speed;

            // On the flat, or anywhere that isn't a ramp up: a hop at once. On the way up it waits for the lip.
            if (r.PopLeft > 0f && t.y < 0.2f)
            {
                var up = r.Vel; up.y = Mathf.Max(up.y, 0f) + Rules.Hop * Mathf.Lerp(0.72f, 1.18f, r.Pop);
                r.PopLeft = 0f; r.Crouch = 0f;
                Say(Happening.Hop, p);
                Leave(p, r.Vel, up, false);
                r.Bunny = r.Held.Has(Stick.Hop);
            }
        }

        /// <summary>What a jump adds at a lip: all of it if it was let go just before, some if it's still held.</summary>
        static float Popped(ref Rider r)
        {
            float k = r.PopLeft > 0f ? r.Pop : r.Held.Has(Stick.Jump) ? r.Crouch * 0.6f : 0f;
            return k * Rules.Pop;
        }

        /// <summary>How long it's in the air, and where and how fast it comes down.</summary>
        public static float Flight(Vector3 at, Vector3 v, out Vector3 to, out Vector3 how)
        {
            float t = 0f;
            const float d = Rules.Dt / Rules.Fine;
            while (t < 6f)
            {
                Move(ref at, ref v, d);
                t += d;
                if (at.y <= Park.Height(at) && v.y < 4f) break;
            }
            to = at; how = v;
            return t;
        }

        static void Move(ref Vector3 at, ref Vector3 v, float dt)
        {
            at += v * dt;
            at.y -= 0.5f * Rules.Gravity * dt * dt;
            v.y -= Rules.Gravity * dt;
            // Nobody leaves the park
            if (Park.Inside(at.x, at.z) >= 0.3f) return;
            var inward = Park.In(at.x, at.z);
            float outward = -Vector3.Dot(v, inward);
            if (outward > -Rules.Inward) v += inward * (outward + Rules.Inward);
        }

        void OffWall(int p, Vector3 v, Vector3 inward)
        {
            ref var r = ref R[p];
            var side = new Vector3(v.x, 0f, v.z);
            side -= inward * Vector3.Dot(side, inward);
            float all = v.magnitude;
            var up = side * 0.9f + inward * Rules.Inward;
            up.y = Mathf.Sqrt(Mathf.Max(6f, all * all - side.sqrMagnitude)) * Rules.Lift + Popped(ref r);
            r.Pos += inward * Mathf.Max(0f, 0.3f - Park.Inside(r.Pos.x, r.Pos.z));
            r.Pos.y = Mathf.Max(r.Pos.y, Park.Height(r.Pos));
            // Round to the side it was going anyway, or where the stick points
            var right = Vector3.Cross(Vector3.up, -inward);
            float lean = Vector3.Dot(side, right) + r.Held.Move.x * 2f;
            r.Round = lean < 0f ? -1f : 1f;
            Leave(p, v, up, true);
        }

        /// <summary>was: how it rolled until now. v: how it flies.</summary>
        void Leave(int p, Vector3 was, Vector3 v, bool wall)
        {
            ref var r = ref R[p];
            bool popped = r.PopLeft > 0f;
            r.State = State.Air;
            r.From = Park.At(r.Pos);
            r.Wall = wall; r.Bunny = false;
            r.AirTime = 0f;
            r.FromAhead = was.sqrMagnitude > 0.01f ? was.normalized : Along(r.Yaw, Vector3.up);
            var side = Vector3.Cross(Vector3.up, r.FromAhead).normalized;
            r.FromUp = Vector3.Cross(r.FromAhead, side).normalized;
            r.Vel = v;
            r.AirLong = Flight(r.Pos, v, out var to, out var how);
            r.ToUp = Park.Normal(to.x, to.z);
            var down = how - r.ToUp * Vector3.Dot(how, r.ToUp);
            r.ToAhead = down.sqrMagnitude > 0.05f ? down.normalized : Along(r.Yaw, r.ToUp);
            r.Spin = r.SpinV = r.Flip = r.FlipV = 0f; r.Swing = 0f;
            r.Trick = Trick.None; r.TrickAt = r.Stretch = r.Supers = 0f; r.Whips = r.Barspins = 0;
            r.Free = Mathf.Abs(r.Held.Move.y) < 0.35f;
            r.PopLeft = 0f; r.Linking = false;
            if (popped) r.Crouch = 0f;
            Say(Happening.Launch, p, Mathf.RoundToInt(r.AirLong * 100f), Kind.None, r.From == Hot && Hot != Spot.None);
        }

        // ---------------------------------------------------------------- in the air

        void Hands(int p)
        {
            ref var r = ref R[p];
            var now = r.Held;
            float dt = Rules.Dt;
            if (Mathf.Abs(now.Move.y) < 0.35f) r.Free = true;

            // A thumb is never quite straight: only what's clearly meant counts
            float wide = Mathf.Abs(now.Move.x), tall = Mathf.Abs(now.Move.y);
            float turn = wide > 0.35f && wide > tall * 0.55f && r.AirTime > 0.1f ? now.Move.x : 0f;
            Whirl(ref r.Spin, ref r.SpinV, turn * Rules.Spin, 180f, Rules.Spin, dt);
            float over = r.Free && tall > 0.35f && tall > wide * 0.55f ? -now.Move.y : 0f; // pull back: a backflip
            Whirl(ref r.Flip, ref r.FlipV, over * Rules.Flip, 360f, Rules.Flip, dt);

            if (r.Trick != Trick.None) r.TrickAt += dt;
            if (r.Trick == Trick.Bars && r.TrickAt >= Rules.Barspin) { r.Barspins++; r.Trick = Trick.None; }
            if (r.Trick == Trick.Whip && r.TrickAt >= Rules.Tailwhip) { r.Whips++; r.Trick = Trick.None; }
            bool out_ = r.Trick == Trick.Super && now.Has(Stick.Super);
            r.Stretch = Mathf.MoveTowards(r.Stretch, out_ ? 1f : 0f, dt / Rules.Reach);
            if (r.Stretch >= 0.99f) r.Supers += dt;
            if (r.Trick == Trick.Super && !out_ && r.Stretch <= 0f) r.Trick = Trick.None;

            // One press, one trick. What was asked for on the ramp or during the last one begins now, if there's still time for it
            if (r.Trick != Trick.None) return;
            r.TrickAt = 0f;
            if (r.Next == 0 || r.Next == Stick.Super && !now.Has(Stick.Super)) return;
            float takes = r.Next == Stick.Bars ? Rules.Barspin * Rules.TrickSlack : r.Next == Stick.Whip ? Rules.Tailwhip * Rules.TrickSlack : Rules.Reach * 2f;
            if (r.NextFor > 0f && r.AirLong - r.AirTime < takes + 0.05f) return;
            if (r.Next == Stick.Bars) { r.Trick = Trick.Bars; Say(Happening.Bars, p); }
            else if (r.Next == Stick.Whip) { r.Trick = Trick.Whip; Say(Happening.Whip, p); }
            else { r.Trick = Trick.Super; Say(Happening.Super, p); }
            r.Next = 0;
        }

        /// <summary>Turns as long as it's asked to, then comes to rest at the next place where it could land.</summary>
        static void Whirl(ref float at, ref float v, float ask, float each, float most, float dt)
        {
            if (ask != 0f) v = Mathf.MoveTowards(v, ask, most * 9f * dt);
            else
            {
                float goal = Mathf.Round((at + v * Rules.Lead) / each) * each;
                v = Mathf.Clamp((goal - at) * Rules.Settle, -most, most);
                if (Mathf.Abs(goal - at) < 0.5f) { at = goal; v = 0f; return; }
            }
            at += v * dt;
        }

        static float Off(float angle, float each) => Mathf.Abs(angle - Mathf.Round(angle / each) * each);

        void Fly(int p, float dt)
        {
            ref var r = ref R[p];
            r.AirTime += dt;
            Move(ref r.Pos, ref r.Vel, dt);
            if (r.NoRail <= 0f && r.Vel.y < 2.5f && Catch(p)) return;
            if (r.Pos.y > Park.Height(r.Pos) || r.Vel.y >= 4f) return;
            r.Pos.y = Park.Height(r.Pos);
            Touchdown(p);
        }

        /// <summary>Whether it could come down like this. Sloppy: only just.</summary>
        static bool Lands(in Rider r, out bool sloppy)
        {
            float flip = Off(r.Flip, 360f), spin = Off(r.Spin, 180f);
            sloppy = flip > Rules.Sloppy || spin > Rules.Sloppy;
            if (flip > Rules.FlipSlack || spin > Rules.SpinSlack) return false;
            if (r.Trick == Trick.Bars && r.TrickAt < Rules.Barspin * Rules.TrickSlack && r.TrickAt > 0.08f) return false;
            if (r.Trick == Trick.Whip && r.TrickAt < Rules.Tailwhip * Rules.TrickSlack && r.TrickAt > 0.08f) return false;
            return r.Stretch < 0.45f;
        }

        void Touchdown(int p)
        {
            ref var r = ref R[p];
            if (!Lands(r, out bool sloppy)) { Fall(p); return; }
            Tricks(p, sloppy);
            int halves = Mathf.RoundToInt(r.Spin / 180f);
            var n = Park.Normal(r.Pos.x, r.Pos.z);
            var flat = r.Vel - n * Vector3.Dot(r.Vel, n);
            float hard = r.Vel.magnitude;
            var way = flat.sqrMagnitude > 0.3f ? flat.normalized : r.ToAhead;
            r.Yaw = YawOf(way);
            r.Speed = Mathf.Clamp(Mathf.Max(flat.magnitude, hard * 0.82f), 4f, 15f) * (sloppy ? 0.6f : 1f);
            r.State = State.Ride;
            r.Vel = Along(r.Yaw, n) * r.Speed;
            r.Swing = (halves & 1) != 0 ? 180f : 0f;
            r.Trick = Trick.None; r.Stretch = 0f; r.Next = 0;
            r.Linking = true; r.LinkLeft = Rules.Link;
            Say(sloppy ? Happening.Sloppy : Happening.Land, p, Mathf.RoundToInt(r.AirTime * 100f));
        }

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
                float high = r.Pos.y - at.y;
                if (high > Rules.Above || high < -Rules.Below) continue;
                var go = new Vector3(r.Vel.x, 0f, r.Vel.z);
                float along = Vector3.Dot(go, way);
                if (go.sqrMagnitude < 1f || Mathf.Abs(along) < 0.6f * go.magnitude) continue;
                if (!Lands(r, out bool sloppy)) return false;
                Tricks(p, sloppy);
                r.State = State.Grind; r.Rail = i; r.RailAt = s; r.RailWay = Mathf.Sign(along); r.RailTime = 0f;
                r.Speed = Mathf.Max(6f, go.magnitude);
                r.Pos = at; r.Yaw = YawOf(way * r.RailWay); r.Vel = way * (r.RailWay * r.Speed);
                r.Trick = Trick.None; r.Stretch = 0f; r.Next = 0; r.Linking = false; r.Crouch = r.PopLeft = 0f;
                Say(Happening.Grind, p, i);
                return true;
            }
            return false;
        }

        void Slide(int p, float dt)
        {
            ref var r = ref R[p];
            var rail = Park.Rails[r.Rail];
            r.RailTime += dt;
            r.Speed = Mathf.MoveTowards(r.Speed, Rules.GrindSpeed, 3f * dt);
            r.RailAt += r.RailWay * r.Speed * dt;
            bool end = r.RailAt <= 0f || r.RailAt >= rail.Long, hop = r.PopLeft > 0f;
            r.Pos = rail.At(Mathf.Clamp(r.RailAt, 0f, rail.Long), out var way);
            way *= r.RailWay;
            r.Vel = way * r.Speed;
            r.Yaw = YawOf(way);
            if (!end && !hop) return;

            bool gold = rail.Spot == Hot;
            Add(p, rail.Spot == Spot.Rainbow ? Kind.Rainbow : Kind.Grind, (rail.Spot == Spot.Rainbow ? 2f : 1f) * (Rules.Rail + Rules.RailSecond * r.RailTime), gold);
            Say(Happening.Off, p);
            var v = r.Vel;
            v.y = Mathf.Max(0f, v.y * 0.5f) + (hop || r.Held.Has(Stick.Jump) ? Rules.OffHop : Rules.OffRail);
            r.NoRail = 0.45f;
            Leave(p, new Vector3(r.Vel.x, 0f, r.Vel.z), v, false);
            r.From = rail.Spot;
        }

        // ---------------------------------------------------------------- falling, and each other

        void Fall(int p)
        {
            ref var r = ref R[p];
            r.State = State.Down; r.DownFor = Rules.Down; r.Falls++;
            r.Vel = new Vector3(r.Vel.x, 0f, r.Vel.z) * 0.4f;
            int lost = r.Worth;
            Clear(ref r);
            r.Trick = Trick.None; r.Stretch = 0f; r.Next = 0; r.Crouch = r.PopLeft = 0f;
            Say(Happening.Crash, p, lost);
        }

        /// <summary>From wherever it was they drop to the ground and slide to a stop, and down off the wall if they fell there.</summary>
        static void Tumble(ref Rider r, float dt)
        {
            var inward = Park.In(r.Pos.x, r.Pos.z);
            float need = Park.Wall.Long + 0.5f - Park.Inside(r.Pos.x, r.Pos.z);
            if (need > 0f)
            {
                r.Vel += inward * Mathf.Max(0f, -Vector3.Dot(r.Vel, inward));
                r.Pos += inward * Mathf.Min(need, Rules.Slither * dt);
                r.Yaw = Mathf.MoveTowardsAngle(r.Yaw, YawOf(inward), 200f * dt);
            }
            r.Vel.y -= Rules.Gravity * dt;
            r.Pos += r.Vel * dt;
            float ground = Park.Height(r.Pos);
            if (r.Pos.y > ground + 0.08f) return;
            r.Pos.y = ground;
            r.Vel = new Vector3(r.Vel.x, 0f, r.Vel.z) * Mathf.Exp(-3.5f * dt);
        }

        void GetUp(int p)
        {
            ref var r = ref R[p];
            // Off whatever ramp it was, facing where there is room
            var inward = Park.In(r.Pos.x, r.Pos.z);
            float need = Park.Wall.Long + 0.5f - Park.Inside(r.Pos.x, r.Pos.z);
            if (need > 0f) { r.Pos += inward * need; r.Yaw = YawOf(inward); }
            r.Pos.y = Park.Height(r.Pos);
            r.State = State.Ride; r.Speed = 5f; r.Vel = Along(r.Yaw, Park.Normal(r.Pos.x, r.Pos.z)) * r.Speed; r.Swing = 0f;
            r.Safe = Rules.Safe; r.Spin = r.Flip = 0f;
        }

        /// <summary>They ran into each other: whoever is faster stays up, and takes half of what the other hadn't got home yet.</summary>
        void Touch()
        {
            ref var a = ref R[0]; ref var b = ref R[1];
            if (a.State == State.Down || b.State == State.Down || a.Safe > 0f || b.Safe > 0f || Over) return;
            float dx = a.Pos.x - b.Pos.x, dz = a.Pos.z - b.Pos.z;
            if (dx * dx + dz * dz > Rules.Touch * Rules.Touch || Mathf.Abs(a.Pos.y - b.Pos.y) > Rules.TouchHigh) return;
            float fa = a.Vel.magnitude, fb = b.Vel.magnitude;
            int win = Mathf.Abs(fa - fb) < Rules.Faster ? -1 : fa > fb ? 0 : 1;
            a.Safe = b.Safe = 1f;
            if (win < 0)
            {
                // Level: shoulders, no more
                var apart = new Vector3(dx, 0f, dz).normalized;
                if (a.State == State.Ride) a.Yaw = YawOf(a.Vel.normalized + apart * 0.9f);
                if (b.State == State.Ride) b.Yaw = YawOf(b.Vel.normalized - apart * 0.9f);
                Say(Happening.Bounce, 0);
                return;
            }
            int lose = 1 - win, got = Mathf.RoundToInt(R[lose].Worth * Rules.Taken);
            Fall(lose);
            R[win].Score += got;
            Say(Happening.Knock, win, got);
        }

        // ---------------------------------------------------------------- online

        public const int Size = 10 + 2 * 64;

        public void Sync(Tape t)
        {
            t.Do(ref Tick); t.Do(ref Seed); t.Do(ref Left); t.Do(ref Late); t.Do(ref Hot); t.Do(ref HotLeft); t.Do(ref Hots); t.Do(ref Winner); t.Do(ref Over); t.Do(ref Sudden);
            for (int p = 0; p < 2; p++) R[p].Sync(t);
        }
    }
}
