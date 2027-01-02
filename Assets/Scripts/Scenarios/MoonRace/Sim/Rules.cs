namespace Lunar.Sim
{
    /// <summary>Every number of Moon Race worth turning. Metres, seconds, degrees and kilos; fuel is in parts of a hundred. What there is to dig up is in Luna.cs.</summary>
    public static class Rules
    {
        /// <summary>The game goes in steps of this long.</summary>
        public const float Frame = 1f / 60f;

        // The race
        /// <summary>Until everything is over. Samples that aren't back home by then don't count.</summary>
        public const float Seconds = 180f;
        /// <summary>Once one of them is back, the other one has no longer than this.</summary>
        public const float LastCall = 45f;
        /// <summary>From here on everybody is told to hurry.</summary>
        public const float HurryLeft = 30f;

        // Points
        /// <summary>For the softest landing there is. A hundredth of the tank left when you're down is a point as well.</summary>
        public const int Soft = 100;
        /// <summary>Landing within the rings of your colour, and how far out each goes.</summary>
        public static readonly int[] RingPoints = { 50, 30, 10 };
        public static readonly float[] RingRadius = { 2.5f, 5.5f, 9f };
        /// <summary>Your flag is the first on the hill. You're the first one back.</summary>
        public const int Flag = 30, First = 40;

        // The lander on its way down
        public const float StartHigh = 50f, StartOff = 17f, StartSpeed = 2.6f;
        public const float Gravity = 2f;
        /// <summary>How hard the engine pushes, wide open and gently, and what that takes out of the tank in a second.</summary>
        public const float Push = 5f, Gentle = 2f, Burn = 6.4f, BurnGentle = 2.6f;
        /// <summary>How far it leans, and how fast.</summary>
        public const float Lean = 24f, LeanSpeed = 60f;
        /// <summary>Small jets: they push it a little to where it leans, and slow it down when nobody steers.</summary>
        public const float Jets = 0.8f, Brake = 0.45f;
        /// <summary>How fast it can get at all.</summary>
        public const float Fastest = 13f;
        /// <summary>From here to there a touch gets worse: falling, sliding, and out of line with the ground. Beyond Wreck it falls to pieces.</summary>
        public const float FallSoft = 0.8f, FallHard = 4.2f, SlideSoft = 0.4f, SlideHard = 3.2f, TiltSoft = 5f, TiltHard = 22f;
        public const float FallWreck = 4.6f, SlideWreck = 3.8f, TiltWreck = 25f;
        /// <summary>What a wreck costs: time to tape it up again, and fuel.</summary>
        public const float TapeUp = 5f, Leak = 15f;
        /// <summary>Climbing out and climbing in.</summary>
        public const float Out = 1.3f, In = 0.7f;

        // On foot
        public const float Body = 0.4f, Walk = 3.4f, Grip = 16f;
        /// <summary>A hop: how fast up, how fast ahead, and how much of the way can still be changed in the air.</summary>
        public const float HopUp = 2.7f, Hop = 5.4f, AirGrip = 3.5f, HopGravity = 2.8f;
        /// <summary>How much slower a full bag makes you.</summary>
        public const float Heavy = 0.3f;
        /// <summary>Kilos that go into the bag.</summary>
        public const int Bag = 20;
        /// <summary>How near something has to be, and how long it takes to dig up: so long and so much more for each kilo.</summary>
        public const float Reach = 1.6f, Dig = 0.7f, DigKilo = 0.18f;
        /// <summary>How long it takes to empty the bag into the lander.</summary>
        public const float Stow = 0.8f;
        public const float PlantFor = 1f, FlagNear = 2.2f;
        /// <summary>From how far you can climb back into your lander, and how near anybody gets to one.</summary>
        public const float Ladder = 4.6f, Wide = 2.9f;
        /// <summary>Hop into the other one and they fall over, and lose the last thing they dug up. Then they are left alone for a while.</summary>
        public const float Bump = 1.15f, DownFor = 1.4f, Safe = 5f, BumpSpeed = 3.2f;

        // And back up
        /// <summary>The upper half is lighter, but thirsty. Each kilo on board holds it back.</summary>
        public const float LiftPush = 6.5f, LiftGentle = 3f, LiftBurn = 10f, LiftBurnGentle = 4.6f, Kilo = 0.036f;
        /// <summary>There is always this much for the way home, even in an empty tank.</summary>
        public const float Reserve = 36f;
        /// <summary>What a fuel can adds to the tank once it's at the lander. It may hold more than 100 then.</summary>
        public const float Can = 25f;
        /// <summary>The hoop they have to fly through: how high it hangs, how far from the landing place, and how wide it is.</summary>
        public const float HoopHigh = 44f, HoopOff = 9f, HoopWide = 4.2f;
        /// <summary>Whoever falls down again loses the heaviest thing on board, and gets the reserve once more.</summary>
        public const float Again = 3.5f;
    }
}
