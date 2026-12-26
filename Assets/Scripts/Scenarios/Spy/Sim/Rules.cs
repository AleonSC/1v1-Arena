namespace Spy.Sim
{
    /// <summary>Every number of Eye Spy that is worth changing.</summary>
    public static class Rules
    {
        public const int List = 9, ToWin = 5; // nine things to share, so one of the two always gets to five first
        /// <summary>How many things lie about on the island, those on the list among them.</summary>
        public const int Around = 96;
        public const float Seconds = 180f;
        /// <summary>Level when time is up: whoever finds the next one wins. A draw if nobody does for this long.</summary>
        public const float Extra = 60f;

        /// <summary>For how long you can't pick anything after the wrong thing.</summary>
        public const float Wait = 1.5f;

        /// <summary>Nothing found for this long, and a ring shows both of them where to look for one of the things.</summary>
        public const float Quiet = 24f;
        /// <summary>How wide it is at first and in the end, and how long it takes to close in. The island is 8 from the middle to the edge.</summary>
        public const float RingFrom = 4.2f, RingTo = 1.3f, Closing = 22f;

        /// <summary>From how many of 24 sides the things on the list can be seen: neither nearly none nor all of them.</summary>
        public const int FewestSides = 7, MostSides = 22;
        /// <summary>No two of them closer together than this.</summary>
        public const float Apart = 2f;

        // The eye. Degrees, and seconds.
        public const float Lowest = 14f, Highest = 74f, Spin = 105f, Tip = 48f;
        /// <summary>How near looking closely brings it.</summary>
        public const float Near = 2.7f;
        /// <summary>How far besides the ring still counts as a hit, in parts of the screen's height.</summary>
        public const float Slack = 0.0085f;
    }
}
