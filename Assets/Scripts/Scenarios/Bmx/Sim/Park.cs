using UnityEngine;

namespace Bmx.Sim
{
    /// <summary>Which part of the park. The gold spot is one of them.</summary>
    public enum Spot { None = -1, Box, Spine, Volcano, Rolls, Rainbow, Rails, North, South, East, West, Count }

    /// <summary>
    /// The park: a floor whose height is known everywhere, so there is nothing to bump into, only things to ride up. A wall runs all
    /// the way round it like the rim of a bowl; in the middle are a box, a spine, a volcano and two rolls. Rails lie on top of that.
    /// BmxPark.cs draws it from the same numbers.
    /// </summary>
    public static class Park
    {
        /// <summary>The rim: half its size, how round its corners are, how high it is.</summary>
        public const float HalfX = 31f, HalfZ = 21f, Corner = 11f, Rim = 3f, Deck = 3.6f;

        /// <summary>A curve that gets steeper from the ground to its lip: how high, how far across, and how round.</summary>
        public readonly struct Curve
        {
            public readonly float High, Long, Round;
            public Curve(float high, float steep)
            {
                High = high;
                Round = high / (1f - Mathf.Cos(steep * Mathf.Deg2Rad));
                Long = Round * Mathf.Sin(steep * Mathf.Deg2Rad);
            }
            /// <summary>How high it is so far beyond its foot.</summary>
            public float At(float s) => s <= 0f ? 0f : s >= Long ? High : Round - Mathf.Sqrt(Mathf.Max(0f, Round * Round - s * s));
        }

        public static readonly Curve Wall = new Curve(Rim, 72f), BoxRamp = new Curve(1.8f, 42f), SpineRamp = new Curve(2.4f, 57f), VolcanoRamp = new Curve(2.3f, 52f), RollRamp = new Curve(1.1f, 34f);

        public const float BoxHalf = 2.6f, BoxWide = 4.2f; // the flat on top
        public const float SpineX = -17.5f, SpineHalf = 0.22f, SpineLong = 6f;
        public const float VolcanoTop = 1.3f;
        public static readonly Vector2 Volcano = new Vector2(17.5f, 0f);
        public static readonly Vector2[] Rolls = { new Vector2(-7.5f, -11.5f), new Vector2(7.5f, 11.5f) };
        public const float RollHalf = 0.5f, RollWide = 2.4f;

        /// <summary>A pipe to grind: corners, and which spot it belongs to.</summary>
        public sealed class Rail
        {
            public readonly Vector3[] P;
            public readonly Spot Spot;
            public readonly float Long;
            public Rail(Spot spot, params Vector3[] p) { Spot = spot; P = p; for (int i = 1; i < p.Length; i++) Long += (p[i] - p[i - 1]).magnitude; }

            /// <summary>Where it is so far along, and which way it goes there.</summary>
            public Vector3 At(float s, out Vector3 way)
            {
                for (int i = 1; i < P.Length; i++)
                {
                    var d = P[i] - P[i - 1];
                    float l = d.magnitude;
                    if (s <= l || i == P.Length - 1) { way = d / l; return P[i - 1] + way * Mathf.Clamp(s, 0f, l); }
                    s -= l;
                }
                way = Vector3.forward;
                return P[0];
            }

            /// <summary>How far along it is closest to p, seen from above.</summary>
            public float Closest(Vector3 p, out float apart)
            {
                float best = float.MaxValue, at = 0f, before = 0f;
                for (int i = 1; i < P.Length; i++)
                {
                    Vector3 a = P[i - 1], d = P[i] - a;
                    float t = Mathf.Clamp01(((p.x - a.x) * d.x + (p.z - a.z) * d.z) / Mathf.Max(1e-5f, d.x * d.x + d.z * d.z));
                    float dx = a.x + d.x * t - p.x, dz = a.z + d.z * t - p.z, far = dx * dx + dz * dz, l = d.magnitude;
                    if (far < best) { best = far; at = before + l * t; }
                    before += l;
                }
                apart = Mathf.Sqrt(best);
                return at;
            }
        }

        public static readonly Rail[] Rails = MakeRails();

        static Rail[] MakeRails()
        {
            // The rainbow: over the box, from its one ramp to the other
            const int n = 14;
            var arch = new Vector3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.PI * i / n;
                arch[i] = new Vector3(-5.2f * Mathf.Cos(a), 1.95f + 1.35f * Mathf.Sin(a), 3.3f);
            }
            return new[]
            {
                new Rail(Spot.Rainbow, arch),
                new Rail(Spot.Rails, new Vector3(-7f, 0.75f, -3.3f), new Vector3(-3f, 2.35f, -3.3f), new Vector3(3f, 2.35f, -3.3f), new Vector3(7f, 0.75f, -3.3f)), // up the box, along and down again
                new Rail(Spot.Rails, new Vector3(-14f, 0.62f, 11.5f), new Vector3(-3f, 0.62f, 11.5f)),
                new Rail(Spot.Rails, new Vector3(3f, 0.62f, -11.5f), new Vector3(14f, 0.62f, -11.5f)),
            };
        }

