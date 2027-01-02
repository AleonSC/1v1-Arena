namespace Lair.Sim
{
    /// <summary>Every number that decides how it plays. Seconds and metres.</summary>
    public static class Rules
    {
        /// <summary>When time runs out the cavalry arrives, and the hero wins.</summary>
        public const float Seconds = 120f;

        // The hero.
        public const float Pace = 5.2f, Quick = 42f, Leap = 7.8f, Gravity = 20f;
        public const float SlideTime = 0.62f, SlidePace = 6.8f, SlideRest = 0.12f;
        public const float PunchTime = 0.34f, PunchReach = 1.55f;
        public const float TubeTime = 2.1f, Ready = 0.12f; // Ready: a key pressed this much too early still counts
        public const float GetUp = 1.25f, Flat = 2.4f, Hot = 1.35f, Thrown = 1.25f, Safe = 1f;
        /// <summary>How fast somebody goes who is hit with the butt of a rifle: about a metre.</summary>
        public const float Shove = 9.5f;
        /// <summary>Standing still for this long makes him somebody even a henchman can hit.</summary>
        public const float Still = 0.4f;

        // Saying something cool.
        public const float Chance = 1.6f, CoolTime = 0.9f, CoolRest = 13f, Close = 1.8f;

        // The villain.
        public const float Lead = 0.25f, Pull = 0.25f, Fluster = 1.1f;
        /// <summary>Lead: "as I was saying..." Sentences in a row go quicker and quicker, up to a point.</summary>
        public const float Roll = 0.06f, RollMost = 0.24f;

        // The traps: how long they warn, strike and rest.
        public static float Warn(Trap t) => t == Trap.Trapdoor ? 0.45f : t == Trap.Laser ? 0.6f : t == Trap.Press ? 0.5f : t == Trap.Sharks ? 0.7f : 0.5f;
        public static float Strike(Trap t) => t == Trap.Trapdoor ? 1.6f : t == Trap.Laser ? 0.35f : t == Trap.Press ? 1.5f : t == Trap.Sharks ? 2.6f : 1.2f;
        public static float Rest(Trap t) => t == Trap.Trapdoor ? 4.5f : t == Trap.Laser ? 3.5f : t == Trap.Press ? 4f : t == Trap.Sharks ? 5f : 8f;

        // Henchmen.
        public const int Goons = 4;
        public const float GoonPace = 2.7f, StandOff = 3.4f, Reload = 1.1f, BashTime = 0.7f, BashAt = 0.45f, BashReach = 1.35f, GoonOut = 2.2f, GoonIn = 0.5f;
    }
}
