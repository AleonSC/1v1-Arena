using UnityEngine;

namespace Den.Sim
{
    /// <summary>At the front door with an order that goes through the wormhole: it's let go, it pulls, and the parcel is in their arms. See Wormhole.</summary>
    public sealed partial class Stance
    {
        Aim Worm(float t, Guest g, out float glance)
        {
            float c = g.Clock;
            var a = Walk(t, g.Steps, g.Pace);
            glance = 1f - Q.Ease(0f, 0.3f, c);
            if (c <= 0f) return a;
            Vector3 chest = a.Hips + new Vector3(0f, Frame.Waist, 0f);
            // The envelope goes to the slot, until something takes it out of their hand.
            var mail = Mail(a, t, Mathf.Min(c, Guest.MailedAt - 0.03f));
            // Whoa: both hands up, and away from it.
            var whoa = a;
            float shake = Mathf.Sin(c * 31f) * 0.006f;
            whoa.Hips += new Vector3(0f, -0.03f, -0.03f); whoa.HipsTurn = Q.Euler(-9f, 0f, 0f); whoa.ChestTurn = Q.Euler(-13f, 0f, 0f); whoa.HeadTurn = Q.Euler(-4f, 0f, 0f);
            whoa.HandL = chest + new Vector3(-0.24f, 0.335f + shake, 0.215f); whoa.HandR = chest + new Vector3(0.24f, 0.345f - shake, 0.215f);
            whoa.HandTurnL = Palm(new Vector3(-0.25f, 0.95f, 0f), new Vector3(0.1f, 0f, 1f), false); whoa.HandTurnR = Palm(new Vector3(0.25f, 0.95f, 0f), new Vector3(-0.1f, 0f, 1f), true);
            whoa.ElbowL = new Vector3(-0.9f, -0.7f, -0.2f); whoa.ElbowR = new Vector3(0.9f, -0.7f, -0.2f);
            // Is it gone? They lean in for a look.
            var look = a;
            look.HipsTurn = Q.Euler(9f, 0f, 0f); look.ChestTurn = Q.Euler(17f, 7f * Mathf.Sin(c * 2.1f), 0f); look.HeadTurn = Q.Euler(-3f, 0f, 9f * Mathf.Sin(c * 2.4f)); look.Hips += new Vector3(0f, -0.015f, -0.03f);
            look.HandL = chest + new Vector3(-0.27f, -0.02f, -0.02f); look.HandR = chest + new Vector3(0.27f, -0.02f, -0.02f); look.ElbowL = new Vector3(-1f, 0f, -0.6f); look.ElbowR = new Vector3(1f, 0f, -0.6f);
            // There it comes.
            var ready = a;
            ready.Hips += new Vector3(0f, -0.05f, 0f); ready.HipsTurn = Q.Euler(6f, 0f, 0f); ready.ChestTurn = Q.Euler(6f, 0f, 0f);
            ready.HandL = chest + new Vector3(-0.20f, 0.10f, 0.29f); ready.HandR = chest + new Vector3(0.20f, 0.10f, 0.29f);
            ready.HandTurnL = Palm(new Vector3(0.05f, 0.1f, 1f), new Vector3(0.7f, 0.7f, 0f), false); ready.HandTurnR = Palm(new Vector3(-0.05f, 0.1f, 1f), new Vector3(-0.7f, 0.7f, 0f), true);
            ready.ElbowL = new Vector3(-0.8f, -0.8f, -0.4f); ready.ElbowR = new Vector3(0.8f, -0.8f, -0.4f);
            // Got it, and it has some weight.
            float hit = Mathf.Sin(Q.Ease(Wormhole.Caught, Wormhole.Caught + 0.5f, c) * Mathf.PI);
            var got = a;
            got.Hips += new Vector3(0f, -0.055f * hit, -0.04f * hit); got.HipsTurn = got.HipsTurn * Q.Euler(-6f * hit, 0f, 0f); got.ChestTurn = got.ChestTurn * Q.Euler(-7f - 9f * hit, 0f, 0f);
            Box = armful + new Vector3(0f, got.Hips.y - 0.588f, -0.02f * hit); BoxTurn = Q.Euler(-4f - 8f * hit, 0f, 0f); Lid = 0f; BoxShown = g.Boxed;
            Hold(ref got, Box, BoxTurn);
            var b = Aim.Swing(mail, whoa, Q.Ease(Wormhole.LetGo + 0.02f, Wormhole.LetGo + 0.30f, c));
            b = Aim.Swing(b, look, Q.Ease(Wormhole.Wonders, Wormhole.Wonders + 0.45f, c));
            b = Aim.Swing(b, ready, Q.Ease(Wormhole.Ready, Wormhole.Ready + 0.4f, c));
            Mouth = c < Wormhole.LetGo ? Mouth.Smile : c < Wormhole.Caught + 0.25f ? Mouth.Oh : Mouth.Grin;
            glance = Mathf.Max(glance, 0.3f * Q.Ease(Wormhole.Walks, Wormhole.Walks + 0.3f, c));
            return Aim.Mix(b, got, Q.Ease(Wormhole.Caught - 0.10f, Wormhole.Caught + 0.03f, c));
        }

        /// <summary>They blink as it opens and once they have the parcel, and stare in between.</summary>
        static float Stares(float c) => Mathf.Abs(c - Wormhole.Backs) < 0.13f ? 0.12f : Mathf.Abs(c - Wormhole.Shut) < 0.06f ? 0.15f : c > Wormhole.LetGo && c < Wormhole.Caught ? 1.12f : 1f;
    }
}
