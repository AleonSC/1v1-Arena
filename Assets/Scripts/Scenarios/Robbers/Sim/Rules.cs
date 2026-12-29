namespace Robbers.Sim
{
    /// <summary>Every number of Robbers and Robbers worth turning. Metres, seconds, degrees and dollars.</summary>
    public static class Rules
    {
        /// <summary>The game goes in steps of this long.</summary>
        public const float Frame = 1f / 60f;

        // The night
        /// <summary>Until the owner comes home. What isn't in your car by then is lost.</summary>
        public const float Seconds = 240f;
        /// <summary>From here on everybody is told to hurry.</summary>
        public const float HurryLeft = 45f;

        // Thieves
        public const float Body = 0.28f;
        /// <summary>On tiptoe, which nobody hears, and running, which carries this far through the house.</summary>
        public const float Tiptoe = 2.5f, Run = 4.6f, RunLoud = 3.8f;
        public const float Push = 34f;
        /// <summary>What fits into the sack, and how much slower each piece of that weight makes you.</summary>
        public const int Sack = 7;
        public const float Heavy = 0.042f;
        /// <summary>From how far you can lay a hand on something.</summary>
        public const float Reach = 1.15f;
        /// <summary>How near your car you have to come.</summary>
        public const float CarNear = 1.9f;

        // Between the two
        public const float ShoveReach = 1.15f, ShoveFor = 0.34f, ShoveAgain = 1.1f, Stumble = 0.95f, StumbleSpeed = 5.2f, ShoveLoud = 7f;
        /// <summary>Whoever was shoved or thrown out can't be shoved again for so long.</summary>
        public const float Safe = 4f;
        public const float PocketReach = 1.05f, PocketFor = 0.75f;
        /// <summary>A suit of armour that is run into: how near, how loud, and how much longer it takes to get up.</summary>
        public const float ArmourNear = 0.95f, ArmourLoud = 13f, ArmourFor = 0.55f;

        // Tricks: how many of each
        public const int Throws = 3, Phones = 2, Lights = 2, Tips = 1;
        /// <summary>Another thing to throw turns up after this long.</summary>
        public const float Refill = 24f;
        public const float ThrowFar = 9f, ThrowLoud = 9f, ThrowOwnLoud = 1.6f;
        public const float RingFor = 5f, RingLoud = 12f;
        public const float LitFor = 11f, LitLoud = 9f;

        // The vault
        /// <summary>For one pair of hands. Two take half as long.</summary>
        public const float CrackFor = 6.5f;
        /// <summary>The beams go on and off, one after the other.</summary>
        public const float BeamRound = 2.6f, BeamOn = 1.45f, BeamStep = 0.85f, BeamWide = 0.13f;
        public const float AlarmFor = 7f;

        // Guards
        public const int Guards = 4;
        /// <summary>The first one sleeps in the hall, and hears only this much of what the others do.</summary>
        public const float SleepEar = 0.42f;
        public const float Stroll = 1.35f, Hasten = 2.6f, Chase = 3.9f;
        /// <summary>How far a torch reaches, and half of how wide it is.</summary>
        public const float Torch = 5.2f, TorchHalf = 24f;
        /// <summary>In a room with the light on they see everything in front of them.</summary>
        public const float LitFar = 12f, LitHalf = 75f;
        /// <summary>How long it takes until they are sure: right in front of them, and at the end of the light.</summary>
        public const float SureNear = 0.35f, SureFar = 1.25f;
        public const float Forget = 0.32f;
        /// <summary>This long after they last saw somebody they give up.</summary>
        public const float Lose = 1.6f;
        /// <summary>He has to catch his breath first: so long after he has spotted somebody he only gasps.</summary>
        public const float Gasp = 0.45f;
        public const float Look = 2.8f;
        /// <summary>After looking about for nothing they go on with their round, and for so long don't turn back for a mere glimpse. Without it they never leave a door somebody waits behind.</summary>
        public const float Bored = 8f;
        public const float CatchNear = 0.72f;

        // Being thrown out
        public const float HeldFor = 1.1f, FlyFor = 0.95f, DizzyFor = 0.85f;
    }
}
