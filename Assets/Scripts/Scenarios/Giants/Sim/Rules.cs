namespace Giants.Sim
{
    /// <summary>Every number of Loose Ball worth turning. Seconds, and units of which the ball is three across. The pitch lies round 0, 0: x to the right, y away from whoever looks.</summary>
    public static class Rules
    {
        /// <summary>The game goes in steps of this long.</summary>
        public const float Frame = 1f / 60f;

        // Turns
        /// <summary>How long somebody is the ball, and how many turns there are for both of them together. An even number, or it isn't fair.</summary>
        public const float Turn = 20f;
        public const int Turns = 6;
        /// <summary>Before a turn, while the men come down, and after it.</summary>
        public const float Ready = 2.4f, After = 2.2f;
        /// <summary>From here on everybody is told to hold on.</summary>
        public const float LastSeconds = 5f;
        public const float Whole = Turns * (Ready + Turn + After);

        // The pitch: half of how wide and how deep it is
        public const float Wide = 42f, Deep = 23.5f;

        // The ball
        public const float Ball = 1.5f, Speed = 17f, Grip = 9f, Roll = 5f;
        /// <summary>A dash: how fast, how long, and how long until the next one.</summary>
        public const float Dash = 42f, DashFor = 0.17f, DashEvery = 1.1f;
        /// <summary>What is left of its speed when it comes back off the boards.</summary>
        public const float Bounce = 0.65f;
        /// <summary>A kick: how fast it sends you off, for how long you can't do a thing, and how long nobody kicks you again.</summary>
        public const float Punt = 62f, Stun = 0.6f, Grace = 1.25f;

        // The men
        public const float Man = 1.7f, Boot = 1.5f, Toe = 1.6f;
        /// <summary>How fast they run after you, how much faster late in a turn, and how fast the others stroll.</summary>
        public const float Chase = 9.5f, ChaseLate = 3f, Stroll = 6.5f;
        /// <summary>How many run after you when a turn begins, and how many more by the end of it.</summary>
        public const int Chasers = 2, ChasersLate = 3;
        /// <summary>From how near they kick, and how many of them can be at it at once.</summary>
        public const float Range = 9.5f;
        public const int AtOnce = 3;
        /// <summary>How long they swing back, and how much shorter that is by the end of a turn. After Locked of it they don't aim any more.</summary>
        public const float Wind = 0.66f, WindLate = 0.14f, Locked = 0.55f;
        /// <summary>How far ahead of the ball they aim, in seconds.</summary>
        public const float Lead = 0.22f;
        public const float Lunge = 36f, LungeFor = 0.3f;
        /// <summary>How long they lie there when they miss.</summary>
        public const float Down = 0.95f;
    }
}
