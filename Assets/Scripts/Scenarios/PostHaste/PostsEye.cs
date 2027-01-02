using Posts.Sim;
using UnityEngine;

namespace Posts
{
    /// <summary>Where somebody looks from: over their own shoulder, far enough to the side that they see what comes. In numbers only; PostsView.cs makes the picture.</summary>
    public sealed class PostsEye
    {
        /// <summary>To the right, up and back from the middle between the two, and what it looks at. Wide pictures, and narrow ones.</summary>
        static readonly Vector3 wideAt = new Vector3(1.86f, 1.40f, -1.80f), wideTo = new Vector3(-0.11f, 0.97f, 0.06f), halfAt = new Vector3(2.02f, 1.52f, -2.12f), halfTo = new Vector3(-0.09f, 0.90f, 0.06f);

        readonly int who;
        Vector3 at, to, bump, speed;
        float shake, clock;

        public Vector3 At { get; private set; }
        public Vector3 Right { get; private set; }
        public Vector3 Up { get; private set; }
        public Vector3 Ahead { get; private set; }
        /// <summary>Half the height and half the width of the picture, a metre away.</summary>
        public float High { get; private set; } = 0.4f;
        public float Wide { get; private set; } = 0.7f;
        public const float Closest = 0.1f, Farthest = 90f;

        public PostsEye(int who) { this.who = who; Reset(); }

        public void Reset() { bump = speed = Vector3.zero; shake = 0f; at = Vector3.zero; }

        /// <summary>Something has landed: it gives way, and trembles.</summary>
        public void Bump(Vector3 way, float trembles) { speed += way; shake = Mathf.Max(shake, trembles); }

        public void Tick(Game g, float aspect, float dt)
        {
            clock += dt;
            var me = g.F[who]; var foe = g.F[1 - who];
            float k = Mathf.InverseLerp(1.5f, 0.9f, aspect);
            Vector3 a = Vector3.Lerp(wideAt, halfAt, k), b = Vector3.Lerp(wideTo, halfTo, k);
            // It goes along a little with whoever bends, and more with whoever falls
            a += new Vector3(0.10f * me.Lean.x, 0.12f * me.Lean.y, 0f); b += new Vector3(0.10f * me.Lean.x, 0.10f * me.Lean.y, 0f);
            b.y += 0.35f * Mathf.Max(me.Air, foe.Air);
            bool over = me.Act == Act.Out || foe.Act == Act.Out;
            if (over)
            {
                var gone = me.Act == Act.Out ? me : foe;
                float down = Mathf.Min(gone.Fallen, 2.4f), out0 = Mathf.Clamp01(gone.T / 1.2f);
                a += new Vector3(0.5f, 0.25f, -0.5f) * out0;
                b += new Vector3(0f, -0.42f * down, gone == me ? -0.35f * out0 : 0.35f * out0);
            }
            if (at == Vector3.zero) { at = a; to = b; }
            float e = 1f - Mathf.Exp(-(over ? 3.2f : 9f) * dt);
            at = Vector3.Lerp(at, a, e); to = Vector3.Lerp(to, b, e);

            speed += (bump * -260f - speed * 22f) * dt;
            bump += speed * dt;
            shake *= Mathf.Exp(-7f * dt);
            var turn = me.Turn;
            Vector3 tremble = new Vector3(Mathf.Sin(clock * 71f), Mathf.Sin(clock * 83f + 1f), 0f) * (shake * 0.018f);
            // Breathing, very slowly
            var drift = new Vector3(Mathf.Sin(clock * 0.41f) * 0.022f, Mathf.Sin(clock * 0.57f) * 0.014f, 0f);
            At = turn * (at + drift) + bump;
            Ahead = (turn * to + bump * 0.6f - At).normalized;
            Right = Vector3.Cross(Vector3.up, Ahead).normalized;
            Up = Vector3.Cross(Ahead, Right);
            Ahead = (Ahead + Right * tremble.x + Up * tremble.y).normalized;
            Right = Vector3.Cross(Vector3.up, Ahead).normalized;
            Up = Vector3.Cross(Ahead, Right);
            High = Mathf.Lerp(0.42f, 0.47f, k);
            Wide = High * aspect;
        }

        /// <summary>From anywhere: for the menu's picture, see Tools/PostsFrames.</summary>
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

    /// <summary>The light, and the picture of what it reaches. This is a painting: for each of the two it comes over their own shoulder.</summary>
    public readonly struct PostsSun
    {
        /// <summary>Towards it.</summary>
        public readonly Vector3 Way;
        /// <summary>The disc in the sky, against where the eye looks: how far round and how far up, and how big it is.</summary>
        public readonly Vector4 Disc;
        const float Half = 2.1f, Deep = 9f;
        static readonly Vector3 middle = new Vector3(0f, 0.1f, 0f);

        /// <summary>The same light, with the disc somewhere else.</summary>
        public PostsSun(int who, float aspect, Vector4 disc) : this(who, aspect) { Disc = disc; }

        public PostsSun(int who, float aspect)
        {
            float s = who == 0 ? 1f : -1f, k = Mathf.InverseLerp(1.5f, 0.9f, aspect);
            Way = new Vector3(0.52f * s, 0.78f, -0.35f * s).normalized;
            Disc = new Vector4((who == 0 ? -0.80f : -0.80f + Mathf.PI) - Mathf.Lerp(0.36f, 0.19f, k), Mathf.Lerp(0.15f, 0.12f, k), 0.105f, 0f);
        }

        Matrix4x4 Rows(float x, float y, float z, float addX, float addY, float addZ)
        {
            Vector3 f = -Way, r = Vector3.Cross(Vector3.up, f).normalized, u = Vector3.Cross(f, r), o = middle + Way * (Deep * 0.5f);
            var m = Matrix4x4.identity;
            m.m00 = r.x * x; m.m01 = r.y * x; m.m02 = r.z * x; m.m03 = -Vector3.Dot(r, o) * x + addX;
            m.m10 = u.x * y; m.m11 = u.y * y; m.m12 = u.z * y; m.m13 = -Vector3.Dot(u, o) * y + addY;
            m.m20 = f.x * z; m.m21 = f.y * z; m.m22 = f.z * z; m.m23 = -Vector3.Dot(f, o) * z + addZ;
            return m;
        }

        /// <summary>From the world into that picture (0 to 1), and how far from the light, in metres.</summary>
        public Matrix4x4 ToMap => Rows(0.5f / Half, 0.5f / Half, 1f, 0.5f, 0.5f, 0f);
        public Matrix4x4 View => Rows(1f, 1f, -1f, 0f, 0f, 0f);
        public static Matrix4x4 Projection { get { var m = Matrix4x4.identity; m.m00 = m.m11 = 1f / Half; m.m22 = -2f / Deep; m.m23 = -1f; return m; } }
    }
}
