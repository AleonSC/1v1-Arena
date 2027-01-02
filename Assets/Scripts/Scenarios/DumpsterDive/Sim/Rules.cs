using UnityEngine;

namespace Dump.Sim
{
    /// <summary>What a player is pressing. Move: x right, y ahead. Look: degrees to turn since the last step, y up.</summary>
    public struct Pad
    {
        public Vector2 Move, Look;
        public bool Grab, Hit, Jump, Run;
    }

    /// <summary>A part of a diver that something can hit.</summary>
    public enum Limb : byte { None, Head, Body, LeftArm, RightArm, LeftLeg, RightLeg }

    public enum Happening : byte
    {
        /// <summary>What: the kind of rubbish.</summary>
        Grabbed, LetGo, Thrown, Landed,
        /// <summary>Who: whoever got it. What: the limb.</summary>
        Struck, Punched,
        /// <summary>A punch at nothing, and one that sent rubbish flying.</summary>
        Whiffed, Swatted,
        /// <summary>Who: whoever is being held.</summary>
        Held, Freed,
        Floored, Slipped, UpAgain, Splashed, Jumped, KnockedLoose,
        Pressed, NothingIn,
        /// <summary>What: the kind of rubbish that went into the fire.</summary>
        Burnt,
        /// <summary>Somebody burnt a banana. What: how many they have now.</summary>
        Scored,
        /// <summary>The first time anyone lays a hand on a banana.</summary>
        Found,
        LastMinute,
    }

    /// <summary>Something that happened, for the picture and the sound to react to. Way: which way it was going.</summary>
    public struct Moment { public Happening Kind; public int Who, What; public Vector3 At, Way; }

    /// <summary>The numbers to tune the game with. Seconds, metres, kilos and degrees; balance and grips go from 0 to 1.</summary>
    public static class Rules
    {
        public const int Bananas = 5, ToWin = 3;
        /// <summary>For the last minute, everyone is told where the bananas are.</summary>
        public const float Seconds = 240f, Hints = 60f;

        // Wading about. Rubbish against the legs slows a diver down.
        public const float Walk = 4.3f, Run = 6.1f, Back = 0.75f, JumpSpeed = 4.6f, Gravity = 13f, Quickness = 11f, AirQuickness = 2.2f;
        public const float Body = 0.32f, Tall = 1.75f, Eye = 1.60f, StepUp = 0.44f, LoadSlow = 0.05f, UphillSlow = 0.42f, WeightSlow = 0.022f;
        /// <summary>How deep feet sink into loose rubbish.</summary>
        public const float Sink = 0.34f;
        public const float LookUp = 80f, LookDown = 84f;

        // Hands.
        public const float Reach = 2.4f, FoeReach = 1.95f, PunchReach = 1.85f, ButtonReach = 2.3f;
        /// <summary>How long a grab keeps feeling about for something, and how far beside the crosshair.</summary>
        public const float GrabFor = 0.3f, GrabSlack = 0.10f;
        /// <summary>A banana can hardly be missed.</summary>
        public const float BananaSlack = 0.14f;
        public const float PunchEvery = 0.36f, GripBack = 0.22f;

        // Throwing. Light things leave the hand at ThrowSpeed, heavy ones slower; a tap throws at ThrowTap of that.
        public const float ThrowSpeed = 16f, ThrowWeight = 9f, ThrowTap = 0.55f, ChargeTime = 0.5f, Tap = 0.16f, ThrowUp = 5f;

        // Being hit. Weight times speed is what costs balance.
        public const float HitLeast = 0.08f, HitPer = 0.0088f, HitMost = 0.72f, HeadTimes = 1.5f, HarmlessBelow = 3f;
        public const float PunchHead = 0.30f, PunchBody = 0.18f, PunchLeg = 0.34f, PunchArm = 0.08f, HoldArm = 0.38f, HoldArmOther = 0.58f;
        public const float BalanceBack = 0.22f, BalanceWait = 1.1f, FloorTime = 1.6f, SafeTime = 1.1f, StumbleTime = 0.8f, StumbleSlow = 0.38f;

