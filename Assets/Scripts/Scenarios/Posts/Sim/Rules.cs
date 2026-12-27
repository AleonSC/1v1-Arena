namespace Posts.Sim
{
    /// <summary>What somebody can hit with: straight ahead, all the way round, or a foot against a shin.</summary>
    public enum Blow { Jab, Hook, Kick }

    /// <summary>What became of a blow. Air: they weren't there any more.</summary>
    public enum Went { Coming, Hit, Blocked, Wrong, Aimed, Air, Stopped }

    /// <summary>Every number of Post Haste worth turning. Metres and seconds.</summary>
    public static class Rules
    {
        /// <summary>The game goes in steps of this long.</summary>
        public const float Frame = 1f / 60f;

        // The match
        public const float Health = 100f, Seconds = 90f;
        /// <summary>Level when the time is up: this long, and whoever lands one first has won.</summary>
        public const float Overtime = 20f;
        /// <summary>How far apart they stand, and how far down the lake is.</summary>
        public const float Gap = 1.08f, Water = -2.5f;

        // Blows, in the order of Blow
        /// <summary>From the button until it lands.</summary>
        public static readonly float[] Lands = { 0.36f, 0.54f, 0.46f };
        /// <summary>From when it lands until the other hand can go, and until they can do anything at all.</summary>
        public static readonly float[] Next = { 0.10f, 0.28f, 0.28f }, Free = { 0.22f, 0.36f, 0.34f };
        /// <summary>That much later if they weren't there any more, and if the block was aimed.</summary>
        public static readonly float[] Whiff = { 0.10f, 0.22f, 0.20f };
        public const float Parried = 0.24f;
        public static readonly float[] Hurts = { 5f, 16f, 9f };
        /// <summary>How long whoever is hit can't do a thing.</summary>
        public static readonly float[] Stuns = { 0.26f, 0.46f, 0.38f };
        /// <summary>For so many steps nothing moves when it lands.</summary>
        public static readonly int[] Stops = { 3, 7, 5 };
        /// <summary>After Y or A, the next punch is a hook or a kick for this long.</summary>
        public const float Combo = 0.8f;
        /// <summary>A button pressed too early still counts for this long.</summary>
        public const float Early = 0.34f;
        /// <summary>For so long the limb that is about to hit lights up.</summary>
        public const float Flash = 0.24f;

        // Pretending
        /// <summary>A test jab starts like any other, and is taken back after this long. What it costs of the balance.</summary>
        public const float Pull = 0.26f, Testing = 0.03f;
        /// <summary>How much of a fake out it is worth to land one, to not be there, and to block: aimed, and with both arms up. 1 is a whole one.</summary>
        public static readonly float[] Landed = { 0.20f, 0.45f, 0.30f };
        public const float Dodged = 0.34f, Parry = 0.34f, Covered = 0.14f;
        /// <summary>That long before it lands is too late to make another one out of it. That much quicker the other one is.</summary>
        public const float Commit = 0.05f, Rush = 1.2f;

        // Blocking: how much of a blow comes through. Both arms up; aimed at where it comes from; aimed somewhere else
        public const float Block = 0.22f, Aimed = 0.03f, Wrong = 0.5f;
        /// <summary>How long the arms take to come up, and from where on they count.</summary>
        public const float Raise = 0.10f, Up = 0.6f;
        /// <summary>How far the stick has to be over, for a block.</summary>
        public const float Push = 0.5f;

        // Dodging: the body follows the stick on a spring, as in Ricochet
        public const float LeanSpring = 19f, Again = 0.12f;
        /// <summary>This far to a side a jab goes past, and this far down everything does that is thrown at the head.</summary>
        public const float Slip = 0.5f, Under = 0.6f;
        /// <summary>Over a kick.</summary>
        public const float HopFor = 0.48f, HopHigh = 0.34f, Over = 0.13f;
        /// <summary>Dodged with so little time to spare that it was close.</summary>
        public const float Close = 0.24f;

        // After a dodge or an aimed block the next one that lands is a counter
        public const float Edge = 0.85f, Counter = 1.5f;
        /// <summary>Kicked in the knees of somebody down there, it isn't the shin that is hit.</summary>
        public const float Crouched = 1.5f;

        // Balance, 0 to 1. Once it is all gone they stand there and wave their arms
        /// <summary>How many seconds of leaning, and of ducking, it takes.</summary>
        public const float Leaning = 1.6f, Ducking = 1.1f;
        /// <summary>How much comes back in a second.</summary>
        public const float Steady = 0.42f;
        /// <summary>What it costs to throw one, to throw one at nothing, and to be hit by one.</summary>
        public static readonly float[] Throwing = { 0.05f, 0.10f, 0.10f }, Missing = { 0.08f, 0.22f, 0.22f }, Shaken = { 0.08f, 0.22f, 0.36f };
        public const float Hopping = 0.16f, Pushed = 0.4f, Midair = 0.35f;
        public const float WobbleFor = 1.0f, Exposed = 1.25f;

        // Falling: how long they hang on to the post
        public const float HangOn = 0.62f, Gravity = 10.5f;
    }
}
