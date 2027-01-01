namespace Beach.Sim
{
    /// <summary>Every number of Wish You Were Here worth turning. Metres, seconds, degrees and litres. What there is to carry water in is in Shore.cs.</summary>
    public static class Rules
    {
        /// <summary>The game goes in steps of this long.</summary>
        public const float Frame = 1f / 60f;

        // The afternoon
        /// <summary>Until the sun is down. What isn't in a tank by then doesn't count.</summary>
        public const float Seconds = 150f;
        /// <summary>From here on everybody is told to hurry.</summary>
        public const float HurryLeft = 30f;
        /// <summary>What goes into a tank. Whoever fills it to the brim has won at once.</summary>
        public const float Tank = 300f;

        // The two
        public const float Body = 0.32f;
        /// <summary>Walking spills next to nothing. Sprinting does.</summary>
        public const float Walk = 2.7f, Run = 6.2f;
        public const float Push = 30f;
        /// <summary>How much slower something full makes you than the same thing empty, and wading makes anybody.</summary>
        public const float Heavy = 0.22f, Wade = 0.82f;
        /// <summary>How much of what's in it goes over the edge in a second, for something that sloshes as much as a bucket.</summary>
        public const float SpillWalk = 0.012f, SpillRun = 0.15f;
        /// <summary>From how far you can pick something up, and how near the tank you have to come to pour.</summary>
        public const float Reach = 1.15f, TankNear = 1.95f;
        /// <summary>Litres a second into the tank.</summary>
        public const float Pour = 10f;
        /// <summary>How far from the water's edge it is deep enough to fill something.</summary>
        public const float Deep = 0.45f;
        /// <summary>How fast you can still move while you fill or pour.</summary>
        public const float Busy = 0.3f;

        // The paddle
        public const float SwingReach = 1.55f, SwingFor = 0.36f, SwingAgain = 1.0f;
        /// <summary>What part of their water it knocks out, and what part of your own goes with it if you swing with your hands full.</summary>
        public const float Knock = 0.5f, KnockOwn = 0.12f;
        public const float Stumble = 0.8f, StumbleSpeed = 5f;
        /// <summary>Whoever was hit or told off can't be hit again for so long.</summary>
        public const float Safe = 3f;

        // Holes
        /// <summary>How many things each of the two can puncture in a game. A hole stays for good.</summary>
        public const int Pokes = 3;
        /// <summary>What part of what's in it runs out of a hole in a second, except while it is held in the sea or poured out.</summary>
        public const float Leak = 0.16f;
        /// <summary>How long it takes to jab at something, or at the pelican, and how long until the next time.</summary>
        public const float PokeFor = 0.32f, PokeAgain = 0.5f;

        // The pelican
        /// <summary>Half of how much of the shore it sees at a time, and how fast its look moves along it.</summary>
        public const float GazeHalf = 1.8f, GazeSpeed = 3.4f;
        /// <summary>How long it looks at one spot, and how long it nods off for.</summary>
        public const float RestLeast = 1.1f, RestMost = 2.8f, DozeLeast = 3.5f, DozeMost = 6f;
        /// <summary>One look in so many is a nap.</summary>
        public const int DozeOne = 5;
        /// <summary>From how far somebody can wake it (the foot of its tower is 1.17 away from whoever leans against it), and how long it then looks for the other one, and how fast.</summary>
        public const float WakeNear = 1.55f, WokeFor = 4f, WokeSpeed = 4.2f;
        /// <summary>It has to look twice: so long until it is sure of what it sees, and how fast it forgets.</summary>
        public const float Sure = 0.6f, Forget = 0.8f;
        /// <summary>How long you stand there and are told off. All of the water is gone.</summary>
        public const float ToldFor = 1.3f;
    }
}
