namespace Showroom.Sim
{
    /// <summary>Every number of Floor Model worth turning. Metres, seconds and degrees.</summary>
    public static class Rules
    {
        /// <summary>The game goes in steps of this long.</summary>
        public const float Frame = 1f / 60f;

        // The night
        /// <summary>How long the lights stay on at first, so that the guard can learn where everything is, and how long the night is after that.</summary>
        public const float Opening = 8f, Night = 120f;

        // The one who is furniture
        /// <summary>Tiptoeing makes next to no noise. Running does.</summary>
        public const float Creep = 1.15f, Run = 2.9f;
        /// <summary>How long getting up takes, and sitting down again.</summary>
        public const float Rise = 0.22f;
        /// <summary>How quickly they turn the way they look, in degrees a second.</summary>
        public const float Turn = 420f;
        /// <summary>How long a door has to be pushed until they are out. It is jammed, and creaks. What has been won stays won.</summary>
        public const float Push = 10f;
        /// <summary>Cushions to throw, how far they fly, how long that takes, and how long until the next one.</summary>
        public const int Cushions = 3;
        public const float Throw = 7.5f, Flight = 0.75f, ThrowWait = 2f;

        // The guard
        public const float Walk = 2.4f, Hurry = 4f, Wide = 0.3f, Eye = 1.62f;
        /// <summary>Where the flashlight is held: how high, how far to the right and ahead of the eyes. Half the angle of its light, and how far that reaches.</summary>
        public const float TorchHigh = 1.36f, TorchRight = 0.2f, TorchAhead = 0.35f, Beam = 17f, Reach = 15f;
        /// <summary>How long full batteries last, how long filling them takes, and how near the charger they have to be.</summary>
        public const float Battery = 40f, Charge = 3f, Plug = 1.1f;
        /// <summary>How near a thing has to be to be checked.</summary>
        public const float Check = 4.2f;
        /// <summary>How often they may be wrong until they are fired, and how long the flashlight is out after it.</summary>
        public const int Mistakes = 3;
        public const float Dropped = 3.5f;

        // The store
        /// <summary>From its middle to the walls.</summary>
        public const float HalfWide = 12f, HalfDeep = 10f;
    }
}
