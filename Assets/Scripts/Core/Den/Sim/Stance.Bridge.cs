using UnityEngine;

namespace Den.Sim
{
    /// <summary>What somebody with a briefcase is up to (see TheHandoff/Sim/Scene.cs). Everything is in their own space, on the ground they stand on.</summary>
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
        /// <summary>How far that case is tipped forward, in degrees.</summary>
        public float Tip;
        /// <summary>How far out the arms of a held case are, 0 to 1: they lean after it.</summary>
        public float Reach;
        /// <summary>With the free left hand: on the heart, or a finger at the other one.</summary>
        public float Swear, Point;
        public float Cheer, Sulk, Laugh;
        /// <summary>Off the ground, in metres, and how far their knees bend for it, 0 to 1.</summary>
        public float Hop, Crouch;
        /// <summary>The case that hangs from a hand pulls them over: 1 in the right, -1 in the left.</summary>
        public float Load;
        /// <summary>Feet apart, one in front; and who's pulling: 1 they are, -1 they're being pulled.</summary>
        public float Brace, Pull;
        /// <summary>While they wait: their weight from one leg (-1) to the other (1), the free hand on the hip, a foot that taps, and nerves.</summary>
        public float Weight, OnHip, Tap, Tense;
        /// <summary>A start, back from what's in the case; shoulders up: so what; and a foot that's about to come down hard. All 0 to 1.</summary>
        public float Flinch, Shrug, Stomp;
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

            if (c.Weight != 0f)
            {
                // The hips go over one foot, and the other knee gives.
                float over = c.Weight, loose = Mathf.Abs(over);
                a.Hips += new Vector3(0.034f * over, -0.010f * loose, 0f);
                a.HipsTurn = Q.Euler(0f, 5f * over, -3.5f * over) * a.HipsTurn; a.ChestTurn = Q.Euler(0f, -3f * over, 3f * over) * a.ChestTurn;
                a.KneeL.x -= 0.25f * Mathf.Max(0f, over); a.KneeR.x += 0.25f * Mathf.Max(0f, -over);
            }
            if (c.Tap > 0f)
            {
                float toes = -17f * c.Tap * Mathf.Max(0f, Mathf.Sin(t * 12f));
                a.FootL.y += Tipped(toes); a.FootL.z += 0.035f * c.Tap; a.FootTurnL = a.FootTurnL * Q.Euler(toes, 0f, 0f);
            }
            if (c.Tense > 0f)
            {
                a.Hips.y -= 0.016f * c.Tense; a.HipsTurn = Q.Euler(3f * c.Tense, 0f, 0f) * a.HipsTurn; a.ChestTurn = Q.Euler(5f * c.Tense, 0f, 0f) * a.ChestTurn;
                a.HandL += new Vector3(-0.012f, 0.030f, 0.020f) * c.Tense;
            }
            if (c.Brace > 0f)
            {
                // The far foot steps out in front, the near one back.
                float lift = 0.030f * Mathf.Sin(c.Brace * Mathf.PI), pull = c.Pull * c.Brace;
                a.FootL += new Vector3(-0.030f, lift, 0.110f) * c.Brace; a.FootR += new Vector3(0.030f, lift, -0.120f) * c.Brace; a.FootTurnR = a.FootTurnR * Q.Euler(0f, 12f * c.Brace, 0f);
                a.Hips += new Vector3(0f, -0.034f - 0.016f * Mathf.Abs(pull), -0.050f * pull) * c.Brace;
                a.HipsTurn = Q.Euler(-5f * pull, 0f, 0f) * a.HipsTurn; a.ChestTurn = Q.Euler(-13f * pull, 0f, 0f) * a.ChestTurn;
            }
            if (c.OnHip > 0f) OnHip(ref a, false, c.OnHip);
            // Whoever carries something leans the other way.
            a.ChestTurn = Q.Euler(0f, 0f, 4.5f * c.Load) * a.ChestTurn; a.Hips.x -= 0.010f * c.Load;
            if (c.Flinch > 0f)
            {
                a.Hips.z -= 0.022f * c.Flinch; a.HipsTurn = Q.Euler(-5f * c.Flinch, 0f, 0f) * a.HipsTurn; a.ChestTurn = Q.Euler(-9f * c.Flinch, 0f, 0f) * a.ChestTurn;
            }
            if (c.Stomp > 0f)
            {
                a.FootR += new Vector3(0.010f, 0.115f, 0.060f) * c.Stomp; a.FootTurnR = a.FootTurnR * Q.Euler(-8f * c.Stomp, 0f, 0f);
                a.Hips += new Vector3(-0.030f, 0.006f, 0f) * c.Stomp; a.HipsTurn = Q.Euler(0f, 0f, 4f * c.Stomp) * a.HipsTurn;
            }

