using System;
using UnityEngine;

namespace Cursed
{
    /// <summary>
    /// A body with bones: the shape as it was built (Rest), and how it stands now (Now). Limbs and fingers point along
    /// their bone's z, with y on the back of the hand. No scene objects: CurseView gives the poses to Unity.
    /// </summary>
    public class Rig
    {
        public readonly Carpenter Shape = new Carpenter();
        public readonly Pose[] Rest, Now;

        protected Rig(int bones)
        {
            Rest = new Pose[bones]; Now = new Pose[bones];
            for (int i = 0; i < bones; i++) Rest[i] = Now[i] = Pose.None;
        }

        /// <summary>Points along the z of `place` hang on one bone after another; at[i] is where bones[i + 1] takes over.</summary>
        protected static Func<Vector3, Weight> Chain(Pose place, float[] at, int[] bones, float soft) => p =>
        {
            float z = Vector3.Dot(p - place.At, place.Z);
            for (int i = 0; i < at.Length; i++)
                if (z < at[i] + soft) return new Weight(bones[i], bones[i + 1], Mathf.SmoothStep(0f, 1f, (z - at[i] + soft) / (soft * 2f)));
            return new Weight(bones[bones.Length - 1]);
        };

        /// <summary>
        /// An arm or a leg of two parts, a and b long, that reaches from `from` to `to` as far as it can and bends towards
        /// `pole`. back: which way the outside faces.
        /// </summary>
        protected static void Bend(Vector3 from, Vector3 to, float a, float b, Vector3 pole, Vector3 back, out Pose first, out Pose second, out Vector3 end)
        {
            var way = to - from;
            float far = Mathf.Clamp(way.magnitude, Mathf.Abs(a - b) + 0.01f, (a + b) * 0.9995f);
            way = way.normalized;
            float along = (a * a - b * b + far * far) / (2f * far), off = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            var side = pole - way * Vector3.Dot(pole, way);
            var joint = from + way * along + side.normalized * off;
            end = from + way * far;
            first = Pose.Along(from, joint - from, back);
            second = Pose.Along(joint, end - joint, back);
        }

        // ---------------------------------------------------------------- hands

        /// <summary>A hand takes this many bones: the palm, then three for each finger, the thumb first.</summary>
        public const int HandBones = 16;

        static readonly float[] Lengths = { 0.044f, 0.033f, 0.026f, 0.045f, 0.027f, 0.022f, 0.050f, 0.031f, 0.023f, 0.046f, 0.029f, 0.023f, 0.036f, 0.022f, 0.020f };
        static readonly Vector3[] Roots = { new Vector3(-0.026f, -0.010f, 0.022f), new Vector3(-0.030f, 0.002f, 0.090f), new Vector3(-0.010f, 0.005f, 0.095f), new Vector3(0.011f, 0.003f, 0.090f), new Vector3(0.030f, -0.002f, 0.080f) };

