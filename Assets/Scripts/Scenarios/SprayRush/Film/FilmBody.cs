using System;
using UnityEngine;

namespace SprayFilming
{
    /// <summary>A player in the film: part for part what the rival sees of one (SprayPlayer.BuildBody), but bending a little more: chest and head turn to where the can points.</summary>
    static class Figure
    {
        static readonly Color Hoodie = Make.Hex("#3a3560"), Trousers = Make.Hex("#262244"), Glove = Make.Hex("#4a4470"), Dark = Make.Hex("#101018");

        public struct Pose
        {
            public Vector3 Feet, Aim;       // Aim: the way the can points
            public float Yaw, Stride, Run;  // Run: 0 to 1
            public float Air, Lean, Roll, Dip, Turn; // Air: 0 to 1, Lean: forward, Roll: sideways, Turn: a flip, degrees
            public bool Sprays;
        }

        static Color Lit(Color c) { c.a = 1f; return c; }
        static Color Matt(Color c) { c.a = 0f; return c; }

        /// <summary>Returns where the paint comes out.</summary>
        public static Vector3 Build(Shapes s, int who, Pose p)
        {
            Color line = Lit(Color.Lerp(SprayNight.Paint[who], Color.white, 0.22f)), hot = Lit(SprayNight.Hot[who]), hoodie = Matt(Hoodie), trousers = Matt(Trousers), glove = Matt(Glove);
            var none = Quaternion.identity;
            Matrix4x4 At(Vector3 at, Quaternion turn) => Matrix4x4.TRS(at, turn, Vector3.one);

            float swing = Mathf.Sin(p.Stride) * 54f * p.Run, bob = Mathf.Abs(Mathf.Cos(p.Stride)) * 0.07f * p.Run;
            var root = At(p.Feet + Vector3.up * (bob - p.Dip * 0.25f), Quaternion.Euler(0, p.Yaw, 0)) * At(Vector3.up * 0.8f, Quaternion.Euler(p.Lean + p.Run * 9f + p.Turn, 0, p.Roll)) * At(Vector3.up * -0.8f, none);

            float spread = p.Dip * 22f;
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f;
                float a = Mathf.Lerp(k == 0 ? swing : -swing, k == 0 ? -58f : 34f, p.Air) - (k == 0 ? spread : -spread);
                var leg = root * At(new Vector3(0.13f * side, 0.72f, 0), Quaternion.Euler(a, 0, side * (2f + spread * 0.4f)));
                s.Box(leg, new Vector3(0, -0.3f, 0), new Vector3(0.2f, 0.6f, 0.22f), none, trousers);
                s.Box(leg, new Vector3(0, -0.63f, 0.04f), new Vector3(0.21f, 0.13f, 0.32f), none, hoodie);
                s.Box(leg, new Vector3(0, -0.70f, 0.04f), new Vector3(0.22f, 0.035f, 0.33f), none, line);
                s.Box(leg, new Vector3(0, -0.36f, 0), new Vector3(0.208f, 0.024f, 0.228f), none, line);
            }

