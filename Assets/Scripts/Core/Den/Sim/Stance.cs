using UnityEngine;

namespace Den.Sim
{
    /// <summary>What a body is made of. Each has a model of its own (Art/Den/kid.py), with its joint at the origin, hanging straight down and facing +z.</summary>
    public enum Limb { Hips, Chest, Head, ArmL, ArmR, ForeL, ForeR, HandL, HandR, ThighL, ThighR, ShinL, ShinR, FootL, FootR, Pad }

    /// <summary>How a kid is built, in metres.</summary>
    public static class Frame
    {
        public const float Ankle = 0.07f, Shin = 0.26f, Thigh = 0.26f, HipOut = 0.082f, HipDown = 0.02f, Waist = 0.08f;
        public const float Shoulder = 0.262f, ShoulderOut = 0.152f, Neck = 0.315f, Arm = 0.185f, Fore = 0.175f;
        public const int Limbs = 16;

        public static (string, float)[] Sizes() => new[]
        {
            ("ankle", Ankle), ("shin", Shin), ("thigh", Thigh), ("hipout", HipOut), ("hipdown", HipDown), ("waist", Waist),
            ("shoulder", Shoulder), ("shoulderout", ShoulderOut), ("neck", Neck), ("arm", Arm), ("fore", Fore), ("armout", Rig.ArmOut), ("legout", Rig.LegOut),
        };
    }

    /// <summary>Turning things, without needing Unity's engine: the tests and Blender's pictures run without it.</summary>
    public static class Q
    {
        public static Quaternion Axis(float degrees, float x, float y, float z)
        {
            float a = degrees * Mathf.Deg2Rad * 0.5f, s = Mathf.Sin(a);
            return new Quaternion(x * s, y * s, z * s, Mathf.Cos(a));
        }

        /// <summary>Same order as Unity's own: z, then x, then y.</summary>
        public static Quaternion Euler(float x, float y, float z) => Axis(y, 0f, 1f, 0f) * Axis(x, 1f, 0f, 0f) * Axis(z, 0f, 0f, 1f);

        public static Quaternion Look(Vector3 forward, Vector3 up)
        {
            Vector3 f = forward.normalized, r = Vector3.Cross(up, f);
            r = r.sqrMagnitude < 1e-8f ? Vector3.right : r.normalized;
            Vector3 u = Vector3.Cross(f, r);
            float trace = r.x + u.y + f.z;
            if (trace > 0f)
            {
                float s = Mathf.Sqrt(trace + 1f) * 2f;
                return new Quaternion((u.z - f.y) / s, (f.x - r.z) / s, (r.y - u.x) / s, 0.25f * s);
            }
            if (r.x > u.y && r.x > f.z)
            {
                float s = Mathf.Sqrt(1f + r.x - u.y - f.z) * 2f;
                return new Quaternion(0.25f * s, (u.x + r.y) / s, (f.x + r.z) / s, (u.z - f.y) / s);
            }
            if (u.y > f.z)
            {
                float s = Mathf.Sqrt(1f + u.y - r.x - f.z) * 2f;
                return new Quaternion((u.x + r.y) / s, 0.25f * s, (f.y + u.z) / s, (f.x - r.z) / s);
            }
            float w = Mathf.Sqrt(1f + f.z - r.x - u.y) * 2f;
            return new Quaternion((f.x + r.z) / w, (f.y + u.z) / w, 0.25f * w, (r.y - u.x) / w);
        }

        public static Quaternion Mix(Quaternion a, Quaternion b, float t)
        {
            float k = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0f ? -t : t, i = 1f - t;
            float x = a.x * i + b.x * k, y = a.y * i + b.y * k, z = a.z * i + b.z * k, w = a.w * i + b.w * k, n = 1f / Mathf.Sqrt(x * x + y * y + z * z + w * w);
            return new Quaternion(x * n, y * n, z * n, w * n);
        }

        /// <summary>The same at an even pace, for when it's far.</summary>
        public static Quaternion Slide(Quaternion a, Quaternion b, float t)
        {
            float dot = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w, by = Mathf.Abs(dot);
            if (by > 0.995f) return Mix(a, b, t);
            float angle = Mathf.Acos(by), sin = Mathf.Sin(angle), i = Mathf.Sin((1f - t) * angle) / sin, k = Mathf.Sin(t * angle) / sin * (dot < 0f ? -1f : 1f);
            return new Quaternion(a.x * i + b.x * k, a.y * i + b.y * k, a.z * i + b.z * k, a.w * i + b.w * k);
        }

        public static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        public static float Ease(float from, float to, float t) => Ease((t - from) / (to - from));
    }

    /// <summary>What a body tries to do: where hips, hands and feet are, and which way knees and elbows point. Two of these can be mixed.</summary>
    public struct Aim
    {
        public Vector3 Hips, HandL, HandR, FootL, FootR, ElbowL, ElbowR, KneeL, KneeR, Pad;
        public Quaternion HipsTurn, ChestTurn, HeadTurn, HandTurnL, HandTurnR, FootTurnL, FootTurnR, PadTurn;

        public static Aim Mix(in Aim a, in Aim b, float t)
        {
            if (t <= 0f) return a;
            if (t >= 1f) return b;
            return new Aim
            {
                Hips = Vector3.LerpUnclamped(a.Hips, b.Hips, t), HandL = Vector3.LerpUnclamped(a.HandL, b.HandL, t), HandR = Vector3.LerpUnclamped(a.HandR, b.HandR, t),
                FootL = Vector3.LerpUnclamped(a.FootL, b.FootL, t), FootR = Vector3.LerpUnclamped(a.FootR, b.FootR, t), Pad = Vector3.LerpUnclamped(a.Pad, b.Pad, t),
                ElbowL = Vector3.LerpUnclamped(a.ElbowL, b.ElbowL, t), ElbowR = Vector3.LerpUnclamped(a.ElbowR, b.ElbowR, t),
                KneeL = Vector3.LerpUnclamped(a.KneeL, b.KneeL, t), KneeR = Vector3.LerpUnclamped(a.KneeR, b.KneeR, t),
                HipsTurn = Q.Mix(a.HipsTurn, b.HipsTurn, t), ChestTurn = Q.Mix(a.ChestTurn, b.ChestTurn, t), HeadTurn = Q.Mix(a.HeadTurn, b.HeadTurn, t), PadTurn = Q.Mix(a.PadTurn, b.PadTurn, t),
                HandTurnL = Q.Mix(a.HandTurnL, b.HandTurnL, t), HandTurnR = Q.Mix(a.HandTurnR, b.HandTurnR, t), FootTurnL = Q.Mix(a.FootTurnL, b.FootTurnL, t), FootTurnR = Q.Mix(a.FootTurnR, b.FootTurnR, t),
            };
        }

