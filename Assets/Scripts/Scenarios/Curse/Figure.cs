using UnityEngine;

namespace Cursed
{
    /// <summary>What walks: far too tall, in a gown that was white once, with its hair over its face. Stands at the origin and looks along z.</summary>
    public sealed class Figure : Rig
    {
        const int Hips = 0, Chest = 1, Neck = 2, Head = 3, Jaw = 4, Hem = 5, Hems = 8, HairF = Hem + Hems, HairB = HairF + 1, UpperL = HairB + 1, PalmL = UpperL + 2, UpperR = PalmL + HandBones, PalmR = UpperR + 2, Count = PalmR + HandBones;
        const float HipHeight = 1.16f, Upper = 0.42f, Fore = 0.43f, Long = 1.75f;
        static readonly Vector3 Shoulder = new Vector3(0.152f, 0.485f, -0.015f);

        static readonly Color Skin = new Color(0.58f, 0.575f, 0.52f), Gown = new Color(0.52f, 0.50f, 0.44f), Hair = new Color(0.045f, 0.040f, 0.042f);

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Color C(float r, float g, float b) => new Color(r, g, b);
        static float Bump(float x, float y, float cx, float cy, float w, float h) => Mathf.Exp(-(Mathf.Pow((x - cx) / w, 2f) + Mathf.Pow((y - cy) / h, 2f)));

        public Figure() : base(Count)
        {
            var c = Shape;
            Rest[Hips] = Pose.Turn(V(0f, HipHeight, 0f), 0f);
            for (int i = 0; i < Hems; i++) Rest[Hem + i] = Rest[Hips];
            Rest[Chest] = Rest[Hips].On(V(0f, 0.16f, 0f));
            Rest[Neck] = Rest[Chest].On(V(0f, 0.58f, -0.02f));
            Rest[Head] = Rest[Neck].On(V(0f, 0.11f, 0.015f));
            Rest[Jaw] = Rest[Head].On(V(0f, 0.075f, 0.02f));
            Rest[HairF] = Rest[HairB] = Rest[Head].On(V(0f, 0.10f, 0f));

            Dress(c);
            Face(c);
            for (int side = -1; side <= 1; side += 2) Limb(c, side);
            Locks(c);
            c.Hang = null;
            // The face comes out of the dark without a forehead.
            for (int i = 0; i < c.Points.Count; i++)
            {
                float gone = Mathf.SmoothStep(0f, 1f, (c.Points[i].y - 2.13f) / 0.08f);
                if (gone <= 0f || c.Paint[i].z == (float)Stuff.Eye) continue;
                var k = c.Colors[i];
                float left = Mathf.Pow(1f - 0.97f * gone, 0.45f);
                c.Colors[i] = new Color(k.r * left, k.g * left, k.b * left, k.a);
            }
        }

