namespace Pointed.Sim
{
    /// <summary>Every number of Pointed Out worth turning. Metres, seconds and degrees.</summary>
    public static class Rules
    {
        /// <summary>The game goes in steps of this long.</summary>
        public const float Frame = 1f / 60f;

        // The match
        public const float Seconds = 180f;
        /// <summary>Tickets that hang about in the hall, and how many of them the hider has to get away with.</summary>
        public const int Tickets = 15, Needed = 10;

        // The hider
        /// <summary>Walking they are no faster than others who are in a hurry. Running, they stand out: nobody else does.</summary>
        public const float Walk = 2.0f, Run = 4.4f;
        /// <summary>How long they have to stand by a ticket, and how near.</summary>
        public const float TicketTime = 1f, TicketReach = 1.1f;
        /// <summary>How near somebody has to be to be copied. Those right in front may be this much further away.</summary>
        public const float CopyReach = 2.4f, CopyAhead = 0.8f;
        /// <summary>How long a copied look can be worn, and how long until it can be put on again.</summary>
        public const float WearTime = 8f, WearWait = 20f;
        /// <summary>How wide they are from the middle, and how far from the middle of the hall they can go.</summary>
        public const float Wide = 0.32f, Edge = 46f;

        /// <summary>How near they come to somebody who stands until those are nudged aside a little: walking, and running.</summary>
        public const float Nudge = 0.44f, NudgeRun = 0.5f;

        // The seeker
        /// <summary>From a click until the pointer comes down.</summary>
        public const float Stab = 0.42f;
        /// <summary>How long the pointer is an hourglass after it was the wrong one.</summary>
        public const float Hourglass = 4f;
        /// <summary>How quickly the pointer follows the hand, in parts a second.</summary>
        public const float Follow = 14f;
        /// <summary>Online: a click on the hider counts if they are this near to where they were on the seeker's screen.</summary>
        public const float Sure = 3f;
        /// <summary>After a ticket the seeker sees a ring this wide round about the place, for so long.</summary>
        public const float HintTime = 5f, HintWide = 5f;

        // The crowd
        /// <summary>How many visitors there are at most, and how many of them look nearly like the hider.</summary>
        public const int Visitors = 3150, Lookalikes = 10;
        /// <summary>How far the crowd reaches from the middle, how near they stand to each other, and how fast most strollers go.</summary>
        public const float Crowd = 43f, Apart = 0.72f, Stroll = 1.25f;
        /// <summary>One in how many strolls about.</summary>
        public const int Strollers = 5;
        /// <summary>They act as if the pointer weren't there, and just happen to walk off: how far they keep from it, more or less, how fast they walk, never faster than who strolls, and how long at most until they do.</summary>
        public const float Shy = 3.8f, Leave = 1.3f, Startle = 0.9f;
        /// <summary>How many in a hundred don't dare to move, and only look the other way. Without them, whoever stays put would be the hider.</summary>
        public const int Rooted = 15;
    }
}
