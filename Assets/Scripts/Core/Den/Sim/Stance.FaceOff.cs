using UnityEngine;

namespace Den.Sim
{
    /// <summary>What a body does in the face-off before a match (see FaceOff.cs).</summary>
    public sealed partial class Stance
    {
        /// <summary>Lean of the hips and the chest, nose to nose, in degrees.</summary>
        const float GlareHips = 20f, GlareChest = 26f;
        const float GlareAhead = 0.05f; // how far the hips are ahead of the feet's middle
        /// <summary>How far ahead of the root the head's joint is then.</summary>
        public static readonly float GlareNeck = GlareAhead + Frame.Waist * Mathf.Sin(GlareHips * Mathf.Deg2Rad) + Frame.Neck * Mathf.Sin(GlareChest * Mathf.Deg2Rad);

        /// <summary>
        /// Everything about one side of the face-off. t: its clock. side: 0 is red. eyes: which way the camera is from their
        /// head, in their own space, for while they're alone.
        /// </summary>
        public void Take(int side, float t, Taunt taunt, Vector3 eyes)
        {
            Aim a;
            PadShown = false;
            Angry = true;
            Mouth = Mouth.Grit;
            Eyes = 0.94f;
            if (FaceOff.Alone(t) >= 0)
            {
                float clock = t - (side == 0 ? FaceOff.Red : FaceOff.Blue);
                switch (taunt)
                {
                    case Taunt.Folded: a = Folded(t, clock); break;
                    case Taunt.Beckon: a = Beckon(t, clock); Mouth = Mouth.Grin; break;
                    case Taunt.Pound: a = Pound(t, clock); break;
                    default: a = Boxer(t, clock); break;
                }
                float yaw = Mathf.Clamp(Mathf.Atan2(eyes.x, eyes.z) * Mathf.Rad2Deg, -50f, 50f), pitch = Mathf.Clamp(-Mathf.Atan2(eyes.y, new Vector2(eyes.x, eyes.z).magnitude) * Mathf.Rad2Deg, -20f, 20f);
                a.HeadTurn = Q.Axis(yaw, 0f, 1f, 0f) * Q.Axis(pitch * 0.5f, 1f, 0f, 0f) * a.HeadTurn;
            }
            else
            {
                float steps = 10f - FaceOff.ToGo(t), braced = FaceOff.Braced(t);
                a = Aim.Mix(Stomp(t, steps), Glare(side, t), braced);
            }
            Solve(a);
        }

        /// <summary>A stride with the fists clenched and the head down.</summary>
        static Aim Stomp(float t, float steps)
        {
            var a = Walk(t, steps, Guest.Speed);
            a.HipsTurn = a.HipsTurn * Q.Euler(5f, 0f, 0f); a.ChestTurn = a.ChestTurn * Q.Euler(9f, 0f, 0f);
            a.HeadTurn = Q.Euler(6f, 0f, 0f);
            a.HandL += new Vector3(-0.045f, 0.02f, 0f); a.HandR += new Vector3(0.045f, 0.02f, 0f);
            a.ElbowL = new Vector3(-1f, 0.1f, -0.8f); a.ElbowR = new Vector3(1f, 0.1f, -0.8f);
            return a;
        }

        /// <summary>Nose to nose: a wide stand, leaning in, fists back, and pushing.</summary>
        static Aim Glare(int side, float t)
        {
            float after = Mathf.Max(0f, t - FaceOff.Clash), way = side == 0 ? 1f : -1f;
            float shove = Mathf.Sin(after * 5.1f + side) * 0.6f + Mathf.Sin(after * 8.3f) * 0.4f, strain = Mathf.Sin(after * 47f + side * 2f) * 0.5f + Mathf.Sin(after * 61f) * 0.5f;
            var a = Stand(t);
            a.Hips = new Vector3(0.006f * shove, 0.545f, GlareAhead); a.HipsTurn = Q.Euler(GlareHips, way * 6f, 0f); a.ChestTurn = Q.Euler(GlareChest, way * -4f, 0f);
            a.HeadTurn = Q.Euler(0f, way * 26f, 2.2f * shove + 0.35f * strain); // both a little to the camera, but level, or they'd be inside each other
            // The leg that's further from the camera goes in front, so that both can be seen.
            Vector3 front = new Vector3(0.105f, Frame.Ankle, 0.20f), back = new Vector3(-0.13f, Frame.Ankle + 0.028f, -0.27f);
            Quaternion ahead = Q.Euler(0f, 10f, 0f), heel = Q.Euler(26f, -16f, 0f);
            bool left = side == 0; // red's left side is the far one
            a.FootL = left ? new Vector3(-front.x, front.y, front.z) : back; a.FootR = left ? new Vector3(-back.x, back.y, back.z) : front;
            a.FootTurnL = left ? Q.Euler(0f, -10f, 0f) : heel; a.FootTurnR = left ? Q.Euler(26f, 16f, 0f) : ahead;
            float squeeze = 0.004f * strain;
            a.HandL = new Vector3(-0.285f, 0.60f + squeeze, -0.055f); a.HandR = new Vector3(0.285f, 0.60f - squeeze, -0.055f);
            a.HandTurnL = Q.Euler(18f, 16f, -20f); a.HandTurnR = Q.Euler(18f, -16f, 20f);
            a.ElbowL = new Vector3(-1f, 0.35f, -0.7f); a.ElbowR = new Vector3(1f, 0.35f, -0.7f);
            return a;
        }

