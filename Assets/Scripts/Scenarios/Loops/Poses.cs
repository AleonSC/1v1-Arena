using Loops.Sim;
using UnityEngine;

namespace Loops
{
    /// <summary>One moment of somebody, as it was played: all that is needed to draw them. The film that runs backwards is made of these.</summary>
    public struct Moment
    {
        public bool Here;
        public Vector2 At;
        public float Yaw;
        public Act Act;
        public int Station, Slot;
        /// <summary>Seconds they've been at it.</summary>
        public float Since;
        /// <summary>Where they were when they began, and which way they went.</summary>
        public Vector2 Began, Way;
        /// <summary>How far they have run in all: legs go by this, so they run backwards too.</summary>
        public float Run;

        public static Moment Mix(in Moment a, in Moment b, float t)
        {
            var m = t < 0.5f ? a : b;
            if (!a.Here || !b.Here || (b.At - a.At).sqrMagnitude > 4f) return m;
            m.At = Vector2.Lerp(a.At, b.At, t);
            m.Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, t);
            m.Run = Mathf.Lerp(a.Run, b.Run, t);
            if (a.Act == b.Act) m.Since = Mathf.Lerp(a.Since, b.Since, t);
            return m;
        }
    }

    /// <summary>All the ways to stand, run, hold and fall over.</summary>
    public static class Poses
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static readonly Shape Stand = new Shape { Spine = V(0f, 1f, 0.03f), Head = V(0f, 1f, 0.02f), ArmL = V(0.26f, -1f, -0.04f), ForeL = V(0.14f, -1f, 0.24f), ArmR = V(0.26f, -1f, -0.04f), ForeR = V(0.14f, -1f, 0.24f), ThighL = V(0.13f, -1f, 0.05f), ShinL = V(0.05f, -1f, -0.05f), ThighR = V(0.13f, -1f, 0.02f), ShinR = V(0.05f, -1f, -0.06f) };
        /// <summary>Hands on the lever, leaning back from it.</summary>
        public static readonly Shape Lever = new Shape { Spine = V(0f, 1f, -0.24f), Head = V(0f, 1f, 0.10f), ArmL = V(0.2f, -0.3f, 1f), ForeL = V(-0.1f, 0.1f, 1f), ArmR = V(0.2f, -0.3f, 1f), ForeR = V(-0.1f, 0.1f, 1f), ThighL = V(0.24f, -1f, 0.62f), ShinL = V(0.05f, -1f, -0.10f), ThighR = V(0.22f, -1f, 0.10f), ShinR = V(0.08f, -1f, -0.42f) };
        public static readonly Shape Squat = new Shape { Spine = V(0f, 1f, 0.52f), Head = V(0f, 1f, -0.1f), ArmL = V(0.18f, -1f, 0.45f), ForeL = V(0.02f, -1f, 0.30f), ArmR = V(0.18f, -1f, 0.45f), ForeR = V(0.02f, -1f, 0.30f), ThighL = V(0.55f, -0.40f, 0.85f), ShinL = V(0f, -1f, -0.38f), ThighR = V(0.55f, -0.40f, 0.85f), ShinR = V(0f, -1f, -0.38f) };
        public static readonly Shape Press = new Shape { Spine = V(0f, 1f, -0.05f), Head = V(0f, 1f, -0.30f), ArmL = V(0.42f, 1f, 0.22f), ForeL = V(-0.05f, 1f, 0.14f), ArmR = V(0.42f, 1f, 0.22f), ForeR = V(-0.05f, 1f, 0.14f), ThighL = V(0.30f, -1f, 0.16f), ShinL = V(0.12f, -1f, -0.10f), ThighR = V(0.30f, -1f, 0.02f), ShinR = V(0.12f, -1f, -0.18f) };
        public static readonly Shape Crank = new Shape { Spine = V(0f, 1f, 0.12f), Head = V(0f, 1f, 0.05f), ArmL = V(0.3f, -0.5f, 0.8f), ForeL = V(-0.1f, 0f, 1f), ArmR = V(0.3f, -0.5f, 0.8f), ForeR = V(-0.1f, 0f, 1f), ThighL = V(0.26f, -1f, 0.42f), ShinL = V(0.08f, -1f, -0.18f), ThighR = V(0.26f, -1f, -0.14f), ShinR = V(0.10f, -1f, -0.46f) };
        public static readonly Shape Wound = new Shape { Spine = V(0f, 1f, 0.05f), Head = V(0f, 1f, 0.12f), Twist = 24f, ArmL = V(0.6f, -0.6f, -0.3f), ForeL = V(0.0f, 0.3f, 1f), ArmR = V(0.6f, -0.6f, -0.3f), ForeR = V(0.0f, 0.3f, 1f), ThighL = V(0.14f, -1f, 0.70f), ShinL = V(0f, -1f, -0.35f), ThighR = V(0.14f, -1f, -0.30f), ShinR = V(0f, -1f, -0.70f) };
        public static readonly Shape Shove = new Shape { Spine = V(0f, 1f, 0.56f), Head = V(0f, 1f, 0.18f), ArmL = V(0.22f, 0.02f, 1f), ForeL = V(-0.04f, 0.10f, 1f), ArmR = V(0.22f, 0.02f, 1f), ForeR = V(-0.04f, 0.10f, 1f), ThighL = V(0.12f, -0.75f, 1f), ShinL = V(0f, -1f, -0.12f), ThighR = V(0.14f, -1f, -0.80f), ShinR = V(0f, -0.75f, -1f) };
        /// <summary>In the air, hands and feet left behind.</summary>
        public static readonly Shape Flung = new Shape { Spine = V(0f, 1f, -0.30f), Head = V(0f, 1f, 0.45f), Lift = 0.24f, ArmL = V(0.55f, 0.25f, 1f), ForeL = V(0.1f, 0.35f, 1f), ArmR = V(0.45f, 0.45f, 1f), ForeR = V(0.2f, 0.1f, 1f), ThighL = V(0.25f, -0.35f, 1f), ShinL = V(0.05f, -0.55f, 1f), ThighR = V(0.3f, -0.75f, 1f), ShinR = V(0.1f, -0.9f, 0.6f) };
        /// <summary>Flat out. It is turned over by whoever uses it.</summary>
        public static readonly Shape Lying = new Shape { Spine = V(0f, 1f, 0f), Head = V(0.1f, 1f, 0.05f), Flat = 1f, ArmL = V(1f, 0.45f, -0.05f), ForeL = V(0.6f, 1f, 0.05f), ArmR = V(1f, -0.35f, -0.05f), ForeR = V(0.8f, -0.7f, 0.10f), ThighL = V(0.32f, -1f, 0.08f), ShinL = V(0.12f, -1f, 0f), ThighR = V(0.42f, -1f, 0.42f), ShinR = V(0.10f, -1f, -0.40f) };
        public static readonly Shape Sit = new Shape { Spine = V(0f, 1f, 0.12f), Head = V(0f, 1f, 0.28f), ArmL = V(0.34f, -1f, -0.35f), ForeL = V(0.05f, -1f, 0.2f), ArmR = V(0.34f, -1f, -0.35f), ForeR = V(0.05f, -1f, 0.2f), ThighL = V(0.18f, -0.12f, 1f), ShinL = V(0f, -1f, 0.05f), ThighR = V(0.18f, -0.12f, 1f), ShinR = V(0f, -1f, 0.10f) };
        /// <summary>Arms folded. It can take a while.</summary>
        public static readonly Shape Bored = new Shape { Spine = V(0.05f, 1f, -0.05f), Head = V(0.10f, 1f, 0.06f), ArmL = V(0.30f, -1f, 0.36f), ForeL = V(-1f, 0.12f, 0.42f), ArmR = V(0.30f, -1f, 0.42f), ForeR = V(-1f, 0.25f, 0.36f), ThighL = V(0.16f, -1f, 0.03f), ShinL = V(0.06f, -1f, -0.04f), ThighR = V(0.26f, -1f, 0.22f), ShinR = V(0.10f, -1f, 0.02f) };
        /// <summary>Well, that used to be open.</summary>
        public static readonly Shape Shrug = new Shape { Spine = V(0f, 1f, -0.04f), Head = V(0.22f, 1f, 0.02f), ArmL = V(0.52f, -1f, 0.12f), ForeL = V(1f, 0.32f, 0.42f), ArmR = V(0.52f, -1f, 0.12f), ForeR = V(1f, 0.32f, 0.42f), ThighL = V(0.14f, -1f, 0.04f), ShinL = V(0.05f, -1f, -0.05f), ThighR = V(0.14f, -1f, 0.02f), ShinR = V(0.05f, -1f, -0.06f) };
        public static readonly Shape Panic = new Shape { Spine = V(0f, 1f, -0.08f), Head = V(0f, 1f, 0.35f), ArmL = V(1f, 0.55f, 0.1f), ForeL = V(0.45f, 1f, 0.1f), ArmR = V(1f, 0.55f, 0.1f), ForeR = V(0.45f, 1f, 0.1f), ThighL = V(0.3f, -1f, 0.5f), ShinL = V(0.1f, -1f, -0.5f), ThighR = V(0.3f, -1f, -0.1f), ShinR = V(0.1f, -1f, -0.7f) };
        public static readonly Shape Hang = new Shape { Spine = V(0f, 1f, 0.05f), Head = V(0f, 1f, -0.35f), ArmL = V(0.25f, 1f, 0.05f), ForeL = V(0.02f, 1f, 0.12f), ArmR = V(0.25f, 1f, 0.05f), ForeR = V(0.02f, 1f, 0.12f), ThighL = V(0.12f, -1f, 0.15f), ShinL = V(0.05f, -1f, -0.35f), ThighR = V(0.12f, -1f, -0.05f), ShinR = V(0.05f, -1f, -0.15f) };
        public static readonly Shape Adrift = new Shape { Spine = V(0f, 1f, 0.22f), Head = V(0f, 1f, 0.12f), ArmL = V(0.95f, -0.25f, 0.35f), ForeL = V(0.45f, -0.1f, 0.9f), ArmR = V(0.95f, 0.05f, 0.30f), ForeR = V(0.55f, 0.3f, 0.8f), ThighL = V(0.24f, -1f, 0.42f), ShinL = V(0.05f, -1f, -0.62f), ThighR = V(0.28f, -1f, 0.05f), ShinR = V(0.08f, -1f, -0.85f) };
        public static readonly Shape Cheer = new Shape { Spine = V(0f, 1f, -0.08f), Head = V(0f, 1f, -0.18f), ArmL = V(0.55f, 1f, 0.05f), ForeL = V(0.12f, 1f, 0.02f), ArmR = V(0.55f, 1f, 0.05f), ForeR = V(0.12f, 1f, 0.02f), ThighL = V(0.18f, -1f, 0.05f), ShinL = V(0.06f, -1f, -0.05f), ThighR = V(0.18f, -1f, 0.02f), ShinR = V(0.06f, -1f, -0.06f) };

        static Vector3 Swing(float x, float angle) => new Vector3(x, -Mathf.Cos(angle), Mathf.Sin(angle));

        /// <summary>A step of a run. run: metres so far; fast: 0 to 1; way: which way they go, in degrees from where they look.</summary>
        public static Shape Run(float run, float fast, float way)
        {
            const float stride = 2.35f;
            bool back = Mathf.Abs(way) > 100f;
            float turn = back ? way - 180f * Mathf.Sign(way) : way;
            float a = run / stride * 2f * Mathf.PI * (back ? -1f : 1f);
            var s = new Shape();
            float swing = Mathf.Lerp(0.25f, 0.78f, fast), lean = 0.30f * fast * (back ? -0.5f : 1f);
            Quaternion legs = Quaternion.Euler(0f, Mathf.Clamp(turn, -75f, 75f), 0f);
            Vector3 Thigh(float p, float side) => legs * Swing(0.05f * side, 0.16f * fast + swing * Mathf.Sin(p));
            // The knee bends most while the leg comes forward
            Vector3 Shin(float p, float side) => legs * Swing(0f * side, 0.16f * fast + swing * Mathf.Sin(p) - (0.16f + Mathf.Lerp(0.3f, 1.50f, fast) * Mathf.Pow(0.5f + 0.5f * Mathf.Cos(p - 0.35f), 1.6f)));
            Vector3 tl = Thigh(a, -1f), tr = Thigh(a + Mathf.PI, 1f), sl = Shin(a, -1f), sr = Shin(a + Mathf.PI, 1f);
            s.ThighL = new Vector3(-tl.x, tl.y, tl.z); s.ShinL = new Vector3(-sl.x, sl.y, sl.z); s.ThighR = tr; s.ShinR = sr;
            Vector3 tilt = legs * new Vector3(0f, Mathf.Cos(lean), Mathf.Sin(lean));
            s.Spine = tilt; s.Head = Vector3.Slerp(tilt, Vector3.up, 0.55f);
            s.Twist = 13f * fast * Mathf.Sin(a);
            float arm = Mathf.Lerp(0.3f, 0.95f, fast), bend = Mathf.Lerp(0.5f, 1.55f, fast);
            float al = -arm * Mathf.Sin(a) - 0.12f, ar = arm * Mathf.Sin(a) - 0.12f;
            s.ArmL = Swing(0.30f, al); s.ArmR = Swing(0.30f, ar); s.ForeL = Swing(-0.12f, al + bend); s.ForeR = Swing(-0.12f, ar + bend);
            s.Lift = 0.075f * fast * Mathf.Abs(Mathf.Cos(a));
            return s;
        }

        /// <summary>Breathes, and shifts from one foot to the other.</summary>
        public static Shape Idle(float time)
        {
            var s = Stand;
            float b = Mathf.Sin(time * 2.1f), w = Mathf.Sin(time * 0.7f);
            s.Spine += V(0.02f * w, 0f, 0.012f * b); s.Head += V(0.05f * w, 0f, 0f);
            s.ArmL += V(0.03f * b, 0f, 0f); s.ArmR += V(0.03f * b, 0f, 0f);
            return s;
        }

        public static float Smooth(float a, float b, float t) { t = Mathf.Clamp01((t - a) / (b - a)); return t * t * (3f - 2f * t); }
    }
}