            // The chest turns half of the way to where the can points, the head most of it.
            var aim = p.Aim.sqrMagnitude < 0.01f ? Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward : p.Aim.normalized;
            float off = Mathf.DeltaAngle(p.Yaw, Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg), up = Mathf.Asin(Mathf.Clamp(aim.y, -1f, 1f)) * Mathf.Rad2Deg;
            float twist = Mathf.Clamp(off, -110f, 110f);
            var chestTurn = Quaternion.Euler(-up * 0.18f, twist * 0.62f - swing * 0.12f, 0);
            var body = root * At(new Vector3(0, 0.73f, 0), chestTurn) * At(new Vector3(0, -0.73f, 0), none);
            s.Box(body, new Vector3(0, 1f, 0), new Vector3(0.5f, 0.58f, 0.28f), none, hoodie);
            s.Box(body, new Vector3(0, 1.02f, -0.2f), new Vector3(0.34f, 0.42f, 0.14f), none, trousers);
            s.Box(body, new Vector3(0, 0.73f, 0), new Vector3(0.508f, 0.026f, 0.288f), none, line);
            foreach (float side in new[] { -1f, 1f })
            {
                s.Box(body, new Vector3(0.075f * side, 1f, 0.14f), new Vector3(0.02f, 0.5f, 0.012f), none, line);
                s.Box(body, new Vector3(0.17f * side, 1.2f, 0.14f), new Vector3(0.19f, 0.02f, 0.012f), none, line);
                s.Box(body, new Vector3(0.13f * side, 1.02f, -0.27f), new Vector3(0.02f, 0.38f, 0.012f), none, line);
            }
            s.Box(body, new Vector3(0, 1.21f, -0.27f), new Vector3(0.28f, 0.02f, 0.012f), none, line);

            var head = body * At(new Vector3(0, 1.3f, 0), Quaternion.Euler(-up * 0.55f, twist * 0.3f, 0)) * At(new Vector3(0, -1.3f, 0), none);
            s.Ball(head, new Vector3(0, 1.52f, -0.01f), new Vector3(0.44f, 0.48f, 0.44f), hoodie, 0.1f, 18);
            s.Ball(head, new Vector3(0, 1.51f, 0.05f), new Vector3(0.36f, 0.4f, 0.38f), Matt(Dark), 0.3f, 18);
            for (int i = 0; i < 11; i++)
            {
                float a = (-150f + i * 30f) * Mathf.Deg2Rad;
                s.Box(head, new Vector3(Mathf.Sin(a) * 0.185f, 1.515f + Mathf.Cos(a) * 0.205f, 0.115f), new Vector3(0.105f, 0.018f, 0.018f), Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg), line);
            }
            foreach (float x in new[] { -0.07f, 0.07f })
                foreach (float turn in new[] { -45f, 45f })
                    s.Box(head, new Vector3(x, 1.55f, 0.236f), new Vector3(0.085f, 0.02f, 0.016f), Quaternion.Euler(0, 0, turn), hot);
            s.Box(head, new Vector3(0, 1.45f, 0.236f), new Vector3(0.11f, 0.018f, 0.016f), none, hot);

            void Arm(Matrix4x4 arm)
            {
                s.Box(arm, new Vector3(0, -0.2f, 0), new Vector3(0.16f, 0.4f, 0.18f), none, hoodie);
                s.Box(arm, new Vector3(0, -0.46f, 0), new Vector3(0.14f, 0.14f, 0.15f), none, glove);
                s.Box(arm, new Vector3(0, -0.385f, 0), new Vector3(0.168f, 0.026f, 0.188f), none, line);
                s.Box(arm, new Vector3(0, -0.14f, 0), new Vector3(0.168f, 0.02f, 0.188f), none, line);
            }
            Arm(body * At(new Vector3(-0.33f, 1.24f, 0), Quaternion.Euler(Mathf.Lerp(-swing, -120f, p.Air), 0, Mathf.Lerp(-8f - p.Dip * 30f, -30f, p.Air))));

            // The arm with the can: straight at what it sprays.
            var shoulder = body * At(new Vector3(0.33f, 1.24f, 0), none);
            var right = At(shoulder.MultiplyPoint3x4(Vector3.zero), Quaternion.LookRotation(aim, Vector3.up) * Quaternion.Euler(-90, 0, 0));
            Arm(right);
            // It stands up in the hand: along the arm's z, with its nozzle ahead.
            var held = right * At(new Vector3(0, -0.53f, -0.10f), Quaternion.LookRotation(Vector3.down, Vector3.forward));
            s.Can(held, 0.31f, who, p.Sprays, 0.75f);
            return Shapes.Nozzle(held, 0.31f);
        }
    }
}
