using UnityEngine;

namespace Den.Sim
{
    /// <summary>The kids at play in Small Town: one stands over the table, the other has shrunk and runs about on it.</summary>
    public sealed partial class Stance
    {
        /// <summary>What a hand is holding: how much of it is there, 0 to 1, where the wrist goes and how it's turned.</summary>
        public struct Handful { public float Much; public Vector3 At; public Quaternion Turn; }

        /// <summary>At the table. up: 0 to 1, on their toes and out over it; sway: how fast they walk round it, -1 to 1; look: which way, in their own space. What isn't holding anything hangs down, and swings as they walk. Arms get as long as it takes (LongL, LongR).</summary>
        public void Loom(float t, float up, float sway, Vector3 look, Handful left, Handful right, bool cross, bool glad)
        {
            PadShown = false; Angry = cross;
            Mouth = glad ? Mouth.Grin : cross ? Mouth.Grit : Mouth.Smile;
            Eyes = Blink(t);
            var a = Stand(t);
            float step = Mathf.Abs(sway) * Mathf.Abs(Mathf.Sin(t * 7f));
            a.Hips = new Vector3(a.Hips.x + sway * 0.02f, a.Hips.y - 0.06f * (1f - up) + 0.018f * step, -0.04f * up);
            a.HipsTurn = Q.Euler(3f + 11f * up, 0f, -3f * sway);
            Vector3 d = look.normalized;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, pitch = -Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg;
            a.ChestTurn = Q.Euler(9f + 20f * up + Mathf.Sin(t * 1.9f), Mathf.Clamp(yaw * 0.2f, -12f, 12f), -4f * sway);
            a.HeadTurn = Q.Euler(Mathf.Clamp(pitch, -20f, 68f), Mathf.Clamp(yaw, -75f, 75f), 0f);

            Vector3 neck = a.Hips + a.HipsTurn * new Vector3(0f, Frame.Waist, 0f);
            float swing = 0.09f * Mathf.Abs(sway) * Mathf.Sin(t * 7f);
            Vector3 left_ = neck + a.ChestTurn * new Vector3(-Frame.ShoulderOut, Frame.Shoulder, 0f), right_ = neck + a.ChestTurn * new Vector3(Frame.ShoulderOut, Frame.Shoulder, 0f);
            a.HandL = left_ + new Vector3(-0.09f, -0.32f, 0.04f + swing); a.HandR = right_ + new Vector3(0.09f, -0.32f, 0.04f - swing);
            a.HandTurnL = Q.Euler(-8f, 0f, -10f); a.HandTurnR = Q.Euler(-8f, 0f, 10f);
            LongL = Hold(left, left_, ref a.HandL, ref a.HandTurnL, ref a.ElbowL, new Vector3(-0.8f, -0.8f, -0.3f));
            LongR = Hold(right, right_, ref a.HandR, ref a.HandTurnR, ref a.ElbowR, new Vector3(0.8f, -0.8f, -0.3f));
            Solve(a);
        }

        /// <summary>From where a hand hangs to what it holds. How long the arm has to be for that, next to how long it is.</summary>
        static float Hold(in Handful g, Vector3 shoulder, ref Vector3 hand, ref Quaternion turn, ref Vector3 elbow, Vector3 out_)
        {
            if (g.Much <= 0f) return 1f;
            float k = Q.Ease(g.Much);
            hand = Vector3.Lerp(hand, g.At, k); turn = Q.Mix(turn, g.Turn, k); elbow = Vector3.Lerp(elbow, out_, k);
            return Mathf.Clamp((hand - shoulder).magnitude / ((Frame.Arm + Frame.Fore) * 0.96f), 1f, 2.2f);
        }

