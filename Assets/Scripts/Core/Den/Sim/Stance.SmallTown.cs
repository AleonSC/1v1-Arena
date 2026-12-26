using UnityEngine;

namespace Den.Sim
{
    /// <summary>The kids at play in Small Town: one bends over the table, the other has shrunk and runs about on it.</summary>
    public sealed partial class Stance
    {
        /// <summary>At the table. lean: 0 to 1; sway: how fast they walk round it, -1 to 1; look: which way, in their own space. Their arms are the game's own.</summary>
        public void Loom(float t, float lean, float sway, Vector3 look, bool cross, bool glad)
        {
            PadShown = false; Angry = cross;
            Mouth = glad ? Mouth.Grin : cross ? Mouth.Grit : Mouth.Smile;
            Eyes = Blink(t);
            var a = Stand(t);
            float step = Mathf.Abs(sway) * Mathf.Abs(Mathf.Sin(t * 7f));
            a.Hips = new Vector3(a.Hips.x + sway * 0.02f, a.Hips.y - 0.10f * lean + 0.018f * step, -0.07f * lean);
            a.HipsTurn = Q.Euler(12f * lean, 0f, -3f * sway);
            Vector3 d = look.normalized;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, pitch = -Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg;
            a.ChestTurn = Q.Euler(4f + 30f * lean + Mathf.Sin(t * 1.9f), Mathf.Clamp(yaw * 0.35f, -20f, 20f), -4f * sway);
            a.HeadTurn = Q.Euler(Mathf.Clamp(pitch, -20f, 68f), Mathf.Clamp(yaw, -75f, 75f), 0f);
            Solve(a);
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

        /// <summary>As flat as a stamp, once the game has flattened them too.</summary>
        public void Squashed()
        {
            PadShown = false; Angry = false; Mouth = Mouth.Oh; Eyes = 1f;
            var a = Flat(0f);
            a.HandL = new Vector3(-0.36f, 0.05f, 0.34f); a.HandR = new Vector3(0.38f, 0.05f, 0.24f);
            a.FootL = new Vector3(-0.24f, 0.06f, -0.62f); a.FootR = new Vector3(0.22f, 0.06f, -0.60f);
            a.HeadTurn = Q.Euler(-10f, 24f, 0f);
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
