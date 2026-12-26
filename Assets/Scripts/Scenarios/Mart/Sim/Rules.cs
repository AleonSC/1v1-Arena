namespace Mart.Sim
{
    /// <summary>Every number to tune. Metres, seconds, degrees.</summary>
    public static class Rules
    {
        public const float Seconds = 180f, LastCall = 30f;

        // ---- the list
        /// <summary>How many things are on it, each from another department. No more than Goods.Departments.</summary>
        public const int Items = 10;

        // ---- taking things
        /// <summary>How near the shopper has to be to a shelf, or to something on the floor.</summary>
        public const float Reach = 1.55f, ReachFloor = 1.7f;
        /// <summary>How long a thing flies from the shelf to the cart. The next one can be taken when it's in.</summary>
        public const float Toss = 0.38f;
        /// <summary>Something that has fallen out has to lie there for a moment first, and is swept away in the end.</summary>
        public const float PickAfter = 0.6f, SweptAfter = 25f;

        // ---- the register
        /// <summary>Seconds a beep. Leave the lane, or lose something, and it starts again.</summary>
        public const float Scan = 0.18f;

        // ---- pushing the cart
        public const float Push = 3.9f, Back = 2.2f, Accel = 10f, Brake = 14f, Roll = 7f;
        public const float TurnStill = 175f, Turn = 128f, TurnQuick = 13f, Grip = 12f;

        // ---- riding it
        public const float Ride = 7.2f, RideAccel = 9f, RideTurn = 66f, RideGrip = 3.4f, RideFrom = 1.2f;
        /// <summary>Breath: how much a second of riding takes, how much comes back, and how much it takes to get on.</summary>
        public const float Tiring = 0.5f, Resting = 0.27f, Breath = 0.25f;

        // ---- crashing
        /// <summary>How fast somebody has to be run into before anything falls out, and what more speed costs.</summary>
        public const float Ram = 4.4f, RamMore = 1.15f, Shelf = 5f;
        public const int MostSpilled = 3;
        /// <summary>How long it knocks them silly, and how long nothing more falls out after that.</summary>
        public const float Silly = 0.6f, Bruised = 0.35f, Safe = 2.2f;
        public const float Bounce = 0.4f, BounceOff = 0.15f;
        /// <summary>A tower of tins comes down when it's hit this hard, and takes some of the speed.</summary>
        public const float Topple = 3.2f, ToppleCost = 0.45f;

        // ---- shapes: three circles in a row stand for the shopper and the cart. At is the handle.
        public const float ShopperAt = -0.34f, ShopperWide = 0.27f, BackAt = 0.24f, BackWide = 0.29f, FrontAt = 0.68f, FrontWide = 0.27f;
        /// <summary>Where the middle of the cart is.</summary>
        public const float CartAt = 0.46f;

        // ---- what lies on the floor
        public const float Gravity = 12f, Ball = 0.1f, Rolling = 1.5f, Bouncy = 0.4f;
        public const int MostLoose = 20;
    }
}
