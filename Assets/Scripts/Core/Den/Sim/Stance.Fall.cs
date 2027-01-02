using UnityEngine;

namespace Den.Sim
{
    /// <summary>What somebody without a floor is up to (see GoldenParachute/ChuteView.cs).</summary>
    public struct Faller
    {
        public enum Way { Spread, Lunge, Roll, Tumble, Tug, Hang, Stuck, Stand }
        /// <summary>Any clock, a little different for each.</summary>
        public float T;
        public Way Now;
        /// <summary>How long they've been at it, and how long it takes.</summary>
        public float Since, Whole;
        /// <summary>0: spread out. 1: head first.</summary>
        public float Dive;
        /// <summary>Which way they steer: x to their right, y ahead.</summary>
        public Vector2 Lean;
        /// <summary>1 when they've just tugged, and back to 0.</summary>
        public float Pull;
        /// <summary>0 to 1: arms out for something in front of them.</summary>
        public float Reach;
        /// <summary>1: still as straight up as they stood. 0: they lie on the wind.</summary>
        public float Straight;
        /// <summary>What they look at, from the middle of their body, in the world but for their heading: z is where they're going.</summary>
        public Vector3 Eyes;
        public Mouth Mouth;
        public bool Angry;

        const float Upright = 0.6f; // where the hips are, on whoever stands

        /// <summary>How they lie in the air, but for their heading.</summary>
        public Quaternion Turn()
        {
            float wave = Mathf.Sin(T * 2.3f) * 3f, roll = -Lean.x * 24f + Mathf.Sin(T * 1.7f) * 3f;
            switch (Now)
            {
                case Way.Tug: return Q.Euler(34f + wave - 9f * Pull, 0f, Mathf.Sin(T * 5.1f) * 5f);
                case Way.Hang: return Q.Euler(-4f + wave, 0f, Mathf.Sin(T * 1.3f) * 7f);
                case Way.Stuck: return Q.Euler(172f, 0f, 6f);
                case Way.Stand: return Quaternion.identity;
                case Way.Lunge: return Q.Euler(96f, 0f, roll);
            }
            var lies = Q.Euler(Mathf.Lerp(82f + Lean.y * 10f, 158f, Q.Ease(Dive)) * (1f - Straight) + wave, 0f, 0f);
            float k = Whole > 0f ? Mathf.Clamp01(Since / Whole) : 0f;
            // Round the way they're going...
            if (Now == Way.Roll) roll += 360f * (1f - (1f - k) * (1f - k)) * (Lean.x > 0f ? -1f : 1f);
            // ...or head over heels, and slower and slower.
            if (Now == Way.Tumble && Whole > 0.5f) { float spin = 720f * (1f - (1f - k) * (1f - k)); return Q.Axis(spin, 0.86f, 0.2f, 0.47f) * lies; }
            return Q.Axis(roll, 0f, 0f, 1f) * lies;
        }

        /// <summary>From the middle of the body to the spot between the feet.</summary>
        public static Vector3 Root(Quaternion turn) => turn * new Vector3(0f, -Upright, 0f);
    }

