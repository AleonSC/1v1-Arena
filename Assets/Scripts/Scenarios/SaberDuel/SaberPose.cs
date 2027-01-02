using System;
using UnityEngine;

namespace Saber
{
    /// <summary>
    /// How a duelist stands, seen from their own feet: +Z towards the rival, +X to their right, in metres and degrees.
    /// Kept as rows of numbers, so poses can be added, scaled and blended like colours.
    /// </summary>
    public struct Pose
    {
        /// <summary>Hilt: its middle, and how far the shoulders are turned to the right. Blade: where it points, and how far the body leans forwards.</summary>
        public Vector4 Hilt, Blade;
        /// <summary>Hand: where the left palm is when it's off the hilt, and how much it is (0..1). Trunk: hips down, hips forwards, leaning to the right, whole body turned round.</summary>
        public Vector4 Hand, Trunk;
        /// <summary>Right foot ahead of the left (below 0: behind it), knees drawn up, whole body off the ground, whole body tipped forwards.</summary>
        public Vector4 Legs;

        public Vector3 Grip => Hilt;
        public Vector3 Point => ((Vector3)Blade).normalized;
        public Vector3 Palm => Hand;
        public float Twist => Hilt.w;
        public float Lean => Blade.w;
        public float Off => Mathf.Clamp01(Hand.w);
        public float Drop => Trunk.x;
        public float Fore => Trunk.y;
        public float Side => Trunk.z;
        public float Spin => Trunk.w;
        public float Stance => Legs.x;
        public float Tuck => Legs.y;
        public float Lift => Legs.z;
        public float Tip => Legs.w;

        public static Pose operator +(Pose a, Pose b) => new Pose { Hilt = a.Hilt + b.Hilt, Blade = a.Blade + b.Blade, Hand = a.Hand + b.Hand, Trunk = a.Trunk + b.Trunk, Legs = a.Legs + b.Legs };
        public static Pose operator -(Pose a, Pose b) => a + b * -1f;
        public static Pose operator *(Pose a, float k) => new Pose { Hilt = a.Hilt * k, Blade = a.Blade * k, Hand = a.Hand * k, Trunk = a.Trunk * k, Legs = a.Legs * k };

        /// <summary>From one pose to another. The blade swings round rather than cutting through the middle.</summary>
        public static Pose Mix(Pose a, Pose b, float t)
        {
            t = Mathf.Clamp01(t);
            var p = a * (1f - t) + b * t;
            Vector3 way = Vector3.Slerp(a.Point, b.Point, t);
            p.Blade = new Vector4(way.x, way.y, way.z, p.Blade.w);
            return p;
        }

        public Pose Aimed(Vector3 way) { var p = this; p.Blade = new Vector4(way.x, way.y, way.z, Blade.w); return p; }
        public Pose Moved(Vector3 by) { var p = this; p.Hilt += new Vector4(by.x, by.y, by.z, 0f); return p; }
    }

    /// <summary>A move, drawn: key poses with the frames they fall on, filled in smoothly between.</summary>
    public class Track
    {
        readonly Pose[] frames;
        public int Length => frames.Length - 1;

        public Pose At(float f)
        {
            f = Mathf.Clamp(f, 0f, Length);
            int i = Mathf.Min((int)f, Length - 1);
            return Pose.Mix(frames[i], frames[i + 1], f - i);
        }

        /// <summary>The same with the body a moment ahead of the blade, as in a whip: hips, shoulders, hands, blade.</summary>
        public Pose Whip(float f)
        {
            Pose p = At(f), hips = At(f + 2f), chest = At(f + 1.4f), hands = At(f + 0.6f);
            p.Trunk = new Vector4(hips.Drop, hips.Fore, hips.Side, p.Spin);
            p.Hilt = new Vector4(hands.Hilt.x, hands.Hilt.y, hands.Hilt.z, chest.Twist);
            p.Blade.w = chest.Lean;
            return p;
        }

        public Track(params (int F, Pose P)[] keys)
        {
            int n = keys.Length;
            var slope = new Pose[n];
            for (int i = 1; i < n - 1; i++) slope[i] = Slope(keys[i - 1], keys[i], keys[i + 1]);
            frames = new Pose[keys[n - 1].F + 1];
            for (int i = 0; i + 1 < n; i++)
            {
                float h = keys[i + 1].F - keys[i].F;
                for (int f = keys[i].F; f <= keys[i + 1].F; f++)
                {
                    float t = (f - keys[i].F) / h, t2 = t * t, t3 = t2 * t;
                    frames[f] = keys[i].P * (2f * t3 - 3f * t2 + 1f) + slope[i] * ((t3 - 2f * t2 + t) * h) + keys[i + 1].P * (3f * t2 - 2f * t3) + slope[i + 1] * ((t3 - t2) * h);
                }
            }
        }

        /// <summary>How fast to pass through the middle one of three keys: never so fast that it overshoots.</summary>
        static Pose Slope((int F, Pose P) a, (int F, Pose P) b, (int F, Pose P) c)
        {
            float before = b.F - a.F, after = c.F - b.F;
            float One(float x, float y, float z)
            {
                float s = (y - x) / before, t = (z - y) / after;
                return s * t <= 0f ? 0f : 3f * (before + after) / ((2f * after + before) / s + (after + 2f * before) / t);
            }
            Vector4 Four(Vector4 x, Vector4 y, Vector4 z) => new Vector4(One(x.x, y.x, z.x), One(x.y, y.y, z.y), One(x.z, y.z, z.z), One(x.w, y.w, z.w));
            return new Pose { Hilt = Four(a.P.Hilt, b.P.Hilt, c.P.Hilt), Blade = Four(a.P.Blade, b.P.Blade, c.P.Blade), Hand = Four(a.P.Hand, b.P.Hand, c.P.Hand), Trunk = Four(a.P.Trunk, b.P.Trunk, c.P.Trunk), Legs = Four(a.P.Legs, b.P.Legs, c.P.Legs) };
        }
    }

    /// <summary>
    /// The choreography. To change how a move looks, change its keys here. How long it takes and what it does
    /// is in SaberMoves.cs: an attack should have its blade straight ahead at the first frame it can hit.
    /// </summary>
    public static class Poses
    {
        /// <summary>grip x, y, z, then where the blade points x, y, z.</summary>
        static Pose P(float gx, float gy, float gz, float bx, float by, float bz, float twist = 0f, float lean = 4f, float drop = 0.05f, float fore = 0f, float side = 0f, float spin = 0f,
            float stance = 0.5f, float off = 0f, float px = -0.24f, float py = 1.05f, float pz = 0.1f, float tuck = 0f, float lift = 0f, float tip = 0f)
        {
            var b = new Vector3(bx, by, bz).normalized;
            return new Pose { Hilt = new Vector4(gx, gy, gz, twist), Blade = new Vector4(b.x, b.y, b.z, lean), Hand = new Vector4(px, py, pz, off), Trunk = new Vector4(drop, fore, side, spin), Legs = new Vector4(stance, tuck, lift, tip) };
        }

        /// <summary>Waiting: Player 1 with the point in the other's face, Player 2 with the blade up by the shoulder.</summary>
        public static readonly Pose[] Ready =
        {
            P(0.03f, 1.0f, 0.36f, -0.08f, 0.66f, 0.75f, -14f, 5f, 0.07f),
            P(0.24f, 1.24f, 0.16f, 0.12f, 0.95f, -0.3f, 26f, 3f, 0.07f, stance: -0.5f),
        };

