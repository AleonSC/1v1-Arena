namespace Ends.Sim
{
    /// <summary>Every number of Loose Ends that is worth changing. Metres, seconds, degrees.</summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;
        public const float Seconds = 180f;

        // ---- floating about
        public const float Size = 0.32f;        // how much room a player needs all round
        public const float Pull = 9f, Drift = 2.4f; // how hard you speed up with a wall at hand, and in the middle of a room
        public const float Fast = 2.9f;         // as fast as pulling yourself along gets
        public const float Kick = 3.3f, KickMost = 5.2f, KickIn = 0.6f; // a push off the wall, the most it ever adds up to, and until the next one
        public const float Tap = 0.28f;         // shorter than this is a push, longer is holding on
        public const float Air = 0.35f;         // how quickly you slow down by yourself
        public const float Steepest = 86f;

        // ---- hands
        public const float Reach = 1.75f;       // from the eye to the thing
        public const float Lose = 2.1f, Off = 38f; // work goes on until it's this far away, or this far out of sight
        public const float Quick = 0.22f;       // a shorter click takes a thing out, a longer one starts on the strap
        public static readonly float[] Strap = { 2.4f, 2.0f, 3.2f };   // to strap down an item, a plug, a bag
        public static readonly float[] Undo = { 6.0f, 5.0f, 7.5f };    // to undo each of the rival's straps
        public const float UndoOwn = 0.8f;
        public const int Straps = 3;            // every time a job changes hands it gets one more, up to this many
        public const float Alarm = 0.9f;        // the owner hears of it after this long
        public static readonly float[] Throw = { 6.5f, 3.5f, 3.6f };
        public static readonly float[] Recoil = { 0.7f, 0.2f, 2.0f };
        public static readonly float[] Bulk = { 0.12f, 0.07f, 0.33f }; // how big they are
        public static readonly float[] Seat = { 0.11f, 0.07f, 0f };    // how far off the wall their middle is, once in place
        public const float Lag = 0.6f;          // with a bag: how much of your strength is left
        public const float Cord = 2.5f;         // how long a cable is

        // ---- getting in each other's way
        public const float Hurts = 2.4f;        // a thing has to be this fast to knock somebody off their work
        public const float Rams = 2.5f;         // and somebody themselves this
        public const float Shove = 3.4f, ShoveReach = 1.3f, ShoveIn = 1.2f; // with an empty hand: how hard, how far off, and how often
        public static readonly float[] Dazes = { 0.6f, 0.3f, 1.2f };
        public const float RamDazes = 0.5f, ShoveDazes = 0.45f, SlamDazes = 0.9f, Peace = 1.2f; // and for this long after nothing does

        // ---- the engines
        public static readonly float[] Burns = { 45f, 90f, 135f };
        public const float Warn = 6f, BurnFor = 2.4f, Thrust = 6.5f, Slam = 3.4f; // hitting the end wall faster than Slam hurts

        // ---- the inspection
        public const float Before = 2.0f, Room = 1.2f, All = 11.5f, Most = 0.8f, Last = 0.8f, After = 3.4f; // time's up; on to the next room; all jobs together; the most for one; how much longer the last takes; the verdict
    }
}
