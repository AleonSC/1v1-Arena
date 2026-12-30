using UnityEngine;

namespace TrafficStop.Sim
{
    /// <summary>What a player is pressing. The same buttons as Controls.Fps.</summary>
    public struct Pad
    {
        public Vector2 Move, Look;
        public bool Fire, Jump, Reload, Aim, Crouch;
    }

    /// <summary>Hide: the cruiser is on its way, and it's all over the car. Stop: on the bridge, with questions. Look: after a lie the officer gets to open something.</summary>
    public enum Phase : byte { Hide, Stop, Look }

    /// <summary>What the officer brings along: a nose, a second look after every lie, or a way to deal with calls and the siren quickly.</summary>
    public enum Tool : byte { Dog, Crowbar, Headset }

    /// <summary>What keeps the officer from their work, whether they like it or not.</summary>
    public enum Nuisance : byte { None, Radio, Car, Truck, Hat, Siren }

    /// <summary>How far the officer has got: Ask, wait for the Answer, Write it down, or run the Papers at the cruiser.</summary>
    public enum Step : byte { Ask, Answer, Write, Papers }

    /// <summary>What the driver's hands are at.</summary>
    public enum Job : byte { None, Take, Stash, Throw }

    /// <summary>The officer wins with the first four, the driver with the last two.</summary>
    public enum Ending : byte { None, RedHanded, PlainSight, Found, Impounded, AllGone, ShiftOver }

    public enum Happening : byte
    {
        None, Ready, PulledOver,
        /// <summary>What the driver's hands do. What: what it was, as in Driver.Aim.</summary>
        Took, Fumbled, Opened, Stashed, Thrown,
        /// <summary>One lands in the river. What: 1 if the officer could hear it.</summary>
        Splash,
        /// <summary>Something could be heard. What: the spot. The horn is louder than the rest.</summary>
        Noise, Honk,
        /// <summary>What: which question of the stop.</summary>
        Asked, Stalled, Right, Wrong, Silent, WroteDown, LookThere,
        /// <summary>The officer's tricks. Slap, what: the seconds it took off the clock.</summary>
        Slap, Pressed, PapersDone,
        /// <summary>What: the Nuisance. The warning comes a moment before.</summary>
        Warning, Trouble, TroubleOver,
        /// <summary>One arrow of the call, right or wrong.</summary>
        CodeRight, CodeWrong,
        HatHop, CarPasses, Spotted,
        /// <summary>What: 1 if it was suspicion that did it, 0 if it was a lie.</summary>
        LookBegins, Searching, Empty, Found, LookOver,
        /// <summary>What: the zone it is, as in Spot.Zone.</summary>
        Sniff,
        Beat, Missed, Flinch, Step, Over,
    }

    public struct Moment { public Happening Kind; public Vector3 At; public float What; }

    /// <summary>The numbers of the game. Metres, seconds, degrees; suspicion runs from 0 to 1.</summary>
    public static class Rules
    {
        // ---- the clock
        public const float HideSeconds = 45f, StopSeconds = 150f, Seconds = HideSeconds + StopSeconds;
        /// <summary>Until the officer is out of the cruiser; until all the windows are down.</summary>
        public const float GetOut = 3.2f, WindowsDown = 1.6f;

        // ---- the goods
        public const int Pieces = 8;
        /// <summary>To pick one up that lies about; to get one out of a spot, next to how long it took to put it there; to throw it.</summary>
        public const float TakeTime = 0.4f, OutAgain = 1.3f, ThrowTime = 0.6f;
        /// <summary>From the window down to the river, and how long a press waits for something to be pressed on.</summary>
        public const float FallTime = 2.1f, PressLasts = 0.4f;
        /// <summary>How plain it is to see: lying about, holding a piece, holding it down in their lap, putting it away or getting it out, throwing it.</summary>
        public const float SeenLoose = 0.36f, SeenHolding = 1f, SeenCovered = 0.16f, SeenStashing = 1f, SeenThrowing = 1.2f;

        // ---- the officer's eyes
        public const float Cone = 20f, SightRange = 4.6f, SureTime = 2f, SureFades = 0.45f;
        /// <summary>What a whole eyeful is worth in suspicion, if it comes to nothing.</summary>
        public const float GlimpseWorth = 0.35f;
        public const float EyeHigh = 1.66f, EyeLow = 1.20f, DriverEye = 1.26f;
        public const float WalkSpeed = 2.6f, LowSpeed = 1.1f, Radius = 0.28f;

        // ---- talk
        /// <summary>When all of these are answered the officer has enough to keep the car.</summary>
        public const int Questions = 5;
        /// <summary>After this many answers it's time for the papers.</summary>
        public const int PapersAfter = 2;
        public const float AskTime = 1.3f, AnswerTime = 8f, StallTime = 4.5f, WriteTime = 1.5f, TalkReach = 1.75f, PapersTime = 3.6f, CruiserReach = 1.1f;
        public const float StartSuspicion = 0.08f, StallWorth = 0.04f, LookWorth = 0.06f, NoiseWorth = 0.10f, HonkWorth = 0.25f, SplashWorth = 0.04f;
        /// <summary>How much of their suspicion is gone every second that they don't see anything.</summary>
        public const float SuspicionCools = 0.012f;

        // ---- tricks
        public const int LookTheres = 2;
        public const float LookAwayTime = 1.7f, LookWait = 14f;
        /// <summary>A hand on the roof takes so many seconds off an answer, but always leaves them the last.</summary>
        public const float SlapWait = 13f, SlapReach = 0.62f, SlapShaves = 3f, SlapLeaves = 1.2f, StartleTime = 0.9f;
        /// <summary>Asking again moves the answers about, and that's the end of stalling.</summary>
        public const float PressWait = 22f, PressTime = 0.45f;

        // ---- nuisances
        public const float FirstTrouble = 9f, TroubleLeast = 11f, TroubleMost = 15f;
        public const int CallLength = 6, CallLengthHeadset = 4;
        /// <summary>A car or a truck blinds from so long before it goes by, for so long.</summary>
        public const float PassesAt = 1.1f, CarBlinds = 1.8f, TruckBlinds = 3.2f;
        public const float CallGivesUp = 9f, HatReach = 0.95f, SwitchTime = 0.8f;

        /// <summary>How long before it happens there are signs of it: static, lights far off, wind, a click from the cruiser.</summary>
        public static float Warning(Nuisance what) => what == Nuisance.Car || what == Nuisance.Truck ? 4.5f : what == Nuisance.None ? 0f : 1.3f;

        // ---- a look, after a lie
        public const float LookSeconds = 11f;
        /// <summary>What it leaves of the officer's suspicion when nothing came of it.</summary>
        public const float AfterLook = 0.15f;
        public const float SearchEasy = 1.1f, SearchHard = 2.4f, SearchReach = 1.15f, SearchAim = 0.24f, LeanReach = 0.62f;
        /// <summary>How likely a lid is to sit askew once somebody has been at it, and how many do anyway: the car is old.</summary>
        public const float Askew = 0.7f;
        public const int Decoys = 4;

        // ---- the driver's nerves
        public const float BeatSlow = 1.15f, BeatFast = 0.62f, BeatWindow = 0.17f, NerveHit = 0.09f, NerveMiss = 0.34f, FlinchTime = 1.6f;

        public static int LooksWith(Tool tool) => tool == Tool.Crowbar ? 2 : 1;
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
