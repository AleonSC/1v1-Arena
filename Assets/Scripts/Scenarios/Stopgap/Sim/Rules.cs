using UnityEngine;

namespace Gap.Sim
{
    /// <summary>What a player is pressing. Move: x right, y ahead. Look: degrees to turn since the last step, y up.</summary>
    public struct Pad
    {
        public Vector2 Move, Look;
        public bool Grab, Throw, Turn, Tape, Jump, Run;
    }

    public enum Happening : byte
    {
        /// <summary>What: the kind of junk.</summary>
        Grabbed, SetDown, Thrown,
        /// <summary>Something hit something. What: the kind. Way: how hard, in metres a second, as its length.</summary>
        Landed,
        Turned,
        /// <summary>A strip of tape went on, or would not, or gave way.</summary>
        Taped, NoTape, NothingToTape, Ripped,
        Shoved, Whiffed,
        /// <summary>Who: whoever was hit.</summary>
        Struck,
        Jumped, Sprung, FeetDown,
        /// <summary>Somebody goes over the edge, and is back on the rim.</summary>
        Falling, Back,
        /// <summary>Something cracks under somebody, and gives way. What: the kind. Way.x: how far gone it is, 1 is through.</summary>
        Creaked, Snapped,
        /// <summary>Junk went into the canyon. What: the kind.</summary>
        Lost,
        /// <summary>Something comes down by parachute, and is down. What: the kind.</summary>
        Dropped, Delivered,
        /// <summary>The first time somebody stands on pillar `What` (0 first); 3 is the far rim.</summary>
        Reached,
        /// <summary>The door slams.</summary>
        Relieved,
        LastMinute,
    }

    /// <summary>Something that happened, for the picture and the sound to react to. Way: which way it was going.</summary>
    public struct Moment { public Happening Kind; public int Who, What; public Vector3 At, Way; }

    /// <summary>The numbers to tune the game with. Seconds, metres, kilos and degrees.</summary>
    public static class Rules
    {
        public const float Seconds = 180f, Gravity = 12f;

        // On foot. A running jump must stay shorter than the narrowest gap (Canyon.Gaps).
        public const float Walk = 3.1f, Run = 4.4f, Back = 0.8f, JumpSpeed = 3.4f, JumpAgain = 0.35f, Coyote = 0.09f;
        public const float Weight = 80f, Round = 0.27f, Tall = 1.76f, Eye = 1.60f, StepUp = 0.45f, Tuck = 0.15f, FootWide = 0.13f, Steepest = 0.64f;
        /// <summary>How hard feet can push, in metres a second each second: on the ground, in the air, and knocked off balance.</summary>
        public const float Quick = 15f, QuickInAir = 3f, QuickReeling = 1.6f;
        /// <summary>A load of this many kilos halves the pace.</summary>
        public const float HalfPace = 95f;
        public const float LookUp = 75f, LookDown = 80f;

        // Hands.
        public const float Reach = 2.9f, HoldHigh = 1.0f, HoldAhead = 0.40f, Tail = 0.15f, TailLeast = 0.12f, TailMost = 0.5f;
        /// <summary>Arms this far behind, and not catching up, for LoseAfter seconds let go.</summary>
        public const float LoseAt = 1.6f, LoseAfter = 0.8f;
        /// <summary>How fast somebody can swing what they carry round, in degrees a second.</summary>
        public const float Swing = 260f;
        /// <summary>How hard two arms pull and turn (newtons, newton metres), and how much of its friction something keeps that is heaved along.
        /// Bears: how much of its weight is simply carried. Tugs: how much a load that swings pulls at whoever stands firm.</summary>
        public const float Grip = 1000f, Wrist = 1350f, Heave = 0.3f, Bears = 0.85f, Tugs = 0.2f;

        // Throwing: a push shared out over the weight, but never faster than ThrowMost.
        // Small things reach the other lane.
        public const float ThrowPush = 190f, ThrowTap = 0.35f, ThrowMost = 12.5f, ThrowTime = 0.7f, ThrowBack = 0.4f;
        public const float ShoveReach = 1.9f, ShoveAgain = 0.8f, ShoveFoe = 3.4f, ShovePush = 95f;
        /// <summary>A knock that changes somebody's speed by this much sets them reeling, for up to ReelMost seconds.</summary>
        public const float ReelFrom = 0.55f, ReelPer = 0.38f, ReelMost = 1.1f, DropFrom = 1.9f, KnockTimes = 1.5f;

        // Planks crack under whoever stands over the gap: with the weight times the leverage, and hardly at all under somebody who
        // stands still. Bend: the newton metres that count as one.
        public const float Bend = 860f, StandingWears = 0.05f;

        /// <summary>Strips of tape at the start and at most, and how many things can be taped into one.</summary>
        public const int Tape = 4, TapeMost = 6, MostTaped = 5;
        /// <summary>How far from the end of what they hold somebody can tape something to it.</summary>
        public const float TapeReach = 1.7f;

        // Laying a bridge. Lap: how much of it has to lie on either side. FromEdge: how far from the edge it can be let go of.
        public const float Lap = 0.15f, LapMost = 0.7f, FromEdge = 2.4f, AimOff = 1.5f;
        /// <summary>How long it takes to slide into place, and how much longer for each metre.</summary>
        public const float LayTime = 0.28f, LayMore = 0.07f;

        // Over the edge: how deep somebody is before they are given up, and how long until they are back.
        public const float Deep = 13f, Climb = 0.9f, LetGoBelow = 1.6f, Gone = 26f;

        // The supply plane: when it first comes, how often after that, and how fast its junk floats down.
        public const float FirstDrop = 11f, DropEvery = 15f, Float = 3.4f, DropHigh = 19f;
        public const int MostThings = 44;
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
        public static Quaternion Turn(Vector3 axis, float degrees)
        {
            float h = degrees * 0.5f * Mathf.Deg2Rad, s = Mathf.Sin(h);
            return new Quaternion(axis.x * s, axis.y * s, axis.z * s, Mathf.Cos(h));
        }
        public static Quaternion Facing(float yaw, float pitch = 0f) => Turn(Vector3.up, yaw) * Turn(Vector3.right, -pitch);
        public static Quaternion Back(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static float Alike(Quaternion a, Quaternion b) => Mathf.Abs(a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w);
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
