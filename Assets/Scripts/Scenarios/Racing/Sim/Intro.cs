using System.Collections.Generic;
using UnityEngine;

namespace Racing.Sim
{
    /// <summary>
    /// What happens before the countdown, and when: the road is laid along its length from one place and the world follows from
    /// there. A quiet look down the road, until the music slams in and a car flies over. Then quick cuts from one of the traffic to
    /// the next, slow ones for the two players, and everyone stops exactly where the race starts them.
    ///
    /// The race itself knows nothing of it, and each machine plays its own. IntroView is what it looks like, RaceAudio how it sounds.
    /// </summary>
    public sealed class Intro
    {
        // In seconds. The music has 150 beats a minute, and every cut from there on is on a beat.
        public const float Beat = 0.4f;
        public const float LayFrom = 0.4f, LayTo = 7.0f;     // the road, slab after slab, once round and back to where it began
        public const float GrowFrom = 2.5f, GrowTo = 7.9f;   // everything else, along the road and outwards from it
        public const float Low = 8.8f;                // down by the road, and quiet
        public const float Music = 12.0f;
        public const float Cuts = Music + 4 * Beat, Each = 2 * Beat, Grid = Cuts + 5 * Each;
        public const float Red = Grid + 4 * Beat, Blue = Red + 8 * Beat, Both = Blue + 8 * Beat, Behind = Both + 1.6f;
        /// <summary>All of it: the countdown comes next.</summary>
        public const float Whole = Both + 5 * Beat;
        /// <summary>Cuts to more of the road each time. Nothing moves in these but what is being built.</summary>
        public static readonly float[] Wider = { 2.0f, 3.6f, 5.2f };
        /// <summary>The intro is over, or there is none.</summary>
        public const float Over = 1e9f;

        /// <summary>Where on the main road it all begins: just behind where the quiet look down the road is from.</summary>
        public const float Origin = -176f;
        /// <summary>How long a portal takes to open.</summary>
        public const float GateOpens = 0.38f;
        /// <summary>Half the width of an open portal.</summary>
        public const float GateSize = 3.15f;

        const float Gravity = 27f; // the same as in Car.cs
        const float Fast = 58f, Brake = 33f, Substep = 1f / 120f;

        public enum Cue { Gate, Burst, Land, Skid, Cut, Wider, Music }

        /// <summary>Something that has just happened. Cut: the picture leaves some of a car's way out, so it is somewhere else at once.</summary>
        public struct Event
        {
            public Cue what;
            public int car;
            public float loud, pan;
        }

        /// <summary>One car on its way from a portal to its place.</summary>
        public sealed class Arrival
        {
            public int car;
            /// <summary>When its portal opens, and when it comes out.</summary>
            public float opens, leaves;
            /// <summary>Out of where, and to where: metres along, to the right of and above the road.</summary>
            public float fromS, fromX, fromY, toS, toX;
            /// <summary>Since it came out, by the clock that slow motion slows down.</summary>
            public float age;
            public float s, x, y, speed, lift, yaw, pitch;
            /// <summary>How far each end of it has let go of the road.</summary>
            public float rear, front;
            public bool there, landed, stopped;
            public float landedAt = -1, stoppedAt = -1;
            internal float pitchRate;
        }

        public readonly Track Track;
        /// <summary>Whose race this is on this machine: 0 or 1.</summary>
        public readonly int Me;
        /// <summary>By the number of the car.</summary>
        public readonly Arrival[] Cars = new Arrival[Race.CarCount];
        /// <summary>What has happened in the latest step.</summary>
        public readonly List<Event> Heard = new List<Event>();
        public float Time { get; private set; }

        /// <param name="grid">Where the race starts them.</param>
        public Intro(Track track, CarPose[] grid, int me)
        {
            Track = track;
            Me = me;
            // One of the traffic over the camera, five in quick cuts, the two players last.
            Send(grid, 2, Across(Music + 0.35f) + 1.3f, 6.2f, -182, Music - 0.55f, Music - 0.22f);
            Send(grid, 3, 3.5f, 8.5f, -150, Cuts - 0.4f, Cuts + 0.12f);
            Send(grid, 4, -5.5f, 7f, -150, Cuts + Each - 0.6f, Cuts + Each - 0.12f);
            Send(grid, 5, 5f, 7.5f, -150, Cuts + 2 * Each - 0.5f, Cuts + 2 * Each - 0.02f);
            Send(grid, 6, -3.5f, 8f, -150, Cuts + 3 * Each - 0.5f, Cuts + 3 * Each);
            Send(grid, 7, 1.5f, 7f, -150, Cuts + 4 * Each - 0.7f, Cuts + 4 * Each - 0.30f);
            Send(grid, 0, -3.4f, 12f, -150, Red + 0.08f, Red + 0.55f);
            Send(grid, 1, 3.4f, 12f, -150, Blue + 0.08f, Blue + 0.55f);
        }

