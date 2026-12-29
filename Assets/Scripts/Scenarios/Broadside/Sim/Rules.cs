using UnityEngine;

namespace Ships.Sim
{
    /// <summary>What a player is pressing. Move: x right, y ahead. Look: degrees to turn since the last step, y up.</summary>
    public struct Pad
    {
        public Vector2 Move, Look;
        /// <summary>Use: take hold of what is near, or let go. Swap: run from the wheel to the guns, or back.</summary>
        public bool Fire, Use, Swap;
    }

    /// <summary>Where a sailor's hands are. One pair of hands, one job: this is the whole game.</summary>
    public enum Post : byte { Deck, Wheel, PortAft, PortFore, StarboardAft, StarboardFore }

    public enum Happening : byte { Shot, Holed, Splash, OnRock, Ripped, Floored, Scoop, Thrown, Took, LetGo, Loaded, Rammed, Aground, Squall, Sunk }

    /// <summary>Something that happened, for the picture and the sound to react to. Way: which way it was going, or a hole's outward side.</summary>
    public struct Moment { public Happening Kind; public int Who, What; public Vector3 At, Way; }

    /// <summary>The numbers to tune the game with. Seconds, metres and degrees; water is a share of what sinks a ship.</summary>
    public static class Rules
    {
        /// <summary>Three minutes, and the squall that floods both ships for the last forty seconds.</summary>
        public const float Seconds = 180f, SquallAt = 140f, SquallRise = 12f;

        // Sailing. Water in the hold makes a ship slow and sluggish.
        public const float TopSpeed = 7.6f, PickUp = 3.2f, SailTime = 1.5f, WheelTime = 1.05f, Detent = 0.22f;
        public const float TurnRate = 24f, TurnAtRest = 0.22f, TurnQuickness = 1.5f, FloodDrag = 0.45f, RipDrag = 0.07f;
        /// <summary>Past this far from the middle, the current carries a ship back.</summary>
        public const float Rim = 96f, RimPull = 0.55f;

        // On deck.
        public const float Walk = 3.3f, WadeSlow = 0.4f, DipSlow = 0.55f, Reach = 1.25f, Quickness = 11f, Eye = 1.62f, Body = 0.24f;
        public const float LookUp = 60f, LookDown = 70f;
        /// <summary>Running between the wheel and the guns by itself: how fast, and how fast the head turns to where it's going.</summary>
        public const float Run = 8f, RunQuickness = 18f, RunTurn = 330f;
        /// <summary>How long a near miss leaves a sailor on their back.</summary>
        public const float FlooredTime = 1.4f, FlooredBy = 1.5f;

        // The guns. All four start loaded. A gun is only loaded while somebody stands at it.
        public const float ShotSpeed = 48f, Gravity = 12f, ReloadTime = 4.2f, GunSwing = 38f, GunUp = 19f, GunDown = 9f;
        /// <summary>
        /// Clicking while a gun loads hauls it in quicker: how much of a load each click is worth, the most that can add in a second
        /// (reached at ten clicks a second), and how much can be clicked ahead.
        /// </summary>
        public const float Heave = 0.035f, HeaveRate = 0.35f, HeaveAhead = 0.07f;
        /// <summary>For this long after a click that loaded, clicks don't shoot: or the last of them would waste the shot.</summary>
        public const float HeaveRest = 0.4f;

        // Water. A hole lets in this much a second when it's well under; above the waterline only what the waves throw in.
        public const float Leak = 0.0088f, LeakDry = 0.3f, LeakDepth = 1.25f, Widen = 0.55f;
        public const float SquallLeak = 0.7f, SquallSlop = 0.009f;
        /// <summary>One full bucket, how long it takes to fill, and to throw.</summary>
        public const float Bucket = 0.031f, DipTime = 0.55f, TossTime = 0.5f;
        public const int MostHoles = 12, MostRips = 5;
        /// <summary>How much lower a ship lies once it's full.</summary>
        public const float Sinkage = 0.95f;

        // Ramming: anything slower only scrapes.
        public const float RamSpeed = 3.2f, RamAgain = 2.5f;
    }
}
