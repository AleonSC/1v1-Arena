using UnityEngine;

namespace Strip.Sim
{
    /// <summary>Everything there is to tune about a run down the strip. Metres, seconds, and revs per minute.</summary>
    public static class Rules
    {
        public const float Dt = 1f / 120f;

        // ---- The match: first to two runs.
        public const int ToWin = 2;
        /// <summary>A dead heat, or nobody finishing, counts for nobody. That can't go on forever.</summary>
        public const int MostRuns = 5;
        /// <summary>A quarter of a mile, and the first stretch the time slip mentions.</summary>
        public const float Length = 402.3f, Sixty = 18.3f;
        /// <summary>The cars roll up to the line by themselves.</summary>
        public const float RollFrom = -7f, RollTime = 1.7f;
        /// <summary>Between the first amber and green, one light after the other. Before that nobody knows how long it takes.</summary>
        public const float AmberGap = 0.5f;
        public const int Ambers = 3;
        public const float HoldMin = 2.6f, HoldMax = 4.6f;
        /// <summary>Whoever hasn't finished by then won't.</summary>
        public const float LongestRun = 26f;
        /// <summary>After a finish: how long the other one gets to roll over the line, how long the slip shows, and how long to wait for word from a joiner who went quiet.</summary>
        public const float Coast = 3.5f, SlipTime = 4.6f, Patience = 4f;

        // ---- The engine.
        public const float Idle = 1300f, Limit = 8600f;
        /// <summary>Metres per second at the limiter, in first to sixth.</summary>
        public static readonly float[] Top = { 19f, 30f, 41.5f, 53.5f, 65.5f, 82f };
        /// <summary>The green on the rev counter: change up from here on. It is wider in the low gears, which fly by.</summary>
        public static readonly float[] Green = { 7250f, 7450f, 7650f, 7750f, 7850f, 9999f };
        /// <summary>And this is still all right.</summary>
        public const float Nearly = 700f;
        /// <summary>Pull times speed: divided by a gear's top speed it is that gear's acceleration.</summary>
        public const float Pull = 365f;
        public const float Drag = 0.00031f, Roll = 0.25f, Braking = 1.6f, Chute = 13.5f;
        /// <summary>What the tyres can take.</summary>
        public const float Grip = 13.4f;
        /// <summary>How long the limiter cuts the engine each time, and how fast the revs climb and drop out of gear.</summary>
        public const float Cut = 0.055f, Climb = 7000f, Fall = 4800f, ShiftFall = 9000f;

        // ---- Leaving the line.
        /// <summary>Drop into first between these. Lower and it bogs down, higher and the tyres go up in smoke.</summary>
        public const float LaunchLow = 5000f, LaunchHigh = 6500f, BestLow = 5400f, BestHigh = 6100f;
        /// <summary>Slipping clutch: the revs it holds until the wheels have caught up.</summary>
        public const float Clutch = 4600f;
        /// <summary>How fast a bogged engine recovers, and spinning tyres: on the gas and off it.</summary>
        public const float BogEnds = 0.62f, SpinEnds = 0.22f, SpinStops = 4.5f;
        /// <summary>Setting off before green: the engine dies, and starts again this long after green.</summary>
        public const float Penalty = 1.2f;

        // ---- The lever.
        /// <summary>Until the lever goes through the gate, which is when the lane counts, and until it is in gear. Every lane it has to cross takes a bit more.</summary>
        public const float Gate = 0.075f, Throw = 0.15f, Across = 0.045f, Quick = 0.035f;
        /// <summary>A shift in the green: a bit more pull for a moment.</summary>
        public const float Boost = 0.22f, BoostTime = 0.55f;
        /// <summary>Revs a gear can be forced to before it bites back. What that costs: speed, time without power, and some of the engine for the rest of the run.</summary>
        public const float TooFast = 1.08f, Bite = 0.90f, Dead = 0.95f, Hurt = 0.12f;

        /// <summary>What a gear is called at a lane (-1 left, 1 right) and a row (1 up, -1 down) of the gate.</summary>
        public static int GearAt(int lane, int row) => (lane + 1) * 2 + (row > 0 ? 1 : 2);
        public static int Lane(int gear) => gear < 1 ? 0 : (gear - 1) / 2 - 1;
        public static int Row(int gear) => gear < 1 ? 0 : gear % 2 == 1 ? 1 : -1;

        /// <summary>How hard the engine pulls at these revs, next to its best.</summary>
        public static float Torque(float revs)
        {
            float r = revs / Limit;
            return r < 0.25f ? 0.30f + r * 0.6f : r < 0.80f ? Mathf.Lerp(0.45f, 1f, Mathf.Sin((r - 0.25f) / 0.55f * Mathf.PI * 0.5f)) : Mathf.Lerp(1f, 0.88f, (r - 0.80f) / 0.20f);
        }

        /// <summary>When a run turns green, from its start. The three ambers come before it, half a second apart.</summary>
        public static float GreenAt(int seed, int run) => Mathf.Lerp(HoldMin, HoldMax, new Dice(seed * 31 + run * 7 + 5).Next()) + Ambers * AmberGap;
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
