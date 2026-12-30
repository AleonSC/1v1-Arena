using Crash.Sim;
using UnityEngine;
using Pose = Crash.Sim.Pose;

namespace Crash
{
    /// <summary>
    /// The rules change some things from one step to the next: a hit makes someone flinch, an arm gives out, two legs too
    /// many put them on their knees. This lets the picture get there in a moment instead of at once.
    /// </summary>
    public sealed class CrashEase
    {
        const int Points = Pose.Bones * 3 + 7;
        readonly Vector3[] shown = new Vector3[Points], off = new Vector3[Points], now = new Vector3[Points];
        readonly Fighter was = new Fighter();
        float time, over;
        bool any;

        /// <summary>Call once a frame with the pose as the rules have it. It's changed to what should be on the screen.</summary>
        public void Update(Fighter f, Pose p, float dt)
        {
            Read(p, now);
            if (any && Jumped(f))
            {
                float far = 0f;
                for (int i = 0; i < Points; i++)
                {
                    off[i] = shown[i] - now[i];
                    // Directions don't count: they turn along with the rest.
                    if (i < Pose.Bones * 2) far = Mathf.Max(far, off[i].magnitude);
                }
                // The further, the longer: falling takes time. Someone who is suddenly somewhere else altogether starts afresh.
                over = off[0].magnitude > 0.8f ? 0f : 0.09f + 0.3f * Mathf.Min(far, 1f);
                time = 0f;
            }
            any = true;
            was.Flinch = f.Flinch; was.HasShield = f.HasShield; was.KnifeHand = f.KnifeHand;
            was.ArmR = f.ArmR; was.ArmL = f.ArmL; was.LegR = f.LegR; was.LegL = f.LegL; was.Stage = f.Stage; was.Fall = f.Fall; was.Stumble = f.Stumble;
            time += dt;
            float left = over > 0f ? 1f - Mathf.SmoothStep(0f, 1f, time / over) : 0f;
            for (int i = 0; i < Points; i++) shown[i] = now[i] + off[i] * left;
            if (left > 0f) Write(p, shown);
        }

        bool Jumped(Fighter f) =>
            f.Flinch > was.Flinch + 0.05f || f.Stumble > was.Stumble + 0.05f || f.HasShield != was.HasShield || f.KnifeHand != was.KnifeHand
            || f.ArmR >= 1f != was.ArmR >= 1f || f.ArmL >= 1f != was.ArmL >= 1f || f.LegR >= 1f != was.LegR >= 1f || f.LegL >= 1f != was.LegL >= 1f
            || f.Fall > 0f != was.Fall > 0f
            // The end of the fight breaks off a jab half way.
            || f.Stage == Stage.Ready && (was.Stage == Stage.Thrust || was.Stage == Stage.Hold || was.Stage == Stage.Windup || was.Stage == Stage.Charge);

        static void Read(Pose p, Vector3[] to)
        {
            for (int i = 0; i < Pose.Bones; i++) { to[i] = p.From[i]; to[Pose.Bones + i] = p.To[i]; to[Pose.Bones * 2 + i] = p.Pole[i]; }
            int n = Pose.Bones * 3;
            to[n] = p.Eye; to[n + 1] = p.Grip; to[n + 2] = p.Blade; to[n + 3] = p.BladeUp; to[n + 4] = p.Boss; to[n + 5] = p.Face; to[n + 6] = p.FaceUp;
        }

        static void Write(Pose p, Vector3[] from)
        {
            for (int i = 0; i < Pose.Bones; i++)
            {
                p.From[i] = from[i];
                p.To[i] = from[Pose.Bones + i];
                p.Pole[i] = Geo.Square(from[Pose.Bones * 2 + i], (p.To[i] - p.From[i]).normalized);
            }
            int n = Pose.Bones * 3;
            p.Eye = from[n]; p.Grip = from[n + 1]; p.Boss = from[n + 4];
            p.Blade = Way(from[n + 2], p.Blade); p.BladeUp = Geo.Square(from[n + 3], p.Blade);
            p.Face = Way(from[n + 5], p.Face); p.FaceUp = Geo.Square(from[n + 6], p.Face);
        }

        /// <summary>Half way between opposite directions there is none.</summary>
        static Vector3 Way(Vector3 v, Vector3 or) => v.sqrMagnitude > 0.01f ? v.normalized : or;
    }
}
