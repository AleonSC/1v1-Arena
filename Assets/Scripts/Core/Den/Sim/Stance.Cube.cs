using UnityEngine;

namespace Den.Sim
{
    /// <summary>What somebody with a cube is up to (see CubeRage/Sim/Body.cs). Everything is in their own space, on the floor they stand on.</summary>
    public struct Cuber
    {
        /// <summary>Any clock, a little different for each.</summary>
        public float T;
        /// <summary>The middle of the cube, and how firmly each hand has hold of it, 0 to 1.</summary>
        public Vector3 Cube;
        public float Left, Right;
        /// <summary>Where the fingertips are when they haven't.</summary>
        public Vector3 TipL, TipR;
        /// <summary>The right hand is a fist, coming from above rather than reaching out: 0 to 1.</summary>
        public float Pound;
        /// <summary>1: bent over the table. -1: leaning back.</summary>
        public float Hunch;
        public float Cheer, Sulk;
        /// <summary>What they look at.</summary>
        public Vector3 Eyes;
        public Mouth Mouth;
        public bool Angry;
    }

    /// <summary>Somebody at a table with a puzzle cube.</summary>
    public sealed partial class Stance
    {
        /// <summary>How much longer than they are the arms are drawn, so that short ones get everywhere. 1 for everybody else.</summary>
        public float LongL = 1f, LongR = 1f;
        const float Finger = 0.088f; // from the wrist to the tips

        /// <summary>A hand's turn, by where its fingers point and its palm looks. right: which hand it is.</summary>
        static Quaternion Palm(Vector3 fingers, Vector3 palm, bool right)
        {
            Vector3 up = -fingers.normalized, side = right ? -palm : palm;
            side = (side - up * Vector3.Dot(side, up)).normalized;
            return Q.Look(Vector3.Cross(side, up), up);
        }

        /// <summary>A hand round the cube, from the side and a little from below.</summary>
        static void Hold(float side, Vector3 cube, out Vector3 at, out Quaternion turn)
        {
            at = cube + new Vector3(side * 0.112f, -0.052f, -0.060f);
            turn = Palm(new Vector3(-side * 0.22f, 0.30f, 0.93f), new Vector3(-side, 0.30f, 0.05f), side > 0f);
        }

        static void Stretch(Vector3 from, Vector3 to, out float by) => by = Mathf.Clamp((to - from).magnitude / ((Frame.Arm + Frame.Fore) * 0.985f), 1f, 1.5f);

        public void Take(in Cuber c)
        {
            PadShown = false;
            Angry = c.Angry;
            Mouth = c.Mouth;
            float t = c.T, breath = Mathf.Sin(t * 1.9f);
            var a = Stand(t);

            // The further out the busy hand is, the further they lean and turn after it.
            float busyR = (1f - c.Right) * (1f - c.Pound), busyL = 1f - c.Left, out_ = c.TipR.x * busyR + c.TipL.x * busyL;
            float far = Mathf.Clamp01((c.TipR.z - 0.30f) / 0.25f) * busyR + Mathf.Clamp01((c.TipL.z - 0.30f) / 0.25f) * busyL;
            float bend = 10f + 14f * c.Hunch + 15f * far;
            a.Hips = new Vector3(out_ * 0.05f, 0.580f + breath * 0.002f - 0.012f * Mathf.Max(0f, c.Hunch), -0.045f + 0.03f * far);
            a.HipsTurn = Q.Euler(bend * 0.3f, 0f, 0f);
            a.ChestTurn = Q.Euler(bend + breath * 0.6f, out_ * 26f, -out_ * 12f);
            a.FootL = new Vector3(-0.105f, Frame.Ankle, -0.075f); a.FootR = new Vector3(0.105f, Frame.Ankle, -0.045f);
            a.KneeL = new Vector3(-0.2f, 0f, 1f); a.KneeR = new Vector3(0.2f, 0f, 1f);

            Hold(-1f, c.Cube, out Vector3 holdL, out Quaternion turnL);
            Hold(1f, c.Cube, out Vector3 holdR, out Quaternion turnR);
            // Fingertips on it, from the near side and from above.
            Vector3 reachR = new Vector3(-0.30f, -0.52f, 0.80f).normalized, reachL = new Vector3(0.20f, -0.52f, 0.80f).normalized;
            Vector3 wristR = c.TipR - reachR * Finger + new Vector3(0.012f, 0.004f, 0f), wristL = c.TipL - reachL * Finger;
            Quaternion openR = Palm(reachR, new Vector3(-0.35f, -0.80f, -0.45f), true), openL = Palm(reachL, new Vector3(0.35f, -0.80f, -0.45f), false);
            // A fist: the edge of the hand first.
            Vector3 fist = c.TipR + new Vector3(0f, 0.045f, -0.02f);
            Quaternion balled = Palm(new Vector3(-0.35f, 0.25f, 0.9f), new Vector3(-1f, 0f, -0.3f), true);
            wristR = Vector3.Lerp(wristR, fist, c.Pound); openR = Q.Mix(openR, balled, c.Pound);

            a.HandL = Vector3.Lerp(wristL, holdL, c.Left); a.HandTurnL = Q.Mix(openL, turnL, c.Left);
            a.HandR = Vector3.Lerp(wristR, holdR, c.Right); a.HandTurnR = Q.Mix(openR, turnR, c.Right);
            a.ElbowL = new Vector3(-1f, -0.75f, -0.35f); a.ElbowR = Vector3.Lerp(new Vector3(1f, -0.75f, -0.35f), new Vector3(1f, 0.1f, -0.1f), c.Pound);

            if (c.Sulk > 0f)
            {
                var low = a;
                low.HipsTurn = Q.Euler(3f, 0f, 0f); low.ChestTurn = Q.Euler(24f, 0f, 0f);
                a = Aim.Mix(a, low, c.Sulk);
            }
            if (c.Cheer > 0f)
            {
                float hop = Mathf.Abs(Mathf.Sin(t * 6.5f)) * 0.045f * c.Cheer;
                a.ChestTurn = Q.Mix(a.ChestTurn, Q.Euler(-6f, 0f, Mathf.Sin(t * 6.5f) * 4f), c.Cheer);
                a.Hips.y += hop; a.FootL.y += hop; a.FootR.y += hop;
            }

            Vector3 waist = a.Hips + a.HipsTurn * new Vector3(0f, Frame.Waist, 0f);
            Stretch(waist + a.ChestTurn * new Vector3(-Frame.ShoulderOut, Frame.Shoulder, 0f), a.HandL, out LongL);
            Stretch(waist + a.ChestTurn * new Vector3(Frame.ShoulderOut, Frame.Shoulder, 0f), a.HandR, out LongR);

            Vector3 to = c.Eyes - (waist + a.ChestTurn * new Vector3(0f, Frame.Neck, 0f) + new Vector3(0f, 0.17f, 0.10f));
            float yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -50f, 50f), pitch = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -30f, 42f);
            a.HeadTurn = Q.Axis(yaw, 0f, 1f, 0f) * Q.Axis(pitch + 12f * c.Sulk, 1f, 0f, 0f) * Q.Axis(-out_ * 14f + Mathf.Sin(t * 3.4f) * 7f * c.Sulk, 0f, 0f, 1f);

            float blink = Mathf.Repeat(t * 0.31f, 1f) * 3.2f;
            Eyes = blink < 0.13f ? 0.12f + 0.88f * Mathf.Abs(blink / 0.065f - 1f) : 1f;
            Solve(a);
        }
    }
}