        void Dress(Carpenter c)
        {
            c.Place = Pose.None;
            c.Hang = p =>
            {
                float y = p.y - HipHeight;
                if (y > 0.02f) return new Weight(Hips, Chest, (y - 0.06f) / 0.2f);
                // Each part of the hem swings by itself.
                float on = Mathf.SmoothStep(0f, 1f, (0.02f - y) / 0.75f), a = Mathf.Repeat(Mathf.Atan2(p.z, p.x) / (Mathf.PI * 2f), 1f) * Hems;
                int k = Mathf.FloorToInt(a) % Hems;
                float t = Mathf.SmoothStep(0f, 1f, a - Mathf.Floor(a));
                return new Weight { A = Hips, B = (byte)(Hem + k), C = (byte)(Hem + (k + 1) % Hems), OnA = 1f - on, OnB = on * (1f - t), OnC = on * t };
            };
            c.Use(Stuff.Cloth, Gown, 0f, 0.3f);
            Color Dirt(float u, float v)
            {
                // Black water has soaked into it from below.
                float y = v * 1.95f, a = u * Mathf.PI * 2f, line = 0.36f + 0.16f * Mathf.Sin(a * 3f + 1f) + 0.09f * Mathf.Sin(a * 11f) + 0.05f * Mathf.Sin(a * 29f + 2f);
                var k = Color.Lerp(C(0.09f, 0.08f, 0.07f), Gown, Mathf.SmoothStep(0f, 1f, (y - line + 0.22f) / 0.5f));
                float spill = Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(u * 360f, 90f) / 14f, 2f)) * Mathf.Clamp01((y - 0.7f) * 1.2f) * (0.6f + 0.4f * Mathf.Sin(u * 300f)); // and from the mouth
                k = Color.Lerp(k, C(0.075f, 0.04f, 0.035f), 0.8f * spill);
                k.a = 0f;
                return k;
            }
            c.Skin(88, 46, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, x = Mathf.Cos(a), z = Mathf.Sin(a), y = Mathf.Pow(v, 0.9f) * 1.93f;
                float wide = Visitor.Curve(y, 0f, 0.44f, 0.55f, 0.29f, 1.02f, 0.165f, 1.32f, 0.108f, 1.62f, 0.135f, 1.78f, 0.172f, 1.86f, 0.11f, 1.93f, 0.05f);
                float deep = Visitor.Curve(y, 0f, 0.42f, 0.55f, 0.26f, 1.02f, 0.135f, 1.32f, 0.085f, 1.62f, 0.105f, 1.78f, 0.088f, 1.86f, 0.07f, 1.93f, 0.05f);
                float low = Mathf.Clamp01(1.15f - y), fold = (0.052f * Mathf.Sin(a * 11f + 0.7f * Mathf.Sin(y * 3f)) + 0.026f * Mathf.Sin(a * 23f + 2f)) * low + 0.0045f * Mathf.Sin(a * 14f + y * 9f);
                // The hem is in rags, and there is a train.
                float rag = v < 0.12f ? (1f - v / 0.12f) * (0.10f * Carpenter.Odd(Mathf.Floor(u * 44f), 3f) + 0.07f * (0.5f + 0.5f * Mathf.Sin(a * 9f))) : 0f, train = z < 0f ? 0.26f * low * low * -z : 0f;
                return V(x * (wide + fold), 0.015f + y + rag, z * (deep + fold + train) - 0.015f);
            }, Dirt, 2.4f, 1.9f, both: true);
            // Loose strips round the waist and the breast.
            for (int i = 0; i < 9; i++)
            {
                float o = Carpenter.Odd(i, 8f), a0 = i * 2.2f, y0 = 1.28f + 0.45f * Carpenter.Odd(i, 9f), len = 0.18f + 0.26f * o;
                c.Skin(3, 9, false, (u, v) =>
                {
                    float a = a0 + (u - 0.5f) * 0.32f * (1f - 0.7f * v), y = y0 - v * len, r = Mathf.Lerp(0.145f, 0.23f, Mathf.Clamp01((1.62f - y) * 1.1f)) + 0.012f * Mathf.Sin(v * 7f + i);
                    return V(Mathf.Cos(a) * r * 1.12f, y, Mathf.Sin(a) * r * 0.9f - 0.015f);
                }, null, 0.1f, len, both: true);
            }
        }

        void Face(Carpenter c)
        {
            c.Hang = p => new Weight(Chest, Neck, (p.y - (HipHeight + 0.68f)) / 0.07f);
            c.Place = Pose.None;
            c.Use(Stuff.Skin, Skin, 0.25f);
            // A long neck with sinews in it.
            c.Skin(24, 10, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, x = Mathf.Cos(a), z = Mathf.Sin(a), y = HipHeight + 0.655f + v * 0.17f, r = Visitor.Curve(v, 0f, 0.075f, 0.35f, 0.043f, 1f, 0.038f);
                r += 0.007f * Mathf.Exp(-Mathf.Pow((Mathf.Abs(x) - 0.55f) * 6f, 2f)) * (z > 0f ? 1f : 0f);
                return V(x * r, y, z * r - 0.02f - v * 0.026f);
            });
            const float mid = 0.105f;
            c.Place = Rest[Head].On(V(0f, mid, 0.025f));
            c.Hang = p => { var q = p - c.Place.At; return new Weight(Head, Jaw, Mathf.Clamp01((-0.062f - q.y) / 0.03f) * Mathf.Clamp01((q.z + 0.02f) / 0.05f)); };
            // The mouth hangs open much too far, and there are only holes for eyes.
            Vector3 At(float u, float v)
            {
                float a = v * Mathf.PI, b = u * Mathf.PI * 2f, x = Mathf.Sin(a) * Mathf.Cos(b), y = -Mathf.Cos(a), z = Mathf.Sin(a) * Mathf.Sin(b), low = Mathf.Clamp01(-y);
                var p = V(x * (0.074f - 0.030f * low * low), y * (y < 0f ? 0.158f : 0.122f), z * (z > 0f ? 0.086f : 0.098f) + 0.010f * low);
                if (z < 0f) return p;
                float ax = Mathf.Abs(p.x), f = Mathf.Clamp01(z * 3f);
                p.z += f * (0.014f * Bump(p.x, p.y, 0f, -0.016f, 0.009f, 0.017f) + 0.010f * Bump(p.x, p.y, 0f, 0.012f, 0.007f, 0.024f) - 0.034f * Bump(ax, p.y, 0.031f, 0.020f, 0.0165f, 0.0185f) + 0.008f * Bump(ax, p.y, 0.030f, 0.050f, 0.024f, 0.009f)
                    + 0.009f * Bump(ax, p.y, 0.046f, -0.014f, 0.013f, 0.014f) - 0.012f * Bump(ax, p.y, 0.045f, -0.058f, 0.014f, 0.03f) - 0.052f * Mouth(p) + 0.006f * Bump(p.x, p.y, 0f, -0.137f, 0.018f, 0.012f));
                return p;
            }
            c.Skin(60, 60, true, At, (u, v) =>
            {
                var p = At(u, v);
                var k = Skin;
                float veins = Mathf.Abs(Mathf.Sin(p.x * 90f + 3f * Mathf.Sin(p.y * 50f)) * Mathf.Sin(p.y * 70f + 4f * Mathf.Sin(p.x * 60f)));
                k = Color.Lerp(k, C(0.24f, 0.25f, 0.26f), 0.35f * Mathf.Clamp01(1f - veins * 9f));
                if (p.z > 0f)
                {
                    float ax = Mathf.Abs(p.x), hole = Bump(ax, p.y, 0.031f, 0.019f, 0.021f, 0.022f), m = Mouth(p);
                    k = Color.Lerp(k, C(0.12f, 0.085f, 0.085f), Mathf.Clamp01(1.1f * Bump(ax, p.y, 0.031f, 0.012f, 0.032f, 0.038f)));
                    k = Color.Lerp(k, C(0.004f, 0.003f, 0.003f), Mathf.Clamp01(hole * 2.6f - 0.6f));
                    k = Color.Lerp(k, C(0.10f, 0.04f, 0.04f), Mathf.Clamp01(m * 3f));
                    k = Color.Lerp(k, C(0.006f, 0.003f, 0.003f), Mathf.Clamp01(m * 2.4f - 0.7f));
                    // Something black has run from all of them.
                    float run = Mathf.Max(Bump(ax, 0f, 0.029f + 0.003f * Mathf.Sin(p.y * 90f), 0f, 0.0035f, 1f), Bump(ax, 0f, 0.037f, 0f, 0.002f, 1f)) * (p.y < 0.01f ? Mathf.Clamp01(1f + p.y * 7f) : 0f);
                    k = Color.Lerp(k, C(0.012f, 0.010f, 0.010f), run * 0.9f);
                    k = Color.Lerp(k, C(0.012f, 0.008f, 0.008f), Mathf.Clamp01(-(p.y + 0.105f) * 20f) * Bump(ax, 0f, 0.008f, 0f, 0.012f, 1f) * 0.8f);
                }
                k.a = 0.3f;
                return k;
            });
            // Teeth, long and thin, and not enough of them.
            c.Use(Stuff.Plain, C(0.50f, 0.44f, 0.30f), 0.55f);
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 9; i++)
                {
                    if ((i * 7 + row * 3) % 8 == 2) continue;
                    float t = (i - 4f) / 4f, x = t * 0.019f, top = row == 0 ? -0.049f - 0.006f * t * t : -0.112f + 0.007f * t * t, len = (row == 0 ? -1f : 1f) * (0.012f + 0.006f * Carpenter.Odd(i, row));
                    c.Hang = _ => new Weight(row == 0 ? Head : Jaw);
                    c.Bend(new[] { V(x, top - len * 0.25f, 0.080f - 0.008f * t * t), V(x * 0.98f, top + len * 0.4f, 0.082f - 0.009f * t * t), V(x * 0.94f, top + len, 0.079f - 0.009f * t * t) }, new[] { 0.0021f, 0.0019f, 0.0006f }, 5, 2);
                }
            // Deep in the holes, two points of light.
            c.Hang = _ => new Weight(Head);
            c.Use(Stuff.Eye, C(0.95f, 0.98f, 0.92f), 0.9f);
            for (int s = -1; s <= 1; s += 2) c.Ball(V(s * 0.0305f, 0.0185f, 0.0600f), V(0.0042f, 0.0042f, 0.0042f), 10, 7);
        }

        static float Mouth(Vector3 p) => Mathf.Clamp01(1.25f - Mathf.Pow(p.x / 0.0215f, 2f) - Mathf.Pow((p.y + 0.080f) / 0.040f, 2f));

        void Limb(Carpenter c, int side)
        {
            int upper = side < 0 ? UpperL : UpperR, fore = upper + 1, palm = upper + 2;
            Rest[upper] = Pose.Along(Rest[Chest].Out(V(Shoulder.x * side, Shoulder.y, Shoulder.z)), Vector3.down, V(side, 0f, 0f));
            Rest[fore] = Rest[upper].On(V(0f, 0f, Upper));
            Rest[palm] = Rest[fore].On(V(0f, 0f, Fore));
            Hand(palm, side, Skin, Long, 0.92f, claws: true);
            int first = c.Points.Count;
            c.Place = Rest[upper];
            c.Hang = Chain(Rest[upper], new[] { Upper, Upper + Fore }, new[] { upper, fore, palm }, 0.03f);
            c.Use(Stuff.Skin, Skin, 0.25f);
            c.Tube(new[] { V(0f, 0f, -0.02f), V(0f, 0f, 0.1f), V(0f, 0f, 0.3f), V(0f, 0f, Upper - 0.03f), V(0f, 0f, Upper), V(0f, 0f, Upper + 0.04f), V(0f, 0f, Upper + 0.14f), V(0f, 0f, Upper + 0.32f), V(0f, 0f, Upper + Fore - 0.02f), V(0f, 0f, Upper + Fore + 0.015f) }, new[] { 0.045f, 0.036f, 0.028f, 0.030f, 0.033f, 0.030f, 0.031f, 0.022f, 0.0215f, 0.022f }, 14, 0.85f);
            Creep(first, Rest[palm]);
            // Wide sleeves, torn off somewhere below the elbow.
            c.Hang = Chain(Rest[upper], new[] { Upper }, new[] { upper, fore }, 0.09f);
            c.Use(Stuff.Cloth, Gown, 0f, 0.35f);
            c.Skin(36, 18, true, (u, v) =>
            {
                float a = -u * Mathf.PI * 2f, z = Mathf.Lerp(-0.055f, 0.62f, v), rag = v > 0.8f ? (v - 0.8f) * 5f * (0.16f * Carpenter.Odd(Mathf.Floor(u * 13f), side + 4f) - 0.05f) : 0f;
                float r = Visitor.Curve(z, -0.055f, 0.002f, -0.035f, 0.040f, 0.01f, 0.058f, 0.12f, 0.055f, 0.4f, 0.062f, 0.62f, 0.10f), fold = 0.10f * Mathf.Sin(a * 6f + z * 6f) + 0.05f * Mathf.Sin(a * 13f);
                r *= 1f + fold * Mathf.Clamp01(z * 4f + 0.2f);
                return V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z + rag);
            }, null, 0.5f, 0.66f, both: true);
        }

        void Locks(Carpenter c)
        {
            // Hair, parted on one side: over most of the face, over the shoulders, and down the back.
            c.Place = Pose.None;
            var mid = Rest[Head].Out(V(0f, 0.115f, 0.02f));
            const int strands = 150;
            for (int i = 0; i < strands; i++)
            {
                float o = Carpenter.Odd(i, 1f), q = Carpenter.Odd(i, 2f), b = i * 2.39996f, front = Mathf.Sin(b), across = Mathf.Cos(b);
                // It hangs to both sides of the face, all but a lock or two.
                if (front > 0.5f && Mathf.Abs(across) < 0.54f && i % 13 != 0) continue;
                float tilt = 0.08f + 1.05f * Mathf.Sqrt(q), len = (front > 0f ? 0.50f : 0.72f) + 0.28f * o;
                var n = V(Mathf.Sin(tilt) * across, Mathf.Cos(tilt), Mathf.Sin(tilt) * front);
                Vector3 root = mid + V(n.x * 0.076f, n.y * 0.120f, n.z * 0.096f), edge = V(across * (0.088f + 0.016f * o), 0f, front * (front > 0f ? 0.100f : 0.150f));
                var path = new Vector3[8]; var radii = new float[8];
                for (int k = 0; k < 8; k++)
                {
                    float t = k / 7f;
                    // Round the skull, then straight down, spreading over the shoulders.
                    float round = Mathf.Clamp01(t * 3.2f);
                    var over = V(Mathf.Sin(Mathf.Lerp(tilt, 1.57f, round)) * across * (0.080f + 0.014f * round), Mathf.Cos(Mathf.Lerp(tilt, 1.57f, round)) * 0.122f, Mathf.Sin(Mathf.Lerp(tilt, 1.57f, round)) * front * (front > 0f ? 0.094f : 0.104f));
                    float fall = Mathf.Max(0f, t - 0.3f) / 0.7f, wide = fall * fall;
                    path[k] = mid + over + V(edge.x * wide * 0.9f + 0.016f * Mathf.Sin(i * 1.7f + t * 6f) * fall, -fall * len, edge.z * (front > 0f ? 0.35f * wide : 0.75f * Mathf.Sqrt(fall)) + 0.012f * Mathf.Sin(i * 2.9f + t * 5f) * fall);
                    radii[k] = Mathf.Lerp(0.0105f, 0.0016f, t * t) * (0.7f + 0.6f * o);
                }
                path[0] = root - n * 0.004f;
                int swing = front > 0f ? HairF : HairB;
                c.Hang = p => new Weight(Head, swing, Mathf.SmoothStep(0f, 1f, (mid.y - 0.02f - p.y) / 0.35f));
                c.Use(Stuff.Hair, Color.Lerp(Hair, C(0.10f, 0.095f, 0.10f), 0.4f * Carpenter.Odd(i, 5f)), 0.55f);
                c.Bend(path, radii, 5, 2, 0.45f, n);
            }
            // The top of the head.
            c.Hang = _ => new Weight(Head);
            c.Use(Stuff.Hair, Hair, 0.5f);
            c.Place = Rest[Head].On(V(0f, 0.115f, 0.02f));
            c.Skin(36, 14, true, (u, v) =>
            {
                float b = u * Mathf.PI * 2f, x = Mathf.Cos(b), z = Mathf.Sin(b), start = z > 0f ? 0.74f : 0.30f, a = Mathf.Lerp(start, 0.999f, v) * Mathf.PI, k = 1.02f + 0.02f * Mathf.Sin(b * 19f);
                return V(Mathf.Sin(a) * x * 0.078f * k, -Mathf.Cos(a) * 0.121f * k, Mathf.Sin(a) * z * 0.099f * k);
            }, null, 0.4f, 0.3f);
        }

        // ---------------------------------------------------------------- moving

        /// <summary>What moves it. Directions are as it sees them.</summary>
        public struct Mood
        {
            /// <summary>Seconds, how far it's walked (in steps), metres a second, and how that has been a moment ago.</summary>
            public float Time, Steps;
            public Vector2 Going, Trail;
            /// <summary>0 to 1: how far its arms are out, and how far its mouth is open.</summary>
            public float Reach, Scream;
            /// <summary>The way to the eyes of whoever it's after, when it's close enough to look at them: up in degrees, and the height to reach for.</summary>
            public float Up, Height;
        }

        /// <summary>A number that stays the same for a while and then jumps, -1 to 1.</summary>
        static float Jerk(float t, float seed)
        {
            float i = Mathf.Floor(t), into = (t - i) * 9f;
            return Mathf.Lerp(Carpenter.Odd(i - 1f, seed), Carpenter.Odd(i, seed), Mathf.SmoothStep(0f, 1f, into)) * 2f - 1f;
        }

        public void Set(in Mood m)
        {
            float t = m.Time, f = m.Steps * Mathf.PI, speed = m.Going.magnitude, go = Mathf.Clamp01(speed / 2.4f), calm = 1f - 0.7f * m.Scream;
            // One leg drags: it falls into every other step.
            float limp = Mathf.Sin(f), drop = Mathf.Max(0f, Mathf.Sin(f + 0.6f));
            // Close enough, it bends down to look its victim in the face.
            float stoop = m.Scream;
            Now[Hips] = Pose.Turn(V(0.035f * limp * go, HipHeight - 0.075f * drop * drop * go - 0.30f * stoop, 0f), 6f * go + 8f * stoop, 9f * limp * go, 5f * limp * go);
            Now[Chest] = Now[Hips].On(V(0f, 0.16f, 0f), 4f * go + 9f * m.Reach + 2f * Mathf.Sin(t * 0.8f) + 22f * stoop, -13f * limp * go + 5f * Jerk(t * 0.9f, 3f) * calm, -8f * limp * go + 4f * Jerk(t * 0.7f, 5f) * calm);
            Now[Neck] = Now[Chest].On(V(0f, 0.58f, -0.02f), 12f * calm - 12f * m.Reach * calm - m.Up * 0.4f - 20f * stoop, 4f * Jerk(t * 1.1f, 9f) * calm, 12f * calm + 7f * Jerk(t * 1.3f, 1f) * calm);
            Now[Head] = Now[Neck].On(V(0f, 0.11f, 0.015f), 9f * calm - 7f * m.Reach * calm - m.Up * 0.6f - 16f * stoop, 7f * Jerk(t * 1.6f, 2f) * calm, 13f * calm + 11f * Jerk(t * 1.2f, 6f) * calm + m.Scream * 3f * Mathf.Sin(t * 47f));
            Now[Jaw] = Now[Head].On(V(0f, 0.075f, 0.02f), 4f + 3f * Mathf.Sin(t * 1.1f) + 20f * m.Scream + 5f * m.Reach);
            // Everything loose stays behind a little.
            for (int i = 0; i < Hems; i++)
            {
                float a = (i + 0f) / Hems * Mathf.PI * 2f, x = Mathf.Cos(a), z = Mathf.Sin(a);
                // Knees push the front of the gown forward, one after the other.
                float knee = Mathf.Max(0f, z) * Mathf.Max(0f, Mathf.Sin(f + (x > 0f ? 0f : Mathf.PI))) * 11f * go, flap = 1.6f * Mathf.Sin(t * 1.9f + i * 2.1f);
                Now[Hem + i] = Now[Hips].On(Vector3.zero, -knee + m.Trail.y * 3.6f + flap - 6f * go, 0f, -m.Trail.x * 3.6f + flap * x);
            }
            var hang = Now[Head].On(V(0f, 0.10f, 0f));
            // Hair hangs straight down in front, whichever way the head goes, and lies on its back behind.
            foreach (int bone in new[] { HairF, HairB })
            {
                var down = bone == HairF ? Vector3.Lerp(hang.Y, V(m.Trail.x * 0.05f, 1f, m.Trail.y * 0.05f), 0.75f).normalized : (Now[Chest].Y + V(m.Trail.x * 0.04f, 0f, 0.10f + m.Trail.y * 0.05f)).normalized;
                Now[bone] = new Pose { At = hang.At, Y = down, X = Vector3.Cross(down, hang.Z).normalized, Z = Vector3.Cross(Vector3.Cross(down, hang.Z).normalized, down) };
            }

            for (int side = -1; side <= 1; side += 2)
            {
                int upper = side < 0 ? UpperL : UpperR, palm = upper + 2;
                float late = Mathf.SmoothStep(0f, 1f, m.Reach * 1.4f - (side < 0 ? 0f : 0.4f)), twitch = Jerk(t * 1.7f, side + 20f);
                Vector3 low = V(side * 0.27f, 0.62f + 0.03f * twitch, 0.10f + side * limp * 0.16f * go), far = V(side * (0.15f + 0.05f * m.Scream), m.Height + 0.05f * Mathf.Sin(t * 2.3f + side) + (side > 0 ? 0.07f : 0f), 0.80f + 0.03f * twitch), claw = V(side * (0.27f + 0.02f * twitch), 1.50f, 0.56f);
                var to = Vector3.Lerp(Vector3.Lerp(low, far, late), claw, m.Scream);
                Pose a, b;
                Vector3 end;
                Bend(Now[Chest].Out(V(Shoulder.x * side, Shoulder.y, Shoulder.z)), to, Upper, Fore, Vector3.Lerp(V(side * 0.8f, -0.2f, -1f), V(side, -0.9f, 0f), Mathf.Max(late, m.Scream)), V(side, 0.5f * late, 0f), out a, out b, out end);
                Now[upper] = a; Now[upper + 1] = b;
                Now[palm] = Pose.Along(end, Vector3.Lerp(Vector3.Lerp(b.Z, V(-side * 0.1f, 0.15f, 1f), late * 0.8f), V(-side * 0.30f, 0.85f, 0.45f), m.Scream), Vector3.Lerp(Vector3.Lerp(b.Y, V(side * 0.15f, 1f, -0.2f), late), V(side * 0.35f, 0.4f, -0.9f), m.Scream));
                float open = Mathf.Max(late, m.Scream);
                Fingers(palm, side, k => Mathf.Lerp(k == 0 ? 16f : 22f, k == 0 ? 10f : 30f, open) + 9f * Mathf.Sin(t * (1.1f + k * 0.17f) + k * 1.9f + side) + 6f * twitch, Long, 1f + 1.3f * open);
            }
        }
    }
}
