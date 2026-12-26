using UnityEngine;

namespace Den.Sim
{
    /// <summary>On their stomach with the catalogue, at the mail slot, and with a parcel.</summary>
    public sealed partial class Stance
    {
        /// <summary>A parcel: how wide, how high, how deep.</summary>
        public static readonly Vector3 Parcel = new Vector3(0.34f, 0.20f, 0.25f);

        /// <summary>On their elbows, their feet in the air, with the catalogue in front of them.</summary>
        static Aim Lie(float t)
        {
            var a = Stand(t);
            float breath = Mathf.Sin(t * 1.7f), kick = Mathf.Sin(t * 2.6f);
            a.Hips = new Vector3(0f, 0.118f, 0f); a.HipsTurn = Q.Euler(84f, 0f, 0f);
            a.ChestTurn = Q.Euler(57f + breath, 0f, 0f); a.HeadTurn = Q.Euler(12f, 0f, 4f * Mathf.Sin(t * 0.8f));
            a.HandL = new Vector3(-0.135f, 0.033f, 0.475f); a.HandR = new Vector3(0.135f, 0.033f, 0.475f);
            a.HandTurnL = Palm(new Vector3(0.45f, 0f, 0.9f), Vector3.down, false); a.HandTurnR = Palm(new Vector3(-0.45f, 0f, 0.9f), Vector3.down, true);
            a.ElbowL = new Vector3(-0.75f, -1f, 0f); a.ElbowR = new Vector3(0.75f, -1f, 0f);
            Dangle(80f + 24f * kick, out a.FootL, out a.FootTurnL); Dangle(80f - 24f * kick, out a.FootR, out a.FootTurnR);
            a.FootL.x = -0.095f; a.FootR.x = 0.095f;
            a.KneeL = new Vector3(-0.12f, -1f, 0f); a.KneeR = new Vector3(0.12f, -1f, 0f);
            return a;
        }

