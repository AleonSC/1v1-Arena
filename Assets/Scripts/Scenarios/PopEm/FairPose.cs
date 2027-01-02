using UnityEngine;

namespace Fair
{
    /// <summary>
    /// How somebody stands, runs or falls, in their own axes: x to the right, y up, z ahead. Legs from the ground up, arms from the hips. Elbows and
    /// knees are only where the hose bends: nobody here has bones.
    /// </summary>
    public struct Pose
    {
        public Vector3 KneeL, FootL, KneeR, FootR;
        /// <summary>Hands, and which way their fingers point. The right one's fingers are where the gun points, if there is one.</summary>
        public Vector3 ElbowL, HandL, FingersL, ElbowR, HandR, FingersR;
        /// <summary>Toes up, in degrees.</summary>
        public float ToeL, ToeR;
        /// <summary>Bent forward, and to the right; and how high the hips are.</summary>
        public float Lean, Side, Hip;
        /// <summary>The head: looks down, to the right, and tilts right.</summary>
        public Vector3 Head;

        public static Pose Lerp(in Pose a, in Pose b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Pose
            {
                KneeL = Vector3.Lerp(a.KneeL, b.KneeL, t), FootL = Vector3.Lerp(a.FootL, b.FootL, t), KneeR = Vector3.Lerp(a.KneeR, b.KneeR, t), FootR = Vector3.Lerp(a.FootR, b.FootR, t),
                ElbowL = Vector3.Lerp(a.ElbowL, b.ElbowL, t), HandL = Vector3.Lerp(a.HandL, b.HandL, t), FingersL = Vector3.Lerp(a.FingersL, b.FingersL, t),
                ElbowR = Vector3.Lerp(a.ElbowR, b.ElbowR, t), HandR = Vector3.Lerp(a.HandR, b.HandR, t), FingersR = Vector3.Lerp(a.FingersR, b.FingersR, t),
                ToeL = Mathf.Lerp(a.ToeL, b.ToeL, t), ToeR = Mathf.Lerp(a.ToeR, b.ToeR, t), Lean = Mathf.Lerp(a.Lean, b.Lean, t), Side = Mathf.Lerp(a.Side, b.Side, t), Hip = Mathf.Lerp(a.Hip, b.Hip, t),
                Head = Vector3.Lerp(a.Head, b.Head, t),
            };
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>On the spot, and in time: nobody in a cartoon ever stands still. beat: 0 to 1 and round again.</summary>
        public static Pose Stand(float beat)
        {
            float dip = 0.035f * (0.5f - 0.5f * Mathf.Cos(beat * Mathf.PI * 2f)), sway = Mathf.Sin(beat * Mathf.PI);
            return new Pose
            {
                KneeL = V(-0.19f - dip, 0.27f, 0.09f), FootL = V(-0.15f, 0.06f, 0f), KneeR = V(0.19f + dip, 0.27f, 0.09f), FootR = V(0.15f, 0.06f, 0f),
                ElbowL = V(-0.36f, 0.26f, 0.02f), HandL = V(-0.32f, 0.08f - dip, 0.14f), FingersL = V(0.2f, -1f, 0.3f), ElbowR = V(0.36f, 0.26f, 0.02f), HandR = V(0.32f, 0.08f - dip, 0.14f), FingersR = V(-0.2f, -1f, 0.3f),
                Hip = 0.52f - dip, Side = sway * 2f, Lean = 3f, Head = V(0f, 0f, sway * 3f),
            };
        }

        /// <summary>phase: in steps, two to a round. hard: 0 walks, 1 runs for it.</summary>
        public static Pose Run(float phase, float hard)
        {
            float a = phase * Mathf.PI;
            void Leg(float turn, float x, out Vector3 knee, out Vector3 foot, out float toe)
            {
                float c = Mathf.Cos(turn), s = Mathf.Sin(turn), reach = Mathf.Lerp(0.2f, 0.42f, hard), lift = Mathf.Lerp(0.14f, 0.34f, hard) * Mathf.Max(0f, s);
                foot = V(x, 0.06f + lift, reach * c - 0.05f * hard); knee = V(x * 1.4f, 0.28f + lift * 0.5f, reach * c * 0.45f + 0.10f + 0.10f * Mathf.Max(0f, s)); toe = c > 0f ? 18f * c * hard : 58f * c * hard;
            }
            var p = new Pose { Hip = 0.51f + 0.05f * Mathf.Abs(Mathf.Sin(a)) * hard, Lean = Mathf.Lerp(4f, 15f, hard), Side = 4f * Mathf.Sin(a) };
            Leg(-a, -0.1f, out p.KneeL, out p.FootL, out p.ToeL); Leg(-a + Mathf.PI, 0.1f, out p.KneeR, out p.FootR, out p.ToeR);
            float w = Mathf.Cos(a) * Mathf.Lerp(0.5f, 1f, hard);
            p.ElbowL = V(-0.34f, 0.22f, -0.10f - 0.16f * w); p.HandL = V(-0.27f, 0.32f + 0.16f * -w, 0.20f - 0.30f * w); p.FingersL = V(0.1f, 0.6f, 0.8f);
            p.ElbowR = V(0.34f, 0.22f, -0.10f + 0.16f * w); p.HandR = V(0.27f, 0.32f + 0.16f * w, 0.20f + 0.30f * w); p.FingersR = V(-0.1f, 0.6f, 0.8f);
            return p;
        }

        /// <summary>Hands in the air. phase makes them flap.</summary>
        public static Pose Scared(Pose p, float phase)
        {
            float a = Mathf.Sin(phase * 5.1f), b = Mathf.Sin(phase * 5.1f + 1.9f);
            p.ElbowL = V(-0.38f, 0.62f, 0.06f); p.HandL = V(-0.34f + 0.12f * a, 1.03f + 0.07f * b, 0.12f); p.FingersL = V(-0.2f + 0.7f * a, 1f, 0.1f);
            p.ElbowR = V(0.38f, 0.62f, 0.06f); p.HandR = V(0.34f + 0.12f * b, 1.03f - 0.07f * a, 0.12f); p.FingersR = V(0.2f + 0.7f * b, 1f, 0.1f);
            p.Head.z += 5f * a;
            return p;
        }

        /// <summary>Up: knees to the chin. Down again (up below 0): looking for the floor.</summary>
        public static Pose Leap(float up)
        {
            var rise = new Pose
            {
                KneeL = V(-0.24f, 0.42f, 0.30f), FootL = V(-0.20f, 0.22f, 0.12f), KneeR = V(0.16f, 0.22f, -0.10f), FootR = V(0.20f, 0.06f, -0.34f), ToeL = 6f, ToeR = -58f,
                ElbowL = V(-0.38f, 0.52f, 0.02f), HandL = V(-0.52f, 0.86f, 0.06f), FingersL = V(-0.4f, 1f, 0f), ElbowR = V(0.34f, 0.34f, 0.18f), HandR = V(0.34f, 0.48f, 0.46f), FingersR = V(0f, 0.2f, 1f), Hip = 0.52f, Lean = 12f, Side = -4f,
            };
            var fall = new Pose
            {
                KneeL = V(-0.22f, 0.30f, 0.18f), FootL = V(-0.24f, 0.04f, 0.16f), KneeR = V(0.22f, 0.30f, 0.10f), FootR = V(0.24f, 0.00f, 0.0f), ToeL = -16f, ToeR = -24f,
                ElbowL = V(-0.40f, 0.56f, 0f), HandL = V(-0.60f, 0.84f, 0.02f), FingersL = V(-0.8f, 0.8f, 0f), ElbowR = V(0.40f, 0.52f, 0.06f), HandR = V(0.56f, 0.78f, 0.12f), FingersR = V(0.5f, 0.6f, 0.4f), Hip = 0.54f, Lean = 2f,
            };
            return Lerp(fall, rise, up * 0.5f + 0.5f);
        }

        /// <summary>Down in the canvas, about to be thrown. deep: 0 to 1.</summary>
        public static Pose Sag(float deep)
        {
            float d = 0.20f * deep, k = 0.12f * deep;
            return new Pose
            {
                KneeL = V(-0.24f - k, 0.29f - 0.04f * deep, 0.16f + k), FootL = V(-0.19f, 0.05f, 0.03f), KneeR = V(0.24f + k, 0.29f - 0.04f * deep, 0.16f + k), FootR = V(0.19f, 0.05f, 0.03f), ToeL = 4f, ToeR = 4f,
                ElbowL = V(-0.42f, 0.34f, -0.10f - k), HandL = V(-0.52f, 0.30f - k, -0.18f - 2f * k), FingersL = V(-0.6f, -0.3f, -0.8f), ElbowR = V(0.42f, 0.34f, -0.10f - k), HandR = V(0.52f, 0.30f - k, -0.18f - 2f * k), FingersR = V(0.6f, -0.3f, -0.8f),
                Hip = 0.52f - d, Lean = 6f + 16f * deep, Head = V(-8f * deep, 0f, 0f),
            };
        }

        /// <summary>Thrown by a tent. up: 1 on the way up, long as a rope; 0 at the top, arms and legs out; -1 on the way down, feet first.</summary>
        public static Pose Soar(float up, float t)
        {
            float k = Mathf.Sin(t * 7f) * 0.05f;
            var rise = new Pose
            {
                KneeL = V(-0.12f, 0.24f, -0.02f), FootL = V(-0.10f, -0.06f, -0.12f), KneeR = V(0.12f, 0.26f, -0.04f), FootR = V(0.11f, -0.02f, -0.20f), ToeL = -60f, ToeR = -66f,
                ElbowL = V(-0.28f, 0.70f, 0.06f), HandL = V(-0.24f, 1.12f, 0.12f), FingersL = V(-0.1f, 1f, 0.1f), ElbowR = V(0.28f, 0.70f, 0.06f), HandR = V(0.24f, 1.12f, 0.12f), FingersR = V(0.1f, 1f, 0.1f), Hip = 0.55f, Lean = 8f, Head = V(-14f, 0f, 0f),
            };
            var top = new Pose
            {
                KneeL = V(-0.34f, 0.40f, 0.10f), FootL = V(-0.54f, 0.24f + k, -0.02f), KneeR = V(0.34f, 0.40f, 0.10f), FootR = V(0.54f, 0.24f - k, -0.02f), ToeL = -20f, ToeR = -20f,
                ElbowL = V(-0.44f, 0.58f, 0f), HandL = V(-0.76f, 0.72f - k, 0.02f), FingersL = V(-1f, 0.4f, 0f), ElbowR = V(0.44f, 0.58f, 0f), HandR = V(0.76f, 0.72f + k, 0.02f), FingersR = V(1f, 0.4f, 0f), Hip = 0.55f, Lean = 16f, Head = V(-6f, 0f, 0f),
            };
            var fall = new Pose
            {
                KneeL = V(-0.18f, 0.32f, 0.22f), FootL = V(-0.16f, 0.04f, 0.26f), KneeR = V(0.18f, 0.32f, 0.20f), FootR = V(0.16f, 0.02f, 0.20f), ToeL = 14f, ToeR = 10f,
                ElbowL = V(-0.40f, 0.62f, -0.04f), HandL = V(-0.56f + k, 0.98f, -0.06f), FingersL = V(-0.5f, 1f, 0f), ElbowR = V(0.40f, 0.62f, -0.04f), HandR = V(0.56f + k, 0.98f, -0.06f), FingersR = V(0.5f, 1f, 0f), Hip = 0.54f, Lean = -4f, Head = V(12f, 0f, 0f),
            };
            return up > 0f ? Lerp(top, rise, Mathf.SmoothStep(0f, 1f, up)) : Lerp(top, fall, Mathf.SmoothStep(0f, 1f, -up));
        }

        /// <summary>Rolled up, for a somersault.</summary>
        public static Pose Tuck() => new Pose
        {
            KneeL = V(-0.24f, 0.62f, 0.30f), FootL = V(-0.15f, 0.36f, 0.22f), KneeR = V(0.24f, 0.62f, 0.30f), FootR = V(0.15f, 0.36f, 0.22f), ToeL = -20f, ToeR = -20f,
            ElbowL = V(-0.38f, 0.26f, 0.16f), HandL = V(-0.22f, 0.10f, 0.36f), FingersL = V(0.5f, -0.4f, 0.6f), ElbowR = V(0.38f, 0.26f, 0.16f), HandR = V(0.22f, 0.10f, 0.36f), FingersR = V(-0.5f, -0.4f, 0.6f), Hip = 0.56f, Lean = 34f, Head = V(22f, 0f, 0f),
        };

        /// <summary>Over somebody, legs wide.</summary>
        public static Pose Frog(float t)
        {
            float k = Mathf.Sin(t * 9f) * 0.04f;
            return new Pose
            {
                KneeL = V(-0.40f, 0.48f, 0.22f), FootL = V(-0.56f, 0.30f + k, 0.10f), KneeR = V(0.40f, 0.48f, 0.22f), FootR = V(0.56f, 0.30f - k, 0.10f), ToeL = 20f, ToeR = 20f,
                ElbowL = V(-0.30f, 0.20f, 0.24f), HandL = V(-0.12f, -0.02f, 0.40f), FingersL = V(0.1f, -0.8f, 0.5f), ElbowR = V(0.36f, 0.48f, 0.10f), HandR = V(0.46f, 0.80f, 0.20f), FingersR = V(0.2f, 0.9f, 0.3f), Hip = 0.56f, Lean = 26f,
            };
        }

        /// <summary>Red, sideways on his sign.</summary>
        public static Pose Surf(float t, float steer)
        {
            float k = Mathf.Sin(t * 3.1f);
            return new Pose
            {
                KneeL = V(-0.26f, 0.30f, 0.20f), FootL = V(-0.20f, 0.06f, 0.36f), KneeR = V(0.26f, 0.28f, -0.04f), FootR = V(0.18f, 0.06f, -0.34f), ToeL = 0f,
                ElbowL = V(-0.42f, 0.46f + 0.03f * k, -0.02f), HandL = V(-0.70f, 0.56f + 0.09f * k, 0.05f), FingersL = V(-1f, 0.4f, 0.1f), ElbowR = V(0.34f, 0.36f, 0.18f), HandR = V(0.38f, 0.50f, 0.48f), FingersR = V(0f, 0.1f, 1f),
                Hip = 0.42f + 0.02f * k, Lean = 14f, Side = steer * 16f - 4f, Head = V(0f, 0f, -steer * 6f),
            };
        }

        /// <summary>Blue, on the duck.</summary>
        public static Pose Sit(float t, float steer)
        {
            float k = Mathf.Sin(t * 6.3f);
            return new Pose
            {
                KneeL = V(-0.42f, 0.42f, 0.22f), FootL = V(-0.53f, 0.12f, 0.24f + 0.03f * k), KneeR = V(0.42f, 0.42f, 0.22f), FootR = V(0.53f, 0.12f, 0.24f - 0.03f * k), ToeL = 10f, ToeR = 10f,
                ElbowL = V(-0.42f, 0.58f, 0.05f), HandL = V(-0.55f + 0.07f * k, 0.98f, 0.12f), FingersL = V(-0.2f + 0.3f * k, 1f, 0f), ElbowR = V(0.34f, 0.40f, 0.18f), HandR = V(0.38f, 0.56f, 0.48f), FingersR = V(0f, 0.1f, 1f),
                Hip = 0.46f, Lean = 3f, Side = steer * 14f, Head = V(0f, 0f, 3f * k),
            };
        }

        /// <summary>phase: in reaches, two to a round. Up a wall that is ahead.</summary>
        public static Pose Climb(float phase)
        {
            float a = Mathf.Sin(phase * Mathf.PI), u = 0.5f + 0.5f * a, d = 1f - u;
            return new Pose
            {
                KneeL = V(-0.32f, 0.24f + 0.22f * d, 0.08f), FootL = V(-0.25f, 0.02f + 0.26f * d, 0.24f), KneeR = V(0.32f, 0.24f + 0.22f * u, 0.08f), FootR = V(0.25f, 0.02f + 0.26f * u, 0.24f), ToeL = -18f, ToeR = -18f,
                ElbowL = V(-0.38f, 0.44f + 0.18f * u, 0.06f), HandL = V(-0.32f, 0.62f + 0.36f * u, 0.30f), FingersL = V(0f, 1f, 0.3f), ElbowR = V(0.38f, 0.44f + 0.18f * d, 0.06f), HandR = V(0.32f, 0.62f + 0.36f * d, 0.30f), FingersR = V(0f, 1f, 0.3f),
                Hip = 0.50f, Lean = 4f, Side = 7f * a, Head = V(-22f, 0f, -6f * a),
            };
        }

        /// <summary>On the edge, bent over it.</summary>
        public static Pose Perch(float beat)
        {
            float k = 0.5f - 0.5f * Mathf.Cos(beat * Mathf.PI * 2f);
            return new Pose
            {
                KneeL = V(-0.32f, 0.34f, 0.22f), FootL = V(-0.28f, 0.05f, 0.10f), KneeR = V(0.34f, 0.34f, 0.22f), FootR = V(0.28f, 0.05f, 0.10f), ToeL = -4f, ToeR = -4f,
                ElbowL = V(-0.38f, 0.30f, 0.30f), HandL = V(-0.46f, 0.02f, 0.30f), FingersL = V(-0.2f, -1f, 0.3f), ElbowR = V(0.26f, 0.40f, 0.42f), HandR = V(0.12f, 0.10f, 0.66f), FingersR = V(0f, -1f, 0.03f), Hip = 0.37f - 0.02f * k, Lean = 46f, Head = V(16f, 0f, 0f),
            };
        }

        /// <summary>A dart by the ear, and the spare one in the other hand. pull: -1 to 1, how far it's drawn back.</summary>
        public static Pose Dart(Pose p, float pull)
        {
            p.ElbowR = V(0.44f, 0.46f, 0.04f - 0.04f * pull); p.HandR = V(0.40f, 0.76f, 0.24f - 0.11f * pull); p.FingersR = V(-0.15f, 1f, 0.25f - 0.15f * pull);
            p.ElbowL = V(-0.42f, 0.28f, 0.04f); p.HandL = V(-0.46f, 0.30f, 0.26f); p.FingersL = V(-0.1f, 0.7f, 0.7f);
            p.Lean = 7f - 4f * pull; p.Head = V(2f, 0f, 7f);
            return p;
        }

        /// <summary>Away with them: both arms flung wide.</summary>
        public static Pose Fling(Pose p)
        {
            p.ElbowR = V(0.44f, 0.52f, -0.02f); p.HandR = V(0.74f, 0.66f, -0.04f); p.FingersR = V(1f, 0.35f, -0.1f);
            p.ElbowL = V(-0.44f, 0.50f, -0.02f); p.HandL = V(-0.74f, 0.60f, -0.04f); p.FingersL = V(-1f, 0.35f, -0.1f);
            p.Lean = -5f;
            return p;
        }

        /// <summary>Into the shirt, where the gun is. From behind there's nothing to be seen of it.</summary>
        public static Pose Dig(Pose p)
        {
            p.ElbowR = V(0.40f, 0.26f, 0.12f); p.HandR = V(0.02f, 0.26f, 0.30f); p.FingersR = V(-1f, -0.2f, 0.1f);
            p.Lean = 14f; p.Head = V(14f, 0f, 0f);
            return p;
        }

        /// <summary>Somewhere in the air without a plan.</summary>
        public static Pose Flail(float t)
        {
            float a = Mathf.Sin(t * 13f), b = Mathf.Sin(t * 13f + 2f), c = Mathf.Sin(t * 11f + 1f);
            return new Pose
            {
                KneeL = V(-0.26f, 0.34f, 0.12f + 0.12f * a), FootL = V(-0.30f, 0.10f + 0.1f * b, 0.05f + 0.28f * a), KneeR = V(0.26f, 0.34f, 0.12f - 0.12f * a), FootR = V(0.30f, 0.10f - 0.1f * b, 0.05f - 0.28f * a), ToeL = 20f * b, ToeR = -20f * b,
                ElbowL = V(-0.42f, 0.56f, 0.1f * c), HandL = V(-0.56f + 0.1f * a, 0.88f + 0.08f * b, 0.18f * c), FingersL = V(-0.4f, 0.9f, 0.4f * c), ElbowR = V(0.42f, 0.56f, -0.1f * c), HandR = V(0.56f + 0.1f * b, 0.88f - 0.08f * a, -0.18f * c), FingersR = V(0.4f, 0.9f, -0.4f * c),
                Hip = 0.5f, Side = 8f * c, Head = V(-8f, 10f * a, 8f * b),
            };
        }

        /// <summary>Behind a counter, with nothing to be seen but eyes and fingers. up: 0 to 1.</summary>
        public static Pose Hide(float t)
        {
            float k = Mathf.Sin(t * 31f) * 0.006f;
            return new Pose
            {
                KneeL = V(-0.3f, 0.26f, 0.2f), FootL = V(-0.2f, 0.06f, 0f), KneeR = V(0.3f, 0.26f, 0.2f), FootR = V(0.2f, 0.06f, 0f),
                ElbowL = V(-0.42f, 0.45f, 0.12f), HandL = V(-0.40f, 0.60f + k, 0.20f), FingersL = V(0.15f, 0.55f, 1f), ElbowR = V(0.42f, 0.45f, 0.12f), HandR = V(0.40f, 0.60f - k, 0.20f), FingersR = V(-0.15f, 0.55f, 1f), Hip = 0.3f, Head = V(4f, 60f * k, 0f),
            };
        }

        // ---------------------------------------------------------------- to the shader

        public const int Rig = 33;

        static void Put(Vector4[] rig, int bone, in Matrix4x4 m)
        {
            rig[bone * 3] = new Vector4(m.m00, m.m01, m.m02, m.m03); rig[bone * 3 + 1] = new Vector4(m.m10, m.m11, m.m12, m.m13); rig[bone * 3 + 2] = new Vector4(m.m20, m.m21, m.m22, m.m23);
        }

        /// <summary>A hose from a to c that goes through b.</summary>
        static void Hose(Vector4[] rig, int limb, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 mid = (b * 8f - a - c) / 6f, half = (c - a) * 0.17f, p = mid - half, q = mid + half;
            rig[21 + limb * 3] = new Vector4(a.x, a.y, a.z, c.x); rig[22 + limb * 3] = new Vector4(p.x, p.y, p.z, c.y); rig[23 + limb * 3] = new Vector4(q.x, q.y, q.z, c.z);
        }

        /// <summary>Fills in the parts and hoses, and says where the muzzle is. armed: there's a gun in the right hand.</summary>
        public Vector3 Fill(Vector4[] rig, bool armed, float squash = 1f)
        {
            var body = Matrix4x4.TRS(V(0f, Hip, 0f), Quaternion.Euler(Lean, 0f, -Side), V(1f / Mathf.Sqrt(squash), squash, 1f / Mathf.Sqrt(squash)));
            Put(rig, 0, body); Put(rig, 1, body);
            Put(rig, 2, body * Matrix4x4.TRS(V(0f, 0.79f, 0f), Quaternion.Euler(Head.x, Head.y, -Head.z), Vector3.one));
            var muzzle = Vector3.zero;
            for (int i = 0; i < 2; i++)
            {
                float q = i == 0 ? -1f : 1f;
                Vector3 elbow = i == 0 ? ElbowL : ElbowR, hand = i == 0 ? HandL : HandR, fingers = (i == 0 ? FingersL : FingersR).normalized, wrist;
                Quaternion turn;
                if (fingers.sqrMagnitude < 0.5f) fingers = Vector3.up;
                if (i == 1 && armed)
                {
                    turn = Quaternion.LookRotation(fingers, Mathf.Abs(fingers.y) > 0.96f ? Vector3.forward : Vector3.up);
                    wrist = hand + turn * V(0f, -0.12f, -0.23f);
                    muzzle = body.MultiplyPoint3x4(hand + turn * V(0f, 0.087f, 0.58f));
                }
                else { turn = Quaternion.FromToRotation(Vector3.up, fingers); wrist = hand - fingers * 0.07f; }
                Put(rig, 3 + i, body * Matrix4x4.TRS(hand, turn, Vector3.one));
                Hose(rig, i, body.MultiplyPoint3x4(V(q * 0.15f, 0.43f, 0f)), body.MultiplyPoint3x4(elbow), body.MultiplyPoint3x4(wrist));
                Vector3 knee = i == 0 ? KneeL : KneeR, foot = i == 0 ? FootL : FootR;
                Put(rig, 5 + i, Matrix4x4.TRS(foot, Quaternion.Euler(-(i == 0 ? ToeL : ToeR), q * 8f, 0f), Vector3.one));
                Hose(rig, 2 + i, V(q * 0.09f, Hip - 0.02f, 0f), knee, foot + V(0f, 0.03f, 0f));
            }
            return muzzle;
        }
    }

    /// <summary>Which of a toon's parts can be seen: see PART in Art/PopEm/toons.py.</summary>
    public static class Face
    {
        const int Open = 1 << 1, Pupil = 1 << 2, Shut = 1 << 3, Crossed = 1 << 4, Flat = 1 << 5, Smile = 1 << 6, Mouth = 1 << 7, Brows = 1 << 8, HandL = 1 << 9, HandR = 1 << 10, Teeth = 1 << 13;
        public const int Gun = 1 << 11, Hat = 1 << 12;
        public const int Hands = HandL | HandR, Armed = HandL | Gun;
        public const int Plain = Open | Pupil | Flat, Grin = Open | Pupil | Smile, Scream = Open | Pupil | Mouth | Brows, Hurt = Open | Crossed | Mouth, Blink = Shut | Flat, Grit = Open | Pupil | Teeth | Brows, Peek = Open | Pupil | Brows;
    }
}
