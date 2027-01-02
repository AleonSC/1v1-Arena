namespace Dibs.Sim
{
    /// <summary>Every number of Shotgun worth turning. Metres and seconds. Where everything stands is in Place.cs.</summary>
    public static class Rules
    {
        /// <summary>The game goes in steps of this long.</summary>
        public const float Frame = 1f / 60f;

        // The two parts
        /// <summary>Until Mom has paid. The doors stay shut until then.</summary>
        public const float Shop = 18f;
        /// <summary>From here on Mom says so.</summary>
        public const float HurryLeft = 5f;
        /// <summary>Then this long to get to the car. After that, whoever is nearer to it has won.</summary>
        public const float Sprint = 50f;
        public const float Seconds = Shop + Sprint;

        // The two
        public const float Body = 0.32f;
        public const float InShop = 5.2f, Run = 6.0f;
        /// <summary>How quickly they get going, how quickly they stop or turn back, and how much of that they still have in the air.</summary>
        public const float Push = 40f, Brake = 56f, Air = 20f;
        /// <summary>How fast they look round, in degrees a second.</summary>
        public const float Round = 1080f;
        /// <summary>A button pressed so much too early still counts: just before they land, are back on their feet, or get to the shelf.</summary>
        public const float Early = 0.2f;
        /// <summary>How fast they go up when they jump, and what pulls them down again.</summary>
        public const float Jump = 5.2f, Fall = 14f;
        /// <summary>From this high up nothing on the ground is in the way.</summary>
        public const float Over = 0.3f;
        /// <summary>From how far something can be picked up, and how many fit in the bag.</summary>
        public const float Reach = 1.45f;
        public const int Slots = 4;

        // Getting knocked about
        public const float ShoveReach = 1.6f, ShoveFor = 0.3f, ShoveAgain = 1.6f, ShoveSpeed = 6f;
        public const float Trip = 0.7f, Down = 1.35f, Slide = 0.95f;
        /// <summary>For so long afterwards nothing else happens to them.</summary>
        public const float Safe = 1.3f;

        // What there is to use
        /// <summary>How far something can be thrown, how fast it flies, and how near it has to come down.</summary>
        public const float Throw = 17f, ThrowSpeed = 16f, Splat = 1.0f;
        /// <summary>How much of the way the other one goes in the meantime is foreseen. Whoever swerves gets away.</summary>
        public const float Lead = 0.9f;
        public const float Milk = 1.6f;
        public const float DrinkFor = 3.0f, DrinkMore = 1.42f;
        public const float ShieldFor = 7f;
        /// <summary>Until the geese are there, how long they stay, and how much slower one is with them.</summary>
        public const float GeeseIn = 0.7f, GeeseFor = 3.4f, GeeseSlow = 0.58f;
        public const float FloatFor = 2.6f, FloatHigh = 1.75f, FloatMore = 1.08f;
        public const float LockFor = 4f;
        /// <summary>Until the aerial gets its lightning, and how near one shouldn't be.</summary>
        public const float AerialIn = 1.7f, AerialWide = 1.7f;

        // The weather
        /// <summary>Lightning: when it begins, how often, how long the ground glows before, and how wide.</summary>
        public const float BoltFirst = 3.2f, BoltEach = 2.1f, BoltWarn = 1.15f, BoltWide = 1.45f;
        /// <summary>Nothing falls from the sky so near to the car.</summary>
        public const float Calm = 6f;
        /// <summary>A car falls from the sky: when, how far ahead of whoever leads, how long its shadow is there before, and how wide it is.</summary>
        public const float WreckAt = 4.2f, WreckAhead = 13f, WreckWarn = 1.7f, WreckWide = 2.5f, WreckRound = 1.55f;
        /// <summary>Gusts: how often, how long, and how far they push somebody in a second.</summary>
        public const float GustEach = 7f, GustFor = 2.2f, Gust = 2.3f;

        // The seat
        public const float SeatNear = 1.2f;
        /// <summary>How long it takes to climb in. A shove starts it again.</summary>
        public const float Board = 0.7f;
    }
}
