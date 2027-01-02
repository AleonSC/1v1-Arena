using UnityEngine;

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
        public const float RubWear = 34f, RubBack = 10f; // for every second it takes pencil off, and back each second
        // How many seconds of rubbing that takes: to get through a line that is as short or as long as Faint and Bold, for a hole, and for every bit of a tangle
        public const float RubFaint = 0.2f, RubBold = 1.2f, RubHole = 0.5f, RubMud = 0.012f;

        // The pencil, out of 100
        public const float PenSpeed = 900f;
        public const float Lead = 0.18f, LeadBack = 28f, LeadTouch = 14f; // for every unit drawn, back each second, and for putting it on the paper at all
        public const float Longest = 300f;                                // one stroke
        public const float Faint = 50f, Bold = 200f;                      // the longer a line, the firmer it is: from here to there
        public const float SnapReach = 24f, Sharpen = 1.6f;              // touch it while it draws and the lead snaps
        public const float Clear = 55f;   // nothing can be drawn this close to the start or the corner

        // What's drawn: how long until it counts, and until it has smudged away
        public const float WallDry = 0.35f, HoleDry = 0.8f;
        public const float WallLife = 16f, HoleLife = 7f, MudLife = 9f;
        public const int Holes = 2;       // open at the same time
        public const float HoleLeast = 500f, HoleMost = 9000f; // how large a loop is still a hole
        public const float Mud = 0.35f, MudReach = 15f;

        /// <summary>Seconds of rubbing to get through a line.</summary>
        public static float Through(float firm) => Mathf.Lerp(RubFaint, RubBold, firm);
        /// <summary>And for one point of what's drawn: a runner fits through a line where five of them are gone.</summary>
        public static float Rub(Kind k, float firm) => k == Kind.Hole ? RubHole : k == Kind.Mud ? RubMud : Through(firm) / 5f;
        /// <summary>0 to 1, for a line of that length.</summary>
        public static float Firm(float length) => Mathf.InverseLerp(Faint, Bold, length);

        public static float Dry(Kind k) => k == Kind.Wall ? WallDry : k == Kind.Hole ? HoleDry : 0f;
        public static float Life(Kind k) => k == Kind.Wall ? WallLife : k == Kind.Hole ? HoleLife : MudLife;
    }
}
