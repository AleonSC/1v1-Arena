using UnityEngine;

namespace Neon.Sim
{
    /// <summary>Where every bone of somebody is, in the court.</summary>
    public sealed class Pose
    {
        public readonly Vector3[] At = new Vector3[Stance.Bones];
        public readonly Quaternion[] Turn = new Quaternion[Stance.Bones];
        /// <summary>Where a ball in their hands is.</summary>
        public Vector3 Ball;

        public Vector3 Top => At[Stance.Head] + Turn[Stance.Head] * new Vector3(0f, 0.11f, 0.01f);
        public Vector3 Heart => At[Stance.Chest] + Turn[Stance.Chest] * new Vector3(0f, 0.12f, 0f);
    }

    /// <summary>
    /// How somebody stands, runs, throws, dodges and falls. There are no animations: all of it is worked out from what they are
    /// up to, and nothing else. The rules use it too. What a ball hits is the body you see, so a dodge that looks good is good.
    /// </summary>
    public static class Stance
    {
        public const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, ArmL = 5, ForeL = 6, HandL = 7, ArmR = 8, ForeR = 9, HandR = 10, ThighL = 11, CalfL = 12, FootL = 13, ThighR = 14, CalfR = 15, FootR = 16, Bones = 17;
        public static readonly int[] Parent = { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15 };

        /// <summary>The joints of the model as it was made, facing +z. Art/Ricochet/body.py reads them from here.</summary>
        public static readonly Vector3[] Rest =
        {
            new Vector3(0f, 0.950f, 0f),            // hips
            new Vector3(0f, 1.070f, 0f),            // spine
            new Vector3(0f, 1.220f, -0.005f),       // chest
            new Vector3(0f, 1.500f, -0.015f),       // neck
            new Vector3(0f, 1.580f, -0.005f),       // head
            new Vector3(-0.185f, 1.440f, -0.010f),  // left arm
            new Vector3(-0.403f, 1.257f, -0.010f),  // left forearm
            new Vector3(-0.598f, 1.093f, 0f),       // left hand
            new Vector3(0.185f, 1.440f, -0.010f),   // right arm
            new Vector3(0.403f, 1.257f, -0.010f),   // right forearm
            new Vector3(0.598f, 1.093f, 0f),        // right hand
            new Vector3(-0.095f, 0.930f, 0f),       // left thigh
            new Vector3(-0.100f, 0.500f, 0.010f),   // left calf
            new Vector3(-0.105f, 0.085f, -0.015f),  // left foot
            new Vector3(0.095f, 0.930f, 0f),        // right thigh
            new Vector3(0.100f, 0.500f, 0.010f),    // right calf
            new Vector3(0.105f, 0.085f, -0.015f),   // right foot
        };

        /// <summary>What a ball can hit: from which joint to which, and how thick. Arms don't count: they are for catching.</summary>
        static readonly (int From, int To, float Thick)[] parts = { (Hips, Chest, 0.15f), (Chest, Neck, 0.16f), (ThighL, CalfL, 0.085f), (CalfL, FootL, 0.065f), (ThighR, CalfR, 0.085f), (CalfR, FootR, 0.065f) };
        const float Skull = 0.125f;

        /// <summary>How far it is from a spot to the body, and where on it.</summary>
        public static float Reach(Pose p, Vector3 spot, out int bone)
        {
            float best = (p.Top - spot).magnitude - Skull;
            bone = Head;
            foreach (var (from, to, thick) in parts)
            {
                float d = Court.Distance(spot, p.At[from], p.At[to]) - thick;
                if (d < best) { best = d; bone = from; }
            }
            return best;
        }

        /// <summary>Everything a pose hangs on, their own way round, as if they stood at 0, 0.</summary>
        struct Hung
        {
            public Vector3 Hips, FootL, FootR, KneeL, KneeR, HandL, HandR, ElbowL, ElbowR;
            public Quaternion HipTurn, ChestTurn, HeadTurn, SoleL, SoleR;
            /// <summary>What the insides of the hands should face, and how much they do (0 to 1).</summary>
            public Vector3 PalmL, PalmR;
            public float GripL, GripR;