        /// <summary>
        /// Builds a hand at Rest[palm]. side: 1 for a right hand, -1 for a left one. stretch: how much longer the fingers
        /// are than a person's. thin: how thick they are.
        /// </summary>
        protected void Hand(int palm, int side, Color skin, float stretch = 1f, float thin = 1f, bool claws = false)
        {
            var c = Shape;
            Pose rest = Rest[palm];
            int first = c.Points.Count;
            for (int f = 0; f < 5; f++)
            {
                int b = palm + 1 + f * 3;
                var root = rest.On(Root(f, side));
                Rest[b] = root;
                Rest[b + 1] = root.On(new Vector3(0f, 0f, Lengths[f * 3] * stretch));
                Rest[b + 2] = Rest[b + 1].On(new Vector3(0f, 0f, Lengths[f * 3 + 1] * stretch));

                float l0 = Lengths[f * 3] * stretch, l1 = l0 + Lengths[f * 3 + 1] * stretch, l2 = l1 + Lengths[f * 3 + 2] * stretch, r = (f == 0 ? 0.0118f : f == 4 ? 0.0082f : 0.0095f) * thin;
                c.Place = root;
                c.Hang = Chain(root, new[] { l0, l1 }, new[] { b, b + 1, b + 2 }, 0.007f * stretch);
                c.Use(Stuff.Skin, skin, 0.32f);
                // Thicker at the knuckles, and round at the tip.
                const int rings = 17;
                var path = new Vector3[rings]; var radii = new float[rings];
                for (int i = 0; i < rings; i++)
                {
                    float z = i < rings - 4 ? Mathf.Lerp(-0.012f, l2 - r * 0.9f, i / (rings - 5f)) : l2 - r * 0.9f + r * 0.9f * Mathf.Sin((i - rings + 5) * Mathf.PI / 8f);
                    float knot = Mathf.Exp(-Mathf.Pow((z - l0) / (0.007f * stretch), 2f)) + Mathf.Exp(-Mathf.Pow((z - l1) / (0.006f * stretch), 2f));
                    float round = i < rings - 4 ? 1f : Mathf.Max(0.05f, Mathf.Cos((i - rings + 5) * Mathf.PI / 8.4f));
                    path[i] = new Vector3(0f, 0f, z);
                    radii[i] = r * Mathf.Lerp(1.04f, claws ? 0.66f : 0.82f, z / l2) * (1f + (claws ? 0.26f : 0.09f) * knot) * round;
                }
                c.Tube(path, radii, 9, 0.92f);
                // Nails.
                if (claws) { c.Use(Stuff.Plain, new Color(0.10f, 0.085f, 0.07f), 0.6f); c.Hang = _ => new Weight(b + 2); c.Bend(new[] { new Vector3(0f, r * 0.25f, l2 - 0.012f), new Vector3(0f, r * 0.35f, l2 + 0.006f), new Vector3(0f, -r * 0.2f, l2 + 0.028f) }, new[] { r * 0.55f, r * 0.45f, 0.0006f }, 6, 3); }
                else { c.Use(Stuff.Skin, Color.Lerp(skin, new Color(0.85f, 0.66f, 0.6f), 0.5f), 0.65f); c.Hang = _ => new Weight(b + 2); c.Ball(new Vector3(0f, r * 0.5f, l2 - 0.0095f), new Vector3(r * 0.62f, r * 0.42f, 0.0082f), 10, 6); }
            }
            // The palm: flat, wider at the knuckles, with the ball of the thumb on one side.
            c.Place = rest;
            c.Hang = _ => new Weight(palm);
            c.Use(Stuff.Skin, skin, 0.3f);
            c.Skin(26, 16, true, (u, v) =>
            {
                float a = -u * Mathf.PI * 2f, z = Mathf.Lerp(-0.02f, 0.100f, v), ends = Mathf.Pow(Mathf.Clamp01((1f - v) * 7f), 0.5f);
                float wide = Mathf.Lerp(0.0265f, 0.0405f, Mathf.SmoothStep(0f, 1f, (z + 0.01f) / 0.075f)) * ends, deep = Mathf.Lerp(0.0195f, 0.0125f, Mathf.Clamp01(z / 0.09f)) * ends;
                float x = Mathf.Cos(a), y = Mathf.Sin(a);
                x = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.8f); y = Mathf.Sign(y) * Mathf.Pow(Mathf.Abs(y), 0.75f);
                var p = new Vector3(x * wide, y * deep, z);
                float ball = Mathf.Exp(-(Mathf.Pow((p.x * side + 0.022f) / 0.016f, 2f) + Mathf.Pow((z - 0.034f) / 0.028f, 2f)));
                if (y < 0.3f) p.y -= ball * 0.011f;
                p.x -= side * ball * 0.007f;
                if (y > 0f) for (int f = 1; f < 5; f++) // knuckles, and the sinews to them
                {
                    float off = (p.x * side - Roots[f].x) / 0.0065f;
                    p.y += y * Mathf.Exp(-off * off) * (0.0032f * Mathf.Exp(-Mathf.Pow((z - Roots[f].z + 0.004f) / 0.010f, 2f)) + (claws ? 0.0026f : 0.0009f) * Mathf.Clamp01(z / 0.05f));
                }
                return p;
            });
            Creep(first, rest);
        }

        /// <summary>For the curse, that comes up from the fingertips: how far along each point since `first` is.</summary>
        protected void Creep(int first, Pose palm)
        {
            var c = Shape;
            for (int i = first; i < c.Points.Count; i++)
            {
                var p = c.Paint[i];
                if (Mathf.Abs(p.z - (float)Stuff.Skin) > 0.1f) continue;
                var off = c.Points[i] - palm.At;
                p.x = Mathf.Clamp01((0.18f - Vector3.Dot(off, palm.Z)) / 0.47f); p.y = Vector3.Dot(off, palm.X) + 0.8f * Vector3.Dot(off, palm.Y);
                c.Paint[i] = p;
            }
        }