        void Send(CarPose[] grid, int car, float x, float y, float s, float opens, float leaves) =>
            Cars[car] = new Arrival { car = car, fromX = x, fromY = y, fromS = s, opens = opens, leaves = leaves, toS = grid[car].progress, toX = grid[car].x };

        // ---------------------------------------------------------------- how far along things are

        public static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        public static float Part(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));

        /// <summary>How many metres of the road are laid. Once it has come round to where it began, all of it lights up and settles.</summary>
        public static float Laid(float t, float length)
        {
            if (t < LayFrom) return -60;
            float k = Part(t, LayFrom, LayTo);
            return t < LayTo ? (0.05f * k + 0.95f * Mathf.Pow(k, 2.3f)) * length : 1e6f * Lit(t);
        }
        /// <summary>The same a moment ago: what is newer than that is still hot.</summary>
        public static float LaidBefore(float t, float length) => t < LayTo ? Laid(t - 0.30f, length) : 1e6f * (Lit(t) - 1);
        static float Lit(float t) => 1 + 2f * Part(t, LayTo, LayTo + 0.6f);

        /// <summary>How far the world has followed, in the same metres. Off the road it takes longer: see IntroMap.</summary>
        public static float Grown(float t, float length) => t < GrowFrom ? -60 : t >= GrowTo + 0.5f ? 1e7f : (length + 2600f) * Mathf.Pow(Part(t, GrowFrom, GrowTo + 0.5f), 2f);
        public static float GrownBefore(float t, float length) => Grown(t, length) > 1e6f ? 0.9e7f : Grown(t - 0.42f, length);

        /// <summary>How much of the sky is there, and of the haze.</summary>
        public static float Sky(float t) => Part(t, GrowFrom + 2.8f, GrowTo + 0.1f);
        public static float Air(float t) => t < Low ? 0.10f * Ease(Part(t, GrowFrom + 2.4f, GrowTo)) : 1;
        /// <summary>The light where the road begins, and the ring that runs out from there, and again when the road closes.</summary>
        public static float Spark(float t) => Ease(Part(t, 0.1f, 0.4f)) * (1 - 0.7f * Part(t, 1.5f, 3f));
        public static float Ring(float t) => Mathf.Exp(-t * 0.9f) + Mathf.Exp(-Mathf.Abs(t - LayTo) * 9f);

        /// <summary>The quiet look down the road goes from its left side to its right, very slowly.</summary>
        public float Across(float t) => Mathf.Lerp(-0.5f, 0.5f, Part(t, Low, Cuts)) * Track.HalfWidthOf(0);

        /// <summary>How wide open a car's portal is, 0 to 1, and how hard something is coming through it.</summary>
        public static float Open(Arrival a, float t)
        {
            float shut = a.leaves + (a.car < Race.Players ? 1.05f : 0.75f);
            return Mathf.Min(Part(t, a.opens, a.opens + GateOpens), 1 - Part(t, shut, shut + 0.22f));
        }
        public static float Bursting(Arrival a, float t) => t < a.leaves - 0.12f ? 0 : t < a.leaves ? (t - a.leaves + 0.12f) / 0.12f : Mathf.Exp(-a.age * 5f);

        /// <summary>How fast time goes: slowly while a player comes out and comes down, and for a moment as the first one comes over.</summary>
        public static float Pace(float t)
        {
            float k = t < Blue ? t - Red : t - Blue;
            if (k >= 0 && k < 8 * Beat)
            {
                if (k < 0.5f) return 1;
                if (k < 4 * Beat) return Mathf.Lerp(1, 0.20f, Ease((k - 0.5f) / 0.12f));
                if (k < 6 * Beat) return 0.42f;
                return Mathf.Lerp(0.42f, 1, Ease((k - 6 * Beat) / 0.25f));
            }
            k = t - Music;
            if (k <= 0.16f || k >= 1.2f) return 1;
            return k < 0.9f ? Mathf.Lerp(1, 0.5f, Ease((k - 0.16f) / 0.1f)) : Mathf.Lerp(0.5f, 1, Ease((k - 0.9f) / 0.3f));
        }

        // ---------------------------------------------------------------- step by step

        /// <summary>Plays on until then. Returns how much time that is for whatever slow motion slows down.</summary>
        public float Step(float to)
        {
            Heard.Clear();
            float all = 0;
            for (int n = Mathf.CeilToInt((Mathf.Min(to, Whole) - Time) / Substep - 0.001f); n > 0; n--)
            {
                float dt = (Mathf.Min(to, Whole) - Time) / n, was = Time, pace = Pace(Time += dt);
                all += dt * pace;
                bool Now(float when) => was < when && Time >= when;
                foreach (float at in Wider) if (Now(at)) Say(Cue.Wider, -1);
                if (Now(Music)) { Say(Cue.Music, -1); Say(Cue.Burst, 2, 0.7f, Cars[2].fromX); }
                if (Now(Grid)) for (int i = 3; i < Race.CarCount; i++) Skip(Cars[i], 15f + (i - 3) * 9.5f);
                if (Now(Both)) for (int i = 0; i < Race.Players; i++) Skip(Cars[i], i == Me ? 22 : 32);
                // Nor is all of a player's fall to be seen.
                for (int i = 0; i < Race.Players; i++) if (Now((i == 0 ? Red : Blue) + 4 * Beat)) for (int k = 0; k < 48; k++) Drive(Cars[i], Substep);
                foreach (var a in Cars)
                {
                    if (a.car != 2 && Now(a.opens)) Say(Cue.Gate, a.car, a.car < Race.Players ? 1f : 0.5f, a.fromX);
                    Drive(a, dt * pace);
                }
            }
            return all;
        }

