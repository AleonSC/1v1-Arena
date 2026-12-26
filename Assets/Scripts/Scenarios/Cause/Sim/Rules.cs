using UnityEngine;

namespace TrafficStop.Sim
{
    /// <summary>What a player is pressing. The same buttons as Controls.Fps.</summary>
    public struct Pad
    {
        public Vector2 Move, Look;
        public bool Fire, Jump, Reload, Aim, Crouch;
    }

    /// <summary>Rig: at home, choosing hiding spots. Stop: at the side of the road. Search: the officer leans in at the windows.</summary>
    public enum Phase : byte { Rig, Stop, Search }

    /// <summary>What the officer brings along: a nose, one more look in the search, or a way to deal with calls and the siren quickly.</summary>
    public enum Tool : byte { Dog, Crowbar, Headset }

    /// <summary>What keeps the officer from their work, whether they like it or not.</summary>
    public enum Nuisance : byte { None, Radio, Truck, Hat, Siren }

    /// <summary>How far the officer has got: Ask, wait for the Answer, Write it down, run the Papers at the cruiser, or Done and free to search.</summary>
    public enum Step : byte { Ask, Answer, Write, Papers, Done }

    /// <summary>What the driver's hands are at.</summary>
    public enum Job : byte { None, Take, Stash, Back }

    public enum Ending : byte { None, RedHanded, PlainSight, Found, ShiftOver, NothingFound, TooSlow }

    public enum Happening : byte
    {
        None,
        /// <summary>What: the spot. The driver rigged it, or changed their mind.</summary>
        Rigged, Unrigged, Ready, PulledOver,
        /// <summary>What the driver's hands do. What: the spot, but for the first three.</summary>
        Took, PutBack, Fumbled, Opened, Stashed,
        /// <summary>Something could be heard. What: the spot. The horn is louder than the rest.</summary>
        Noise, Honk,
        /// <summary>What: which question of the stop.</summary>
        Asked, Stalled, Right, Wrong, Silent, WroteDown, LookThere,
        Slap, PapersDone,
        /// <summary>What: the Nuisance.</summary>
        Trouble, TroubleOver,
        /// <summary>One arrow of the call, right or wrong.</summary>
        CodeRight, CodeWrong,
        HatHop, TruckPasses, Spotted,
        /// <summary>What: 1 if it was suspicion that did it, 0 if the officer asked for it.</summary>
        SearchBegins, Searching, Empty, Found,
        /// <summary>What: the zone it is, as in Spot.Zone.</summary>
        Sniff,
        Beat, Missed, Flinch, Step, Over,
    }

    public struct Moment { public Happening Kind; public Vector3 At; public float What; }

    /// <summary>The numbers of the game. Metres, seconds, degrees; suspicion runs from 0 to 1.</summary>
    public static class Rules
    {
        // ---- the clock
        public const float RigSeconds = 25f, StopSeconds = 120f, SearchSeconds = 45f, Seconds = RigSeconds + StopSeconds + SearchSeconds;
        /// <summary>Until the officer is out of the cruiser; until the windows are down.</summary>
        public const float GetOut = 3.2f, WindowsDown = 1.6f;

        // ---- the goods
        public const int Packages = 4, Rigs = 5;
        public const float TakeTime = 0.6f, BackTime = 0.35f;
        /// <summary>How plain it is to see: in the bag up to the elbows, holding a package, holding it down in their lap, putting it away.</summary>
        public const float SeenTaking = 0.8f, SeenHolding = 1f, SeenCovered = 0.16f, SeenStashing = 1f;

        // ---- the officer's eyes
        public const float Cone = 24f, SightRange = 4.6f, SureTime = 1.35f, SureFades = 0.20f;
        /// <summary>What a whole eyeful is worth in suspicion, if it comes to nothing.</summary>
        public const float GlimpseWorth = 0.24f;
        public const float EyeHigh = 1.66f, EyeLow = 1.20f, DriverEye = 1.26f;
        public const float WalkSpeed = 2.2f, LowSpeed = 1.1f, Radius = 0.28f;

