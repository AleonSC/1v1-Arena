namespace Neon.Sim
{
    /// <summary>Every number of Ricochet worth turning. Metres and seconds.</summary>
    public static class Rules
    {
        /// <summary>The game goes in steps of this long.</summary>
        public const float Frame = 1f / 60f;

        // The match
        /// <summary>How many hits it takes. Each one puts out a part of the suit: a leg, the other leg, an arm, the other arm, and then the rest.</summary>
        public const int Lights = 5;
        public const float Seconds = 90f;
        /// <summary>Level when the time is up: one light each, and this long to settle it.</summary>
        public const float Overtime = 30f;
        /// <summary>With this much left, more balls come down and all of them fly faster.</summary>
        public const float RushLeft = 35f;
        public const float RushSpeed = 1.15f;

        // The court, from its middle to a wall
        public const float HalfWide = 4.2f, HalfLong = 8f, High = 4.6f;
        /// <summary>How near the line in the middle you get.</summary>
        public const float Line = 0.75f;

        // Balls
        public const int Balls = 3, MostBalls = 5;
        public const float Radius = 0.17f;
        /// <summary>How fast a throw goes: just tapped, and wound up all the way.</summary>
        public const float Slow = 15f, Fast = 25f, Fastest = 33f;
        public const float WindUp = 0.7f;
        /// <summary>From letting go of the button until the ball is out of the hand.</summary>
        public const float Release = 0.07f;
        /// <summary>How many walls it takes before a ball goes out: tapped, and wound up.</summary>
        public const int Bounces = 4, MoreBounces = 6;
        /// <summary>Each wall makes it this much faster.</summary>
        public const float Livelier = 1.06f;
        /// <summary>Whoever keeps a ball for so long loses it to the other side: in the hand, and on the floor.</summary>
        public const float Keep = 7f, Lie = 8f;
        /// <summary>On its way there it is nowhere for this long.</summary>
        public const float Away = 0.7f;
        public const float PickUp = 0.85f, Gravity = 15f;

        // Running
        public const float Run = 5.6f, Push = 42f;
        /// <summary>How much slower with an arm drawn back.</summary>
        public const float Drawn = 0.6f;

        // Dodging. While planted, the body follows the stick for as long as the balance lasts
        public const float LeanSpring = 19f, Balance = 1.6f;
        public const float DiveFor = 0.62f, DiveFar = 3.1f;
        public const float SlideFor = 0.60f, SlideFar = 3.0f;
        public const float FlipFor = 0.64f, FlipFar = 2.3f, FlipHigh = 1.0f;
        public const float HopFor = 0.66f, HopHigh = 1.3f;
        /// <summary>From the end of one until the next.</summary>
        public const float Again = 0.12f;

        // Catching
        /// <summary>For this long after pressing, what comes within reach is caught.</summary>
        public const float Catch = 0.2f;
        public const float Reach = 0.8f;
        /// <summary>After pressing for nothing it takes this long until the hands are ready again.</summary>
        public const float Rest = 0.65f;
        /// <summary>What has just been caught goes back at full power for this long.</summary>
        public const float Hot = 1.6f;

        // Being hit
        public const float DownFor = 1.15f, Knock = 1.9f, SafeFor = 1.0f;
        /// <summary>Closer than this past a body counts as a close call.</summary>
        public const float Close = 0.32f;

        // Aiming, in degrees
        public const float WidestYaw = 82f, Lowest = -32f, Highest = 62f;
        /// <summary>A throw bends this far towards whoever it nearly hits, also off a wall.</summary>
        public const float Help = 3.2f, HelpNear = 0.6f;
    }
}