            public static Hung Mix(in Hung a, in Hung b, float t)
            {
                if (t <= 0f) return a;
                if (t >= 1f) return b;
                return new Hung
                {
                    Hips = Vector3.Lerp(a.Hips, b.Hips, t), FootL = Vector3.Lerp(a.FootL, b.FootL, t), FootR = Vector3.Lerp(a.FootR, b.FootR, t), KneeL = Vector3.Lerp(a.KneeL, b.KneeL, t), KneeR = Vector3.Lerp(a.KneeR, b.KneeR, t),
                    HandL = Vector3.Lerp(a.HandL, b.HandL, t), HandR = Vector3.Lerp(a.HandR, b.HandR, t), ElbowL = Vector3.Lerp(a.ElbowL, b.ElbowL, t), ElbowR = Vector3.Lerp(a.ElbowR, b.ElbowR, t),
                    HipTurn = Quaternion.Slerp(a.HipTurn, b.HipTurn, t), ChestTurn = Quaternion.Slerp(a.ChestTurn, b.ChestTurn, t), HeadTurn = Quaternion.Slerp(a.HeadTurn, b.HeadTurn, t),
                    SoleL = Quaternion.Slerp(a.SoleL, b.SoleL, t), SoleR = Quaternion.Slerp(a.SoleR, b.SoleR, t),
                };
            }

            /// <summary>All of it turned round a spot, and moved.</summary>
            public Hung Turned(Quaternion q, Vector3 round, Vector3 to)
            {
                var h = this;
                Vector3 Go(Vector3 p) => to + q * (p - round);
                h.Hips = Go(Hips); h.FootL = Go(FootL); h.FootR = Go(FootR); h.HandL = Go(HandL); h.HandR = Go(HandR);
                h.KneeL = q * KneeL; h.KneeR = q * KneeR; h.ElbowL = q * ElbowL; h.ElbowR = q * ElbowR;
                h.HipTurn = q * HipTurn; h.ChestTurn = q * ChestTurn; h.HeadTurn = q * HeadTurn; h.SoleL = q * SoleL; h.SoleR = q * SoleR;
                return h;
            }
        }

        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
        /// <summary>From 0 at a to 1 at b.</summary>
        static float Ramp(float a, float b, float t) => Ease((t - a) / (b - a));
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Quaternion Turn(float x, float y, float z) => Quaternion.Euler(x, y, z);

        const float Ankle = 0.085f;

        // ---------------------------------------------------------------- on their feet

