using System.Collections.Generic;
using UnityEngine;

namespace Neon.Sim
{
    /// <summary>The glass box: what a ball does when it meets a wall, and where it will go.</summary>
    public static class Court
    {
        /// <summary>From the middle of the court to where the middle of a ball turns round.</summary>
        public static readonly Vector3 Low = new Vector3(-Rules.HalfWide + Rules.Radius, Rules.Radius, -Rules.HalfLong + Rules.Radius), High = new Vector3(Rules.HalfWide - Rules.Radius, Rules.High - Rules.Radius, Rules.HalfLong - Rules.Radius);

        /// <summary>A direction, from degrees to the right and up as that player sees it.</summary>
        public static Vector3 Way(int who, float yaw, float pitch)
        {
            float y = yaw * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad, face = who == 0 ? 1f : -1f;
            return new Vector3(Mathf.Sin(y) * Mathf.Cos(p) * face, Mathf.Sin(p), Mathf.Cos(y) * Mathf.Cos(p) * face);
        }

        /// <summary>And the degrees from a direction.</summary>
        public static void Angles(int who, Vector3 way, out float yaw, out float pitch)
        {
            float face = who == 0 ? 1f : -1f;
            yaw = Mathf.Atan2(way.x * face, way.z * face) * Mathf.Rad2Deg;
            pitch = Mathf.Atan2(way.y, Mathf.Sqrt(way.x * way.x + way.z * way.z)) * Mathf.Rad2Deg;
        }

        /// <summary>Straight on until the next wall: how far that is, and which way the wall looks.</summary>
        public static float Next(Vector3 from, Vector3 way, out Vector3 normal)
        {
            float far = float.MaxValue;
            normal = Vector3.up;
            for (int k = 0; k < 3; k++)
            {
                if (Mathf.Abs(way[k]) < 1e-6f) continue;
                float to = ((way[k] > 0f ? High[k] : Low[k]) - from[k]) / way[k];
                if (to < 0f) to = 0f;
                if (to >= far) continue;
                far = to;
                normal = Vector3.zero;
                normal[k] = way[k] > 0f ? -1f : 1f;
            }
            return far;
        }

        /// <summary>Moves a ball in a straight line and off the walls. Returns how many it met; the last one is in at and normal.</summary>
        public static int Fly(ref Vector3 pos, ref Vector3 vel, float dt, out Vector3 at, out Vector3 normal)
        {
            int met = 0;
            at = pos; normal = Vector3.up;
            float speed = vel.magnitude, left = speed * dt;
            if (speed < 1e-4f) return 0;
            Vector3 way = vel / speed;
            for (int k = 0; k < 4 && left > 1e-5f; k++)
            {
                float far = Next(pos, way, out var n);
                if (far > left) { pos += way * left; break; }
                pos += way * far;
                left -= far;
                if (Vector3.Dot(way, n) < 0f) { way = Vector3.Reflect(way, n); met++; at = pos - n * Rules.Radius; normal = n; }
            }
            vel = way * speed;
            pos = Inside(pos);
            return met;
        }

        public static Vector3 Inside(Vector3 p) => new Vector3(Mathf.Clamp(p.x, Low.x, High.x), Mathf.Clamp(p.y, Low.y, High.y), Mathf.Clamp(p.z, Low.z, High.z));

        /// <summary>The corners of the way a throw takes, over so many walls.</summary>
        public static void Path(Vector3 from, Vector3 way, int walls, List<Vector3> into)
        {
            into.Clear();
            into.Add(from);
            for (int k = 0; k <= walls; k++)
            {
                float far = Next(from, way, out var n);
                from += way * far;
                into.Add(from);
                way = Vector3.Reflect(way, n);
            }
        }

        /// <summary>How near that comes to a spot. walls: how many it had met by then; along: how far it had come.</summary>
        public static float Near(Vector3 from, Vector3 way, int most, Vector3 spot, out int walls, out float along)
        {
            float best = float.MaxValue, come = 0f;
            walls = 0; along = 0f;
            for (int k = 0; k <= most; k++)
            {
                float far = Next(from, way, out var n), t = Mathf.Clamp(Vector3.Dot(spot - from, way), 0f, far), off = (from + way * t - spot).magnitude;
                if (off < best) { best = off; walls = k; along = come + t; }
                from += way * far; come += far;
                way = Vector3.Reflect(way, n);
            }
            return best;
        }

        /// <summary>Where a spot seems to be when you look at it in a wall: aim there, and the ball ends up at the spot. wall: 0 left, 1 right (across the court), 2 floor, 3 ceiling.</summary>
        public static Vector3 Mirrored(Vector3 spot, int wall)
        {
            switch (wall)
            {
                case 0: spot.x = 2f * Low.x - spot.x; break;
                case 1: spot.x = 2f * High.x - spot.x; break;
                case 2: spot.y = 2f * Low.y - spot.y; break;
                default: spot.y = 2f * High.y - spot.y; break;
            }
            return spot;
        }

        public static float Distance(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float l = d.sqrMagnitude;
            return (p - a - d * (l > 1e-8f ? Mathf.Clamp01(Vector3.Dot(p - a, d) / l) : 0f)).magnitude;
        }
    }
}
