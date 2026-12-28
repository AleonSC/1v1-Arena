namespace Belt.Sim
{
    /// <summary>Every number of Mixed Signals that is worth changing. Metres, seconds.</summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;
        public const float Seconds = 150f;

        // The belt. It gets a little faster, never hectic
        public const float Slow = 0.38f, Fast = 0.52f;
        /// <summary>Between two things on it.</summary>
        public const float Apart = 1.0f;
        /// <summary>How close together they may end up.</summary>
        public const float Tight = 0.46f;

        /// <summary>How often a sign gets another word, how long before that they say so, and until when before the end it still happens.</summary>
        public const float SignEvery = 37f, SignWarns = 4f;

        // What comes along: so much of it is plainly trash, so much looks fine until you turn it over
        public const float Plain = 0.13f, Sly = 0.16f;
        /// <summary>What is broken underneath wobbles. So do this many of the good things.</summary>
        public const float Decoys = 0.12f;
        /// <summary>How many of the broken ones come with the bad side up.</summary>
        public const float Honest = 0.2f;

        // Sabotage
        /// <summary>So many right in a row, and you get a tool. You can hold this many.</summary>
        public const int Row = 5, Holds = 2;
        public const float ThrowEvery = 4f, ThrowTakes = 0.8f;
        public const int Wraps = 5;
        public const float ReverseFor = 4f, ReverseSpeed = 0.55f;

        // Hands
        public const float Reach = 0.62f, TurnTakes = 0.28f, DropTakes = 0.24f;

        // The end: how long each of the four boxes takes, and the total after them
        public const float BoxTakes = 2.7f, TotalTakes = 4.5f, StopTakes = 1.4f;
    }

    /// <summary>Where everything is on a station, seen from who stands at it: x to the right, z away from them.</summary>
    public static class Place
    {
        /// <summary>The mouth it all comes out of, and where the belt ends.</summary>
        public const float Mouth = 2.35f, End = -1.75f, Half = 0.48f;
        public const float Top = 0.06f;
        /// <summary>Where the four ways out are: three belts and, the last one, the trash.</summary>
        public const float SideX = 1.18f, FarZ = 1.25f, NearZ = -0.55f, Between = 0.38f, Edge = 0.66f, Gone = 2.45f;
        public const int Trash = 3, Outs = 4, Signs = 3;
        /// <summary>From the middle of the hall to the middle of a station.</summary>
        public const float Station = 3.15f;

        public static float OutX(int k) => k < 2 ? -SideX : SideX;
        public static float OutZ(int k) => k == 0 || k == 2 ? FarZ : NearZ;
        /// <summary>Which way out this spot belongs to, or -1 for the belt.</summary>
        public static int At(float x, float z) => System.Math.Abs(x) < Edge ? -1 : (x < 0f ? 0 : 2) + (z > Between ? 0 : 1);
        public static float Middle(int player) => player == 0 ? -Station : Station;
    }
}