        /// <summary>Standing ready, and running whichever way.</summary>
        static Hung Legs(Runner r)
        {
            Vector2 v = r.Flow;
            float fast = Mathf.Clamp01(v.magnitude), wait = Mathf.Sin(r.Stride * 6.2832f) * (1f - fast); // the stride goes on slowly while they stand: that is their breath
            var h = new Hung
            {
                HipTurn = Turn(4f + 8f * v.y, 14f * v.x * Mathf.Sign(v.y + 0.3f), -5f * v.x),
                ChestTurn = Turn(12f + 13f * v.y + wait * 1.2f, 6f, -12f * v.x),
                HeadTurn = Turn(3f, 0f, -4f * v.x),
                Hips = V(0.03f * v.x, 0.885f - 0.03f * fast + 0.008f * wait, -0.02f),
                KneeL = V(-0.22f, 0f, 1f), KneeR = V(0.28f, 0f, 1f),
                ElbowL = V(-0.8f, -0.75f, -0.35f), ElbowR = V(0.8f, -0.75f, -0.45f),
                SoleL = Turn(0f, -8f, 0f), SoleR = Turn(0f, 24f, 0f),
                HandL = V(-0.25f, 1.17f + 0.01f * wait, 0.33f), HandR = V(0.27f, 1.12f + 0.012f * wait, 0.30f),
            };
            Vector3 left = Vector3.Lerp(V(-0.17f, Ankle, 0.13f), V(-0.10f, Ankle, 0f), fast), right = Vector3.Lerp(V(0.19f, Ankle, -0.17f), V(0.10f, Ankle, 0f), fast), way = fast > 0.01f ? V(v.x, 0f, v.y) / v.magnitude : Vector3.zero;
            float step = 0.52f * fast;
            for (int f = 0; f < 2; f++)
            {
                float q = Mathf.Repeat(r.Stride + f * 0.5f, 1f), along, lift = 0f, tip;
                if (q < 0.5f) { along = 1f - 4f * q; tip = Mathf.Max(0f, -along) * 28f; } // on the floor, which slides back under them
                else { float s = (q - 0.5f) * 2f; along = -Mathf.Cos(s * Mathf.PI); lift = Mathf.Sin(s * Mathf.PI) * 0.24f * fast; tip = Mathf.Lerp(48f, -18f, s); }
                var foot = (f == 0 ? left : right) + way * (step * along) + V(0f, lift, 0f);
                var sole = Turn(tip * fast * (0.35f + 0.65f * Mathf.Max(0f, v.y)), 0f, 0f);
                if (f == 0) { h.FootL = foot; h.SoleL = Quaternion.Slerp(h.SoleL, sole, fast); } else { h.FootR = foot; h.SoleR = Quaternion.Slerp(h.SoleR, sole, fast); }
            }
            float swing = Mathf.Cos(r.Stride * 6.2832f) * fast; // left foot in front at 0
            h.Hips.y += 0.028f * Mathf.Cos(r.Stride * 12.566f + 0.6f) * fast;
            h.ChestTurn = h.ChestTurn * Turn(0f, 11f * swing * v.y, 0f);
            h.HandL += V(-0.04f * fast, -0.06f * fast, -0.24f * swing * Mathf.Abs(v.y) - 0.05f * fast);
            h.HandR += V(0.04f * fast, -0.06f * fast, 0.24f * swing * Mathf.Abs(v.y) - 0.05f * fast);
            return h;
        }

        /// <summary>Feet nailed to the floor, and the body wherever the stick is: bent over sideways, or flat back under the ball.</summary>
        static Hung Rooted(Runner r)
        {
            float x = Mathf.Clamp(r.Lean.x, -1.15f, 1.15f), back = Mathf.Clamp(-r.Lean.y, -0.2f, 1.15f), side = Mathf.Abs(x), much = Mathf.Min(1.15f, Mathf.Sqrt(x * x + back * back));
            Vector3 way = V(x, 0f, -back), round = Vector3.Cross(Vector3.up, much > 0.01f ? way / much : Vector3.right);
            Quaternion tilt = Quaternion.AngleAxis(much * 78f, round), half = Quaternion.AngleAxis(much * 40f, round), most = Quaternion.AngleAxis(much * 62f, round);
            var hips = V(0.24f * x, 0.80f - 0.23f * side - 0.30f * back * back, 0.02f + 0.20f * back);
            var h = new Hung
            {
                Hips = hips,
                HipTurn = half * Turn(4f * (1f - much), 0f, 0f), ChestTurn = tilt * Turn(16f * (1f - much), -14f * x, 0f), HeadTurn = most * Turn(6f, 0f, 0f),
                FootL = V(-0.33f, Ankle, 0.06f), FootR = V(0.33f, Ankle, -0.06f), SoleL = Turn(0f, -22f, 0f), SoleR = Turn(0f, 26f, 0f),
                KneeL = V(-0.55f - 0.25f * Mathf.Max(0f, -x), 0f, 1f), KneeR = V(0.55f + 0.25f * Mathf.Max(0f, x), 0f, 1f),
                ElbowL = V(-1f, -0.4f, -0.3f), ElbowR = V(1f, -0.4f, -0.3f),
            };
            // The arms keep the balance: the one on the near side goes down, the other flies up; both of them back in the limbo
            Vector3 ready = V(0.36f, 1.02f, 0.30f), readyL = V(-0.36f, 1.02f, 0.30f), up = hips + tilt * V(0f, 0.42f, 0f);
            Vector3 low = V(up.x + 0.34f * Mathf.Sign(x), 0.24f, 0.16f), high = up + V(-0.26f * Mathf.Sign(x), 0.50f, 0.06f);
            Vector3 limboL = up + V(-0.52f, -0.02f, -0.16f), limboR = up + V(0.52f, -0.02f, -0.16f);
            h.HandR = Vector3.Lerp(ready, x > 0f ? low : high, side); h.HandL = Vector3.Lerp(readyL, x > 0f ? high : low, side);
            float limbo = Mathf.Clamp01(back) * (1f - 0.6f * side);
            h.HandR = Vector3.Lerp(h.HandR, limboR, limbo); h.HandL = Vector3.Lerp(h.HandL, limboL, limbo);
            if (r.Ball >= 0 && x > 0.05f) h.HandR = Vector3.Lerp(h.HandR, high + V(0.5f, -0.15f, 0.1f), side * 0.7f); // not with the ball into the floor
            return h;
        }

