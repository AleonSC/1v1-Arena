namespace Posts.Sim
{
    /// <summary>
    /// What somebody can hit with: straight ahead, all the way round, or a foot against a shin. Out of a duck, straight up; out of a
    /// hop, with all of them behind it. Both hands, that hold on, and the knee that comes after them. And a leg that is caught.
    /// </summary>
    public enum Blow { Jab, Hook, Kick, Uppercut, Superman, Grab, Knee, Catch }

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
        public static readonly float[] Lands = { 0.36f, 0.54f, 0.46f, 0.46f, 0.42f, 0.44f, 0.60f, 0.10f };
        /// <summary>From when it lands until the other hand can go, and until they can do anything at all.</summary>
        public static readonly float[] Next = { 0.10f, 0.28f, 0.28f, 0.28f, 0.40f, 0.34f, 0.30f, 0.20f }, Free = { 0.22f, 0.36f, 0.34f, 0.36f, 0.40f, 0.34f, 0.30f, 0.20f };
        /// <summary>That much later if they weren't there any more, and if the block was aimed.</summary>
        public static readonly float[] Whiff = { 0.10f, 0.22f, 0.36f, 0.26f, 0.40f, 0.26f, 0f, 0f };
        public const float Parried = 0.24f;
        public static readonly float[] Hurts = { 5f, 16f, 9f, 11f, 14f, 0f, 14f, 0f };
        /// <summary>How long whoever is hit can't do a thing.</summary>
        public static readonly float[] Stuns = { 0.26f, 0.46f, 0.38f, 0.42f, 0.50f, 0.26f, 0.46f, 0.40f };
        /// <summary>For so many steps nothing moves when it lands.</summary>
        public static readonly int[] Stops = { 3, 7, 5, 6, 8, 3, 7, 4 };
        /// <summary>After Y or A, the next punch is a hook or a kick for this long.</summary>
        public const float Combo = 0.8f;
        /// <summary>A button pressed too early still counts for this long.</summary>
        public const float Early = 0.34f;
        /// <summary>For so long the limb that is about to hit lights up.</summary>
        public const float Flash = 0.24f;

        // Three jabs in a row: one that lands makes the next one quicker. Still slow enough to get the arms up in between
        public const int Jabs = 3;
        /// <summary>That much quicker the second and the third one are, and for how long after the one before has landed.</summary>
        public const float Quick = 1.5f, Chain = 0.35f;
        /// <summary>That much later they come back from the third: then it is the other one's turn.</summary>
        public const float Winded = 0.22f;

        // Close up
        /// <summary>Both punches this close together are one button: a clinch.</summary>
        public const float Both = 0.055f;
        /// <summary>For so long somebody who is held can get out of it, and how close together their two punches have to be for that.</summary>
        public const float Break = 0.45f, Struggle = 0.16f;
        /// <summary>For so long neither of them can do a thing after that.</summary>
        public const float Shoved = 0.34f;
        /// <summary>After a kick that was blocked where it came from, a punch with the hand on that side catches the leg for this long; and so long they are off balance then.</summary>
        public const float CatchFor = 0.35f, Reels = 0.9f;
        /// <summary>So steep a dodge is a duck: a punch out of it goes up. And up to there in a hop a punch flies.</summary>
        public const float Deep = 0.75f, Aloft = 0.36f;

        // Pretending
        /// <summary>A test jab starts like any other, and is taken back after this long.</summary>
        public const float Pull = 0.26f;
        /// <summary>How much of a fake out it is worth to land one, to not be there, and to block: aimed, and with both arms up. 1 is a whole one.</summary>
        public static readonly float[] Landed = { 0.20f, 0.45f, 0.30f, 0.35f, 0.45f, 0f, 0.35f, 0.15f };
        public const float Dodged = 0.34f, Parry = 0.34f, Covered = 0.14f;
        /// <summary>That long before it lands is too late to make another one out of it. That much quicker the other one is.</summary>
        public const float Commit = 0.05f, Rush = 1.2f;

        // Blocking: how much of a blow comes through. Both arms up; aimed at where it comes from; aimed somewhere else
        public const float Block = 0.22f, Aimed = 0.03f, Wrong = 0.5f;
        /// <summary>How long the arms take to come up, and from where on they count.</summary>
        public const float Raise = 0.10f, Up = 0.6f;
        /// <summary>How far the stick has to be over, for a block.</summary>
        public const float Push = 0.5f;

        // Dodging: the body goes where the stick is, on a spring, and stays there as long as it is held. No need for a limit: a hook
        // gets whoever leans, and a kick whoever leans or ducks, or has the wrong foot up
        /// <summary>How long even the shortest flick keeps them out of the way, and how long after a dodge until the next one.</summary>
        public const float DodgeFor = 0.25f, Again = 0.12f;
        /// <summary>How far the stick has to be over.</summary>
        public const float Flick = 0.35f;
        public const float LeanSpring = 19f;
        /// <summary>This far to a side a jab goes past, and this far down everything does that is thrown at the head.</summary>
        public const float Slip = 0.5f, Under = 0.6f;
        /// <summary>Over a kick.</summary>
        public const float HopFor = 0.48f, HopHigh = 0.34f, Over = 0.13f;
        /// <summary>Up is a hop as long as the stick is no further to a side than this; and from this far up on, to a side, the foot on the other side goes up. Eight ways, all about as wide.</summary>
        public const float Straight = 0.42f, Rising = 0.42f;
        /// <summary>One foot: how long it takes to go up, and to come down again, and from how far up on a kick goes past under it.</summary>
        public const float Lift = 0.10f, Lower = 0.12f, Lifted = 0.6f;
        /// <summary>Nobody pushes two keys at the same moment: a hop this young still turns into a foot. And a foot has to be so far down again before a hop.</summary>
        public const float Slack = 0.055f, Down = 0.5f;
        /// <summary>Dodged with so little time to spare that it was close.</summary>
        public const float Close = 0.24f;

        // After a dodge or an aimed block the next one that lands is a counter
        public const float Edge = 0.85f, Counter = 1.5f;
        /// <summary>Somebody down there gets a kick in the face, and an uppercut with all there is behind it.</summary>
        public const float Crouched = 1.5f;

        // Falling: how long they hang on to the post
        public const float HangOn = 0.62f, Gravity = 10.5f;
    }
}