        // ---- talk
        public const int Questions = 4;
        /// <summary>After this many answers it's time for the papers.</summary>
        public const int PapersAfter = 2;
        public const float AskTime = 1.3f, AnswerTime = 9f, StallTime = 5.5f, WriteTime = 1.5f, TalkReach = 1.75f, PapersTime = 4.5f, CruiserReach = 1.1f;
        public const float StartSuspicion = 0.08f, WrongWorth = 0.15f, SilentWorth = 0.13f, StallWorth = 0.025f, LookWorth = 0.05f, NoiseWorth = 0.035f, HonkWorth = 0.10f;

        // ---- tricks
        public const int LookTheres = 2;
        public const float LookAwayTime = 1.7f, LookWait = 14f;
        public const float SlapWait = 13f, SlapReach = 0.62f, StartleTime = 0.9f;

        // ---- nuisances
        public const float FirstTrouble = 9f, TroubleLeast = 9f, TroubleMost = 13.5f;
        public const int CallLength = 6, CallLengthHeadset = 3;
        public const float CallGivesUp = 9f, HornTime = 1.8f, BlindTime = 2.6f, HatReach = 0.95f, SwitchTime = 0.8f;

        // ---- the search
        /// <summary>What a search may cost in all: 2, and one more for each of these two marks that suspicion has passed. Looking into easy spots costs 1; what's built in has to be taken apart, for 2.</summary>
        public const int Budget = 2;
        public const float Wary = 0.33f, Certain = 0.66f;
        public const float SearchEasy = 1.1f, SearchHard = 2.0f, SearchReach = 1.15f, SearchAim = 0.24f, LeanReach = 0.62f;
        public const int Decoys = 4;

        // ---- the driver's nerves
        public const float BeatSlow = 1.15f, BeatFast = 0.62f, BeatWindow = 0.17f, NerveHit = 0.09f, NerveMiss = 0.27f, FlinchTime = 1.6f;

        public static int BudgetFor(float suspicion) => Budget + (suspicion >= Wary ? 1 : 0) + (suspicion >= Certain ? 1 : 0);
    }

    /// <summary>What the officer may ask, and what could be answered. Which answers are true changes from game to game.</summary>
    public static class Talk
    {
        public sealed class Topic
        {
            /// <summary>What the driver has to remember, what the officer says, and all the answers there are.</summary>
            public readonly string Fact, Ask;
            public readonly string[] Answers;
            public Topic(string fact, string ask, params string[] answers) { Fact = fact; Ask = ask; Answers = answers; }
        }

        public static readonly Topic[] Topics =
        {
            new Topic("Name", "Name?", "Gary Plunkett", "Dale Worthy", "Rick Spandex", "Norm Tuggle", "Chet Waffle", "Barry Dunce"),
            new Topic("Coming from", "Where are you coming from?", "My mother's", "Bingo night", "A mime show", "The dentist", "Night fishing", "A cheese fair"),
            new Topic("Going to", "And where are you headed?", "Toledo", "The seaside", "Goat yoga", "Grandma's", "The gift shop", "Home, in the end"),
            new Topic("In the bag", "What's in the bag?", "Gym clothes", "Bowling balls", "Tax returns", "Puppets", "Cheese", "Air, mostly"),
            new Topic("Whose car", "Whose car is this?", "My cousin's", "My ex's", "The church's", "Mine, sadly", "It's a rental", "My boss's"),
            new Topic("The hurry", "Why the hurry?", "Ice cream's melting", "Oven's still on", "Parrot's alone", "Late for bowling", "My bladder", "What hurry?"),
        };

        public static readonly string[] Stalls = { "Sorry, what?", "Come again?", "Hm? Who, me?", "Is this on camera?" };
        public static readonly string[] LookThere = { "Is that a UFO?!", "Watch out! A bear!" };
    }
}
