using System;
using UnityEngine;

namespace Spy.Sim
{
    /// <summary>
    /// The shadows: how far away from the sun the first thing in its way is, all over the island. Worked out once when it is dealt,
    /// for nothing on it moves much. The shader looks it up.
    /// </summary>
    public sealed class Sun
    {
        public const int Wide = 1536;
        const float Reach = 9.4f, Away = 20f; // from the middle of the map to its edge
        /// <summary>Towards it.</summary>
        public static readonly Vector3 Way = new Vector3(-0.46f, 0.80f, 0.39f).normalized;

        static readonly Vector3 right = Vector3.Cross(Vector3.up, Way).normalized, up = Vector3.Cross(Way, right);
        public readonly float[] Far = new float[Wide * Wide];

        /// <summary>From the world to the map: x and y from 0 to 1, z how far away from the sun.</summary>
        public static Matrix4x4 ToMap
        {
            get
            {
                float k = 0.5f / Reach;
                var m = Matrix4x4.identity;
                m.m00 = right.x * k; m.m01 = right.y * k; m.m02 = right.z * k; m.m03 = 0.5f;
                m.m10 = up.x * k; m.m11 = up.y * k; m.m12 = up.z * k; m.m13 = 0.5f;
                m.m20 = -Way.x; m.m21 = -Way.y; m.m22 = -Way.z; m.m23 = Away;
                return m;
            }
        }

        public Sun(Hunt hunt)
        {
            for (int i = 0; i < Far.Length; i++) Far[i] = 99f;
            foreach (var p in hunt.Isle.Props) Add(p.What, p.At, p.Yaw, p.Size);
            for (int i = 0; i < hunt.All.Length; i++) Add(hunt.Shape(i), hunt.At(i), hunt.All[i].Yaw, 1f);
        }

        void Add(Solid s, Vector3 at, float yaw, float size)
        {
            float sin = Mathf.Sin(yaw * Mathf.Deg2Rad), cos = Mathf.Cos(yaw * Mathf.Deg2Rad);
            var map = ToMap;
            Vector3 In(Vector3 v)
            {
                v = Isle.Turned(v, sin, cos) * size + at;
                return new Vector3((map.m00 * v.x + map.m01 * v.y + map.m02 * v.z + map.m03) * Wide - 0.5f, (map.m10 * v.x + map.m11 * v.y + map.m12 * v.z + map.m13) * Wide - 0.5f, map.m20 * v.x + map.m21 * v.y + map.m22 * v.z + map.m23);
            }
            for (int i = 0; i < s.At.Length; i += 3) Fill(In(s.At[i]), In(s.At[i + 1]), In(s.At[i + 2]));
        }

        void Fill(Vector3 a, Vector3 b, Vector3 c)
        {
            float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            if (Math.Abs(area) < 1e-6f) return;
            int x0 = Math.Max(0, (int)Math.Ceiling(Math.Min(a.x, Math.Min(b.x, c.x)))), x1 = Math.Min(Wide - 1, (int)Math.Floor(Math.Max(a.x, Math.Max(b.x, c.x))));
            int y0 = Math.Max(0, (int)Math.Ceiling(Math.Min(a.y, Math.Min(b.y, c.y)))), y1 = Math.Min(Wide - 1, (int)Math.Floor(Math.Max(a.y, Math.Max(b.y, c.y))));
            float inv = 1f / area, ux = (c.y - a.y) * inv, uy = -(c.x - a.x) * inv, vx = -(b.y - a.y) * inv, vy = (b.x - a.x) * inv;
            for (int y = y0; y <= y1; y++)
            {
                float u = (x0 - a.x) * ux + (y - a.y) * uy, v = (x0 - a.x) * vx + (y - a.y) * vy;
                for (int x = x0, i = y * Wide + x0; x <= x1; x++, i++, u += ux, v += vx)
                {
                    if (u < -1e-4f || v < -1e-4f || u + v > 1.0001f) continue;
                    float z = a.z + (b.z - a.z) * u + (c.z - a.z) * v;
                    if (z < Far[i]) Far[i] = z;
                }
            }
        }
    }
}