        /// <summary>
        /// The same for hands that hold nothing on the way: they swing round their shoulder, and the wrist keeps to its forearm. In a
        /// straight line, a hand that goes from the hip to over the head passes right by the shoulder: the elbow folds up there and flips over.
        /// </summary>
        public static Aim Swing(in Aim a, in Aim b, float t)
        {
            var mix = Mix(a, b, t);
            if (t <= 0f || t >= 1f) return mix;
            Arm(a, b, t, false, ref mix); Arm(a, b, t, true, ref mix);
            return mix;
        }

        public Vector3 Shoulder(bool right) => Hips + HipsTurn * new Vector3(0f, Frame.Waist, 0f) + ChestTurn * new Vector3(right ? Frame.ShoulderOut : -Frame.ShoulderOut, Frame.Shoulder, 0f);

        /// <summary>One arm of that. mix: the body it goes on.</summary>
        public static void Arm(in Aim a, in Aim b, float t, bool right, ref Aim mix)
        {
            // Seen from the chest: how the whole arm is turned, how far it reaches, and how the hand is on its forearm.
            void Of(in Aim of, out Quaternion arm, out float far, out Quaternion wrist)
            {
                Vector3 hand = right ? of.HandR : of.HandL, elbow = right ? of.ElbowR : of.ElbowL, shoulder = of.Shoulder(right);
                far = (hand - shoulder).magnitude;
                arm = Quaternion.Inverse(of.ChestTurn) * Whole(hand - shoulder, elbow);
                wrist = Quaternion.Inverse(Fore(shoulder, hand, elbow)) * (right ? of.HandTurnR : of.HandTurnL);
            }
            Of(a, out var armA, out float farA, out var wristA); Of(b, out var armB, out float farB, out var wristB);
            Quaternion swung = mix.ChestTurn * Q.Slide(armA, armB, t);
            Vector3 from = mix.Shoulder(right), to = from + swung * new Vector3(0f, -Mathf.Lerp(farA, farB, t), 0f), pole = swung * new Vector3(0f, 0f, -1f);
            Quaternion turn = Fore(from, to, pole) * Q.Slide(wristA, wristB, t);
            if (right) { mix.HandR = to; mix.ElbowR = pole; mix.HandTurnR = turn; } else { mix.HandL = to; mix.ElbowL = pole; mix.HandTurnL = turn; }
        }

        static Quaternion Fore(Vector3 shoulder, Vector3 hand, Vector3 elbow)
        {
            Stance.Bend(shoulder, hand, elbow, Frame.Arm, Frame.Fore, -1f, out _, out _, out _, out Quaternion fore);
            return fore;
        }

        /// <summary>How a whole arm is turned, from the shoulder to the hand, with its elbow behind it.</summary>
        static Quaternion Whole(Vector3 way, Vector3 elbow)
        {
            Vector3 dir = way.normalized, back = elbow - dir * Vector3.Dot(elbow, dir);
            return Q.Look(back.sqrMagnitude > 1e-6f ? back.normalized * -1f : Vector3.forward, dir * -1f);
        }

        /// <summary>How far off a is from b, for Add.</summary>
        public static Aim Off(in Aim a, in Aim b) => new Aim
        {
            Hips = a.Hips - b.Hips, HandL = a.HandL - b.HandL, HandR = a.HandR - b.HandR, FootL = a.FootL - b.FootL, FootR = a.FootR - b.FootR, Pad = a.Pad - b.Pad,
            ElbowL = a.ElbowL - b.ElbowL, ElbowR = a.ElbowR - b.ElbowR, KneeL = a.KneeL - b.KneeL, KneeR = a.KneeR - b.KneeR,
            HipsTurn = a.HipsTurn * Quaternion.Inverse(b.HipsTurn), ChestTurn = a.ChestTurn * Quaternion.Inverse(b.ChestTurn), HeadTurn = a.HeadTurn * Quaternion.Inverse(b.HeadTurn), PadTurn = a.PadTurn * Quaternion.Inverse(b.PadTurn),
            HandTurnL = a.HandTurnL * Quaternion.Inverse(b.HandTurnL), HandTurnR = a.HandTurnR * Quaternion.Inverse(b.HandTurnR), FootTurnL = a.FootTurnL * Quaternion.Inverse(b.FootTurnL), FootTurnR = a.FootTurnR * Quaternion.Inverse(b.FootTurnR),
        };

        /// <summary>That much of it on top of a.</summary>
        public static Aim Add(in Aim a, in Aim off, float k)
        {
            Quaternion Turned(Quaternion a_, Quaternion by) => Q.Mix(Quaternion.identity, by, k) * a_;
            return new Aim
            {
                Hips = a.Hips + off.Hips * k, HandL = a.HandL + off.HandL * k, HandR = a.HandR + off.HandR * k, FootL = a.FootL + off.FootL * k, FootR = a.FootR + off.FootR * k, Pad = a.Pad + off.Pad * k,
                ElbowL = a.ElbowL + off.ElbowL * k, ElbowR = a.ElbowR + off.ElbowR * k, KneeL = a.KneeL + off.KneeL * k, KneeR = a.KneeR + off.KneeR * k,
                HipsTurn = Turned(a.HipsTurn, off.HipsTurn), ChestTurn = Turned(a.ChestTurn, off.ChestTurn), HeadTurn = Turned(a.HeadTurn, off.HeadTurn), PadTurn = Turned(a.PadTurn, off.PadTurn),
                HandTurnL = Turned(a.HandTurnL, off.HandTurnL), HandTurnR = Turned(a.HandTurnR, off.HandTurnR), FootTurnL = Turned(a.FootTurnL, off.FootTurnL), FootTurnR = Turned(a.FootTurnR, off.FootTurnR),
            };
        }
    }

    public enum Mouth { Smile, Grin, Oh, Grit }