        // ---------------------------------------------------------------- off their feet

        static Hung Stretched(float tuck, float arch) => new Hung
        {
            Hips = V(0f, 0.95f, 0f), HipTurn = Turn(-12f * arch + 30f * tuck, 0f, 0f), ChestTurn = Turn(-26f * arch + 52f * tuck, 0f, 0f), HeadTurn = Turn(-20f * arch + 46f * tuck, 0f, 0f),
            FootL = Vector3.Lerp(V(-0.13f, 0.12f, -0.18f * arch), V(-0.12f, 0.74f, 0.20f), tuck), FootR = Vector3.Lerp(V(0.13f, 0.20f, -0.30f * arch), V(0.12f, 0.70f, 0.22f), tuck),
            KneeL = V(-0.2f, 0.2f * tuck, 1f), KneeR = V(0.2f, 0.2f * tuck, 1f), SoleL = Turn(50f, 0f, 0f), SoleR = Turn(50f, 0f, 0f),
            HandL = Vector3.Lerp(V(-0.24f, 1.98f, 0.10f), V(-0.20f, 0.92f, 0.42f), tuck), HandR = Vector3.Lerp(V(0.24f, 1.98f, 0.10f), V(0.20f, 0.92f, 0.42f), tuck),
            ElbowL = V(-1f, 0f, -0.2f), ElbowR = V(1f, 0f, -0.2f),
        };

        /// <summary>Head first to one side, over the shoulder and back up.</summary>
        static Hung Dive(float u, float way)
        {
            float a = 62f * Ramp(0f, 0.16f, u) + 40f * Ramp(0.14f, 0.5f, u) + 258f * Ramp(0.46f, 0.95f, u), tuck = Ramp(0.40f, 0.58f, u) * (1f - Ramp(0.88f, 1f, u));
            float y = Mathf.Lerp(0.80f, 0.92f, Ramp(0f, 0.2f, u)) - 0.56f * Ramp(0.22f, 0.60f, u) + 0.42f * Ramp(0.74f, 1f, u);
            var h = Stretched(tuck, 0.5f * (1f - tuck));
            h.ChestTurn = h.ChestTurn * Turn(0f, -way * 30f * (1f - tuck), 0f);
            return h.Turned(Turn(0f, 0f, -way * a), V(0f, 0.95f, 0f), V(0f, y, 0f));
        }

        /// <summary>On one knee, the other leg in front, leaning back under it all.</summary>
        static Hung Slide(float u) => new Hung
        {
            Hips = V(-0.05f, 0.34f, -0.05f), HipTurn = Turn(-24f, 16f, 0f), ChestTurn = Turn(-42f, 10f, 4f), HeadTurn = Turn(-14f, 0f, 0f),
            FootL = V(-0.24f, 0.10f, -0.32f), FootR = V(0.14f, 0.12f, 0.72f), SoleL = Turn(70f, -20f, 0f), SoleR = Turn(-28f, 10f, 0f), KneeL = V(-0.5f, -0.35f, 1f), KneeR = V(0.35f, 0.9f, 0.3f),
            HandL = V(-0.52f, 0.16f, -0.44f), HandR = V(0.40f, 0.86f, 0.10f), ElbowL = V(-0.8f, 0.4f, -0.6f), ElbowR = V(0.9f, -0.5f, -0.4f),
        };