        /// <summary>From their feet onto their stomach, by way of one knee. Backwards it's how they get up.</summary>
        static Aim Down(in Aim from, float t, float clock)
        {
            float k = Q.Ease(0.36f, Guest.LieTime, clock);
            var a = Aim.Mix(Aim.Mix(from, Kneel(t), Q.Ease(0f, 0.42f, clock)), Lie(t), k);
            a.Hips.y += 0.115f * Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(k * Mathf.PI))); // their knees stay out of the floor
            a.FootL.y += 0.07f * Mathf.Sin(Q.Ease(0f, Guest.LieTime, clock) * Mathf.PI); // and so do the toes they turn over on
            a.FootR.x += 0.15f * Mathf.Sin(k * Mathf.PI); // that leg goes round them, not through
            return a;
        }

        /// <summary>A foot behind somebody who lies on their stomach. up: how far the shin is off the floor, in degrees.</summary>
        static void Dangle(float up, out Vector3 at, out Quaternion turn)
        {
            float a = up * Mathf.Deg2Rad;
            at = new Vector3(0f, 0.076f + Frame.Shin * Mathf.Sin(a), -0.275f - Frame.Shin * Mathf.Cos(a));
            turn = Q.Euler(90f + up + 30f, 0f, 0f);
        }

        /// <summary>Halfway down to the floor, or up from it: on one knee, hands out in front.</summary>
        static Aim Kneel(float t)
        {
            var a = Stand(t);
            a.Hips = new Vector3(0f, 0.325f, -0.02f); a.HipsTurn = Q.Euler(24f, 0f, 0f); a.ChestTurn = Q.Euler(48f, 0f, 0f); a.HeadTurn = Q.Euler(10f, 0f, 0f);
            a.FootL = new Vector3(-0.10f, 0.085f, -0.335f); a.FootTurnL = Q.Euler(62f, -4f, 0f); a.KneeL = new Vector3(-0.1f, -0.3f, 1f);
            a.FootR = new Vector3(0.125f, Frame.Ankle, 0.13f); a.FootTurnR = Q.Euler(0f, 10f, 0f); a.KneeR = new Vector3(0.32f, 0.4f, 1f);
            a.HandL = new Vector3(-0.19f, 0.10f, 0.36f); a.HandR = new Vector3(0.27f, 0.13f, 0.38f);
            a.HandTurnL = Palm(new Vector3(0.1f, -0.35f, 0.9f), Vector3.down, false); a.HandTurnR = Palm(new Vector3(-0.1f, -0.35f, 0.9f), Vector3.down, true);
            return a;
        }

        /// <summary>The envelope through the slot, with a pat on the door to wish it luck.</summary>
        static Aim Mail(in Aim from, float t, float clock)
        {
            if (clock <= 0f) return from;
            Vector3 slot = new Vector3(0f, Floor.MailSlot.y, Floor.MailSlot.z - Floor.MailStand.y), fingers = new Vector3(-0.10f, -0.03f, 1f).normalized;
            float push = Q.Ease(0.55f, Guest.MailedAt, clock), pat = Q.Ease(Guest.MailedAt, Guest.MailedAt + 0.12f, clock);
            var a = from;
            a.Hips += new Vector3(0f, -0.012f, 0.02f + 0.03f * push); a.ChestTurn = Q.Euler(6f + 5f * push, -10f, 0f); a.HeadTurn = Q.Euler(8f, 0f, -3f);
            a.HandR = slot + new Vector3(0.045f, 0.004f + 0.09f * pat - 0.03f * pat * Mathf.Abs(Mathf.Sin((clock - Guest.MailedAt) * 14f)), -0.185f + 0.105f * push - 0.02f * pat);
            a.HandTurnR = Q.Mix(Palm(fingers, new Vector3(-1f, -0.25f, 0f), true), Palm(new Vector3(-0.1f, 0.8f, 0.5f), Vector3.forward, true), pat); a.ElbowR = new Vector3(0.9f, -0.7f, -0.3f);
            return Aim.Mix(Aim.Mix(from, a, Q.Ease(0f, 0.4f, clock)), Stand(t), Q.Ease(Guest.MailTime - 0.25f, Guest.MailTime, clock));
        }

        /// <summary>Both hands on the sides of the parcel, wherever that is.</summary>
        void Hold(ref Aim a, Vector3 box, Quaternion turn, float k = 1f)
        {
            float up = Parcel.y * 0.55f, side = Parcel.x * 0.5f + 0.012f;
            a.HandL = Vector3.Lerp(a.HandL, box + turn * new Vector3(-side, up, -0.055f), k); a.HandR = Vector3.Lerp(a.HandR, box + turn * new Vector3(side, up, -0.055f), k);
            a.HandTurnL = Q.Mix(a.HandTurnL, turn * Palm(new Vector3(0.05f, -0.2f, 1f), Vector3.right, false), k); a.HandTurnR = Q.Mix(a.HandTurnR, turn * Palm(new Vector3(-0.05f, -0.2f, 1f), Vector3.left, true), k);
            a.ElbowL = Vector3.Lerp(a.ElbowL, new Vector3(-0.8f, -0.8f, -0.4f), k); a.ElbowR = Vector3.Lerp(a.ElbowR, new Vector3(0.8f, -0.8f, -0.4f), k);
        }

        /// <summary>Down on their haunches, for something on the floor in front of them.</summary>
        static Aim Squat(float t)
        {
            var a = Stand(t);
            a.Hips = new Vector3(0f, 0.215f, -0.095f); a.HipsTurn = Q.Euler(34f, 0f, 0f); a.ChestTurn = Q.Euler(59f, 0f, 0f); a.HeadTurn = Q.Euler(28f, 0f, 0f);
            a.FootL = new Vector3(-0.125f, Frame.Ankle, 0.0f); a.FootR = new Vector3(0.125f, Frame.Ankle, 0.0f); a.FootTurnL = Q.Euler(0f, -18f, 0f); a.FootTurnR = Q.Euler(0f, 18f, 0f);
            a.KneeL = new Vector3(-0.55f, 0.3f, 1f); a.KneeR = new Vector3(0.55f, 0.3f, 1f);
            return a;
        }

        /// <summary>The parcel in their arms.</summary>
        static readonly Vector3 armful = new Vector3(0f, 0.585f, 0.285f), before = new Vector3(0f, 0f, 0.37f);

        Aim Fetch(float t, Guest g)
        {
            var a = Walk(t, g.Steps, g.Pace);
            if (g.Clock <= 0f) return a;
            float down = Q.Ease(0f, 0.45f, g.Clock), up = Q.Ease(Guest.LiftedAt, Guest.LiftTime, g.Clock);
            // As they walk it's in their arms; before that it's on the doorstep.
            Vector2 off = Floor.Doorstep - g.At;
            float turn = g.Turn * Mathf.Deg2Rad;
            var step = new Vector3(off.x * Mathf.Cos(turn) - off.y * Mathf.Sin(turn), 0f, off.x * Mathf.Sin(turn) + off.y * Mathf.Cos(turn));
            Vector3 carried = armful + new Vector3(0f, a.Hips.y - 0.588f, 0f), box = up < 1f ? Vector3.Lerp(step, carried, up) : carried;
            Box = box; BoxTurn = Q.Euler(-4f * up, 0f, 0f); Lid = 0f; BoxShown = g.Boxed;
            var low = Squat(t);
            Hold(ref low, box, BoxTurn, down);
            a.ChestTurn = a.ChestTurn * Q.Euler(-7f, 0f, 0f);
            Hold(ref a, box, BoxTurn, up);
            return Aim.Mix(Aim.Mix(Stand(t), low, down), a, up);
        }

        /// <summary>Onto the floor with it, the flaps open, in with both hands, and up in the air with joy.</summary>
        Aim Unbox(float t, float clock)
        {
            float down = Q.Ease(0f, 0.5f, clock), open = Q.Ease(0.62f, 1.05f, clock), dig = Q.Ease(1.05f, 1.35f, clock), up = Q.Ease(Guest.OpenedAt - 0.22f, Guest.OpenedAt + 0.12f, clock), done = Q.Ease(Guest.UnboxTime - 0.45f, Guest.UnboxTime, clock);
            var hold = Walk(t, 0f, 0f);
            Vector3 box = Vector3.Lerp(armful, before, down);
            Box = box; BoxTurn = Q.Euler(-4f * (1f - down), 0f, 0f); Lid = open; BoxShown = true;
            var low = Squat(t);
            Hold(ref low, box, BoxTurn);
            hold.ChestTurn = hold.ChestTurn * Q.Euler(-7f, 0f, 0f);
            Hold(ref hold, box, BoxTurn);
            var a = Aim.Mix(hold, low, down);
            // The flaps go up and out; then it's all rummaging.
            Vector3 lid = before + new Vector3(0f, Parcel.y + 0.02f, -0.02f);
            float rummage = Mathf.Sin(clock * 21f) * 0.018f;
            var fling = low;
            float wide = Mathf.Lerp(0.05f, Parcel.x * 0.5f + 0.10f, open);
            fling.HandL = lid + new Vector3(-wide, 0.05f * Mathf.Sin(open * Mathf.PI), 0f); fling.HandR = lid + new Vector3(wide, 0.05f * Mathf.Sin(open * Mathf.PI), 0f);
            fling.HandTurnL = Palm(new Vector3(0.1f, -0.5f, 0.85f), Vector3.down, false); fling.HandTurnR = Palm(new Vector3(-0.1f, -0.5f, 0.85f), Vector3.down, true);
            a = Aim.Mix(a, fling, Q.Ease(0.48f, 0.64f, clock));
            var inside = low;
            inside.ChestTurn = Q.Euler(50f, 0f, rummage * 200f);
            inside.HandL = before + new Vector3(-0.075f, 0.135f + rummage, -0.02f); inside.HandR = before + new Vector3(0.075f, 0.135f - rummage, 0.0f);
            inside.HandTurnL = Palm(new Vector3(0f, -1f, 0.35f), Vector3.right, false); inside.HandTurnR = Palm(new Vector3(0f, -1f, 0.35f), Vector3.left, true);
            inside.ElbowL = new Vector3(-1f, 0.2f, -0.3f); inside.ElbowR = new Vector3(1f, 0.2f, -0.3f);
            a = Aim.Mix(a, inside, dig);
            var joy = Cheer(Stand(t), t, 1f);
            float hop = Mathf.Abs(Mathf.Sin((clock - Guest.OpenedAt) * 7f)) * 0.06f * Q.Ease(Guest.OpenedAt, Guest.OpenedAt + 0.1f, clock) * (1f - Q.Ease(Guest.UnboxTime - 0.8f, Guest.UnboxTime - 0.5f, clock));
            joy.Hips.y += hop; joy.FootL.y += hop; joy.FootR.y += hop; joy.HandL.y += hop; joy.HandR.y += hop;
            return Aim.Mix(Aim.Mix(a, joy, up), Stand(t), done);
        }
    }
}