        /// <summary>Arms crossed, chin up, tapping a foot.</summary>
        static Aim Folded(float t, float clock)
        {
            var a = Stand(t);
            float fold = Q.Ease(0f, 0.26f, clock), tap = Mathf.Max(0f, Mathf.Sin(clock * 11f)), nod = Q.Ease(0.75f, 0.95f, clock) * (1f - Q.Ease(1.05f, 1.25f, clock));
            a.HipsTurn = Q.Euler(-6f, 0f, 0f); a.ChestTurn = Q.Euler(-7f, 0f, 0f);
            a.HeadTurn = Q.Euler(-5f + 13f * nod, 0f, 5f);
            a.FootL = new Vector3(-0.135f, Frame.Ankle, 0f); a.FootR = new Vector3(0.140f, Frame.Ankle, 0.05f); a.FootTurnL = Q.Euler(0f, -18f, 0f); a.FootTurnR = Q.Euler(-14f * tap, 20f, 0f);
            a.HandL = Vector3.Lerp(a.HandL, new Vector3(0.085f, 0.800f, 0.150f), fold); a.HandR = Vector3.Lerp(a.HandR, new Vector3(-0.080f, 0.835f, 0.195f), fold);
            a.HandTurnL = Q.Mix(a.HandTurnL, Q.Euler(0f, -10f, 84f) * Q.Euler(0f, 90f, 0f), fold); a.HandTurnR = Q.Mix(a.HandTurnR, Q.Euler(0f, 10f, -78f) * Q.Euler(0f, -90f, 0f), fold); // palms to the chest
            a.ElbowL = new Vector3(-1f, -0.35f, 0.25f); a.ElbowR = new Vector3(1f, -0.35f, 0.25f);
            return a;
        }

