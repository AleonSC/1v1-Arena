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
        public const float TurnFor = 30f;

        // Between two turns: the blaster flies over, and ten darts go in
        public const float TossAt = 0.35f, TossFor = 0.85f, LoadAt = 1.45f, LoadEach = 0.10f, HandFor = 2.9f;
        /// <summary>Whoever begins has it already.</summary>
        public const float FirstLoadAt = 0.35f, FirstHandFor = 1.8f;
        /// <summary>From the last dart until the next turn.</summary>
        public const float Settle = 0.9f;

        // The yard. Both stand on a mat of their own, whose middle is this far from the middle between them
        public const float Mark = 3.1f, HalfWide = 1.35f, HalfDeep = 0.75f;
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

        // Toys to shoot for a power-up. One at a time stands near the other one, and stays until it is hit or the turn is over
        /// <summary>From the start of a turn until the first, and from one that was hit until the next.</summary>
        public const float ToyAfter = 1.0f, ToyAgain = 1.5f;
        /// <summary>How far from its middle a dart still gets it.</summary>
        public const float ToySize = 0.24f;
        /// <summary>Where they may stand: to the right of whoever shoots, up, and beyond the middle of the yard. Never in front of the other one's mat.</summary>
        public static readonly UnityEngine.Vector3[] ToySpots =
        {
            new UnityEngine.Vector3(-1.75f, 0.55f, 1.7f), new UnityEngine.Vector3(1.75f, 0.55f, 1.7f), new UnityEngine.Vector3(-2.25f, 1.35f, 3.2f),
            new UnityEngine.Vector3(2.25f, 1.35f, 3.2f), new UnityEngine.Vector3(-1.85f, 1.85f, 2.4f), new UnityEngine.Vector3(1.85f, 1.85f, 2.4f),
        };
        /// <summary>Triple Shot: so many clicks shoot three darts, the outer two this many degrees aside.</summary>
        public const int FanShots = 3;
        public const float FanWide = 5f;
        /// <summary>Extra Ammo: so many darts and seconds more.</summary>
        public const int MoreDarts = 4;
        public const float MoreTime = 4f;
        /// <summary>Double Points: what the next hit counts.</summary>
        public const int DoubleHit = 2;
        /// <summary>Sprinkler: how long their mat is wet, how little their feet hold on it (next to Push), and how much faster they slide.</summary>
        public const float WetFor = 4f, WetPush = 1.8f, WetRun = 1.2f;
        /// <summary>Trash Can Lid: so many can be saved up.</summary>
        public const int MostLids = 3;

        // On their feet
        public const float Run = 1.35f, Push = 11f;
        /// <summary>How fast somebody goes who is ducking, next to a run.</summary>
        public const float Waddle = 0.5f;
        /// <summary>How long it takes to get all the way down, and up again.</summary>
        public const float DownFor = 0.13f, UpFor = 0.18f;

        // Dodging, as in Ricochet, but with a button each for leaning and for the moving ones. While planted, the body follows the stick
        public const float LeanSpring = 19f;
        public const float DiveFor = 0.62f, DiveFar = 1.75f;
        /// <summary>With less room than this to the edge of the mat they can't dive that way.</summary>
        public const float DiveRoom = 0.95f;
        public const float SlideFor = 0.60f, SlideFar = 1.2f;
        /// <summary>Down while they go to one side: they slide on that way, if there is this much of the mat left.</summary>
        public const float SkidFor = 0.50f, SkidFar = 1.05f, SkidRoom = 0.45f;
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
        /// <summary>How long their arms go on after the throw, and how long they take to bring the blaster down when they've caught it.</summary>
        public const float FlungFor = 0.42f, CaughtFor = 0.34f;
    }
}
