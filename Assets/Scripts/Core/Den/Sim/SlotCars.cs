using System;
using System.Collections.Generic;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// The way round one of the slot-car sets, in its own space: x to the right, z ahead, (0, 0) in the middle of what it takes up. It's made of straights and
    /// curves, like the real ones, and cut into short steps, all as long as each other. Art/Den/toys.py builds the track from the same steps (tracks.json).
    /// </summary>
    public sealed class Course
    {
        /// <summary>How wide the track is, how far each slot is from its middle, and how thick it is.</summary>
        public const float Wide = 0.13f, Lane = 0.031f, Thick = 0.012f;
        public const int Lanes = 2;

        public struct Spot
        {
            public Vector2 At, Way;
            /// <summary>How high the track is here, and how sharply it turns: one over the radius, more than 0 to the right.</summary>
            public float Up, Bend;
        }

        public readonly string Model;
        /// <summary>How many times round a race is.</summary>
        public readonly int Laps;
        public readonly Spot[] Spots;
        /// <summary>How far it is round the middle, and how far a step is.</summary>
        public readonly float Long, Step;
        readonly float[][] far; // how far along its own slot a car is at each spot

        /// <summary>The slot on the outside is longer, so its motor gets a bit more out of every turn, and it's a fair race. The factory thought of everything.</summary>
        public readonly float Even;

        public float Round(int lane) => far[lane][Spots.Length];

        Course(string model, int laps, float even, Vector2 start, float heading, (float Long, float Turn)[] parts, Func<Vector2, float, float> up = null)
        {
            Model = model; Laps = laps; Even = even;
            foreach (var p in parts) Long += p.Long;
            int n = Mathf.RoundToInt(Long / 0.01f);
            Step = Long / n;
            Spots = new Spot[n];
            Vector2 at = start;
            float turn = heading, done = 0f;
            int k = 0;
            foreach (var p in parts)
            {
                float bend = p.Turn * Mathf.Deg2Rad / p.Long;
                for (; k < n && k * Step < done + p.Long - 1e-5f; k++)
                {
                    float d = k * Step - done, a = turn + bend * d;
                    Spots[k] = new Spot { At = at + Arc(turn, bend, d), Way = Aim(a), Bend = bend };
                    if (up != null) Spots[k].Up = up(Spots[k].At, k * Step);
                }
                at += Arc(turn, bend, p.Long);
                turn += p.Turn * Mathf.Deg2Rad;
                done += p.Long;
            }
            End = at; Turned = turn - heading;
            far = new float[Lanes][];
            for (int lane = 0; lane < Lanes; lane++)
            {
                far[lane] = new float[n + 1];
                for (int i = 0; i < n; i++) far[lane][i + 1] = far[lane][i] + (Slot(i + 1, lane) - Slot(i, lane)).magnitude;
            }
        }

        /// <summary>Where it ends, and how far round it has gone by then: it has to be back where it started.</summary>
        public readonly Vector2 End;
        public readonly float Turned;

        static Vector2 Aim(float a) => new Vector2(Mathf.Cos(a), -Mathf.Sin(a));
        static Vector2 Arc(float turn, float bend, float d)
        {
            if (Mathf.Abs(bend) < 1e-5f) return Aim(turn) * d;
            float a = turn + bend * d;
            return new Vector2(Mathf.Sin(a) - Mathf.Sin(turn), Mathf.Cos(a) - Mathf.Cos(turn)) / bend;
        }

        /// <summary>Which side of the middle a slot is on: the first one is on the right.</summary>
        public static float Side(int lane) => lane == 0 ? Lane : -Lane;
        Vector3 Slot(int i, int lane)
        {
            var s = Spots[i % Spots.Length];
            return new Vector3(s.At.x + s.Way.y * Side(lane), s.Up, s.At.y - s.Way.x * Side(lane));
        }

        /// <summary>Where a car is that has come this far, and which way it points. bend: how sharply its slot turns there.</summary>
        public void Where(int lane, float dist, out Vector3 at, out Vector3 way, out float bend)
        {
            var f = far[lane];
            int n = Spots.Length;
            float d = Mathf.Repeat(dist, f[n]);
            int i = Array.BinarySearch(f, d);
            if (i < 0) i = ~i - 1;
            i = Mathf.Clamp(i, 0, n - 1);
            float k = (d - f[i]) / (f[i + 1] - f[i]);
            Vector3 a = Slot(i, lane), b = Slot(i + 1, lane);
            at = Vector3.Lerp(a, b, k);
            way = (Vector3.Lerp(a, b, k) - Vector3.Lerp(Slot(i + n - 2, lane), Slot(i + n - 1, lane), k)).normalized; // a bit behind it: there's a wheelbase
            var s = Spots[i];
            bend = s.Bend / (1f - s.Bend * Side(lane));
        }

        /// <summary>From straights with rounded corners: where each corner is, and how round.</summary>
        static Course Corners(string model, int laps, float even, params (float X, float Z, float Round)[] at)
        {
            var parts = new List<(float, float)>();
            int n = at.Length;
            Vector2 P(int i) => new Vector2(at[(i + n) % n].X, at[(i + n) % n].Z);
            float Turn(int i) => -Vector2.SignedAngle(P(i) - P(i - 1), P(i + 1) - P(i));
            float Cut(int i) => at[(i + n) % n].Round * Mathf.Tan(Mathf.Abs(Turn(i)) * 0.5f * Mathf.Deg2Rad);
            for (int i = 1; i <= n; i++)
            {
                parts.Add(((P(i) - P(i - 1)).magnitude - Cut(i - 1) - Cut(i), 0f));
                parts.Add((at[i % n].Round * Mathf.Abs(Turn(i)) * Mathf.Deg2Rad, Turn(i)));
            }
            Vector2 way = (P(1) - P(0)).normalized;
            return new Course(model, laps, even, P(0) + way * Cut(0), Mathf.Atan2(-way.y, way.x), parts.ToArray());
        }

        static Course Eight()
        {
            // Two loops, and two straights that cross in the middle: one goes over the other.
            const float round = 0.41f, off = 0.483f;
            float a = Mathf.Asin(round / off), across = Mathf.Sqrt(off * off - round * round), loop = 180f + 2f * a * Mathf.Rad2Deg, arc = round * loop * Mathf.Deg2Rad, all = 4f * across + 2f * arc;
            return new Course("CrazyEight", 7, 1f, Vector2.zero, -a, new[] { (across, 0f), (arc, loop), (2f * across, 0f), (arc, -loop), (across, 0f) },
                (_, d) => 0.088f * (1f - Q.Ease(0.13f, 0.80f, Mathf.Min(d, all - d))));
        }

        static Course Bone()
        {
            const float round = 0.32f, off = 0.653f, q = 0.20f, h = 0.10f;
            float dx = Mathf.Sqrt((round + q) * (round + q) - (h + q) * (h + q)), x = off - dx, f = Mathf.Atan2(dx, h + q) * Mathf.Rad2Deg, small = q * f * Mathf.Deg2Rad, big = round * (180f + 2f * f) * Mathf.Deg2Rad;
            return new Course("DogBone", 6, 1.065f, new Vector2(-x, h), 0f, new[] { (2f * x, 0f), (small, -f), (big, 180f + 2f * f), (small, -f), (2f * x, 0f), (small, -f), (big, 180f + 2f * f), (small, -f) });
        }

        /// <summary>One for every set in the catalogue.</summary>
        public static readonly Course[] All =
        {
            Corners("ThunderOval", 10, 1.048f, (-0.67f, 0.31f, 0.309f), (0.67f, 0.31f, 0.309f), (0.67f, -0.31f, 0.309f), (-0.67f, -0.31f, 0.309f)),
            Eight(), Bone(),
            Corners("GrandPrix", 5, 1.0091f, (-1.02f, 0.62f, 0.28f), (-0.15f, 0.62f, 0.20f), (-0.15f, 0.12f, 0.20f), (0.30f, 0.12f, 0.20f), (0.30f, 0.62f, 0.20f), (1.02f, 0.62f, 0.30f), (1.02f, -0.62f, 0.34f), (0.35f, -0.62f, 0.24f), (0.04f, -0.22f, 0.17f), (-0.36f, -0.62f, 0.22f), (-1.02f, -0.62f, 0.30f)),
        };

        /// <summary>For Art/Den/toys.py: every step of every track as x, z, how high, and its bend.</summary>
        public static string Json()
        {
            var s = new System.Text.StringBuilder("{");
            for (int i = 0; i < All.Length; i++)
            {
                s.Append(i > 0 ? ",\n \"" : "\n \"").Append(All[i].Model).Append("\": [");
                for (int k = 0; k < All[i].Spots.Length; k++)
                {
                    var p = All[i].Spots[k];
                    s.Append(k > 0 ? "," : "");
                    s.AppendFormat(System.Globalization.CultureInfo.InvariantCulture, "[{0:0.####},{1:0.####},{2:0.####},{3:0.###}]", p.At.x, p.At.y, p.Up, p.Bend);
                }
                s.Append(']');
            }
            return s.Append("\n}\n").ToString();
        }

        /// <summary>Of a piece of furniture, or null if that's no race track.</summary>
        public static Course Of(int piece)
        {
            if (piece < 0 || piece >= Furniture.All.Length) return null;
            foreach (var c in All) if (c.Model == Furniture.All[piece].Model) return c;
            return null;
        }
    }

    /// <summary>One slot-car. It only ever goes forward: all there is to it is how hard its trigger is pulled. Too fast into a curve, and it's off.</summary>
    public struct SlotCar
    {
        const float Pull = 5.4f, Drag = 2.1f, Rub = 0.7f, Grip = 4.6f;
        /// <summary>For how long it's off the track before somebody has put it back.</summary>
        public const float Gone = 1.5f;

        /// <summary>How far it has come since the start, how fast it is, and how far its tail hangs out: at 1 it flies off.</summary>
        public float Dist, Speed, Slip;
        /// <summary>For how much longer it's off the track. 0: it's on it. And how fast it was when it left.</summary>
        public float Off, Flew;
        /// <summary>When it was through, in seconds after the start. 0: it still races.</summary>
        public float Done;

        /// <summary>The fastest that a curve can be taken for good.</summary>
        public static float Safe(float bend) => Mathf.Sqrt(Grip / Mathf.Max(Mathf.Abs(bend), 1e-3f));

        /// <summary>One frame. True if it has just flown off.</summary>
        public bool Step(Course course, int lane, float trigger, float dt)
        {
            if (Off > 0f) { Off = Mathf.Max(0f, Off - dt); return false; }
            Speed = Mathf.Max(0f, Speed + (Pull * Mathf.Clamp01(trigger) - Drag * Speed - (Speed > 0f ? Rub : 0f)) * dt);
            Dist += Speed * dt * (lane == 1 ? course.Even : 1f);
            course.Where(lane, Dist, out _, out _, out float bend);
            float over = Speed * Speed * Mathf.Abs(bend) / Grip;
            Slip = Mathf.Clamp(Slip + (over > 1f ? (over - 1f) * 9f : over - 1.6f) * dt * (over > 1f ? 1f : 2.5f), 0f, 1.01f);
            if (Slip < 1f) return false;
            Off = Gone; Flew = Speed; Speed = Slip = 0f;
            return true;
        }

        /// <summary>How hard the computer pulls: as fast as it can, and slower in time for the next curve. nerve: how close to the limit it goes, 1 being right at it.</summary>
        public float Drive(Course course, int lane, float nerve)
        {
            float most = 9f;
            for (float d = 0.02f; d < 1.1f; d += 0.04f)
            {
                course.Where(lane, Dist + d, out _, out _, out float bend);
                most = Mathf.Min(most, Safe(bend) * nerve + d * (Drag * 0.92f));
            }
            return Mathf.Clamp01((most - Speed) * 14f);
        }
    }

    /// <summary>
    /// A race on one of the sets: a countdown, so many laps, and somebody has won. The cars never touch, so online everybody works out their own, and hears
    /// about the other: whoever has the first lane says when it starts.
    /// </summary>
    public sealed class SlotRace
    {
        public const float Count = 3.2f;
        public readonly Course Course;
        public readonly SlotCar[] Cars = new SlotCar[Course.Lanes];
        /// <summary>Seconds since the start: less than 0 while it's counted down.</summary>
        public float Clock = -Count;
        /// <summary>The computer has this lane, and how well it drives.</summary>
        public readonly bool[] Bots = new bool[Course.Lanes];
        public float Skill = 0.5f;
        readonly float[] nerve = { 0.8f, 0.8f };
        readonly int[] braved = { -1, -1 };

        public SlotRace(Course course) => Course = course;

        public bool Runs => Clock >= 0f;
        public int Lap(int lane) => Mathf.Clamp((int)(Cars[lane].Dist / Course.Round(lane)), 0, Course.Laps);
        /// <summary>Who's through first, once somebody is, or -1.</summary>
        public int Winner
        {
            get
            {
                float a = Cars[0].Done, b = Cars[1].Done;
                return a <= 0f && b <= 0f ? -1 : b <= 0f || a > 0f && a <= b ? 0 : 1;
            }
        }
        /// <summary>Both are through, or whoever isn't has had time enough.</summary>
        public bool Over => Winner >= 0 && (Cars[1 - Winner].Done > 0f || Clock > Cars[Winner].Done + 6f);
        /// <summary>Who's further round.</summary>
        public int Ahead => Winner >= 0 ? Winner : Cars[0].Dist / Course.Round(0) >= Cars[1].Dist / Course.Round(1) ? 0 : 1;

        /// <summary>Back to the start, for another one.</summary>
        public void Again()
        {
            for (int i = 0; i < Cars.Length; i++) Cars[i] = default;
            Clock = -Count; braved[0] = braved[1] = -1;
        }

        public void Tick(float dt) => Clock += dt;

        /// <summary>One lane, one frame. False if it's still being counted down. flew: it has just come off.</summary>
        public void Drive(int lane, float trigger, float dt, System.Random dice, out bool flew)
        {
            flew = false;
            ref var car = ref Cars[lane];
            if (!Runs) return;
            if (Bots[lane])
            {
                // Every few curves it wants to know, and sometimes that's too much.
                int here = (int)(car.Dist / 1.3f);
                if (here != braved[lane]) { braved[lane] = here; float dare = (float)dice.NextDouble(); nerve[lane] = Mathf.Lerp(0.62f, 0.93f, Skill) + 0.07f * (float)dice.NextDouble() + (dare > 0.93f ? 0.35f : 0f); }
                trigger = car.Drive(Course, lane, nerve[lane]);
            }
            if (car.Done > 0f) trigger = 0f; // it rolls out
            flew = car.Step(Course, lane, trigger, dt);
            if (car.Done <= 0f && car.Dist >= Course.Round(lane) * Course.Laps) car.Done = Mathf.Max(Clock, 0.01f);
        }

        // ---- told to the others: a lane is this many numbers

        public const int Size = 7;
        public void Tell(int lane, List<float> to)
        {
            var c = Cars[lane];
            to.Add(Clock); to.Add(c.Dist); to.Add(c.Speed); to.Add(c.Slip); to.Add(c.Off); to.Add(c.Flew); to.Add(c.Done);
        }

        /// <summary>first: they have the first lane, so it's their clock that counts.</summary>
        public void Hear(int lane, float[] d, bool first)
        {
            if (first && Mathf.Abs(d[0] - Clock) > 0.08f) Clock = Mathf.Clamp(d[0], -Count, 9999f);
            Cars[lane] = new SlotCar
            {
                Dist = Mathf.Clamp(d[1], 0f, 9999f), Speed = Mathf.Clamp(d[2], 0f, 4f), Slip = Mathf.Clamp01(d[3]),
                Off = Mathf.Clamp(d[4], 0f, SlotCar.Gone), Flew = Mathf.Clamp(d[5], 0f, 4f), Done = Mathf.Clamp(d[6], 0f, 9999f),
            };
        }
    }
}
