using UnityEngine;

namespace Spy.Sim
{
    /// <summary>What a player points at: goes along a line through the picture until it meets something. No physics needed.</summary>
    public static class Finger
    {
        /// <summary>Nothing there at all, or only the island.</summary>
        public const int Air = -2, Island = -1;

        /// <summary>
        /// What is under the ring: one of the things, the island, or only air. If it is just besides something that is still to be
        /// found, that will do.
        /// </summary>
        public static int At(Hunt hunt, Lens lens)
        {
            Vector3 eye = lens.Eye;
            int hit = Along(hunt, eye, lens.Way(lens.Ring));
            if (hit >= 0 && Wanted(hunt, hit)) return hit;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                int near = Along(hunt, eye, lens.Way(lens.Ring + new Vector2(Mathf.Sin(a) / lens.Aspect, Mathf.Cos(a)) * (Rules.Slack * 2f)));
                if (near >= 0 && Wanted(hunt, near)) return near;
            }
            return hit;
        }

        static bool Wanted(Hunt hunt, int placed) { int e = hunt.Entry(placed); return e >= 0 && hunt.Owner[e] < 0; }

        public static int Along(Hunt hunt, Vector3 from, Vector3 way)
        {
            float near = 1e9f;
            int hit = Air;
            foreach (var p in hunt.Isle.Props) if (Meets(p.What, p.At, p.Yaw, p.Size, from, way, ref near)) hit = Island;
            for (int i = 0; i < hunt.All.Length; i++) if (Meets(hunt.Shape(i), hunt.At(i), hunt.All[i].Yaw, 1f, from, way, ref near)) hit = i;
            return hit;
        }

        /// <summary>Whether it gets there before `near`, which it then moves up to.</summary>
        static bool Meets(Solid s, Vector3 at, float yaw, float size, Vector3 from, Vector3 way, ref float near)
        {
            // Into its own space, where it is one big and faces ahead
            float sin = Mathf.Sin(-yaw * Mathf.Deg2Rad), cos = Mathf.Cos(-yaw * Mathf.Deg2Rad);
            Vector3 o = Isle.Turned(from - at, sin, cos) / size, d = Isle.Turned(way, sin, cos);
            Vector3 m = s.Middle - o;
            float along = Vector3.Dot(m, d);
            if ((m - d * along).sqrMagnitude > s.Reach * s.Reach || along + s.Reach < 0f || (along - s.Reach) * size > near) return false;
            float best = near / size;
            bool hit = false;
            var v = s.At;
            for (int i = 0; i < v.Length; i += 3)
            {
                float ax = v[i].x - o.x, ay = v[i].y - o.y, az = v[i].z - o.z;
                float e1x = v[i + 1].x - v[i].x, e1y = v[i + 1].y - v[i].y, e1z = v[i + 1].z - v[i].z, e2x = v[i + 2].x - v[i].x, e2y = v[i + 2].y - v[i].y, e2z = v[i + 2].z - v[i].z;
                float px = d.y * e2z - d.z * e2y, py = d.z * e2x - d.x * e2z, pz = d.x * e2y - d.y * e2x;
                float det = e1x * px + e1y * py + e1z * pz;
                if (det > -1e-12f && det < 1e-12f) continue;
                float inv = 1f / det, u = -(ax * px + ay * py + az * pz) * inv;
                if (u < 0f || u > 1f) continue;
                float qx = -(ay * e1z - az * e1y), qy = -(az * e1x - ax * e1z), qz = -(ax * e1y - ay * e1x);
                float w = (d.x * qx + d.y * qy + d.z * qz) * inv;
                if (w < 0f || u + w > 1f) continue;
                float t = (e2x * qx + e2y * qy + e2z * qz) * inv;
                if (t > 0.001f && t < best) { best = t; hit = true; }
            }
            if (hit) near = best * size;
            return hit;
        }
    }
}
