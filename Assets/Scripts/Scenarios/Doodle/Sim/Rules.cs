namespace Doodle.Sim
{
    /// <summary>Every number worth tuning in Draw the Line. Distances are on a sheet of 1000 by 640.</summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;

        // The match
        public const float Turn = 60f;    // seconds each player gets to run
        public const float Swap = 3f;     // between the two turns
        public const float Flip = 0.8f;   // pulling a finished sheet off the pile: the clock waits

        // The runner
        public const float Speed = 140f, Body = 9f;
        public const float Fall = 1f;     // seconds in a hole, and then back to the start
        public const float Exit = 46f;    // this close to the folded corner will do

        // The eraser, out of 100
        public const float RubSlow = 0.35f, RubReach = 28f;
        public const float RubDot = 5f;   // what every 5 units of pencil cost
        public const float RubHole = 40f, RubBack = 2f;

        // The pencil, out of 100
        public const float PenSpeed = 900f;
        public const float Lead = 0.22f, LeadBack = 40f, LeadLeast = 6f; // for every unit drawn, back each second, and what it takes to begin
        public const float Longest = 300f;                               // one stroke
        public const float SnapReach = 24f, Sharpen = 1.6f;              // touch it while it draws and the lead snaps
        public const float Clear = 55f;   // nothing can be drawn this close to the start or the corner

        // What's drawn: how long until it counts, and until it has smudged away
        public const float WallDry = 0.35f, HoleDry = 0.8f;
        public const float WallLife = 16f, HoleLife = 7f, MudLife = 9f;
        public const int Holes = 2;       // open at the same time
        public const float HoleLeast = 500f, HoleMost = 9000f; // how large a loop is still a hole
        public const float Mud = 0.35f, MudReach = 15f;

        public static float Dry(Kind k) => k == Kind.Wall ? WallDry : k == Kind.Hole ? HoleDry : 0f;
        public static float Life(Kind k) => k == Kind.Wall ? WallLife : k == Kind.Hole ? HoleLife : MudLife;
    }
}
