using UnityEngine;

namespace Derelict.Sim
{
    /// <summary>What a player is pressing. The same buttons as Controls.Fps.</summary>
    public struct Pad
    {
        public Vector2 Move, Look;
        public bool Fire, Hold, Reload, Aim, Crouch;
    }

    public enum Happening : byte
    {
        None, Footstep, DoorShut, DoorOpen, Crushed, Prying, Forced, Steam, Klaxon, Blown, Sealed, Sweep, Denied, LightsOut, LightsOn,
        Blackout, PowerBack, Cranking, WrongRoom, Found, Patched, Decoy, Scalded, Choking, Spaced, Killed, TimeUp,
    }

    /// <summary>Something that happened, for the picture and the sound to react to. What: a device, room or booth number, if it has one.</summary>
    public struct Moment { public Happening Kind; public Vector2 At; public float What; }

    /// <summary>The numbers to tune the game with.</summary>
    public static class Rules
    {
        public const float Seconds = 180f;

        // The intruder.
        public const float Radius = 0.32f, StandTall = 1.75f, DuckTall = 0.95f, StandEye = 1.62f, DuckEye = 0.8f;
        public const float RunSpeed = 4f, CrawlSpeed = 2f, BootSpeed = 1.5f, StepLength = 1.5f;
        public const float Health = 100f, PatchHealth = 40f, PatchTime = 0.8f;
        public const float DoorTime = 2.2f, VentTime = 1.5f, HatchTime = 6.5f, HatchSlack = 0.12f, Reach = 1.35f;
        /// <summary>How long the magnetic boots hold in a wind, and how long they take to charge again.</summary>
        public const float GripTime = 3.2f, GripCharge = 6f;
        public const int Decoys = 2;
        public const float DecoyTime = 9f;

        // The operator's screen.
        public const float SweepSeconds = 3.2f, CursorPerDegree = 5f, CursorSlow = 70f, CursorFast = 210f, Grab = 13f;

        // Power, out of 100. Opening doors is free, but every shut one drains the ship.
        public const float PowerGain = 6.5f, ShutDrain = 0.7f, DoorCost = 4f, SweepCost = 9f, DarkCost = 12f, SteamCost = 28f, AirlockCost = 36f;
        public const float BlackoutTime = 5f, PowerAfter = 35f;

        // What the ship can do to you.
        public const float DoorMove = 0.45f, JamTime = 9f, CrushHurt = 30f, DarkTime = 10f;
        public const float SteamWarn = 0.5f, SteamTime = 4.5f, SteamHurt = 13f, SteamWait = 14f;
        public const float KlaxonTime = 1.3f, BlowTime = 6f, AirlockWait = 20f, AirlockMove = 0.35f;
        /// <summary>How fast air rushes through each metre of opening, and how hard it pulls.</summary>
        public const float Flow = 11f, Pull = 2.8f, Refill = 0.07f, ThinAir = 0.6f, NoAir = 0.15f, ChokeHurt = 16f;
    }
}
