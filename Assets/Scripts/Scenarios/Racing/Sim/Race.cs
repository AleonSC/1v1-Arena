using System;
using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Racing.Sim
{
    /// <summary>
    /// Owns the cars and the rules: grid, contact, slipstream, laps and placing. Cars 0 and 1 are the two
    /// players; the rest are traffic driven by the computer.
    /// </summary>
    public sealed class Race : IGame
    {
        public const int CarCount = 8, Players = 2, LapCount = 3;
        public const float Dt = 1f / 120f;

        public readonly Track Track;
        public readonly Car[] Cars = new Car[CarCount];
        public readonly List<Car> Order = new List<Car>();
        readonly Comparison<Car> byPlace = ComparePlace;
        readonly Driver[] drivers = new Driver[CarCount];
        readonly CarInput[] pressed = new CarInput[Players];
        public readonly Items Items;

        /// <summary>Race clock.</summary>
        public float Time { get; private set; }
        /// <summary>Steps so far.</summary>
        public int Tick { get; private set; }
        /// <summary>What a player was pressing in the latest step.</summary>
        public CarInput Pressed(int player) => pressed[player];
        /// <summary>Cars driven by the computer.</summary>
        public readonly bool[] Computer = new bool[CarCount];

        /// <param name="botSkill">Engine power of a computer-driven player, 1 = the same as a human's.</param>
        /// <param name="seed">Decides what comes out of the item boxes and which roads the computer takes.</param>
        public Race(Track track, float botSkill = 0.985f, int seed = 1)
        {
            Track = track;
            for (int i = 0; i < CarCount; i++)
            {
                var car = Cars[i] = new Car();
                bool player = i < Players;
                // Traffic starts in front, two wide. The players share the back row, side by side.
                int slot = i - Players, last = CarCount - Players;
                car.pose.progress = -8f - (player ? last : slot) * 8f;
                car.pose.x = (player ? i : slot) % 2 == 0 ? -3f : 3f;
                car.previous = car.pose;
                Computer[i] = !player;
                drivers[i] = new Driver(i, player ? botSkill : 0.995f - 0.012f * (slot + 1), seed);
                Order.Add(car);
            }
            Items = new Items(this, seed);
            UpdateOrder();
        }

        /// <summary>Advance one tick. `inputs` holds what each player is pressing.</summary>
        public void Step(CarInput[] inputs)
        {
            Time += Dt;
            Tick++;
            float leader = Mathf.Max(Cars[0].pose.progress, Cars[1].pose.progress);
            for (int i = 0; i < CarCount; i++)
            {
                Car car = Cars[i];
                car.bump = 0;
                car.draft = Draft(car);
                bool computer = Computer[i] || car.finishTime >= 0;
                float power = computer ? drivers[i].Skill : 1f;
                // Gentle catch-up keeps the traffic near the leading player, and a bot near its rival.
                float mark = i < Players ? Cars[1 - i].pose.progress : leader;
                if (computer) power += Mathf.Clamp((mark - car.pose.progress) / 350f, -1f, 1f) * 0.065f;
                CarInput input = computer ? drivers[i].Drive(this, car, Dt) : inputs[i];
                if (i < Players) pressed[i] = input;
                car.Step(Track, input, Dt, power);
            }
            Collide();
            Items.Step(pressed, Dt);
            foreach (var car in Cars) CountLaps(car);
            UpdateOrder();
            for (int i = 0; i < Players; i++) Cars[i].tally.Count(Cars[i], Dt);
        }

        /// <summary>The whole race, onto the tape or from it, so that it can go on on another machine. See Online.cs.</summary>
        public void Sync(Tape t)
        {
            int tick = Tick;
            float time = Time;
            t.Do(ref tick); t.Do(ref time);
            Tick = tick;
            Time = time;
            for (int i = 0; i < CarCount; i++)
            {
                Cars[i].Sync(t, i < Players);
                drivers[i].Sync(t, Track);
            }
            for (int i = 0; i < Players; i++) pressed[i].Sync(t);
            Items.Sync(t);
            if (!t.Writing) Order.Sort((a, b) => a.place.CompareTo(b.place));
        }

        float Draft(Car me)
        {
            float best = 0;
            if (me.along < 50 || me.Inside) return 0;
            foreach (var other in Cars)
            {
                float gap = Track.Gap(me.pose.progress, other.pose.progress);
                if (gap < 4f || gap > 40f || other.pose.lane != me.pose.lane || other.Gone) continue;
                float dx = Mathf.Abs(other.pose.x - me.pose.x);
                best = Mathf.Max(best, Mathf.Clamp01((3.2f - dx) / 1.5f) * (1 - gap / 50f));
            }
            return best;
        }

        void Collide()
        {
            for (int i = 0; i < CarCount; i++)
                for (int j = i + 1; j < CarCount; j++)
                {
                    Car a = Cars[i], b = Cars[j];
                    if (a.Inside || b.Inside) continue;
                    if (a.pose.lane == b.pose.lane) { Collide(a, b); continue; }
                    // On either side of where two roads part. Measure both from the same road, then put things back.
                    if (Mathf.Abs(Track.Gap(a.pose.progress, b.pose.progress)) > 8f) continue;
                    int lane = b.pose.lane;
                    CarPose pose = b.pose, previous = b.previous;
                    float along = b.along, side = b.side;
                    b.MoveTo(Track, a.pose.lane);
                    if (Collide(a, b)) { b.MoveTo(Track, lane); b.previous = previous; }
                    else { b.pose = pose; b.previous = previous; b.along = along; b.side = side; }
                }
        }

        // Rotated boxes: find the shallowest overlap, push apart, then exchange momentum at the contact
        // point. This runs every tick the cars touch, so leaning on a rival pushes them for as long as you do it,
        // and off-centre pushes turn them. What the tyres make of that is up to Car.
        bool Collide(Car a, Car b)
        {
            const float friction = 0.2f;
            float ds = Track.Gap(a.pose.progress, b.pose.progress), dx = b.pose.x - a.pose.x;
            float touch = (Car.HalfLength + Car.HalfWidth) * 2;
            if (Mathf.Abs(ds) > touch * 1.5f) return false;
            float scale = Track.At(a.pose.lane, a.pose.progress).scale;
            ds *= scale;
            if (Mathf.Abs(ds) > touch || Mathf.Abs(dx) > touch || Mathf.Abs(a.pose.y - b.pose.y) > 1.1f) return false;

            float depth = float.MaxValue, ns = 0, nx = 0;
            for (int k = 0; k < 4; k++)
            {
                float angle = (k < 2 ? a : b).pose.yaw + (k % 2) * Mathf.PI * 0.5f;
                float s = Mathf.Cos(angle), x = Mathf.Sin(angle), gap = ds * s + dx * x;
                float overlap = Reach(a, s, x) + Reach(b, s, x) - Mathf.Abs(gap);
                if (overlap <= 0) return false;
                if (overlap >= depth) continue;
                depth = overlap;
                float sign = gap >= 0 ? 1 : -1;
                ns = s * sign;
                nx = x * sign;
            }

            // A phased car goes straight through, but can't come back while it is inside another.
            if (a.Phased || b.Phased)
            {
                Car ghost = a.Phased ? a : b;
                ghost.phase = Mathf.Max(ghost.phase, 2 * Dt);
                return false;
            }

            // Contact point: the average of the corners that are inside the other car.
            float cs = 0, cx = 0;
            int count = 0;
            for (int k = 0; k < 4; k++)
            {
                a.Corner(k, out float s, out float x);
                if (Inside(b, s - ds, x - dx)) { cs += s; cx += x; count++; }
                b.Corner(k, out s, out x);
                if (Inside(a, s + ds, x + dx)) { cs += s + ds; cx += x + dx; count++; }
            }
            if (count > 0) { cs /= count; cx /= count; }
            else { cs = ds * 0.5f; cx = dx * 0.5f; }

            a.pose.progress -= ns * depth * 0.5f / scale;
            a.pose.x -= nx * depth * 0.5f;
            b.pose.progress += ns * depth * 0.5f / scale;
            b.pose.x += nx * depth * 0.5f;

            float bs = cs - ds, bx = cx - dx;
            float vs = (a.along - a.yawRate * cx) - (b.along - b.yawRate * bx);
            float vx = (a.side + a.yawRate * cs) - (b.side + b.yawRate * bs);
            float closing = vs * ns + vx * nx;
            if (closing <= 0) return true;
            // Hits bounce; leaning doesn't, so the cars stay in contact.
            float bounce = 0.35f * Mathf.Clamp01((closing - 2f) / 8f);
            // Whoever runs into the back of the other keeps their nose straight.
            float endA = a.End(cs, cx), endB = b.End(bs, bx);
            float twistA = Car.TwistFrom(endA, endB), twistB = Car.TwistFrom(endB, endA);
            float push = (1 + bounce) * closing / (Car.Yield(ns, nx, cs, cx) + Car.Yield(ns, nx, bs, bx));
            float rub = Mathf.Clamp((vx * ns - vs * nx) * 0.25f, -friction * push, friction * push);
            float js = ns * push - nx * rub, jx = nx * push + ns * rub;
            // A shield shrugs most of it off, and the other car gets that too.
            float toA = a.shield > 0 ? 0.25f : b.shield > 0 ? 1.5f : 1, toB = b.shield > 0 ? 0.25f : a.shield > 0 ? 1.5f : 1;
            a.Knock(-js * toA, -jx * toA, cs, cx, twistA);
            b.Knock(js * toB, jx * toB, bs, bx, twistB);
            a.bump = Mathf.Max(a.bump, closing);
            b.bump = Mathf.Max(b.bump, closing);
            return true;
        }

        static float Reach(Car c, float s, float x)
        {
            float sin = Mathf.Sin(c.pose.yaw), cos = Mathf.Cos(c.pose.yaw);
            return Car.HalfLength * Mathf.Abs(s * cos + x * sin) + Car.HalfWidth * Mathf.Abs(x * cos - s * sin);
        }

        static bool Inside(Car c, float s, float x)
        {
            float sin = Mathf.Sin(c.pose.yaw), cos = Mathf.Cos(c.pose.yaw);
            return Mathf.Abs(s * cos + x * sin) <= Car.HalfLength && Mathf.Abs(x * cos - s * sin) <= Car.HalfWidth;
        }

        void CountLaps(Car car)
        {
            if (car.pose.progress < (car.lapsDone + 1) * Track.Length) return;
            car.lapsDone++;
            car.lastLap = Time - car.lapStart;
            car.lapStart = Time;
            if (car.bestLap <= 0 || car.lastLap < car.bestLap) car.bestLap = car.lastLap;
            if (car.lapsDone == LapCount) car.finishTime = Time;
        }

        static int ComparePlace(Car a, Car b)
        {
            bool fa = a.finishTime >= 0, fb = b.finishTime >= 0;
            if (fa && fb && a.finishTime != b.finishTime) return a.finishTime.CompareTo(b.finishTime);
            if (fa != fb) return fa ? -1 : 1;
            return b.pose.progress.CompareTo(a.pose.progress);
        }

        void UpdateOrder()
        {
            Order.Sort(byPlace);
            for (int i = 0; i < Order.Count; i++) Order[i].place = i + 1;
        }
    }
}
