namespace Siege.Sim
{
    /// <summary>What a wall, floor or brace is made of.</summary>
    public enum Stuff : byte { Timber, Stone }

    /// <summary>Everything that stands on a floor. Sent over the network as a number: only add to the end.</summary>
    public enum Kind : byte { King, Archers, Ballista, Catapult, Cannon, FirePot, Oil, Mint, Masons }

    public enum Troop : byte { Swords, Sapper, Ram }

    public enum Shot : byte { Arrow, Bolt, Boulder, Ball, Pot }

    /// <summary>How one kind of wall behaves. Forces are in the same units as weight, which is mass x 10.</summary>
    public struct Material
    {
        /// <summary>Per metre.</summary>
        public float Price, Mass;
        public float Health, BuildTime;
        /// <summary>How hard it is to stretch or squeeze a wall, and to bend it where it joins another.</summary>
        public float Stiff, Bend;
        /// <summary>The most it takes before it starts to crack: pulled, pushed and bent.</summary>
        public float MaxPull, MaxPush, MaxBend;
    }

    /// <summary>One thing you can put on a floor. Angles are in degrees above level, towards the enemy.</summary>
    public struct Spec
    {
        public int Price, Limit;
        public float Health, Mass, BuildTime, Reload;
        public Shot Shot;
        public float Speed, Low, High;
        /// <summary>The player aims and fires it.</summary>
        public bool Aimed;
    }

    public struct ShotSpec
    {
        public float Damage, Radius, Wind;
        /// <summary>Out of 1: how much of the damage is left for stone.</summary>
        public float Stone;
    }

    public struct TroopSpec
    {
        public int Price, Count;
        public float Health, Speed, Wait, WallDamage, Damage, Reach;
    }

    /// <summary>Every number to tune.</summary>
    public static class Rules
    {
        /// <summary>Building only, at the start. Then the horn sounds and anything goes.</summary>
        public const float Truce = 40f;
        public const float Length = 300f;
        /// <summary>For this long at the end, gold comes in twice as fast and weapons reload quicker.</summary>
        public const float Rush = 90f, RushReload = 1.5f;

        public const float Gravity = 10f;
        public const float StartGold = 420f, Income = 7f, MintIncome = 2.5f;
        public const int MaxTroops = 24;
        /// <summary>Paid back for tearing something down.</summary>
        public const float Refund = 0.5f;
        /// <summary>What a full repair costs, compared to the price.</summary>
        public const float MendPrice = 0.5f;
        public const float MendTime = 4f;

        public const float KingHealth = 700f;
        /// <summary>Health the king loses for every metre he falls.</summary>
        public const float KingFall = 55f;
        public const float FallBreaks = 1.2f;

        // Fire: damage a second to timber, how long it burns, and how it jumps to the next wall.
        public const float FireDamage = 9f, FireTime = 12f, SpreadEvery = 1.6f, SpreadChance = 0.3f;
        public const float GroundFireTime = 7f, GroundFireDamage = 24f, GroundFireReach = 2.4f;

        public const float ArrowRange = 27f, ArrowSpeed = 34f;
        public const float OilDamage = 110f, OilReach = 3.2f;
        public const float MasonHeals = 13f, MasonReach = 10f;
        public const float BlastDamage = 330f, BlastReach = 3.1f;

        public static readonly Material Timber = new Material
        {
            Price = 3f, Mass = 0.8f, Health = 110f, BuildTime = 0.7f,
            Stiff = 25000f, Bend = 5000f, MaxPull = 700f, MaxPush = 620f, MaxBend = 160f,
        };
        public static readonly Material Stone = new Material
        {
            Price = 7f, Mass = 3f, Health = 260f, BuildTime = 1.5f,
            Stiff = 60000f, Bend = 16000f, MaxPull = 380f, MaxPush = 2700f, MaxBend = 280f,
        };
        public static Material Of(Stuff s) => s == Stuff.Stone ? Stone : Timber;

        static readonly Spec[] specs =
        {
            new Spec { Health = KingHealth, Mass = 14f, Limit = 1 },
            new Spec { Price = 80, Health = 90f, Mass = 3f, BuildTime = 1.5f, Reload = 1.25f, Limit = 6, Shot = Shot.Arrow, Speed = ArrowSpeed },
            new Spec { Price = 130, Health = 130f, Mass = 6f, BuildTime = 2f, Reload = 4f, Limit = 6, Shot = Shot.Bolt, Speed = 50f, Low = -30f, High = 60f, Aimed = true },
            new Spec { Price = 190, Health = 170f, Mass = 10f, BuildTime = 2.5f, Reload = 6.5f, Limit = 6, Shot = Shot.Boulder, Speed = 30f, Low = 15f, High = 82f, Aimed = true },
            new Spec { Price = 320, Health = 200f, Mass = 16f, BuildTime = 3f, Reload = 8f, Limit = 4, Shot = Shot.Ball, Speed = 46f, Low = -20f, High = 50f, Aimed = true },
            new Spec { Price = 230, Health = 150f, Mass = 9f, BuildTime = 2.5f, Reload = 11f, Limit = 4, Shot = Shot.Pot, Speed = 30f, Low = 15f, High = 82f, Aimed = true },
            new Spec { Price = 100, Health = 110f, Mass = 7f, BuildTime = 1.5f, Reload = 9f, Limit = 4 },
            new Spec { Price = 150, Health = 120f, Mass = 6f, BuildTime = 2.5f, Limit = 4 },
            new Spec { Price = 120, Health = 90f, Mass = 4f, BuildTime = 1.5f, Limit = 2 },
        };
        public static Spec Of(Kind k) => specs[(int)k];

        static readonly ShotSpec[] shots =
        {
            new ShotSpec { Damage = 18f, Radius = 0f, Wind = 0.3f, Stone = 0.1f },
            new ShotSpec { Damage = 105f, Radius = 0f, Wind = 0.25f, Stone = 0.6f },
            new ShotSpec { Damage = 160f, Radius = 2.8f, Wind = 1f, Stone = 1f },
            new ShotSpec { Damage = 330f, Radius = 1f, Wind = 0.3f, Stone = 1f },
            new ShotSpec { Damage = 30f, Radius = 3.3f, Wind = 1f, Stone = 0.2f },
        };
        public static ShotSpec Of(Shot s) => shots[(int)s];

        static readonly TroopSpec[] troops =
        {
            new TroopSpec { Price = 60, Count = 3, Health = 75f, Speed = 2.9f, Wait = 5f, WallDamage = 13f, Damage = 20f, Reach = 1.5f },
            new TroopSpec { Price = 75, Count = 1, Health = 48f, Speed = 3.7f, Wait = 7f, Reach = 1.1f },
            new TroopSpec { Price = 130, Count = 1, Health = 430f, Speed = 1.8f, Wait = 14f, WallDamage = 68f, Damage = 8f, Reach = 2.4f },
        };
        public static TroopSpec Of(Troop t) => troops[(int)t];
    }
}
