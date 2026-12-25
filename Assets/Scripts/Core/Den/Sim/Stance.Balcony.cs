using UnityEngine;

namespace Den.Sim
{
    /// <summary>What a player does up on the balcony in Updraft. Everything from 0 to 1 is how far they are in it.</summary>
    public struct Balcony
    {
        /// <summary>Holding a paper plane up in front of them, and how busy the fingers are.</summary>
        public float Folds, Busy;
        /// <summary>The plane is up beside the head, ready to go: which way (degrees, right and up), and how far back the arm is.</summary>
        public float Aims, Yaw, Pitch, Back;
        /// <summary>Seconds since it left the hand; below 0: it hasn't.</summary>
        public float Gone;
        /// <summary>1: arms up. -1: it went badly.</summary>
        public float Mood;
        /// <summary>What they look at, from their head, in their own space. Zero: straight on.</summary>
        public Vector3 Eyes;
    }

    public sealed partial class Stance
    {
        public void Take(float t, in Balcony b)
        {
            PadShown = Angry = false;
            Eyes = 1f;
            Mouth = Mouth.Smile;
            var a = Stand(t);
            if (b.Folds > 0f)
            {
                // Both hands on it, at the height of the chest, turning it over a little.
                float fuss = Mathf.Sin(t * 9f) * b.Busy, look = Mathf.Sin(t * 0.8f);
                var f = Stand(t);
                f.HandL = new Vector3(-0.105f, 0.805f + 0.008f * fuss, 0.285f); f.HandR = new Vector3(0.105f, 0.805f - 0.008f * fuss, 0.285f);
                f.HandTurnL = Q.Euler(-86f, 34f, 0f); f.HandTurnR = Q.Euler(-86f, -34f, 0f);
                f.ElbowL = new Vector3(-1f, -0.6f, -0.2f); f.ElbowR = new Vector3(1f, -0.6f, -0.2f);
                f.ChestTurn = Q.Euler(5f, look * 3f, 0f); f.HeadTurn = Q.Euler(17f, look * 4f, look * 3f);
                a = Aim.Mix(a, f, Q.Ease(b.Folds));
            }
            if (b.Aims > 0f || b.Gone >= 0f)
            {
                float back = Q.Ease(b.Back), out_ = b.Gone < 0f ? 0f : Q.Ease(b.Gone / 0.13f), settle = b.Gone < 0f ? 0f : Q.Ease(0.35f, 0.95f, b.Gone);
                var w = Stand(t);
                // The left foot is in front, the weight goes back and then over it.
                w.FootL = new Vector3(-0.10f, Frame.Ankle, 0.14f); w.FootR = new Vector3(0.12f, Frame.Ankle + 0.03f * out_, -0.13f); w.FootTurnL = Q.Euler(0f, -6f, 0f); w.FootTurnR = Q.Euler(24f * out_, 24f, 0f);
                w.Hips = new Vector3(0f, 0.565f, -0.045f * back + 0.075f * out_);
                float twist = 12f + 26f * back - 50f * out_;
                w.HipsTurn = Q.Euler(-3f * back + 9f * out_, twist * 0.55f, 0f);
                w.ChestTurn = Q.Euler(-6f * back + 17f * out_ - b.Pitch * 0.25f, twist, 3f * back);
                w.HeadTurn = Q.Euler(-b.Pitch * 0.4f, 0f, -4f * (1f - out_));
                float up = b.Pitch * 0.004f;
                Vector3 ready = new Vector3(0.245f, 1.06f + up * 0.4f, 0.10f), drawn = new Vector3(0.285f, 1.035f - up * 0.6f, -0.10f), gone = new Vector3(0.10f, 1.02f + up, 0.36f);
                w.HandR = Vector3.Lerp(Vector3.Lerp(ready, drawn, back), gone, out_);
                w.HandTurnR = Q.Mix(Q.Euler(-150f - 12f * back, -18f, 0f), Q.Euler(-72f, -10f, 0f), out_);
                w.ElbowR = new Vector3(1f, -0.35f, -0.35f);
                w.HandL = Vector3.Lerp(new Vector3(-0.175f, 0.83f, 0.27f), new Vector3(-0.25f, 0.70f, -0.06f), out_);
                w.HandTurnL = Q.Mix(Q.Euler(-80f, 10f, 0f), Q.Euler(-30f, 10f, 0f), out_); w.ElbowL = new Vector3(-1f, -0.7f, -0.2f);
                Mouth = b.Back > 0.25f && b.Gone < 0f ? Mouth.Grit : b.Gone >= 0f && b.Gone < 0.7f ? Mouth.Oh : Mouth.Smile;
                a = Aim.Mix(a, w, b.Gone < 0f ? Q.Ease(b.Aims) : 1f - settle);
                if (settle > 0f)
                {
                    // Both hands on the rail, leaning out to see where it goes.
                    var s = Stand(t);
                    float lean = Mathf.Sin(t * 1.1f);
                    s.Hips = new Vector3(0.01f * lean, 0.575f, 0.02f); s.HipsTurn = Q.Euler(8f, 0f, 0f); s.ChestTurn = Q.Euler(13f + lean, 0f, lean);
                    s.HandL = new Vector3(-0.24f, 0.80f, 0.30f); s.HandR = new Vector3(0.24f, 0.80f, 0.30f); s.HandTurnL = Q.Euler(-80f, 12f, 0f); s.HandTurnR = Q.Euler(-80f, -12f, 0f);
                    s.ElbowL = new Vector3(-1f, -0.1f, -0.6f); s.ElbowR = new Vector3(1f, -0.1f, -0.6f);
                    a = Aim.Mix(a, s, settle);
                }
            }
            if (b.Eyes.sqrMagnitude > 1e-4f)
            {
                float yaw = Mathf.Clamp(Mathf.Atan2(b.Eyes.x, b.Eyes.z) * Mathf.Rad2Deg, -62f, 62f), pitch = Mathf.Clamp(-Mathf.Atan2(b.Eyes.y, new Vector2(b.Eyes.x, b.Eyes.z).magnitude) * Mathf.Rad2Deg, -30f, 38f);
                float k = b.Gone < 0f ? 0.5f : Q.Ease(0.2f, 0.6f, b.Gone);
                a.HeadTurn = Q.Mix(a.HeadTurn, Q.Axis(yaw, 0f, 1f, 0f) * Q.Axis(pitch, 1f, 0f, 0f), k);
            }
            if (b.Mood > 0f) { a = Cheer(a, t, Q.Ease(b.Mood)); Mouth = Mouth.Grin; }
            else if (b.Mood < 0f) { a = Sulk(a, t, Q.Ease(-b.Mood)); Mouth = Mouth.Oh; }
            float blink = Mathf.Repeat(t, 3.7f);
            if (blink < 0.12f) Eyes = Mathf.Abs(blink - 0.06f) / 0.06f;
            Solve(a);
        }
    }
}
