namespace Train.Sim
{
    /// <summary>What a player can pick. None: they ran out of time, and stand there.</summary>
    public enum Move : byte { None, Shoot, Duck, Kick, Switch }

    /// <summary>What a move did to somebody.</summary>
    public enum Hurt : byte { None, Shot, Kicked, Struck }

    /// <summary>Plan: both pick their moves. Show: those play out. Shift: the last carriage is let go, and they run on to the next.</summary>
    public enum Stage : byte { Plan, Show, Shift }

    public enum Happening : byte { None, Pick, Refused, Locked, Turn, Show, Beat, Shot, Click, Met, Drop, Load, Hop, Step, Kick, Clash, Hurt, Tunnel, Uncouple, Leap, Land, NextHit, Over }

    /// <summary>Something that happened, for the picture and the sound to react to.</summary>
    public struct Moment
    {
        public Happening Kind;
        /// <summary>Whose doing it is, or on a Hurt or Over, who it happened to.</summary>
        public int Who;
        /// <summary>On a Hurt: which kind. On a Beat: its number.</summary>
        public int What;
    }

    /// <summary>
    /// The numbers to tune the game with. Seconds, and steps of a gunman. They were checked by solving the game: played perfectly,
    /// each of the four moves is used 20 to 30 percent of the time, and a round takes about eight turns. Two bullets in the gun
    /// would make shooting the best answer to nearly everything, and more than one switch a turn would let both dodge forever.
    /// </summary>
    public static class Rules
    {
        public const float Seconds = 120f;
        public const int Hearts = 3;

        // A turn.
        public const int Beats = 3;
        public const float PlanTime = 8f, FirstPlanTime = 14f, LockTime = 0.4f;
        /// <summary>Before the first move, the length of a move, and after the last.</summary>
        public const float Lead = 0.9f, Beat = 1.5f, Tail = 0.35f;
        public const float ShowTime = Lead + Beat * Beats + Tail;
        /// <summary>How far into a move a shot goes off, a kick lands and the tunnel comes.</summary>
        public const float ShotAt = 0.42f, KickAt = 0.62f, TunnelAt = 0.80f;
        /// <summary>When somebody who ducks is down, when the bullet is in, and when somebody who switches or steps is there.</summary>
        public const float DownAt = 0.26f, LoadAt = 0.86f, ThereAt = 0.50f;

        // The carriages. After so many turns the last one is let go.
        public const int Carriages = 3, TurnsEach = 3;
        public const float ShiftTime = 3.6f, UncoupleAt = 0.35f;
        /// <summary>The most steps there can be between the two on each carriage. They start that far apart.</summary>
        public static int Room(int carriage) => carriage < Carriages - 1 ? 3 : 2;
        /// <summary>How many steps further apart a kick, or two that meet, sends them.</summary>
        public const int Knock = 2;

        /// <summary>How long after the last heart is gone the round is over.</summary>
        public const float FallTime = 1.7f;
    }
}
