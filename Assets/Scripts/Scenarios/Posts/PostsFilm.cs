using Posts.Sim;
using UnityEngine;
using Pose = Posts.Sim.Pose;

namespace Posts
{
    /// <summary>
    /// The film before every round: into red's eyes and across them, round to blue's, once around the two, and with the last stroke of the
    /// drums it cuts to where they are played from. In numbers only, like PostsEye.cs. It goes by the beat of PostsMusic.cs, and so
    /// does what is heard with it (Noise.Rise in PostsSounds.cs).
    /// </summary>
    public static class PostsFilm
    {
        const float Beat = 0.625f;
        /// <summary>Seconds from the start: it leaves red, it is there with blue, it goes round them, and it cuts to the game.</summary>
        public const float Leave = 2f * Beat, There = 2.4f * Beat, Around = 4f * Beat, Cut = 8f * Beat;
        /// <summary>Until the round starts. Before that they see for a moment where they are: the music has begun again with the cut, and this is its second stroke.</summary>
        public const float Long = Cut + 1.5f * Beat;

        /// <summary>Between somebody's eyes, from the joint of their head (masters.py).</summary>
        static readonly Vector3 brow = new Vector3(0f, 0.104f, 0.119f);
        /// <summary>How far away from them it is, how much further down, and how far it goes from one eye to the other.</summary>
        const float Near = 0.40f, Low = 0.035f, Across = 0.030f;
        /// <summary>Half the width of the picture a metre away: a face, both eyes, and nearly only one.</summary>
        const float Face = 0.62f, Eyes = 0.235f, Closer = 0.19f;

        /// <summary>The sun of the film: beside them, so that it flies past between the two and comes round behind them.</summary>
        public static readonly Vector4 Disc = new Vector4(-1.35f, 0.20f, 0.16f, 0f);

        /// <summary>Whose light it is in (see PostsSun): the one that falls on the face that is seen.</summary>
        public static int Light(float t) => t < (Leave + There) * 0.5f || t >= Around ? 1 : 0;

        /// <summary>Which way it looks, counted on past a whole turn, for the hills (see PostsPaint.shader).</summary>
        public static float Round(PostsEye eye, float t)
        {
            float yaw = Mathf.Atan2(eye.Ahead.x, eye.Ahead.z), about = t < Around ? Mathf.Lerp(Mathf.PI, 2f * Mathf.PI, (t - Leave) / (There - Leave)) : Angle((t - Around) / (Cut - Around)) + Mathf.PI;
            return about + Mathf.DeltaAngle(about * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        }

        static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, t);

        public static void Look(PostsEye eye, Pose red, Pose blue, float t, float aspect)
        {
            if (t < Around) Stare(eye, red, blue, t, aspect);
            else Circle(eye, (red.Heart + blue.Heart) * 0.5f, (t - Around) / (Cut - Around), aspect);
        }

        static void Stare(PostsEye eye, Pose red, Pose blue, float t, float aspect)
        {
            Shot(red, Mathf.Clamp01(t / Leave), -1f, out var from, out var way, out float wide);
            if (t > Leave)
            {
                Shot(blue, Mathf.Clamp01((t - There) / (Around - There)), 1f, out var from1, out var way1, out float wide1);
                float u = Smooth((t - Leave) / (There - Leave)), turn = Mathf.Atan2(way.x, way.z), turn1 = Mathf.Atan2(way1.x, way1.z);
                // Past the sun, which is on their left as red sees it
                while (turn1 < turn) turn1 += 2f * Mathf.PI;
                float a = Mathf.Lerp(turn, turn1, u);
                from = Vector3.Lerp(from, from1, u);
                way = new Vector3(Mathf.Sin(a), Mathf.Lerp(way.y, way1.y, u), Mathf.Cos(a));
                wide = Mathf.Lerp(wide, wide1, u) + 0.25f * Mathf.Sin(Mathf.PI * u);
            }
            eye.Look(from, from + way, wide / Mathf.Max(aspect, 1.2f), aspect);
        }

        /// <summary>One pair of eyes: in quickly, and then slowly on, from one to the other. u: 0 to 1. side: which way.</summary>
        static void Shot(Pose p, float u, float side, out Vector3 from, out Vector3 way, out float wide)
        {
            Vector3 at = p.At[Stance.Head] + p.Turn[Stance.Head] * brow, front = p.Turn[Stance.Head] * Vector3.forward;
            front.y = 0f; front.Normalize();
            var right = Vector3.Cross(Vector3.up, front);
            at += right * (side * Across * (2f * Smooth(u) - 1f));
            from = at + front * Near + Vector3.down * Low;
            way = (at - from).normalized;
            float into = 1f - Mathf.Exp(-7f * u);
            wide = Mathf.Lerp(Face, Mathf.Lerp(Eyes, Closer, u), into);
        }

        /// <summary>Where on the circle it is. It ends with the sun between the two.</summary>
        static float Angle(float u) => 1.9f + 2f * Mathf.PI * Mathf.Lerp(u, u * u, 0.6f);

        /// <summary>Once around both of them, quicker and quicker, and closer.</summary>
        static void Circle(PostsEye eye, Vector3 middle, float u, float aspect)
        {
            float turn = Angle(u), far = Mathf.Lerp(2.5f, 1.75f, Smooth(u));
            var from = new Vector3(middle.x + Mathf.Sin(turn) * far, Mathf.Lerp(0.55f, 1.15f, Smooth(u)), middle.z + Mathf.Cos(turn) * far);
            eye.Look(from, middle + Vector3.up * Mathf.Lerp(-0.14f, 0.04f, u), 0.82f / Mathf.Max(aspect, 1.2f), aspect);
        }
    }
}
