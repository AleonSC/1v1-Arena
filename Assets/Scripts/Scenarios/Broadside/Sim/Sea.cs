using UnityEngine;

namespace Ships.Sim
{
    /// <summary>A rock standing in the sea. It narrows towards the top.</summary>
    public struct Rock
    {
        public Vector2 At;
        public float Radius, High;
        /// <summary>Which model, and how it is turned.</summary>
        public int Look;
        public float Turn;
        public Rock(float x, float z, float radius, float high, int look, float turn) { At = new Vector2(x, z); Radius = radius; High = high; Look = look; Turn = turn; }
    }

    /// <summary>The waves and the rocks. Ships.cginc raises the sea with the same waves: change both.</summary>
    public static class Sea
    {
        /// <summary>Which way each wave runs (x, z), waves per metre times 2 pi, and how high.</summary>
        static readonly Vector4[] waves =
        {
            Wave(20f, 47f, 0.62f), Wave(-14f, 29f, 0.40f), Wave(48f, 17.5f, 0.23f), Wave(-42f, 10.6f, 0.13f), Wave(5f, 6.4f, 0.075f),
        };
        public static Vector4[] Waves => waves;

        static Vector4 Wave(float degrees, float length, float high)
        {
            float k = 2f * Mathf.PI / length, a = degrees * Mathf.Deg2Rad;
            return new Vector4(Mathf.Sin(a) * k, Mathf.Cos(a) * k, Mathf.Sqrt(9.8f * k) * 0.85f, high);
        }

        /// <summary>How high the waves run: the squall more than doubles them.</summary>
        public static float Swell(float squall) => Mathf.Lerp(0.72f, 1.75f, squall);

        const float Middle = 0.4658f; // of exp(sin - 1), so that the sea stays level
        public static float Height(Vector2 at, float time, float swell)
        {
            float h = 0f;
            foreach (var w in waves) h += w.w * (Mathf.Exp(Mathf.Sin(at.x * w.x + at.y * w.y - time * w.z) - 1f) - Middle);
            return h * swell;
        }

        /// <summary>The first is the island with the lighthouse. Left and right mirror each other, so neither player is better off.</summary>
        public static readonly Rock[] Rocks =
        {
            new Rock(0f, 30f, 11f, 10f, 0, 180f),
            new Rock(-62f, 6f, 6f, 9f, 2, 10f), new Rock(62f, 6f, 6f, 9f, 2, 190f),
            new Rock(0f, -62f, 5f, 11f, 1, 100f),
        };

        /// <summary>Whether a shot at this spot is in a rock.</summary>
        public static bool InRock(Vector3 p)
        {
            foreach (var r in Rocks)
            {
                float d = (new Vector2(p.x, p.z) - r.At).magnitude;
                if (p.y < r.High && d < r.Radius * (1f - 0.5f * Mathf.Clamp01(p.y / r.High))) return true;
                if (r.Look == 0 && p.y < 21f && (new Vector2(p.x, p.z) - LighthouseAt).sqrMagnitude < 2.6f) return true;
            }
            return false;
        }

        public static readonly Vector2 LighthouseAt = new Vector2(0f, 31.5f);

        /// <summary>Whether a rock stands between two spots.</summary>
        public static bool Blocked(Vector2 a, Vector2 b, float margin = 0f)
        {
            foreach (var r in Rocks)
            {
                var ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(r.At - a, ab) / Mathf.Max(ab.sqrMagnitude, 0.01f));
                if ((a + ab * t - r.At).magnitude < r.Radius * 0.85f + margin) return true;
            }
            return false;
        }
    }

    /// <summary>Directions, without Unity's own quaternions, so that the rules also run outside it.</summary>
    public static class Geo
    {
        /// <summary>Yaw 0 looks along +z and goes clockwise seen from above.</summary>
        public static Vector2 Heading(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        public static float YawOf(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        public static Vector3 Way(float yaw, float pitch)
        {
            float c = Mathf.Cos(pitch * Mathf.Deg2Rad);
            return new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad) * c, Mathf.Sin(pitch * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad) * c);
        }
        public static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
        public static float Wrap(float a) => Mathf.DeltaAngle(0f, a);
    }

    /// <summary>Where a ship is and how it leans.</summary>
    public struct Berth
    {
        public Vector3 At, Right, Up, Ahead;

        /// <summary>yaw clockwise, pitch bow up, roll starboard down.</summary>
        public static Berth Of(Vector3 at, float yaw, float pitch, float roll)
        {
            var ahead = Geo.Way(yaw, pitch);
            var right = new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad), 0f, -Mathf.Sin(yaw * Mathf.Deg2Rad));
            var up = Vector3.Cross(ahead, right);
            float c = Mathf.Cos(roll * Mathf.Deg2Rad), s = Mathf.Sin(roll * Mathf.Deg2Rad);
            return new Berth { At = at, Ahead = ahead, Right = right * c - up * s, Up = up * c + right * s };
        }

        public Vector3 Out(Vector3 p) => At + Right * p.x + Up * p.y + Ahead * p.z;
        public Vector3 OutWay(Vector3 v) => Right * v.x + Up * v.y + Ahead * v.z;
        public Vector3 In(Vector3 p) { p -= At; return InWay(p); }
        public Vector3 InWay(Vector3 v) => new Vector3(Vector3.Dot(v, Right), Vector3.Dot(v, Up), Vector3.Dot(v, Ahead));
    }
}
