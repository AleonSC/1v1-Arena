using UnityEngine;

namespace Sunder.Sim
{
    /// <summary>The columns that stand in the water. Art/Sunder/basin.py has the same list: change both.</summary>
    public static class Basin
    {
        public struct Column { public float X, Z, Radius, High; }

        static Column C(float x, float z, float radius, float high) => new Column { X = x, Z = z, Radius = radius, High = high };

        public static readonly Column[] Columns =
        {
            C(24f, 10f, 3.2f, 19f), C(-22f, 14f, 3.6f, 24f), C(6f, 31f, 2.8f, 14f), C(-10f, -29f, 3.4f, 21f), C(30f, -21f, 3f, 27f),
            C(-34f, -14f, 3.2f, 16f), C(45f, 22f, 4f, 31f), C(-30f, 41f, 3.8f, 28f), C(16f, -47f, 3.6f, 18f), C(-51f, 20f, 3.4f, 22f),
            C(53f, -10f, 3f, 15f), C(-43f, -41f, 4.2f, 33f), C(23f, 55f, 3.4f, 23f), C(41f, -46f, 3.2f, 20f),
        };
        public const int Count = 14, All = (1 << Count) - 1;

        /// <summary>The first column still standing within `extra` of a spot, or -1.</summary>
        public static int At(int standing, Vector3 p, float extra)
        {
            for (int i = 0; i < Count; i++)
            {
                if ((standing & 1 << i) == 0) continue;
                var c = Columns[i];
                float dx = p.x - c.X, dz = p.z - c.Z, r = c.Radius + extra;
                if (p.y < c.High && dx * dx + dz * dz < r * r) return i;
            }
            return -1;
        }

        /// <summary>How far along a line the first standing column is, or `far` if there is none before that.</summary>
        public static float Along(int standing, Vector3 from, Vector3 way, float far, float extra, out int hit)
        {
            hit = -1;
            for (int i = 0; i < Count; i++)
            {
                if ((standing & 1 << i) == 0) continue;
                var c = Columns[i];
                float ox = from.x - c.X, oz = from.z - c.Z, r = c.Radius + extra;
                float a = way.x * way.x + way.z * way.z, b = ox * way.x + oz * way.z, d = ox * ox + oz * oz - r * r;
                if (a < 1e-6f || d < 0f) continue;
                float s = b * b - a * d;
                if (s < 0f) continue;
                float t = (-b - Mathf.Sqrt(s)) / a;
                if (t < 0f || t >= far || from.y + way.y * t > c.High) continue;
                far = t; hit = i;
            }
            return far;
        }
    }
}
