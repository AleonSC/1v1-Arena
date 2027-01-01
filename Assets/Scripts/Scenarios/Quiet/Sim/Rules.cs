namespace Quiet.Sim
{
    /// <summary>What can be thrown.</summary>
    public enum Thing { None, Bell, Alarm, Stapler, Plane }

    /// <summary>How a thing that is thrown sounds.</summary>
    public readonly struct Racket
    {
        public readonly string Name;
        public readonly Snd Sound;
        /// <summary>How far off she hears it, how often it goes, how long from one to the next, and until the first.</summary>
        public readonly float Loud, Every, Wait;
        public readonly int Times;
        /// <summary>How far it can be thrown, and how fast it flies.</summary>
        public readonly float Far, Fast;

        public Racket(string name, Snd sound, float loud, int times, float every, float wait, float far, float fast) { Name = name; Sound = sound; Loud = loud; Times = times; Every = every; Wait = wait; Far = far; Fast = fast; }
    }

    /// <summary>Every number of Quiet Please worth turning. Metres and seconds.</summary>
    public static class Rules
    {
        /// <summary>The game goes in steps of this long.</summary>
        public const float Frame = 1f / 60f;
        /// <summary>Until midnight.</summary>
        public const float Seconds = 180f;
        /// <summary>How many each of them has to find, and then to stamp.</summary>
        public const int Books = 4;

        // Walking
        public const float Sneak = 1.35f, Walk = 2.7f, Run = 4.7f;
        /// <summary>How much slower somebody sneaks who holds their breath.</summary>
        public const float Held = 0.75f;
        /// <summary>How wide they are from the middle.</summary>
        public const float Wide = 0.28f;
        /// <summary>From one footstep to the next, walking and running. A sneak has none that can be heard.</summary>
        public const float StepWalk = 1.33f, StepRun = 1.25f;

        // How far off she hears it
        public const float Tap = 4.6f, Stomp = 11f, Creak = 8f, CreakSneak = 4f, Slip = 5.5f, Stamp = 8f, Gasp = 7f;
        /// <summary>A breath, and one of somebody who runs.</summary>
        public const float Breath = 1.7f, Pant = 2.7f;
        public const float BreathEvery = 2.4f;

        // Holding it
        /// <summary>So many seconds can it be held. It comes back at Rest of that pace.</summary>
        public const float Lungs = 6f, Rest = 0.55f;
        /// <summary>Held too long: so long it can't be held again.</summary>
        public const float Gasping = 1.3f;

        // Books
        public const float Take = 1f, Check = 0.55f, Near = 0.75f, Desk = 1.5f;
        /// <summary>From one whisper of a book to the next, and how near its owner has to be to hear it.</summary>
        public const float CallEvery = 5.2f, Call = 2.6f;

        // Things to throw
        public const int Pockets = 3;
        public const float Restock = 11f, Pick = 0.8f;
        /// <summary>Held this long a throw goes as far as it can, and it never lands nearer than Short.</summary>
        public const float Charge = 0.9f, Short = 2.2f;
        /// <summary>How long it lies there when it's done.</summary>
        public const float Lies = 9f;
        static readonly Racket[] rackets =
        {
            default,
            new Racket("a bell", Snd.Ding, 12f, 5, 0.32f, 0f, 11f, 11f),
            new Racket("an alarm clock", Snd.Ring, 13f, 9, 0.36f, 2.2f, 9f, 11f),
            new Racket("a stapler", Snd.Clack, 10f, 1, 1f, 0f, 12f, 11f),
            new Racket("a paper plane", Snd.Fft, 6f, 1, 1f, 0f, 17f, 8.5f),
        };
        public static Racket Of(Thing t) => rackets[(int)t];

        // The librarian
        public const float HerWalk = 1.5f, HerSeek = 2.5f, HerLunge = 4.4f;
        /// <summary>How much faster she is by midnight.</summary>
        public const float HerFaster = 0.3f;
        /// <summary>How near she has to be to get somebody, and how much further her arms go in a lunge.</summary>
        public const float Reach = 0.95f, Arms = 1.15f;
        /// <summary>Only somebody she has heard this short a time ago.</summary>
        public const float Fresh = 0.5f;
        /// <summary>A sound nearer than this, and loud enough, and she lunges.</summary>
        public const float Lunge = 4.2f, LungeAt = 1.05f;
        /// <summary>How long she listens where there was something.</summary>
        public const float Listen = 2.4f;
        /// <summary>How long somebody is out who has been shushed. Their last book goes back on a shelf, at least this far away.</summary>
        public const float Out = 2.6f, Away = 6f;

        public static readonly string[] Titles =
        {
            "Bees and You", "Knots for Beginners", "The Haunted Spoon", "Poe", "Moths, A to Z", "How to Whisper", "Dinosaurs I Have Met", "The Big Book of Soup",
            "Kites", "Secrets of the Yo-Yo", "Volcano!", "A Short History of Naps",
        };
    }
}
