namespace Tin.Sim
{
    /// <summary>Every number there is to tune in Kick the Can.</summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;
        public const float Seconds = 90f;
        /// <summary>Level when time is up: the next kick wins, but not for longer than this.</summary>
        public const float Overtime = 20f;

        // On foot
        public const float Run = 5.6f, Charging = 2.9f, Speed = 34f, Brake = 26f, Turn = 900f, Body = 0.30f;

        // Kicks: a tap pokes it, holding on for Full seconds boots it
        public const float Full = 0.65f, Boot = 0.6f, Swing = 0.10f, Rest = 0.42f, Whiff = 0.55f;
        public const float Reach = 1.15f, Side = 80f, High = 1.25f;
        public const float Poke = 5.8f, Hard = 13.5f, PokeUp = 2.2f, HardUp = 5.2f;
        /// <summary>How fast a can has to be to floor somebody, for how long, and how long they're safe after that.</summary>
        public const float Floors = 7.5f, Down = 1.0f, Safe = 1.6f;

        // The can
        public const float Can = 0.16f, Gravity = 15f, Bounce = 0.46f, Drag = 2.6f, Wall = 0.62f;

        // Sabotage: seconds until it is ready again
        public static readonly float[] Wait = { 9f, 14f, 13f, 16f };
        /// <summary>And until it is for the first time.</summary>
        public static readonly float[] First = { 3f, 8f, 5f, 11f };
        public const float StringReach = 11f, StringSpeed = 10.5f, StringUp = 2.4f, StringSeen = 0.55f;
        public const float Tilted = 3f, Tilt = 62f;
        public const float Thumb = 2.6f;
        /// <summary>How far back a rewind goes, and how long that takes.</summary>
        public const float Back = 3f, Rewind = 0.6f;

        // The cameraman: how far he stays off, how fast he runs and turns, and how low he holds it
        public const float Near = 2.4f, Far = 6.4f, Chase = 7f, Swing_ = 190f, Low = 0.42f, Lift = 0.13f;
        /// <summary>What the lens sees to each side, in degrees from the middle.</summary>
        public const float Wide = 54f;
    }
}
