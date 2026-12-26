using UnityEngine;

namespace Den.Sim
{
    /// <summary>What somebody with a briefcase is up to (see Handoff/Sim/Scene.cs). Everything is in their own space, on the ground they stand on.</summary>
    public struct Carrier
    {
        /// <summary>Any clock, a little different for each.</summary>
        public float T;
        /// <summary>How far they've walked, which goes down when they step back, and how fast they're going.</summary>
        public float Steps, Pace;
        /// <summary>Where the hands go, and how much they do, 0 to 1. At 0 that arm just swings.</summary>
        public Vector3 HandL, HandR;
        public float GripL, GripR;
        /// <summary>1: both hands are under a case that lies flat in front of them, with its middle at Tray.</summary>
        public float Flat;
        public Vector3 Tray;
        /// <summary>How far out the arms of a held case are, 0 to 1: they lean after it.</summary>
        public float Reach;
        /// <summary>With the free left hand: on the heart, or a finger at the other one.</summary>
        public float Swear, Point;
        public float Cheer, Sulk, Laugh;
        /// <summary>What they look at.</summary>
        public Vector3 Eyes;
        public Mouth Mouth;
        public bool Angry;
    }

    /// <summary>Somebody who brings a briefcase, and takes another one home.</summary>
    public sealed partial class Stance
    {
        /// <summary>Half as wide as a briefcase, and how far under its handle its middle is.</summary>
        public const float CaseHalf = 0.18f, CaseDrop = 0.205f;

        public void Take(in Carrier c)
        {
            PadShown = false;
            Angry = c.Angry;
            Mouth = c.Mouth;
            float t = c.T;
            var a = Aim.Mix(Stand(t), Walk(t, c.Steps, c.Pace), Q.Ease(0f, 0.45f, c.Pace));

            // A case hangs from the fingers; the further out it's held, the further they point.
            float droop = -8f - 42f * c.Reach;
            a.HandL = Vector3.Lerp(a.HandL, c.HandL, c.GripL); a.HandTurnL = Q.Mix(a.HandTurnL, Q.Euler(droop, 4f, 0f), c.GripL);
            a.HandR = Vector3.Lerp(a.HandR, c.HandR, c.GripR); a.HandTurnR = Q.Mix(a.HandTurnR, Q.Euler(droop, -4f, 0f), c.GripR);
            a.ChestTurn = Q.Euler(13f * c.Reach, 0f, 0f) * a.ChestTurn; a.HipsTurn = Q.Euler(6f * c.Reach, 0f, 0f) * a.HipsTurn;
            a.Hips.z += 0.03f * c.Reach;

            if (c.Swear > 0f)
            {
                a.HandL = Vector3.Lerp(a.HandL, new Vector3(0.012f, 0.835f, 0.150f), c.Swear);
                a.HandTurnL = Q.Mix(a.HandTurnL, Palm(new Vector3(0.93f, 0.34f, 0.05f), new Vector3(0f, 0f, -1f), false), c.Swear);
                a.ElbowL = Vector3.Lerp(a.ElbowL, new Vector3(-1f, -0.45f, 0.1f), c.Swear);
                a.ChestTurn = Q.Euler(-4f * c.Swear, 0f, 0f) * a.ChestTurn;
            }
            if (c.Point > 0f)
            {
                float jab = Mathf.Sin(t * 9f) * 0.018f;
                a.HandL = Vector3.Lerp(a.HandL, new Vector3(-0.115f, 0.925f, 0.325f + jab), c.Point);
                a.HandTurnL = Q.Mix(a.HandTurnL, Palm(new Vector3(0.10f, 0.10f, 1f), new Vector3(0.35f, -1f, 0f), false), c.Point);
                a.ElbowL = Vector3.Lerp(a.ElbowL, new Vector3(-0.8f, -1f, -0.1f), c.Point);
                a.ChestTurn = Q.Euler(8f * c.Point, 6f * c.Point, 0f) * a.ChestTurn;
            }
            if (c.Flat > 0f)
            {
                Vector3 under = new Vector3(CaseHalf - 0.050f, -0.096f, -0.060f);
                a.HandL = Vector3.Lerp(a.HandL, c.Tray + new Vector3(-under.x, under.y, under.z), c.Flat); a.HandR = Vector3.Lerp(a.HandR, c.Tray + under, c.Flat);
                a.HandTurnL = Q.Mix(a.HandTurnL, Palm(new Vector3(0.12f, 0.10f, 1f), Vector3.up, false), c.Flat); a.HandTurnR = Q.Mix(a.HandTurnR, Palm(new Vector3(-0.12f, 0.10f, 1f), Vector3.up, true), c.Flat);
                a.ElbowL = Vector3.Lerp(a.ElbowL, new Vector3(-0.7f, -1f, -0.4f), c.Flat); a.ElbowR = Vector3.Lerp(a.ElbowR, new Vector3(0.7f, -1f, -0.4f), c.Flat);
            }

            float hop = 0f, nod = 0f, roll = 0f;
            if (c.Cheer > 0f)
            {
                hop = Mathf.Abs(Mathf.Sin(t * 7f)) * 0.055f * c.Cheer;
                roll = Mathf.Sin(t * 7f) * 7f * c.Cheer; nod = -6f * c.Cheer;
            }
            if (c.Laugh > 0f)
            {
                hop += Mathf.Abs(Mathf.Sin(t * 13f)) * 0.012f * c.Laugh;
                nod += (-13f + 4f * Mathf.Sin(t * 26f)) * c.Laugh;
                a.ChestTurn = Q.Euler((-8f + 3f * Mathf.Sin(t * 26f)) * c.Laugh, 0f, 0f) * a.ChestTurn;
            }
            if (c.Sulk > 0f)
            {
                a.ChestTurn = Q.Euler(4f * c.Sulk, 0f, 0f) * a.ChestTurn;
                nod += 13f * c.Sulk; roll += Mathf.Sin(t * 3.4f) * 6f * c.Sulk;
            }
            a.Hips.y += hop; a.FootL.y += hop; a.FootR.y += hop;

            Vector3 waist = a.Hips + a.HipsTurn * new Vector3(0f, Frame.Waist, 0f);
            Stretch(waist + a.ChestTurn * new Vector3(-Frame.ShoulderOut, Frame.Shoulder, 0f), a.HandL, out LongL);
            Stretch(waist + a.ChestTurn * new Vector3(Frame.ShoulderOut, Frame.Shoulder, 0f), a.HandR, out LongR);

            Vector3 to = c.Eyes - (waist + a.ChestTurn * new Vector3(0f, Frame.Neck, 0f) + new Vector3(0f, 0.17f, 0.10f));
            float yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -62f, 62f), pitch = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -35f, 38f);
            a.HeadTurn = Q.Axis(yaw, 0f, 1f, 0f) * Q.Axis(pitch + nod, 1f, 0f, 0f) * Q.Axis(roll, 0f, 0f, 1f);

            float blink = Mathf.Repeat(t * 0.31f, 1f) * 3.2f;
            Eyes = c.Laugh > 0.5f ? 0.2f : blink < 0.13f ? 0.12f + 0.88f * Mathf.Abs(blink / 0.065f - 1f) : 1f;
            Solve(a);
        }
    }
}