        // Holding on to somebody.
        public const float HeldSlow = 0.4f, HolderSlow = 0.55f, Tether = 1.3f, GripTires = 0.2f, GripFights = 0.11f, GripPunched = 0.34f, HoldAgain = 1.3f;

        // The incinerator: what is in the tray goes in SuckAt seconds after the button. After FireFor it can be pressed again.
        public const float SuckAt = 0.55f, FireFor = 1.7f, FeedTime = 0.4f;
    }

    public static class Geo
    {
        /// <summary>Yaw 0 looks along +z and goes clockwise seen from above.</summary>
        public static Vector3 Way(float yaw, float pitch)
        {
            float c = Mathf.Cos(pitch * Mathf.Deg2Rad);
            return new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad) * c, Mathf.Sin(pitch * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad) * c);
        }
        public static Vector3 Ahead(float yaw) => Way(yaw, 0f);
        public static Vector3 Right(float yaw) => new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad), 0f, -Mathf.Sin(yaw * Mathf.Deg2Rad));
        public static float YawOf(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        public static float PitchOf(Vector3 way) => Mathf.Atan2(way.y, Mathf.Sqrt(way.x * way.x + way.z * way.z)) * Mathf.Rad2Deg;
        public static float Wrap(float a) => Mathf.DeltaAngle(0f, a);
        public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        public static float FlatGap(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return Mathf.Sqrt(x * x + z * z); }
        public static Vector3 Limit(Vector3 v, float most) { float m = v.sqrMagnitude; return m > most * most ? v * (most / Mathf.Sqrt(m)) : v; }

        /// <summary>Turned by `degrees` round an axis one long. Unity's own only works inside Unity, and the rules are also run without it.</summary>
        public static Quaternion Spin(Vector3 axis, float degrees)
        {
            float h = degrees * 0.5f * Mathf.Deg2Rad, s = Mathf.Sin(h);
            return new Quaternion(axis.x * s, axis.y * s, axis.z * s, Mathf.Cos(h));
        }
        public static Quaternion Facing(float yaw, float pitch = 0f) => Spin(Vector3.up, yaw) * Spin(Vector3.right, -pitch);
        public static Quaternion Back(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static Quaternion Mix(Quaternion a, Quaternion b, float t)
        {
            if (a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0f) b = new Quaternion(-b.x, -b.y, -b.z, -b.w);
            return Even(new Quaternion(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t, a.w + (b.w - a.w) * t));
        }
        public static Quaternion Even(Quaternion q)
        {
            float m = q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w;
            if (m < 1e-8f) return Quaternion.identity;
            m = 1f / Mathf.Sqrt(m);
            return new Quaternion(q.x * m, q.y * m, q.z * m, q.w * m);
        }

        /// <summary>How near a look from `eye` along `way` comes to the stick from a to b. along: how far off that is.</summary>
        public static float Miss(Vector3 eye, Vector3 way, Vector3 a, Vector3 b, out float along)
        {
            Vector3 u = b - a, w = eye - a;
            float bb = Vector3.Dot(way, u), c = Vector3.Dot(u, u), d = Vector3.Dot(way, w), e = Vector3.Dot(u, w), den = c - bb * bb;
            float s = c < 1e-6f ? 0f : Mathf.Clamp01(den < 1e-5f ? 0f : (e - bb * d) / den);
            along = Mathf.Max(0f, Vector3.Dot(a + u * s - eye, way));
            return (eye + way * along - (a + u * s)).magnitude;
        }

        /// <summary>The nearest spot to p on the stick from a to b.</summary>
        public static Vector3 On(Vector3 a, Vector3 b, Vector3 p)
        {
            var u = b - a;
            float c = u.sqrMagnitude;
            return c < 1e-8f ? a : a + u * Mathf.Clamp01(Vector3.Dot(p - a, u) / c);
        }
    }

    /// <summary>Chance that comes out the same on every machine for the same seed.</summary>
    public struct Dice
    {
        uint s;
        public Dice(int seed) { s = (uint)seed * 2654435761u ^ 0x9E3779B9u; if (s == 0) s = 1; Next(); Next(); }
        uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public float Value => (Next() >> 8) / 16777216f;
        public float Range(float a, float b) => a + (b - a) * Value;
        public int Below(int n) => (int)(Next() % (uint)n);
    }
}
