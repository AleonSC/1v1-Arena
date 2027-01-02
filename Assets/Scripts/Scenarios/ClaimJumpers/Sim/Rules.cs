namespace Claim.Sim
{
    /// <summary>Everything there is to tune. Metres, seconds and degrees; the game runs in steps of a sixtieth of a second.</summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;

        // The match
        public const int Goal = 50;                 // in your silo, to win
        public const float Seconds = 180f;
        public const float RushAt = 60f;            // seconds left when the big nugget comes
        public const float Edge = 140f;             // from the middle; further out you're pushed back

        // Ore: iron, gold, crystal, the nugget
        public static readonly int[] Worth = { 1, 3, 5, 10 };
        public static readonly float[] Mass = { 0.8f, 1.5f, 1f, 4f };
        public static readonly float[] Size = { 0.62f, 0.66f, 0.7f, 1.7f };
        public static readonly float[] Hard = { 0.55f, 1.35f, 2.1f, 1f }; // seconds of cutting for a piece
        public static readonly int[] Stock = { 4, 2, 1, 0 };              // pieces in a vein
        public const float Regrow = 24f;            // from cutting out the last piece to a full vein
        public const float Litter = 45f;            // loose ore is gone after this

        // Flying
        public const float Push = 31f, BoostPush = 56f; // metres a second, every second
        public const float Drag = 1.5f;             // the share of its speed a suit loses in a second
        public const float SuitMass = 3f;
        public const float BoostUse = 34f, FuelBack = 15f; // of 100, per second
        public const float Body = 1.05f;            // how big a miner is
        public const float Reaches = 2.7f;          // two miners this near each other touch
        public const float Steepest = 86f;

        // The line
        public const int Most = 6;                  // pieces on it
        public const float Gap = 2.5f;              // from one to the next
        public const float TowDrag = 0.42f, FreeDrag = 0.32f;
        public const float Snag = 2.7f;             // this near, loose ore hooks on by itself
        public const float NoSnag = 1.1f;           // seconds after letting go, or having it cut
        public const float Pull = 46f, PullReach = 38f, PullAngle = 13f; // drawing loose ore in
        public const float Shatter = 9.5f;          // a crystal that hits something this hard goes off
        public const float Wallop = 11f;            // ore that hits somebody this hard hurts

        // The cutter
        public const float Reach = 32f;
        public const float VeinSize = 1.5f, LineSize = 0.75f, RivalSize = 1.15f, HatchSize = 2.3f; // how far off you may aim
        public const float LineTime = 0.3f;         // on a line, to cut it
        public const float SuitTime = 1.15f;        // on a rival, to knock their suit out
        public const float HatchTime = 2.4f;        // on a silo's hatch, to burn it open

        // Being hurt
        public const float CoolAfter = 1.2f, Cool = 0.3f; // a suit cools down by this share a second, after a moment of peace
        public const float DazedFor = 2.4f, SafeFor = 3f;

        // Charges
        public const int Charges = 2, Out = 3;      // to carry, and how many of yours may lie about
        public const float ChargeEvery = 15f, ChargeSpeed = 42f, ChargeFor = 1.6f;
        public const float ChargeArm = 1f, ChargeNear = 6f; // stuck to rock: goes off when your rival comes this near
        public const float Fuse = 2.4f;             // stuck to a person or a ship
        public const float Blast = 9.5f, BlastPush = 24f, BlastHurt = 1.25f;

        // Ships
        public const float ShipAt = 98f;            // from the middle
        public const float Mouth = 7.5f;            // this near your own intake, your ore is taken in
        public const float Swallow = 5f;            // and this near any intake, loose ore is
        public const float BankEvery = 0.15f;
        public const float JamFor = 8f;
        public const int JamLoss = 6, Spill = 9;    // worth of ore that is blown out by a charge, or runs out of an open hatch
        public const float HatchEvery = 22f;        // from being burnt open to being worth burning again
    }
}
