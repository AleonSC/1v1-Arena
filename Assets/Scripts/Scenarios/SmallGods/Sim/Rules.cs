namespace Gods.Sim
{
    /// <summary>Every number of Small Gods that is worth changing. Metres, seconds, degrees.</summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;
        public const float Seconds = 240f;

        // ---- the weather. A lot's Wet goes from -1 (dust) to 1 (a swamp), and 0 is best
        public const float Green = 0.40f, Harsh = 0.82f; // people do well up to the one, and die from the other on
        public const float Drift = 0.026f;      // how fast a lot dries out or gets soggy by itself, a second
        public const float Sun = 1.05f, Rain = 1.05f; // and how fast you change that
        public const float Wide = 36f, Core = 10f; // how far round what you point at that reaches: up to there, and at full strength
        public const float Melt = 1.1f, Thaw = 0.022f, Flood = 0.3f; // ice, a second: in your sun, and by itself; and how wet it leaves everything

        // ---- people
        public static readonly float[] Room = { 2f, 3f, 4f, 5f }; // how many fit on a lot, age by age
        public const float Birth = 0.13f, Death = 0.17f, Cold = 0.05f; // a second
        public const float Pioneers = 0.8f;     // how many move on to the next lot
        public const float Restless = 1.0f;     // how often they think of it
        public const float Lazy = 0.35f;        // how much people get done where it isn't green
        public const float Again = 4f;          // when all are gone, somebody climbs out of the sea after this long

        // ---- what comes of it
        public const float Toil = 0.034f;       // how far the planet gets on: a second, for each of them at work
        public static readonly float[] Ages = { 0f, 12f, 36f, 68f }; // huts, houses, chimneys, the rocket. 100: it's ready
        public const float Pray = 0.040f, Alone = 0.55f; // faith a second, for each of them; and what you get anyway
        public const float Start = 12f;         // faith at the beginning

        // ---- miracles: what they cost, and how long they take
        public const float MeteorCosts = 14f, IceCosts = 24f, BadCosts = 32f, GoodCosts = 30f;
        public const float Breath = 0.9f, Whisper = 1.1f, Rest = 0.45f; // blowing, whispering, and until the next one
        public const float Flight = 2.7f, Return = 0.82f, Quickest = 1.1f; // how long a meteor is on its way; every time it's caught and thrown back that gets shorter, but not below this
        public const float Catch = 5.5f, CatchFrom = 0.25f; // how well you have to aim to catch it, and from how far on
        public const float Smash = 0.85f, Shock = 0.4f, Scorch = 0.9f, Scar = 8f; // who dies where it hits and next to it, how dry it gets, and how long nothing grows there
        public const float Loss = 0.8f;         // and how far each of them sets the planet back
        public const float Topple = 10f;        // what it costs them if it hits the rocket
        public const float Ice = 1f, IceNear = 0.65f, Frozen = 0.25f; // how much there is where you blow and next to it, and from how much on everything stands still
        public const float Bad = 13f, Immune = 18f, Catching = 4f; // a bad idea: how long they have it, how long not again, and how often it's passed on
        public const float Good = 2.5f;           // how far a good idea gets them on

        // ---- the rocket
        public const float Count = 7f, Aborted = 92f, Despair = 8f; // the countdown; back to there if it's hit during that; and the faith the other god gets when it starts
        public const float Stands = 0.27f, RocketWide = 1.7f; // where its middle is, from the planet's, and how well you have to aim at it
        public const float Lean = 15f;          // meanwhile the planet turns until the rocket stands on top, leaning over to the other god by this much
        public const float Finale = 7.5f;       // from the launch, or time up, to the result

        // ---- a god's own body
        public const float Turn = 125f, Heavy = 5f, Day = 4f; // how fast you spin your planet, how soon it gets there, and how fast it goes by itself
        public const float Widest = 75f, Up = 30f, Down = 62f; // how far you can turn your head
    }
}