        static readonly Track[] cuts =
        {
            // Slash: from the right shoulder down across to the left hip.
            new Track((0, Ready[0]),
                (6, P(0.27f, 1.44f, 0.08f, 0.42f, 0.72f, -0.55f, 34f, -4f, 0.04f, -0.03f, stance: 0.35f)),
                (10, P(0.2f, 1.44f, 0.28f, 0.5f, 0.85f, 0.15f, 18f, 2f, 0.06f, 0.03f)),
                (13, P(0.05f, 1.22f, 0.48f, 0.16f, 0.3f, 0.94f, -8f, 9f, 0.1f, 0.08f, stance: 0.62f)),
                (16, P(-0.13f, 0.98f, 0.42f, -0.68f, -0.3f, 0.66f, -30f, 13f, 0.13f, 0.1f, -4f, stance: 0.62f)),
                (20, P(-0.22f, 0.9f, 0.26f, -0.93f, -0.3f, 0f, -44f, 12f, 0.13f, 0.08f, -5f, stance: 0.6f)),
                (25, P(-0.2f, 0.93f, 0.24f, -0.9f, -0.1f, 0.05f, -40f, 9f, 0.11f, 0.05f, stance: 0.55f)),
                (32, Ready[0])),
            // Backhand: from the left side, level, back to the right.
            new Track((0, P(-0.2f, 0.93f, 0.24f, -0.9f, -0.1f, 0.05f, -40f, 9f, 0.11f, 0.05f)),
                (6, P(-0.25f, 1.12f, 0.16f, -0.8f, 0.4f, -0.5f, -50f, 3f, 0.08f, 0f, stance: 0.4f)),
                (10, P(-0.15f, 1.2f, 0.36f, -0.88f, 0.35f, 0.35f, -36f, 5f, 0.1f, 0.05f, stance: 0.5f)),
                (13, P(0.02f, 1.22f, 0.5f, -0.2f, 0.14f, 0.97f, -8f, 8f, 0.12f, 0.09f, stance: 0.6f)),
                (16, P(0.2f, 1.2f, 0.42f, 0.74f, 0.08f, 0.66f, 22f, 8f, 0.12f, 0.09f, 3f, stance: 0.6f)),
                (20, P(0.3f, 1.2f, 0.2f, 0.98f, 0.12f, -0.12f, 40f, 6f, 0.11f, 0.06f, 4f, stance: 0.55f)),
                (25, P(0.3f, 1.2f, 0.17f, 0.93f, 0.3f, -0.2f, 38f, 5f, 0.1f, 0.03f, stance: 0.5f)),
                (33, Ready[0])),
            // Spin: right round with the blade held out, and through at the ribs.
            new Track((0, P(0.3f, 1.2f, 0.17f, 0.93f, 0.3f, -0.2f, 38f, 5f, 0.1f, 0.03f)),
                (5, P(0.24f, 1.1f, 0.26f, 0.9f, 0.1f, 0.3f, 30f, 8f, 0.16f, 0f, spin: 50f, stance: 0.3f)),
                (11, P(0.1f, 1.06f, 0.42f, 0.55f, 0.05f, 0.83f, 16f, 10f, 0.18f, 0f, spin: 175f, stance: 0.25f)),
                (17, P(-0.02f, 1.1f, 0.46f, -0.15f, 0.02f, 0.98f, -14f, 9f, 0.16f, 0.03f, spin: 305f, stance: 0.4f)),
                (20, P(0.02f, 1.14f, 0.5f, 0f, 0f, 1f, -6f, 9f, 0.16f, 0.06f, spin: 352f, stance: 0.6f)),
                (23, P(0.2f, 1.1f, 0.42f, 0.74f, -0.06f, 0.66f, 22f, 10f, 0.17f, 0.08f, 4f, 362f, 0.66f)),
                (28, P(0.32f, 1.04f, 0.18f, 0.96f, -0.1f, -0.22f, 44f, 9f, 0.17f, 0.07f, 5f, 360f, 0.66f)),
                (36, P(0.3f, 1.06f, 0.16f, 0.9f, 0.1f, -0.3f, 40f, 7f, 0.14f, 0.04f, 3f, 360f, 0.6f)),
                (50, P(0.03f, 1.0f, 0.36f, -0.08f, 0.66f, 0.75f, -14f, 5f, 0.07f, spin: 360f))),
            // Lunge: drawn back, then the right arm alone all the way out.
            new Track((0, Ready[0]),
                (8, P(0.27f, 1.2f, -0.08f, -0.12f, 0.02f, 1f, 48f, -4f, 0.12f, -0.1f, stance: 0.3f)),
                (14, P(0.25f, 1.24f, 0.1f, -0.1f, 0.03f, 1f, 20f, 4f, 0.13f, 0f, stance: 0.5f, off: 0.3f, px: -0.2f, py: 1.2f, pz: 0.1f)),
                (18, P(0.06f, 1.3f, 0.66f, 0f, -0.02f, 1f, -52f, 16f, 0.27f, 0.12f, stance: 1.0f, off: 1f, px: -0.34f, py: 1.3f, pz: -0.42f)),
                (24, P(0.05f, 1.27f, 0.7f, 0f, -0.05f, 1f, -58f, 19f, 0.3f, 0.14f, stance: 1.02f, off: 1f, px: -0.34f, py: 1.38f, pz: -0.44f)),
                (34, P(0.12f, 1.18f, 0.5f, 0.05f, 0.2f, 0.95f, -34f, 11f, 0.18f, 0.06f, stance: 0.8f, off: 0.7f, px: -0.3f, py: 1.2f, pz: -0.2f)),
                (48, Ready[0])),
            // Chop: right back over the head, held there for a moment, and down.
            new Track((0, Ready[0]),
                (12, P(0.05f, 1.7f, 0.1f, 0.12f, 0.72f, -0.68f, 6f, -7f, 0f, -0.05f, stance: 0.3f)),
                (21, P(0.03f, 1.76f, 0f, 0.1f, 0.12f, -0.99f, 8f, -13f, -0.01f, -0.09f, stance: 0.25f)),
                (25, P(0.02f, 1.76f, 0.16f, 0.04f, 0.8f, -0.6f, 4f, -5f, 0.02f, -0.02f, stance: 0.4f)),
                (28, P(0f, 1.52f, 0.46f, 0f, 0.62f, 0.78f, 0f, 10f, 0.1f, 0.06f, stance: 0.65f)),
                (31, P(0f, 1.12f, 0.52f, 0f, -0.28f, 0.96f, 0f, 22f, 0.2f, 0.1f, stance: 0.72f)),
                (35, P(-0.02f, 0.84f, 0.42f, -0.06f, -0.62f, 0.78f, -4f, 28f, 0.26f, 0.1f, stance: 0.74f)),
                (46, P(-0.02f, 0.84f, 0.4f, -0.06f, -0.55f, 0.83f, -4f, 25f, 0.23f, 0.08f, stance: 0.72f)),
                (62, Ready[0])),
            // Leap: a somersault over the gap that comes down with the blade.
            new Track((0, Ready[0]),
                (6, P(0.2f, 0.86f, 0.14f, 0.3f, 0.1f, -0.95f, 20f, 22f, 0.3f, 0.02f, stance: 0.35f)),
                (9, P(0.16f, 1.1f, 0.2f, 0.2f, 0.4f, -0.9f, 14f, 10f, 0.08f, stance: 0.35f, tuck: 0.2f, lift: 0.1f)),
                (15, P(0.1f, 1.42f, 0.24f, 0.12f, 0.5f, -0.86f, 6f, 16f, 0.1f, stance: 0.2f, tuck: 1f, lift: 0.95f, tip: 80f)),
                (21, P(0.06f, 1.6f, 0.2f, 0.08f, 0.4f, -0.9f, 4f, 14f, 0.08f, stance: 0.2f, tuck: 1f, lift: 1.25f, tip: 220f)),
                (28, P(0.03f, 1.74f, 0.12f, 0.04f, 0.6f, -0.8f, 2f, -4f, 0f, stance: 0.3f, tuck: 0.55f, lift: 0.72f, tip: 345f)),
                (32, P(0f, 1.6f, 0.38f, 0f, 0.88f, 0.48f, 0f, 8f, 0.06f, 0.03f, stance: 0.6f, tuck: 0.15f, lift: 0.18f, tip: 360f)),
                (34, P(0f, 1.44f, 0.48f, 0f, 0.5f, 0.86f, 0f, 16f, 0.2f, 0.06f, stance: 0.76f, tip: 360f)),
                (37, P(0f, 0.98f, 0.5f, 0f, -0.36f, 0.93f, 0f, 30f, 0.38f, 0.08f, stance: 0.85f, tip: 360f)),
                (41, P(-0.02f, 0.72f, 0.42f, -0.06f, -0.5f, 0.86f, -4f, 36f, 0.42f, 0.08f, stance: 0.86f, tip: 360f)),
                (52, P(-0.02f, 0.76f, 0.4f, -0.06f, -0.45f, 0.89f, -4f, 30f, 0.34f, 0.06f, stance: 0.8f, tip: 360f)),
                (69, P(0.03f, 1.0f, 0.36f, -0.08f, 0.66f, 0.75f, -14f, 5f, 0.07f, tip: 360f))),
            // Sweep: down on bent knees, and the blade flat over the floor from right to left.
            new Track((0, Ready[0]),
                (8, P(0.34f, 0.94f, 0.02f, 0.84f, 0.02f, -0.52f, 46f, 12f, 0.2f, -0.03f, stance: 0.45f)),
                (15, P(0.36f, 0.62f, 0.24f, 0.95f, -0.2f, -0.02f, 38f, 30f, 0.4f, 0.02f, 4f, stance: 0.8f)),
                (18, P(0.26f, 0.53f, 0.44f, 0.66f, -0.27f, 0.68f, 20f, 37f, 0.45f, 0.06f, 2f, stance: 0.92f)),
                (21, P(0.06f, 0.5f, 0.55f, 0.04f, -0.28f, 0.96f, -2f, 40f, 0.47f, 0.08f, stance: 0.95f)),
                (25, P(-0.2f, 0.5f, 0.42f, -0.86f, -0.26f, 0.42f, -34f, 37f, 0.46f, 0.08f, -4f, stance: 0.95f)),
                (30, P(-0.3f, 0.56f, 0.24f, -0.95f, -0.2f, -0.18f, -48f, 32f, 0.42f, 0.06f, -5f, stance: 0.9f)),
                (38, P(-0.27f, 0.7f, 0.24f, -0.9f, 0f, 0.1f, -42f, 24f, 0.32f, 0.04f, -3f, stance: 0.8f)),
                (52, Ready[0])),
        };

