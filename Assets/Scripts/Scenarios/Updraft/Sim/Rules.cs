using UnityEngine;

namespace Fold.Sim
{
    /// <summary>The numbers to tune the game with. Metres and seconds, as they are on screen.</summary>
    public static class Rules
    {
        public const float Dt = 1f / 240f;

        /// <summary>
        /// Paper planes fly by the real sums, for a real sheet of paper (see Craft.cs). On screen everything is this many times as
        /// large, and goes this many times as fast, or it would take two minutes to come down from up here.
        /// </summary>
        public const float Big = 2.2f, Pace = 1.5f;
        public const float Gravity = 9.81f, AirWeight = 1.2f;

        // The game's clock.
        public const float FoldSeconds = 60f, FoldPause = 0.8f, ThrowSeconds = 15f, ThrowDeaf = 0.6f, FlySeconds = 75f, RestSeconds = 1.6f;
        /// <summary>The scores are read out line by line, then the winner.</summary>
        public const float CountFrom = 0.8f, CountEach = 1.05f, TallySeconds = 7.2f;

        // Throwing. Hold to wind up, let go to throw. Holding on for too long makes the hand shake.
        public const float WindUp = 1.15f, Steady = 1.6f, Shaky = 7f;
        /// <summary>How fast a plane leaves the hand, in metres a second on a real balcony, at no and at full power.</summary>
        public const float Softest = 2.2f, Hardest = 9.5f;
        public const float AimWide = 48f, AimUp = 34f, AimDown = 26f, AimTurn = 42f, AimTilt = 34f;
        /// <summary>What someone throws who can't make up their mind.</summary>
        public const float LatePower = 0.35f;
        /// <summary>How long an online joiner's throw may take to get here.</summary>
        public const float Patience = 0.4f;

        // Gusts: once a plane is on its way, its player can only blow at it. How many there are at once, the seconds until there is
        // one more, how long each blows, how soon the next can follow, and for how long none can after the throw.
        public const int Gusts = 3;
        public const float GustRefill = 3f, GustSeconds = 0.8f, GustGap = 0.45f, GustDeaf = 0.35f;
        /// <summary>How hard they blow to the side, up and down, on screen; and how far one from the side tips the plane over, in radians a second.</summary>
        public const float GustSide = 5f, GustLift = 2.5f, GustSink = 10f, GustLean = 0.4f;

        // The balcony, on top of the tower. Player 1 stands on the left.
        public const float Floor = 100f, Stand = 1.7f, StandOut = 3.7f, Rail = 5f, RailHigh = 1f, Hand = 1.55f, BalconyHalf = 8f;
        /// <summary>How far below the streets the water of the harbour is, and how high the edge around a roof.</summary>
        public const float Water = 1.6f, Edge = 0.7f;

        // The score.
        public const float PerMetre = 1f, PerSecond = 5f;
        public const int RoofPoints = 25, Bullseye = 2;
        /// <summary>What the three marked roofs are worth, from the nearest to the farthest, and how big the ring in the middle is.</summary>
        public static readonly int[] Marked = { 150, 200, 250 };
        public const float Ring = 5.5f;
        public const int Loop = 40, Roll = 25, Shave = 20, MostLoops = 3, MostTricks = 200;
        /// <summary>Points for every metre a plane climbs on rising air, and how near a wall is a close shave.</summary>
        public const float PerClimb = 2f, ShaveNear = 3.2f;

        // The wind, at the height of the balcony, on a real one: from a breath to a breeze.
        public const float Calm = 0.35f, Breeze = 2.3f;
        /// <summary>How rough the air is behind buildings, next to how hard it blows, and out in the open.</summary>
        public const float RoughLee = 0.55f, RoughOpen = 0.10f;
        /// <summary>Warm air over the hottest roofs: how fast it goes up (on screen), and how wide it is.</summary>
        public const float WarmRise = 6.5f, WarmWide = 19f;
    }
}
