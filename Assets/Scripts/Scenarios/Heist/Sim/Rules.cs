using System;
using System.Collections.Generic;
using UnityEngine;

namespace Robbery.Sim
{
    /// <summary>What a player is pressing. The same buttons as Controls.Fps.</summary>
    public struct Pad
    {
        public Vector2 Move, Look;
        public bool Fire, Jump, Reload, Aim, Crouch;
    }

    public enum Happening : byte
    {
        None, Footstep, Slide, GlassCut, Taken, CaseAlarm, Spotted, LaserTrip, GrilleDrop, GrilleShut, GrilleOpen, Smoke, Blackout, PowerBack,
        DartFired, DartHit, DartMissed, Lunge, Stumble, Flashbang, Busted, Dropped, PickedUp, Recovered, Lockdown, ExitForced, Escaped, ScreenOn, ScreenNext, Denied, TimeUp,
    }

    /// <summary>Something that happened, for the picture and the sound to react to. What: a loot, room or door number, if it has one.</summary>
    public struct Moment { public Happening Kind; public Vector2 At; public float What; }

    /// <summary>The numbers to tune the game with.</summary>
    public static class Rules
    {
        public const float StealSeconds = 180f, EscapeSeconds = 45f;
        /// <summary>How much the thief must carry out, in millions. The Star is worth two.</summary>
        public const int Need = 4;
        public const int OnShow = 6; // the Star and this many less one

        public const float Radius = 0.36f, StandTall = 1.75f, DuckTall = 0.95f, StandEye = 1.62f, DuckEye = 0.82f, GuardEye = 1.7f;

        // The thief.
        public const float RunSpeed = 5.1f, SneakSpeed = 2.5f, CutSpeed = 0f, SlideSpeed = 9f, SlideTime = 0.62f, SlideWait = 4f, RushTime = 3.2f, RushFactor = 1.35f;
        public const float CutTime = 2.3f, StarTime = 4.2f, Reach = 1.45f, ExitTime = 2.2f, ExitReach = 1.7f;
        public const int Smokes = 2, Flashbangs = 2;
        public const float SmokeRadius = 3.1f, SmokeTime = 6.5f, BlackoutTime = 7f, TorchOutTime = 1.6f;

        // The guard.
        public const float GuardSpeed = 5.2f, LungeSpeed = 9.6f, LungeTime = 0.35f, LungeWait = 4f, StumbleTime = 0.75f, StumbleFactor = 0.35f, GrabReach = 1.15f, FireGrabReach = 1.4f;
        public const float DartSpeed = 21f, DartRange = 10f, DartWait = 7f, StunTime = 1.1f, StunFactor = 0.52f, DazedTime = 3f, DazedFactor = 0.3f;
        public const float LockTime = 5f, LockWait = 26f, GrilleFall = 0.9f, GrilleRise = 1.2f;

        // The building.
        public const float WatcherRange = 10.5f, WatcherHalfAngle = 25f, SweepSeconds = 7f, SpotTime = 0.6f, SpotDuckTime = 1.5f;
        public const float CaseAlarmDelay = 3.5f, AlertTime = 4f, HearRange = 8f, StepLength = 1.5f;
        /// <summary>The lowest laser across the rotunda's doors: duck or slide and it goes over your head.</summary>
        public static readonly float[] LaserHeights = { 1.12f, 1.5f, 1.9f };
        public static readonly int[] LaserDoors = { 2, 3, 7, 10 };
    }
}
