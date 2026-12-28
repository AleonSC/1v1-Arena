using UnityEngine;

namespace Den.Sim
{
    /// <summary>Somebody with a shopping cart, as big as they are at home. The handle is in front of them: see Stance.Handle.</summary>
    public struct Errand
    {
        /// <summary>Metres a second, and how far through a step they are: the whole part doesn't matter.</summary>
        public float Speed, Step;
        /// <summary>-1 to 1: how hard they turn, to the right.</summary>
        public float Turn;
        /// <summary>0 to 1: standing on the back of it, knocked silly, and their right hand off after something at Goal.</summary>
        public float Ride, Silly, Grab;
        public Vector3 Goal;
        /// <summary>1: they've won. -1: they haven't.</summary>
        public float Mood;
        /// <summary>Where they look: degrees to the right, and down.</summary>
        public float LookYaw, LookPitch;
    }

    /// <summary>Shopping: Express Lane's way to use the same bodies.</summary>
    public sealed partial class Stance
    {
        /// <summary>The middle of the cart's handle, and of the bar to stand on under it.</summary>
        public static readonly Vector3 Handle = new Vector3(0f, 0.855f, 0.309f), Bar = new Vector3(0f, 0.170f, 0.273f);
        const float Grip = 0.125f;

        /// <summary>Metres for one step with each foot, at a speed.</summary>
        public static float StepLength(float speed) => Mathf.Lerp(0.8f, 1.75f, Mathf.Clamp01(Mathf.Abs(speed) / 3f));

        /// <summary>A foot of somebody who runs: it's on the floor for less than half of the time.</summary>
        static void Run(float phase, float s, float k, out float z, out float y, out float pitch)
        {
            const float down = 0.4f, off = 42f;
            phase -= Mathf.Floor(phase);
            if (phase < down) { float g = phase / down; z = Mathf.Lerp(s, -s, g); pitch = Roll(g, off) * k; y = Mathf.Max(0.03f * k * Q.Ease(0.6f, 1f, g), Tipped(pitch)); return; }
            float q = (phase - down) / (1f - down);
            pitch = (Mathf.Lerp(off, -12f, Q.Ease(q)) + 40f * Mathf.Sin(Mathf.Sqrt(q) * Mathf.PI) * (1f - q)) * k;
            z = Mathf.Lerp(-s, s, Q.Ease(q)) - 0.05f * Mathf.Sin(q * Mathf.PI) * k; y = Mathf.Max(Mathf.Sin(q * Mathf.PI) * 0.19f * k + 0.03f * k * (1f - q), Tipped(pitch));
        }

        static void Hold(ref Aim a, float t, float strain)
        {
            float jog = 0.004f * strain * Mathf.Sin(t * 23f);
            a.HandL = Handle + new Vector3(-Grip, 0.038f + jog, -0.045f); a.HandR = Handle + new Vector3(Grip, 0.038f - jog, -0.045f);
            a.HandTurnL = Q.Euler(-62f, 14f, 0f); a.HandTurnR = Q.Euler(-62f, -14f, 0f);
            a.ElbowL = new Vector3(-0.8f, -0.7f, -0.6f); a.ElbowR = new Vector3(0.8f, -0.7f, -0.6f);
        }

        /// <summary>Behind the cart: standing, running, or leaning into a turn.</summary>
        static Aim Pushing(in Errand e, float t)
        {
            var a = Stand(t);
            float k = Mathf.Clamp01(Mathf.Abs(e.Speed) / 3f), s = StepLength(e.Speed) * 0.4f * 0.5f * Mathf.Clamp01(Mathf.Abs(e.Speed) * 2f), swing = Mathf.Cos(e.Step * 2f * Mathf.PI), bob = Mathf.Cos(e.Step * 4f * Mathf.PI);
            Run(e.Step, s, Mathf.Clamp01(k * 1.4f), out float zl, out float yl, out float al);
            Run(e.Step + 0.5f, s, Mathf.Clamp01(k * 1.4f), out float zr, out float yr, out float ar);
            float back = 0.05f + 0.05f * k; // the hips stay behind, the shoulders go ahead
            a.FootL = new Vector3(-0.078f, Frame.Ankle + yl, zl - back); a.FootR = new Vector3(0.078f, Frame.Ankle + yr, zr - back);
            a.FootTurnL = Q.Euler(al, -5f, 0f); a.FootTurnR = Q.Euler(ar, 5f, 0f);
            a.Hips = new Vector3(0.012f * e.Turn, 0.560f - 0.020f * k - 0.018f * k * bob, -back);
            a.HipsTurn = Q.Euler(6f + 10f * k, 6f * k * swing, -5f * e.Turn * k);
            a.ChestTurn = Q.Euler(9f + 13f * k, -5f * k * swing + 6f * e.Turn, -8f * e.Turn * k);
            a.HeadTurn = Q.Euler(4f * k, 0f, -5f * e.Turn * k);
            Hold(ref a, t, k);
            return a;
        }

