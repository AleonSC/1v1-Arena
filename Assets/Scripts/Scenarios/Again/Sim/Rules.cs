namespace Loops.Sim
{
    /// <summary>Every number of Again that is worth turning. Metres, seconds, and metres a second.</summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;

        // The loop. A clean run takes 17 seconds, and nobody's is. A multiple of LoopsMusic.Seconds, so that the tune ends with it
        public const float Loop = 25f;
        public const int Loops = 9;
        public const int Ticks = (int)(Loop * 60f + 0.5f);
        public const float Rewind = 2.0f;
        public const float Finale = 8.5f;
        public const float Seconds = Loops * Loop + (Loops - 1) * Rewind;
        /// <summary>The oldest self of somebody: one for every loop but the last.</summary>
        public const int Selves = Loops - 1;

        // On their feet
        public const float Speed = 5.7f, Accel = 36f, Radius = 0.36f;
        /// <summary>Without gravity there's little to push off from.</summary>
        public const float Adrift = 5f;

        // A shove: a short lunge. Whoever is in front of it while it lasts goes down
        public const float Lunge = 0.36f, LungeSpeed = 9.0f, ShoveWait = 1.0f;
        public const int HitsFrom = 3, HitsTo = 17; // steps into it
        public const float Reach = 1.15f, Broad = 0.62f; // how far ahead, and how far to either side
        public const float Down = 1.5f, Safe = 1.1f, Knock = 7.5f;
        /// <summary>Every push stays behind as an ambush. The floor shows it this long before. Less than from one push to the next.</summary>
        public const float Warns = 1.0f;
        /// <summary>How far one goes, with whoever is just in reach at the end of it.</summary>
        public const float Lunges = 3.3f;
        /// <summary>Nobody can be hit right after they got out of their bunk.</summary>
        public const float Early = 1.5f;
        /// <summary>Hands off, and it takes a moment until they can push.</summary>
        public const float LetGo = 0.2f;

        // The hole in the floor
        public const float Falls = 2.3f;

        // What there is to hold
        public const float Grab = 1.15f, GrabTime = 0.12f, Plate = 0.85f;
        public const float DoorOpens = 2.6f, DoorShuts = 2.2f, BridgeOut = 1.3f, BridgeIn = 1.5f, ShutterUp = 2.4f, ShutterDown = 4.5f, HatchOpens = 2.5f; // a second
        /// <summary>How far open it has to be for somebody to get through.</summary>
        public const float Enough = 0.6f;
        public const float Crank = 4.2f; // seconds of turning the wheel, for one of them

        // The ship's own troubles, the same in every loop
        public const float FireEvery = 4.4f, FireFor = 1.15f, FireWarns = 0.7f, FireWide = 0.62f;
        public const float Weightless = 2.3f, TankLong = 1.15f, TankThick = 0.55f;

        /// <summary>If both only wait, the time does this much more.</summary>
        public const int Hurry = 4;
        public const float WaitFirst = 0.6f;
    }
}