    /// <summary>Where every limb of a guest is, in their own space: they stand at the origin and face +z.</summary>
    public sealed partial class Stance
    {
        public readonly Vector3[] At = new Vector3[Frame.Limbs];
        public readonly Quaternion[] Turn = new Quaternion[Frame.Limbs];
        public bool PadShown;
        /// <summary>They have something on their back, so they don't lie on it.</summary>
        public bool Laden;
        /// <summary>How open the eyes are, 0 to 1.</summary>
        public float Eyes = 1f;
        public Mouth Mouth;
        /// <summary>Brows down.</summary>
        public bool Angry;
        /// <summary>At the table: how far the right hand is off it, 0 to 1, and where the disc in its fingers is, in their own space.</summary>
        public float Lift;
        public Vector3 Disc;
        /// <summary>The camera looks through their eyes: that arm goes over the top of the rack, longer and thinner than it is, rather than right across it.</summary>
        public bool Own;
        /// <summary>What's on the table lies flat, so nothing is in that arm's way, but some of it is further off than the rack.</summary>
        public bool Low;
        public float Slim = 1f;
        /// <summary>At the arcade: which way they push the stick, and whether they're on the buttons.</summary>
        public Vector2 Stick;
        public bool Fires;
        Vector3 shrug; // where the right shoulder goes for that
        /// <summary>The parcel, if it's in their arms or in front of them: the middle of its underside, its turn, and how far its flaps are open, 0 to 1.</summary>
        public bool BoxShown;
        public Vector3 Box;
        public Quaternion BoxTurn;
        public float Lid;

        // ---- things to do

        static Aim Stand(float t)
        {
            float breath = Mathf.Sin(t * 1.9f), sway = Mathf.Sin(t * 0.6f);
            return new Aim
            {
                Hips = new Vector3(sway * 0.008f, 0.588f + breath * 0.003f, 0f), HipsTurn = Quaternion.identity, ChestTurn = Q.Euler(1f + breath, sway * 2f, 0f), HeadTurn = Quaternion.identity,
                HandL = new Vector3(-0.232f, 0.592f + breath * 0.004f, 0.035f), HandR = new Vector3(0.232f, 0.592f + breath * 0.004f, 0.035f),
                HandTurnL = Q.Euler(-6f, 8f, -8f), HandTurnR = Q.Euler(-6f, -8f, 8f), ElbowL = new Vector3(-0.5f, 0f, -1f), ElbowR = new Vector3(0.5f, 0f, -1f),
                FootL = new Vector3(-0.092f, Frame.Ankle, -0.005f), FootR = new Vector3(0.092f, Frame.Ankle, 0.01f), FootTurnL = Q.Euler(0f, -11f, 0f), FootTurnR = Q.Euler(0f, 11f, 0f),
                KneeL = new Vector3(-0.15f, 0f, 1f), KneeR = new Vector3(0.15f, 0f, 1f), Pad = new Vector3(0.232f, 0.52f, 0.04f), PadTurn = Quaternion.identity,
            };
        }

        const float Cycle = 1.02f; // metres for one step with each foot

        /// <summary>How much higher an ankle has to be when the foot is tipped, or its toes (its heel, below 0) would be in the floor.</summary>
        static float Tipped(float pitch) => Frame.Ankle * (Mathf.Cos(pitch * Mathf.Deg2Rad) - 1f) + (pitch > 0f ? 0.118f : 0.062f) * Mathf.Abs(Mathf.Sin(pitch * Mathf.Deg2Rad));

        /// <summary>How a foot on the floor is tipped, from the heel to the toes. t: 0 to 1, from when it comes down to when it leaves; it does that at off degrees.</summary>
        static float Roll(float t, float off) => -12f * (1f - Q.Ease(0f, 0.25f, t)) + off * Q.Ease(0.45f, 1f, t);

        static void Tread(float phase, float s, float k, out float z, out float y, out float pitch)
        {
            const float off = 36f;
            phase -= Mathf.Floor(phase);
            if (phase < 0.5f) { z = s * (1f - 4f * phase); y = 0f; pitch = Roll(phase * 2f, off) * k; }
            else
            {
                float q = (phase - 0.5f) * 2f;
                z = Mathf.Lerp(-s, s, Q.Ease(q)); y = Mathf.Sin(q * Mathf.PI) * 0.095f * k; pitch = Mathf.Lerp(off, -12f, Q.Ease(q)) * k;
            }
            y = Mathf.Max(y, Tipped(pitch));
        }

        static Aim Walk(float t, float steps, float pace)
        {
            var a = Stand(t);
            float k = Mathf.Clamp01(pace / Guest.Speed), s = Cycle * 0.25f * Mathf.Sqrt(k), p = steps / Cycle, swing = Mathf.Cos(p * 2f * Mathf.PI);
            Tread(p, s, k, out float zl, out float yl, out float al);
            Tread(p + 0.5f, s, k, out float zr, out float yr, out float ar);
            a.FootL = new Vector3(-0.075f, Frame.Ankle + yl, zl); a.FootR = new Vector3(0.075f, Frame.Ankle + yr, zr);
            a.FootTurnL = Q.Euler(al, -4f, 0f); a.FootTurnR = Q.Euler(ar, 4f, 0f);
            a.Hips = new Vector3(0f, 0.572f - 0.014f * k * Mathf.Cos(p * 4f * Mathf.PI), 0f);
            a.HipsTurn = Q.Euler(5f * k, 7f * k * swing, 0f);
            a.ChestTurn = Q.Euler(8f * k, -9f * k * swing, 2f * k * swing);
            a.HeadTurn = Q.Euler(2f * k, 0f, -2f * k * swing);
            a.HandL = Vector3.Lerp(a.HandL, new Vector3(-0.215f, 0.66f - 0.03f * swing, 0.09f - 0.17f * swing), k);
            a.HandR = Vector3.Lerp(a.HandR, new Vector3(0.215f, 0.66f + 0.03f * swing, 0.09f + 0.17f * swing), k);
            a.HandTurnL = Q.Mix(a.HandTurnL, Q.Euler(-50f + 26f * swing, 10f, 0f), k); a.HandTurnR = Q.Mix(a.HandTurnR, Q.Euler(-50f - 26f * swing, -10f, 0f), k);
            return a;
        }

