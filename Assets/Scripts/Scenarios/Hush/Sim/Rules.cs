using UnityEngine;

namespace Hushed.Sim
{
    /// <summary>What a player is pressing. The same buttons as Controls.Fps.</summary>
    public struct Pad
    {
        /// <summary>x = right, y = ahead, no longer than 1. Look: degrees to turn, x = right, y = up.</summary>
        public Vector2 Move, Look;
        public bool Fire, Ready, Hurry, Press;
    }

    public enum Phase : byte { Station, Boarding, Train }
    public enum How : byte { None, Shot, Caught, Knifed, NextStop }

    /// <summary>What somebody on the platform is up to.</summary>
    public enum Mood : byte { Calm, Phone, Curious, Scared, Hurt }

    /// <summary>What a player with a knife is doing. Wind turns into a Slash or a Stab: that depends on when the button is let go.</summary>
    public enum Act : byte { None, Wind, Slash, Stab, Guard, Dodge, Recoil, Hurt, Stagger, Lock, Down }

    public enum Happening : byte
    {
        None, Shot, Reload, Reloaded, HitRival, HitInnocent, HitWall, Smash, Noticed, Warned, Caught, Bandaged, Bump, TrainComing, TrainGone,
        LastTrain, Boarding, Knives, Swing, Thrust, Cut, Stabbed, Blocked, Parried, Clash, Locked, LockWon, Dodge, LightsOut, Down, NextStop,
    }

    /// <summary>Something that happened, for the picture and the sound to react to.</summary>
    public struct Moment
    {
        public Happening Kind;
        /// <summary>Who did it. On HitRival, Cut, Stabbed, Down, Caught: who it happened to.</summary>
        public int Who;
        /// <summary>Which person or fixture, or how much of it.</summary>
        public int What;
        public Vector3 At, Way;
    }

    /// <summary>The numbers to tune the game with. Seconds, metres and degrees; health goes from 100 to 0, attention from 0 to 1.</summary>
    public static class Rules
    {
        // ---- how long it takes
        /// <summary>The platform, the walk on to the train, and the ride to the next stop.</summary>
        public const float StationSeconds = 50f, BoardingSeconds = 3f, TrainSeconds = 47f, Seconds = StationSeconds + BoardingSeconds + TrainSeconds;

        // ---- the platform
        public const int People = 52, Police = 2, Sitters = 6;
        public const float Stroll = 1.75f, Hurry = 3.7f, ReadyWalk = 1.15f, Quickness = 11f, Body = 0.26f, Tall = 1.76f;
        public const float LookUp = 40f, LookDown = 45f;

        // The pistol: how far shots stray, in degrees.
        public const float ReadyStill = 1.5f, ReadyStroll = 3.4f, HipStill = 4f, HipStroll = 5.5f, HurryStray = 9.5f, Kick = 3.4f, Settle = 5.5f, Loosen = 24f, MostStray = 10f;
        public const float Again = 0.7f, ReloadTime = 1.8f, Bullet = 34f;
        /// <summary>After a hit the coat's lining holds for a moment: a shot in that time doesn't count.</summary>
        public const float Lining = 3.5f;
        public const int Magazine = 6;

        // Trains that don't stop. While one roars through, nobody notices anything.
        public const float FirstTrain = 12f, TrainEvery = 16f, TrainJitter = 1.5f, Warning = 6f, Roar = 4.4f, LoudFrom = 0.5f, LoudTo = 3.9f;
        public const int Trains = 2;
        /// <summary>The last one stops, this long before everybody gets on.</summary>
        public const float LastTrain = 5f;

