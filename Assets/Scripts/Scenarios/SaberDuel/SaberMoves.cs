namespace Saber
{
    /// <summary>Every attack, by number. Slash runs Slash, Backhand, Spin when tapped on; from further away it's a Lunge, and a Chop becomes a Leap. Sweep goes for the feet.
    /// Throw is the blade let go: it isn't an attack like the others (see St.Toss), only what it does to whoever it hits is here.</summary>
    public enum Cut { Slash, Backhand, Spin, Lunge, Chop, Leap, Sweep, Throw }

    /// <summary>One attack. Times are in frames (60 a second), lengths in metres.</summary>
    public class Move
    {
        /// <summary>Winding up, cutting, and getting the blade back. It can hit while it cuts.</summary>
        public int Startup, Active, Recovery;
        public float Damage;
        /// <summary>What blocking it costs of the other's guard bar.</summary>
        public float Wear;
        /// <summary>How far it reaches, and how far to each side in degrees.</summary>
        public float Reach, Arc;
        /// <summary>How far it carries the attacker forwards.</summary>
        public float Step;
        /// <summary>Until this frame the attacker still turns after the other. A sidestep later than that beats it.</summary>
        public int Track;
        /// <summary>How long whoever it hits is helpless, how long whoever blocks it is, and how hard both get knocked back (m/s).</summary>
        public int Stun, BlockStun;
        public float Knock;
        /// <summary>Frames the whole picture freezes on a hit.</summary>
        public int Stop;
        /// <summary>Two heavy blades meeting lock together.</summary>
        public bool Heavy;
        /// <summary>What another tap of slash makes of it, or -1.</summary>
        public int Next = -1;

        public int Total => Startup + Active + Recovery;

        public static readonly Move[] All =
        {
            /* Slash    */ new Move { Startup = 12, Active = 4, Recovery = 16, Damage = 6, Wear = 11, Reach = 1.95f, Arc = 70, Step = 0.45f, Track = 10, Stun = 23, BlockStun = 13, Knock = 1.6f, Stop = 5, Next = (int)Cut.Backhand },
            /* Backhand */ new Move { Startup = 12, Active = 4, Recovery = 17, Damage = 6, Wear = 11, Reach = 1.95f, Arc = 70, Step = 0.45f, Track = 9, Stun = 27, BlockStun = 13, Knock = 1.7f, Stop = 5, Next = (int)Cut.Spin },
            /* Spin     */ new Move { Startup = 19, Active = 5, Recovery = 26, Damage = 11, Wear = 22, Reach = 2.1f, Arc = 80, Step = 0.8f, Track = 15, Stun = 32, BlockStun = 17, Knock = 5f, Stop = 8 },
            /* Lunge    */ new Move { Startup = 18, Active = 5, Recovery = 25, Damage = 11, Wear = 18, Reach = 2.15f, Arc = 13, Step = 1.7f, Track = 11, Stun = 26, BlockStun = 14, Knock = 3f, Stop = 7 },
            /* Chop     */ new Move { Startup = 28, Active = 5, Recovery = 29, Damage = 19, Wear = 45, Reach = 2.05f, Arc = 20, Step = 0.5f, Track = 17, Stun = 34, BlockStun = 20, Knock = 4f, Stop = 10, Heavy = true },
            /* Leap     */ new Move { Startup = 34, Active = 5, Recovery = 30, Damage = 18, Wear = 40, Reach = 2f, Arc = 26, Track = 12, Stun = 34, BlockStun = 20, Knock = 5f, Stop = 11, Heavy = true },
            /* Sweep    */ new Move { Startup = 20, Active = 5, Recovery = 27, Damage = 7, Wear = 14, Reach = 2.15f, Arc = 75, Step = 0.4f, Track = 15, Stun = 62, BlockStun = 16, Knock = 3.4f, Stop = 7 },
            /* Throw    */ new Move { Damage = 10, Wear = 20, Stun = 27, BlockStun = 14, Knock = 2.6f, Stop = 8 },
        };
    }
}
