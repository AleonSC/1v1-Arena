namespace Fair.Sim
{
    /// <summary>Pop 'Em in numbers: seconds, metres, degrees and points.</summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;
        /// <summary>A round at the booth; the end of it, when everything counts double; how long a tie may go on; and hard mode, all in all.</summary>
        public const float Seconds = 60f, Hurry = 15f, Overtime = 20f, HardSeconds = 240f;
        /// <summary>How long the end of hard mode is looked at.</summary>
        public const float Ending = 4.6f;

        // The gun
        public const int Shots = 6;
        public const float Between = 0.2f, Reload = 1.0f, Range = 70f;

        // What it's all about
        public const int Plain = 10, Own = 30, Ghost = 10, Hat = 50, Stray = 10, Cup = 10, Clown = 10, Burst = 50;
        /// <summary>For whoever shoots the hammer first.</summary>
        public const int Bonus = 100;
        public static readonly int[] Holes = { 10, 20, 30, 50 }, Bull = { 50, 25, 10 };
        /// <summary>How often a clown has to be hit.</summary>
        public const int Full = 6;

        // Balloons
        public const int Balloons = 20;
        public const float Round = 0.185f, Swell = 0.8f;

        // Pushing each other about
        public const float Reach = 1.9f, ShoveRest = 3f, BoothRest = 5f, Knock = 6.5f, Kick = 9f;

        // On foot
        public const float Run = 5.2f, Leap = 6.4f, Fall = 20f, Quick = 38f, Drift = 15f, Step = 0.35f, Vault = 1.2f, Body = 0.32f;
        /// <summary>Jumping off somebody's head: up, and on.</summary>
        public const float HeadUp = 6.4f, HeadOn = 8f;
        /// <summary>Canvas throws them back up: a little, or a lot with jump held.</summary>
        public const float Bounce = 6.5f, Bound = 10f, Fly = 6.2f;
        /// <summary>How long they sink into it first; how quickly they can turn in the air up there; and how hard, and from how far off, a roof they nearly miss pulls them in.</summary>
        public const float Sink = 0.18f, Swerve = 24f, Pull = 2.2f, Near = 1.2f;
        /// <summary>On the water.</summary>
        public const float Float = 9.5f, Steer = 5.6f, Hop = 5.6f, Wash = 16f, Boost = 13f;
        /// <summary>Up the wall of bears.</summary>
        public const float Climb = 2.3f, Along = 2.6f, Lunge = 6.2f, LungeRest = 0.9f;

        /// <summary>How far they may look to the side, up and down: on foot, at the booth, and through the hoop.</summary>
        public const float WideYaw = 78f, HighPitch = 62f, LowPitch = -48f, BoothYaw = 30f, BoothUp = 20f, BoothDown = -20f, HoopYaw = 17f, HoopPitch = 17f;
    }
}
