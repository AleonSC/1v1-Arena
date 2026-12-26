using Den.Sim;
using UnityEngine;

namespace Foam.Sim
{
    /// <summary>
    /// How far a spot is from somebody, as you see them: every limb where the stance has it. So a dodge that looks like a miss is one.
    /// Everything is their own way round, as if they stood at the origin and looked along z.
    /// </summary>
    public static class Body
    {
        static readonly (Limb limb, Vector3 a, Vector3 b, float size)[] parts =
        {
            (Limb.Head, new Vector3(0f, 0.165f, 0f), new Vector3(0f, 0.215f, 0f), 0.150f),
            (Limb.Chest, new Vector3(0f, 0.05f, 0f), new Vector3(0f, 0.20f, 0f), 0.118f),
            (Limb.Chest, new Vector3(-0.085f, 0.235f, 0f), new Vector3(0.085f, 0.235f, 0f), 0.070f),
            (Limb.Hips, new Vector3(-0.03f, 0f, 0f), new Vector3(0.03f, 0f, 0f), 0.118f),
            (Limb.ThighL, new Vector3(0f, -0.04f, 0f), new Vector3(0f, -Frame.Thigh, 0f), 0.068f),
            (Limb.ThighR, new Vector3(0f, -0.04f, 0f), new Vector3(0f, -Frame.Thigh, 0f), 0.068f),
            (Limb.ShinL, new Vector3(0f, 0f, 0f), new Vector3(0f, -Frame.Shin, 0f), 0.054f),
            (Limb.ShinR, new Vector3(0f, 0f, 0f), new Vector3(0f, -Frame.Shin, 0f), 0.054f),
            (Limb.FootL, new Vector3(0f, -0.03f, -0.03f), new Vector3(0f, -0.035f, 0.085f), 0.042f),
            (Limb.FootR, new Vector3(0f, -0.03f, -0.03f), new Vector3(0f, -0.035f, 0.085f), 0.042f),
            (Limb.ArmL, new Vector3(0f, -0.02f, 0f), new Vector3(0f, -Frame.Arm, 0f), 0.048f),
            (Limb.ArmR, new Vector3(0f, -0.02f, 0f), new Vector3(0f, -Frame.Arm, 0f), 0.048f),
            (Limb.ForeL, new Vector3(0f, 0f, 0f), new Vector3(0f, -Frame.Fore, 0f), 0.040f),
            (Limb.ForeR, new Vector3(0f, 0f, 0f), new Vector3(0f, -Frame.Fore, 0f), 0.040f),
            (Limb.HandL, new Vector3(0f, -0.02f, 0f), new Vector3(0f, -0.065f, 0f), 0.036f),
            (Limb.HandR, new Vector3(0f, -0.02f, 0f), new Vector3(0f, -0.065f, 0f), 0.036f),
        };

        /// <summary>Metres from p to the nearest skin or cloth, below 0 inside, and what that belongs to.</summary>
        public static float Reach(Stance s, Vector3 p, out Limb limb)
        {
            float best = float.MaxValue;
            limb = Limb.Hips;
            foreach (var (l, a, b, size) in parts)
            {
                Vector3 at = s.At[(int)l], from = at + s.Turn[(int)l] * a, d = at + s.Turn[(int)l] * b - from, to = p - from;
                float far = (to - d * Mathf.Clamp01(Vector3.Dot(to, d) / Mathf.Max(d.sqrMagnitude, 1e-8f))).magnitude - size;
                if (far < best) { best = far; limb = l; }
            }
            return best;
        }

        /// <summary>The nearest a dart on this line will come to somebody who stays as they are, from now on, where that is and how far it still has to fly.</summary>
        public static float Passing(Stance s, Vector3 p, Vector3 way, out Vector3 where, out float along)
        {
            float best = float.MaxValue;
            along = 0f;
            way = way.normalized;
            foreach (var (l, a, b, size) in parts)
            {
                Vector3 at = s.At[(int)l], from = at + s.Turn[(int)l] * a, d = at + s.Turn[(int)l] * b - from, r = p - from;
                // Where the line and the middle of the limb are nearest to each other
                float dd = Mathf.Max(d.sqrMagnitude, 1e-8f), wd = Vector3.Dot(way, d), wr = Vector3.Dot(way, r), dr = Vector3.Dot(d, r), square = dd - wd * wd;
                float on = square > 1e-7f ? Mathf.Clamp01((dr - wr * wd) / square) : 0.5f, t = Mathf.Max(0f, wd * on - wr);
                on = Mathf.Clamp01((dr + wd * t) / dd);
                float far = (r + way * t - d * on).magnitude - size;
                if (far < best) { best = far; along = t; }
            }
            where = p + way * along;
            return best;
        }
    }
}