        static Aim Hello(float t, float clock)
        {
            var a = Stand(t);
            float up = Q.Ease(0f, 0.28f, clock), wag = Mathf.Sin(clock * 13f), hop = Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(clock / 0.34f) * Mathf.PI)) * 0.05f;
            a.Hips += new Vector3(-0.015f * up, hop, 0f);
            a.FootL.y += hop; a.FootR.y += hop;
            a.ChestTurn = Q.Euler(-2f, -5f, 5f * up);
            a.HeadTurn = Q.Euler(-4f, 0f, -7f * up + wag * 1.5f);
            var b = a;
            b.HandR = new Vector3(0.315f + 0.055f * wag, 1.13f + hop, 0.10f); b.HandTurnR = Q.Euler(0f, 0f, 178f - 24f * wag); b.ElbowR = new Vector3(1f, -0.9f, -0.1f);
            return Aim.Swing(a, b, up);
        }

        /// <summary>A hand on their own hip, fingers to the front. k: 0 to 1, how far it's there already.</summary>
        static void OnHip(ref Aim a, bool right, float k = 1f)
        {
            float side = right ? 1f : -1f;
            Vector3 at = a.Hips + a.HipsTurn * new Vector3(0.182f * side, 0.090f, -0.019f), elbow = new Vector3(side, 0.1f, -0.45f);
            Quaternion turn = a.HipsTurn * Palm(new Vector3(-0.25f * side, -0.5f, 0.8f), new Vector3(-side, 0f, 0f), right);
            if (right) { a.HandR = Vector3.Lerp(a.HandR, at, k); a.HandTurnR = Q.Mix(a.HandTurnR, turn, k); a.ElbowR = Vector3.Lerp(a.ElbowR, elbow, k); }
            else { a.HandL = Vector3.Lerp(a.HandL, at, k); a.HandTurnL = Q.Mix(a.HandTurnL, turn, k); a.ElbowL = Vector3.Lerp(a.ElbowL, elbow, k); }
        }

        static Aim OnHips(float t, float clock)
        {
            var a = Stand(t);
            float show = Mathf.Repeat(clock, 7f);
            OnHip(ref a, false); OnHip(ref a, true);
            a.ChestTurn = Q.Euler(-4f, 0f, 0f); a.HeadTurn = Q.Euler(-3f, Mathf.Sin(t * 0.9f) * 10f, Mathf.Sin(t * 0.7f) * 4f);
            if (show > 4.6f) a = Aim.Swing(a, Hello(t, show - 4.6f), Q.Ease(4.6f, 4.9f, show) * (1f - Q.Ease(6.5f, 6.95f, show)));
            return a;
        }

        const int Up = 1; // the style of those who don't lie back in the bean bag

        /// <summary>Sitting, with nothing in the hands yet.</summary>
        static Aim Sit(Rest kind, int style, float t)
        {
            float breath = Mathf.Sin(t * 1.7f);
            var a = Stand(t);
            a.HeadTurn = Quaternion.identity;
            switch (kind)
            {
                case Rest.Couch:
                {
                    float kick = Mathf.Sin(t * 2.3f);
                    float h = Floor.CouchHeight; // too high for their feet to reach the floor
                    a.Hips = new Vector3(0f, h + 0.085f, 0f); a.HipsTurn = Q.Euler(-6f, 0f, 0f); a.ChestTurn = Q.Euler(7f + breath, 0f, 0f);
                    a.FootL = new Vector3(-0.11f, h - 0.195f, 0.375f + 0.03f * kick); a.FootR = new Vector3(0.11f, h - 0.195f, 0.375f - 0.03f * kick);
                    a.FootTurnL = Q.Euler(14f - 7f * kick, -7f, 0f); a.FootTurnR = Q.Euler(14f + 7f * kick, 7f, 0f);
                    a.KneeL = new Vector3(-0.12f, 1f, 0.75f); a.KneeR = new Vector3(0.12f, 1f, 0.75f);
                    a.HandL = new Vector3(-0.19f, h + 0.155f, 0.15f); a.HandR = new Vector3(0.19f, h + 0.155f, 0.15f);
                    break;
                }
                case Rest.Beanbag:
                    a.Hips = new Vector3(0f, Floor.BeanHeight + 0.085f, 0f); a.HipsTurn = Q.Euler(-34f, 0f, 0f); a.ChestTurn = Q.Euler(-24f + breath, 0f, 0f); a.HeadTurn = Q.Euler(3f, 0f, 0f);
                    a.FootL = new Vector3(-0.12f, 0.18f, 0.335f); a.FootR = new Vector3(0.11f, 0.20f, 0.36f + 0.015f * Mathf.Sin(t * 1.9f)); a.FootTurnL = Q.Euler(16f, -13f, 0f); a.FootTurnR = Q.Euler(10f, 10f, 0f);
                    a.KneeL = new Vector3(-0.25f, 1f, 0.5f); a.KneeR = new Vector3(0.25f, 1f, 0.5f);
                    a.HandL = new Vector3(-0.19f, 0.56f, 0.10f); a.HandR = new Vector3(0.19f, 0.56f, 0.10f);
                    if (style != Up) break;
                    a.HipsTurn = Q.Euler(-6f, 0f, 0f); a.ChestTurn = Q.Euler(10f + breath, 0f, 0f); a.HeadTurn = Quaternion.identity;
                    a.HandL.z = a.HandR.z = 0.15f;
                    break;
                case Rest.Stool: // at the table, their forearms on it
                    a.Hips = new Vector3(0f, Floor.StoolHeight + 0.085f, 0.01f); a.HipsTurn = Q.Euler(3f, 0f, 0f); a.ChestTurn = Q.Euler(11f + breath, 0f, 0f);
                    a.FootL = new Vector3(-0.115f, Frame.Ankle, 0.225f); a.FootR = new Vector3(0.11f, Frame.Ankle, 0.185f);
                    a.FootTurnL = Q.Euler(0f, -10f, 0f); a.FootTurnR = Q.Euler(0f, 12f, 0f);
                    a.KneeL = new Vector3(-0.15f, 0.6f, 1f); a.KneeR = new Vector3(0.15f, 0.6f, 1f);
                    a.HandL = new Vector3(-0.115f, Floor.TableHigh + 0.030f, 0.265f); a.HandR = new Vector3(0.125f, Floor.TableHigh + 0.030f, 0.255f);
                    a.HandTurnL = Palm(new Vector3(0.62f, -0.10f, 0.80f), Vector3.down, false); a.HandTurnR = Palm(new Vector3(-0.55f, -0.10f, 0.84f), Vector3.down, true);
                    a.ElbowL = new Vector3(-1f, -0.55f, -0.25f); a.ElbowR = new Vector3(1f, -0.55f, -0.25f);
                    return a;
                case Rest.Bar: // the same, up there, with their feet on the ring
                {
                    float kick = Mathf.Sin(t * 2.1f), h = Floor.BarHeight;
                    a.Hips = new Vector3(0f, h + 0.085f, 0.01f); a.HipsTurn = Q.Euler(3f, 0f, 0f); a.ChestTurn = Q.Euler(9f + breath, 0f, 0f);
                    a.FootL = new Vector3(-0.085f, h - 0.315f, 0.205f); a.FootR = new Vector3(0.085f, h - 0.315f + 0.012f * Mathf.Max(0f, kick), 0.205f + 0.02f * Mathf.Max(0f, kick));
                    a.FootTurnL = Q.Euler(6f, -9f, 0f); a.FootTurnR = Q.Euler(6f - 8f * Mathf.Max(0f, kick), 9f, 0f);
                    a.KneeL = new Vector3(-0.15f, 0.6f, 1f); a.KneeR = new Vector3(0.15f, 0.6f, 1f);
                    a.HandL = new Vector3(-0.115f, Floor.BarTop + 0.030f, 0.295f); a.HandR = new Vector3(0.125f, Floor.BarTop + 0.030f, 0.285f);
                    a.HandTurnL = Palm(new Vector3(0.62f, -0.10f, 0.80f), Vector3.down, false); a.HandTurnR = Palm(new Vector3(-0.55f, -0.10f, 0.84f), Vector3.down, true);
                    a.ElbowL = new Vector3(-1f, -0.45f, -0.25f); a.ElbowR = new Vector3(1f, -0.45f, -0.25f);
                    return a;
                }
                default:
                    a.Hips = new Vector3(0f, 0.125f, 0f); a.ChestTurn = Q.Euler(9f + breath, 0f, 0f);
                    a.HandL = new Vector3(-0.2f, 0.27f, 0.13f); a.HandR = new Vector3(0.2f, 0.27f, 0.13f);
                    if (style == 0) // knees out, sole to sole
                    {
                        a.FootL = new Vector3(-0.098f, 0.075f, 0.275f); a.FootR = new Vector3(0.098f, 0.075f, 0.275f);
                        a.FootTurnL = Q.Euler(0f, 8f, 80f); a.FootTurnR = Q.Euler(0f, -8f, -80f);
                        a.KneeL = new Vector3(-1f, 0.13f, 0.1f); a.KneeR = new Vector3(1f, 0.13f, 0.1f);
                    }
                    else if (style == 1)
                    {
                        a.FootL = new Vector3(-0.105f, Frame.Ankle, 0.315f); a.FootR = new Vector3(0.115f, Frame.Ankle, 0.35f);
                        a.FootTurnL = Q.Euler(0f, -9f, 0f); a.FootTurnR = Q.Euler(0f, 9f, 0f);
                        a.KneeL = new Vector3(-0.22f, 1f, 0.1f); a.KneeR = new Vector3(0.22f, 1f, 0.1f);
                        a.ChestTurn = Q.Euler(13f + breath, 0f, 0f);
                        a.HandL = new Vector3(-0.195f, 0.36f, 0.2f); a.HandR = new Vector3(0.195f, 0.36f, 0.2f); a.ElbowL = new Vector3(-1f, 0f, -1f); a.ElbowR = new Vector3(1f, 0f, -1f);
                    }
                    else
                    {
                        float tap = Mathf.Sin(t * 5.2f);
                        a.FootL = new Vector3(-0.145f, 0.088f, 0.485f); a.FootR = new Vector3(0.13f, 0.088f, 0.495f);
                        a.FootTurnL = Q.Euler(-72f, -14f, 0f); a.FootTurnR = Q.Euler(-66f + 9f * tap, 14f, 0f);
                        a.KneeL = new Vector3(-0.15f, 1f, 0f); a.KneeR = new Vector3(0.15f, 1f, 0f);
                        a.HipsTurn = Q.Euler(-8f, 0f, 0f); a.ChestTurn = Q.Euler(3f + breath, 0f, 0f);
                    }
                    break;
            }
            a.HandTurnL = Q.Euler(-55f, 14f, 0f); a.HandTurnR = Q.Euler(-55f, -14f, 0f);
            return a;
        }

        /// <summary>The same with a controller in both hands. busy: 0 to 1, how hard they play.</summary>
        static Aim Play(Rest kind, int style, float t, float busy)
        {
            var a = Sit(kind, style, t);
            float jolt = busy * (Mathf.Sin(t * 7.1f) * 0.6f + Mathf.Sin(t * 11.7f) * 0.4f);
            Vector3 pad = kind == Rest.Bar ? new Vector3(0f, Floor.BarTop + 0.095f, 0.285f) : kind == Rest.Couch ? new Vector3(0f, Floor.CouchHeight + 0.275f, 0.225f) : kind == Rest.Beanbag ? style == Up ? new Vector3(0f, Floor.BeanHeight + 0.275f, 0.23f) : new Vector3(0f, 0.64f, 0.125f)
                : style == 0 ? new Vector3(0f, 0.30f, 0.23f) : style == 1 ? new Vector3(0f, 0.43f, 0.26f) : new Vector3(0f, 0.31f, 0.235f);
            pad += new Vector3(jolt * 0.006f, Mathf.Abs(jolt) * 0.006f, 0f);
            float tilt = kind == Rest.Beanbag && style != Up ? -52f : -28f;
            a.Pad = pad; a.PadTurn = Q.Euler(tilt, jolt * 3f, jolt * 5f);
            a.HandL = pad + a.PadTurn * new Vector3(-0.088f, -0.006f, -0.052f); a.HandR = pad + a.PadTurn * new Vector3(0.088f, -0.006f, -0.052f);
            a.HandTurnL = a.PadTurn * Q.Euler(-84f, 26f, 0f) * Q.Euler(0f, -58f, 0f); a.HandTurnR = a.PadTurn * Q.Euler(-84f, -26f, 0f) * Q.Euler(0f, 58f, 0f);
            bool over = kind == Rest.Floor && style == 1; // their knees are up, and their elbows go over those
            a.ElbowL = over ? new Vector3(-1f, -0.1f, -0.45f) : new Vector3(-0.8f, -0.7f, -0.45f); a.ElbowR = over ? new Vector3(1f, -0.1f, -0.45f) : new Vector3(0.8f, -0.7f, -0.45f);
            a.ChestTurn = a.ChestTurn * Q.Euler(3f * busy, jolt * 2f, jolt * 1.6f);
            return a;
        }

        /// <summary>The right hand with a disc between its fingers, coming from above, and the rest of them leaning after it.</summary>
        static Aim Offer(in Aim from, Vector3 disc, float k, bool low)
        {
            var a = from;
            float far = Mathf.Clamp01((disc.z - 0.25f) / 0.25f), lean = low ? Q.Ease(0.42f, 0.66f, disc.z) : 0f;
            a.HipsTurn = Q.Euler(3f + 4f * far + 9f * lean, 0f, 0f);
            a.ChestTurn = from.ChestTurn * Q.Euler(4f * far + 14f * lean, -16f * far + disc.x * 20f, 0f);
            Vector3 fingers = new Vector3(-0.22f, -0.62f, 0.75f).normalized;
            a.HandR = disc - fingers * (Finger - 0.006f) + new Vector3(0.004f, 0.022f, 0f);
            a.HandTurnR = Palm(fingers, new Vector3(-0.75f, -0.45f, -0.35f), true);
            a.ElbowR = Vector3.Lerp(new Vector3(1f, -0.6f, -0.2f), new Vector3(1f, 0.75f, -0.35f), far); // up and out, so that their own arm isn't between them and the rack
            return Aim.Mix(from, a, k);
        }

        /// <summary>At the arcade: the left hand on the ball of the stick, the right one on the buttons, and a little too close to the screen.</summary>
        static Aim Arcade(float t, float clock, Vector2 stick, bool fires)
        {
            var a = Stand(t);
            stick = Vector2.ClampMagnitude(stick, 1f);
            float tap = fires ? 0.5f + 0.5f * Mathf.Sin(t * 34f) : 0f;
            a.Hips += new Vector3(stick.x * 0.012f, 0f, 0.015f);
            a.HipsTurn = Q.Euler(5f, 0f, -stick.x * 2f); a.ChestTurn = Q.Euler(11f + Mathf.Sin(t * 1.9f), 0f, -stick.x * 5f); a.HeadTurn = Q.Euler(0f, 0f, -stick.x * 4f);
            a.FootL = new Vector3(-0.125f, Frame.Ankle, 0.045f); a.FootR = new Vector3(0.12f, Frame.Ankle, -0.055f);
            Vector3 ball = OnPanel(Floor.StickBall) + new Vector3(stick.x, 0f, stick.y) * 0.022f, keys = OnPanel(Floor.ArcadeButtons);
            Vector3 fingers = new Vector3(0.10f, -0.42f, 0.90f).normalized;
            a.HandL = ball - fingers * 0.045f + new Vector3(0f, 0.024f, 0f); a.HandTurnL = Palm(fingers, new Vector3(0f, -0.9f, -0.42f), false);
            fingers = new Vector3(-0.22f, -0.36f, 0.90f).normalized;
            a.HandR = keys - fingers * 0.062f + new Vector3(0f, 0.030f - 0.010f * tap, 0f); a.HandTurnR = Palm(fingers, new Vector3(0f, -0.92f, -0.36f), true);
            a.ElbowL = new Vector3(-0.8f, -0.8f, -0.4f); a.ElbowR = new Vector3(0.8f, -0.8f, -0.4f);
            return Aim.Mix(Stand(t), a, Q.Ease(0f, 0.4f, clock));
        }

        /// <summary>A place on the cabinet, for whoever stands in front of it.</summary>
        static Vector3 OnPanel(Vector3 p)
        {
            Vector2 at = Floor.Turned(new Vector2(p.x, p.z) - Floor.ArcadeStand, -Floor.ArcadeFace);
            return new Vector3(at.x, p.y, at.y);
        }

        static Aim Cheer(in Aim from, float t, float k)
        {
            var a = from;
            float pump = Mathf.Sin(t * 12f) * 0.04f;
            Vector3 chest = a.Hips + a.HipsTurn * new Vector3(0f, Frame.Waist, 0f);
            a.HandL = chest + new Vector3(-0.27f, 0.50f + pump, 0.05f); a.HandR = chest + new Vector3(0.27f, 0.50f - pump, 0.05f);
            a.HandTurnL = Q.Euler(0f, 0f, -165f); a.HandTurnR = Q.Euler(0f, 0f, 165f);
            a.ElbowL = new Vector3(-1f, -0.5f, 0f); a.ElbowR = new Vector3(1f, -0.5f, 0f);
            a.HeadTurn = Q.Euler(-14f, 0f, Mathf.Sin(t * 6f) * 6f) * a.HeadTurn;
            a.PadTurn = Q.Euler(-90f, 0f, 0f);
            a = Aim.Swing(from, a, k);
            a.Pad = a.HandR + Vector3.Lerp(from.Pad - from.HandR, new Vector3(0f, 0.06f, 0.02f), k);
            return a;
        }

        static Aim Sulk(in Aim from, float t, float k)
        {
            var a = from;
            // Shoulders forward, and the hands go with them.
            Quaternion over = a.ChestTurn * Q.Euler(13f, 0f, 0f), by = over * Quaternion.Inverse(a.ChestTurn);
            Vector3 waist = a.Hips + a.HipsTurn * new Vector3(0f, Frame.Waist, 0f);
            a.HandL = waist + by * (a.HandL - waist); a.HandR = waist + by * (a.HandR - waist); a.Pad = waist + by * (a.Pad - waist);
            a.ChestTurn = over;
            a.HeadTurn = a.HeadTurn * Q.Euler(26f, Mathf.Sin(t * 3.4f) * 14f, 0f);
            return Aim.Mix(from, a, k);
        }

        /// <summary>The couch is higher than they're used to: up over its edge, or off it. dip: their knees bend first.</summary>
        static void Hop(ref Aim a, float k, float high, float dip)
        {
            float up = Mathf.Sin(k * Mathf.PI) * high;
            a.Hips.y += up - dip; a.HandL.y += up - dip; a.HandR.y += up - dip;
            a.FootL.y += up; a.FootR.y += up;
        }

        /// <summary>Onto a stool at the bar from behind it, or off it again: up with both feet over the seat, and the hands help.</summary>
        static void Vault(ref Aim a, float k)
        {
            float up = Mathf.Sin(k * Mathf.PI), hips = 0.20f * up;
            a.Hips.y += hips;
            a.HandL = Vector3.Lerp(a.HandL, a.Hips + new Vector3(-0.24f, 0.10f, 0.16f), up); a.HandR = Vector3.Lerp(a.HandR, a.Hips + new Vector3(0.24f, 0.10f, 0.16f), up);
            a.FootL += new Vector3(-0.06f, 0.52f, 0.13f) * up; a.FootR += new Vector3(0.06f, 0.52f, 0.13f) * up;
            a.KneeL = Vector3.Lerp(a.KneeL, new Vector3(-0.5f, 1f, 0.5f), up); a.KneeR = Vector3.Lerp(a.KneeR, new Vector3(0.5f, 1f, 0.5f), up);
        }

        // ---- all of it together

        /// <summary>
        /// t: seconds on any clock, a little different for each guest. busy: how hard they press buttons. eyes: where they
        /// look, in the room.
        /// </summary>
        public void Take(Guest g, float t, float busy, Vector3 eyes)
        {
            Aim a;
            PadShown = Angry = Spoon = BoxShown = false;
            Treat = Food.None;
            Mouth = Mouth.Smile;
            LongL = LongR = 1f;
            shrug = Vector3.zero;
            Slim = 1f;
            var seat = g.Seat >= 0 ? Floor.Seats[g.Seat] : default;
            if (Laden && seat.Kind == Rest.Beanbag) seat.Style = Up;
            float glance = 1f;
            switch (g.Now)
            {
                case Doing.Greeting:
                    a = Aim.Mix(Walk(t, g.Steps, g.Pace), Hello(t, g.Clock), Q.Ease(0f, 0.15f, g.Clock)); // their arm is still down
                    a = Aim.Swing(a, Stand(t), Q.Ease(Guest.GreetTime - 0.45f, Guest.GreetTime, g.Clock));
                    if (g.Clock < 1.5f) Mouth = Mouth.Grin;
                    break;
                case Doing.Sitting:
                {
                    float k = Guest.Seated(g.Clock);
                    a = Aim.Mix(Stand(t), Sit(seat.Kind, seat.Style, t), k);
                    if (seat.Kind == Rest.Stool) Hop(ref a, k, 0.07f, 0f);
                    if (seat.Kind == Rest.Bar) Vault(ref a, k);
                    if (seat.Kind == Rest.Couch) Hop(ref a, k, 0.13f, 0.05f * Mathf.Sin(Mathf.Clamp01(g.Clock / (Guest.SitTime * 0.32f)) * Mathf.PI));
                    a.HipsTurn = a.HipsTurn * Q.Euler(18f * Mathf.Sin(k * Mathf.PI), 0f, 0f); a.ChestTurn = a.ChestTurn * Q.Euler(22f * Mathf.Sin(k * Mathf.PI), 0f, 0f);
                    break;
                }
                case Doing.Rising:
                {
                    float k = Q.Ease(g.Clock / Guest.RiseTime);
                    a = Aim.Mix(Sit(seat.Kind, seat.Style, t), Stand(t), k);
                    if (seat.Kind == Rest.Couch || seat.Kind == Rest.Stool) Hop(ref a, k, 0.07f, 0f);
                    if (seat.Kind == Rest.Bar) Vault(ref a, 1f - k);
                    a.ChestTurn = a.ChestTurn * Q.Euler(24f * Mathf.Sin(k * Mathf.PI), 0f, 0f);
                    break;
                }
                case Doing.Seated:
                    a = Sit(seat.Kind, seat.Style, t);
                    if (seat.Kind == Rest.Stool && Low) { a.HandL += new Vector3(-0.062f, 0f, -0.035f); a.HandR += new Vector3(0.062f, 0f, -0.035f); } // clear of the board
                    if (seat.Kind == Rest.Stool && Lift > 0f) a = Offer(a, Disc, Q.Ease(Lift), Low);
                    break;
                case Doing.Unpacking: a = Unpack(seat.Kind, seat.Style, t, g.Clock); glance = Watches.At(g.Clock); PadShown = g.Holding; break;
                case Doing.Linked: a = Play(seat.Kind, seat.Style, t, busy * Q.Ease(0f, 0.8f, g.Clock)); PadShown = true; break;
                case Doing.Packing: a = Pack(seat.Kind, seat.Style, t, g.Clock); PadShown = g.Holding; break;
                case Doing.Dressing: a = OnHips(t, g.Clock); glance = 0.35f; break;
                case Doing.Arcade: a = Arcade(t, g.Clock, Stick, Fires); break;
                case Doing.Pool: a = AtTable(Walk(t, g.Steps, g.Pace), t); glance = 1f - 0.35f * Q.Ease(Aims); break;
                case Doing.Snacking: a = Eat(g, t, out glance); break;
                case Doing.Reading: a = Lean(Walk(t, g.Steps, g.Pace), t, g.Clock, g.Tip); break;
                case Doing.Closing: a = Lean(Stand(t), t, (1f - g.Clock / Guest.CloseTime) * Guest.LeanTime, g.Tip); break;
                case Doing.Mailing: a = Mail(Walk(t, g.Steps, g.Pace), t, g.Clock); glance = 1f - Q.Ease(0f, 0.3f, g.Clock); break;
                case Doing.Wormhole: a = Worm(t, g, out glance); break;
                case Doing.Fetching: a = Fetch(t, g); glance = g.Clock > 0f ? 0.3f : 1f; break;
                case Doing.Unboxing: a = Unbox(t, g.Clock); glance = Q.Ease(Guest.OpenedAt, Guest.OpenedAt + 0.4f, g.Clock); if (g.Clock > Guest.OpenedAt - 0.5f) Mouth = g.Clock > Guest.OpenedAt ? Mouth.Grin : Mouth.Oh; break;
                case Doing.Climbing: case Doing.Descending: a = Climb(g, t); glance = g.Clock > 0f ? 0.3f : 1f; break;
                default: a = Walk(t, g.Steps, g.Pace); break;
            }
            if (!g.Down) Duck(ref a, g.Low);
            After(ref a, g, t);
            Shoot(ref a, g, t);
            float mood = Felt(g.Mood, t);
            if (mood > 0f) { a = Cheer(a, t, Q.Ease(mood)); Mouth = Mouth.Grin; }
            else if (mood < 0f) { a = Sulk(a, t, Q.Ease(-mood)); Mouth = Mouth.Oh; }

            if (!g.Down) Gesture(ref a, g, ref glance);

            // Head and shoulders turn to what they look at, as far as a neck lets them.
            Vector3 to = eyes - (g.Climbs || Floor.InAttic(g.At) ? g.Feet : Floor.World(g.At, Floor.Below(g.At) || Treehouse.In(g.At) ? Floor.Step(g.At.x, g.At.y) : 0f)) - new Vector3(0f, a.Hips.y + 0.55f, 0f);
            float yaw = Mathf.Repeat(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg - g.Turn + 180f, 360f) - 180f, pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            glance *= 1f - Q.Ease(95f, 150f, Mathf.Abs(yaw)); // not behind them
            yaw = Mathf.Clamp(yaw, -72f, 72f) * glance; pitch = Mathf.Clamp(pitch, -25f, 25f) * glance;
            a.ChestTurn = Q.Axis(yaw * 0.24f, 0f, 1f, 0f) * a.ChestTurn;
            a.HeadTurn = Q.Axis(yaw, 0f, 1f, 0f) * Q.Axis(pitch, 1f, 0f, 0f) * a.HeadTurn;

            if (g.Side >= 0 && g.Now == Doing.Seated) // short arms get to the far columns too
            {
                Vector3 shoulder = a.Hips + a.HipsTurn * new Vector3(0f, Frame.Waist, 0f) + a.ChestTurn * new Vector3(Frame.ShoulderOut, Frame.Shoulder, 0f);
                float over = Own && g.Mood == 0f ? Q.Ease(Lift) * Q.Ease(Floor.TableHigh + 0.06f, Floor.TableHigh + 0.3f, Disc.y) : 0f;
                shrug = new Vector3(0.09f, 0.13f, 0.02f) * over;
                a.ElbowR = Vector3.Lerp(a.ElbowR, new Vector3(0.75f, 0.8f, 0.1f), over);
                Stretch(shoulder + shrug, a.HandR, out LongR);
                LongR *= 1f + 0.07f * over;
                Slim = 1f - 0.3f * over;
            }

            float blink = Mathf.Repeat(t * 0.31f, 1f) * 3.2f;
            if (Mathf.Repeat(Mathf.Floor(t * 0.31f) * 0.618f, 1f) > 0.6f && blink > 0.3f) blink -= 0.26f;
            Eyes = blink < 0.13f ? 0.12f + 0.88f * Mathf.Abs(blink / 0.065f - 1f) : 1f;
            if (g.Now == Doing.Wormhole && g.Clock > 0f) Eyes = Stares(g.Clock);
            if (Flows) Flow(ref a, g, t);
            Solve(a);
        }

        /// <summary>From what the body aims for to where every limb is.</summary>
        void Solve(Aim a)
        {
            Set(Limb.Hips, a.Hips, a.HipsTurn);
            Vector3 waist = a.Hips + a.HipsTurn * new Vector3(0f, Frame.Waist, 0f), neck = waist + a.ChestTurn * new Vector3(0f, Frame.Neck, 0f);
            Set(Limb.Chest, waist, a.ChestTurn);
            Set(Limb.Head, neck, a.HeadTurn);
            Vector3 left = waist + a.ChestTurn * new Vector3(-Frame.ShoulderOut, Frame.Shoulder, 0f), right = waist + a.ChestTurn * new Vector3(Frame.ShoulderOut, Frame.Shoulder, 0f) + shrug;
            float longL = LongL, longR = LongR;
            if (Mask != null && !Own) // whoever looks out of it has no need of it
                Bring(ref a, Clear(false, neck, a.HeadTurn, left, ref a.HandL, a.HandTurnL, ref a.ElbowL, ref longL), Clear(true, neck, a.HeadTurn, right, ref a.HandR, a.HandTurnR, ref a.ElbowR, ref longR));
            ArmL = longL; ArmR = longR;
            if (eases) { Ease(left, ref a.HandL, a.ElbowL, ref a.HandTurnL); Ease(right, ref a.HandR, a.ElbowR, ref a.HandTurnR); }
            Reach(left, a.HandL, Steady(0, a.ChestTurn, a.HandL - left, a.ElbowL), Frame.Arm * longL, Frame.Fore * longL, -1f, Limb.ArmL, Limb.ForeL, Limb.HandL, a.HandTurnL);
            Reach(right, a.HandR, Steady(1, a.ChestTurn, a.HandR - right, a.ElbowR), Frame.Arm * longR, Frame.Fore * longR, -1f, Limb.ArmR, Limb.ForeR, Limb.HandR, a.HandTurnR);
            for (int side = 0; side < 2; side++) Turn[(int)Limb.HandL + side] = Eased(side, Turn[(int)Limb.ForeL + side], Turn[(int)Limb.HandL + side]);
            Reach(a.Hips + a.HipsTurn * new Vector3(-Frame.HipOut, -Frame.HipDown, 0f), a.FootL, a.KneeL, Frame.Thigh, Frame.Shin, 1f, Limb.ThighL, Limb.ShinL, Limb.FootL, a.FootTurnL);
            Reach(a.Hips + a.HipsTurn * new Vector3(Frame.HipOut, -Frame.HipDown, 0f), a.FootR, a.KneeR, Frame.Thigh, Frame.Shin, 1f, Limb.ThighR, Limb.ShinR, Limb.FootR, a.FootTurnR);
            Set(Limb.Pad, a.Pad, a.PadTurn);
        }

        void Set(Limb limb, Vector3 at, Quaternion turn) { At[(int)limb] = at; Turn[(int)limb] = turn; }

        /// <summary>Two bones from a joint to a goal. pole: which way the middle joint points; front: 1 if that's the limb's front (a knee), -1 if its back (an elbow).</summary>
        void Reach(Vector3 from, Vector3 goal, Vector3 pole, float upper, float lower, float front, Limb first, Limb second, Limb end, Quaternion endTurn)
        {
            Bend(from, goal, pole, upper, lower, front, out Vector3 joint, out Vector3 tip, out Quaternion one, out Quaternion two);
            Set(first, from, one);
            Set(second, joint, two);
            Set(end, tip, endTurn);
        }

        internal static void Bend(Vector3 from, Vector3 goal, Vector3 pole, float upper, float lower, float front, out Vector3 joint, out Vector3 tip, out Quaternion first, out Quaternion second)
        {
            Vector3 way = goal - from;
            float far = Mathf.Clamp(way.magnitude, Mathf.Abs(upper - lower) + 0.02f, (upper + lower) * 0.998f);
            Vector3 dir = way.sqrMagnitude > 1e-8f ? way.normalized : Vector3.down;
            Vector3 side = pole - dir * Vector3.Dot(pole, dir);
            side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.Cross(dir, Vector3.right).normalized;
            float along = (far * far + upper * upper - lower * lower) / (2f * far), out_ = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            joint = from + dir * along + side * out_; tip = from + dir * far;
            first = Q.Look(Facing(joint - from, side, front), from - joint);
            second = Q.Look(Facing(tip - joint, side, front), joint - tip);
        }

        static Vector3 Facing(Vector3 bone, Vector3 side, float front)
        {
            bone = bone.normalized;
            Vector3 f = side - bone * Vector3.Dot(side, bone);
            return (f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward) * front;
        }
    }
}
