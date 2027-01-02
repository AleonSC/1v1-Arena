using UnityEngine;

namespace Den.Sim
{
    /// <summary>Somebody who drives a robot from outside the box (see SpareParts/ScrapView.cs). In their own space, on the ground they stand on.</summary>
    public struct Driver
    {
        /// <summary>Any clock, a little different for each.</summary>
        public float T;
        /// <summary>What they do with the sticks: they lean along with it.</summary>
        public float Steer, Go;
        /// <summary>How hard they press the trigger, how much they duck from what they see, and how they take the end, 0 to 1.</summary>
        public float Fire, Flinch, Cheer, Sulk;
        /// <summary>What they look at.</summary>
        public Vector3 Eyes;
    }

    /// <summary>A driver, with the controller in both hands.</summary>
    public sealed partial class Stance
    {
        public void Take(in Driver d)
        {
            PadShown = true;
            Angry = d.Fire > 0.5f && d.Cheer <= 0f && d.Flinch < 0.4f;
            Mouth = d.Cheer > 0.3f ? Mouth.Grin : d.Flinch > 0.4f ? Mouth.Grit : d.Sulk > 0.3f ? Mouth.Oh : Mouth.Smile;
            float t = d.T, cheer = d.Cheer, sulk = d.Sulk, busy = 1f - Mathf.Max(cheer, sulk);
            var a = Stand(t);

            // Everybody steers with their whole body.
            float lean = d.Steer * 9f * busy, bend = (4f + d.Go * 5f - d.Flinch * 14f) * busy;
            a.HipsTurn = Q.Euler(bend * 0.4f, 0f, -lean * 0.4f) * a.HipsTurn;
            a.ChestTurn = Q.Euler(bend, d.Steer * 5f * busy, -lean) * a.ChestTurn;
            a.Hips.y -= 0.02f * d.Flinch;

            Vector3 pad = new Vector3(d.Steer * 0.03f, 0.60f + 0.05f * d.Flinch + 0.012f * d.Go - 0.14f * sulk, 0.235f - 0.02f * d.Flinch);
            var turn = Q.Euler(-28f + 24f * sulk, d.Steer * 6f, -d.Steer * 22f * busy);
            if (cheer > 0f)
            {
                // Both arms up, controller and all.
                pad = Vector3.Lerp(pad, new Vector3(0f, 1.16f + 0.03f * Mathf.Sin(t * 14f), 0.13f), cheer);
                turn = Q.Mix(turn, Q.Euler(-70f, 0f, 6f * Mathf.Sin(t * 7f)), cheer);
            }
            a.Pad = pad;
            a.PadTurn = turn;
            a.HandL = pad + turn * new Vector3(-0.088f, -0.006f, -0.052f); a.HandR = pad + turn * new Vector3(0.088f, -0.006f, -0.052f);
            a.HandTurnL = turn * Q.Euler(-84f, 26f, 0f) * Q.Euler(0f, -58f, 0f); a.HandTurnR = turn * Q.Euler(-84f, -26f, 0f) * Q.Euler(0f, 58f, 0f);
            a.ElbowL = new Vector3(-0.8f, -0.7f, -0.45f); a.ElbowR = new Vector3(0.8f, -0.7f, -0.45f);

            float hop = Mathf.Abs(Mathf.Sin(t * 7f)) * 0.07f * cheer, nod = 13f * sulk - 8f * cheer, roll = Mathf.Sin(t * 7f) * 6f * cheer + Mathf.Sin(t * 3.4f) * 6f * sulk - lean * 0.4f;
            a.Hips.y += hop; a.FootL.y += hop; a.FootR.y += hop; a.Pad += Vector3.up * hop; a.HandL.y += hop; a.HandR.y += hop;
            if (sulk > 0f) a.ChestTurn = Q.Euler(6f * sulk, 0f, 0f) * a.ChestTurn;

            Vector3 waist = a.Hips + a.HipsTurn * new Vector3(0f, Frame.Waist, 0f);
            Stretch(waist + a.ChestTurn * new Vector3(-Frame.ShoulderOut, Frame.Shoulder, 0f), a.HandL, out LongL);
            Stretch(waist + a.ChestTurn * new Vector3(Frame.ShoulderOut, Frame.Shoulder, 0f), a.HandR, out LongR);

            Vector3 to = d.Eyes - (waist + a.ChestTurn * new Vector3(0f, Frame.Neck, 0f) + new Vector3(0f, 0.17f, 0.10f));
            float yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -62f, 62f), pitch = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -35f, 38f);
            a.HeadTurn = Q.Axis(yaw, 0f, 1f, 0f) * Q.Axis(pitch + nod, 1f, 0f, 0f) * Q.Axis(roll, 0f, 0f, 1f);

            float blink = Mathf.Repeat(t * 0.31f, 1f) * 3.2f;
            Eyes = d.Flinch > 0.5f ? 0.35f : blink < 0.13f ? 0.12f + 0.88f * Mathf.Abs(blink / 0.065f - 1f) : 1f;
            Solve(a);
        }
    }
}