        /// <summary>Both hands on the handle, one foot on the bar, and the other one out behind.</summary>
        static Aim Riding(in Errand e, float t)
        {
            var a = Stand(t);
            float rattle = 0.006f * Mathf.Sin(t * 31f), wave = Mathf.Sin(t * 5.3f);
            a.FootL = Bar + new Vector3(-0.055f, Frame.Ankle, -0.045f); a.FootTurnL = Q.Euler(6f, -8f, 0f);
            a.FootR = new Vector3(0.10f + 0.05f * e.Turn, 0.43f + 0.03f * wave, -0.30f); a.FootTurnR = Q.Euler(78f, 8f, 0f);
            a.KneeL = new Vector3(-0.3f, 0f, 1f); a.KneeR = new Vector3(0.35f, -0.6f, 0.7f);
            a.Hips = new Vector3(0.03f * e.Turn, 0.735f + rattle, 0.035f); a.HipsTurn = Q.Euler(24f, 0f, -9f * e.Turn);
            a.ChestTurn = Q.Euler(26f, 5f * e.Turn, -15f * e.Turn); a.HeadTurn = Q.Euler(-4f, 0f, -9f * e.Turn);
            Hold(ref a, t, 1f);
            a.ElbowL = new Vector3(-1f, 0.2f, -0.6f); a.ElbowR = new Vector3(1f, 0.2f, -0.6f);
            return a;
        }

        /// <summary>Thrown back by it, arms anywhere.</summary>
        static Aim Reeling(float t)
        {
            var a = Stand(t);
            float w = Mathf.Sin(t * 14f), v = Mathf.Cos(t * 11f);
            a.Hips = new Vector3(0.03f * w, 0.50f, -0.13f); a.HipsTurn = Q.Euler(-16f, 0f, 5f * v); a.ChestTurn = Q.Euler(-22f, 8f * w, 7f * v); a.HeadTurn = Q.Euler(-8f, 12f * w, 14f * v);
            a.HandL = new Vector3(-0.36f, 0.92f + 0.07f * w, 0.05f + 0.06f * v); a.HandR = new Vector3(0.36f, 0.92f - 0.07f * w, 0.05f - 0.06f * v);
            a.HandTurnL = Q.Euler(0f, 0f, -120f); a.HandTurnR = Q.Euler(0f, 0f, 120f); a.ElbowL = new Vector3(-0.6f, -1f, -0.4f); a.ElbowR = new Vector3(0.6f, -1f, -0.4f);
            a.FootL = new Vector3(-0.13f, Frame.Ankle + Tipped(-24f), 0.14f); a.FootR = new Vector3(0.13f, Frame.Ankle + 0.05f, 0.04f); a.FootTurnL = Q.Euler(-24f, -14f, 0f); a.FootTurnR = Q.Euler(-8f, 14f, 0f);
            return a;
        }

        public void Take(in Errand e, float t)
        {
            PadShown = false;
            Angry = e.Ride > 0.5f && e.Silly < 0.5f;
            Mouth = e.Mood > 0f || e.Ride > 0.5f ? Mouth.Grin : e.Silly > 0.3f || e.Mood < 0f ? Mouth.Oh : Mathf.Abs(e.Speed) > 2.4f ? Mouth.Grit : Mouth.Smile;
            var a = Aim.Mix(Pushing(e, t), Riding(e, t), Q.Ease(e.Ride));
            if (e.Grab > 0f)
            {
                // As far as the arm goes, with the shoulders after it.
                Vector3 shoulder = a.Hips + new Vector3(0.12f, 0.34f, 0.04f), way = e.Goal - shoulder;
                float side = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -110f, 110f), k = Q.Ease(e.Grab);
                Vector3 out_ = way.sqrMagnitude > 0.13f ? way.normalized * 0.35f : way;
                a.ChestTurn = Q.Axis(side * 0.35f * k, 0f, 1f, 0f) * a.ChestTurn;
                a.HeadTurn = Q.Axis(Mathf.Clamp(side, -60f, 60f) * 0.7f * k, 0f, 1f, 0f) * a.HeadTurn;
                a.HandR = Vector3.Lerp(a.HandR, shoulder + out_, k);
                a.HandTurnR = Q.Mix(a.HandTurnR, Q.Axis(side, 0f, 1f, 0f) * Q.Euler(-88f, 0f, 0f), k);
                a.ElbowR = Vector3.Lerp(a.ElbowR, new Vector3(0.5f, -1f, -0.2f), k);
            }
            a = Aim.Mix(a, Reeling(t), Q.Ease(e.Silly));
            if (e.Mood > 0f) { float k = Q.Ease(Mathf.Min(1f, e.Mood)); a = Cheer(Aim.Swing(a, Stand(t), k), t, k); }
            else if (e.Mood < 0f) a = Sulk(a, t, Q.Ease(Mathf.Min(1f, -e.Mood)));
            float look = (1f - e.Silly) * (1f - Mathf.Abs(e.Mood)) * (1f - e.Grab);
            a.HeadTurn = Q.Axis(e.LookYaw * look, 0f, 1f, 0f) * Q.Axis(e.LookPitch * look, 1f, 0f, 0f) * a.HeadTurn;

            float blink = Mathf.Repeat(t * 0.31f, 1f) * 3.2f;
            Eyes = e.Silly > 0.3f ? 1.12f : blink < 0.13f ? 0.12f + 0.88f * Mathf.Abs(blink / 0.065f - 1f) : 1f;
            Solve(a);
        }
    }
}