        static Pose Root(int finger, int side)
        {
            var at = Roots[finger];
            at.x *= side;
            return finger == 0 ? Pose.Turn(at, 14f, -46f * side, 52f * side) : Pose.Turn(at, 0f, side * (finger * 4.5f - 9f));
        }

        /// <summary>Bends the fingers. curl: degrees for each of the five, shared out over their joints. thumb: how far it folds over.</summary>
        protected void Fingers(int palm, int side, Func<int, float> curl, float stretch = 1f, float spread = 1f)
        {
            for (int f = 0; f < 5; f++)
            {
                int b = palm + 1 + f * 3;
                float k = curl(f);
                var root = Root(f, side);
                var now = Now[palm].On(root);
                if (f > 0) now = now.On(Vector3.zero, 0f, side * (f - 2.4f) * 6f * (spread - 1f));
                now = now.On(Vector3.zero, k * (f == 0 ? 0.35f : 0.75f));
                Now[b] = now;
                Now[b + 1] = now.On(new Vector3(0f, 0f, Lengths[f * 3] * stretch), k * (f == 0 ? 0.6f : 1f));
                Now[b + 2] = Now[b + 1].On(new Vector3(0f, 0f, Lengths[f * 3 + 1] * stretch), k * 0.55f);
            }
        }

        // ---------------------------------------------------------------- the candle

        /// <summary>How far the flame is above where the candlestick is held.</summary>
        public const float FlameUp = 0.205f;