        /// <summary>How far inside the rim this is. Less than nothing: out on the deck.</summary>
        public static float Inside(float x, float z)
        {
            float qx = Mathf.Abs(x) - (HalfX - Corner), qz = Mathf.Abs(z) - (HalfZ - Corner);
            float ox = Mathf.Max(qx, 0f), oz = Mathf.Max(qz, 0f);
            return Corner - Mathf.Sqrt(ox * ox + oz * oz) - Mathf.Min(Mathf.Max(qx, qz), 0f);
        }

        /// <summary>Which way is in, away from the rim.</summary>
        public static Vector3 In(float x, float z)
        {
            const float e = 0.05f;
            return new Vector3(Inside(x + e, z) - Inside(x - e, z), 0f, Inside(x, z + e) - Inside(x, z - e)).normalized;
        }

        public static float Height(float x, float z)
        {
            float h = Wall.At(Wall.Long - Inside(x, z));
            float ax = Mathf.Abs(x), az = Mathf.Abs(z);
            // The box: curved ramps on two sides, straight banks on the others
            if (ax < 10f && az < 8f) h = Mathf.Max(h, Mathf.Min(BoxRamp.At(BoxHalf + BoxRamp.Long - ax), Mathf.Max(0f, BoxWide + BoxRamp.High - az)));
            // The spine: two ramps back to back
            float sx = Mathf.Abs(x - SpineX);
            if (sx < 6f && az < 10f) h = Mathf.Max(h, Mathf.Min(SpineRamp.At(SpineHalf + SpineRamp.Long - sx), Mathf.Max(0f, (SpineLong + SpineRamp.High * 1.2f - az) / 1.2f)));
            float vx = x - Volcano.x, vr = Mathf.Sqrt(vx * vx + z * z);
            if (vr < 7f) h = Mathf.Max(h, VolcanoRamp.At(VolcanoTop + VolcanoRamp.Long - vr));
            foreach (var r in Rolls)
            {
                float rx = Mathf.Abs(x - r.x), rz = Mathf.Abs(z - r.y);
                if (rx < 5f && rz < 5f) h = Mathf.Max(h, Mathf.Min(RollRamp.At(RollHalf + RollRamp.Long - rx), Mathf.Max(0f, RollWide + RollRamp.High - rz)));
            }
            return h;
        }

        public static float Height(Vector3 p) => Height(p.x, p.z);

        public static Vector3 Normal(float x, float z)
        {
            const float e = 0.05f;
            return new Vector3(Height(x - e, z) - Height(x + e, z), 2f * e, Height(x, z - e) - Height(x, z + e)).normalized;
        }

        /// <summary>What you take off from here.</summary>
        public static Spot At(Vector3 p)
        {
            if (Inside(p.x, p.z) < Wall.Long)
            {
                var to = In(p.x, p.z);
                return Mathf.Abs(to.x) > Mathf.Abs(to.z) ? to.x < 0f ? Spot.East : Spot.West : to.z < 0f ? Spot.North : Spot.South;
            }
            if (p.y < 0.15f) return Spot.None;
            if (Mathf.Abs(p.x) < 8f && Mathf.Abs(p.z) < 7f) return Spot.Box;
            if (Mathf.Abs(p.x - SpineX) < 6f && Mathf.Abs(p.z) < 10f) return Spot.Spine;
            if (p.x > 10f && Mathf.Abs(p.z) < 7f) return Spot.Volcano;
            return Spot.Rolls;
        }

        /// <summary>The middle of it, for the light over it.</summary>
        public static Vector3 Middle(Spot s) => s switch
        {
            Spot.Box => new Vector3(0f, BoxRamp.High, 0f), Spot.Spine => new Vector3(SpineX, SpineRamp.High, 0f), Spot.Volcano => new Vector3(Volcano.x, VolcanoRamp.High, 0f), Spot.Rolls => new Vector3(Rolls[0].x, RollRamp.High, Rolls[0].y),
            Spot.Rainbow => new Vector3(0f, 3.3f, 3.3f), Spot.Rails => new Vector3(-8.5f, 0.62f, 11.5f),
            Spot.North => new Vector3(0f, Rim, HalfZ), Spot.South => new Vector3(0f, Rim, -HalfZ), Spot.East => new Vector3(HalfX, Rim, 0f), Spot.West => new Vector3(-HalfX, Rim, 0f), _ => Vector3.zero,
        };
    }
}
