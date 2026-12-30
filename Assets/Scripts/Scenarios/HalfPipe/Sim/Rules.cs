namespace HalfPipe.Sim
{
    /// <summary>The numbers of Half Light. Speeds are in miles an hour, angles in degrees round the pipe, lengths in units.</summary>
    public static class Rules
    {
        public const float Dt = 1f / 60f;
        /// <summary>One mile an hour, in units a second.</summary>
        public const float Mph = 0.3f;
        /// <summary>As long as a race may take.</summary>
        public const float Seconds = 120f;

        /// <summary>Where they stand at first. Their light begins there.</summary>
        public const float Start = 30f;
        public const float Top = 1000f, Sound = 767f;
        /// <summary>What a bike does without help. Arrows, a slipstream, and being far behind take it to the top.</summary>
        public const float Cruise = 960f, Eases = 6f;
        /// <summary>How fast it gets faster: at first, from there on, and from there on.</summary>
        public const float Pull = 62f, Pull2 = 34f, Pull3 = 17f, Second = 300f, Third = 650f;
        public const float Coast = 26f, Brake = 150f;
        /// <summary>Whoever is this far behind begins to catch up, and does so most this much further back.</summary>
        public const float Behind = 60f, Far = 400f, Catch = 0.6f;

        public const float Pad = 32f, PadWait = 0.7f, PadWide = 14f, PadLong = 6f;
        public const float Crash = 0.58f, CrashSafe = 1f, Edge = 2f;
        public const float Touch = 0.9f, TouchSafe = 1.6f, TouchNear = 2f;
        public const float Draft = 32f, DraftNear = 15f;
        public const float StartSafe = 1.2f;

        /// <summary>Degrees a second, and how many more for every mile an hour.</summary>
        public const float Turn = 120f, TurnFast = 0.07f;
        /// <summary>How hard it is pulled to the bottom where the pipe is open.</summary>
        public const float Falls = 26f;
        public const float Lip = 4f, LipCosts = 24f;
        /// <summary>Two bikes this close push each other aside.</summary>
        public const float SideLong = 8f, SideWide = 13f;

        /// <summary>How high the light behind a bike is, and how far it reaches back.</summary>
        public const float High = 2.3f;
        public static float Trail(float v) => 160f + v * 0.32f;
    }
}
