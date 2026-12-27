using UnityEngine;

namespace Den.Sim
{
    /// <summary>Crouching, and the emotes. Both go on top of whatever the legs do, so they go together too.</summary>
    public sealed partial class Stance
    {
        /// <summary>Down on bent knees, and leaning forward so that they don't fall over. Whoever walks like that goes on walking.</summary>
        static void Duck(ref Aim a, float k)
        {
            k = Q.Ease(k);
            if (k <= 0f) return;
            a.Hips += V(0f, -0.19f, -0.07f) * k;
            a.HipsTurn = a.HipsTurn * Q.Euler(14f * k, 0f, 0f); a.ChestTurn = a.ChestTurn * Q.Euler(27f * k, 0f, 0f);
            a.HandL += V(-0.03f, -0.10f, 0.12f) * k; a.HandR += V(0.03f, -0.10f, 0.12f) * k;
            a.HandTurnL = Q.Mix(a.HandTurnL, a.HandTurnL * Q.Euler(-35f, 0f, 0f), k); a.HandTurnR = Q.Mix(a.HandTurnR, a.HandTurnR * Q.Euler(-35f, 0f, 0f), k);
            a.FootL += V(-0.030f, 0f, 0.035f) * k; a.FootR += V(0.030f, 0f, -0.035f) * k;
            a.KneeL = Vector3.Lerp(a.KneeL, V(-0.45f, 0f, 1f), k); a.KneeR = Vector3.Lerp(a.KneeR, V(0.45f, 0f, 1f), k);
        }

