using UnityEngine;

namespace Tiny.Sim
{
    /// <summary>What a player is pressing. The same buttons as Controls.Fps.</summary>
    public struct Pad
    {
        public Vector2 Move, Look;
        public bool Fire, Jump, Aim, Crouch;
    }

    public enum Happening : byte
    {
        None,
        // The tiny one.
        Step, Drop, Climb, Dive, Dig, Gem, Spotted, Lost, Knocked, Bumped, Aboard, Off, Windup, Rattle,
        // The giant.
        Raise, Slap, Poke, Thump, Knock, Ow, Broke, RoofUp, RoofDown, Walked,
        // The train.
        Whistle, Derailed, Rerailed,
        // The end.
        Squashed, Enough, TimeUp,
    }

    /// <summary>Something that happened, for the picture and the sound to react to. What: the number of the thing, house or gem, or how strong.</summary>
    public struct Moment { public Happening Kind; public Vector2 At; public float What; }

    /// <summary>
    /// The numbers to tune the game with. The town is measured in its own metres: a door is 3 high, a car 6 long, and the tiny
    /// one, not much taller than a kerb of the real thing, 0.9.
    /// </summary>
    public static class Rules
    {
        public const float Seconds = 180f;
        public const int Gems = 15, Needed = 10, Indoors = 7;

        // ---- The tiny one.
        public const float Radius = 0.26f, Tall = 0.9f, Eye = 0.78f;
        public const float RunSpeed = 4.5f, SneakSpeed = 2.1f, CrackSpeed = 3.3f, Push = 38f;
        public const float DiveSpeed = 11f, DiveTime = 0.3f, DiveLie = 0.16f, DiveWait = 1.5f;
        /// <summary>Half as wide as a crack is, how deep, and how long it takes to fall in and to climb out.</summary>
        public const float CrackHalf = 0.5f, CrackDeep = 1.15f, DropTime = 0.16f, ClimbTime = 0.24f;
        /// <summary>A gem is as big as their head: it takes a moment to work one loose.</summary>
        public const float GemReach = 1f, GemTime = 1f;
        /// <summary>A gem that's gone tells the giant roughly where: somewhere in a ring this wide, from its middle to its edge, for so many seconds.</summary>
        public const float HintWide = 7.5f, HintTime = 5f;
        public const int Decoys = 2;
        public const float DecoySpeed = 4.6f, DecoyTime = 7f;

        // ---- Being noticed: from nothing to spotted, in the open and in the giant's view.
        public const float NoticeRun = 2f, NoticeSneak = 5.5f, NoticeStill = 9.5f, ForgetTime = 2.4f, SpottedHold = 1.8f;
        /// <summary>Standing still this near a figure, the tiny one passes for one.</summary>
        public const float CrowdReach = 2.1f;
        /// <summary>How far from the middle of their view the giant still notices things, in degrees.</summary>
        public const float ViewSharp = 30f, ViewWide = 46f;

        // ---- The giant, who stands beside the table. Low: how high their eyes are, leaning in.
        public const float StandOff = 11f, EyeHigh = 43f, EyeLow = 25f, LeanIn = 17f, LeanTime = 0.7f;
        /// <summary>Degrees a second round the table, and how far from where they stand the hands get.</summary>
        public const float WalkSpeed = 40f, Reach = 53f;
        public const float LookWide = 78f, LookLow = 14f, LookSteep = 86f, HandSpeed = 78f;
        /// <summary>The flat of the hand: half as wide and half as long.</summary>
        public const float PalmWide = 2.6f, PalmLong = 3.9f, FingerWide = 0.9f, FistWide = 2f;
        public const float PalmTime = 0.62f, FingerTime = 0.42f, FistTime = 0.75f, PalmRest = 0.8f, FingerRest = 0.55f, FistRest = 0.9f;
        /// <summary>A slap this near throws the tiny one off their feet, for so long.</summary>
        public const float NearMiss = 2.1f, KnockTime = 0.5f, ShieldTime = 0.7f;
        public const float FistWait = 13f, FistShows = 2.2f, RattleTime = 0.45f, HurtTime = 1.9f;
        /// <summary>How long it takes to lift a roof and to put it back, and from how far up one can see in.</summary>
        public const float LiftTime = 0.85f, LowerTime = 0.45f, OpenAt = 0.55f;

        // ---- The train.
        public const float TrainSpeed = 6.5f, StationWait = 4f, DerailTime = 6f, WagonLong = 2.35f, WagonWide = 1.15f, WagonGap = 5.1f, BoardReach = 1.7f;
        public const int Wagons = 4; // the engine and three behind it
        /// <summary>How fast someone in a wagon is noticed, compared with out in the open.</summary>
        public const float WagonHides = 0.3f;

        public static float Windup(Strike s) => s == Strike.Palm ? PalmTime : s == Strike.Finger ? FingerTime : FistTime;
        public static float Rest(Strike s) => s == Strike.Palm ? PalmRest : s == Strike.Finger ? FingerRest : FistRest;
    }
}