        /// <summary>The blade thrown overarm: back over the shoulder, let go at Sim.TossAt, and then the open left hand that steers it.</summary>
        public static readonly Track Toss = new Track(
            (0, P(0.1f, 1.18f, 0.36f, -0.1f, 0.95f, 0.1f, 0f, 4f, 0.14f, stance: 0.6f)),
            (9, P(0.34f, 1.64f, -0.14f, 0.14f, 0.4f, -0.9f, 44f, -9f, 0.08f, -0.09f, stance: 0.4f, off: 1f, px: -0.12f, py: 1.36f, pz: 0.5f)),
            (13, P(0.26f, 1.74f, 0.14f, 0.06f, 0.85f, -0.5f, 8f, 3f, 0.1f, 0.03f, stance: 0.6f, off: 1f, px: -0.3f, py: 1.2f, pz: 0.24f)),
            (Sim.TossAt, P(0.1f, 1.46f, 0.56f, 0f, 0.72f, 0.69f, -36f, 15f, 0.2f, 0.11f, stance: 0.84f, off: 1f, px: -0.36f, py: 1.08f, pz: -0.14f)),
            (21, P(0.02f, 1.12f, 0.52f, -0.1f, -0.1f, 0.98f, -40f, 18f, 0.23f, 0.1f, stance: 0.86f, off: 1f, px: -0.32f, py: 1.12f, pz: 0f)),
            (31, P(0.3f, 1.06f, 0.16f, 0.2f, 0.7f, 0.66f, 30f, 7f, 0.16f, 0.04f, stance: 0.74f, off: 1f, px: -0.06f, py: 1.4f, pz: 0.6f)));

        /// <summary>The right hand up to meet the blade, and the pull of it as it lands there.</summary>
        public static readonly Pose Catching = P(0.16f, 1.44f, 0.5f, 0f, 0.86f, 0.5f, -20f, 5f, 0.12f, 0.05f, stance: 0.68f, off: 1f, px: -0.3f, py: 1.14f, pz: 0.16f);
        public static readonly Pose Regripped = P(0.3f, 1.2f, 0.1f, 0.2f, 0.94f, -0.26f, 26f, -3f, 0.14f, -0.03f, stance: 0.6f, off: 0.4f, px: -0.26f, py: 1.14f, pz: 0.2f);

        public static Track Of(int cut) => cuts[cut];

        /// <summary>Where the blade is thrown back to when each of the cuts is blocked.</summary>
        static readonly Pose[] rebounds =
        {
            P(0.22f, 1.3f, 0.24f, 0.5f, 0.85f, 0.1f, 16f, -3f, 0.07f, -0.03f, stance: 0.45f),
            P(-0.2f, 1.2f, 0.26f, -0.75f, 0.6f, 0.2f, -34f, -2f, 0.08f, -0.03f, stance: 0.45f),
            P(-0.14f, 1.16f, 0.3f, -0.8f, 0.3f, 0.5f, -26f, 0f, 0.1f, -0.03f, 0f, 360f, 0.5f),
            P(0.24f, 1.12f, 0.3f, 0.45f, 0.4f, 0.8f, 4f, 2f, 0.14f, 0f, stance: 0.8f, off: 0.8f, px: -0.3f, py: 1.2f, pz: -0.25f),
            P(0.04f, 1.55f, 0.3f, 0.08f, 0.96f, 0.05f, 2f, -5f, 0.06f, -0.02f, stance: 0.6f),
            P(0.04f, 1.45f, 0.34f, 0.08f, 0.96f, 0.15f, 2f, 0f, 0.2f, 0f, stance: 0.75f, tip: 360f),
            P(0.26f, 0.78f, 0.26f, 0.8f, 0.3f, 0.4f, 24f, 14f, 0.32f, -0.02f, stance: 0.7f),
        };

        public static Pose Rebound(int cut) => rebounds[cut];

        /// <summary>
        /// Each cut at the moment it is blocked: stopped short, out in front of whoever holds the guard. The camera looks from
        /// the side, so a blade that went on any further would seem to go right through them.
        /// </summary>
        static readonly Pose[] struck =
        {
            P(0.14f, 1.27f, 0.42f, 0.2f, 0.78f, 0.6f, 6f, 8f, 0.1f, 0.08f, stance: 0.62f),
            P(-0.13f, 1.08f, 0.42f, -0.3f, 0.7f, 0.65f, -24f, 9f, 0.13f, 0.08f, stance: 0.62f),
            P(-0.08f, 0.88f, 0.36f, -0.35f, 0.6f, 0.7f, -18f, 13f, 0.2f, 0.05f, 0f, 352f, 0.64f),
            P(0.1f, 1.2f, 0.48f, 0.05f, 0.5f, 0.86f, -30f, 13f, 0.22f, 0.1f, stance: 0.98f, off: 1f, px: -0.34f, py: 1.32f, pz: -0.34f),
            P(0.02f, 1.42f, 0.42f, 0f, 0.74f, 0.67f, 2f, 13f, 0.12f, 0.08f, stance: 0.7f),
            P(0.02f, 1.42f, 0.42f, 0f, 0.74f, 0.67f, 2f, 15f, 0.26f, 0.08f, stance: 0.8f, tip: 360f),
            P(0.2f, 0.56f, 0.46f, 0.3f, -0.2f, 0.93f, 14f, 37f, 0.45f, 0.06f, 2f, stance: 0.92f),
        };

        public static Pose Struck(int cut) => struck[cut];

        /// <summary>Where the blades cross then: how far to the attacker's right, and how high. They do so an arm's length in front of the guard.</summary>
        static readonly Vector2[] spots = { new Vector2(0.1f, 1.62f), new Vector2(-0.12f, 1.4f), new Vector2(-0.12f, 1.12f), new Vector2(0.02f, 1.5f), new Vector2(0f, 1.84f), new Vector2(0f, 1.82f), new Vector2(0.1f, 0.42f), new Vector2(0f, 1.46f) };