        /// <summary>All the way round, forwards (1) or backwards (-1).</summary>
        static Hung Over(float u, float way, float high)
        {
            float go = Ramp(0.10f, 0.90f, u), tuck = Ramp(0.16f, 0.36f, u) * (1f - Ramp(0.66f, 0.86f, u)) * (way > 0f ? 1f : 0.72f), air = Mathf.Clamp01((u - 0.08f) / 0.84f);
            var h = Stretched(tuck, way > 0f ? 0f : 0.9f * (1f - tuck));
            return h.Turned(Turn(way * 360f * go, 0f, 0f), V(0f, 1.02f, 0.02f), V(0f, 0.98f + high * 4f * air * (1f - air), 0f));
        }

        /// <summary>Thrown off their feet, flat on the floor, and up again; out: they stay in the air a while longer.</summary>
        static Hung Fall(Runner r)
        {
            var way = r.Way.sqrMagnitude > 0.01f ? r.Way.normalized : Vector2.down;
            float t = r.T, down = Ramp(0f, 0.40f, t), up = r.Act == Act.Out ? 0f : Ramp(0.72f, 1.06f, t), a = 86f * down * (1f - up), y = Mathf.Lerp(0.90f, 0.17f, Mathf.Clamp01(down * down)) + 0.38f * Mathf.Sin(Mathf.Clamp01(t / 0.40f) * Mathf.PI);
            y += 0.07f * Mathf.Sin(Mathf.Clamp01((t - 0.40f) / 0.16f) * Mathf.PI) + (0.60f - 0.17f) * up;
            float loose = down * (1f - up), curl = Mathf.Sin(Mathf.Clamp01(t / 0.45f) * Mathf.PI);
            var h = new Hung
            {
                Hips = V(0f, 0.95f, 0f), HipTurn = Turn(22f * curl, 0f, 0f), ChestTurn = Turn(-16f * curl + 40f * up, 12f * curl, 0f), HeadTurn = Turn(30f * curl - 8f * loose, 0f, 10f * loose),
                FootL = V(-0.18f - 0.06f * loose, 0.12f + 0.42f * curl + 0.55f * up * (1f - up) * 4f * 0.3f, 0.40f * curl + 0.10f * loose), FootR = V(0.20f, 0.16f + 0.26f * curl + 0.20f * loose, 0.52f * curl + 0.22f * loose),
                KneeL = V(-0.3f, 0f, 1f), KneeR = V(0.35f, 0f, 1f), SoleL = Turn(20f, 0f, 0f), SoleR = Turn(24f, 0f, 0f),
                HandL = V(-0.50f - 0.12f * loose, 1.42f + 0.30f * curl - 0.12f * loose, 0.42f * curl), HandR = V(0.50f + 0.10f * loose, 1.38f + 0.42f * curl - 0.22f * loose, 0.34f * curl),
                ElbowL = V(-0.6f, -0.6f, -0.5f), ElbowR = V(0.6f, -0.6f, -0.5f),
            };
            var round = Vector3.Cross(Vector3.up, V(way.x, 0f, way.y));
            return h.Turned(Quaternion.AngleAxis(a, round), V(0f, 0.95f, 0f), V(0f, y, 0f));
        }

        // ---------------------------------------------------------------- all together

        static float Lands(float t, float lasts) => Ramp(0f, 0.07f, t) * (1f - Ramp(lasts - 0.10f, lasts, t));