        /// <summary>A candlestick with a candle, held by its stem at the origin. which: whose.</summary>
        protected static void Candlestick(Carpenter c, int which)
        {
            c.Use(Stuff.Metal, new Color(0.72f, 0.55f, 0.30f), 0.62f);
            c.Lathe(Vector3.zero, 22, 0.001f, -0.088f, 0.045f, -0.088f, 0.047f, -0.083f, 0.043f, -0.076f, 0.018f, -0.066f, 0.011f, -0.055f, 0.016f, -0.046f, 0.010f, -0.036f, 0.0095f, 0.03f, 0.016f, 0.044f, 0.010f, 0.054f, 0.014f, 0.062f, 0.037f, 0.070f, 0.040f, 0.077f, 0.037f, 0.077f, 0.013f, 0.069f, 0.014f, 0.092f, 0.0115f, 0.093f);
            int first = c.Points.Count;
            c.Use(Stuff.Wax, new Color(0.80f, 0.74f, 0.62f), 0.35f, which);
            c.Skin(16, 18, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, y = Mathf.Lerp(0.085f, 0.196f, Mathf.Min(1f, v * 1.12f)), r = 0.0105f;
                // Wax has run down it.
                for (int k = 0; k < 4; k++)
                {
                    float off = Mathf.DeltaAngle(u * 360f, k * 83f + 20f) / 17f, low = 0.35f + 0.17f * k % 0.5f;
                    r += 0.0042f * Mathf.Exp(-off * off) * Mathf.Clamp01((v - low) * 9f) * (0.6f + 0.6f * Mathf.Exp(-Mathf.Pow((v - low - 0.08f) * 14f, 2f)));
                }
                if (v > 0.9f) { float t = (v - 0.9f) * 10f; r *= 1f - 0.92f * t; y -= 0.007f * t * t; }
                return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            });
            for (int i = first; i < c.Points.Count; i++) { var p = c.Paint[i]; p.y = Mathf.Clamp01(p.y * 1.1f); c.Paint[i] = p; }
            c.Use(Stuff.Plain, new Color(0.02f, 0.018f, 0.015f), 0f);
            c.Bar(new Vector3(0f, 0.186f, 0f), new Vector3(0.001f, 0.204f, 0f), 0.0011f, 5);
        }

        /// <summary>
        /// 0 at both ends, 1 in the middle. Never below 0: Sin(PI) is, by a hair, and Pow makes that NaN. One such point in a
        /// room's mesh spoils its bounds, and Unity stops drawing the whole room.
        /// </summary>
        internal static float Bulge(float t) => Mathf.Max(0f, Mathf.Sin(Mathf.PI * t));

        /// <summary>The flame on it, standing at the origin.</summary>
        public static Carpenter Flame(int which)
        {
            var c = new Carpenter();
            c.Use(Stuff.Flame, Color.white, 0f, which);
            c.Skin(12, 14, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, wide = 0.0105f * Mathf.Pow(Bulge(Mathf.Pow(v, 0.56f)), 0.85f);
                return new Vector3(Mathf.Cos(a) * wide, v * 0.062f - 0.004f, Mathf.Sin(a) * wide);
            });
            return c;
        }

        /// <summary>Where the palm of the left hand is when it holds something at `at` by an upright stem. in2: how far the hand is turned inwards.</summary>
        protected static Pose Grip(Vector3 at, Vector3 way, Vector3 up)
        {
            var z = (way - up * Vector3.Dot(way, up)).normalized;
            var p = new Pose { X = up, Z = z, Y = Vector3.Cross(z, up) };
            p.At = at - p.Way(new Vector3(0f, -0.024f, 0.084f));
            return p;
        }
    }

    /// <summary>A player's own two hands: a candle in the left one. In front of the eyes, x right, y up, z ahead.</summary>
    public sealed class Hands : Rig
    {
        const int ForeL = 0, PalmL = 1, ForeR = PalmL + HandBones, PalmR = ForeR + 1, Stick = PalmR + HandBones;

        public static readonly Color Skin = new Color(0.80f, 0.60f, 0.49f);

        public Hands(Color coat, int who) : base(Stick + 1)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int palm = side < 0 ? PalmL : PalmR, fore = side < 0 ? ForeL : ForeR;
                Rest[fore] = Pose.Turn(new Vector3(side * 0.2f, 0f, 0f), 0f);
                Rest[palm] = Rest[fore].On(new Vector3(0f, 0f, 0.27f));
                Hand(palm, side, Skin);
                Sleeve(Shape, Rest[fore], fore, palm, side, coat, 0.27f);
            }
            Shape.Place = Pose.None;
            Shape.Hang = _ => new Weight(Stick);
            Candlestick(Shape, who);
            Shape.Hang = null;
        }

        /// <summary>A wrist, a white cuff, and the sleeve of a velvet coat with two buttons. From the elbow at z 0 to the wrist at `length`.</summary>
        internal static void Sleeve(Carpenter c, Pose place, int fore, int palm, int side, Color coat, float length)
        {
            int first = c.Points.Count;
            c.Place = place;
            c.Hang = Chain(place, new[] { length }, new[] { fore, palm }, 0.022f);
            c.Use(Stuff.Skin, Skin, 0.3f);
            c.Tube(new[] { new Vector3(0f, 0f, length - 0.10f), new Vector3(0f, 0f, length - 0.05f), new Vector3(0f, 0f, length - 0.012f), new Vector3(0f, 0f, length + 0.012f) }, new[] { 0.031f, 0.028f, 0.0262f, 0.0255f }, 16, 0.76f, Vector3.up);
            for (int i = first; i < c.Points.Count; i++) { var p = c.Paint[i]; var off = c.Points[i] - place.At; p.x = Mathf.Clamp01((0.18f - Vector3.Dot(off, place.Z) + length) / 0.47f); p.y = Vector3.Dot(off, place.X) + 0.8f * Vector3.Dot(off, place.Y); c.Paint[i] = p; }
            c.Hang = _ => new Weight(fore);
            c.Use(Stuff.Cloth, new Color(0.78f, 0.76f, 0.70f), 0f, 0.15f);
            Cuff(c, length - 0.075f, length - 0.018f, 0.038f, 0.0375f, 0.0012f);
            c.Use(Stuff.Cloth, coat, 0f, 0.05f);
            Cuff(c, length - 0.115f, length - 0.040f, 0.0475f, 0.0455f, 0.0018f);
            Cuff(c, -0.02f, length - 0.095f, 0.058f, 0.0435f, 0.0032f);
            c.Use(Stuff.Metal, new Color(0.75f, 0.58f, 0.30f), 0.65f);
            for (int k = 0; k < 2; k++) c.Ball(new Vector3(side * 0.043f, 0.006f, length - 0.062f - k * 0.026f), new Vector3(0.004f, 0.0062f, 0.0062f), 10, 6);
        }

        static void Cuff(Carpenter c, float from, float to, float r0, float r1, float folds) =>
            c.Skin(26, 10, true, (u, v) =>
            {
                // Its end is rolled in.
                float a = -u * Mathf.PI * 2f, t = Mathf.Min(1f, v / 0.86f), z = Mathf.Lerp(from, to, t) - Mathf.Max(0f, v - 0.93f) * 0.16f;
                float r = Mathf.Lerp(r0, r1, t) - Mathf.Max(0f, v - 0.86f) * 0.045f + folds * Mathf.Sin(t * 17f + 2f * Mathf.Sin(a + 1f)) * (1f - t);
                return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.86f, z);
            }, null, 0.3f, to - from);

        /// <summary>
        /// t: seconds. bob: where walking has moved the hands. held: 0 to 1, how close the player is to passing the curse on.
        /// reach: 0 to 1 while they lunge. drop: 0 to 1, how much they flinch.
        /// </summary>
        public void Set(float t, Vector2 bob, float cursed, float held, float reach, float drop)
        {
            Vector3 breath = new Vector3(0f, Mathf.Sin(t * 1.6f) * 0.004f, 0f), sway = new Vector3(bob.x, bob.y, 0f);
            float shiver = cursed * 0.0016f;
            var tremble = new Vector3(Mathf.Sin(t * 31f), Mathf.Sin(t * 37f + 1f), 0f) * shiver;

            // The candle stands upright, whatever the hand does.
            var at = new Vector3(-0.235f, -0.225f, 0.50f) + breath + sway + new Vector3(-0.05f * reach - 0.02f * drop, -0.05f * reach - 0.16f * drop, -0.07f * reach);
            Now[Stick] = Pose.Turn(at, 3f + bob.y * 60f, 0f, -bob.x * 90f - 4f * reach);
            Now[PalmL] = Grip(at, new Vector3(0.52f, 0.10f, 1f), Now[Stick].Y);
            Fingers(PalmL, -1, f => f == 0 ? 44f : 78f + f * 2f);
            Now[ForeL] = Pose.Along(Now[PalmL].At - (Now[PalmL].At - new Vector3(-0.34f, -0.52f, 0.13f)).normalized * 0.27f, Now[PalmL].At - new Vector3(-0.34f, -0.52f, 0.13f), new Vector3(-0.8f, 0.6f, 0f));

            // The other one comes up when it's cursed, and shoots out in a lunge.
            Vector3 low = new Vector3(0.30f, -0.50f, 0.34f), up = new Vector3(0.24f, -0.235f, 0.43f), near = new Vector3(0.19f, -0.17f, 0.50f), far = new Vector3(0.05f, -0.075f, 0.74f);
            var hand = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(low, up, cursed), near, held), far, reach) - breath + new Vector3(sway.x, -sway.y, 0f) + tremble + new Vector3(0.03f, -0.10f, -0.04f) * drop;
            var elbow = Vector3.Lerp(new Vector3(0.36f, -0.55f, 0.02f), new Vector3(0.27f, -0.40f, 0.30f), reach);
            Now[ForeR] = Pose.Along(hand - (hand - elbow).normalized * 0.27f, hand - elbow, new Vector3(0.35f, 1f, -0.2f));
            // Raised: the back of the hand towards the eyes. Reaching: palm forward and down.
            Now[PalmR] = Pose.Along(hand, Vector3.Lerp(new Vector3(-0.34f, 0.95f, 0.55f), new Vector3(-0.12f, 0.20f, 1f), Mathf.Max(reach, 1f - cursed)), Vector3.Lerp(new Vector3(0.30f, 0.45f, -0.85f), new Vector3(0.30f, 1f, -0.1f), Mathf.Max(reach, 1f - cursed)));
            float open = Mathf.Max(reach, held * 0.5f);
            Fingers(PalmR, 1, f => Mathf.Lerp(f == 0 ? 20f : 30f + f * 4f, f == 0 ? 6f : 15f, open) + cursed * (1f - reach) * 6f * Mathf.Sin(t * 2.1f + f * 1.1f), 1f, 1f + 1.1f * open + 0.4f * cursed);
        }

        /// <summary>Where the flame starts.</summary>
        public Pose Wick => Now[Stick].On(new Vector3(0f, FlameUp - 0.004f, 0f));
    }
}