        /// <summary>level: how high the guard is held that they cross on.</summary>
        public static Vector2 Spot(int cut, int level) { level = Fit(cut, level); return level > 0 ? highSpots[cut] : level < 0 ? lowSpots[cut] : spots[cut]; }

        /// <summary>The guard that meets each cut, and one for waiting behind: down on bent knees, both arms out, the blade upright between them and the other one.</summary>
        static readonly Pose[] guards =
        {
            P(-0.08f, 1.12f, 0.44f, -0.26f, 0.92f, 0.28f, -20f, 4f, 0.16f, -0.04f, stance: 0.74f),
            P(0.17f, 0.98f, 0.44f, 0.24f, 0.93f, 0.26f, 12f, 5f, 0.19f, -0.04f, stance: 0.78f),
            P(0.12f, 1.46f, 0.38f, 0.1f, -0.8f, 0.5f, 8f, 3f, 0.13f, -0.05f, stance: 0.8f), // point down, hands up
            P(0.1f, 1.02f, 0.42f, -0.2f, 0.9f, 0.38f, 2f, 2f, 0.18f, -0.07f, stance: 0.8f),
            P(0.18f, 1.38f, 0.4f, -0.5f, 0.74f, 0.4f, 6f, -4f, 0.22f, -0.05f, stance: 0.82f),
            P(0.18f, 1.36f, 0.4f, -0.5f, 0.74f, 0.4f, 6f, -5f, 0.28f, -0.06f, stance: 0.86f),
            P(-0.14f, 0.86f, 0.4f, -0.12f, -0.86f, 0.48f, -16f, 16f, 0.26f, -0.02f, stance: 0.74f),
            P(0.08f, 1.08f, 0.46f, -0.24f, 0.93f, 0.26f, -4f, 5f, 0.2f, -0.05f, stance: 0.82f),
        };
        static readonly Pose waiting = P(0.06f, 1.16f, 0.45f, -0.3f, 0.94f, 0.12f, -8f, 4f, 0.17f, -0.04f, stance: 0.76f);

        /// <summary>The same with the guard held high: standing tall, hands over the brow, and the blade a roof over the head. Whatever comes in is met up there.</summary>
        static readonly Pose[] highGuards =
        {
            P(0.18f, 1.56f, 0.4f, -0.55f, 0.72f, 0.4f, 6f, -3f, 0.07f, -0.04f, stance: 0.62f),
            P(-0.06f, 1.54f, 0.4f, 0.45f, 0.8f, 0.36f, -16f, -3f, 0.07f, -0.04f, stance: 0.62f),
            P(-0.04f, 1.5f, 0.4f, 0.4f, 0.8f, 0.38f, -12f, -2f, 0.09f, -0.05f, stance: 0.68f),
            P(0.18f, 1.54f, 0.4f, -0.5f, 0.75f, 0.4f, 6f, -3f, 0.09f, -0.06f, stance: 0.68f),
            P(0.28f, 1.62f, 0.4f, -0.68f, 0.6f, 0.42f, 12f, -5f, 0.1f, -0.05f, stance: 0.72f),
            P(0.28f, 1.62f, 0.4f, -0.68f, 0.6f, 0.42f, 12f, -6f, 0.14f, -0.06f, stance: 0.76f),
            default, // a sweep goes under it
            P(0.18f, 1.54f, 0.4f, -0.5f, 0.75f, 0.4f, 6f, -3f, 0.09f, -0.05f, stance: 0.68f),
        };
        static readonly Pose waitingHigh = P(0.2f, 1.7f, 0.14f, -0.5f, 0.26f, 0.78f, 18f, -5f, 0.03f, -0.06f, stance: 0.56f);
        static readonly Vector2[] highSpots = { new Vector2(0.08f, 1.84f), new Vector2(-0.12f, 1.82f), new Vector2(-0.12f, 1.76f), new Vector2(0.02f, 1.8f), new Vector2(0f, 1.9f), new Vector2(0f, 1.9f), default, new Vector2(0f, 1.8f) };

        /// <summary>And held low: down on deep knees, hands at the hip, the point just off the floor. It comes up for whatever is higher, but not as far as over the head.</summary>
        static readonly Pose[] lowGuards =
        {
            P(-0.02f, 0.86f, 0.42f, -0.2f, 0.9f, 0.3f, -14f, 12f, 0.34f, -0.04f, stance: 0.94f),
            P(0.18f, 0.82f, 0.42f, 0.22f, 0.92f, 0.28f, 12f, 12f, 0.35f, -0.04f, stance: 0.94f),
            P(0.14f, 0.76f, 0.42f, 0.2f, 0.85f, 0.35f, 10f, 14f, 0.36f, -0.05f, stance: 0.96f),
            P(0.12f, 0.84f, 0.42f, -0.15f, 0.9f, 0.35f, 4f, 11f, 0.35f, -0.06f, stance: 0.96f),
            default, default, // these come down over it
            P(0.3f, 0.7f, 0.34f, -0.75f, -0.36f, 0.5f, 20f, 18f, 0.4f, -0.03f, stance: 0.98f),
            P(0.1f, 0.84f, 0.43f, -0.2f, 0.9f, 0.3f, -2f, 12f, 0.35f, -0.05f, stance: 0.96f),
        };
        static readonly Pose waitingLow = P(0.24f, 0.8f, 0.3f, -0.62f, -0.46f, 0.58f, 18f, 13f, 0.33f, -0.03f, stance: 0.96f);
        static readonly Vector2[] lowSpots = { new Vector2(0.08f, 1.42f), new Vector2(-0.12f, 1.28f), new Vector2(-0.12f, 1.26f), new Vector2(0.02f, 1.32f), default, default, new Vector2(0.04f, 0.42f), new Vector2(0f, 1.3f) };

        /// <summary>A guard that is held at the wrong height for a cut, and stops it all the same because it came just in time, does so as one held in the middle.</summary>
        static int Fit(int cut, int level) => Sim.Covers(level, cut) ? level : 0;

        public static Pose Guard(int cut, int level)
        {
            if (cut < 0) return level > 0 ? waitingHigh : level < 0 ? waitingLow : waiting;
            level = Fit(cut, level);
            return level > 0 ? highGuards[cut] : level < 0 ? lowGuards[cut] : guards[cut];
        }

        /// <summary>A parry: the other blade is beaten aside, and the point comes to rest in their face. For cuts from the left, and from the right.</summary>
        static readonly Track[] beats =
        {
            new Track((0, guards[0]),
                (5, P(0.1f, 1.28f, 0.5f, 0.3f, 0.7f, 0.65f, 14f, 9f, 0.12f, 0.06f, stance: 0.8f)),
                (10, P(0.26f, 1.2f, 0.42f, 0.66f, 0.12f, 0.74f, 32f, 12f, 0.17f, 0.08f, 3f, stance: 0.84f)),
                (21, P(0.16f, 1.2f, 0.42f, 0f, 0.1f, 1f, 14f, 8f, 0.15f, 0.05f, stance: 0.8f)),
                (28, P(0.15f, 1.18f, 0.4f, 0f, 0.16f, 0.98f, 12f, 7f, 0.14f, 0.04f, stance: 0.76f))),
            new Track((0, guards[1]),
                (5, P(-0.02f, 1.28f, 0.5f, -0.3f, 0.7f, 0.65f, -20f, 9f, 0.12f, 0.06f, stance: 0.8f)),
                (10, P(-0.17f, 1.18f, 0.42f, -0.7f, 0.12f, 0.7f, -40f, 12f, 0.17f, 0.08f, -3f, stance: 0.84f)),
                (21, P(0.04f, 1.18f, 0.44f, -0.02f, 0.1f, 1f, -14f, 8f, 0.15f, 0.05f, stance: 0.8f)),
                (28, P(0.05f, 1.16f, 0.42f, -0.02f, 0.16f, 0.98f, -12f, 7f, 0.14f, 0.04f, stance: 0.76f))),
        };

        public static Track Beat(int cut) => beats[cut == (int)Cut.Backhand || cut == (int)Cut.Spin ? 1 : 0];

