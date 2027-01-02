using UnityEngine;

namespace Den.Sim
{
    /// <summary>Somebody without any weight, as big as they are at home (see LooseEnds/EndsCrew.cs). Everything is in their own space: from between their feet, facing +z.</summary>
    public struct Floater
    {
        /// <summary>Any clock, a little different for each.</summary>
        public float T;
        /// <summary>0 to 1: knees up to the chest.</summary>
        public float Tuck;
        /// <summary>Which way the legs trail: x to their right, y ahead.</summary>
        public Vector2 Trail;
        /// <summary>What either hand is at, and how much it is.</summary>
        public Vector3 GoalL, GoalR;
        public float DoesL, DoesR;
        /// <summary>0 to 1: knocked silly.</summary>
        public float Silly;
        /// <summary>1: they've won. -1: they haven't.</summary>
        public float Mood;
        /// <summary>Where they look: degrees to the right, and down.</summary>
        public float LookYaw, LookPitch;
        /// <summary>Teeth together, for hard work.</summary>
        public bool Strains;
    }

    /// <summary>Floating about: Loose Ends' way to use the same bodies.</summary>
    public sealed partial class Stance
    {
        /// <summary>From between the feet to between the eyes, on somebody who floats there.</summary>
        public static readonly Vector3 FloatingEye = new Vector3(0f, 1.15f, 0.09f);

        /// <summary>A hand's goal, and an arm long enough for it: up to twice its own length.</summary>
        static Vector3 Grasp(Vector3 rest, Vector3 goal, float does, float side, out float longer)
        {
            var shoulder = new Vector3(side * Frame.ShoulderOut, 0.93f, 0.02f);
            Vector3 at = Vector3.Lerp(rest, goal, Q.Ease(does));
            longer = Mathf.Clamp((at - shoulder).magnitude / ((Frame.Arm + Frame.Fore) * 0.97f), 1f, 2f);
            return at;
        }

