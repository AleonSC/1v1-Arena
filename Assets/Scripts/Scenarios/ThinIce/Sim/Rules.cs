namespace Skate.Sim
{
    /// <summary>Every number that decides how Thin Ice plays. Metres, seconds, and metres a second.</summary>
    public static class Rules
    {
        public const int StepsPerSecond = 120;
        public const float Dt = 1f / StepsPerSecond;
        public const float TimeLimit = 150f;

        // ---- The rhythm
        /// <summary>From one push to the next: standing still, and at top speed. The beat quickens in between.</summary>
        public const float SlowBeat = 0.64f, FastBeat = 0.42f;
        /// <summary>How much quicker the beat is in a bend, where feet cross over: 0.24 = by a quarter.</summary>
        public const float BendBeat = 0.24f;
        /// <summary>How far off the beat a push may be, either way, and still count as perfect or good.</summary>
        public const float Perfect = 0.055f, Good = 0.12f;
        /// <summary>After this many beats without a push the rhythm is forgotten, and either foot will do.</summary>
        public const float Forget = 2.2f;

        /// <summary>What a push is worth. A perfect one is 1; one that comes too soon is worth less the sooner it is.</summary>
        public const float GoodWorth = 0.84f, LateWorth = 0.6f, SoonWorth = 0.3f, StartWorth = 0.9f;
        /// <summary>Perfect pushes in a row make every push stronger: by this much each, up to so many.</summary>
        public const float FlowWorth = 0.02f;
        public const int MostFlow = 8;
        /// <summary>What a push off the beat costs of that.</summary>
        public const int SlipCosts = 3;

        // ---- The burst: with a full streak, both feet at once
        /// <summary>How far apart the two pushes may be. One that would be a slip waits this long for the other foot before it counts as one.</summary>
        public const float Together = 0.09f;
        /// <summary>How long it lasts, how much harder it drives all that time, and how long they catch their breath after it: until then no new streak begins.</summary>
        public const float BurstTime = 1.4f, BurstDrive = 3.8f, Breath = 2.4f;
        /// <summary>How much of a bend's throw a good push still holds meanwhile (see Held): best kept for a straight.</summary>
        public const float BurstHeld = 0.35f;

        // ---- Speed
        /// <summary>How hard a perfect push drives, and what holds a skater back: always, and more the faster they go.</summary>
        public const float Drive = 3.3f, Scrape = 0.16f, Wind = 0.0136f;
        /// <summary>About as fast as anybody gets.</summary>
        public const float Top = 16.5f;
        /// <summary>How much less wind there is right behind the rival, and how far back and to the side that reaches.</summary>
        public const float Shelter = 0.24f, ShelterFar = 8f, ShelterWide = 0.9f;
        /// <summary>Whoever is behind pushes a little harder: so much more for every metre past the first few, up to a limit.</summary>
        public const float ChaseEach = 0.002f, ChaseMost = 0.07f, ChaseFrom = 6f;

        // ---- Across the ice
        /// <summary>From the middle of the canal to its banks, and how much room a skater takes.</summary>
        public const float Half = 5f, Body = 0.36f;
        public const float SteerSlow = 1.5f, SteerFast = 3.6f, SteerGrip = 6.5f;
        /// <summary>How hard a bend throws a skater outwards, and how much of that a good push holds.</summary>
        public const float Throw = 0.17f, Held = 0.8f;
        /// <summary>What the snow along the banks costs, a second.</summary>
        public const float Snow = 7f;

        // ---- Mishaps
        /// <summary>The wrong foot: what is left of the speed, and how long it takes to find your feet.</summary>
        public const float WrongKeeps = 0.86f, WrongTime = 0.32f;
        /// <summary>The same for a foot through thin ice, and how long after that nothing else can happen.</summary>
        public const float CrackKeeps = 0.6f, CrackTime = 0.6f, SafeTime = 1.3f;
        /// <summary>How close two skaters have to be to touch: along the ice, and across it.</summary>
        public const float TouchLong = 0.8f, TouchWide = 0.66f, QueueLong = 1.35f, QueueWide = 0.5f;
        public const float Shove = 3.4f, ShoveAgain = 0.45f;
    }
}