        /// <summary>Come here, if you dare.</summary>
        static Aim Beckon(float t, float clock)
        {
            var a = Stand(t);
            float up = Q.Ease(0f, 0.24f, clock), curl = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01((clock - 0.32f) / 0.9f) * 3f * Mathf.PI * 0.999f)), 0.7f);
            a.HipsTurn = Q.Euler(4f, -16f, 0f); a.ChestTurn = Q.Euler(5f, -24f, 2f); a.HeadTurn = Q.Euler(3f, 0f, -9f * up);
            a.FootL = new Vector3(-0.13f, Frame.Ankle, -0.05f); a.FootR = new Vector3(0.12f, Frame.Ankle, 0.09f);
            a.HandR = Vector3.Lerp(a.HandR, Vector3.Lerp(new Vector3(0.15f, 0.86f, 0.36f), new Vector3(0.17f, 0.99f, 0.25f), curl), up);
            a.HandTurnR = Q.Mix(a.HandTurnR, Q.Euler(Mathf.Lerp(-95f, -165f, curl), 0f, 0f) * Q.Euler(0f, 90f, 0f), up);
            a.ElbowR = new Vector3(0.6f, -1f, -0.1f);
            a.HandL = Vector3.Lerp(a.HandL, new Vector3(-0.142f, 0.665f, 0.015f), up); a.HandTurnL = Q.Mix(a.HandTurnL, Q.Euler(0f, 30f, 62f), up); a.ElbowL = new Vector3(-1f, 0.1f, -0.35f);
            return a;
        }

        /// <summary>A fist into the other hand, again and again.</summary>
        static Aim Pound(float t, float clock)
        {
            var a = Stand(t);
            float up = Q.Ease(0f, 0.2f, clock), beat = Mathf.Repeat(clock - 0.2f, 0.42f) / 0.42f, away = clock < 0.2f ? 1f : beat < 0.55f ? Mathf.Sin(beat / 0.55f * Mathf.PI * 0.5f) : 1f - Mathf.Pow((beat - 0.55f) / 0.45f, 2f);
            float hit = Mathf.Exp(-beat * 7f) * (clock > 0.6f ? 1f : 0f);
            a.Hips.y -= 0.03f + 0.012f * hit; a.HipsTurn = Q.Euler(10f, 4f * away, 0f); a.ChestTurn = Q.Euler(11f + 2f * hit, 9f * away, 0f); a.HeadTurn = Q.Euler(9f + 5f * hit, 0f, 0f);
            a.FootL = new Vector3(-0.155f, Frame.Ankle, 0.01f); a.FootR = new Vector3(0.155f, Frame.Ankle, 0.01f); a.FootTurnL = Q.Euler(0f, -20f, 0f); a.FootTurnR = Q.Euler(0f, 20f, 0f);
            a.HandL = Vector3.Lerp(a.HandL, new Vector3(-0.055f - 0.01f * hit, 0.80f - 0.01f * hit, 0.295f), up); a.HandTurnL = Q.Mix(a.HandTurnL, Q.Euler(-78f, 62f, 0f), up);
            a.HandR = Vector3.Lerp(a.HandR, new Vector3(0.050f + 0.17f * away, 0.81f + 0.045f * away, 0.290f - 0.05f * away), up); a.HandTurnR = Q.Mix(a.HandTurnR, Q.Euler(-84f, -78f, 0f), up);
            a.ElbowL = new Vector3(-1f, -0.45f, -0.2f); a.ElbowR = new Vector3(1f, -0.1f, -0.3f);
            return a;
        }

        /// <summary>Up on the toes, fists up, and two quick ones into the air.</summary>
        static Aim Boxer(float t, float clock)
        {
            var a = Stand(t);
            float hop = Mathf.Abs(Mathf.Sin(clock * 11f)) * 0.035f, up = Q.Ease(0f, 0.18f, clock), weave = Mathf.Sin(clock * 5.5f);
            float Punch(float at) => Q.Ease(at, at + 0.07f, clock) * (1f - Q.Ease(at + 0.10f, at + 0.24f, clock));
            float left = Punch(0.42f), right = Punch(0.68f) + Punch(1.22f);
            a.Hips = new Vector3(0.02f * weave, 0.560f + hop, 0f); float twist = 16f + 20f * left - 46f * right;
            a.HipsTurn = Q.Euler(10f, twist * 0.7f, 2f * weave);
            a.ChestTurn = Q.Euler(11f, twist, 3f * weave); a.HeadTurn = Q.Euler(8f, 0f, 3f * weave);
            a.FootL = new Vector3(-0.115f, Frame.Ankle + hop * 0.9f, 0.10f); a.FootR = new Vector3(0.125f, Frame.Ankle + 0.02f + hop * 0.9f, -0.12f); a.FootTurnL = Q.Euler(6f, 4f, 0f); a.FootTurnR = Q.Euler(18f, 26f, 0f);
            a.HandL = Vector3.Lerp(a.HandL, Vector3.Lerp(new Vector3(-0.120f, 0.885f + hop, 0.285f), new Vector3(-0.03f, 0.96f + hop, 0.47f), left), up);
            a.HandR = Vector3.Lerp(a.HandR, Vector3.Lerp(new Vector3(0.115f, 0.870f + hop, 0.260f), new Vector3(0.02f, 0.96f + hop, 0.47f), right), up);
            a.HandTurnL = Q.Mix(a.HandTurnL, Q.Euler(-94f, Mathf.Lerp(48f, 14f, left), 0f), up); a.HandTurnR = Q.Mix(a.HandTurnR, Q.Euler(-94f, Mathf.Lerp(-48f, -14f, right), 0f), up);
            a.ElbowL = new Vector3(-0.8f, -1f, -0.1f); a.ElbowR = new Vector3(0.8f, -1f, -0.1f);
            return a;
        }
    }
}
