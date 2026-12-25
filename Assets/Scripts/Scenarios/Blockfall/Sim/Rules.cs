using System;
using UnityEngine;

namespace Fall.Sim
{
    /// <summary>What one player holds down, and how far they turned (degrees), for one step.</summary>
    public struct Pad
    {
        public Vector2 Move, Look;
        public bool Jump, JumpHeld, Shove, Aim, Dash;
    }

    public enum Happening
    {
        None,
        /// <summary>A piece came to rest. What: its colour. Way.y: how fast it was.</summary>
        Landed,
        /// <summary>A loose block came to rest.</summary>
        Dropped,
        /// <summary>Full rows start to flash. What: how many.</summary>
        Filled,
        /// <summary>They are gone, and whatever was above comes down. What: how many.</summary>
        Cleared,
        /// <summary>Everything falls faster from now on. What: the level.</summary>
        Level,
        Jumped, Touched, Kicked, Climbed, Dashed,
        /// <summary>Who got shoved. Way: where to.</summary>
        Shoved,
        Whiffed,
        /// <summary>Somebody kicked a block. What: how many kicks it has had.</summary>
        Cracked,
        /// <summary>A block broke. What: its colour.</summary>
        Broke,
        /// <summary>The roof over somebody who has been hiding comes down.</summary>
        Roof,
        /// <summary>The gold block is there, was taken, was squashed.</summary>
        Gold, Taken, Squashed,
        /// <summary>Somebody has called a piece down.</summary>
        Called,
        /// <summary>A block came down right beside somebody, who was pushed out of its way.</summary>
        Close,
        Crushed,
    }

    public struct Moment { public Happening Kind; public int Who, What; public Vector3 At, Way; }

    /// <summary>Every number worth tuning. Metres and seconds; a block is `Cell` wide.</summary>
    public static class Rules
    {
        // The pit: blocks across, and as high as the pile can ever get.
        public const int Wide = 8, High = 26;
        public const float Cell = 2f, Half = Wide * Cell / 2f;

        // Falling. Seconds for one block down go by the level, with the formula of the classic game.
        public const float LevelTime = 12f;
        /// <summary>However high the level, a block down never takes less than this.</summary>
        public const float Quickest = 0.036f;
        /// <summary>How much of a beat pieces are on the move at most, in seconds; for the rest they hang still.</summary>
        public const float MoveTime = 0.42f;
        /// <summary>Blocks above the floor, and at least so many above the pile, where pieces turn up.</summary>
        public const int From = 16, Clear = 10;
        /// <summary>Seconds between two pieces at level 1, how much shorter that gets each level, and the shortest.</summary>
        public const float Every = 1.35f, EveryLess = 0.105f, EveryLeast = 0.34f;
        /// <summary>A piece stops chasing whoever it is after when it has this long left to fall.</summary>
        public const float Commit = 1.7f;
        /// <summary>Of a round of pieces, how many come for each player and how many go where they fill rows.</summary>
        public const int Hunters = 1, Builders = 2;

        // Rows, and blocks that have lost their hold.
        public const float FlashTime = 0.75f, LooseFall = 26f, LooseMost = 22f;

        // The runners.
        public const float Slim = 0.3f, Tall = 1.7f, Low = 0.85f, Eye = 1.55f;
        public const float Run = 8f, Jump = 9.4f, Gravity = 24f, MostFall = 28f;
        public const float OnGround = 80f, InAir = 28f, Drift = 4f;
        /// <summary>The highest edge above the feet that can be caught.</summary>
        public const float Reach = 1.4f;
        public const float ClimbSpeed = 8.5f, WallTime = 1.1f, WallSpeed = 9f, KickUp = 9.2f, KickOut = 6.5f, KickClimb = 9.4f, WallGap = 0.12f;
        public const float DashSpeed = 16f, DashTime = 0.17f, DashEvery = 2f;
        /// <summary>A block that only catches this much of somebody pushes them aside; more, and they are under it.</summary>
        public const float Nudge = 0.42f;

