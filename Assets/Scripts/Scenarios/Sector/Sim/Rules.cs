using Foresight;
using UnityEngine;

namespace Sector.Sim
{
    /// <summary>All the numbers of Double Time. Seconds, metres, and beats of the song.</summary>
    public static class Rules
    {
        public const float Dt = 1f / 120f, Seconds = 120f;
        public const int Legs = 3, Bars = 8, Beats = Bars * 4;
        /// <summary>How fast the song goes in each leg, in beats a minute, for somebody who runs at 1.</summary>
        public static readonly float[] Bpm = { 98f, 102f, 108f };

        /// <summary>How far off the beat, either way, still is perfect, good or a hit at all. Pressing within Reach of a target means that one.</summary>
        public const float Perfect = 0.045f, Good = 0.085f, Hit = 0.13f, Reach = 0.17f;

        /// <summary>Metres a second for somebody who runs at 1, and how slow and how fast they can get.</summary>
        public const float Pace = 8.4f, Slow = 0.72f, Fast = 1.26f;
        /// <summary>Speed comes in five bars. A target that got away zaps them as they run past. That costs a bar, and without any left it is a stun.</summary>
        public const int Tiers = 5;
        public const float Bar = (Fast - Slow) / Tiers;
        /// <summary>What a shot does to the speed: late or early, good, perfect. And one at nothing.</summary>
        public static readonly float[] Gain = { 0f, -0.03f, 0.006f, 0.022f };
        public const float Dry = 0.03f;
        /// <summary>How many metres ahead a target is when it has to be shot.</summary>
        public const float Range = 6.4f;
        /// <summary>And how many when one that got away zaps them: still in front of their eyes.</summary>
        public const float Arc = 2.2f;
        /// <summary>Seconds a stun takes, and how fast they are after it.</summary>
        public const float Stun = 1.1f, Again = 0.95f;

        /// <summary>The board has ten rings, each one wide. That's how far off its middle the sights begin.</summary>
        public const float Away = 8.2f;
        /// <summary>How much of a step towards the middle each kind of hit is worth, and how far a hole can still be off for a shot that wasn't perfect, or missed the beat.</summary>
        public static readonly float[] Pull = { 0f, 0.6f, 0.86f, 1f };
        public const float Off = 1.7f, Wild = 2.6f;
        /// <summary>Beats in front of the board, the one to fire on among them.</summary>
        public const float Stand = 9f, FireOn = 7f;
        public const int Shells = 6;

        /// <summary>The next leg begins this fast: more for every ring.</summary>
        public static float Start(int points) => 0.94f + points * 0.02f;

        /// <summary>Which bar of speed that is, from 0.</summary>
        public static int Tier(float speed) => Mathf.Clamp(Mathf.FloorToInt((speed - Slow) / Bar + 0.001f), 0, Tiers - 1);
        /// <summary>0 missed, 1 late or early, 2 good, 3 perfect.</summary>
        public static int Quality(float off) => off <= Perfect ? 3 : off <= Good ? 2 : off <= Hit ? 1 : 0;
    }

    /// <summary>What a player has just pressed. Nothing here is held down.</summary>
    public struct Stick
    {
        public bool Fire, Left, Right, Up, Down;
        public const long Taps = 0b11111;

        public bool Any => Fire || Left || Right || Up || Down;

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

        void All(ref Press p) { p.Do(ref Fire); p.Do(ref Left); p.Do(ref Right); p.Do(ref Up); p.Do(ref Down); }
    }
}
