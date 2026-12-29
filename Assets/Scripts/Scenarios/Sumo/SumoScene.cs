using Sumo.Sim;
using UnityEngine;

namespace Sumo
{
    /// <summary>What goes on round the ring: boats full of people, lanterns that drift on the lake, and all the light there is. In numbers only.</summary>
    public static class SumoScene
    {
        public const float Water = SumoFigure.Water;
        /// <summary>Four boats, red's, blue's and two of anybody's, and then the drifting lanterns: one bone each in Floats.bytes.</summary>
        public const int Boats = 4, Floats = 14;
        /// <summary>Everything that shines: the four lanterns on posts, those on the boats, those that drift.</summary>
        public const int Lamps = 4 + Floats;

        /// <summary>Where a boat lies and which way it points, or where a lantern drifts about.</summary>
        static readonly Vector3[] places =
        {
            new Vector3(-14.6f, 4.2f, 62f), new Vector3(15.0f, 3.6f, 122f), new Vector3(14.2f, 22.8f, 12f), new Vector3(16.4f, 13.4f, 158f),
            new Vector3(-10.4f, -3.6f, 0f), new Vector3(10.6f, -2.6f, 0f), new Vector3(-11.6f, 10.6f, 0f), new Vector3(1.2f, 14.6f, 0f), new Vector3(-2.6f, 21.5f, 0f),
            new Vector3(11.4f, 9.4f, 0f), new Vector3(17.6f, 19.0f, 0f), new Vector3(-17.8f, 19.6f, 0f), new Vector3(3.2f, 26.5f, 0f), new Vector3(-20.6f, 7.0f, 0f),
        };
        static readonly Vector3[] onPosts = { new Vector3(-10.45f, 1.35f, 7.6f), new Vector3(10.45f, 1.35f, 7.6f), new Vector3(-11.55f, 1.35f, -1.6f), new Vector3(11.55f, 1.35f, -1.6f) };

        public static void Float(int k, float t, out Vector3 at, out Quaternion turn)
        {
            var p = places[k];
            float u = t * 0.6f + k * 2.4f;
            if (k < Boats)
            {
                at = new Vector3(p.x + 0.25f * Mathf.Sin(u * 0.4f), Water + 0.05f + 0.07f * Mathf.Sin(u * 1.7f), p.y + 0.2f * Mathf.Cos(u * 0.33f));
                turn = Quaternion.Euler(2.2f * Mathf.Sin(u * 1.3f), p.z + 3f * Mathf.Sin(u * 0.3f), 1.8f * Mathf.Sin(u * 1.7f + 1f));
            }
            else
            {
                at = new Vector3(p.x + 0.9f * Mathf.Sin(u * 0.21f), Water + 0.05f * Mathf.Sin(u * 2f), p.y + 0.7f * Mathf.Cos(u * 0.17f));
                turn = Quaternion.Euler(4f * Mathf.Sin(u * 1.9f), u * 7f, 4f * Mathf.Sin(u * 1.6f + 1f));
            }
        }

        /// <summary>The bones of all that floats, three rows each.</summary>
        public static void Rows(float t, Vector4[] rows)
        {
            for (int k = 0; k < Floats; k++) { Float(k, t, out var at, out var turn); Put(rows, k, at, turn, 1f); }
        }

        public static void Put(Vector4[] rows, int k, Vector3 at, Quaternion turn, float size)
        {
            Vector3 x = turn * Vector3.right * size, y = turn * Vector3.up * size, z = turn * Vector3.forward * size;
            rows[k * 3] = new Vector4(x.x, y.x, z.x, at.x);
            rows[k * 3 + 1] = new Vector4(x.y, y.y, z.y, at.y);
            rows[k * 3 + 2] = new Vector4(x.z, y.z, z.z, at.z);
        }

