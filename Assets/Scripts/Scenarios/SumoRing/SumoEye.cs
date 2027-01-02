using Sumo.Sim;
using UnityEngine;

namespace Sumo
{
    /// <summary>Where the picture is drawn from: high up in front of the ring, and nearer as that gets smaller. In numbers only; SumoView.cs makes the picture.</summary>
    public sealed class SumoEye
    {
        static readonly Vector3 first = new Vector3(0f, 14.6f, -13.9f), last = new Vector3(0f, 8.9f, -8.2f);

        Vector3 focus, bump, speed;
        float shake, clock, zoom, lean;

        public Vector3 At { get; private set; }
        public Vector3 Right { get; private set; } = Vector3.right;
        public Vector3 Up { get; private set; } = Vector3.up;
        public Vector3 Ahead { get; private set; } = Vector3.forward;
        /// <summary>Half the height and half the width of the picture, a metre away.</summary>
        public float High { get; private set; } = 0.42f;
        public float Wide { get; private set; } = 0.75f;
        public const float Closest = 0.5f, Farthest = 160f;

        /// <summary>Something heavy has landed: it gives way, and trembles.</summary>
        public void Bump(Vector3 way, float trembles) { speed += way * 5f; shake = Mathf.Max(shake, trembles); }

        public void Happen(Moment e)
        {
            float hard = e.Kind == Happening.Hit ? Mathf.Clamp01(e.Hard / 12f) : 1f;
            switch (e.Kind)
            {
                case Happening.Dash: Bump(e.Way * 0.10f, 0.15f); break;
                case Happening.Hit: Bump(e.Way * 0.55f * hard, 0.75f * hard); break;
                case Happening.Lock: Bump(e.Way * 0.15f, 0.55f); break;
                case Happening.Beat: Bump(e.Way * 0.35f, 0.35f); break;
                case Happening.Shove: Bump(e.Way * 0.65f, 0.8f); break;
                case Happening.Splash: Bump(Vector3.down * 0.35f, 0.6f); break;
            }
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>dt: in the game's seconds. real: in everybody's, for what mustn't stop when the game does.</summary>
        public void Tick(SumoState s, float aspect, float dt, float real)
        {
            clock += real;
            var mid = Flat(s.Balls[0].At + s.Balls[1].At) * 0.5f;
            bool won = s.Stage == Stage.Over && s.Winner >= 0 && s.Since > 1.1f;
            zoom = Mathf.Lerp(zoom, s.Hold.On ? 1f : 0f, 1f - Mathf.Exp(-5f * dt)); // lean in for a grapple
            lean = Mathf.Lerp(lean, won ? 1f : 0f, 1f - Mathf.Exp(-2.2f * dt)); // and for the winner
            var want = won ? Flat(s.Balls[s.Winner].At) * 0.65f + Vector3.ClampMagnitude(Flat(s.Balls[1 - s.Winner].At), 7f) * 0.25f : Vector3.Lerp(Vector3.ClampMagnitude(mid, 5f) * 0.25f, mid, zoom); // right on it, clear of the choices at the top
            focus = Vector3.Lerp(focus, want, 1f - Mathf.Exp(-3f * dt));
            speed += (bump * -240f - speed * 20f) * real;
            bump += speed * real;
            shake *= Mathf.Exp(-6.5f * real);
            // Narrower than a screen usually is: from further away, or the ring wouldn't fit
            High = 0.424f * Mathf.Max(1f, 1.6f / aspect);
            var to = focus + new Vector3(0f, -0.4f, 0.75f + 2.0f * zoom - 0.6f * lean);
            var from = focus + Vector3.Lerp(first, last, s.Progress) * (1f - 0.20f * zoom - 0.18f * lean);
            Look(from + bump * 0.5f, to + bump, High, aspect);
            var tremble = new Vector2(Mathf.Sin(clock * 71f), Mathf.Sin(clock * 83f + 1f)) * (shake * 0.013f);
            Look(At, At + Ahead + Right * tremble.x + Up * tremble.y, High, aspect);
        }

        /// <summary>From anywhere: for pictures, see Tools/SumoFrames.</summary>
        public void Look(Vector3 from, Vector3 to, float high, float aspect)
        {
            At = from;
            Ahead = (to - from).normalized;
            Right = Vector3.Cross(Vector3.up, Ahead).normalized;
            Up = Vector3.Cross(Ahead, Right);
            High = high;
            Wide = high * aspect;
        }

        /// <summary>From the world to how the eye sees it: x right, y up, and what is in front has a z below 0, as Unity wants it.</summary>
        public Matrix4x4 View
        {
            get
            {
                Vector3 r = Right, u = Up, f = Ahead;
                var m = Matrix4x4.identity;
                m.m00 = r.x; m.m01 = r.y; m.m02 = r.z; m.m03 = -Vector3.Dot(r, At);
                m.m10 = u.x; m.m11 = u.y; m.m12 = u.z; m.m13 = -Vector3.Dot(u, At);
                m.m20 = -f.x; m.m21 = -f.y; m.m22 = -f.z; m.m23 = Vector3.Dot(f, At);
                return m;
            }
        }

        public Matrix4x4 Projection
        {
            get
            {
                var m = Matrix4x4.zero;
                m.m00 = 1f / Wide; m.m11 = 1f / High;
                m.m22 = -(Farthest + Closest) / (Farthest - Closest); m.m23 = -2f * Farthest * Closest / (Farthest - Closest);
                m.m32 = -1f;
                return m;
            }
        }
    }
}
