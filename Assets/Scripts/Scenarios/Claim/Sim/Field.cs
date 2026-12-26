using System.Collections.Generic;
using UnityEngine;

namespace Claim.Sim
{
    public enum Ore { Iron, Gold, Crystal, Nugget }

    /// <summary>One asteroid. Its surface is a distance from its middle for every direction, so that what you bump into and what you see are the same thing.</summary>
    public sealed class Rock
    {
        public Vector3 Pos, Axis;
        public float Size, Spin; // degrees a second
        /// <summary>Of its other half: the same rock, turned half round, on the other side of the field.</summary>
        public bool Flip;
        /// <summary>The one in the middle, which is its own other half.</summary>
        public bool Middle;
        public int Seed;
        public Vector3 Stretch;
        public Vector4[] Craters; // which way, and how wide (as the cosine at its rim)

        public const float Highest = 1.42f; // no part of it is further out than this, times its size

        public static Vector3 Half(Vector3 v) => new Vector3(-v.x, v.y, -v.z);

        /// <summary>How far out the surface is that way, on a rock that hasn't turned.</summary>
        public float Height(Vector3 way)
        {
            if (Middle) return (Shape(way) + Shape(Half(way))) * 0.5f;
            return Shape(Flip ? Half(way) : way);
        }

        float Shape(Vector3 d)
        {
            float x = d.x / Stretch.x, y = d.y / Stretch.y, z = d.z / Stretch.z, h = 1f / Mathf.Sqrt(x * x + y * y + z * z);
            h += 0.36f * Noise(d * 1.25f, Seed) + 0.15f * Noise(d * 2.9f, Seed + 7) + 0.055f * Noise(d * 6.5f, Seed + 13);
            foreach (var c in Craters)
            {
                float near = d.x * c.x + d.y * c.y + d.z * c.z;
                if (near < c.w - 0.06f) continue;
                float u = Mathf.Clamp01((near - c.w) / (1f - c.w)), rim = Mathf.Clamp01(1f - Mathf.Abs(near - c.w) / 0.06f);
                h += 0.035f * rim * rim - 0.13f * (1f - (1f - u) * (1f - u));
            }
            return Size * Mathf.Clamp(h, 0.55f, Highest);
        }

        // ---------------------------------------------------------------- noise

