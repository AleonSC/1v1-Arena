using Fair;
using UnityEngine;
using Pose = Fair.Pose;

namespace Tin
{
    /// <summary>How Red and Blue stand, run, kick and fall. What a Pose is and how it gets to the shader is Pop 'Em's (PopEm/FairPose.cs), but these two have longer legs.</summary>
    public static class TinPose
    {
        const float Hip = 0.70f;
        public const float Size = 0.92f;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static Pose Stand(float beat)
        {
            float dip = 0.03f * (0.5f - 0.5f * Mathf.Cos(beat * Mathf.PI * 2f)), sway = Mathf.Sin(beat * Mathf.PI);
            return new Pose
            {
                KneeL = V(-0.17f - dip, 0.38f, 0.10f), FootL = V(-0.15f, 0.09f, 0.04f), KneeR = V(0.17f + dip, 0.38f, 0.10f), FootR = V(0.15f, 0.09f, -0.04f),
                ElbowL = V(-0.34f, 0.22f, 0.04f), HandL = V(-0.32f, 0.10f - dip, 0.22f), FingersL = V(0.2f, -0.2f, 1f), ElbowR = V(0.34f, 0.22f, 0.04f), HandR = V(0.32f, 0.10f - dip, 0.22f), FingersR = V(-0.2f, -0.2f, 1f),
                Hip = Hip - 0.05f - dip, Lean = 8f, Side = sway * 2f, Head = V(-4f, 0f, sway * 3f),
            };
        }

        /// <summary>phase: in steps, two to a round. hard: 0 to 1.</summary>
        public static Pose Run(float phase, float hard)
        {
            float a = phase * Mathf.PI;
            void Leg(float turn, float x, out Vector3 knee, out Vector3 foot, out float toe)
            {
                float c = Mathf.Cos(turn), up = Mathf.Max(0f, Mathf.Sin(turn)), reach = Mathf.Lerp(0.2f, 0.48f, hard), lift = Mathf.Lerp(0.12f, 0.36f, hard) * up;
                foot = V(x, 0.09f + lift, reach * c - 0.06f * hard); knee = V(x * 1.35f, 0.40f + lift * 0.42f, reach * c * 0.5f + 0.08f + 0.13f * up); toe = c > 0f ? 22f * c * hard : 62f * c * hard;
            }
            var p = new Pose { Hip = Hip - 0.03f + 0.06f * Mathf.Abs(Mathf.Sin(a)) * hard, Lean = Mathf.Lerp(6f, 19f, hard), Side = 5f * Mathf.Sin(a) * hard, Head = V(-9f * hard, 0f, -4f * Mathf.Sin(a) * hard) };
            Leg(-a, -0.1f, out p.KneeL, out p.FootL, out p.ToeL); Leg(-a + Mathf.PI, 0.1f, out p.KneeR, out p.FootR, out p.ToeR);
            float w = Mathf.Cos(a) * Mathf.Lerp(0.5f, 1f, hard);
            p.ElbowL = V(-0.34f, 0.20f, -0.10f - 0.17f * w); p.HandL = V(-0.27f, 0.30f - 0.16f * w, 0.20f - 0.32f * w); p.FingersL = V(0.1f, 0.6f, 0.8f);
            p.ElbowR = V(0.34f, 0.20f, -0.10f + 0.17f * w); p.HandR = V(0.27f, 0.30f + 0.16f * w, 0.20f + 0.32f * w); p.FingersR = V(-0.1f, 0.6f, 0.8f);
            return p;
        }