        /// <summary>glance: how much their head still turns to what they look at.</summary>
        void Gesture(ref Aim from, Guest g, ref float glance)
        {
            if (g.Emote == Emote.None || g.Shown <= 0f) return;
            var a = from;
            float t = g.Act, k = Q.Ease(g.Shown), tall = 1f - Q.Ease(g.Low), looks = 0.6f;

            // Hands go by the chest, whichever way that leans.
            void Arm(bool right, Vector3 at, Vector3 fingers, Vector3 palm, Vector3 elbow)
            {
                Vector3 waist = a.Hips + a.HipsTurn * V(0f, Frame.Waist, 0f);
                Hand(ref a, right, waist + a.ChestTurn * at, a.ChestTurn * fingers, a.ChestTurn * palm, a.ChestTurn * elbow);
            }

            switch (g.Emote)
            {
                case Emote.Wave:
                {
                    float wag = Mathf.Sin(t * 12f) * k;
                    a.ChestTurn = a.ChestTurn * Q.Euler(-2f, -5f, 5f); a.HeadTurn = a.HeadTurn * Q.Euler(-4f, 0f, -7f + 1.5f * wag);
                    Arm(true, V(0.315f + 0.055f * wag, 0.455f, 0.10f), V(0.22f + 0.36f * wag * k, 1f, 0f), V(0f, 0f, 1f), V(1f, -0.9f, -0.1f));
                    Mouth = Mouth.Grin;
                    break;
                }
                case Emote.Clap:
                {
                    float apart = 0.030f + 0.085f * Mathf.Abs(Mathf.Sin(t / Emotes.ClapTime * Mathf.PI)); // they meet at every full ClapTime
                    a.ChestTurn = a.ChestTurn * Q.Euler(3f, 0f, 0f); a.HeadTurn = a.HeadTurn * Q.Euler(2f * Mathf.Cos(t / Emotes.ClapTime * 2f * Mathf.PI), 0f, 0f);
                    Arm(false, V(-apart, 0.215f, 0.255f), V(0.12f, 0.75f, 0.65f), V(1f, 0f, 0f), V(-1f, -0.7f, -0.2f)); Arm(true, V(apart, 0.215f, 0.255f), V(-0.12f, 0.75f, 0.65f), V(-1f, 0f, 0f), V(1f, -0.7f, -0.2f));
                    Mouth = Mouth.Grin;
                    break;
                }
                case Emote.Dance:
                {
                    // From one foot to the other, and the arm on that side goes up.
                    float p = t / Emotes.Beat * Mathf.PI, side = Mathf.Sin(p), bob = Mathf.Abs(Mathf.Cos(p)), up = 0.5f + 0.5f * side;
                    a.Hips += V(0.036f * side, -0.026f * bob - 0.012f, 0f);
                    a.HipsTurn = a.HipsTurn * Q.Euler(0f, -9f * side, 5f * side); a.ChestTurn = a.ChestTurn * Q.Euler(3f, 11f * side, -7f * side); a.HeadTurn = a.HeadTurn * Q.Euler(5f * bob, 0f, 7f * side);
                    float heelL = 26f * Mathf.Max(0f, side) * tall, heelR = 26f * Mathf.Max(0f, -side) * tall;
                    a.FootL.y += Tipped(heelL); a.FootR.y += Tipped(heelR); a.FootTurnL = a.FootTurnL * Q.Euler(heelL, 0f, 0f); a.FootTurnR = a.FootTurnR * Q.Euler(heelR, 0f, 0f);
                    void Pump(bool right, float high)
                    {
                        float s = right ? 1f : -1f;
                        Arm(right, Vector3.Lerp(V(0.265f * s, 0.120f, 0.190f), V(0.290f * s, 0.480f, 0.090f), high), Vector3.Lerp(V(-0.15f * s, 0.25f, 1f), V(-0.05f * s, 1f, 0.15f), high), V(-s, 0f, 0.1f), V(s, -0.6f, -0.35f));
                    }
                    Pump(true, up); Pump(false, 1f - up);
                    Mouth = Mouth.Grin;
                    break;
                }
                case Emote.Flex:
                {
                    float pull = 0.5f + 0.5f * Mathf.Sin(t * 7f);
                    a.ChestTurn = a.ChestTurn * Q.Euler(-6f - 2f * pull, 0f, 0f); a.HeadTurn = a.HeadTurn * Q.Euler(-5f, 24f * Mathf.Sin(t * 2.4f), 0f); // a look at each of them
                    foreach (bool right in new[] { false, true })
                    {
                        float s = right ? 1f : -1f;
                        Arm(right, V((0.300f - 0.018f * pull) * s, 0.435f - 0.012f * pull, 0.030f), V(-0.35f * s, 1f, 0f), V(-s, -0.35f, 0f), V(s, -0.25f, 0f));
                    }
                    looks = 0f;
                    Mouth = Mouth.Grit;
                    break;
                }
                case Emote.Bow:
                {
                    float down = Q.Ease(0.10f, 0.65f, t) * (1f - Q.Ease(1.25f, 1.75f, t)), bend = down * (0.45f + 0.55f * tall);
                    a.Hips += V(0f, -0.010f, -0.075f) * bend;
                    a.HipsTurn = a.HipsTurn * Q.Euler(24f * bend, 0f, 0f); a.ChestTurn = a.ChestTurn * Q.Euler(48f * bend, 0f, 0f); a.HeadTurn = a.HeadTurn * Q.Euler(46f * bend, 0f, 0f);
                    // One hand to the heart, the other one out to the side.
                    Arm(true, V(0.030f, 0.165f, 0.185f), V(-0.95f, 0.20f, 0.10f), V(-0.1f, 0f, -1f), V(1f, -0.5f, 0f));
                    Arm(false, V(-0.330f, 0.110f, 0.050f - 0.09f * down), V(-0.85f, -0.35f, 0.1f), V(0f, -0.3f, 1f), V(-0.5f, -0.2f, -1f));
                    looks = 1f - down;
                    break;
                }
                case Emote.Laugh:
                {
                    float ha = Mathf.Abs(Mathf.Sin(t * 11f)), back = Mathf.Sin(t * 2.2f);
                    a.Hips.y -= 0.008f * ha;
                    a.ChestTurn = a.ChestTurn * Q.Euler(6f - 11f * back + 4f * ha, 0f, 0f); a.HeadTurn = a.HeadTurn * Q.Euler(-13f * back - 5f * ha, 0f, 5f * Mathf.Sin(t * 3.1f));
                    Arm(false, V(-0.085f, 0.030f, 0.185f), V(0.95f, 0.10f, 0.15f), V(0.1f, 0f, -1f), V(-1f, -0.3f, -0.2f)); Arm(true, V(0.085f, 0.085f, 0.190f), V(-0.95f, 0.10f, 0.15f), V(-0.1f, 0f, -1f), V(1f, -0.3f, -0.2f));
                    looks = 0.2f;
                    Mouth = ha > 0.45f ? Mouth.Oh : Mouth.Grin;
                    break;
                }
                case Emote.Facepalm:
                {
                    a.ChestTurn = a.ChestTurn * Q.Euler(7f, 0f, 0f); a.HeadTurn = a.HeadTurn * Q.Euler(17f, 7f * Mathf.Sin(t * 3.6f) * Q.Ease(0.5f, 0.8f, t), 0f);
                    Vector3 neck = a.Hips + a.HipsTurn * V(0f, Frame.Waist, 0f) + a.ChestTurn * V(0f, Frame.Neck, 0f);
                    Quaternion hand = a.HeadTurn * Palm(V(-0.62f, 0.75f, 0f), V(-0.12f, 0f, -1f), true);
                    a.HandR = Wrist(neck + a.HeadTurn * V(0.010f, 0.175f, 0.185f), hand, true); a.HandTurnR = hand; a.ElbowR = V(0.8f, -1f, 0.2f);
                    looks = 0f;
                    Mouth = Mouth.Grit;
                    break;
                }
                case Emote.Shrug:
                {
                    float lift = Q.Ease(0f, 0.3f, t) * (1f - 0.25f * Q.Ease(0.9f, 1.4f, t));
                    a.HeadTurn = a.HeadTurn * Q.Euler(-3f, 0f, 11f * lift);
                    foreach (bool right in new[] { false, true })
                    {
                        float s = right ? 1f : -1f;
                        Arm(right, V(0.300f * s, 0.110f + 0.075f * lift, 0.150f), V(0.80f * s, 0.10f, 0.55f), V(0f, 1f, 0f), V(0.35f * s, -1f, -0.4f));
                    }
                    Mouth = Mouth.Oh;
                    break;
                }
            }
            glance *= Mathf.Lerp(1f, looks, k);
            var was = from;
            from = Aim.Mix(from, a, k);
            if (g.Emote != Emote.Flex) return;
            // Up on the outside, not past their own shoulders. And the hands turn over on the way, with the fingers out to the side halfway.
            float way = Mathf.Sin(k * Mathf.PI) * 0.16f;
            from.HandL.x -= way; from.HandR.x += way;
            from.ElbowL.y -= 12f * way; from.ElbowR.y -= 12f * way;
            Quaternion Over(Quaternion down, Quaternion up, bool right)
            {
                Quaternion half = a.ChestTurn * Palm(V(right ? 1f : -1f, 0f, 0f), V(0f, 0f, 1f), right);
                return k < 0.5f ? Q.Mix(down, half, k * 2f) : Q.Mix(half, up, k * 2f - 1f);
            }
            from.HandTurnL = Over(was.HandTurnL, a.HandTurnL, false); from.HandTurnR = Over(was.HandTurnR, a.HandTurnR, true);
        }
    }
}
