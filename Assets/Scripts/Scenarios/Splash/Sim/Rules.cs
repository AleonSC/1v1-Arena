namespace Splash.Sim
{
    /// <summary>
    /// Every number of the fight. Lengths are in the units it is drawn in: a fighter stands about 430 tall, and 1280 fit on the screen.
    /// Up is negative, as on paper. Times are in steps, 60 a second.
    /// </summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;
        public const int Seconds = 75;

        // ---- the place
        public const float Wall = 1000f;      // from the middle
        public const float Apart = 1120f;     // the farthest two can be from each other: more doesn't fit on the page
        public const float Start = 230f;      // from the middle, at the start
        public const float Body = 150f;       // closer than this they push each other
        public const float Tall = 390f;

        // ---- getting about
        public const float Walk = 7f, WalkBack = 5.4f;
        public const float JumpUp = 23f, JumpAlong = 8.5f, Fall = 1.08f;
        public const int DashFor = 14, BackFor = 17, DashRest = 9;
        public const float DashBy = 330f, BackBy = 250f;
        public const int DashInto = 5;        // from here on a dash turns into a move
        public const int BackSafe = 8;        // nothing touches them that long

        // ---- health, guard, meter
        public const float Health = 1200f;
        public const float Guard = 100f, GuardBack = 0.4f;
        public const int GuardWait = 45;      // steps without a blow before the guard mends
        public const int BrokenFor = 62;
        public const int Sharp = 6;           // guard raised this shortly before a blow: it costs nothing, and throws them off
        public const float Bar = 100f, Bars = 3f, FirstBars = 1f;
        public const float Gain = 0.3f, GainHurt = 0.36f; // of the meter for every point of damage
        public const float VanishCost = Bar, SplashCost = Bar * Bars;

        // ---- blows
        public const int Early = 9;           // a button pressed this long before it can do anything still counts
        public const float Weaker = 0.93f, Weakest = 0.4f; // every further blow of a combo does less
        public const int DownFor = 34, RiseFor = 16;

        // Recovery: whoever is thrown into the air catches themselves with any button, once this long has passed since the blow. That
        // leaves just enough time for the move that goes on from it, and no more
        public const int AfterRiser = 36, AfterSlam = 20, AfterBlow = 26;
        public const int RecoverFor = 16, RecoverSafe = 13; // how long they turn over, and how long nothing touches them
        public const float RecoverUp = 11f, RecoverAlong = 9f;

        // Hail: a flurry for as long as the button is pressed, and a straight to end it
        public const int HailFirst = 8, HailEvery = 5, HailLeast = 3, HailMost = 8, HailRest = 15, HailLast = 11, HailEnd = 30;
        public const float HailReach = 345f, HailNear = 285f, HailRun = 170f, HailHurts = 13f, HailLastHurts = 62f;
        // Crescent: slow, long, and hard on a guard
        public const int CrescentAt = 15, CrescentFor = 3, CrescentEnd = 38;
        public const float CrescentReach = 350f, CrescentNear = 240f, CrescentRun = 190f, CrescentHurts = 95f;
        // Riser: nothing touches it on the way up, and everybody sees it come down
        public const int RiserAt = 12, RiserFor = 6, RiserSafe = 14, RiserRest = 20;
        public const float RiserReach = 250f, RiserNear = 125f, RiserRun = 150f, RiserHurts = 90f, RiserUp = 17f, RiserFall = 0.85f;
        // Vanish: gone, and then behind them
        public const int VanishGone = 5, VanishBack = 24, VanishAt = 32, VanishFor = 4, VanishRest = 18;
        public const float VanishReach = 270f, VanishHurts = 115f;
        // Splash: the whole page
        public const int SplashCut = 12, SplashHolds = 66, SplashAt = 16, SplashFor = 4, SplashEnd = 66;
        public const float SplashReach = 1700f, SplashHurts = 300f;
        // Drop: the kick out of a jump
        public const int DropAt = 8, DropRest = 11;
        public const float DropReach = 250f, DropHurts = 80f;
    }
}