        /// <summary>The foot goes back. Below the hips it can still be running. far: 0 to 1.</summary>
        public static Pose Wind(Pose p, float far, float shake)
        {
            float k = Mathf.Lerp(0.35f, 1f, far), s = Mathf.Sin(shake * 60f) * 0.012f * far;
            var q = p;
            q.KneeR = V(0.13f, 0.42f, -0.16f * k); q.FootR = V(0.12f + s, 0.20f + 0.34f * k, -0.34f - 0.34f * k); q.ToeR = -70f * k;
            q.Lean = 10f + 14f * far; q.Side = -6f * k; q.Hip = Hip - 0.03f - 0.05f * far;
            q.ElbowL = V(-0.34f, 0.40f, 0.20f * k); q.HandL = V(-0.34f, 0.60f, 0.46f * k); q.FingersL = V(-0.2f, 0.6f, 1f);
            q.ElbowR = V(0.40f, 0.34f, -0.18f * k); q.HandR = V(0.58f, 0.42f, -0.36f * k); q.FingersR = V(0.5f, 0.5f, -0.6f);
            q.Head = V(-10f, 0f, 5f * k);
            return q;
        }

        /// <summary>And comes forward. u: 0 where it was, 1 at the can, 2 as high as it gets. force: how hard it was meant.</summary>
        public static Pose Swing(float u, float force)
        {
            float f = Mathf.Lerp(0.55f, 1f, force);
            var back = Wind(Stand(0f), force, 0f);
            var hit = Stand(0f);
            hit.KneeR = V(0.11f, 0.42f, 0.30f); hit.FootR = V(0.07f, 0.24f, 0.70f * f + 0.10f); hit.ToeR = 24f; hit.Hip = Hip - 0.02f; hit.Lean = -6f * f; hit.Side = -5f;
            hit.ElbowL = V(-0.38f, 0.40f, -0.02f); hit.HandL = V(-0.60f, 0.52f, 0.06f); hit.FingersL = V(-1f, 0.4f, 0f); hit.ElbowR = V(0.38f, 0.36f, -0.12f); hit.HandR = V(0.56f, 0.40f, -0.26f); hit.FingersR = V(0.6f, 0.3f, -0.8f);
            var top = hit;
            top.KneeR = V(0.10f, Mathf.Lerp(0.52f, 0.78f, force), 0.40f); top.FootR = V(0.04f, Mathf.Lerp(0.42f, 1.02f, force), Mathf.Lerp(0.66f, 0.84f, force)); top.ToeR = Mathf.Lerp(30f, 66f, force); top.Lean = -20f * f; top.Hip = Hip + 0.05f * force;
            top.HandL = V(-0.66f, 0.74f, 0.10f); top.HandR = V(0.66f, 0.62f, -0.18f); top.FootL.y += 0.05f * force; top.ToeL = -20f * force; top.Head = V(8f * f, 0f, 0f);
            return u < 1f ? Pose.Lerp(back, hit, u * u) : Pose.Lerp(hit, top, Mathf.Sin(Mathf.Clamp01(u - 1f) * Mathf.PI * 0.5f));
        }

        /// <summary>There was nothing there to kick.</summary>
        public static Pose Miss(float t)
        {
            float a = Mathf.Sin(t * 21f), b = Mathf.Cos(t * 21f);
            var p = Swing(1.7f, 0.8f);
            p.Lean = -30f + 6f * a; p.Side = 12f * b; p.HandL = V(-0.62f, 0.66f + 0.16f * a, 0.1f * b); p.HandR = V(0.62f, 0.66f - 0.16f * a, 0.1f * b); p.Head = V(12f, 0f, 9f * b);
            return p;
        }

        /// <summary>Flat on the back: TinShow lays it down. t: seconds since.</summary>
        public static Pose Flat(float t)
        {
            float k = Mathf.Exp(-t * 3f), a = Mathf.Sin(t * 17f) * k;
            return new Pose
            {
                KneeL = V(-0.26f, 0.42f, 0.26f * k), FootL = V(-0.34f, 0.14f, 0.10f + 0.5f * k), KneeR = V(0.26f, 0.42f, 0.34f * k + 0.05f), FootR = V(0.32f, 0.14f, 0.08f + 0.6f * k + 0.1f * a), ToeL = 10f, ToeR = 10f,
                ElbowL = V(-0.42f, 0.46f, 0.05f), HandL = V(-0.66f, 0.60f + 0.1f * a, 0.05f + 0.4f * k), FingersL = V(-1f, 0.4f, 0f), ElbowR = V(0.42f, 0.44f, 0.05f), HandR = V(0.66f, 0.52f - 0.1f * a, 0.05f + 0.4f * k), FingersR = V(1f, 0.4f, 0f), Hip = Hip, Head = V(0f, 0f, 20f * a),
            };
        }

