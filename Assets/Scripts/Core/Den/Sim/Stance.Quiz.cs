using UnityEngine;

namespace Den.Sim
{
    /// <summary>What somebody at a quiz desk is up to (see Quiz/QuizView.cs). They stand at the origin, and the button is in front of them.</summary>
    public struct Quizzer
    {
        /// <summary>Any clock, a little different for each.</summary>
        public float T;
        /// <summary>Where the top of the button is.</summary>
        public Vector3 Button;
        /// <summary>0 to 1 each. Hover: a hand over the button. Press: on it. Think: chin in hand. Point: at the other one.</summary>
        public float Hover, Press, Think, Point, Cheer, Sulk, Panic;
        /// <summary>-1: the other one is on their left.</summary>
        public float Side;
        public Vector3 Eyes;
        public Mouth Mouth;
        public bool Angry;
    }

    /// <summary>Somebody with a buzzer, on a trapdoor.</summary>
    public sealed partial class Stance
    {
        public void Take(in Quizzer q)
        {
            PadShown = false;
            Angry = q.Angry;
            Mouth = q.Mouth;
            LongL = LongR = 1f;
            float t = q.T, beat = Mathf.Sin(t * 6.5f), shiver = Mathf.Sin(t * 31f);
            var a = Stand(t);
            a.ChestTurn = Q.Euler(4f + Mathf.Sin(t * 1.9f), 0f, 0f);

            // The right hand waits over the button, and comes down on it with everything that's behind it.
            var ready = a;
            Vector3 finger = q.Button + new Vector3(0f, 0.035f + 0.10f * (1f - q.Press), -0.035f);
            ready.Hips += new Vector3(0f, -0.02f - 0.02f * q.Press, 0.02f); ready.ChestTurn = Q.Euler(12f + 10f * q.Press, -8f, 0f);
            ready.HandR = finger; ready.HandTurnR = Q.Euler(-84f + 8f * q.Press, -14f, 0f); ready.ElbowR = new Vector3(1f, 0.35f, -0.4f);
            ready.HandL = new Vector3(-0.235f, 0.62f, 0.06f); ready.ElbowL = new Vector3(-1f, 0.1f, -0.5f);
            a = Aim.Mix(a, ready, Mathf.Max(q.Hover, q.Press));

            var think = a;
            think.HandL = new Vector3(-0.045f, 0.885f, 0.135f); think.HandTurnL = Q.Euler(-150f, 30f, 0f); think.ElbowL = new Vector3(-0.6f, -1f, 0.3f);
            think.HandR = new Vector3(0.02f, 0.735f, 0.17f); think.HandTurnR = Q.Euler(0f, 0f, 95f) * Q.Euler(0f, -80f, 0f); think.ElbowR = new Vector3(1f, -0.4f, 0f);
            a = Aim.Mix(a, think, q.Think);

            // An arm straight out: you do it.
            var point = a;
            float side = q.Side < 0f ? -1f : 1f, jab = 0.02f * beat;
            Vector3 there = new Vector3((0.50f + jab) * side, 0.90f, 0.13f);
            point.ChestTurn = Q.Euler(0f, 30f * side, 0f);
            if (side < 0f) { point.HandL = there; point.HandTurnL = Q.Euler(0f, 0f, -92f); point.ElbowL = new Vector3(0f, -1f, -0.3f); point.HandR = new Vector3(0.17f, 0.665f, 0.02f); point.HandTurnR = Q.Euler(0f, -30f, -62f); point.ElbowR = new Vector3(1f, 0.1f, -0.35f); }
            else { point.HandR = there; point.HandTurnR = Q.Euler(0f, 0f, 92f); point.ElbowR = new Vector3(0f, -1f, -0.3f); point.HandL = new Vector3(-0.17f, 0.665f, 0.02f); point.HandTurnL = Q.Euler(0f, 30f, 62f); point.ElbowL = new Vector3(-1f, 0.1f, -0.35f); }
            a = Aim.Mix(a, point, q.Point);

            if (q.Sulk > 0f) a = Sulk(a, t, q.Sulk);
            if (q.Cheer > 0f)
            {
                a = Cheer(a, t, q.Cheer);
                float hop = Mathf.Abs(Mathf.Sin(t * 7f)) * 0.09f * q.Cheer;
                a.Hips.y += hop; a.HandL.y += hop; a.HandR.y += hop; a.FootL.y += hop; a.FootR.y += hop;
            }

            // Not much of a floor left.
            var panic = a;
            float run = t * 17f;
            panic.HandL = new Vector3(-0.36f, 0.95f + 0.13f * Mathf.Sin(run), 0.06f); panic.HandR = new Vector3(0.36f, 0.95f - 0.13f * Mathf.Sin(run), 0.06f);
            panic.HandTurnL = Q.Euler(0f, 0f, -110f); panic.HandTurnR = Q.Euler(0f, 0f, 110f); panic.ElbowL = new Vector3(-0.6f, -1f, 0f); panic.ElbowR = new Vector3(0.6f, -1f, 0f);
            panic.FootL = new Vector3(-0.10f, 0.12f + 0.06f * Mathf.Cos(run), 0.14f * Mathf.Sin(run)); panic.FootR = new Vector3(0.10f, 0.12f - 0.06f * Mathf.Cos(run), -0.14f * Mathf.Sin(run));
            a = Aim.Mix(a, panic, q.Panic);
            a.Hips.x += 0.002f * shiver * q.Panic;

            Vector3 waist = a.Hips + a.HipsTurn * new Vector3(0f, Frame.Waist, 0f), to = q.Eyes - (waist + a.ChestTurn * new Vector3(0f, Frame.Neck + 0.17f, 0f));
            float yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -72f, 72f), pitch = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -30f, 48f);
            a.HeadTurn = Q.Axis(yaw, 0f, 1f, 0f) * Q.Axis(pitch + 16f * q.Sulk - 4f * q.Think, 1f, 0f, 0f) * Q.Axis(9f * q.Think + 5f * beat * q.Cheer, 0f, 0f, 1f);

            float blink = Mathf.Repeat(t * 0.31f, 1f) * 3.2f;
            Eyes = blink < 0.13f && q.Panic < 0.5f ? 0.12f + 0.88f * Mathf.Abs(blink / 0.065f - 1f) : 1f;
            Solve(a);
        }
    }
}
