namespace Aces.Sim
{
    /// <summary>Everything there is to tune. Metres, seconds and degrees; the game runs in steps of a sixtieth of a second.</summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;

        // The match
        public const int Goal = 3;                  // shoot-downs to win
        public const float Seconds = 180f;
        public const float DownFor = 3f;            // from being shot down to flying again
        public const float ChooseAt = 0.6f;         // so long before that it is settled where: more than the joiner of an online game is ever ahead
        public const float SafeFor = 2.5f;          // can't be hurt after that; shooting ends it

        // Flying
        public const float Cruise = 64f, Boosted = 100f, Braked = 42f;
        public const float SpeedUp = 1.5f;          // how quickly it gets to those: the share of what is missing, per second
        public const float Dive = 16f;              // faster straight down, slower straight up
        public const float Pitch = 78f, Yaw = 62f;  // degrees a second with the stick all the way over
        public const float BrakeTurn = 1.45f, BoostTurn = 0.72f;
        public const float Answer = 6f;             // how quickly it answers the stick
        public const float Upright = 1.9f;          // how quickly it levels out by itself
        public const float Bank = 68f;              // how far it leans into a turn (only to look at)
        public const float BoostUse = 30f, BrakeUse = 20f, EnergyBack = 17f; // of 100, per second

        // The barrel roll
        public const float RollTime = 0.6f, RollEvery = 2.6f, RollSide = 17f;

        // The world's edges
        public const float Warn = 640f, Edge = 720f, Ceiling = 430f, CeilingWarn = 390f;

        // Taking damage
        public const float Health = 100f;
        public const float Radius = 3.2f;           // for flying into things
        public const float ScrapeDamage = 14f, ScrapeEvery = 0.45f;
        public const float HeadOn = 0.62f;          // this straight into rock, and it is over

        // Guns
        public const float GunEvery = 5f / 60f;
        public const float GunDamage = 2.7f, HotDamage = 4.6f;
        public const float GunSpeed = 560f, GunFor = 0.95f;
        public const float GunSize = 5.2f;          // how near a bullet has to come
        public const float GunSpread = 0.45f;
        public const float Magnet = 5f, MagnetPull = 0.72f; // within so many degrees of a perfect shot, bullets lean towards it
        public const float HeatUp = 30f, HeatDown = 40f, JamDown = 50f; // of 100, per second

        // Rockets
        public const int Rockets = 2;
        public const float RocketEvery = 11f;       // to get one back
        public const float RocketGap = 0.45f;
        public const float RocketDamage = 36f, RocketNear = 7f;
        public const float RocketFrom = 85f, RocketTo = 158f, RocketFor = 5.5f;
        public const float RocketTurn = 82f;
        public const float LockAngle = 13f, LockRange = 480f, LockTime = 1.1f, LockLost = 0.7f;

        // Flares: while they burn, every rocket locked on to the plane goes for them instead and blows up, however far away it is
        public const float FlareEvery = 25f;        // from dropping them to having them again
        public const float FlareFor = 1.5f;

        // Supplies
        public const float SupplyEvery = 16f, SupplySize = 11f;
        public const float Repair = 45f, HotFor = 9f;
    }
}