        // Attention. What each witness adds: for a shot at once, for the rest every second.
        public const float SeenShot = 0.07f, HeardShot = 0.03f, ShotAlone = 0.02f, SeenHurry = 0.032f, SeenBlood = 0.013f, SeenReady = 0.022f;
        public const float InnocentHit = 0.45f, SmashNear = 0.16f, SmashReach = 3.2f, BumpCost = 0.03f, PoliceCount = 2.5f;
        /// <summary>How fast it is forgotten, once nothing odd has happened for a while; twice that while nobody is looking.</summary>
        public const float Forget = 0.032f, ForgetWait = 1.4f, Warn = 0.7f;
        public const float SeeFar = 10f, SeeWide = 58f, PhoneFar = 1.7f, HearNear = 2.4f, BloodFar = 5.5f, ReadyFar = 3.4f;
        public const float TurnReach = 9.5f, CuriousTime = 3.6f, ScareReach = 7f, ScareTime = 4.5f;

        /// <summary>How long a wound has to be pressed, standing still, and how much of it that mends.</summary>
        public const float PressTime = 2f, Mend = 22f;

        // ---- the train
        /// <summary>Nobody gets on with less health than this.</summary>
        public const float AtLeast = 50f;
        public const float KnifeWalk = 1.9f, GuardWalk = 1.0f, KnifeQuick = 13f, Apart = 0.62f;
        /// <summary>Let go of the button before WindTime and it's a slash, which lands SlashTime after the press. Keep holding and it's a stab, at StabTime.</summary>
        public const float WindTime = 0.22f, SlashTime = 0.31f, StabTime = 0.64f, SlashAfter = 0.24f, StabAfter = 0.42f;
        public const float SlashReach = 1.45f, StabReach = 1.75f, Lunge = 2.6f, SlashHurt = 9f, StabHurt = 20f, ThroughGuard = 0.8f;
        public const float ParryWindow = 0.17f, GuardUp = 0.06f, StaggerTime = 0.85f, RecoilTime = 0.34f, HurtTime = 0.3f, Shove = 1.7f, FreeHurt = 1.25f;
        public const float DodgeTime = 0.36f, DodgeSpeed = 4.6f, SafeFrom = 0.02f, SafeTo = 0.27f;
        // Breath: 1 is full. Out of it, everything takes longer.
        public const float SlashCost = 0.11f, StabCost = 0.2f, BlockCost = 0.2f, DodgeCost = 0.3f, GuardDrain = 0.1f, Breathe = 0.34f, BreatheWait = 0.45f, Winded = 1.4f;
        // Both stab at once: the knives lock, and whoever hammers the button faster wins. Presses count from LockReady on: first both have to see what's going on.
        public const float LockTime = 3.6f, LockReady = 0.75f, LockPush = 0.09f, LockHurt = 20f;
        // Tunnels without lights.
        public const float DarkFirst = 9f, DarkEvery = 10f, DarkFor = 1.7f;
    }

    /// <summary>Sums with angles: degrees, clockwise from above, 0 = along +z. No calls into the engine, so that the tests run anywhere.</summary>
    public static class Geo
    {
        public static float YawOf(Vector2 d) => Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
        public static Vector2 Heading(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        public static Vector2 RightOf(float yaw) => new Vector2(Mathf.Cos(yaw * Mathf.Deg2Rad), -Mathf.Sin(yaw * Mathf.Deg2Rad));
        public static Vector3 Way(float yaw, float pitch)
        {
            float c = Mathf.Cos(pitch * Mathf.Deg2Rad);
            var h = Heading(yaw);
            return new Vector3(h.x * c, Mathf.Sin(pitch * Mathf.Deg2Rad), h.y * c);
        }
        /// <summary>-180 to 180.</summary>
        public static float Wrap(float a) { a %= 360f; return a > 180f ? a - 360f : a < -180f ? a + 360f : a; }
        public static float Towards(float a, float b, float most) => Wrap(a + Mathf.Clamp(Wrap(b - a), -most, most));
        public static Vector3 Up(Vector2 p, float h) => new Vector3(p.x, h, p.y);
        public static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
        /// <summary>How far p is from the line between a and b.</summary>
        public static float Off(Vector2 p, Vector2 a, Vector2 b, out float along)
        {
            var d = b - a;
            along = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(d.sqrMagnitude, 1e-8f));
            return (p - a - d * along).magnitude;
        }
    }
}