        /// <summary>A string, in with it.</summary>
        public static Pose Haul(Pose p, float t)
        {
            float a = Mathf.Sin(t * 24f);
            p.ElbowL = V(-0.32f, 0.22f, 0.10f); p.HandL = V(-0.08f, 0.24f, 0.32f + 0.12f * a); p.FingersL = V(0.6f, 0.2f, 0.8f);
            p.ElbowR = V(0.32f, 0.26f, 0.10f); p.HandR = V(0.08f, 0.32f, 0.32f - 0.12f * a); p.FingersR = V(-0.6f, 0.2f, 0.8f); p.Lean = -14f;
            return p;
        }

        /// <summary>The left hand has a camera in it, next to the head: whatever the rest does, it's held up. high: 0 to 1, over somebody's head.</summary>
        public static Pose Film(Pose p, float high) { p.ElbowL = V(-0.44f, 0.36f + 0.24f * high, 0.10f); p.HandL = V(-0.37f + 0.05f * high, 0.60f + 0.50f * high, 0.26f); p.FingersL = V(0.1f, 1f, 0.25f); return p; }

        /// <summary>An arm at somebody who isn't in the picture.</summary>
        public static Pose Reach(Pose p) { p.ElbowR = V(0.32f, 0.44f, 0.28f); p.HandR = V(0.16f, 0.60f, 0.62f); p.FingersR = V(-0.1f, 0.3f, 1f); p.Lean += 6f; return p; }

        public static Pose Win(float t)
        {
            float a = Mathf.Abs(Mathf.Sin(t * 6.5f)), b = Mathf.Sin(t * 13f);
            var p = Stand(0f);
            p.ElbowL = V(-0.32f, 0.66f, 0.05f); p.HandL = V(-0.36f, 1.02f, 0.05f + 0.05f * b); p.FingersL = V(-0.2f, 1f, 0f); p.ElbowR = V(0.32f, 0.66f, 0.05f); p.HandR = V(0.36f, 1.02f, 0.05f - 0.05f * b); p.FingersR = V(0.2f, 1f, 0f);
            p.Lean = -6f; p.Hip = Hip - 0.08f + 0.10f * a; p.KneeL.z += 0.10f * (1f - a); p.KneeR.z += 0.10f * (1f - a); p.Head = V(-10f, 0f, 4f * b);
            return p;
        }

        public static Pose Lose(float t)
        {
            var p = Stand(t * 0.4f);
            p.Lean = 24f; p.Head = V(26f, 7f * Mathf.Sin(t * 3f), 0f); p.ElbowL = V(-0.26f, 0.16f, 0.10f); p.HandL = V(-0.24f, -0.12f, 0.20f); p.FingersL = V(0f, -1f, 0.1f); p.ElbowR = V(0.26f, 0.16f, 0.10f); p.HandR = V(0.24f, -0.12f, 0.20f); p.FingersR = V(0f, -1f, 0.1f);
            return p;
        }
    }

    /// <summary>Which pieces of a face can be seen: see PART in Art/KickTheCan/models.py.</summary>
    public static class Looks
    {
        const int Open = 1 << 1, Shut = 1 << 2, Cross = 1 << 3, Grin = 1 << 4, Oh = 1 << 5, Sly = 1 << 6, Grit = 1 << 7;
        public const int Glad = Open | Grin, Mean = Open | Sly, Tense = Open | Grit, Shock = Open | Oh, Hurt = Cross | Oh, Blink = Shut | Sly, Laugh = Shut | Grin;
    }
}
