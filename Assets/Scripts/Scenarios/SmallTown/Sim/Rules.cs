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
        Step, Drop, Climb, Dive, Dig, Gem, Spotted, Lost, Singed, Knocked, Bumped, Aboard, Off, Windup,
        // The giant.
        Beam, Spent, Ready, GlassUp, GlassDown, Broke, RoofUp, RoofDown, Walked,
        // The train.
        Whistle, Derailed, Rerailed,
        // The end.
        Fried, Enough, TimeUp,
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
        /// <summary>Off their feet for so long once the train has hit them, and then safe from it for a moment.</summary>
        public const float KnockTime = 0.5f, ShieldTime = 0.7f;
        public const int Decoys = 2;
        public const float DecoySpeed = 4.6f, DecoyTime = 7f;

        // ---- Being noticed: from nothing to spotted, in the open and in the giant's view.
        public const float NoticeRun = 2f, NoticeSneak = 5.5f, NoticeStill = 9.5f, ForgetTime = 2.4f, SpottedHold = 1.8f;
        /// <summary>Standing still this near a figure, the tiny one passes for one.</summary>
        public const float CrowdReach = 2.1f;
        /// <summary>How far from the middle of their view the giant still notices things, in degrees.</summary>
        public const float ViewSharp = 30f, ViewWide = 46f;

        // ---- The giant, who stands beside the table. They can get up on their toes and lean out over the town: Low, High and Out are where that takes their eyes.
        public const float StandOff = 11f, EyeLow = 33f, EyeHigh = 47f, EyeOut = 19f, RiseTime = 1.1f;
        /// <summary>Degrees a second round the table, and how far from where they stand a roof can still be opened.</summary>
        public const float WalkSpeed = 40f, Reach = 56f;
        public const float LookWide = 78f, LookLow = 14f, LookSteep = 86f;

        // ---- The laser on the giant's head. It burns where it lands, and what's in its way first.
        /// <summary>Seconds it only glows before it burns, how fast its spot gets across the table, and how wide that is, from its middle.</summary>
        public const float WarmTime = 0.3f, SpotSpeed = 5.6f, SpotWide = 0.8f;
        /// <summary>Seconds in the spot until the tiny one is done for, and out of it until they have cooled off. It doesn't get down into a crack at all: see TownSim.Scorch.</summary>
        public const float BurnTime = 0.7f, CoolTime = 2.4f;
        /// <summary>Seconds it burns on one charge, and to charge it from empty. Run dry, it's off until it's this full again.</summary>
        public const float LaserTime = 4f, ChargeTime = 4.5f, ChargeLeast = 0.6f;
        public const float WagonBurn = 0.8f, DecoyBurn = 0.25f;

        // ---- The magnifying glass: a closer look, and a hotter spot, but not for long.
        /// <summary>Seconds they can hold it up, and until it can be used again after all of that; after less, it's sooner.</summary>
        public const float GlassTime = 7f, GlassWait = 9f, GlassMove = 0.3f;
        /// <summary>How many times larger things look in it, how much hotter it makes the spot, and how much slower the giant looks round with it.</summary>
        public const float Zoom = 2.6f, GlassBurn = 1.5f, GlassSteady = 0.45f;
        /// <summary>How many degrees from the middle it shows, and how much sooner the giant notices something there.</summary>
        public const float GlassWide = 7f, GlassNotice = 2.2f;

        // ---- The roofs.
        /// <summary>How long it takes to lift a roof and to put it back, and from how far up one can see in.</summary>
        public const float LiftTime = 0.85f, LowerTime = 0.45f, OpenAt = 0.55f;

        // ---- The train.
        public const float TrainSpeed = 6.5f, StationWait = 4f, DerailTime = 6f, WagonLong = 2.35f, WagonWide = 1.15f, WagonGap = 5.1f, BoardReach = 1.7f;
        public const int Wagons = 4; // the engine and three behind it
        /// <summary>How fast someone in a wagon is noticed, compared with out in the open.</summary>
        public const float WagonHides = 0.3f;

        /// <summary>Seconds the laser takes to burn a thing down, and with it whatever cover it was.</summary>
        public static float Burns(Kind k)
        {
            switch (k)
            {
                case Kind.Bush: return 0.4f;
                case Kind.Car: case Kind.Van: case Kind.Engine: return 1.1f;
                case Kind.Oak: case Kind.Pine: case Kind.Stall: return 0.8f;
                default: return 0.65f;
            }
        }
    }
}
