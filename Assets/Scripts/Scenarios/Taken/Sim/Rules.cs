using UnityEngine;

namespace Abduction.Sim
{
    /// <summary>What a player is pressing. The same buttons as Controls.Fps.</summary>
    public struct Pad
    {
        public Vector2 Move, Look;
        public bool Fire, Jump, Reload, Aim, Crouch;
    }

    public enum Happening : byte
    {
        None,
        // In the air.
        Ripped, Taken, Cow, Tagged, Spilled, NoRoom, LowPower, Landing, Landed,
        // The farmer.
        Step, Rustle, HideIn, HideOut, GotGun, Shot, Click, NoiseSet, NoiseOn, NoiseOff, Wiring, Struggle, Free, Tumble,
        // The alien.
        AlienStep, Leap, Stumble, Ray, RayHit, RayMiss, Pulse, Searching, Empty, Found, Grabbed, Dazzled, Downed, Startled, Tracker, Heard, NotYet,
        // The end.
        Abducted, Stolen, Dawn,
    }

    /// <summary>Something that happened, for the picture and the sound to react to. What: a roof, hideout, cow or noise number, if it has one.</summary>
    public struct Moment { public Happening Kind; public Vector2 At; public float What; }

    /// <summary>The numbers to tune the game with.</summary>
    public static class Rules
    {
        public const float Seconds = 180f;

        // ---- The ship in the air. The battery is the only clock up there; it runs from 100 to 0.
        public const float High = 13f, FlySpeed = 11f, FlyPush = 13f, BeamSpeed = 5.5f, BeamReach = 2.3f;
        public const float FlyDrain = 1.9f, BeamDrain = 2.1f, HeatDrain = 1.5f, CowGain = 11f;
        /// <summary>How steeply the pilot can look down, in degrees.</summary>
        public const float PilotLow = 44f, PilotSteep = 72f;
        public const float RoofTime = 1.25f, HideoutTime = 1.05f, CowTime = 0.9f, LiftSlack = 1.2f;
        /// <summary>Seconds in the beam until a tracker sticks to the farmer, how slowly they run in it, and how often it then gives them away.</summary>
        public const float TagTime = 0.8f, BeamDrag = 0.42f, TrackerEvery = 8f;
        public const int TrackerTimes = 5;
        /// <summary>How long landing takes, how much room it needs, and how far the ship will look for it.</summary>
        public const float LandTime = 2.8f, ShipWide = 3.6f, LandReach = 14f, LegsOut = 2.55f;

        // ---- Everybody on foot.
        public const float Radius = 0.36f, StandEye = 1.62f, DuckEye = 0.85f, AlienEye = 1.95f, CornSlow = 0.86f;

        // ---- The farmer.
        public const float RunSpeed = 4.4f, SprintSpeed = 6.3f, SneakSpeed = 2.1f, SprintTime = 4.2f, SprintRest = 9f;
        public const float HideTime = 0.55f, OutTime = 0.3f, UseTime = 0.55f, Reach = 1.25f;
        /// <summary>A hideout is as warm as whoever is in it after so long, and shows up in a heat pulse once it is this warm.</summary>
        public const float WarmTime = 17f, WarmShows = 0.6f;
        public const float TorchTime = 6.5f, TorchRest = 15f, TorchRange = 11f, TorchAngle = 13f, GlareTime = 0.5f;
        public const int Shells = 2;
        public const float GunRange = 9f, GunAngle = 13f;
        /// <summary>Getting the parked ship to fly without its pilot. What's done stays done.</summary>
        public const float WireTime = 6f, WireReach = 1.7f;
        /// <summary>Button presses to get loose: the first time, and how many more each time after.</summary>
        public const float LooseFirst = 13f, LooseMore = 6f, LooseSlack = 1.5f, SafeTime = 2.6f, RushTime = 2.4f, RushFactor = 1.25f;

        // ---- Noise. How far off the alien hears things, in metres.
        public const float HearRun = 12f, HearSprint = 18f, HearHide = 9f, HearCorn = 4f, HearWiring = 60f, Cover = 15f;
        public const float NoiseDelay = 5f, NoiseTime = 13f, NoiseWait = 25f;

        // ---- The alien on foot.
        public const float AlienSpeed = 4.9f, DragSpeed = 2.35f, GrabReach = 1.55f, SearchTime = 0.85f, SearchReach = 1.45f;
        public const float LeapSpeed = 11f, LeapTime = 0.32f, LeapWait = 5f, StumbleTime = 0.7f, StumbleFactor = 0.35f;
        public const float RaySpeed = 21f, RayRange = 17f, RayWide = 0.45f, RayWait = 8f, RayStun = 1.3f, RayFactor = 0.22f;
        public const float PulseSpeed = 15f, PulseRange = 19f, PulseWait = 10f, PulseShows = 1.7f;
        public const float DazzleTime = 1.6f, DazzleFactor = 0.3f, DazzleRest = 11f, DownTime = 3.1f, FreeStun = 1.5f, StartleTime = 0.8f;
        /// <summary>How close to the middle of the ship the farmer has to be dragged.</summary>
        public const float ShipReach = 1.3f;
    }
}