        public static void Set(Runner r, Pose pose)
        {
            var h = Legs(r);
            switch (r.Act)
            {
                case Act.Plant: h = Hung.Mix(h, Rooted(r), Ramp(0f, 0.09f, r.T)); break;
                case Act.Dive: h = Hung.Mix(h, Dive(r.T / Rules.DiveFor, r.Way.x < 0f ? -1f : 1f), Lands(r.T, Rules.DiveFor)); break;
                case Act.Slide: h = Hung.Mix(h, Slide(r.T / Rules.SlideFor), Ramp(0f, 0.10f, r.T) * (1f - Ramp(Rules.SlideFor - 0.16f, Rules.SlideFor, r.T))); break;
                case Act.Flip: h = Hung.Mix(h, Over(r.T / Rules.FlipFor, -1f, Rules.FlipHigh), Lands(r.T, Rules.FlipFor)); break;
                case Act.Hop: h = Hung.Mix(h, Over(r.T / Rules.HopFor, 1f, Rules.HopHigh), Lands(r.T, Rules.HopFor)); break;
                case Act.Down: h = Hung.Mix(h, Fall(r), Ramp(0f, 0.05f, r.T) * (1f - Ramp(Rules.DownFor - 0.14f, Rules.DownFor, r.T))); break;
                case Act.Out: h = Hung.Mix(h, Fall(r), Ramp(0f, 0.05f, r.T)); break;
            }

            // How much of the arms is free for a ball: not while tumbling
            float upright = r.Standing ? r.Dodging ? 0.35f : 1f : 0f;
            Arms(r, ref h, upright);

            // From how it hangs to where every bone is
            Vector3 root = r.Root;
            Quaternion q = r.Turn;
            var at = pose.At; var turn = pose.Turn;
            // Nobody goes through the floor
            h.FootL.y = Mathf.Max(h.FootL.y, 0.05f); h.FootR.y = Mathf.Max(h.FootR.y, 0.05f); h.HandL.y = Mathf.Max(h.HandL.y, 0.05f); h.HandR.y = Mathf.Max(h.HandR.y, 0.05f);
            at[Hips] = h.Hips; turn[Hips] = h.HipTurn;
            Bend(pose, Spine, Quaternion.Slerp(h.HipTurn, h.ChestTurn, 0.5f));
            Bend(pose, Chest, h.ChestTurn);
            Bend(pose, Neck, Quaternion.Slerp(h.ChestTurn, h.HeadTurn, 0.5f));
            Bend(pose, Head, h.HeadTurn);
            Limb(pose, ArmL, h.HandL, h.ElbowL, h.ChestTurn);
            Limb(pose, ArmR, h.HandR, h.ElbowR, h.ChestTurn);
            Twist(pose, ForeL, V(-Inside.x, Inside.y, 0f), h.PalmL, h.GripL);
            Twist(pose, ForeR, Inside, h.PalmR, h.GripR);
            Limb(pose, ThighL, h.FootL, h.KneeL, h.HipTurn);
            Limb(pose, ThighR, h.FootR, h.KneeR, h.HipTurn);
            turn[FootL] = h.SoleL; turn[FootR] = h.SoleR;

            // Rolling and falling, they lie on the floor and not in it
            float under = Mathf.Min(pose.Top.y - 0.14f, Mathf.Min(at[Hips].y - 0.13f, Mathf.Min(at[Chest].y - 0.12f, at[Neck].y - 0.09f)));
            under = Mathf.Min(under, Mathf.Min(Mathf.Min(at[CalfL].y, at[CalfR].y) - 0.06f, Mathf.Min(at[FootL].y, at[FootR].y) - 0.045f));
            if (under < 0f) for (int k = 0; k < Bones; k++) at[k].y -= under;

            // A ball sits in the right hand; one that has just been caught comes out of both
            Vector3 fingers = turn[HandR] * (Rest[HandR] - Rest[ForeR]).normalized, held = at[HandR] + fingers * 0.085f + turn[HandR] * Inside * (Rules.Radius + 0.020f), between = (at[HandL] + at[HandR]) * 0.5f + h.ChestTurn * V(0f, 0.03f, 0.10f);
            pose.Ball = Vector3.Lerp(between, held, Ramp(0.22f, 0.42f, r.SinceCatch));

            for (int k = 0; k < Bones; k++) { at[k] = root + q * at[k]; turn[k] = q * turn[k]; }
            pose.Ball = root + q * pose.Ball;
        }

