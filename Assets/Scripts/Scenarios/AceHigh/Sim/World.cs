using System.Collections.Generic;
using UnityEngine;

namespace Aces.Sim
{
    /// <summary>A rounded post of rock: a ball at each end and everything between them.</summary>
    public readonly struct Rock
    {
        public readonly Vector3 A, B;
        public readonly float Ra, Rb;
        readonly Vector3 way, middle;
        readonly float length, reach;

        public Rock(float ax, float ay, float az, float ra, float bx, float by, float bz, float rb)
        {
            A = new Vector3(ax, ay, az); B = new Vector3(bx, by, bz); Ra = ra; Rb = rb;
            way = B - A; length = way.sqrMagnitude;
            middle = (A + B) * 0.5f; reach = way.magnitude * 0.5f + Mathf.Max(ra, rb);
        }

        /// <summary>A quick look: false means that a point is certainly outside.</summary>
        public bool About(Vector3 p) => (p - middle).sqrMagnitude < reach * reach;

        /// <summary>How far outside it a point is (inside is less than nothing), and the way out.</summary>
        public float Far(Vector3 p, out Vector3 outward)
        {
            float t = Mathf.Clamp01(Vector3.Dot(p - A, way) / length);
            Vector3 off = p - (A + way * t);
            float d = off.magnitude;
            outward = d > 1e-3f ? off / d : Vector3.up;
            return d - (Ra + (Rb - Ra) * t);
        }
    }

    /// <summary>A heap of balls of mist.</summary>
    public sealed class Cloud
    {
        public Vector3 Middle;
        public float Reach;
        public Vector4[] Puffs; // where, and how big
    }

    /// <summary>
    /// The islands, the clouds and the airship: the same in every game. Art/AceHigh/islands.py reads the numbers of Rocks from this
    /// file and makes the islands you see from them, so run it again after changing any.
    /// </summary>
    public static class World
    {
        // Each post: foot x, y, z and radius, then top x, y, z and radius.
        public static readonly Rock[] Rocks =
        {
            // The Needle's Eye, in the middle: two legs and the arch over them
            new Rock(-88, -20, 0, 46, -74, 92, 4, 27),
            new Rock(84, -20, 10, 40, 70, 88, 6, 26),
            new Rock(-74, 92, 4, 27, -30, 132, 8, 19),
            new Rock(-30, 132, 8, 19, 26, 130, 8, 18),
            new Rock(26, 130, 8, 18, 70, 88, 6, 26),
            new Rock(-104, -20, -34, 34, -98, 40, -30, 20),
            // The Twins
            new Rock(250, -20, 170, 44, 244, 176, 176, 22),
            new Rock(338, -20, 214, 52, 342, 232, 208, 25),
            new Rock(292, -20, 236, 40, 296, 60, 230, 22),
            // The Table
            new Rock(-300, -20, 210, 84, -296, 74, 214, 58),
            new Rock(-346, -20, 262, 58, -340, 104, 256, 34),
            new Rock(-240, -20, 176, 40, -236, 50, 182, 24),
            // The Fang
            new Rock(-250, -20, -230, 54, -236, 262, -222, 17),
            new Rock(-292, -20, -262, 42, -286, 118, -256, 22),
            new Rock(-206, -20, -262, 34, -208, 70, -256, 19),
            // The Bridge, long and low: something to fly under
            new Rock(150, -20, -290, 42, 158, 66, -284, 26),
            new Rock(306, -20, -226, 46, 296, 72, -232, 27),
            new Rock(158, 66, -284, 26, 196, 88, -266, 15),
            new Rock(196, 88, -266, 15, 256, 92, -248, 14),
            new Rock(256, 92, -248, 14, 296, 72, -232, 27),
            // Loners
            new Rock(20, -20, 330, 36, 14, 142, 334, 20),
            new Rock(-60, -20, 420, 30, -58, 70, 418, 18),
            new Rock(10, -20, -190, 30, 16, 96, -186, 16),
            new Rock(-470, -20, 0, 46, -462, 150, 6, 24),
            new Rock(-520, -20, 54, 34, -516, 60, 50, 20),
            new Rock(480, -20, -30, 50, 474, 132, -24, 26),
            new Rock(530, -20, 24, 30, 526, 78, 20, 17),
            new Rock(-60, -20, -470, 52, -52, 168, -462, 24),
            new Rock(-10, -20, -520, 34, -12, 66, -512, 20),
            new Rock(430, -20, 430, 48, 424, 108, 424, 27),
            new Rock(-420, -20, -470, 44, -414, 96, -462, 25),
            new Rock(-130, -20, 150, 22, -128, 58, 148, 12),
            new Rock(140, -20, 330, 24, 144, 84, 326, 13),
            new Rock(400, -20, -400, 40, 396, 118, -396, 20),
        };

        /// <summary>How far away the nearest rock is, and the way away from it.</summary>
        public static float Near(Vector3 p, out Vector3 outward)
        {
            float best = 1e9f;
            outward = Vector3.up;
            for (int i = 0; i < Rocks.Length; i++)
            {
                float d = Rocks[i].Far(p, out var o);
                if (d < best) { best = d; outward = o; }
            }
            return best;
        }

        // ---------------------------------------------------------------- the airship

        public const float ShipHalf = 42f, ShipThick = 13f, ShipRound = 215f, ShipHeight = 268f, ShipSpeed = 9f;

