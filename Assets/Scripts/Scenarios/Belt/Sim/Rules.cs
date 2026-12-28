namespace Belt.Sim
{
    /// <summary>Every number of Mixed Signals that is worth changing. Metres, seconds.</summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;
        public const float Seconds = 150f;

        // The belt. It gets a little faster, never hectic
        public const float Slow = 0.26f, Fast = 0.36f;
        /// <summary>Between two things on it.</summary>
        public const float Apart = 0.66f;
        /// <summary>How close together they may end up.</summary>
        public const float Tight = 0.33f;

        /// <summary>How often two labels trade places, how long before that they say so.</summary>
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
        public const float ReverseFor = 4f, ReverseSpeed = 0.40f;

        // Hands
        public const float Reach = 0.34f, TurnTakes = 0.28f, DropTakes = 0.26f;

        // The end: how long each of the boxes takes, and the total after them
        public const float BoxTakes = 2.4f, TotalTakes = 4.5f, StopTakes = 1.4f;
    }

    /// <summary>
    /// Where everything is at a station, seen from who stands at it: x to the right, z away from them, y up from the floor. The belt
    /// runs from left to right, with the slots along its far side. The two stations stand back to back, turned half round.
    /// </summary>
    public static class Place
    {
        /// <summary>The mouth it all comes out of, and where the belt ends.</summary>
        public const float Mouth = -3.9f, End = 2.6f, Half = 0.26f;
        /// <summary>How high the belt is, the rim of the slots, and something that is carried.</summary>
        public const float Top = 0.92f, Rim = 0.985f, Carry = 1.14f;
        /// <summary>The slots: one for each kind of thing and, the last one, the trash.</summary>
        public const int Signs = 5, Outs = 6, Trash = 5;
        public const float Apart = 0.54f, SlotZ = 0.47f, Edge = 0.29f;
        /// <summary>From the middle of the hall to the middle of a belt.</summary>
        public const float Station = 0.74f;
        /// <summary>How far a hand gets, and where whoever it belongs to stands.</summary>
        public const float Left = -2.1f, RightEnd = 2.0f, Near = -0.30f, Far = 0.58f, Stand = -0.45f;

        public static float OutX(int k) => (k - (Outs - 1) * 0.5f) * Apart;
        public static float OutZ(int k) => SlotZ;
        /// <summary>Which slot this spot belongs to, or -1 for the belt.</summary>
        public static int At(float x, float z)
        {
            if (z < Edge) return -1;
            int k = (int)System.Math.Floor(x / Apart + Outs * 0.5f);
            return k < 0 || k >= Outs ? -1 : k;
        }
    }
}
