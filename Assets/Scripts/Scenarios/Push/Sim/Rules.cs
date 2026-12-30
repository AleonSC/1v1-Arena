namespace Push.Sim
{
    /// <summary>Every number of Pushover worth turning. A coin is 0.88 across, times are in seconds.</summary>
    public static class Rules
    {
        /// <summary>The game goes in steps of this long.</summary>
        public const float Frame = 1f / 60f;

        // The match
        public const float Seconds = 150f;
        /// <summary>With this much left the table is waxed, and everything recharges faster.</summary>
        public const float RushLeft = 60f;
        public const float RushCharge = 1.7f, RushRough = 0.52f;

        // The table, from its middle to a side and to an edge
        public const float HalfWide = 4f, HalfLong = 8.5f;
        /// <summary>From the edge of the table to the shelf behind it: what falls in there lands in your tray, and the statue has to fit.</summary>
        public const float Gap = 2.9f;
        public const float Gravity = 32f;

        // Coins
        public const float CoinR = 0.44f, CoinH = 0.06f, CoinMass = 1f;
        public const int OnTable = 380, InTray = 80;
        public const int MostBodies = 700;
        /// <summary>With more than this on the table, shooting makes some at your own edge slide off into your tray, so that there is always room for another.</summary>
        public const int Full = 630, FullStep = 25;
        public const float SpillSpeed = 6f;
        /// <summary>How rough they are against each other and on the table, and how much they bounce.</summary>
        public const float CoinRub = 0.24f, TableRub = 0.30f, Bounce = 0.22f;

        // The statue: a heavy foot and a narrower body, so that it sways and stands up again
        public const float StatueR = 1.15f, StatueH = 0.28f, StatueBody = 0.78f, StatueHigh = 3.0f, StatueMass = 16f;
        public const float StatueRub = 0.2f, StatueSide = 0.16f;
        /// <summary>How much of its speed it loses in a second, so that it never glides all the way at once.</summary>
        public const float StatueDrag = 1.2f;

        // Your end: a chute that runs from side to side
        public const float ChuteRun = 9f, ChuteReach = 3.45f, ChuteHigh = 1.7f;

        // Shooting: a stream of coins, one from the tray each
        public const float ShotEvery = 0.105f, ShotSpeed = 18f, ShotUp = 0.6f;

        // The ram: a shelf that shoots out over the table, as wide as this
        public const float RamHalf = 1.9f, RamHigh = 0.62f, RamReach = 8.3f, RamOut = 14f, RamBack = 9f, RamStay = 0.18f, RamWind = 0.16f;
        /// <summary>For how long it can push the statue itself, once it has got to it.</summary>
        public const float RamShove = 0.16f;
        /// <summary>It slows down to this before it touches the statue: at full speed that would be out of the building.</summary>
        public const float RamGentle = 7.2f;
        /// <summary>With this much in the way it slows down.</summary>
        public const float RamLoad = 260f;

        // The gate: comes up out of the table on your side of the statue
        public const float GateHigh = 0.8f, GateThick = 0.26f, GateRise = 0.10f, GateStay = 2.3f, GateFall = 0.25f;

        // The magnet under your half
        public const float MagnetPull = 95f, MagnetStay = 2.6f;

        // Tilting the table towards them
        public const float TiltPull = 5.8f, TiltRough = 0.6f, TiltStay = 1.3f;

        // The big coin
        public const float BigR = 1.25f, BigH = 0.13f, BigMass = 9f, BigSpeed = 10.5f;
        public const int BigCost = 10, MostBig = 3;

        // Until each can be used again, in the order of Act
        public static readonly float[] Charge = { 0f, 5.5f, 9f, 10f, 13f, 12f };

        /// <summary>With fewer coins than this you are given one this often.</summary>
        public const int Poor = 25;
        public const float Alms = 0.25f;
    }
}
