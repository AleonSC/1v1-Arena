using Foresight;
using UnityEngine;

namespace Wheels.Sim
{
    /// <summary>Everything about Small Wheels that is a matter of taste. Metres (a board is two long), seconds, degrees.</summary>
    public static class Rules
    {
        public const float Dt = 1f / 60f;

        /// <summary>The most a run may take, and how long the second one gets once the first is home.</summary>
        public const float Seconds = 120f, After = 30f;
        /// <summary>Points for every second of the full time not needed; so many jumps off the same thing pay.</summary>
        public const int SecondLeft = 250, Uses = 2;
        /// <summary>Off the course: how long until the checkpoint; how high a step a wheel climbs, and a jump that's just short.</summary>
        public const float Lost = 0.6f, Step = 0.45f, Ledge = 1.1f;

        // Rolling. It rolls on what the pushes give it: a stroke takes so long, and drives for the first part of it.
        public const float Sprint = 13f, Push = 24f, Stroke = 0.5f, Kicking = 0.3f, Coast = 0.05f, Brake = 20f, Drag = 0.5f, Turn = 190f, FastTurn = 125f;
        /// <summary>How long the wheels take to come round.</summary>
        public const float Steer = 0.13f;
        public const float Gravity = 11f, Climb = 0.55f;

        // Jumps. An ollie asked for PopLasts before it can be done, or Late after the edge, still counts.
        public const float Hop = 5.5f, Pop = 1.7f, PopLasts = 0.18f, Late = 0.13f, Glued = 0.3f;
        /// <summary>Steering in the air: sideways, and on or back.</summary>
        public const float Drift = 3.6f, DriftPush = 16f, Reaching = 7f;

        // A half turn has weight: how long the first takes, and another; no more than a full one a jump.
        public const float Spin = 430f, SpinPush = 2400f, First = 0.6f, Next = 0.42f, SpinSlack = 70f, Sloppy = 35f;
        public const int MostHalves = 2;

        // Tricks: how long the board goes round for, how much of that will do, and how far into one the other still joins it.
        public const float Kick = 0.42f, Shove = 0.5f, Slack = 0.84f, Reach = 0.2f, Waits = 0.3f, Mix = 0.75f;

        // Rails: how near they are caught, sideways, below and above.
        public const float Near = 0.8f, Below = 0.45f, Above = 0.55f, GrindSpeed = 7.5f, OffRail = 2.6f, OffHop = 5.4f;
        /// <summary>How long two wheels last, and how long the combo stays open after it.</summary>
        public const float Manual = 1.8f, ManualLink = 1f;

        // Points
        public const float HalfPays = 150f, KickPays = 200f, ShovePays = 180f, TrePays = 600f, GrabPays = 100f, GrabSecond = 350f, GrindPays = 100f, GrindSecond = 260f, AirSecond = 150f, ManualPays = 80f, ManualSecond = 200f;
        /// <summary>From how long a jump on the air itself pays, how long a combo stays open, and what a trick loses every time it's done again.</summary>
        public const float AirFrom = 1.1f, Link = 1.5f, Stale = 0.4f, Stalest = 0.3f;
        /// <summary>Tricks off a spot in the rival's colour: times this.</summary>
        public const float Steal = 2f;
        public const int MostTimes = 8;

        // Falls, and each other
        public const float Down = 1f, Safe = 3f, Touch = 1.1f, TouchHigh = 1.6f, Faster = 1.2f, Taken = 0.5f;
    }

    /// <summary>What a hand does in a step.</summary>
    public struct Stick
    {
        /// <summary>Steer, and push (up) or brake; in the air lean.</summary>
        public Vector2 Move;
        /// <summary>Set for a jump, and on two wheels.</summary>
        public bool Crouch, Jump, Grab, Manual, Reset;
        /// <summary>1 a kickflip, -1 a heelflip; which way round the board, and the hand, is to go.</summary>
        public int Kick, Shove, Turn;
        /// <summary>How hard it was flicked: 1 for a key.</summary>
        public float Pop;
        /// <summary>Those that count even if they came and went between two steps.</summary>
        public const long Taps = 0b101_1111_1100;

        public long Pack() { var p = Press.Packing(); All(ref p); return p.All; }

        public static Stick Unpack(long all)
        {
            var s = new Stick(); var p = Press.Unpacking(all);
            s.All(ref p);
            return s;
        }

        void All(ref Press p)
        {
            p.Do(ref Crouch); p.Do(ref Manual);
            p.Do(ref Jump); Way(ref p, ref Kick); Way(ref p, ref Shove); Way(ref p, ref Turn);
            p.Do(ref Grab); p.Do(ref Reset);
            float pop = Pop <= 0f ? 0f : (Pop - 1f) / 0.15f;
            Axis(ref p, ref pop, 3); Axis(ref p, ref Move.x, 6); Axis(ref p, ref Move.y, 4);
            Pop = 1f + pop * 0.15f;
        }

        /// <summary>From -1 to 1. The middle is 0, so that an empty hand is an empty number.</summary>
        static void Axis(ref Press p, ref float v, int bits)
        {
            int most = (1 << bits - 1) - 1, n = float.IsNaN(v) ? 0 : Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * most), all = n < 0 ? -n * 2 - 1 : n * 2;
            p.Do(ref all, bits);
            n = Mathf.Min(most, all + 1 >> 1);
            v = ((all & 1) != 0 ? -n : n) / (float)most;
        }

        /// <summary>-1, 0 or 1, in two bits.</summary>
        static void Way(ref Press p, ref int v)
        {
            bool any = v != 0, back = v < 0;
            p.Do(ref any); p.Do(ref back);
            v = !any ? 0 : back ? -1 : 1;
        }
    }
}
