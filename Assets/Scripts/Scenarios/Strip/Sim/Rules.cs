using UnityEngine;

namespace Strip.Sim
{
    /// <summary>Everything there is to tune about a run down the strip. Metres, seconds, and revs per minute. What there is to play is in Chart.cs.</summary>
    public static class Rules
    {
        public const float Dt = 1f / 120f;

        // ---- The match: first to two runs.
        public const int ToWin = 2;
        /// <summary>A dead heat, or nobody finishing, counts for nobody. That can't go on forever.</summary>
        public const int MostRuns = 5;
        /// <summary>From the line to the finish. The scenery goes by this too: see StripLook.</summary>
        public const float Length = 642.3f;
        /// <summary>The cars roll up to the line by themselves.</summary>
        public const float RollFrom = -7f, RollTime = 1.5f;
        /// <summary>The start lights: one amber on each of the last beats before green.</summary>
        public const int Ambers = 3;
        /// <summary>After a finish: how long the other one gets to roll over the line, how long the slip shows, and how long to wait for word from a joiner who went quiet.</summary>
        public const float Coast = 3.5f, SlipTime = 5.2f, Patience = 4f;

        // ---- On the beat: how far off a press may be, either way.
        public const float Perfect = 0.050f, Good = 0.095f;
        /// <summary>The same for the lever, which is further away.</summary>
        public const float ShiftPerfect = 0.060f, ShiftGood = 0.130f;

        // ---- Groove, 0 to 1: how well the engine is fed. It is what makes one car faster than the other.
        public const float GrooveAtStart = 0.40f;
        /// <summary>What a tap on the gas adds, and what a missed one and one that belongs nowhere cost.</summary>
        public const float TapPerfect = 0.08f, TapGood = 0.035f, TapMissed = 0.16f, TapStray = 0.13f;
        /// <summary>And a shift: on the beat, near it, long after it, and long before.</summary>
        public const float GearPerfect = 0.16f, GearGood = 0.07f, GearLate = 0.16f, GearEarly = 0.16f;
        /// <summary>How hard the engine pulls without any groove, next to all of it.</summary>
        public const float Flat = 0.52f;

        // ---- The engine.
        public const int Gears = 6;
        /// <summary>Metres per second per second at full groove, in first to sixth.</summary>
        public static readonly float[] Pull = { 5.0f, 4.3f, 3.7f, 3.2f, 2.9f, 2.7f };
        public const float Drag = 0.00028f, Roll = 0.20f, Braking = 3.4f, Chute = 13.5f;
        /// <summary>A perfect shift: that much more pull, for that long.</summary>
        public const float Boost = 0.35f, BoostTime = 0.7f;
        /// <summary>Changing gear takes the power off for a moment. A perfect shift doesn't.</summary>
        public const float Throw = 0.12f;
        /// <summary>Leaving before green: the engine dies, and starts again this many beats after green.</summary>
        public const float Penalty = 2f;

        // ---- The rev counter. It climbs so that it is at Change when the beat to shift on comes, whichever gear it is.
        public const float Idle = 1300f, Limit = 8600f, Change = 8000f, Low = 4700f, First = 3000f;
        /// <summary>Seconds: how late in a gear most of the climbing is done.</summary>
        public const float Climb = 0.9f;
        /// <summary>The green on the dial: the revs while a shift counts as good, and as perfect.</summary>
        public const float GreenLow = Change - (Change - Low) / Climb * ShiftGood, GreenHigh = Change + (Change - Low) / Climb * ShiftGood;
        /// <summary>How long the limiter cuts the engine each time.</summary>
        public const float Cut = 0.055f;

        /// <summary>The way the lever goes into a gear: 1, 3 and 5 are up (1), 2, 4 and 6 down (-1).</summary>
        public static int Row(int gear) => gear < 1 ? 0 : gear % 2 == 1 ? 1 : -1;
        /// <summary>Which lane of the gate a gear is in, from left (-1) to right (1). The lever finds that by itself.</summary>
        public static int Lane(int gear) => gear < 1 ? 0 : (gear - 1) / 2 - 1;
    }

    /// <summary>The same numbers from the same seed on every machine.</summary>
    public sealed class Dice
    {
        uint now;
        public Dice(int seed) { now = (uint)seed * 2654435761u + 1u; if (now == 0) now = 1; for (int i = 0; i < 4; i++) Next(); }
        public float Next() { now ^= now << 13; now ^= now >> 17; now ^= now << 5; return (now & 0xffffff) / 16777216f; }
        public float Range(float a, float b) => a + (b - a) * Next();
        /// <summary>Mostly near 0, seldom past 2.</summary>
        public float Bell() => (Next() + Next() + Next() + Next() + Next() + Next() - 3f) * 1.41f;
    }
}
