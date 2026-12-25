using UnityEngine;

namespace Masked.Sim
{
    public enum Place : byte { Punch, Painting, Clock, Piano, Roses }

    /// <summary>The floor: walls, what stands on it, and where the errands are. (0, 0) is the middle, y points away from the camera.</summary>
    public static class Ballroom
    {
        public const float HalfWidth = 12f, HalfDepth = 6.5f;
        /// <summary>The doors are in the middle of the side walls.</summary>
        public const float DoorAt = 1f;

        public readonly struct Station
        {
            public readonly Vector2 At;
            /// <summary>Nobody walks closer than Solid; an errand counts within Reach.</summary>
            public readonly float Solid, Reach;
            public Station(float x, float y, float solid, float reach) { At = new Vector2(x, y); Solid = solid; Reach = reach; }
        }

        /// <summary>In the order of Place.</summary>
        public static readonly Station[] Stations =
        {
            new Station(-8.6f, -1.8f, 0.95f, 2.5f),
            new Station(-6.4f, 6.5f, 0f, 2.6f),
            new Station(0.6f, 6.3f, 0.6f, 2.6f),
            new Station(8.2f, 4.95f, 1.25f, 2.8f),
            new Station(6.6f, -3f, 0.75f, 2.4f),
        };

        /// <summary>The nearest spot to `p` where someone can stand.</summary>
        public static Vector2 Settle(Vector2 p, float body = Rules.Body)
        {
            foreach (var s in Stations)
            {
                var off = p - s.At;
                float least = s.Solid + body;
                if (s.Solid <= 0f || off.sqrMagnitude >= least * least) continue;
                p = s.At + (off.sqrMagnitude > 1e-6f ? off.normalized : Vector2.down) * least;
            }
            float w = HalfWidth - body, d = HalfDepth - body;
            p = new Vector2(Mathf.Clamp(p.x, -w, w), Mathf.Clamp(p.y, -d, d));
            foreach (var s in Stations) // the wall may have pushed them back into something that stands against it: sideways, then
            {
                float least = s.Solid + body, up = p.y - s.At.y;
                if (s.Solid <= 0f || (p - s.At).sqrMagnitude >= least * least - 1e-4f) continue;
                p.x = s.At.x + Mathf.Sqrt(Mathf.Max(0f, least * least - up * up)) * (p.x < s.At.x ? -1f : 1f);
            }
            return p;
        }

        public static bool Open(Vector2 p, float body = Rules.Body) => (Settle(p, body) - p).sqrMagnitude < 1e-6f;

        /// <summary>The station whose errand can be done from here, or -1.</summary>
        public static int StationAt(Vector2 p)
        {
            for (int i = 0; i < Stations.Length; i++)
                if ((p - Stations[i].At).sqrMagnitude <= Stations[i].Reach * Stations[i].Reach) return i;
            return -1;
        }

        public static Vector2 NearestDoor(Vector2 p) => new Vector2(p.x < 0f ? -HalfWidth : HalfWidth, DoorAt);

        /// <summary>Degrees, clockwise, 0 = away from the camera.</summary>
        public static float YawOf(Vector2 dir) => Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
        public static Vector2 Heading(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        /// <summary>From a to b the short way round, -180 to 180. (Mathf.DeltaAngle, without needing the engine.)</summary>
        public static float Turn(float a, float b)
        {
            float d = (b - a) % 360f;
            return d > 180f ? d - 360f : d < -180f ? d + 360f : d;
        }
        public static float TurnTowards(float a, float b, float most) => a + Mathf.Clamp(Turn(a, b), -most, most);
    }
}