        static void Arms(Runner r, ref Hung h, float free)
        {
            if (r.Ball >= 0)
            {
                // Out to the side and low, where it is out of the way
                var carry = h.Hips + h.ChestTurn * V(0.40f, 0.18f, 0.12f);
                h.HandR = Vector3.Lerp(h.HandR, carry, 0.75f * free * (1f - Mathf.Clamp01(r.Lean.magnitude)));
                h.PalmR = h.ChestTurn * V(-0.25f, 1f, 0.35f); h.GripR = 1f;
            }
            float yaw = Mathf.Clamp(r.Yaw, -75f, 75f), pitch = r.Pitch, wound = Ease(r.Arm) * Mathf.Max(free, 0.5f), done = r.Ball < 0 ? 1f - Ramp(0.20f, 0.46f, r.SinceThrow) : 0f;
            if (!r.Standing) return;
            var aim = Turn(0f, yaw * 0.75f, 0f);
            if (wound > 0.001f || r.Swing > 0f)
            {
                // Drawn back behind the head, the other arm pointing the way; then it comes over
                float over = r.Swing > 0f ? 1f - r.Swing / Rules.Release : 0f, deep = 0.75f + 0.25f * r.Charge;
                Vector3 chest = h.Hips + h.ChestTurn * V(0f, 0.42f, 0f), back = chest + aim * V(0.42f, 0.26f - pitch * 0.001f, -0.34f * deep), front = chest + aim * V(0.16f, 0.30f + pitch * 0.004f, 0.48f), point = chest + aim * V(-0.14f, 0.14f + pitch * 0.006f, 0.52f);
                float w = Mathf.Max(wound, r.Swing > 0f ? 1f : 0f);
                h.HandR = Vector3.Lerp(h.HandR, Vector3.Lerp(back, front, over), w);
                h.HandL = Vector3.Lerp(h.HandL, Vector3.Lerp(point, chest + aim * V(-0.34f, -0.05f, 0.18f), over), w);
                h.ElbowR = Vector3.Lerp(h.ElbowR, V(1f, 0.1f, -0.4f), w);
                h.PalmR = Vector3.Slerp(h.PalmR.normalized, aim * V(-0.15f, Mathf.Lerp(0.75f, 0.1f, over), 1f).normalized, w);
                h.ChestTurn = Quaternion.Slerp(Quaternion.identity, Turn(-0.35f * pitch - 6f, Mathf.Lerp(46f, -16f, over) * deep + yaw * 0.6f, 0f), w) * h.ChestTurn;
                h.HipTurn = Quaternion.Slerp(Quaternion.identity, Turn(0f, Mathf.Lerp(24f, -6f, over) + yaw * 0.3f, 0f), w) * h.HipTurn;
            }
            else if (done > 0.001f)
            {
                Vector3 chest = h.Hips + h.ChestTurn * V(0f, 0.42f, 0f);
                float through = Ease(r.SinceThrow / 0.13f);
                h.HandR = Vector3.Lerp(h.HandR, Vector3.Lerp(chest + aim * V(0.16f, 0.30f, 0.48f), chest + aim * V(-0.20f, -0.24f, 0.44f), through), done);
                h.HandL = Vector3.Lerp(h.HandL, chest + aim * V(-0.42f, -0.18f, -0.16f), done);
                h.ChestTurn = Quaternion.Slerp(Quaternion.identity, Turn(16f * through, -16f - 26f * through + yaw * 0.6f, 0f), done) * h.ChestTurn;
                h.HipTurn = Quaternion.Slerp(Quaternion.identity, Turn(0f, -14f * through + yaw * 0.3f, 0f), done) * h.HipTurn;
            }
            h.HeadTurn = Quaternion.Slerp(Quaternion.identity, Turn(-0.45f * pitch, yaw * 0.7f, 0f), free * (r.Leaning ? 0.3f : 1f)) * h.HeadTurn;

            // Both hands shoot out for the catch, and give way with it
            float open = r.Ready && r.SincePress < Rules.Catch + 0.06f && r.Ball < 0 ? Ramp(0f, 0.05f, r.SincePress) : 0f, got = 1f - Ramp(0.24f, 0.44f, r.SinceCatch);
            if (got > 0f)
            {
                Vector3 chest = h.Hips + h.ChestTurn * V(0f, 0.34f, 0f), where = Quaternion.Inverse(r.Turn) * (r.Grab - r.Root), near = Vector3.Lerp(where, chest + V(0f, -0.02f, 0.30f), Ease(r.SinceCatch / 0.22f));
                h.HandL = Vector3.Lerp(h.HandL, near + V(-0.17f, 0f, -0.10f), got); h.HandR = Vector3.Lerp(h.HandR, near + V(0.17f, 0f, -0.10f), got);
                h.PalmL = V(1f, 0.1f, 0.5f); h.GripL = got; h.PalmR = Vector3.Slerp(h.GripR > 0f ? h.PalmR.normalized : V(-1f, 0.1f, 0.5f).normalized, V(-1f, 0.1f, 0.5f).normalized, got); h.GripR = Mathf.Max(h.GripR, got);
                h.ChestTurn = Quaternion.Slerp(Quaternion.identity, Turn(-14f * Mathf.Sin(Mathf.Clamp01(r.SinceCatch / 0.3f) * Mathf.PI), 0f, 0f), got * free) * h.ChestTurn;
            }
            else if (open > 0f)
            {
                Vector3 chest = h.Hips + h.ChestTurn * V(0f, 0.34f, 0f);
                h.HandL = Vector3.Lerp(h.HandL, chest + V(-0.13f, 0.06f, 0.50f), open * free); h.HandR = Vector3.Lerp(h.HandR, chest + V(0.13f, 0.06f, 0.50f), open * free);
                h.PalmL = V(0.35f, 0.1f, 1f); h.PalmR = V(-0.35f, 0.1f, 1f); h.GripL = h.GripR = open * free;
            }
        }

