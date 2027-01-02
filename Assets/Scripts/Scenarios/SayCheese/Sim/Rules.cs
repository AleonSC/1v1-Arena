namespace Cosplay.Sim
{
    /// <summary>Every number of Say Cheese that is worth changing.</summary>
    public static class Rules
    {
        public const int List = 5, ToWin = 3; // five to share, so one of the two always gets to three first
        public const float Seconds = 180f;
        /// <summary>Level when time is up: whoever photographs the next one wins. A draw if nobody does for this long.</summary>
        public const float Extra = 60f;

        /// <summary>For how long you can't take a photo after one of the wrong person, and after any other.</summary>
        public const float Wait = 2f, Shutter = 0.45f;

        /// <summary>Nobody on the list photographed for this long, and the loudspeakers say where one of them is. A spotlight goes there as well.</summary>
        public const float Quiet = 26f;
        /// <summary>How wide the spotlight is at first and in the end, in metres, and how long it takes to close in.</summary>
        public const float SpotFrom = 11f, SpotTo = 2.6f, Closing = 20f;

        /// <summary>How far away those on the list are, in metres.</summary>
        public const float Nearest = 15f, Furthest = 72f;
        /// <summary>How much of them the hall leaves to be seen, of 18.</summary>
        public const int Shows = 17;
        /// <summary>No two of them closer together than this, in metres.</summary>
        public const float Apart = 9f;
        /// <summary>For so much of the way to them nobody stands or walks in front of those on the list: one can always see them from the hips up.</summary>
        public const float InFront = 0.135f;
        /// <summary>How close one walks behind another, in metres.</summary>
        public const float Behind = 0.95f;
        /// <summary>How many in a hundred wear one of the hundred costumes, but not one that's on the list.</summary>
        public const int Decoys = 15;

        // The view from the balcony, in degrees.
        public const float Aside = 38f, Down = -40f, Up = 7f, Tall = 37.4f;
        /// <summary>The phone: how much of the hall its picture shows from top to bottom at 1x, and how far it zooms.</summary>
        public const float PhoneTall = 28f, PhoneWide = 0.522f, ZoomFrom = 2f, ZoomTo = 10f;
        /// <summary>Whoever is photographed has to fill this much of the picture's height.</summary>
        public const float Big = 0.26f;
        /// <summary>How far from the middle of the picture somebody on the list may be, in parts of its height.</summary>
        public const float Slack = 0.10f;
    }
}
