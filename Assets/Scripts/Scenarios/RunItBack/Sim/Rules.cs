namespace Tapes.Sim
{
    /// <summary>Every number of Run It Back worth turning. Metres, seconds, and degrees where nothing else is said.</summary>
    public static class Rules
    {
        /// <summary>The game goes in steps of this long.</summary>
        public const float Frame = 1f / 60f;

        // The match
        /// <summary>Spell it and you've lost.</summary>
        public const string Word = "VHS";
        /// <summary>The longest a tape can be, and with fewer moves on it, it doesn't count.</summary>
        public const float Tape = 14f;
        public const int Fewest = 3;
        /// <summary>How much of a tape you have to match, in percent, to stay clean.</summary>
        public const int Pass = 60;
        /// <summary>After so many tapes, whoever has fewer letters wins. Level: the next two decide.</summary>
        public const int Tapes = 10;
        /// <summary>How far the ghost is ahead of you.</summary>
        public const float Lead = 0.6f;
        /// <summary>The 3, 2, 1 before a tape, the rewinding before a copy, and what is still seen after one.</summary>
        public const float Ready = 2.3f, Rewind = 0.8f, After = 1.2f;
        /// <summary>How long the score of a copy stays up at least, and at most.</summary>
        public const float Card = 0.9f, CardLong = 7f;
        /// <summary>Whoever waits for the computer to finish can hurry it up so much.</summary>
        public const int Faster = 3;

        // On their feet
        public const float Run = 7.2f, Accel = 42f, Brake = 34f, AirAccel = 13f;
        /// <summary>How wide they are to each side, and how tall.</summary>
        public const float Half = 0.3f, Tall = 1.7f;
        /// <summary>This high they just step up.</summary>
        public const float Step = 0.4f;

        // Jumping. Let go early and you go up at no more than CutShort.
        public const float Gravity = 20f, Jump = 7.2f, CutShort = 2.4f;
        /// <summary>A jump still counts so long after the edge, and so long before the ground.</summary>
        public const float Coyote = 0.12f, Buffer = 0.14f;

        // Along a wall
        public const float WallTime = 1.15f, WallSpeed = 7.4f, WallFall = 4.6f;
        public const float KickOut = 5.6f, KickUp = 6.6f;

        // Up a wall
        public const float UpSpeed = 7.3f, UpFall = 12.5f, UpTime = 0.56f;
        /// <summary>How high above their feet they can still get hold of an edge.</summary>
        public const float Reach = 1.95f;

        /// <summary>What they vault over: no higher and no deeper than this.</summary>
        public const float VaultHigh = 1.2f, VaultDeep = 1.8f;

        public const float Slide = 9f, SlideTime = 0.75f, SlideHeight = 0.8f;

        /// <summary>How long a flip takes, and how much of it has to be done by the time they land.</summary>
        public const float FlipTime = 0.58f, FlipDone = 0.78f;

        /// <summary>How long a roll takes, how early it can be asked for, and from what speed on a landing needs one.</summary>
        public const float RollFor = 0.5f, RollEarly = 0.4f, RollFrom = 8f, HardFall = 12.2f;
        public const float BailTime = 1.1f;

        // How close a copy is. Metres from where the move was, and seconds off.
        public const float NearPerfect = 1.3f, NearGood = 2.2f, NearAny = 3.4f;
        public const float TimePerfect = 0.55f, TimeGood = 1.2f;
        /// <summary>What a move is worth, by Grade, and how much of a copy's score is the moves. The rest is how close they stayed to the line.</summary>
        public static readonly int[] Points = { 0, 100, 75, 45, 0 };
        public const float Moves = 0.8f;

        // Whoever films: how far away they stay, how wide they see, and how far from the middle the other one is still in the picture (0 to 1, across and up)
        public const float Away = 4.7f, Wide = 74f, InX = 0.46f, InY = 0.56f;

        /// <summary>How often the computer misses a move, on a new, a worn and a wrecked tape.</summary>
        public static readonly float[] Miss = { 0.13f, 0.22f, 0.32f };
        /// <summary>And how much harder or easier each kind is for it, by Kind.</summary>
        public static readonly float[] Trouble = { 1f, 0.6f, 0.7f, 0.5f, 0.8f, 0.9f, 1.1f, 1f, 1.3f, 1f, 1.2f, 1.3f, 1.5f };
    }
}