        public static readonly Track Recoil = new Track(
            (0, P(0.1f, 1.3f, 0.36f, 0.2f, 0.9f, 0.4f, 0f, 0f, 0.08f)),
            (6, P(0.24f, 1.38f, 0.1f, 0.5f, 0.66f, -0.56f, 28f, -13f, 0.08f, -0.1f, stance: 0.35f)),
            (17, P(0.12f, 1.1f, 0.3f, 0.1f, 0.85f, 0.4f, 0f, 1f, 0.09f)));

        /// <summary>Flinching from the first two slashes, one to each side, and folding up from the heavy ones.</summary>
        public static readonly Track[] Hurt =
        {
            new Track((0, P(0.1f, 1.08f, 0.3f, 0.2f, 0.7f, 0.68f)), (5, P(0.28f, 0.98f, 0.12f, 0.66f, 0.62f, 0.2f, 42f, -14f, 0.12f, -0.1f, 9f, stance: 0.35f)), (13, P(0.24f, 0.96f, 0.16f, 0.5f, 0.7f, 0.3f, 32f, -7f, 0.12f, -0.07f, 6f, stance: 0.4f)), (28, Ready[0])),
            new Track((0, P(0.1f, 1.08f, 0.3f, 0.2f, 0.7f, 0.68f)), (5, P(0.06f, 0.96f, 0.26f, -0.3f, 0.8f, 0.4f, -44f, -13f, 0.12f, -0.1f, -9f, stance: 0.35f)), (13, P(0.08f, 0.96f, 0.28f, -0.2f, 0.8f, 0.45f, -34f, -6f, 0.12f, -0.07f, -6f, stance: 0.4f)), (28, Ready[0])),
            new Track((0, P(0.1f, 1.08f, 0.3f, 0.2f, 0.7f, 0.68f)), (6, P(0.32f, 1.06f, 0.06f, 0.75f, 0.45f, -0.4f, 30f, -24f, 0.16f, -0.16f, 8f, stance: 0.3f, off: 1f, px: -0.5f, py: 1.25f, pz: 0.12f)), (16, P(0.22f, 0.82f, 0.22f, 0.6f, 0.2f, 0.6f, 12f, 26f, 0.26f, -0.1f, 4f, stance: 0.5f, off: 1f, px: -0.08f, py: 1.02f, pz: 0.2f)), (26, P(0.2f, 0.86f, 0.26f, 0.4f, 0.4f, 0.75f, 6f, 20f, 0.2f, -0.06f, stance: 0.5f, off: 0.6f, px: -0.05f, py: 1.02f, pz: 0.2f)), (38, Ready[0])),
        };

        /// <summary>Arms flung wide, reeling.</summary>
        public static readonly Track Stagger = new Track(
            (0, P(0.12f, 1.2f, 0.34f, 0.2f, 0.85f, 0.4f)),
            (7, P(0.44f, 1.34f, 0.02f, 0.8f, 0.45f, -0.42f, 26f, -20f, 0.1f, -0.14f, 6f, stance: 0.2f, off: 1f, px: -0.5f, py: 1.3f, pz: 0.12f)),
            (20, P(0.44f, 1.02f, 0.08f, 0.85f, -0.2f, 0.4f, 16f, -8f, 0.16f, -0.1f, -5f, stance: 0.35f, off: 1f, px: -0.5f, py: 1.1f, pz: 0.1f)),
            (36, P(0.34f, 0.86f, 0.2f, 0.7f, -0.3f, 0.64f, 10f, 14f, 0.2f, -0.05f, 3f, stance: 0.45f, off: 1f, px: -0.34f, py: 0.95f, pz: 0.2f)),
            (54, Ready[0]));

        /// <summary>Low and quick, blade trailing.</summary>
        public static readonly Track Dodge = new Track(
            (0, P(0.12f, 0.98f, 0.28f, 0.3f, 0.6f, 0.5f)),
            (6, P(0.3f, 0.74f, 0.04f, 0.6f, 0.05f, -0.8f, 34f, 20f, 0.3f, 0f, stance: 0.55f)),
            (15, P(0.28f, 0.8f, 0.1f, 0.6f, 0.2f, -0.5f, 26f, 16f, 0.24f, 0f, stance: 0.55f)),
            (25, Ready[0]));

        /// <summary>Left palm held out, blade out of the way: the Force is about to do something.</summary>
        public static readonly Pose Reach = P(0.36f, 0.98f, -0.04f, 0.5f, 0.06f, -0.86f, 30f, 5f, 0.12f, 0f, stance: -0.5f, off: 1f, px: -0.1f, py: 1.34f, pz: 0.46f);

        /// <summary>A push with the Force: the left palm drawn back, then thrust out.</summary>
        public static readonly Track Push = new Track(
            (0, P(0.12f, 1.04f, 0.3f, 0.2f, 0.7f, 0.5f)),
            (9, P(0.36f, 1.0f, -0.02f, 0.5f, 0.1f, -0.86f, -30f, -5f, 0.1f, -0.06f, stance: -0.2f, off: 1f, px: -0.3f, py: 1.2f, pz: 0.12f)),
            (15, P(0.34f, 0.98f, -0.12f, 0.45f, 0f, -0.9f, 52f, 11f, 0.16f, 0.08f, stance: -0.7f, off: 1f, px: -0.06f, py: 1.36f, pz: 0.66f)),
            (25, P(0.34f, 0.98f, -0.1f, 0.45f, 0.02f, -0.9f, 50f, 12f, 0.17f, 0.09f, stance: -0.7f, off: 1f, px: -0.06f, py: 1.38f, pz: 0.66f)),
            (38, Ready[0]));

        /// <summary>A pull: the arm all the way out to take hold, then torn back to the hip with the whole body behind it.</summary>
        public static readonly Track Pull = new Track(
            (0, Reach),
            (8, P(0.34f, 0.98f, -0.12f, 0.45f, 0f, -0.9f, 54f, 13f, 0.15f, 0.08f, stance: -0.65f, off: 1f, px: -0.04f, py: 1.4f, pz: 0.68f)),
            (13, P(0.34f, 0.98f, -0.12f, 0.45f, 0f, -0.9f, 50f, 11f, 0.16f, 0.07f, stance: -0.65f, off: 1f, px: -0.06f, py: 1.38f, pz: 0.64f)),
            (19, P(0.4f, 1.04f, 0.1f, 0.72f, 0.12f, -0.6f, -36f, -10f, 0.2f, -0.12f, 4f, stance: -0.75f, off: 1f, px: -0.36f, py: 1.02f, pz: 0f)),
            (27, P(0.38f, 1.02f, 0.12f, 0.66f, 0.2f, -0.5f, -30f, -6f, 0.18f, -0.09f, 3f, stance: -0.7f, off: 1f, px: -0.35f, py: 1.02f, pz: 0.03f)),
            (38, Ready[0]));

        /// <summary>Scooping them up: the hand dips, then goes up over the head.</summary>
        public static readonly Track Lift = new Track(
            (0, Reach),
            (8, P(0.38f, 0.86f, -0.04f, 0.55f, 0f, -0.82f, 34f, 18f, 0.26f, 0.03f, stance: -0.55f, off: 1f, px: -0.12f, py: 0.86f, pz: 0.5f)),
            (13, P(0.38f, 0.9f, -0.06f, 0.55f, 0f, -0.82f, 36f, 12f, 0.2f, 0.04f, stance: -0.55f, off: 1f, px: -0.1f, py: 1.12f, pz: 0.6f)),
            (19, P(0.4f, 1.02f, -0.06f, 0.6f, 0.05f, -0.78f, 32f, -7f, 0.04f, 0f, -3f, stance: -0.5f, off: 1f, px: -0.14f, py: 1.92f, pz: 0.4f)),
            (28, P(0.4f, 1.02f, -0.05f, 0.6f, 0.06f, -0.78f, 32f, -8f, 0.04f, 0f, -3f, stance: -0.5f, off: 1f, px: -0.14f, py: 1.94f, pz: 0.36f)),
            (38, Ready[0]));