    /// <summary>Somebody falling out of the sky.</summary>
    public sealed partial class Stance
    {
        public void Take(in Faller f)
        {
            PadShown = false;
            Angry = f.Angry;
            Mouth = f.Mouth;
            LongL = LongR = 1f;
            float t = f.T, fast = Mathf.Sin(t * 23f), slow = Mathf.Sin(t * 9f), other = Mathf.Sin(t * 19f + 1f);
            var a = Stand(t);
            if (f.Now != Faller.Way.Stand)
            {
                // On their belly on the wind: arched, arms and legs wide and up, everything flutters.
                var spread = a;
                spread.Hips = new Vector3(0f, 0.6f, 0.05f); spread.HipsTurn = Q.Euler(-6f, 0f, 0f); spread.ChestTurn = Q.Euler(-16f, -f.Lean.x * 12f, 0f);
                spread.HandL = new Vector3(-0.37f, 1.03f + 0.012f * fast + 0.05f * f.Lean.x, -0.09f + 0.02f * slow); spread.HandR = new Vector3(0.37f, 1.03f + 0.012f * other - 0.05f * f.Lean.x, -0.09f - 0.02f * slow);
                spread.HandTurnL = Q.Euler(-12f, 0f, -150f + 5f * fast); spread.HandTurnR = Q.Euler(-12f, 0f, 150f - 5f * other);
                spread.ElbowL = new Vector3(-1f, -0.6f, 0f); spread.ElbowR = new Vector3(1f, -0.6f, 0f);
                spread.FootL = new Vector3(-0.23f, 0.20f + 0.012f * other, -0.17f + 0.02f * slow); spread.FootR = new Vector3(0.23f, 0.20f + 0.012f * fast, -0.17f - 0.02f * slow);
                spread.FootTurnL = Q.Euler(62f, -14f, 0f); spread.FootTurnR = Q.Euler(62f, 14f, 0f);
                spread.KneeL = new Vector3(-0.5f, -0.4f, 1f); spread.KneeR = new Vector3(0.5f, -0.4f, 1f);
                // Head first: arms back along the body, legs straight.
                var dive = spread;
                dive.HipsTurn = Quaternion.identity; dive.ChestTurn = Q.Euler(4f, 0f, 0f);
                dive.HandL = new Vector3(-0.27f, 0.565f + 0.006f * fast, -0.09f); dive.HandR = new Vector3(0.27f, 0.565f + 0.006f * other, -0.09f);
                dive.HandTurnL = Q.Euler(14f, 30f, -14f); dive.HandTurnR = Q.Euler(14f, -30f, 14f); dive.ElbowL = new Vector3(-0.7f, 0f, -1f); dive.ElbowR = new Vector3(0.7f, 0f, -1f);
                dive.FootL = new Vector3(-0.075f, 0.075f, -0.05f + 0.02f * slow); dive.FootR = new Vector3(0.075f, 0.075f, -0.05f - 0.02f * slow);
                dive.FootTurnL = Q.Euler(58f, -4f, 0f); dive.FootTurnR = Q.Euler(58f, 4f, 0f); dive.KneeL = new Vector3(-0.1f, 0f, 1f); dive.KneeR = new Vector3(0.1f, 0f, 1f);
                a = Aim.Swing(spread, dive, Q.Ease(f.Dive));

                // Both arms out in front, which is over the head for somebody who lies there.
                var grab = a;
                grab.HandL = new Vector3(-0.13f, 1.25f, 0.12f); grab.HandR = new Vector3(0.13f, 1.25f, 0.12f);
                grab.HandTurnL = Q.Euler(-150f, 20f, 0f); grab.HandTurnR = Q.Euler(-150f, -20f, 0f); grab.ElbowL = new Vector3(-1f, 0f, 0.2f); grab.ElbowR = new Vector3(1f, 0f, 0.2f);
                float reach = f.Now == Faller.Way.Lunge ? Q.Ease(0f, 0.10f, f.Since) : f.Reach * (1f - f.Dive * 0.4f);
                a = Aim.Swing(a, grab, reach);

                switch (f.Now)
                {
                    case Faller.Way.Roll:
                    {
                        float tuck = Mathf.Sin(Mathf.Clamp01(f.Since / Mathf.Max(0.01f, f.Whole)) * Mathf.PI);
                        var ball = a;
                        ball.HandL = new Vector3(-0.10f, 0.80f, 0.22f); ball.HandR = new Vector3(0.10f, 0.77f, 0.24f);
                        ball.FootL = new Vector3(-0.09f, 0.33f, -0.08f); ball.FootR = new Vector3(0.09f, 0.33f, -0.08f); ball.KneeL = new Vector3(-0.2f, 0.3f, 1f); ball.KneeR = new Vector3(0.2f, 0.3f, 1f);
                        a = Aim.Swing(a, ball, tuck);
                        break;
                    }
                    case Faller.Way.Tumble:
                    {
                        // Arms and legs wherever they like.
                        var wild = a;
                        wild.HandL = new Vector3(-0.32f + 0.08f * fast, 1.0f + 0.16f * slow, 0.12f + 0.16f * other); wild.HandR = new Vector3(0.32f + 0.08f * other, 0.98f - 0.17f * slow, 0.12f - 0.16f * fast);
                        wild.FootL = new Vector3(-0.17f, 0.17f + 0.08f * slow, 0.10f + 0.20f * slow); wild.FootR = new Vector3(0.17f, 0.17f - 0.08f * slow, 0.10f - 0.20f * slow);
                        wild.ChestTurn = Q.Euler(6f * slow, 12f * other, 9f * slow);
                        a = Aim.Swing(a, wild, f.Whole > 0f ? 1f - Q.Ease(0.75f, 1f, f.Since / f.Whole) : 1f);
                        break;
                    }
                    case Faller.Way.Tug:
                    {
                        // Leaning back from what both have hold of, feet kicking.
                        float back = 0.05f * f.Pull;
                        a.HipsTurn = Q.Euler(4f, 0f, 0f); a.ChestTurn = Q.Euler(6f - 16f * f.Pull, 10f * slow, 0f);
                        a.HandL = new Vector3(-0.12f, 0.80f + back, 0.40f - back); a.HandR = new Vector3(0.12f, 0.80f + back, 0.40f - back);
                        a.HandTurnL = Q.Euler(-86f, 0f, 14f); a.HandTurnR = Q.Euler(-86f, 0f, -14f); a.ElbowL = new Vector3(-1f, -0.8f, 0f); a.ElbowR = new Vector3(1f, -0.8f, 0f);
                        a.FootL = new Vector3(-0.15f, 0.17f + 0.05f * slow, -0.16f + 0.09f * slow); a.FootR = new Vector3(0.15f, 0.17f - 0.05f * slow, -0.16f - 0.09f * slow);
                        break;
                    }
                    case Faller.Way.Hang:
                    {
                        float swing = Mathf.Sin(t * 1.3f + 0.6f), wave = Q.Ease(0.9f, 1.3f, f.Since);
                        a.Hips = new Vector3(0f, 0.6f, 0f); a.HipsTurn = Q.Euler(-4f, 0f, 0f); a.ChestTurn = Q.Euler(2f, 0f, 0f);
                        LongL = LongR = Overhead;
                        a.HandL = new Vector3(-0.255f, 1.30f, 0.03f); a.HandR = new Vector3(0.255f, 1.30f, 0.03f);
                        a.HandTurnL = Q.Euler(0f, 90f, -172f); a.HandTurnR = Q.Euler(0f, -90f, 172f); a.ElbowL = new Vector3(-1f, 0f, -0.2f); a.ElbowR = new Vector3(1f, 0f, -0.2f);
                        a.FootL = new Vector3(-0.09f, 0.09f, 0.06f + 0.05f * swing); a.FootR = new Vector3(0.09f, 0.11f, 0.10f - 0.05f * swing);
                        a.FootTurnL = Q.Euler(24f, -8f, 0f); a.FootTurnR = Q.Euler(20f, 8f, 0f); a.KneeL = new Vector3(-0.1f, 0f, 1f); a.KneeR = new Vector3(0.1f, 0f, 1f);
                        // One hand for whoever is still falling.
                        a.HandR = Vector3.Lerp(a.HandR, new Vector3(0.40f + 0.05f * Mathf.Sin(t * 11f), 1.05f, 0.12f), wave); a.HandTurnR = Q.Mix(a.HandTurnR, Q.Euler(0f, 0f, 170f - 22f * Mathf.Sin(t * 11f)), wave); a.ElbowR = Vector3.Lerp(a.ElbowR, new Vector3(1f, -0.9f, 0f), wave); LongR = Mathf.Lerp(LongR, 1f, wave);
                        break;
                    }
                    case Faller.Way.Stuck:
                    {
                        // Head down in the hay. Only the legs have any room, and they run.
                        a.HipsTurn = Quaternion.identity; a.ChestTurn = Quaternion.identity;
                        a.HandL = new Vector3(-0.2f, 0.9f, 0.05f); a.HandR = new Vector3(0.2f, 0.9f, 0.05f);
                        float run = t * 13f;
                        a.FootL = new Vector3(-0.10f, 0.17f + 0.07f * Mathf.Cos(run), 0.05f + 0.17f * Mathf.Sin(run)); a.FootR = new Vector3(0.10f, 0.17f - 0.07f * Mathf.Cos(run), 0.05f - 0.17f * Mathf.Sin(run));
                        a.FootTurnL = Q.Euler(30f + 20f * Mathf.Sin(run), -8f, 0f); a.FootTurnR = Q.Euler(30f - 20f * Mathf.Sin(run), 8f, 0f); a.KneeL = new Vector3(-0.1f, 0f, 1f); a.KneeR = new Vector3(0.1f, 0f, 1f);
                        break;
                    }
                }
            }
            else
            {
                // At the edge of the ramp, knees bent, elbows out.
                a.Hips = new Vector3(0f, 0.545f, -0.03f); a.HipsTurn = Q.Euler(12f, 0f, 0f); a.ChestTurn = Q.Euler(20f, 0f, 0f);
                a.HandL = new Vector3(-0.27f, 0.62f + 0.01f * slow, 0.06f); a.HandR = new Vector3(0.27f, 0.62f - 0.01f * slow, 0.06f); a.ElbowL = new Vector3(-1f, 0f, -0.7f); a.ElbowR = new Vector3(1f, 0f, -0.7f);
                a.FootL = new Vector3(-0.13f, Frame.Ankle, 0.05f); a.FootR = new Vector3(0.13f, Frame.Ankle, -0.10f);
            }

            // The head turns to what they look at, as far as a neck lets it.
            Vector3 eyes = Quaternion.Inverse(f.Turn()) * f.Eyes;
            float yaw = Mathf.Clamp(Mathf.Atan2(eyes.x, Mathf.Max(eyes.z, 0.2f * eyes.magnitude)) * Mathf.Rad2Deg, -55f, 55f), pitch = Mathf.Clamp(-Mathf.Atan2(eyes.y, new Vector2(eyes.x, eyes.z).magnitude) * Mathf.Rad2Deg, -62f, 30f);
            if (f.Now == Faller.Way.Stuck) yaw = pitch = 0f;
            a.HeadTurn = Q.Axis(yaw, 0f, 1f, 0f) * Q.Axis(pitch, 1f, 0f, 0f) * Q.Axis(3f * slow, 0f, 0f, 1f);
            float blink = Mathf.Repeat(t * 0.31f, 1f) * 3.2f;
            Eyes = blink < 0.13f ? 0.12f + 0.88f * Mathf.Abs(blink / 0.065f - 1f) : 1f;
            Solve(a);
        }
    }
}
