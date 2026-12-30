using UnityEngine;

namespace Den.Sim
{
    /// <summary>At the kitchen table with the catalogue, at the mail slot, and with a parcel.</summary>
    public sealed partial class Stance
    {
        /// <summary>A parcel: how wide, how high, how deep.</summary>
        public static readonly Vector3 Parcel = new Vector3(0.34f, 0.20f, 0.25f);

        /// <summary>On the stool, over the catalogue on the kitchen table: one hand next to it, and a finger on what they look at, or a page in it that they turn. tip: see Guest.Tip.</summary>
        static Aim Lean(in Aim from, float t, float clock, Vector3 tip)
        {
            var a = Stand(t);
            float breath = Mathf.Sin(t * 1.7f), line = Mathf.Sin(t * 0.9f), along = Mathf.Sin(t * 2.3f);
            a.Hips = new Vector3(0.012f, Floor.ReadHeight + 0.085f, -0.015f); a.HipsTurn = Q.Euler(9f, 0f, -2f);
            a.ChestTurn = Q.Euler(25f + breath, 0f, 0f); a.HeadTurn = Q.Euler(14f, 0f, 3f * Mathf.Sin(t * 0.8f));
            a.HandL = new Vector3(-0.262f, Floor.KitchenTop + 0.036f, 0.285f); a.HandTurnL = Palm(new Vector3(0.25f, -0.05f, 0.95f), Vector3.down, false);
            a.HandR = tip + new Vector3(0.027f + 0.010f * along, Floor.KitchenTop + 0.038f, -0.077f - 0.008f * line); // the wrist, that is a.HandTurnR = Palm(new Vector3(-0.30f, -0.42f, 0.85f), new Vector3(0f, -0.9f, -0.4f), true);
            a.ElbowL = new Vector3(-0.9f, -0.3f, -0.5f); a.ElbowR = new Vector3(0.9f, -0.3f, -0.5f);
            a.FootL = new Vector3(-0.110f, Frame.Ankle, 0.215f); a.FootR = new Vector3(0.115f, Frame.Ankle, 0.175f); a.FootTurnL = Q.Euler(0f, -10f, 0f); a.FootTurnR = Q.Euler(0f, 12f, 0f);
            a.KneeL = new Vector3(-0.15f, 0.6f, 1f); a.KneeR = new Vector3(0.15f, 0.6f, 1f);
            // Up first, then forward, so that the hands go over the edge and not through it.
            float k = Guest.Perched(clock), up = Q.Ease(0f, 0.2f, clock);
            var b = Aim.Mix(from, a, k);
            Hop(ref b, k, 0.06f, 0f);
            b.HandL.y = Mathf.Lerp(from.HandL.y, a.HandL.y + 0.07f * (1f - k), up); b.HandR.y = Mathf.Lerp(from.HandR.y, a.HandR.y + 0.07f * (1f - k), up);
            return b;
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
            return Aim.Swing(Aim.Swing(from, a, Q.Ease(0f, 0.4f, clock)), Stand(t), Q.Ease(Guest.MailTime - 0.25f, Guest.MailTime, clock));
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
            return Aim.Swing(Aim.Swing(a, joy, up), Stand(t), done);
        }
    }
}
