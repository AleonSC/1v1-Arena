using UnityEngine;

namespace Crash.Sim
{
    /// <summary>What a player is pressing. The same buttons as Controls.Fps.</summary>
    public struct Pad
    {
        public Vector2 Move, Look;
        /// <summary>Fire is the click, Hold whether the button is still down: that makes it a heavy stab.</summary>
        public bool Fire, Hold, Aim, Crouch, Sprint;
        /// <summary>Online: the time of the moment that was on the joiner's screen when they clicked, or 0. A jab is meant for what they saw.</summary>
        public float Saw;
    }

    public enum Part { Head, Chest, Belly, ArmR, ArmL, LegR, LegL }

    public enum Happening : byte
    {
        None, Footstep, Drag, Jab, Whiff, Stab, Block, Clash, Beat, Thunk, LimbLost, KnifeSwapped, ShieldDropped, ShieldUp, ShieldBroken, Winded, Bump, Down, TimeUp,
        Parry, Feint, Stumble, SledAlarm, SledGo, SledHit, SledStop, // CrashState has room for 32
    }

    /// <summary>Something that happened, for the picture and the sound to react to.</summary>
    public struct Moment
    {
        public Happening Kind;
        /// <summary>Whose doing it is, or on a Stab, LimbLost, Down, Stumble or SledHit, who it happened to. On a Thunk, who stabbed.</summary>
        public int Who;
        /// <summary>The body part, or on a Thunk or Bump which dummy.</summary>
        public int What;
        /// <summary>On a Stab: the bone it went into, and where on that bone (see Pose.Local).</summary>
        public int Bone;
        public Vector3 Spot;
        /// <summary>Where, and the way the blade was going.</summary>
        public Vector3 At, Way;
    }

    /// <summary>The numbers to tune the game with.</summary>
    public static class Rules
    {
        public const float Seconds = 120f;

        // Getting about.
        public const float Radius = 0.29f, WalkSpeed = 2.5f, SprintFactor = 1.3f, CrouchFactor = 0.6f, GuardFactor = 0.72f, JabFactor = 0.55f, BackFactor = 0.82f, SideFactor = 0.92f;
        public const float SprintTime = 1.7f, RestTime = 4.5f, RestWait = 0.7f, CrouchTime = 0.2f;

        // Aiming: the pointer moves freely inside a window of the view. Past `Soft` the view follows it, and it can't get further than `Hard`.
        public const float SoftX = 6f, SoftY = 5f, HardX = 15f, HardY = 11f, Follow = 5f, LookUp = 55f, LookDown = 68f;

        // The knife.
        public const float Windup = 0.15f, Thrust = 0.115f, Hold = 0.06f, Recover = 0.27f, Recoil = 0.7f, SwapTime = 0.9f;
        public const float Blade = 0.3f, Deep = 0.075f, BladeSize = 0.075f;
        /// <summary>What a jab costs in breath. With less than ShortBreath left they get slower and weaker, up to this much.</summary>
        public const float JabBreath = 0.14f, ShortBreath = 0.4f, BreathSlow = 0.8f, BreathWeak = 0.45f;
        /// <summary>A knife that is held still is only knocked aside for a moment.</summary>
        public const float BeatTime = 0.3f;
        /// <summary>A parry, a stab at a knife that is on its way, is quicker than a jab. It throws the other's knife and shield aside for this long, and has the hand back soon.</summary>
        public const float ParryWindup = 0.045f, ParryThrust = 0.07f, ParryTime = 0.85f, ParryBack = 0.14f;
        /// <summary>A heavy stab: how long the button has to stay down after the windup, and what all of that adds to the wound, to what a block costs, to the shove and to its own breath.</summary>
        public const float ChargeTime = 0.42f, HeavyHurt = 0.6f, HeavyBlock = 4f, HeavyShove = 2.4f, HeavyBreath = 0.07f;
        /// <summary>How soon the hand is back from a stab that was called off.</summary>
        public const float FeintBack = 0.13f;
        /// <summary>How long a click waits for the hand to be free, and how close by the clicked spot the blade has to come.</summary>
        public const float Patience = 0.35f, Graze = 0.04f;
        /// <summary>How far next to someone the pointer may be and still be on them.</summary>
        public const float Beside = 0.03f;
        /// <summary>What a stab takes from the vitals (which start at 1), by part.</summary>
        public static readonly float[] Vital = { 0.18f, 0.135f, 0.115f, 0.03f, 0.03f, 0.035f, 0.035f };
        /// <summary>What it takes from a limb, which is lost at 1: three stabs for a leg, four for an arm.</summary>
        public const float LegHurt = 0.34f, ArmHurt = 0.255f;

        // The shield.
        public const float ShieldSize = 0.165f, ShieldSlack = 0.025f, BlockCost = 0.07f, BlockedCost = 0.06f, BrokenTime = 1.1f;

        // What injuries do.
        public const float ArmSway = 5.2f, ArmSlow = 0.75f, ArmWeak = 0.3f, LegSlow = 0.33f, LostLeg = 0.5f, KneesSpeed = 0.42f;
        /// <summary>A stab in the leg makes them stumble for so long: no knife, no shield. Then they are steady for a while.</summary>
        public const float StumbleTime = 0.62f, StumbleRest = 2.6f, StumbleSlow = 0.35f;
        /// <summary>What the sled takes from the vitals, how long it knocks someone off their feet, and how hard it throws them aside.</summary>
        public const float SledHurt = 0.4f, SledStumble = 1f, SledThrow = 6f;
        /// <summary>Legs hurt more than this don't sprint.</summary>
        public const float SprintHurt = 0.5f;

        public static readonly string[] PartNames = { "head", "chest", "belly", "right arm", "left arm", "right leg", "left leg" };
        public static bool IsArm(int part) => part == (int)Part.ArmR || part == (int)Part.ArmL;
        public static bool IsLeg(int part) => part == (int)Part.LegR || part == (int)Part.LegL;
    }
}