        /// <summary>
        /// On the table. steps: how far they've gone; pace: how fast; low: 1 on hands and knees; flat: 1 off their feet; dive: 1 in the air;
        /// reach: 1 with both hands on something in front; still: a figure like all the others.
        /// </summary>
        public void Scurry(float t, float steps, float pace, float low, float flat, float dive, float reach, bool still, Vector3 look)
        {
            PadShown = false; Angry = false;
            Mouth = flat > 0.5f || dive > 0.5f ? Mouth.Oh : pace > 2f ? Mouth.Grit : Mouth.Smile;
            Eyes = still || dive > 0.5f ? 1f : Blink(t);
            var a = still ? Stand(0f) : Walk(t, steps, Mathf.Min(pace, Guest.Speed * 1.3f));
            if (still) { a.HandL = new Vector3(-0.30f, 0.66f, 0.10f); a.HandR = new Vector3(0.30f, 0.66f, 0.10f); }
            a = Aim.Mix(a, Crawl(steps, Mathf.Clamp01(pace)), Q.Ease(low));
            a = Aim.Mix(a, Flat(t), Q.Ease(flat));
            a = Aim.Mix(a, Leap(), Q.Ease(dive));
            if (reach > 0f)
            {
                a.HandL = Vector3.Lerp(a.HandL, new Vector3(-0.09f + 0.02f * Mathf.Sin(t * 21f), 0.50f, 0.27f), reach);
                a.HandR = Vector3.Lerp(a.HandR, new Vector3(0.09f + 0.02f * Mathf.Sin(t * 23f), 0.52f, 0.27f), reach);
            }
            if (!still && flat < 0.5f && dive < 0.5f && look.sqrMagnitude > 0.01f)
            {
                Vector3 d = look.normalized;
                a.HeadTurn = Q.Mix(a.HeadTurn, Q.Euler(Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg, -55f, 35f), Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -60f, 60f), 0f), 0.8f);
            }
            Solve(a);
        }

        /// <summary>They made it.</summary>
        public void Triumph(float t)
        {
            PadShown = false; Angry = false; Mouth = Mouth.Grin; Eyes = 1f;
            Solve(Cheer(Stand(t), t, 1f));
        }

        /// <summary>Done to a crisp: they stand there stiff as a match, blink at it, and then keel over (whoever draws them turns them for that). over: seconds since.</summary>
        public void Toasted(float over)
        {
            PadShown = false; Angry = false; Mouth = Mouth.Oh;
            Eyes = over > 0.75f && over < 0.85f || over > 1.0f && over < 1.1f ? 0.1f : 1f;
            var a = Stand(0f);
            float shake = 0.012f * Mathf.Exp(-over * 2f) * Mathf.Sin(over * 60f);
            a.Hips = new Vector3(shake, a.Hips.y, 0f); a.HipsTurn = Quaternion.identity; a.ChestTurn = Q.Euler(-4f, 0f, 0f); a.HeadTurn = Q.Euler(-6f, 0f, 9f);
            a.HandL = new Vector3(-0.40f, 0.72f, 0.05f); a.HandR = new Vector3(0.40f, 0.72f, 0.05f); a.HandTurnL = Q.Euler(0f, 0f, -50f); a.HandTurnR = Q.Euler(0f, 0f, 50f);
            a.FootL = new Vector3(-0.15f, Frame.Ankle, 0f); a.FootR = new Vector3(0.15f, Frame.Ankle, 0f);
            Solve(a);
        }

        static float Blink(float t) => Mathf.Repeat(t, 3.7f) < 0.12f ? 0.1f : 1f;

        static Aim Crawl(float steps, float k)
        {
            var a = Stand(0f);
            float p = steps / 0.62f * 2f * Mathf.PI, on = 0.09f * k;
            a.Hips = new Vector3(0f, 0.31f, -0.16f); a.HipsTurn = Q.Euler(66f, 5f * k * Mathf.Sin(p), 0f);
            a.ChestTurn = Q.Euler(80f, -5f * k * Mathf.Sin(p), 0f); a.HeadTurn = Q.Euler(-8f, 0f, 0f);
            a.HandL = new Vector3(-0.17f, 0.05f + on * 0.6f * Mathf.Max(0f, Mathf.Cos(p)), 0.18f + on * Mathf.Sin(p)); a.HandR = new Vector3(0.17f, 0.05f + on * 0.6f * Mathf.Max(0f, -Mathf.Cos(p)), 0.18f - on * Mathf.Sin(p));
            a.HandTurnL = a.HandTurnR = Q.Euler(-80f, 0f, 0f);
            a.ElbowL = new Vector3(-1f, 0.2f, -0.4f); a.ElbowR = new Vector3(1f, 0.2f, -0.4f);
            a.FootL = new Vector3(-0.10f, 0.08f, -0.42f - on * Mathf.Sin(p)); a.FootR = new Vector3(0.10f, 0.08f, -0.42f + on * Mathf.Sin(p));
            a.FootTurnL = a.FootTurnR = Q.Euler(145f, 0f, 0f); // on their insteps
            a.KneeL = new Vector3(-0.2f, -1f, 0.6f); a.KneeR = new Vector3(0.2f, -1f, 0.6f);
            return a;
        }

        static Aim Flat(float t)
        {
            var a = Crawl(0f, 0f);
            a.Hips = new Vector3(0f, 0.12f, -0.18f); a.HipsTurn = Q.Euler(86f, 0f, 0f); a.ChestTurn = Q.Euler(88f, 0f, 3f * Mathf.Sin(t * 9f)); a.HeadTurn = Q.Euler(18f, 20f, 0f);
            a.HandL = new Vector3(-0.30f, 0.05f, 0.22f); a.HandR = new Vector3(0.28f, 0.05f, 0.26f);
            a.FootL = new Vector3(-0.12f, 0.09f, -0.715f); a.FootR = new Vector3(0.11f, 0.09f, -0.715f);
            return a;
        }

        static Aim Leap()
        {
            var a = Crawl(0f, 0f);
            a.Hips = new Vector3(0f, 0.34f, -0.10f); a.HipsTurn = Q.Euler(74f, 0f, 0f); a.ChestTurn = Q.Euler(70f, 0f, 0f); a.HeadTurn = Q.Euler(6f, 0f, 0f);
            a.HandL = new Vector3(-0.12f, 0.42f, 0.55f); a.HandR = new Vector3(0.12f, 0.44f, 0.55f);
            a.FootL = new Vector3(-0.08f, 0.36f, -0.62f); a.FootR = new Vector3(0.10f, 0.30f, -0.60f);
            return a;
        }
    }
}