        /// <summary>The hand goes up, and comes down with everything behind it.</summary>
        public static readonly Track Slam = new Track(
            (0, Reach),
            (8, P(0.4f, 1.04f, -0.05f, 0.6f, 0.1f, -0.78f, 32f, -8f, 0.03f, -0.02f, -3f, stance: -0.45f, off: 1f, px: -0.14f, py: 1.92f, pz: 0.32f)),
            (12, P(0.4f, 1.04f, -0.05f, 0.6f, 0.1f, -0.78f, 34f, -6f, 0.04f, 0f, -3f, stance: -0.5f, off: 1f, px: -0.13f, py: 1.88f, pz: 0.42f)),
            (17, P(0.38f, 0.82f, -0.04f, 0.55f, 0.04f, -0.82f, 40f, 27f, 0.32f, 0.06f, stance: -0.75f, off: 1f, px: -0.1f, py: 0.72f, pz: 0.58f)),
            (27, P(0.38f, 0.82f, -0.03f, 0.55f, 0.05f, -0.82f, 38f, 25f, 0.31f, 0.06f, stance: -0.75f, off: 1f, px: -0.1f, py: 0.74f, pz: 0.56f)),
            (38, Ready[0]));

        /// <summary>Thrown into the air: hauled up by the chest, limbs trailing, then over onto the back. How high is worked out from the rules.</summary>
        public static readonly Track Lofted = new Track(
            (0, P(0.1f, 1.1f, 0.3f, 0.2f, 0.7f, 0.6f)),
            (8, P(0.4f, 0.92f, 0.12f, 0.6f, -0.55f, 0.4f, 8f, -14f, 0.02f, 0.06f, stance: 0.1f, off: 1f, px: -0.4f, py: 0.92f, pz: 0.1f, tuck: 0.05f, tip: -8f)),
            (24, P(0.56f, 1.36f, 0.06f, 0.85f, 0.42f, 0.3f, 12f, -12f, 0.06f, 0.04f, 4f, stance: 0.45f, off: 1f, px: -0.56f, py: 1.42f, pz: 0.08f, tuck: 0.35f, tip: -32f)),
            (42, P(0.56f, 1.42f, 0.12f, 0.8f, 0.5f, 0.3f, -4f, -4f, 0.1f, 0.03f, -3f, stance: -0.3f, off: 1f, px: -0.58f, py: 1.36f, pz: 0.14f, tuck: 0.3f, tip: -64f)),
            (60, P(0.62f, 1.2f, 0f, 0.95f, 0.2f, 0.12f, 4f, 2f, 0.14f, 0.02f, stance: 0.2f, off: 1f, px: -0.6f, py: 1.32f, pz: 0f, tuck: 0.24f, lift: 0.14f, tip: -88f)));

        /// <summary>Dragged along by the chest, arms and blade trailing, then stumbling to a stop.</summary>
        public static readonly Track Pulled = new Track(
            (0, P(0.1f, 1.1f, 0.3f, 0.2f, 0.7f, 0.6f)),
            (5, P(0.36f, 1.14f, -0.1f, 0.72f, 0.24f, -0.6f, 8f, 20f, 0.1f, 0.1f, stance: -0.2f, off: 1f, px: -0.44f, py: 1.18f, pz: -0.2f, tuck: 0.2f, lift: 0.12f, tip: 15f)),
            (13, P(0.4f, 1.1f, -0.14f, 0.76f, 0.16f, -0.6f, 6f, 24f, 0.14f, 0.1f, stance: -0.15f, off: 1f, px: -0.48f, py: 1.12f, pz: -0.24f, tuck: 0.26f, lift: 0.1f, tip: 17f)),
            (21, P(0.36f, 0.84f, 0.16f, 0.75f, -0.05f, 0.5f, 6f, 34f, 0.32f, 0.04f, 4f, stance: 0.7f, off: 1f, px: -0.4f, py: 0.86f, pz: 0.2f)),
            (30, P(0.26f, 0.9f, 0.26f, 0.5f, 0.35f, 0.7f, 2f, 22f, 0.22f, 0.02f, stance: 0.55f, off: 0.7f, px: -0.25f, py: 0.95f, pz: 0.26f)),
            (40, Ready[0]));

        /// <summary>Thrown back.</summary>
        public static readonly Track Shoved = new Track(
            (0, P(0.1f, 1.1f, 0.3f, 0.2f, 0.7f, 0.6f)),
            (5, P(0.42f, 1.24f, 0.24f, 0.6f, 0.5f, 0.6f, 6f, 26f, 0.12f, -0.22f, stance: 0.1f, off: 1f, px: -0.42f, py: 1.26f, pz: 0.36f, tuck: 0.25f, lift: 0.2f, tip: -14f)),
            (16, P(0.44f, 1.2f, 0.28f, 0.6f, 0.4f, 0.65f, 4f, 30f, 0.18f, -0.24f, stance: 0.1f, off: 1f, px: -0.44f, py: 1.24f, pz: 0.38f, tuck: 0.3f, lift: 0.16f, tip: -18f)),
            (25, P(0.36f, 0.72f, 0.26f, 0.6f, 0.1f, 0.75f, 6f, 30f, 0.36f, -0.12f, stance: 0.7f, off: 1f, px: -0.24f, py: 0.5f, pz: 0.44f)),
            (44, Ready[0]));

        /// <summary>Legs cut from under them: flat on their back, a moment's rest, then knees up and a rock forwards onto their feet.</summary>
        public static readonly Track Tripped = new Track(
            (0, P(0.1f, 1.1f, 0.3f, 0.2f, 0.7f, 0.6f)),
            (5, P(0.42f, 1.26f, 0.16f, 0.8f, 0.5f, 0.3f, 14f, 14f, 0.08f, stance: 0.35f, off: 1f, px: -0.46f, py: 1.3f, pz: 0.2f, tuck: 0.12f, lift: 0.14f, tip: -26f)),
            (10, P(0.56f, 1.24f, 0.1f, 0.92f, 0.3f, 0.25f, 8f, 12f, 0.1f, stance: 0.3f, off: 1f, px: -0.56f, py: 1.3f, pz: 0.16f, tuck: 0.2f, lift: 0.24f, tip: -62f)),
            (15, P(0.62f, 1.2f, 0f, 0.95f, 0.2f, 0.12f, 4f, 2f, 0.14f, 0.02f, stance: 0.2f, off: 1f, px: -0.6f, py: 1.32f, pz: 0f, tuck: 0.24f, lift: 0.14f, tip: -88f)),
            (19, P(0.62f, 1.2f, 0.03f, 0.95f, 0.2f, 0.12f, 4f, 5f, 0.15f, 0.02f, stance: 0.2f, off: 1f, px: -0.6f, py: 1.32f, pz: 0.05f, tuck: 0.2f, lift: 0.17f, tip: -85f)),
            (24, P(0.62f, 1.18f, -0.02f, 0.95f, 0.18f, 0.12f, 4f, 0f, 0.14f, 0.02f, stance: 0.18f, off: 1f, px: -0.58f, py: 1.28f, pz: -0.02f, tuck: 0.12f, lift: 0.13f, tip: -88f)),
            (31, P(0.6f, 1.12f, 0.02f, 0.94f, 0.1f, 0.2f, 4f, 6f, 0.18f, 0.02f, stance: 0.18f, off: 1f, px: -0.5f, py: 1.1f, pz: 0.02f, tuck: 0.35f, lift: 0.13f, tip: -87f)),
            (39, P(0.5f, 0.9f, 0.2f, 0.86f, 0.05f, 0.5f, 6f, 30f, 0.42f, 0f, stance: 0.3f, off: 1f, px: -0.4f, py: 0.8f, pz: 0.22f, tuck: 0.4f, lift: 0.1f, tip: -62f)),
            (46, P(0.4f, 0.7f, 0.34f, 0.75f, 0.1f, 0.65f, 8f, 38f, 0.5f, 0.02f, stance: 0.5f, off: 1f, px: -0.3f, py: 0.55f, pz: 0.36f, tuck: 0.1f, lift: 0.02f, tip: -18f)),
            (51, P(0.26f, 0.76f, 0.32f, 0.4f, 0.4f, 0.8f, 4f, 30f, 0.42f, 0.02f, stance: 0.55f, off: 0.6f, px: -0.2f, py: 0.7f, pz: 0.36f)),
            (62, Ready[0]));

