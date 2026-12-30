using UnityEngine;

namespace Den.Sim
{
    /// <summary>At the front door with an order that's going through the wormhole: it's let go, it pulls, and the parcel is in their arms. Everything is in seconds from the first picture.</summary>
    public sealed partial class Stance
    {
        public const float MailFrom = 0.45f, LetGo = 1.75f, Back = 1.95f, Safe = 2.6f, Ready = 3.95f, Caught = 4.80f, Turns = 5.75f, There = 6.75f, Unboxes = 6.85f, Ends = Unboxes + Guest.UnboxTime;

        /// <summary>Where they stand, which way they face, and how far they've walked.</summary>
        public static void Way(float t, out Vector2 at, out float turn, out float steps, out float pace)
        {
            float back = Q.Ease(Back, Safe, t), hit = Q.Ease(Caught - 0.02f, Caught + 0.28f, t), on = Q.Ease(Turns, There, t);
            Vector2 far = new Vector2(Floor.DoorX, Floor.MailStand.y - 0.62f * back - 0.12f * hit), end = new Vector2(-1.90f, 0.72f);
            at = Vector2.Lerp(far, end, on);
            turn = 148f * Q.Ease(Turns, Turns + 0.6f, t);
            steps = -0.62f * back - 0.12f * hit + 0.75f * on;
            pace = Mathf.Max(1.4f * Mathf.Sin(back * Mathf.PI), 1.5f * Mathf.Sin(on * Mathf.PI));
        }

        public void Worm(float t)
        {
            PadShown = Angry = Spoon = BoxShown = false; Treat = Food.None; LongL = LongR = 1f; shrug = Vector3.zero; Slim = 1f; Steadies = true;
            Way(t, out _, out _, out float steps, out float pace);
            var a = Walk(t, steps, pace);
            Vector3 chest = a.Hips + new Vector3(0f, Frame.Waist, 0f);
            // The envelope goes to the slot, until something takes it out of their hand.
            var mail = Mail(a, t, Mathf.Clamp(t - MailFrom, 0f, Guest.MailedAt - 0.03f));
            // Whoa: both hands up, and away from it.
            var whoa = a;
            float shake = Mathf.Sin(t * 31f) * 0.006f;
            whoa.Hips += new Vector3(0f, -0.03f, -0.03f); whoa.HipsTurn = Q.Euler(-9f, 0f, 0f); whoa.ChestTurn = Q.Euler(-13f, 0f, 0f); whoa.HeadTurn = Q.Euler(-4f, 0f, 0f);
            whoa.HandL = chest + new Vector3(-0.24f, 0.335f + shake, 0.215f); whoa.HandR = chest + new Vector3(0.24f, 0.345f - shake, 0.215f);
            whoa.HandTurnL = Palm(new Vector3(-0.25f, 0.95f, 0f), new Vector3(0.1f, 0f, 1f), false); whoa.HandTurnR = Palm(new Vector3(0.25f, 0.95f, 0f), new Vector3(-0.1f, 0f, 1f), true);
            whoa.ElbowL = new Vector3(-0.9f, -0.7f, -0.2f); whoa.ElbowR = new Vector3(0.9f, -0.7f, -0.2f);
            // Is it gone? They lean in for a look.
            var look = a;
            look.HipsTurn = Q.Euler(9f, 0f, 0f); look.ChestTurn = Q.Euler(17f, 7f * Mathf.Sin(t * 2.1f), 0f); look.HeadTurn = Q.Euler(-3f, 0f, 9f * Mathf.Sin(t * 2.4f)); look.Hips += new Vector3(0f, -0.015f, -0.03f);
            look.HandL = chest + new Vector3(-0.27f, -0.02f, -0.02f); look.HandR = chest + new Vector3(0.27f, -0.02f, -0.02f); look.ElbowL = new Vector3(-1f, 0f, -0.6f); look.ElbowR = new Vector3(1f, 0f, -0.6f);
            // There it comes.
            var ready = a;
            ready.Hips += new Vector3(0f, -0.05f, 0f); ready.HipsTurn = Q.Euler(6f, 0f, 0f); ready.ChestTurn = Q.Euler(6f, 0f, 0f);
            ready.HandL = chest + new Vector3(-0.20f, 0.10f, 0.29f); ready.HandR = chest + new Vector3(0.20f, 0.10f, 0.29f);
            ready.HandTurnL = Palm(new Vector3(0.05f, 0.1f, 1f), new Vector3(0.7f, 0.7f, 0f), false); ready.HandTurnR = Palm(new Vector3(-0.05f, 0.1f, 1f), new Vector3(-0.7f, 0.7f, 0f), true);
            ready.ElbowL = new Vector3(-0.8f, -0.8f, -0.4f); ready.ElbowR = new Vector3(0.8f, -0.8f, -0.4f);
            // Got it, and it has some weight.
            float hit = Mathf.Sin(Q.Ease(Caught, Caught + 0.5f, t) * Mathf.PI);
            var got = a;
            got.Hips += new Vector3(0f, -0.055f * hit, -0.04f * hit); got.HipsTurn = got.HipsTurn * Q.Euler(-6f * hit, 0f, 0f); got.ChestTurn = got.ChestTurn * Q.Euler(-7f - 9f * hit, 0f, 0f);
            Box = armful + new Vector3(0f, got.Hips.y - 0.588f, -0.02f * hit); BoxTurn = Q.Euler(-4f - 8f * hit, 0f, 0f); Lid = 0f;
            Hold(ref got, Box, BoxTurn);
            var b = Aim.Swing(mail, whoa, Q.Ease(LetGo + 0.02f, LetGo + 0.30f, t));
            b = Aim.Swing(b, look, Q.Ease(2.85f, 3.3f, t));
            b = Aim.Swing(b, ready, Q.Ease(Ready, Ready + 0.4f, t));
            b = Aim.Mix(b, got, Q.Ease(Caught - 0.10f, Caught + 0.03f, t));
            if (t > Unboxes) b = Unbox(t, t - Unboxes);
            BoxShown = t >= Caught && t < Ends;
            Mouth = t < LetGo ? Mouth.Smile : t < Caught + 0.25f ? Mouth.Oh : t < Unboxes + Guest.OpenedAt - 0.5f ? Mouth.Grin : t < Unboxes + Guest.OpenedAt ? Mouth.Oh : Mouth.Grin;
            Eyes = Mathf.Abs(t - 1.98f) < 0.13f ? 0.12f : Mathf.Abs(t - 5.45f) < 0.06f ? 0.15f : t > LetGo && t < Caught ? 1.12f : 1f;
            Solve(b);
        }
    }
}
