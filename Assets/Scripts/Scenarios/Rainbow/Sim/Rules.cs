namespace Rainbow.Sim
{
    /// <summary>Every number to tune. Metres, seconds, coins.</summary>
    public static class Rules
    {
        public const float Seconds = 180f;
        /// <summary>How far the two courses are apart, middle to middle. Near enough to see each other sweat, too far to jump across.</summary>
        public const float Apart = 14f;

        // ---- the gold
        public const int Coins = 60;
        /// <summary>What every flag on the way puts into the sack, and the most there can ever be in it: the start's flag gives nothing.</summary>
        public const int FlagCoins = 10, Flags = 8, Most = Coins + Flags * FlagCoins;
        /// <summary>For whoever is first at the pot, and how long the other one has left after that.</summary>
        public const int FirstBonus = 10;
        public const float LastCall = 20f;
        /// <summary>What a fall into the clouds costs.</summary>
        public const int FallToll = 6;
        /// <summary>How long you can go on with an empty sack.</summary>
        public const float EmptyFor = 5f;
        /// <summary>A coin has to lie about for a moment before it can be picked up, and has to be this near.</summary>
        public const float PickAfter = 0.7f, PickNear = 0.85f;

        // ---- the runner
        public const float Gravity = 20f;
        public const float Run = 5.2f, Lighter = 0.5f, Hugging = 2.3f, HuggingInAir = 3.7f;
        public const float Accel = 11f, Brake = 13f, TurnBack = 19f, AirAccel = 7f;
        /// <summary>On the rolling log: how fast you step sideways at the most, and how hard the feet push to do so, on top of what running takes.</summary>
        public const float LogSide = 1.4f, LogGrip = 20f;
        public const float Jump = 7.6f, Coyote = 0.1f, JumpBuffer = 0.13f;
        public const float ClimbUp = 2.0f, ClimbDown = 2.5f, ClimbSide = 1.7f, Lunge = 5.4f, LungeTime = 0.27f, LungeRest = 0.45f;
        /// <summary>Radius of the body, and the middles of the three balls it is made of, above the soles.</summary>
        public const float Body = 0.32f, Low = 0.32f, Middle = 0.72f, High = 1.1f;
        /// <summary>Seconds it takes to close the sack, or to open it.</summary>
        public const float HugTime = 0.16f;
        /// <summary>This far below the last ground, there's nothing left to land on.</summary>
        public const float Lost = 7f, Rescue = 1.1f;

        // ---- the sack: how stiffly arms hold it, and how it sways. Less Upright or Damping = more spilled.
        public const float Arms = 19f, ArmsDamping = 0.45f;
        public const float Upright = 7.4f, UprightLoaded = 6.2f, Damping = 0.26f;
        public const float DampingInAir = 0.75f, BackUpright = 8f, BackDamping = 0.35f;
        public const float Topple = 1.65f, ToppleInAir = 0.8f; // how much a push at the bottom tips the top over
        /// <summary>How much coins rub against each other and the cloth.</summary>
        public const float Rub = 0.2f, RubCloth = 0.22f;
        /// <summary>How tall an empty sack stands next to a full one.</summary>
        public const float Slumped = 0.45f;
        public const float HugUpright = 16f, HugDamping = 1f;

        // ---- the slide down the rainbow
        public const float SlideFriction = 0.2f, SlideBrake = 0.42f, SlideDrag = 0.045f, SlideSteer = 8f;
    }
}