        // Shoving, and kicking blocks to bits.
        public const float ShoveReach = 2.1f, ShoveWide = 0.55f, ShoveEvery = 0.75f, ShoveOut = 11f, ShoveUp = 3.6f, Stagger = 0.4f, KickReach = 1.5f;
        public const int Kicks = 3;

        // Hiding: under a roof for this long, and it starts to come down. It is shaking for the last `Warn` of it.
        public const float Hide = 3.4f, Warn = 1.7f;

        // The gold block, and what it is good for.
        public const float GoldFirst = 7f, GoldEvery = 9f, GoldReach = 1.25f;
        /// <summary>How fast a called piece comes down, how long it takes to turn up, and how far it can be aimed.</summary>
        public const float SlamSpeed = 32f, SlamWait = 0.3f, AimFar = 24f;

        public const float LookUp = 88f, LookDown = 88f;

        /// <summary>Both under a block within this time of each other, and nobody has won.</summary>
        public const float Together = 0.12f;

        /// <summary>Seconds a piece takes for one block down: a second at level 1, a third of one at 5, a fifteenth at 10.</summary>
        public static float Beat(int level) => Mathf.Max(Quickest, Mathf.Pow(Mathf.Max(0.1f, 0.8f - (level - 1) * 0.007f), level - 1));
        public static int LevelAt(float time) => 1 + Mathf.FloorToInt(Mathf.Max(0f, time) / LevelTime);
        public static float Between(int level) => Mathf.Max(EveryLeast, Every - EveryLess * (level - 1));

        /// <summary>How far down a beat has got, 0 to 1, `t` of the way through it: a drop, then a pause. At speed there is no pause.</summary>
        public static float Ease(float t, float beat)
        {
            float moving = Mathf.Min(1f, MoveTime / beat), k = Mathf.Clamp01(t / moving), pause = Mathf.Clamp01((1f - moving) * 5f);
            return Mathf.Lerp(k, k * k * (3f - 2f * k), pause);
        }
    }

    /// <summary>The clock all pieces fall by.</summary>
    public static class Clock
    {
        /// <summary>Seconds until everything has come down another `far` blocks, `t` of the way through a beat.</summary>
        public static float Until(float far, float t, float beat)
        {
            if (far <= 0f) return 0f;
            float all = Rules.Ease(t, beat) + far, whole = Mathf.Floor(all - 1e-3f), part = all - whole;
            // Ease the other way round, by halving.
            float low = 0f, high = 1f;
            for (int i = 0; i < 9; i++) { float mid = (low + high) / 2f; if (Rules.Ease(mid, beat) < part) low = mid; else high = mid; }
            return Mathf.Max(0f, (whole + high - t) * beat);
        }
    }

    /// <summary>Sums that work without the engine running. Yaw 0 looks along +z, 90 along +x.</summary>
    public static class Geo
    {
        public const float Rad = Mathf.PI / 180f;
        public static Vector3 Ahead(float yaw) => new Vector3(Mathf.Sin(yaw * Rad), 0f, Mathf.Cos(yaw * Rad));
        public static Vector3 Right(float yaw) => new Vector3(Mathf.Cos(yaw * Rad), 0f, -Mathf.Sin(yaw * Rad));
        public static Vector3 Way(float yaw, float pitch) { float c = Mathf.Cos(pitch * Rad); return new Vector3(Mathf.Sin(yaw * Rad) * c, Mathf.Sin(pitch * Rad), Mathf.Cos(yaw * Rad) * c); }
        public static float YawOf(Vector3 v) => Mathf.Atan2(v.x, v.z) / Rad;
        public static float Wrap(float a) => a - 360f * Mathf.Floor((a + 180f) / 360f);
        public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        public static Vector3 Toward(Vector3 a, Vector3 b, float step) { var d = b - a; float m = Mathf.Sqrt(Vector3.Dot(d, d)); return m <= step || m < 1e-6f ? b : a + d * (step / m); }