        // ---------------------------------------------------------------- bones

        /// <summary>Where a bone hangs from the one before it.</summary>
        static Vector3 Joint(Pose p, int k) => p.At[Parent[k]] + p.Turn[Parent[k]] * (Rest[k] - Rest[Parent[k]]);
        static void Bend(Pose p, int k, Quaternion q) { p.At[k] = Joint(p, k); p.Turn[k] = q; }

        /// <summary>An arm or a leg, so that its end gets to a spot, or as near as it can. pole: where the elbow or the knee points.</summary>
        static void Limb(Pose p, int upper, Vector3 to, Vector3 pole, Quaternion before)
        {
            Vector3 from = Joint(p, upper), way = to - from;
            float a = (Rest[upper + 1] - Rest[upper]).magnitude, b = (Rest[upper + 2] - Rest[upper + 1]).magnitude, far = Mathf.Clamp(way.magnitude, Mathf.Abs(a - b) + 0.06f, a + b - 0.002f);
            way = way.sqrMagnitude > 1e-8f ? way.normalized : Vector3.down;
            float along = (a * a - b * b + far * far) / (2f * far), off = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Vector3 side = pole - way * Vector3.Dot(pole, way);
            side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.Cross(way, Vector3.right).normalized;
            Vector3 mid = from + way * along + side * off, end = from + way * far;
            p.At[upper] = from;
            p.Turn[upper] = Swung(before, Rest[upper + 1] - Rest[upper], mid - from);
            p.At[upper + 1] = mid;
            p.Turn[upper + 1] = Swung(p.Turn[upper], Rest[upper + 2] - Rest[upper + 1], end - mid);
            p.At[upper + 2] = end;
        }

        /// <summary>What the inside of the right hand faces on the model as it was made.</summary>
        static readonly Vector3 Inside = new Vector3(-0.643f, -0.766f, 0f);

        /// <summary>Turns a hand over, to face its inside that way. Half of it the forearm does.</summary>
        static void Twist(Pose p, int fore, Vector3 inside, Vector3 wanted, float much)
        {
            var q = p.Turn[fore];
            float turn = 0f;
            if (much > 0f)
            {
                Vector3 round = q * (Rest[fore + 1] - Rest[fore]).normalized, now = q * inside, to = Vector3.ProjectOnPlane(wanted, round);
                if (to.sqrMagnitude > 1e-6f) turn = Mathf.Atan2(Vector3.Dot(round, Vector3.Cross(now, to)), Vector3.Dot(now, to)) * Mathf.Rad2Deg * much;
                p.Turn[fore] = Quaternion.AngleAxis(turn * 0.5f, round) * q;
                q = Quaternion.AngleAxis(turn, round) * q;
            }
            p.Turn[fore + 1] = q;
        }

        /// <summary>Turned so that it runs that way, with no more twist than it has to have.</summary>
        static Quaternion Swung(Quaternion before, Vector3 rest, Vector3 way) => Quaternion.FromToRotation(before * rest, way) * before;
    }
}