        public void Take(in Floater f)
        {
            PadShown = false;
            float t = f.T, slow = Mathf.Sin(t * 0.9f), other = Mathf.Sin(t * 0.73f + 1.3f), fast = Mathf.Sin(t * 8f), mad = Mathf.Sin(t * 6.7f + 1f);
            Angry = f.Strains || f.Mood < 0f;
            Mouth = f.Silly > 0.1f ? Mouth.Oh : f.Mood > 0f ? Mouth.Grin : f.Mood < 0f || f.Strains ? Mouth.Grit : Mouth.Smile;
            var a = Stand(t);
            // Without weight, knees and elbows bend by themselves, and arms float up in front
            a.Hips = new Vector3(0f, 0.60f, 0f); a.HipsTurn = Q.Euler(-4f + 2f * slow, 0f, 2f * other); a.ChestTurn = Q.Euler(6f + 2f * slow, 3f * other, 0f);
            a.HandL = new Vector3(-0.27f + 0.02f * other, 0.80f + 0.03f * slow, 0.20f); a.HandR = new Vector3(0.27f + 0.02f * slow, 0.78f + 0.03f * other, 0.21f);
            a.HandTurnL = Q.Euler(-58f, 20f, -12f); a.HandTurnR = Q.Euler(-58f, -20f, 12f); a.ElbowL = new Vector3(-1f, -0.5f, -0.4f); a.ElbowR = new Vector3(1f, -0.5f, -0.4f);
            Vector3 trail = new Vector3(f.Trail.x * 0.16f, 0f, f.Trail.y * 0.22f - 0.10f);
            a.FootL = new Vector3(-0.11f, 0.16f + 0.02f * slow, 0.02f * other) + trail; a.FootR = new Vector3(0.11f, 0.13f + 0.02f * other, -0.05f + 0.02f * slow) + trail;
            a.FootTurnL = Q.Euler(32f + 6f * slow, -8f, 0f); a.FootTurnR = Q.Euler(38f + 6f * other, 8f, 0f);
            a.KneeL = new Vector3(-0.35f, 0f, 1f); a.KneeR = new Vector3(0.35f, 0f, 1f);

            if (f.Tuck > 0f)
            {
                var ball = a;
                ball.Hips = new Vector3(0f, 0.62f, -0.03f); ball.HipsTurn = Q.Euler(-16f, 0f, 0f);
                ball.FootL = new Vector3(-0.10f, 0.42f, 0.02f); ball.FootR = new Vector3(0.10f, 0.40f, -0.01f);
                ball.FootTurnL = Q.Euler(18f, -6f, 0f); ball.FootTurnR = Q.Euler(20f, 6f, 0f);
                a = Aim.Swing(a, ball, Q.Ease(f.Tuck));
            }
            if (f.Mood > 0f)
            {
                // Both fists up, and the legs run on the spot
                var joy = a;
                joy.HandL = new Vector3(-0.24f, 1.27f + 0.05f * fast, 0.10f); joy.HandR = new Vector3(0.24f, 1.27f - 0.05f * fast, 0.10f);
                joy.HandTurnL = Q.Euler(0f, 30f, -168f); joy.HandTurnR = Q.Euler(0f, -30f, 168f); joy.ElbowL = new Vector3(-1f, 0f, 0.2f); joy.ElbowR = new Vector3(1f, 0f, 0.2f);
                joy.FootL = new Vector3(-0.10f, 0.20f + 0.05f * fast, 0.02f + 0.08f * mad); joy.FootR = new Vector3(0.10f, 0.20f - 0.05f * fast, 0.02f - 0.08f * mad);
                a = Aim.Swing(a, joy, f.Mood);
            }
            else if (f.Mood < 0f)
            {
                var sad = a;
                sad.HandL = new Vector3(-0.13f, 1.10f, 0.17f); sad.HandR = new Vector3(0.13f, 1.10f, 0.17f); // hands to their face
                sad.HandTurnL = Q.Euler(-140f, 30f, 0f); sad.HandTurnR = Q.Euler(-140f, -30f, 0f); sad.ChestTurn = Q.Euler(18f, 0f, 3f * slow);
                a = Aim.Swing(a, sad, -f.Mood);
            }
            LongL = LongR = 1f;
            if (f.Mood == 0f)
            {
                a.HandL = Grasp(a.HandL, f.GoalL, f.DoesL, -1f, out float l); a.HandR = Grasp(a.HandR, f.GoalR, f.DoesR, 1f, out float r);
                LongL = l; LongR = r;
                a.HandTurnL = Q.Mix(a.HandTurnL, Q.Euler(-82f, 26f, 0f), f.DoesL); a.HandTurnR = Q.Mix(a.HandTurnR, Q.Euler(-82f, -26f, 0f), f.DoesR);
            }
            if (f.Silly > 0f)
            {
                var wild = a;
                wild.HandL = new Vector3(-0.32f, 0.98f + 0.10f * fast, 0.10f + 0.10f * mad); wild.HandR = new Vector3(0.32f, 0.96f - 0.10f * mad, 0.10f - 0.10f * fast);
                wild.FootL = new Vector3(-0.16f, 0.20f + 0.05f * mad, 0.14f * fast); wild.FootR = new Vector3(0.16f, 0.20f - 0.05f * fast, -0.14f * mad);
                wild.ChestTurn = Q.Euler(8f * mad, 14f * fast, 8f * fast);
                a = Aim.Swing(a, wild, f.Silly);
            }

            float yaw = Mathf.Clamp(f.LookYaw, -65f, 65f), pitch = Mathf.Clamp(f.LookPitch, -55f, 55f);
            if (f.Mood < 0f) { yaw = 16f * Mathf.Sin(t * 4f) * -f.Mood; pitch = 20f; }
            a.HeadTurn = Q.Axis(yaw, 0f, 1f, 0f) * Q.Axis(pitch, 1f, 0f, 0f) * Q.Axis(18f * f.Silly * mad, 0f, 0f, 1f);
            float blink = Mathf.Repeat(t * 0.31f, 1f) * 3.2f;
            Eyes = blink < 0.13f ? 0.12f + 0.88f * Mathf.Abs(blink / 0.065f - 1f) : 1f;
            Solve(a);
        }
    }
}