        /// <summary>Where everything is that shines, and how bright: they flicker.</summary>
        public static void Shine(float t, Vector4[] into)
        {
            for (int i = 0; i < 4; i++) into[i] = Lamp(onPosts[i], 1f, t, i);
            for (int k = 0; k < Floats; k++)
            {
                Float(k, t, out var at, out var turn);
                into[4 + k] = k < Boats ? Lamp(at + turn * new Vector3(k < 2 ? 2.72f : 2.16f, 1.48f, 0f), 0.34f, t, k + 4) : Lamp(at + turn * new Vector3(0f, 0.42f, 0f), 0.42f, t, k + 4);
            }
        }

        static Vector4 Lamp(Vector3 at, float bright, float t, int n) => new Vector4(at.x, at.y, at.z, bright * (1f + 0.05f * Mathf.Sin(t * 7.1f + n * 2.1f) + 0.04f * Mathf.Sin(t * 11.3f + n)));

        // ---------------------------------------------------------------- what the shaders ask about the bout

        /// <summary>How large the ring is, how red its edge glows, how much of the round is over.</summary>
        public static Vector4 Ring(SumoState s, float t) => new Vector4(s.Radius, Mathf.InverseLerp(0.55f, 1f, s.Progress) * (0.5f + 0.5f * Mathf.Sin(t * 8f)), s.Progress, 0f);

        /// <summary>Where somebody stands, how large they are, how firmly they are planted.</summary>
        public static Vector4 Feet(SumoState s, int i) { Ball b = s.Balls[i]; return new Vector4(b.At.x, b.At.z, b.Grow, b.Planted ? 1f : 0f); }

        /// <summary>Which way they look, and 1 as long as they are on the ring.</summary>
        public static Vector4 Guard(SumoState s, int i) { Ball b = s.Balls[i]; float a = b.Yaw * Mathf.Deg2Rad; return new Vector4(Mathf.Sin(a), Mathf.Cos(a), Mathf.InverseLerp(-0.5f, 0f, b.Feet.y + 0.1f), 0f); }

        /// <summary>The rice ball turns, and hovers by itself (SumoState.RiceAt has that in it).</summary>
        public static void Rice(SumoState s, float t, float size, Vector4[] rows) => Put(rows, 0, s.RiceAt, Quaternion.Euler(0f, t * 100f, 0f) * Quaternion.Euler(-14f, 0f, 0f), size * 1.4f);
    }

    /// <summary>The moon, and the picture of what its light reaches.</summary>
    public static class SumoMoon
    {
        /// <summary>Towards it.</summary>
        public static readonly Vector3 Way = new Vector3(-0.46f, 0.80f, -0.10f).normalized;
        const float Half = 10.2f, Deep = 40f;
        static readonly Vector3 middle = new Vector3(0f, -0.4f, 0f);

        static Matrix4x4 Rows(float x, float y, float z, float addX, float addY, float addZ)
        {
            Vector3 f = -Way, r = Vector3.Cross(Vector3.up, f).normalized, u = Vector3.Cross(f, r), o = middle + Way * (Deep * 0.5f);
            var m = Matrix4x4.identity;
            m.m00 = r.x * x; m.m01 = r.y * x; m.m02 = r.z * x; m.m03 = -Vector3.Dot(r, o) * x + addX;
            m.m10 = u.x * y; m.m11 = u.y * y; m.m12 = u.z * y; m.m13 = -Vector3.Dot(u, o) * y + addY;
            m.m20 = f.x * z; m.m21 = f.y * z; m.m22 = f.z * z; m.m23 = -Vector3.Dot(f, o) * z + addZ;
            return m;
        }

        /// <summary>From the world into that picture (0 to 1), and how far from the light, in metres.</summary>
        public static Matrix4x4 ToMap => Rows(0.5f / Half, 0.5f / Half, 1f, 0.5f, 0.5f, 0f);
        public static Matrix4x4 View => Rows(1f, 1f, -1f, 0f, 0f, 0f);
        public static Matrix4x4 Projection { get { var m = Matrix4x4.identity; m.m00 = m.m11 = 1f / Half; m.m22 = -2f / Deep; m.m23 = -1f; return m; } }
    }
}