        static float Grid(int x, int y, int z, int seed, float fx, float fy, float fz)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177 + seed * 1103515245);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                // One of twelve slopes
                switch (h % 12u)
                {
                    case 0: return fx + fy; case 1: return -fx + fy; case 2: return fx - fy; case 3: return -fx - fy;
                    case 4: return fx + fz; case 5: return -fx + fz; case 6: return fx - fz; case 7: return -fx - fz;
                    case 8: return fy + fz; case 9: return -fy + fz; case 10: return fy - fz; default: return -fy - fz;
                }
            }
        }

        static float Ease(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);

        /// <summary>Smooth and shapeless, about -1 to 1.</summary>
        public static float Noise(Vector3 p, int seed)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
            float fx = p.x - x, fy = p.y - y, fz = p.z - z, u = Ease(fx), v = Ease(fy), w = Ease(fz);
            float Mix(float a, float b, float t) => a + (b - a) * t;
            return Mix(
                Mix(Mix(Grid(x, y, z, seed, fx, fy, fz), Grid(x + 1, y, z, seed, fx - 1f, fy, fz), u), Mix(Grid(x, y + 1, z, seed, fx, fy - 1f, fz), Grid(x + 1, y + 1, z, seed, fx - 1f, fy - 1f, fz), u), v),
                Mix(Mix(Grid(x, y, z + 1, seed, fx, fy, fz - 1f), Grid(x + 1, y, z + 1, seed, fx - 1f, fy, fz - 1f), u), Mix(Grid(x, y + 1, z + 1, seed, fx, fy - 1f, fz - 1f), Grid(x + 1, y + 1, z + 1, seed, fx - 1f, fy - 1f, fz - 1f), u), v), w);
        }

        // ---------------------------------------------------------------- where it is by now

        public Quaternion Turn(float time) => Quaternion.AngleAxis(Spin * time, Axis);

        /// <summary>Less than nothing inside it. Never says more than there really is, so that it can be walked along a line.</summary>
        public float Room(Vector3 p, float time)
        {
            var d = p - Pos;
            float far = d.magnitude, round = Size * Highest;
            if (far > round + 2f) return far - round;
            if (far < 0.01f) return -Size;
            return (far - Height(Quaternion.Inverse(Turn(time)) * (d / far))) * 0.8f;
        }

        /// <summary>Which way is out, on the surface near p.</summary>
        public Vector3 Out(Vector3 p, float time)
        {
            var back = Quaternion.Inverse(Turn(time));
            var d = back * (p - Pos);
            return Turn(time) * Slope(d);
        }

        /// <summary>The same on a rock that hasn't turned; d from its middle.</summary>
        public Vector3 Slope(Vector3 d)
        {
            float e = Size * 0.03f;
            float F(Vector3 q) { float m = q.magnitude; return m < 0.01f ? 0f : m - Height(q / m); }
            var n = new Vector3(F(d + new Vector3(e, 0f, 0f)) - F(d - new Vector3(e, 0f, 0f)), F(d + new Vector3(0f, e, 0f)) - F(d - new Vector3(0f, e, 0f)), F(d + new Vector3(0f, 0f, e)) - F(d - new Vector3(0f, 0f, e)));
            return n.sqrMagnitude > 1e-10f ? n.normalized : d.normalized;
        }
    }

    /// <summary>Where ore can be cut out of a rock.</summary>
    public struct Vein
    {
        public int Rock;
        public Ore Kind;
        /// <summary>On the rock before it began to turn, from its middle; and which way is out there.</summary>
        public Vector3 At, Out;
    }

    /// <summary>
    /// The asteroids and their veins, grown from a seed, so that only the seed has to be sent. What lies on the red side lies on the
    /// blue side too, turned half round: neither of them has it better. The richest rock is in the middle.
    /// </summary>
    public sealed class Field
    {
        public readonly int Seed;
        public readonly List<Rock> Rocks = new List<Rock>();
        public readonly List<Vein> Veins = new List<Vein>();

        public Field(int seed)
        {
            Seed = seed;
            var luck = new System.Random(seed);
            float Any(float a, float b) => a + (b - a) * (float)luck.NextDouble();
            Vector3 Way() { for (; ; ) { var v = new Vector3(Any(-1f, 1f), Any(-1f, 1f), Any(-1f, 1f)); float m = v.magnitude; if (m > 0.1f && m <= 1f) return v / m; } }
            Rock Make(Vector3 at, float size)
            {
                var craters = new Vector4[4];
                for (int k = 0; k < craters.Length; k++) { var w = Way(); craters[k] = new Vector4(w.x, w.y, w.z, Mathf.Cos(Any(0.22f, 0.52f))); }
                return new Rock { Pos = at, Size = size, Seed = luck.Next(100000), Axis = Way(), Spin = Any(0.8f, 2.2f), Stretch = new Vector3(Any(0.86f, 1.12f), Any(0.78f, 1f), Any(0.86f, 1.12f)), Craters = craters };
            }

            var middle = Make(new Vector3(0f, -9f, 0f), 17f);
            middle.Middle = true; middle.Axis = Vector3.up; middle.Spin = 1.6f;
            Rocks.Add(middle);
            for (int tries = 0; Rocks.Count < 13 && tries < 4000; tries++)
            {
                // Big ones first, and nothing in the way of a ship's mouth
                float size = Rocks.Count < 5 ? Any(11f, 15f) : Rocks.Count < 9 ? Any(8f, 11f) : Any(5f, 7.5f);
                var at = new Vector3(Any(-74f, 0f), Any(-34f, 36f), Any(-66f, 66f));
                bool free = Mathf.Abs(at.y) + Mathf.Abs(at.z) > 26f || at.x > -52f;
                foreach (var r in Rocks) if ((r.Pos - at).magnitude < (r.Size + size) * 1.25f + 7f) free = false;
                if ((Rock.Half(at) - at).magnitude < size * 2.5f + 8f) free = false;
                if (!free) continue;
                var one = Make(at, size);
                Rocks.Add(one);
                Rocks.Add(new Rock { Pos = Rock.Half(at), Size = size, Seed = one.Seed, Flip = true, Axis = Rock.Half(one.Axis), Spin = one.Spin, Stretch = one.Stretch, Craters = one.Craters });
            }

            for (int k = 0; k < Rocks.Count; k += k == 0 ? 1 : 2)
            {
                var r = Rocks[k];
                int many = k == 0 ? 4 : r.Size > 10.5f ? 5 : r.Size > 7.6f ? 4 : 3;
                float deep = Mathf.Clamp01(1f + r.Pos.x / 74f); // 0 at home, 1 in the middle
                var taken = new List<Vector3>();
                for (int n = 0, tries = 0; n < many && tries < 400; tries++)
                {
                    var way = Way();
                    if (k == 0 && way.y < -0.2f) continue; // where it can be seen
                    bool free = true;
                    foreach (var t in taken) if (Vector3.Dot(t, way) > 0.45f) free = false;
                    if (k == 0 && Vector3.Dot(way, Rock.Half(way)) > 0.45f) free = false;
                    if (!free) continue;
                    taken.Add(way);
                    if (k == 0) taken.Add(Rock.Half(way));
                    float dice = Any(0f, 1f);
                    var kind = k == 0 ? (n < 2 ? Ore.Crystal : Ore.Gold) : n == 0 ? Ore.Iron : dice < 0.12f + 0.16f * deep ? Ore.Crystal : dice < 0.34f + 0.3f * deep ? Ore.Gold : Ore.Iron;
                    Add(k, way, kind);
                    Add(k == 0 ? 0 : k + 1, Rock.Half(way), kind);
                    n++;
                }
            }
        }

        void Add(int rock, Vector3 way, Ore kind)
        {
            var r = Rocks[rock];
            var at = way * r.Height(way);
            Veins.Add(new Vein { Rock = rock, Kind = kind, At = at, Out = r.Slope(at) });
        }

        public Vector3 Spot(int vein, float time) { var v = Veins[vein]; var r = Rocks[v.Rock]; return r.Pos + r.Turn(time) * v.At; }
        public Vector3 OutOf(int vein, float time) { var v = Veins[vein]; return Rocks[v.Rock].Turn(time) * v.Out; }

        /// <summary>How far to the nearest rock, and which one it is.</summary>
        public float Room(Vector3 p, float time, out int which)
        {
            float best = 1e9f;
            which = -1;
            for (int k = 0; k < Rocks.Count; k++) { float d = Rocks[k].Room(p, time); if (d < best) { best = d; which = k; } }
            return best;
        }

        /// <summary>How far along a line the first rock is, or `far` if there is none.</summary>
        public float Trace(Vector3 from, Vector3 way, float far, float time, out int which)
        {
            which = -1;
            float best = far;
            for (int k = 0; k < Rocks.Count; k++)
            {
                var r = Rocks[k];
                // Anywhere near it at all?
                var to = r.Pos - from;
                float along = Vector3.Dot(to, way), round = r.Size * Rock.Highest, off = to.sqrMagnitude - along * along;
                if (off > round * round) continue;
                float half = Mathf.Sqrt(round * round - off), t = Mathf.Max(0f, along - half), end = Mathf.Min(best, along + half);
                for (int n = 0; n < 48 && t < end; n++)
                {
                    float room = r.Room(from + way * t, time);
                    if (room < 0.04f) { best = t; which = k; break; }
                    t += room;
                }
            }
            return best;
        }

        public bool Clear(Vector3 a, Vector3 b, float time)
        {
            var d = b - a;
            float far = d.magnitude;
            return far < 0.01f || Trace(a, d / far, far, time, out int hit) >= far - 0.01f && hit < 0;
        }
    }
}
