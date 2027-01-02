namespace Laser.Sim
{
    /// <summary>Every number of Laser Tag worth turning. Metres, seconds and degrees.</summary>
    public static class Rules
    {
        /// <summary>The game goes in steps of this long.</summary>
        public const float Frame = 1f / 60f;

        // The match
        public const float Seconds = 120f;
        /// <summary>Level when the time is up: the next point wins. If there is none for so long, nobody does.</summary>
        public const float Overtime = 60f;

        // Tags
        /// <summary>What a tag is worth, how long the tagged one is out, and how long nothing can happen to them after.</summary>
        public const int Tag = 1;
        public const float Out = 3f, Safe = 1.5f;
        /// <summary>Online: whoever hits on their own screen, tagged on the host's this short a time ago, hit all the same. They couldn't know yet.</summary>
        public const float Both = 0.3f;
        /// <summary>How near its line a beam gets you.</summary>
        public const float Beam = 0.33f;

        // Towers
        /// <summary>How many hits bring one down, what that is worth, and how long it stays down.</summary>
        public const int Hits = 5, Prize = 3;
        public const float Down = 20f;
        /// <summary>How near you have to be to hurt theirs.</summary>
        public const float Reach = 15f;

        // Power
        public const int Shots = 10;
        /// <summary>From one shot to the next.</summary>
        public const float Wait = 0.3f;
        /// <summary>Seconds for one shot's worth: anywhere, and beside your own tower, this near to it.</summary>
        public const float Trickle = 2f, Refill = 0.16f, Ring = 4.5f;
        /// <summary>Whoever comes back has at least so many shots.</summary>
        public const int Fresh = 4;

        // Moving about
        public const float Run = 6.2f, Creep = 2.9f, Jump = 5.6f, Gravity = 16f;
        /// <summary>How high they are, standing and ducking, how high a step they walk up, and how wide they are from the middle.</summary>
        public const float Tall = 1.75f, Low = 1.12f, Step = 0.45f, Wide = 0.36f;
        /// <summary>How near each other they can get.</summary>
        public const float Apart = 0.75f;
        /// <summary>From one footstep to the next.</summary>
        public const float Stride = 1.55f;

        // The small map
        /// <summary>How near running feet are heard.</summary>
        public const float Heard = 9f;

        // The field, from its middle to the fence
        public const float HalfWide = 15f, HalfLong = 23f;
        public const float TowerAt = 19f, StartX = 3.2f, StartZ = 20.6f;
    }
}
