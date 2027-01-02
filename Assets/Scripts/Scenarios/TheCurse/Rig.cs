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

        // ---------------------------------------------------------------- the camera

        /// <summary>
        /// A camcorder on a grip. It's held at the origin and looks along z: the eye goes up against the back of it. which:
        /// whose, for the lamp on top.
        /// </summary>
        protected static void Camcorder(Carpenter c, int which)
        {
            Color shell = new Color(0.16f, 0.16f, 0.17f), dark = new Color(0.05f, 0.05f, 0.055f);
            c.Use(Stuff.Plain, dark, 0.2f);
            c.Bar(new Vector3(0f, -0.055f, 0f), new Vector3(0f, 0.06f, 0f), 0.0125f, 12);
            c.Bar(new Vector3(0f, 0.112f, 0.09f), new Vector3(0f, 0.112f, 0.150f), 0.031f, 20);
            c.Bar(new Vector3(0f, 0.128f, -0.08f), new Vector3(0f, 0.131f, -0.135f), 0.015f, 14, 0.019f);
            c.Use(Stuff.Plain, shell, 0.3f);
            c.Box(new Vector3(0f, 0.10f, 0f), new Vector3(0.072f, 0.092f, 0.19f), 0.010f);
            c.Box(new Vector3(-0.037f, 0.10f, -0.01f), new Vector3(0.010f, 0.070f, 0.13f), 0.004f); // where the tape goes in
            c.Box(new Vector3(0f, 0.160f, 0.055f), new Vector3(0.050f, 0.034f, 0.045f), 0.006f);
            c.Use(Stuff.Plain, new Color(0.02f, 0.02f, 0.035f), 1f);
            c.Ball(new Vector3(0f, 0.112f, 0.152f), new Vector3(0.024f, 0.024f, 0.010f), 16, 8);
            c.Use(Stuff.Bulb, Color.white, 0f, which);
            c.Ball(new Vector3(0f, 0.160f, 0.078f), new Vector3(0.020f, 0.013f, 0.006f), 14, 8);
        }

        /// <summary>The lamp on it.</summary>
        protected static readonly Vector3 CamcorderLamp = new Vector3(0f, 0.160f, 0.09f);

        /// <summary>
        /// 0 at both ends, 1 in the middle. Never below 0: Sin(PI) is, by a hair, and Pow makes that NaN. One such point in a
        /// room's mesh spoils its bounds, and Unity stops drawing the whole room.
        /// </summary>
        internal static float Bulge(float t) => Mathf.Max(0f, Mathf.Sin(Mathf.PI * t));

        /// <summary>Where the palm of the left hand is when it holds something at `at` by an upright stem. in2: how far the hand is turned inwards.</summary>
        protected static Pose Grip(Vector3 at, Vector3 way, Vector3 up)
        {
            var z = (way - up * Vector3.Dot(way, up)).normalized;
            var p = new Pose { X = up, Z = z, Y = Vector3.Cross(z, up) };
            p.At = at - p.Way(new Vector3(0f, -0.024f, 0.084f));
            return p;
        }
    }

    /// <summary>
    /// A player's own right hand: the left one holds the camera they look through. In front of the eyes, x right, y up, z ahead.
    /// </summary>
    public sealed class Hands : Rig
    {
        const int Fore = 0, Palm = 1;

        public static readonly Color Skin = new Color(0.80f, 0.60f, 0.49f);

        public Hands(Color coat) : base(Palm + HandBones)
        {
            Rest[Fore] = Pose.Turn(new Vector3(0.2f, 0f, 0f), 0f);
            Rest[Palm] = Rest[Fore].On(new Vector3(0f, 0f, 0.27f));
            Hand(Palm, 1, Skin);
            Sleeve(Shape, Rest[Fore], Fore, Palm, 1, coat, 0.27f);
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
        /// t: seconds. bob: where walking has moved the hand. held: 0 to 1, how close the player is to passing the curse on.
        /// reach: 0 to 1 while they lunge. drop: 0 to 1, how much they flinch.
        /// </summary>
        public void Set(float t, Vector2 bob, float cursed, float held, float reach, float drop)
        {
            Vector3 breath = new Vector3(0f, Mathf.Sin(t * 1.6f) * 0.004f, 0f), sway = new Vector3(bob.x, bob.y, 0f);
            float shiver = cursed * 0.0016f;
            var tremble = new Vector3(Mathf.Sin(t * 31f), Mathf.Sin(t * 37f + 1f), 0f) * shiver;

            // It comes up when it's cursed, and shoots out in a lunge.
            Vector3 low = new Vector3(0.30f, -0.50f, 0.34f), up = new Vector3(0.24f, -0.235f, 0.43f), near = new Vector3(0.19f, -0.17f, 0.50f), far = new Vector3(0.05f, -0.075f, 0.74f);
            var hand = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(low, up, cursed), near, held), far, reach) - breath + new Vector3(sway.x, -sway.y, 0f) + tremble + new Vector3(0.03f, -0.10f, -0.04f) * drop;
            var elbow = Vector3.Lerp(new Vector3(0.36f, -0.55f, 0.02f), new Vector3(0.27f, -0.40f, 0.30f), reach);
            Now[Fore] = Pose.Along(hand - (hand - elbow).normalized * 0.27f, hand - elbow, new Vector3(0.35f, 1f, -0.2f));
            // Raised: the back of the hand towards the eyes. Reaching: palm forward and down.
            Now[Palm] = Pose.Along(hand, Vector3.Lerp(new Vector3(-0.34f, 0.95f, 0.55f), new Vector3(-0.12f, 0.20f, 1f), Mathf.Max(reach, 1f - cursed)), Vector3.Lerp(new Vector3(0.30f, 0.45f, -0.85f), new Vector3(0.30f, 1f, -0.1f), Mathf.Max(reach, 1f - cursed)));
            float open = Mathf.Max(reach, held * 0.5f);
            Fingers(Palm, 1, f => Mathf.Lerp(f == 0 ? 20f : 30f + f * 4f, f == 0 ? 6f : 15f, open) + cursed * (1f - reach) * 6f * Mathf.Sin(t * 2.1f + f * 1.1f), 1f, 1f + 1.1f * open + 0.4f * cursed);
        }
    }
}