        void Say(Cue what, int car, float loud = 1, float x = 0) => Heard.Add(new Event { what = what, car = car, loud = loud, pan = x / 14f });

        /// <summary>What a cut leaves out: it is on the road by now, with this many metres to go.</summary>
        void Skip(Arrival a, float left)
        {
            a.there = a.landed = true;
            a.stopped = false;
            a.landedAt = a.opens = a.leaves = -9;
            a.age = 9;
            a.y = a.lift = a.pitch = a.pitchRate = a.rear = a.front = 0;
            a.s = a.toS - left;
            a.fromS = a.s - 16;
            a.fromX = a.x = a.toX + (a.car % 2 == 0 ? 1.4f : -1.4f);
            a.speed = Fast;
            Say(Cue.Cut, a.car);
        }

        /// <summary>Out of the portal, through the air, onto its wheels, to its place, and stop there exactly.</summary>
        void Drive(Arrival a, float dt)
        {
            if (Time < a.leaves || a.stopped && a.stoppedAt < Time - 1.5f) return;
            if (!a.there)
            {
                a.there = true;
                a.s = a.fromS - 2.3f; a.x = a.fromX; a.y = a.fromY;
                a.speed = Fast;
                a.lift = 1.5f;
                Say(Cue.Cut, a.car);
                if (a.car != 2) Say(Cue.Burst, a.car, a.car < Race.Players ? 1f : 0.7f, a.fromX);
            }
            else a.age += dt;
            float left = a.toS - a.s, most = Mathf.Sqrt(Mathf.Max(0, left > 1f ? 2 * Brake * (left - 1f) + 16f : 16f * left));
            bool braking = most < a.speed;
            if (a.landed) a.speed = Mathf.Min(a.speed, most);
            a.s = Mathf.Min(a.s + a.speed * dt, a.toS);
            // From where it came out to its own side of the grid.
            float x = Mathf.Lerp(a.fromX, a.toX, Ease((a.s - a.fromS) / (a.toS - 16f - a.fromS))), across = (x - a.x) / Mathf.Max(a.speed * dt, 0.001f);
            a.x = x;
            // The two players throw the tail out a little as they pull up.
            float thrown = a.car < Race.Players && a.landed ? Mathf.Sin(Mathf.Clamp01((26f - left) / 26f) * Mathf.PI) * 0.30f * (a.car == 0 ? -1 : 1) * Mathf.Clamp01(left * 0.4f) : 0;
            a.yaw = Mathf.Lerp(a.yaw, Mathf.Atan(across) + thrown, 1 - Mathf.Exp(-14f * dt));
            float want = 0;
            if (a.y > 0 || !a.landed)
            {
                a.lift -= Gravity * dt;
                a.y += a.lift * dt;
                want = Mathf.Clamp(-a.lift * 0.011f, -0.05f, 0.16f);
                if (a.y <= 0)
                {
                    a.y = 0;
                    if (a.landed) a.lift = 0;
                    else
                    {
                        // Once more off the ground, only just.
                        Say(Cue.Land, a.car, Mathf.Clamp01(-a.lift / 26f), a.x);
                        a.landed = true;
                        a.landedAt = Time;
                        a.lift = 2.4f;
                        a.y = 0.001f;
                        a.pitchRate += 1.6f;
                    }
                }
            }
            bool down = a.landed && a.y <= 0;
            if (down && braking && a.speed > 4f)
            {
                want = 0.05f;
                if (a.rear == 0) Say(Cue.Skid, a.car, 0.6f, a.x);
                a.rear = Mathf.Min(0.75f, a.rear + dt * 6f);
                a.front = a.rear * 0.7f;
            }
            else a.rear = a.front = down && a.age < 1.5f ? 0.5f : 0;
            a.pitchRate += ((want - a.pitch) * 190f - a.pitchRate * 13f) * dt;
            a.pitch += a.pitchRate * dt;
            if (!a.stopped && left < 0.03f)
            {
                a.stopped = true;
                a.stoppedAt = Time;
                a.pitchRate -= 0.35f;
            }
            if (!a.stopped) return;
            a.speed = 0;
            a.s = Mathf.Lerp(a.s, a.toS, 0.2f);
            a.x = a.toX;
        }
    }
}
