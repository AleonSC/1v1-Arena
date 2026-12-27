namespace Foam.Sim
{
    /// <summary>Every number of Sold Separately worth turning. Metres (for kids 1.3 of them high), seconds and degrees.</summary>
    public static class Rules
    {
        /// <summary>The game goes in steps of this long.</summary>
        public const float Frame = 1f / 60f;

        // The match
        /// <summary>Turns with the blaster for each of them, and darts in a turn.</summary>
        public const int Turns = 5, Darts = 10;
        /// <summary>Level after those: again and again one more turn each, with so few darts. Still level after all of them, it's a draw.</summary>
        public const int TieTurns = 3, TieDarts = 3;
        /// <summary>How long a turn lasts at most. What hasn't been shot by then stays in the drum.</summary>
        public const float TurnFor = 12f;

        // Between two turns: the blaster flies over, and ten darts go in
        public const float TossAt = 0.35f, TossFor = 0.85f, LoadAt = 1.45f, LoadEach = 0.10f, HandFor = 2.9f;
        /// <summary>Whoever begins has it already.</summary>
        public const float FirstLoadAt = 0.35f, FirstHandFor = 1.8f;
        /// <summary>From the last dart until the next turn.</summary>
        public const float Settle = 0.9f;

        // The yard. Both stand on a mat of their own, whose middle is this far from the middle between them
        public const float Mark = 3.1f, HalfWide = 1.0f, HalfDeep = 0.75f;
        /// <summary>Where the fence stops what missed.</summary>
        public const float FenceX = 4.6f, FenceZ = 6.4f;

        // The blaster
        public const float Speed = 17f, Radius = 0.032f;
        /// <summary>As fast as anybody can click: no two darts are closer than this.</summary>
        public const float Gap = 0.11f;
        /// <summary>From the click until the dart is out, which the other one can see: when the blaster was at rest, and in the middle of a burst.</summary>
        public const float Squeeze = 0.12f, Quick = 0.03f, Rest = 0.45f;
        /// <summary>Every dart kicks it up by this much and aside by up to that, and it comes back so fast: a burst goes wide.</summary>
        public const float KickUp = 1.0f, KickAside = 1.3f, KickBack = 6.5f;
        /// <summary>It is a large toy: this fast it follows the hands, in degrees a second.</summary>
        public const float Swing = 130f;
        public const float WidestYaw = 26f, Lowest = -15f, Highest = 14f;
        /// <summary>The aim within this much of the other one's body counts as on them.</summary>
        public const float Bead = 0.10f;
        /// <summary>A dart flies straight for so long, and then sinks.</summary>
        public const float Straight = 0.55f, Gravity = 6f;

        // On their feet
        public const float Run = 1.35f, Push = 11f;
        /// <summary>How fast somebody goes who is ducking, next to a run.</summary>
        public const float Waddle = 0.5f;
        /// <summary>How long it takes to get all the way down, and up again.</summary>
        public const float DownFor = 0.13f, UpFor = 0.18f;

        // Dodging, as in Ricochet, but with a button each for leaning and for the moving ones. While planted, the body follows the stick for as long as the balance lasts
        public const float LeanSpring = 19f, Balance = 1.6f;
        /// <summary>Knees last a little longer.</summary>
        public const float Knees = 2.2f;
        /// <summary>How fast both come back, in parts of a whole one a second.</summary>
        public const float Recover = 0.85f;
        public const float DiveFor = 0.62f, DiveFar = 1.75f;
        public const float SlideFor = 0.60f, SlideFar = 1.2f;
        public const float FlipFor = 0.64f, FlipFar = 1.2f;
        public const float HopFor = 0.66f;
        /// <summary>From the end of one until the next.</summary>
        public const float Again = 0.12f;
        /// <summary>A dodge asked for this long before they can is still done, as soon as they can.</summary>
        public const float Early = 0.32f;

        /// <summary>Closer than this past a body counts as a close call.</summary>
        public const float Close = 0.13f;
        /// <summary>Time slows down for one of those at most every so often.</summary>
        public const float SlowEvery = 5f;
        /// <summary>How long a hit shows.</summary>
        public const float Sting = 0.35f;
    }
}