            // A case hangs from the fingers; the further out it's held, the further they point.
            float droop = -8f - 42f * c.Reach;
            a.HandL = Vector3.Lerp(a.HandL, c.HandL, c.GripL); a.HandTurnL = Q.Mix(a.HandTurnL, Q.Euler(droop, 4f, 0f), c.GripL);
            a.HandR = Vector3.Lerp(a.HandR, c.HandR, c.GripR); a.HandTurnR = Q.Mix(a.HandTurnR, Q.Euler(droop, -4f, 0f), c.GripR);
            a.ChestTurn = Q.Euler(13f * c.Reach, 0f, 0f) * a.ChestTurn; a.HipsTurn = Q.Euler(6f * c.Reach, 0f, 0f) * a.HipsTurn;
            a.Hips.z += 0.03f * c.Reach;

            if (c.Swear > 0f)
            {
                a.HandL = Vector3.Lerp(a.HandL, new Vector3(0.012f, 0.835f, 0.150f + 0.022f * Mathf.Max(0f, Mathf.Sin(t * 9f))), c.Swear);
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
                Quaternion tip = Q.Axis(c.Tip, 1f, 0f, 0f);
                a.HandL = Vector3.Lerp(a.HandL, c.Tray + tip * new Vector3(-under.x, under.y, under.z), c.Flat); a.HandR = Vector3.Lerp(a.HandR, c.Tray + tip * under, c.Flat);
                a.HandTurnL = Q.Mix(a.HandTurnL, tip * Palm(new Vector3(0.12f, 0.10f, 1f), Vector3.up, false), c.Flat); a.HandTurnR = Q.Mix(a.HandTurnR, tip * Palm(new Vector3(-0.12f, 0.10f, 1f), Vector3.up, true), c.Flat);
                a.ElbowL = Vector3.Lerp(a.ElbowL, new Vector3(-0.7f, -1f, -0.4f), c.Flat); a.ElbowR = Vector3.Lerp(a.ElbowR, new Vector3(0.7f, -1f, -0.4f), c.Flat);
            }

            float hop = c.Hop, nod = -7f * c.Flinch + 4f * Mathf.Sin(t * 9f) * c.Swear, roll = 0f;
            if (c.Cheer > 0f) { roll = Mathf.Sin(t * 5.6f) * 7f * c.Cheer; nod -= 8f * c.Cheer; }
            if (c.Crouch > 0f)
            {
                a.Hips.y -= 0.062f * c.Crouch; a.HipsTurn = Q.Euler(7f * c.Crouch, 0f, 0f) * a.HipsTurn; a.ChestTurn = Q.Euler(6f * c.Crouch, 0f, 0f) * a.ChestTurn;
                nod -= 6f * c.Crouch;
            }
            if (c.Hop > 0f)
            {
                // The toes leave the ground last, and the heels kick up behind them.
                float up = Mathf.Clamp01(c.Hop / 0.05f);
                a.FootTurnL = a.FootTurnL * Q.Euler(30f * up, 0f, 0f); a.FootTurnR = a.FootTurnR * Q.Euler(38f * up, 0f, 0f);
                a.FootL += new Vector3(-0.015f, 0.016f, -0.030f) * up; a.FootR += new Vector3(0.015f, 0.030f, -0.055f) * up;
            }
            if (c.Laugh > 0f)
            {
                // It shakes their shoulders, and every now and then they double over with it.
                float shake = Mathf.Sin(t * 24f), over = Mathf.Sin(t * 3.1f);
                a.Hips += new Vector3(0.020f * Mathf.Sin(t * 1.9f), -0.012f - 0.010f * over, 0f) * c.Laugh;
                nod += (-11f + 9f * over + 3.5f * shake) * c.Laugh; roll += 6f * Mathf.Sin(t * 1.9f) * c.Laugh;
                a.ChestTurn = Q.Euler((-3f + 8f * over + 2.5f * shake) * c.Laugh, 0f, 3f * Mathf.Sin(t * 1.9f) * c.Laugh) * a.ChestTurn;
                // And they step from one foot to the other.
                float left = Mathf.Max(0f, c.Weight), right = Mathf.Max(0f, -c.Weight);
                a.Hips.x += 0.018f * c.Weight; a.FootL += new Vector3(-0.012f, 0.060f, 0.020f) * (left * left * c.Laugh); a.FootR += new Vector3(0.012f, 0.060f, 0.020f) * (right * right * c.Laugh);
            }
            if (c.Sulk > 0f)
            {
                // All the air goes out of them.
                a.Hips += new Vector3(0f, -0.030f, -0.012f) * c.Sulk; a.ChestTurn = Q.Euler(13f * c.Sulk, 0f, 0f) * a.ChestTurn;
                nod += 6f * c.Sulk; roll += Mathf.Sin(t * 2.3f) * 7f * c.Sulk;
            }
            if (c.Shrug > 0f) { roll += 13f * c.Shrug; nod -= 4f * c.Shrug; a.ChestTurn = Q.Euler(-5f * c.Shrug, 0f, 0f) * a.ChestTurn; }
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