        // ---------------------------------------------------------------- the special move

        /// <summary>Blade up before the face, the left hand drawn along it, then right back beside the head and out in a dash.</summary>
        public static readonly Track Unleash = new Track(
            (0, Ready[0]),
            (8, P(0.05f, 1.2f, 0.3f, 0f, 1f, 0.03f, -8f, 1f, 0.03f, stance: 0.2f, off: 0.7f, px: -0.05f, py: 1.36f, pz: 0.34f)),
            (12, P(0.05f, 1.22f, 0.3f, 0f, 1f, 0.03f, -8f, 0f, 0.02f, stance: 0.2f, off: 1f, px: -0.06f, py: 1.42f, pz: 0.36f)),
            (25, P(0.05f, 1.24f, 0.3f, 0f, 1f, 0.03f, -6f, -2f, 0.01f, stance: 0.2f, off: 1f, px: -0.07f, py: 1.84f, pz: 0.34f)),
            (33, P(0.28f, 1.42f, -0.06f, -0.12f, 0.03f, 1f, 50f, -2f, 0.2f, -0.1f, stance: -0.75f, off: 1f, px: -0.1f, py: 1.4f, pz: 0.5f)),
            (37, P(0.28f, 1.42f, -0.1f, -0.12f, 0.02f, 1f, 54f, 2f, 0.26f, -0.1f, stance: -0.8f, off: 1f, px: -0.08f, py: 1.38f, pz: 0.52f)),
            (42, P(0.06f, 1.3f, 0.66f, 0f, -0.02f, 1f, -52f, 20f, 0.27f, 0.14f, stance: 1.0f, off: 1f, px: -0.34f, py: 1.3f, pz: -0.42f)),
            (58, P(0.05f, 1.27f, 0.7f, 0f, -0.05f, 1f, -58f, 20f, 0.3f, 0.14f, stance: 1.02f, off: 1f, px: -0.34f, py: 1.38f, pz: -0.44f)),
            (74, P(0.12f, 1.14f, 0.5f, 0.05f, 0.1f, 0.98f, -34f, 14f, 0.22f, 0.06f, stance: 0.8f, off: 0.7f, px: -0.3f, py: 1.2f, pz: -0.2f)),
            (96, Ready[0]));

        /// <summary>After them into the air: a cut each way at the top, then both hands over the head, and down with everything. Lands on one knee.</summary>
        static readonly Track air = new Track(
            (0, P(0.4f, 1.02f, -0.05f, 0.6f, 0.06f, -0.78f, 32f, -8f, 0.04f, 0f, -3f, stance: -0.5f, off: 1f, px: -0.14f, py: 1.94f, pz: 0.36f)),
            (6, P(0.3f, 0.8f, 0.02f, 0.5f, 0.1f, -0.86f, 30f, 28f, 0.42f, 0.04f, stance: 0.4f)),
            (9, P(0.28f, 1.06f, 0.06f, 0.45f, 0.4f, -0.8f, 32f, 10f, 0.04f, stance: 0.35f, tuck: 0.1f, lift: 0.25f)),
            (15, P(0.27f, 1.4f, 0.06f, 0.42f, 0.6f, -0.68f, 40f, -4f, 0f, stance: 0.5f, tuck: 0.6f, lift: 1.35f)),
            (20, P(0.27f, 1.46f, 0.08f, 0.42f, 0.74f, -0.5f, 40f, -8f, 0f, stance: 0.5f, tuck: 0.6f, lift: 1.9f)),
            (24, P(0.05f, 1.26f, 0.48f, 0.16f, 0.3f, 0.94f, -6f, 8f, 0.04f, stance: 0.7f, tuck: 0.4f, lift: 2.08f)),
            (28, P(-0.22f, 0.92f, 0.28f, -0.92f, -0.36f, 0.1f, -44f, 14f, 0.06f, 0f, -5f, stance: 0.75f, tuck: 0.3f, lift: 2.14f)),
            (32, P(-0.26f, 1.1f, 0.14f, -0.8f, 0.3f, -0.55f, -54f, 4f, 0.04f, stance: 0.55f, tuck: 0.4f, lift: 2.18f)),
            (36, P(0.02f, 1.24f, 0.5f, -0.18f, 0.14f, 0.97f, -8f, 6f, 0.04f, stance: 0.45f, tuck: 0.4f, lift: 2.22f)),
            (40, P(0.3f, 1.2f, 0.22f, 0.97f, 0.14f, -0.1f, 42f, 4f, 0.04f, 0f, 4f, stance: 0.4f, tuck: 0.45f, lift: 2.28f)),
            (46, P(0.06f, 1.74f, 0.02f, 0.1f, 0.3f, -0.95f, 8f, -16f, 0f, stance: 0.3f, tuck: 0.75f, lift: 2.46f)),
            (51, P(0.02f, 1.78f, 0.02f, 0.05f, 0.1f, -0.99f, 4f, -20f, 0f, stance: 0.3f, tuck: 0.8f, lift: 2.5f)),
            (54, P(0f, 1.46f, 0.48f, 0f, 0.4f, 0.92f, 0f, 14f, 0.06f, stance: 0.5f, tuck: 0.4f, lift: 2.3f)),
            (57, P(0f, 0.94f, 0.48f, 0f, -0.5f, 0.86f, 0f, 38f, 0.1f, stance: 0.6f, tuck: 0.3f, lift: 1.95f)),
            (63, P(0.1f, 0.84f, 0.36f, 0.3f, -0.6f, 0.74f, 8f, 28f, 0.06f, stance: 0.6f, tuck: 0.35f, lift: 1.1f)),
            (69, P(0.34f, 0.84f, 0.04f, 0.78f, 0.1f, -0.62f, 26f, 24f, 0.2f, stance: -0.7f, tuck: 0.1f, lift: 0.08f, off: 0.8f, px: -0.24f, py: 0.7f, pz: 0.4f)),
            (72, P(0.42f, 0.66f, -0.02f, 0.86f, 0.16f, -0.5f, 24f, 44f, 0.5f, 0.02f, stance: -0.95f, off: 1f, px: -0.2f, py: 0.24f, pz: 0.52f)),
            (76, P(0.42f, 0.64f, -0.04f, 0.86f, 0.18f, -0.5f, 26f, 46f, 0.52f, 0.02f, stance: -0.95f, off: 1f, px: -0.2f, py: 0.2f, pz: 0.52f)),
            (88, P(0.42f, 0.68f, -0.04f, 0.86f, 0.22f, -0.48f, 26f, 40f, 0.49f, 0.02f, stance: -0.95f, off: 1f, px: -0.22f, py: 0.3f, pz: 0.5f)),
            (110, Ready[0]));

