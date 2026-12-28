using UnityEngine;

namespace Den.Sim
{
    /// <summary>With the instant camera: at the eye, or at arm's length. And in front of it.</summary>
    public sealed partial class Stance
    {
        /// <summary>The camera, if they have it: its middle and its turn, in their own space.</summary>
        public bool CamShown;
        public Vector3 Cam;
        public Quaternion CamTurn;
        /// <summary>Somebody points it at them.</summary>
        public bool Cheese;

        void Shoot(ref Aim a, Guest g, float t)
        {
            CamShown = g.Lens != Lens.None && g.Now == Doing.Free;
            if (Cheese && g.Mood >= 0f && g.Now != Doing.Snacking) Mouth = Mouth.Grin;
            if (!CamShown) return;
            float yaw = Mathf.DeltaAngle(g.Turn, g.Yaw), jolt = 0.012f * Snap.Flash(g.Since * 0.5f);
            bool selfie = g.Lens == Lens.Selfie;
            a.ChestTurn = Q.Axis(yaw * 0.3f, 0f, 1f, 0f) * a.ChestTurn * Q.Euler(selfie ? -5f : 4f + g.Pitch * 0.12f, 0f, 0f);
            a.HeadTurn = selfie ? Q.Euler(0f, 0f, -7f) : Quaternion.identity;
            Vector3 neck = a.Hips + a.HipsTurn * new Vector3(0f, Frame.Waist, 0f) + a.ChestTurn * new Vector3(0f, Frame.Neck, 0f), way = Snap.Way(g.Lens, yaw, g.Pitch);
            Cam = Snap.Held(g.Lens, neck, yaw, g.Pitch) + new Vector3(0f, jolt, 0f);
            CamTurn = Q.Look(way, Vector3.up);
            if (Mask != null && !Own && !selfie) // not in there with them
            {
                // The way their head will be turned: see Take.
                Quaternion back = Quaternion.Inverse(Q.Axis(yaw, 0f, 1f, 0f) * Q.Axis(Mathf.Clamp(-Mathf.Asin(way.y) * Mathf.Rad2Deg, -25f, 25f), 1f, 0f, 0f));
                Vector3 eye = back * (Cam - way * 0.165f - neck), to = back * way;
                float far = 0.165f;
                for (int i = 0; i < 9; i++) far = Mathf.Max(far, Mask.Out(eye + back * (CamTurn * V(0.055f * (i % 3 - 1), 0.045f * (i / 3 - 1), 0f)), to) + 0.062f);
                Cam += way * (far - 0.165f);
            }
            Vector3 On(float x, float y, float z) => Cam + CamTurn * new Vector3(x, y, z);
            if (selfie)
            {
                // From behind, the thumb on the button; the other hand says hello to whoever will look at it.
                a.HandTurnR = CamTurn * Palm(new Vector3(-0.15f, 0.72f, 0.60f), new Vector3(1f, 0.10f, 0.10f), true);
                a.HandR = Wrist(On(-0.066f, -0.012f, 0.004f), a.HandTurnR, true); a.ElbowR = new Vector3(0.7f, -1f, 0.1f);
                Vector3 shoulder = a.Hips + a.HipsTurn * new Vector3(0f, Frame.Waist, 0f) + a.ChestTurn * new Vector3(Frame.ShoulderOut, Frame.Shoulder, 0f);
                Stretch(shoulder, a.HandR, out LongR);
                Quaternion round = Q.Axis(yaw, 0f, 1f, 0f);
                a.HandL = neck + round * new Vector3(-0.285f, 0.055f + 0.006f * Mathf.Sin(t * 2.1f), 0.115f);
                a.HandTurnL = round * Palm(new Vector3(-0.16f + 0.10f * Mathf.Sin(t * 5.2f), 1f, 0.10f), new Vector3(0.1f, -0.05f, 1f), false); a.ElbowL = round * new Vector3(-1f, -0.9f, 0f);
                Mouth = Mouth.Grin;
                return;
            }
            // Both hands on its sides, elbows down, the way it says in the manual.
            a.HandTurnR = CamTurn * Palm(new Vector3(-0.28f, 0.42f, 0.88f), new Vector3(-1f, 0f, -0.2f), true); a.HandTurnL = CamTurn * Palm(new Vector3(0.28f, 0.42f, 0.88f), new Vector3(1f, 0f, -0.2f), false);
            a.HandR = Wrist(On(0.080f, -0.022f, 0.012f), a.HandTurnR, true); a.HandL = Wrist(On(-0.080f, -0.022f, 0.012f), a.HandTurnL, false);
            a.ElbowR = new Vector3(0.75f, -1f, 0.1f); a.ElbowL = new Vector3(-0.75f, -1f, 0.1f);
            if (Mask == null || Own) return;
            Vector3 waist = a.Hips + a.HipsTurn * new Vector3(0f, Frame.Waist, 0f);
            Stretch(waist + a.ChestTurn * new Vector3(-Frame.ShoulderOut, Frame.Shoulder, 0f), a.HandL, out LongL);
            Stretch(waist + a.ChestTurn * new Vector3(Frame.ShoulderOut, Frame.Shoulder, 0f), a.HandR, out LongR);
        }
    }
}