        /// <summary>Turned to a yaw and a pitch (up is more).</summary>
        public static Quaternion Facing(float yaw, float pitch)
        {
            float a = yaw * Rad / 2f, b = -pitch * Rad / 2f, sa = Mathf.Sin(a), ca = Mathf.Cos(a), sb = Mathf.Sin(b), cb = Mathf.Cos(b);
            return new Quaternion(ca * sb, sa * cb, -sa * sb, ca * cb);
        }
        public static Quaternion Spin(Vector3 axis, float degrees) { float a = degrees * Rad / 2f, s = Mathf.Sin(a); return new Quaternion(axis.x * s, axis.y * s, axis.z * s, Mathf.Cos(a)); }
        public static Quaternion Back(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static Quaternion Even(Quaternion q) { float m = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w); return m < 1e-8f ? new Quaternion(0f, 0f, 0f, 1f) : new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m); }
        public static Quaternion Mix(Quaternion a, Quaternion b, float t)
        {
            float s = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0f ? -t : t, r = 1f - t;
            return Even(new Quaternion(a.x * r + b.x * s, a.y * r + b.y * s, a.z * r + b.z * s, a.w * r + b.w * s));
        }
    }

    /// <summary>The seven pieces, each in every way it can lie or stand.</summary>
    public static class Shapes
    {
        public const int Count = 7;
        public static readonly string[] Names = { "I", "O", "T", "S", "Z", "J", "L" };

        /// <summary>One way to lie: four blocks, counted from its lowest corner.</summary>
        public sealed class Pose
        {
            public readonly int[] X = new int[4], Y = new int[4], Z = new int[4];
            public int Wide, High, Deep;
            /// <summary>One block high.</summary>
            public bool Flat => High == 1;
        }

        static readonly int[][] plain =
        {
            new[] { 0, 0, 1, 0, 2, 0, 3, 0 }, new[] { 0, 0, 1, 0, 0, 1, 1, 1 }, new[] { 0, 0, 1, 0, 2, 0, 1, 1 }, new[] { 0, 0, 1, 0, 1, 1, 2, 1 },
            new[] { 0, 1, 1, 1, 1, 0, 2, 0 }, new[] { 0, 0, 1, 0, 2, 0, 0, 1 }, new[] { 0, 0, 1, 0, 2, 0, 2, 1 },
        };

        /// <summary>[shape][way]</summary>
        public static readonly Pose[][] All = Build();

        static Pose[][] Build()
        {
            var all = new Pose[Count][];
            for (int s = 0; s < Count; s++)
            {
                var found = new System.Collections.Generic.List<Pose>();
                for (int plane = 0; plane < 3; plane++)
                    for (int turn = 0; turn < 4; turn++)
                        for (int flip = 0; flip < (plane == 0 ? 1 : 2); flip++)
                        {
                            var p = new Pose();
                            for (int i = 0; i < 4; i++)
                            {
                                int a = plain[s][i * 2], b = plain[s][i * 2 + 1];
                                if (flip == 1) a = -a; // seen from behind
                                for (int t = 0; t < turn; t++) { int o = a; a = -b; b = o; }
                                p.X[i] = plane == 2 ? 0 : a; p.Y[i] = plane == 0 ? 0 : b; p.Z[i] = plane == 0 ? b : plane == 2 ? a : 0;
                            }
                            Settle(p.X, out p.Wide); Settle(p.Y, out p.High); Settle(p.Z, out p.Deep);
                            if (!found.Exists(q => Same(p, q))) found.Add(p);
                        }
                all[s] = found.ToArray();
            }
            return all;
        }

        static void Settle(int[] v, out int size)
        {
            int low = Math.Min(Math.Min(v[0], v[1]), Math.Min(v[2], v[3])), top = Math.Max(Math.Max(v[0], v[1]), Math.Max(v[2], v[3]));
            for (int i = 0; i < 4; i++) v[i] -= low;
            size = top - low + 1;
        }

        static bool Same(Pose a, Pose b)
        {
            for (int i = 0; i < 4; i++)
            {
                bool there = false;
                for (int k = 0; k < 4; k++) there |= a.X[i] == b.X[k] && a.Y[i] == b.Y[k] && a.Z[i] == b.Z[k];
                if (!there) return false;
            }
            return true;
        }
    }
}
