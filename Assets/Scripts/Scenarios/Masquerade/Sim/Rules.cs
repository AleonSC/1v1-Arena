using UnityEngine;

namespace Masked.Sim
{
    /// <summary>What a player is pressing: x = right, y = away from the camera, each -1, 0 or 1.</summary>
    public struct Pad
    {
        public Vector2 Move;
        public bool Action;
    }

    public enum Happening : byte { Chime, GunOut, GunAway, Startle, Shot, Midnight }

    /// <summary>Something that happened, for the picture and the sound to react to.</summary>
    public struct Moment { public Happening Kind; public Vector2 At; }

    public enum Ending : byte { None, Errands, Caught, WrongGuest, Midnight }

    /// <summary>The numbers to tune the game with. Seconds, and metres.</summary>
    public static class Rules
    {
        /// <summary>A minute and a half to midnight.</summary>
        public const float Seconds = 90f;

        // The crowd. Both players count as guests.
        public const int Guests = 30, StayToTheEnd = 10;
        /// <summary>When the first guest goes home, and how long before midnight the last one does.</summary>
        public const float FirstLeaves = 26f, LastLeaves = 6f;

        // Walking. Everybody runs while a pistol is out, so running gives nobody away.
        public const float Walk = 2.3f, Run = 3.9f, Quickness = 14f, TurnSpeed = 620f, Body = 0.36f, Elbows = 2.4f;

        // Errands. The chime comes late, so it isn't always whoever is bowing right now.
        public const int Errands = 3;
        public const float ActTime = 1.3f, ChimeSoon = 0.8f, ChimeLate = 3.4f;
        /// <summary>After a chime, the next errand doesn't count for this long.</summary>
        public const float LieLow = 14f;

        // The pistol. Shorter than HoldTime is a tap: an errand.
        public const float HoldTime = 0.25f, DrawTime = 1f, AimTime = 3f, HolsterTime = 3f;
        public const float Range = 5.5f, AimCone = 45f, FirstCone = 100f, AimTurn = 420f, AimWalk = 0.3f;
        /// <summary>How long everybody keeps running once it's put away.</summary>
        public const float Afraid = 0.8f;
    }
}
