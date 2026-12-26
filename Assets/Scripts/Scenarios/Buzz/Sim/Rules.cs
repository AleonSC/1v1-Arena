namespace Buzz.Sim
{
    /// <summary>
    /// Every number that decides how Buzz Off plays. A unit is ten centimetres here, because the racers are four centimetres
    /// across; seconds and degrees are what they always are.
    /// </summary>
    public static class Rules
    {
        public const int StepsPerSecond = 120;
        public const float Dt = 1f / StepsPerSecond;
        public const int Laps = 2;
        public const float TimeLimit = 210f;

        // ---- Flying
        public const float Cruise = 9.6f, Boosted = 14.2f, Braked = 5.2f;
        /// <summary>How quickly it gets to those: the share of what is missing, a second.</summary>
        public const float SpeedUp = 2.1f, SlowDown = 3.2f;
        /// <summary>Faster straight down, slower straight up.</summary>
        public const float Dive = 1.9f;
        /// <summary>
        /// The stick says how far to turn away from the course, not how fast to spin: this many degrees with it all the way over, to
        /// the side and up, less where the course is tight and more where there's room. Held, it flies across at that angle, round any
        /// bend; let go, it flies along the course again.
        /// </summary>
        public const float Swing = 28f, SwingWide = 44f, Lift = 0.85f, BrakeTurn = 1.4f, BoostTurn = 0.86f;
        /// <summary>How hard it turns to where it should point, the most degrees a second it gets to, and how quickly it gets to those.</summary>
        public const float Follow = 9f, Yaw = 260f, Pitch = 210f, Answer = 34f;
        /// <summary>How quickly it stops sliding the way it used to go.</summary>
        public const float Grip = 11f;
        public const float Steepest = 76f;
        /// <summary>It looks this far ahead on the course, in seconds, to be round a bend in time.</summary>
        public const float Ahead = 0.14f;
        /// <summary>Radians it turns back to the line for every unit off it: with the stick let go, and near the edge of the course whatever the stick does.</summary>
        public const float Home = 0.07f, Edge = 0.35f;

        // ---- Charge, 0 to 1. The boost burns it.
        public const float StartCharge = 0.5f, BoostUse = 0.34f, Trickle = 0.022f;
        /// <summary>For a hoop; and a second, for flying this close to something without touching it.</summary>
        public const float HoopCharge = 0.26f, ShaveCharge = 0.42f, ShaveNear = 0.17f, ShaveFrom = 7f;
        public const float HoopSize = 0.56f, HoopAgain = 3f;

        // ---- Behind the rival: faster, and their charge comes over, bit by bit
        public const float TowNear = 0.45f, TowFar = 4.5f, TowWide = 0.7f, TowSpeed = 0.07f, TowSteal = 0.11f;
        /// <summary>Whoever is behind flies a little faster: this much for every unit past the first few, up to a limit.</summary>
        public const float ChaseEach = 0.0012f, ChaseMost = 0.05f, ChaseFrom = 6f;

        // ---- Hitting things
        /// <summary>How far a drone's cage reaches from its middle.</summary>
        public const float Body = 0.19f;
        /// <summary>Hitting something head-on faster than this is a crash. Anything less is a bounce, and costs speed.</summary>
        public const float CrashAt = 7.4f, Bounce = 0.35f, ScrapeCosts = 0.9f, KnockCosts = 0.055f;
        /// <summary>Tumbling, then set down on the course again and held there, then safe from things that move.</summary>
        public const float TumbleTime = 0.6f, HoldTime = 0.55f, SafeTime = 1.4f;
        public const float SetBack = 1.4f, RestartSpeed = 5f, Gravity = 26f;
        /// <summary>What a drop of water costs.</summary>
        public const float DripCharge = 0.3f, DripTime = 0.45f;
        /// <summary>Longer than this off the course, or getting nowhere, and it is set back on it.</summary>
        public const float LostTime = 1.1f, StuckTime = 4.5f;
        /// <summary>Flying through needles, tinsel and dust slows down this much a second, as a share of the speed.</summary>
        public const float Thicket = 1.5f;
    }
}
