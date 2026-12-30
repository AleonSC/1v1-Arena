using Foresight;
using UnityEngine;

namespace Hang.Sim
{
    /// <summary>All the numbers of Hang Time. Metres and seconds; z is up the avenue, y is up, the street is at 0.</summary>
    public static class Rules
    {
        public const float Dt = 1f / 120f, Seconds = 90f;

        // The avenue
        /// <summary>From the middle to the walls, how low somebody can hang before they've had it, and where the air gets thin.</summary>
        public const float Half = 15f, Floor = 2.2f, Ceiling = 58f;
        /// <summary>How close to a wall they get.</summary>
        public const float Wall = Half - 1.1f;

        // Flying
        public const float Gravity = 24f, Run = 25f, Steer = 34f, Dive = 20f, Fastest = 40f;
        /// <summary>Going up, letting go throws them this much further up, and more of it the lower they are.</summary>
        public const float Leap = 5.5f, LeapLow = 7.5f, LeapFrom = 44f;

        // The line
        /// <summary>How long one holds at first. It gets less, down to half, as the round goes on.</summary>
        public const float Line = 3.4f, LineTires = 160f;
        /// <summary>The shortest it is pulled in to, and how long hands are empty after letting go, or after it broke.</summary>
        public const float Shortest = 13f, Regrip = 0.18f, Snapped = 0.35f;

        /// <summary>The line they start on holds by itself for this long.</summary>
        public const float FirstFor = 1.7f;

        // Moves
        public const float KickReach = 15f, KickWait = 1.5f, KickWind = 0.13f, KickChase = 0.3f, KickFor = 0.55f, KickSpeed = 44f, KickHit = 1.75f;
        public const float YankReach = 34f, YankWait = 4f, YankFlies = 0.2f, YankFor = 0.62f;
        public const float DodgeWait = 1.25f, DodgeFor = 0.5f;
        /// <summary>A dodge that began this shortly before counts as one at the last moment.</summary>
        public const float Late = 0.3f;
        /// <summary>After a hit nothing can touch them for this long.</summary>
        public const float Safe = 1.15f;
        /// <summary>Stunned for this long, and longer with every hit they have taken so far.</summary>
        public const float KickStun = 0.3f, YankStun = 0.22f, Worse = 0.085f;
        public const int WorstAt = 14;
        /// <summary>Everything stands still for a moment when somebody is hit, and slows down when somebody dodges at the last moment.</summary>
        public const float KickStop = 0.1f, YankStop = 0.05f, SlowFor = 0.55f, Slow = 0.3f;
        /// <summary>A move that is asked for a touch too early still happens.</summary>
        public const float Early = 0.14f;

        public static float Holds(float time) => Line * Mathf.Clamp(1.12f - time / LineTires, 0.5f, 1f);
    }

    /// <summary>What a player holds down.</summary>
    public struct Stick
    {
        /// <summary>-1 to 1: left, right.</summary>
        public float Steer;
        public bool Swing, Kick, Yank, Dodge, Dive;
        public const long Taps = 0b1110;

        public long Pack()
        {
            var p = Press.Packing();
            All(ref p);
            return p.All;
        }

        public static Stick Unpack(long all)
        {
            var s = new Stick(); var p = Press.Unpacking(all);
            s.All(ref p);
            return s;
        }

        void All(ref Press p) { p.Do(ref Swing); p.Do(ref Kick); p.Do(ref Yank); p.Do(ref Dodge); p.Do(ref Dive); p.Do(ref Steer, -1f, 1f, 7); }
    }
}
