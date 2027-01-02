using UnityEngine;

namespace Cursed.Sim
{
    /// <summary>What a player is pressing. The same buttons as Controls.Fps.</summary>
    public struct Pad
    {
        public Vector2 Move, Look;
        public bool Fire, Jump;
        /// <summary>The wave that shows everyone, and what only the cursed one or only the other one can do.</summary>
        public bool Pulse, Trick;
    }

    public enum Happening : byte
    {
        None, Footstep, Lunge, Missed, Passed, Slam, Rattle, Burst, Creak, Swing, ItStep, Lightning, Chime, Caught, Midnight,
        Pulse, Freeze, Sprint,
    }

    /// <summary>Something that happened, for the picture and the sound to react to. What: a player or door number, if it has one.</summary>
    public struct Moment { public Happening Kind; public Vector2 At; public float What; }

    /// <summary>The numbers to tune the game with.</summary>
    public static class Rules
    {
        /// <summary>It's two minutes to midnight.</summary>
        public const float Seconds = 120f;

        public const float Radius = 0.36f, Eye = 1.62f;

        // The two players. Whoever is cursed is the faster one, or the curse would never move on.
        public const float FreeSpeed = 4.8f, CursedSpeed = 5.9f, CursedPerSecond = 0.03f, CursedMost = 6.7f, Sideways = 0.92f, Backwards = 0.72f;
        public const float LungeSpeed = 9.5f, LungeTime = 0.24f, LungeWait = 1.3f, Reach = 1.35f, MissTime = 0.55f, MissFactor = 0.4f;

        // Once it's passed on.
        public const float SafeTime = 4f, RushTime = 2.4f, RushFactor = 1.22f, ShockTime = 0.6f, ShockFactor = 0.35f, DazedFactor = 0.72f, PauseTime = 2f;

        // What walks. It stands still at first, then it's slow. It hurries more towards midnight, and the longer the same player keeps the curse. So do they.
        public const float WakeTime = 5f, ItSlow = 1.1f, ItFast = 2.6f, ItPerSecond = 0.03f, ItMost = 4.2f, ItReach = 0.85f;

        // What they can do now and then. A pulse goes out from whoever sends it, and shows them their rival and it, through walls, once it has got there.
        public const float PulseTime = 4f, PulseWait = 15f, PulseSpeed = 22f;
        // The cursed one can stop it for a moment, and the other one can run.
        public const float FreezeTime = 2.5f, FreezeWait = 16f, FreezeReach = 8f, SprintTime = 1.8f, SprintWait = 14f, SprintFactor = 1.4f;

        // Doors.
        public const float SlamReach = 1.9f, SlamTime = 0.13f, BurstTime = 0.18f, SwingTime = 1.6f, PushTime = 0.6f, StaysShut = 8f, BrokenTime = 3f;

        public const float LightningEvery = 13f, LightningTime = 0.7f;
    }
}