        /// <summary>Hoisted up by the Force, struck from one side and the other, and driven down into the floor. Then nothing.</summary>
        static readonly Track hung = new Track(
            (0, P(0.1f, 1.1f, 0.3f, 0.2f, 0.7f, 0.6f)),
            (7, P(0.4f, 0.92f, 0.12f, 0.6f, -0.55f, 0.4f, 8f, -14f, 0.02f, 0.06f, stance: 0.1f, off: 1f, px: -0.4f, py: 0.92f, pz: 0.1f, tuck: 0.05f, lift: 0.15f, tip: -6f)),
            (20, P(0.54f, 1.3f, 0.02f, 0.82f, -0.2f, 0.3f, 10f, -18f, 0.04f, 0.04f, 4f, stance: 0.35f, off: 1f, px: -0.56f, py: 1.34f, pz: 0.02f, tuck: 0.2f, lift: 1.55f, tip: -12f)),
            (32, P(0.56f, 1.4f, 0f, 0.86f, 0.1f, 0.2f, 2f, -22f, 0.04f, 0.04f, -3f, stance: 0.2f, off: 1f, px: -0.58f, py: 1.44f, pz: -0.02f, tuck: 0.12f, lift: 2.0f, tip: -16f)),
            (45, P(0.56f, 1.36f, 0f, 0.86f, 0.02f, 0.2f, -4f, -20f, 0.04f, 0.04f, 3f, stance: -0.15f, off: 1f, px: -0.58f, py: 1.4f, pz: 0f, tuck: 0.16f, lift: 2.08f, tip: -14f)),
            (50, P(0.42f, 1.16f, 0.1f, 0.8f, 0.3f, 0.2f, 44f, -26f, 0.06f, -0.04f, 10f, stance: -0.3f, off: 1f, px: -0.46f, py: 1.2f, pz: 0.3f, tuck: 0.3f, lift: 2.12f, tip: -28f)),
            (57, P(0.46f, 1.2f, 0.08f, 0.82f, 0.2f, 0.2f, 30f, -20f, 0.05f, 0f, 6f, stance: -0.2f, off: 1f, px: -0.5f, py: 1.22f, pz: 0.2f, tuck: 0.25f, lift: 2.16f, tip: -30f)),
            (62, P(0.36f, 1.1f, 0.24f, 0.5f, 0.3f, 0.6f, -46f, -22f, 0.06f, -0.04f, -10f, stance: 0.3f, off: 1f, px: -0.54f, py: 1.24f, pz: -0.1f, tuck: 0.35f, lift: 2.2f, tip: -44f)),
            (75, P(0.54f, 1.3f, 0.08f, 0.85f, 0.2f, 0.2f, -14f, -18f, 0.05f, 0f, -3f, stance: 0.2f, off: 1f, px: -0.58f, py: 1.36f, pz: 0f, tuck: 0.25f, lift: 2.2f, tip: -58f)),
            (78, P(0.5f, 1.44f, 0.3f, 0.7f, 0.5f, 0.4f, 0f, 30f, 0.2f, -0.06f, stance: 0.2f, off: 1f, px: -0.52f, py: 1.46f, pz: 0.34f, tuck: 0.2f, lift: 1.8f, tip: -80f)),
            (84, P(0.62f, 1.2f, 0f, 0.95f, 0.2f, 0.12f, 4f, 2f, 0.14f, 0.02f, stance: 0.2f, off: 1f, px: -0.6f, py: 1.32f, pz: 0f, tuck: 0.24f, lift: 0.14f, tip: -88f)),
            (89, P(0.62f, 1.22f, 0.08f, 0.95f, 0.24f, 0.14f, 4f, 9f, 0.16f, 0.02f, stance: 0.2f, off: 1f, px: -0.6f, py: 1.34f, pz: 0.12f, tuck: 0.3f, lift: 0.27f, tip: -84f)),
            (96, P(0.62f, 1.18f, -0.02f, 0.95f, 0.18f, 0.12f, 4f, 0f, 0.14f, 0.02f, stance: 0.18f, off: 1f, px: -0.58f, py: 1.28f, pz: -0.02f, tuck: 0.12f, lift: 0.13f, tip: -88f)),
            (132, P(0.62f, 1.18f, -0.02f, 0.95f, 0.18f, 0.12f, 4f, 0f, 0.14f, 0.02f, stance: 0.18f, off: 1f, px: -0.58f, py: 1.28f, pz: -0.02f, tuck: 0.12f, lift: 0.13f, tip: -88f)));

        /// <summary>What it is put together from: from which frame on, which track, where in it to start and to stop, and how many frames it takes to get into it.
        /// Every blow falls on the frame that Sim.Blows says.</summary>
        static readonly (int From, Track Track, float Start, float Stop, float Fade)[] finish =
        {
            (0, Unleash, 44f, 58f, 1f), (6, cuts[(int)Cut.Slash], 0f, 25f, 6f), (24, cuts[(int)Cut.Backhand], 0f, 25f, 4f), (42, cuts[(int)Cut.Spin], 0f, 36f, 4f), (76, Lift, 0f, 28f, 8f), (112, air, 0f, 110f, 4f),
        }, caught =
        {
            (0, Hurt[2], 0f, 18f, 1f), (19, Hurt[0], 0f, 18f, 3f), (37, Hurt[1], 0f, 24f, 3f), (62, Hurt[2], 0f, 28f, 3f), (Sim.HoistAt, hung, 0f, 132f, 4f),
        };

        public static Pose Finish(float t) => Strung(finish, t);
        public static Pose Caught(float t) => Strung(caught, t);

        static Pose Strung((int From, Track Track, float Start, float Stop, float Fade)[] parts, float t)
        {
            int i = parts.Length - 1;
            while (i > 0 && t < parts[i].From) i--;
            Pose Of(int n) => parts[n].Track.At(Mathf.Min(parts[n].Stop, parts[n].Start + t - parts[n].From));
            var p = Of(i);
            float into = (t - parts[i].From) / parts[i].Fade;
            if (i == 0 || into >= 1f) return p;
            var q = Of(i - 1);
            q.Trunk.w -= Mathf.Round((q.Spin - p.Spin) / 360f) * 360f; // full turns look the same
            return Pose.Mix(q, p, Mathf.SmoothStep(0f, 1f, into));
        }

        /// <summary>Blade against blade, everything behind it.</summary>
        public static readonly Pose Lock = P(0.02f, 1.18f, 0.38f, -0.32f, 0.86f, 0.4f, -6f, 13f, 0.16f, 0.02f, stance: 0.78f);

        /// <summary>Falling backwards, landing, and lying still.</summary>
        public static readonly Track Down = new Track(
            (0, P(0.1f, 1.1f, 0.3f, 0.2f, 0.7f, 0.6f)),
            (7, P(0.4f, 1.3f, 0.06f, 0.7f, 0.6f, -0.1f, 18f, -20f, 0.1f, -0.1f, 5f, stance: 0.3f, off: 1f, px: -0.46f, py: 1.34f, pz: 0.16f, tip: -5f)),
            (19, P(0.52f, 1.26f, 0.12f, 0.85f, 0.3f, 0.3f, 10f, -14f, 0.28f, 0.02f, 4f, stance: 0.4f, off: 1f, px: -0.52f, py: 1.3f, pz: 0.2f, tuck: 0.15f, lift: 0.04f, tip: -38f)),
            (31, P(0.62f, 1.22f, -0.06f, 0.95f, 0.2f, 0.05f, 4f, -3f, 0.16f, 0.02f, 2f, stance: 0.2f, off: 1f, px: -0.6f, py: 1.36f, pz: -0.02f, tuck: 0.12f, lift: 0.13f, tip: -88f)),
            (36, P(0.62f, 1.2f, 0f, 0.95f, 0.2f, 0.1f, 4f, 4f, 0.16f, 0.02f, 2f, stance: 0.2f, off: 1f, px: -0.6f, py: 1.34f, pz: 0.04f, tuck: 0.16f, lift: 0.17f, tip: -85f)),
            (43, P(0.62f, 1.2f, -0.06f, 0.95f, 0.2f, 0.05f, 4f, -2f, 0.14f, 0.02f, 2f, stance: 0.16f, off: 1f, px: -0.6f, py: 1.34f, pz: -0.03f, tuck: 0.08f, lift: 0.13f, tip: -89f)));

        /// <summary>A salute, then the blade lowered to the side.</summary>
        public static readonly Track Won = new Track(
            (0, Ready[0]),
            (22, P(0.06f, 1.24f, 0.3f, 0f, 1f, 0.04f, -4f, 0f, 0.01f, stance: 0.12f)),
            (62, P(0.06f, 1.24f, 0.3f, 0f, 1f, 0.04f, -4f, 0f, 0.01f, stance: 0.12f)),
            (80, P(0.36f, 0.86f, 0.12f, 0.42f, -0.62f, 0.66f, 6f, -1f, 0f, stance: 0.14f, off: 1f, px: -0.3f, py: 0.86f, pz: 0.04f)));
    }
}