        /// <summary>Round and round, high above everything. Where it is depends only on the time.</summary>
        public static void Ship(int tick, out Vector3 at, out Vector3 ahead)
        {
            float a = tick * Rules.Frame * ShipSpeed / ShipRound + 0.6f;
            at = new Vector3(Mathf.Sin(a) * ShipRound, ShipHeight + Mathf.Sin(a * 5f) * 4f, Mathf.Cos(a) * ShipRound);
            ahead = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a));
        }

        public static float NearShip(int tick, Vector3 p, out Vector3 outward)
        {
            Ship(tick, out var at, out var ahead);
            var off = p - at;
            float along = Mathf.Clamp(Vector3.Dot(off, ahead), -ShipHalf + ShipThick, ShipHalf - ShipThick);
            off -= ahead * along;
            float d = off.magnitude;
            outward = d > 1e-3f ? off / d : Vector3.up;
            return d - ShipThick;
        }

        /// <summary>The nearest of all that is solid.</summary>
        public static float Solid(int tick, Vector3 p, out Vector3 outward)
        {
            float rock = Near(p, out outward), ship = NearShip(tick, p, out var away);
            if (ship >= rock) return rock;
            outward = away;
            return ship;
        }

        /// <summary>The same for all that is solid, for the many bullets.</summary>
        public static bool About(Vector3 p)
        {
            if (Mathf.Abs(p.y - ShipHeight) < ShipThick + 5f) return true;
            for (int i = 0; i < Rocks.Length; i++) if (Rocks[i].About(p)) return true;
            return false;
        }

        /// <summary>Whether rock is in the way between two points.</summary>
        public static bool Blocked(Vector3 a, Vector3 b)
        {
            Vector3 way = b - a;
            float far = way.magnitude, t = 0f;
            if (far < 1f) return false;
            way /= far;
            for (int n = 0; n < 40 && t < far; n++)
            {
                float d = Near(a + way * t, out _);
                if (d < 0.5f) return true;
                t += d + 0.5f;
            }
            return false;
        }

        // ---------------------------------------------------------------- the clouds

        public static readonly Cloud[] Clouds = Heap();

        static Cloud[] Heap()
        {
            var all = new List<Cloud>();
            uint seed = 77123;
            float Next() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / 16777216f; }
            for (int tries = 0; tries < 4000 && all.Count < 26; tries++)
            {
                float turn = Next() * 6.2831853f, out_ = Mathf.Sqrt(Next()) * 690f, size = 24f + 22f * Next();
                var middle = new Vector3(Mathf.Sin(turn) * out_, 150f + 190f * Next(), Mathf.Cos(turn) * out_);
                if (Near(middle, out _) < size * 1.7f) continue;
                if (Mathf.Abs(out_ - ShipRound) < 60f && Mathf.Abs(middle.y - ShipHeight) < 60f) continue; // the airship's way
                bool crowded = false;
                foreach (var c in all) if ((c.Middle - middle).magnitude < 150f) crowded = true;
                if (crowded) continue;

                // Flat underneath, heaped up in the middle, longer one way than the other.
                float along = Next() * 6.2831853f, longer = 1.2f + 0.7f * Next();
                var way = new Vector3(Mathf.Sin(along), 0f, Mathf.Cos(along));
                var side = new Vector3(way.z, 0f, -way.x);
                int count = 9 + (int)(Next() * 5f);
                var puffs = new Vector4[count];
                float reach = 0f;
                for (int i = 0; i < count; i++)
                {
                    float a = Next() * 6.2831853f, r = i == 0 ? 0f : Mathf.Sqrt(Next());
                    float big = size * (i == 0 ? 0.95f : Mathf.Lerp(0.85f, 0.42f, r) * (0.85f + 0.3f * Next()));
                    var p = way * (Mathf.Cos(a) * r * size * longer) + side * (Mathf.Sin(a) * r * size);
                    p.y = big * 0.75f - size * 0.55f + (1f - r) * size * 0.55f * Next();
                    puffs[i] = new Vector4(middle.x + p.x, middle.y + p.y, middle.z + p.z, big);
                    reach = Mathf.Max(reach, p.magnitude + big);
                }
                all.Add(new Cloud { Middle = middle, Reach = reach, Puffs = puffs });
            }
            return all.ToArray();
        }

        /// <summary>How deep in a cloud a point is: 0 outside, 1 well inside.</summary>
        public static float Mist(Vector3 p)
        {
            float most = 0f;
            foreach (var c in Clouds)
            {
                if ((p - c.Middle).sqrMagnitude > c.Reach * c.Reach) continue;
                foreach (var q in c.Puffs)
                {
                    float d = (p - new Vector3(q.x, q.y, q.z)).magnitude / q.w;
                    most = Mathf.Max(most, Mathf.Clamp01((0.98f - d) / 0.3f));
                }
            }
            return most;
        }

        // ---------------------------------------------------------------- where things turn up

        /// <summary>Where balloons float. All in the open, some of them awkward to get at.</summary>
        public static readonly Vector3[] Moorings =
        {
            new Vector3(-2, 62, 8), new Vector3(290, 176, 188), new Vector3(-268, 150, 200), new Vector3(-250, 90, -300),
            new Vector3(226, 48, -260), new Vector3(40, 200, -60), new Vector3(-180, 120, -40), new Vector3(200, 110, 0),
            new Vector3(60, 90, 250), new Vector3(-390, 90, 110), new Vector3(400, 150, 120), new Vector3(-40, 120, -330),
        };
    }
}
