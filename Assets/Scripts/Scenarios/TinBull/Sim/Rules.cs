using UnityEngine;

namespace Bull.Sim
{
    /// <summary>Every number of Tin Bull worth turning. Seconds, and grip from 0 to 1.</summary>
    public static class Rules
    {
        /// <summary>The game goes in steps of this long.</summary>
        public const float Frame = 1f / 60f;

        // The evening
        public const int Tries = 3;
        /// <summary>Getting on, and looking at whoever has come off.</summary>
        public const float Mount = 3f, Down = 3.8f;
        /// <summary>Nobody stays on for longer. The bull's spring has run down.</summary>
        public const float Longest = 60f;

        // The bull
        /// <summary>When it begins to buck, goes wild, and is furious.</summary>
        public static readonly float[] Paces = { 0f, 5f, 10f, 15f };
        /// <summary>From nothing to this many seconds it gets harder all the time, also within a pace.</summary>
        public const float Hardest = 35f;
        /// <summary>What a missed call costs in each pace, what a perfect one gives back, and a wrong arrow in a row.</summary>
        public static readonly float[] Miss = { 0.27f, 0.32f, 0.37f, 0.42f };
        public const float Perfect = 0.04f, Slip = 0.07f;
        /// <summary>Later on your hands get tired by themselves: from when, and how fast in a second.</summary>
        public const float TiredFrom = 18f, Tired = 0.006f;
        /// <summary>How long before the first call, and from one to the next: at first, and in the end.</summary>
        public const float First = 0.9f, GapEasy = 0.65f, GapHard = 0.28f;
        /// <summary>What was still pressed when a call came up doesn't count for so long.</summary>
        public const float Deaf = 0.3f;

        // The calls. Two numbers: at first, and in the end
        /// <summary>The ring is closed after so long; you may be this much too early or late; and this little for a perfect one.</summary>
        public static readonly Vector2 TapClose = new Vector2(1.25f, 0.68f), TapWide = new Vector2(0.17f, 0.085f);
        public const float TapPerfect = 0.045f;
        /// <summary>To begin holding; how long until the ring is full; how much of it is red.</summary>
        public const float HoldStart = 1.3f;
        public static readonly Vector2 HoldFill = new Vector2(1.5f, 0.95f), HoldRed = new Vector2(0.19f, 0.115f);
        /// <summary>How many presses, in how long, and how much runs out again in a second.</summary>
        public static readonly Vector2 MashNeed = new Vector2(8f, 14f), MashLasts = new Vector2(2.5f, 2.3f);
        public const float MashLeak = 0.1f;
        /// <summary>Half as wide as the gold; how hard the bull pulls; how long you have to be on the gold, and have for it.</summary>
        public static readonly Vector2 LeanGold = new Vector2(0.26f, 0.16f), LeanPull = new Vector2(0.55f, 1.15f);
        public const float LeanFor = 1.3f, LeanLasts = 3.1f, LeanPush = 2f;
        /// <summary>How many arrows, and seconds for each.</summary>
        public static readonly Vector2 RowNeed = new Vector2(4f, 6f), RowEach = new Vector2(0.72f, 0.46f);
        /// <summary>How many times round, in how long.</summary>
        public static readonly Vector2 SpinNeed = new Vector2(2.4f, 4.2f), SpinLasts = new Vector2(2.7f, 2.3f);
        /// <summary>How long you have to leave it alone.</summary>
        public const float DontLasts = 1.4f;
        /// <summary>Two at once: how long to take hold of the other key, how long you may let go of it, and the time you get on top.</summary>
        public const float AlsoStart = 1.1f, AlsoSlack = 0.22f, AlsoMore = 0.45f;

        /// <summary>Trot 0, Buck 1, Wild 2, Fury 3.</summary>
        public static int Pace(float ride) { int p = 0; for (int i = 1; i < Paces.Length; i++) if (ride >= Paces[i] - 0.001f) p = i; return p; }
        public static float Hard(float ride) => Mathf.Clamp01(ride / Hardest);
        public static float At(Vector2 easyHard, float hard) => Mathf.Lerp(easyHard.x, easyHard.y, hard);
        /// <summary>Seconds as they are shown, and as they count.</summary>
        public static float Tenths(float s) => Mathf.Floor(s * 10f + 0.01f) / 10f;
    }
}
