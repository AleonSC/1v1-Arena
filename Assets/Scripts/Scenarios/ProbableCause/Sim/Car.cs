using UnityEngine;

namespace TrafficStop.Sim
{
    /// <summary>Somewhere in the car where a package fits.</summary>
    public sealed class Spot
    {
        public string Name;
        public Vector3 At;
        /// <summary>Metres round its middle that count as looking at it.</summary>
        public float Size = 0.11f;
        /// <summary>How many packages go in.</summary>
        public int Holds = 2;
        /// <summary>Built in: takes everybody a while to get into.</summary>
        public bool Hard;
        /// <summary>Seconds to put a package away; how likely that is to be heard.</summary>
        public float Takes, Loud;
        /// <summary>What the dog can tell apart: 0 the dashboard and windscreen, 1 the front seats and doors, 2 the back seat.</summary>
        public int Zone => At.z > 0.43f ? 0 : At.z > -0.5f ? 1 : 2;
    }

    /// <summary>
    /// The car on the bridge, which looks along z with the driver on the left and the railing on its right, and the cruiser behind it. In metres; the
    /// models are built round the same numbers (Art/ProbableCause/car.json).
    /// </summary>
    public static class Car
    {
        public const int Visor = 0, Horn = 1, Radio = 2, Glovebox = 3, Burger = 4, Dome = 5, Armrest = 6, Door = 7, UnderMine = 8, UnderTheirs = 9, Headrest = 10, Bear = 11, Soda = 12, OtherDoor = 13, CoolBox = 14, Mirror = 15;

        public static readonly Spot[] Spots =
        {
            new Spot { Name = "Sun visor", At = new Vector3(-0.40f, 1.42f, 0.44f), Takes = 0.8f, Loud = 0.05f, Size = 0.14f },
            new Spot { Name = "Horn cap", At = new Vector3(-0.38f, 1.02f, 0.58f), Takes = 1.7f, Loud = 0.30f, Hard = true, Size = 0.12f },
            new Spot { Name = "Car radio", At = new Vector3(0f, 0.96f, 0.80f), Takes = 1.8f, Loud = 0.25f, Hard = true },
            new Spot { Name = "Glovebox", At = new Vector3(0.42f, 0.84f, 0.80f), Holds = 3, Takes = 1.0f, Loud = 0.30f, Size = 0.17f },
            new Spot { Name = "Burger box", At = new Vector3(0.34f, 1.18f, 0.94f), Takes = 0.7f, Loud = 0.05f },
            new Spot { Name = "Dome light", At = new Vector3(0f, 1.45f, 0.16f), Takes = 1.9f, Loud = 0.15f, Hard = true },
            new Spot { Name = "Armrest", At = new Vector3(0f, 0.72f, 0.02f), Holds = 3, Takes = 1.1f, Loud = 0.20f, Size = 0.13f },
            new Spot { Name = "Door panel", At = new Vector3(-0.83f, 0.80f, 0.42f), Takes = 2.0f, Loud = 0.25f, Hard = true, Size = 0.15f },
            new Spot { Name = "Under your seat", At = new Vector3(-0.38f, 0.44f, 0.36f), Takes = 1.0f, Loud = 0.10f, Size = 0.14f },
            new Spot { Name = "Under the other seat", At = new Vector3(0.38f, 0.42f, 0.38f), Holds = 3, Takes = 1.3f, Loud = 0.10f, Size = 0.15f },
            new Spot { Name = "Headrest", At = new Vector3(0.38f, 1.30f, -0.14f), Takes = 1.6f, Loud = 0.10f, Hard = true, Size = 0.13f },
            new Spot { Name = "Mr. Huggles", At = new Vector3(0.02f, 0.86f, -0.80f), Takes = 1.8f, Loud = 0.35f, Hard = true, Size = 0.17f },
            new Spot { Name = "Giant soda", At = new Vector3(0f, 0.80f, 0.42f), Takes = 0.8f, Loud = 0.15f },
            new Spot { Name = "Other door", At = new Vector3(0.83f, 0.80f, 0.42f), Takes = 2.1f, Loud = 0.25f, Hard = true, Size = 0.15f },
            new Spot { Name = "Cool box", At = new Vector3(0.46f, 0.76f, -0.76f), Holds = 3, Takes = 1.3f, Loud = 0.25f, Size = 0.18f },
            new Spot { Name = "Mirror", At = new Vector3(0f, 1.35f, 0.50f), Takes = 0.9f, Loud = 0.10f },
        };

        /// <summary>The torn bag on the seat; where a piece is held, up and down in the lap; the driver's head; the driver's window; the other one, and the river below it.</summary>
        public static readonly Vector3 Bag = new Vector3(0.38f, 0.74f, 0.16f), Held = new Vector3(-0.28f, 0.94f, 0.38f), Lap = new Vector3(-0.38f, 0.66f, 0.26f),
            Eye = new Vector3(-0.38f, Rules.DriverEye, 0.02f), Window = new Vector3(-1.38f, 0f, 0.12f), FarWindow = new Vector3(0.88f, 1.24f, 0.14f), River = new Vector3(13f, RiverLow, 1.2f);
        public const float LooseSize = 0.12f, FarSize = 0.30f, RiverLow = -14f;

        /// <summary>Where it all lies when the bag has burst. What a startled driver drops ends up on the first of these that's free.</summary>
        public static readonly Vector3[] Loose =
        {
            new Vector3(0.30f, 0.606f, 0.385f), new Vector3(0.36f, 0.815f, 0.16f), new Vector3(0.62f, 1.15f, 0.95f), new Vector3(-0.68f, 1.15f, 0.97f), new Vector3(0.36f, 0.415f, 0.64f),
            new Vector3(0.22f, 0.615f, -0.62f), new Vector3(-0.14f, 1.15f, 0.97f), new Vector3(0.36f, 1.20f, -1.15f), new Vector3(0.63f, 0.415f, 0.60f), new Vector3(0.17f, 1.15f, 0.96f),
        };
        /// <summary>The driver's eyes: they lean over to look behind them.</summary>
        public static Vector3 EyeAt(float yaw) => Eye + new Vector3(0.24f, 0.02f, -0.04f) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(60f, 125f, yaw));

        public const float HalfWide = 0.92f, HalfLong = 2.47f;
        /// <summary>The cruiser: its middle, and where its driver's door is reached from.</summary>
        public static readonly Vector2 Cruiser = new Vector2(-0.30f, -9.0f), CruiserDoor = new Vector2(-1.62f, -8.75f), CruiserHalf = new Vector2(0.96f, 2.45f), Computer = new Vector2(-1.18f, -8.75f);
        /// <summary>Where the officer can go: x and z. The railing is on the right.</summary>
        public static readonly Vector2 Low = new Vector2(-2.6f, -13f), High = new Vector2(2.35f, 5.6f);
        public static readonly Vector2 OfficerStart = new Vector2(-1.62f, -8.3f);

        public struct Block { public Vector3 Low, High; }
        static Block B(float x0, float y0, float z0, float x1, float y1, float z1) => new Block { Low = new Vector3(x0, y0, z0), High = new Vector3(x1, y1, z1) };

        /// <summary>What can't be seen through. Windows aren't here.</summary>
        public static readonly Block[] Blocks =
        {
            B(-0.92f, 0.30f, -0.25f, -0.84f, 1.06f, 1.18f), B(0.84f, 0.30f, -0.25f, 0.92f, 1.06f, 1.18f), B(-0.92f, 0.30f, -1.24f, -0.84f, 1.06f, -0.31f), B(0.84f, 0.30f, -1.24f, 0.92f, 1.06f, -0.31f), // doors
            B(-0.72f, 1.47f, -2.0f, 0.72f, 1.55f, 0.60f),                                                       // the roof
            B(-0.88f, 1.02f, -0.33f, -0.74f, 1.50f, -0.23f), B(0.74f, 1.02f, -0.33f, 0.88f, 1.50f, -0.23f),       // the posts between the doors
            B(-0.90f, 1.02f, -1.42f, -0.72f, 1.50f, -1.24f), B(0.72f, 1.02f, -1.42f, 0.90f, 1.50f, -1.24f),     // and behind them
            B(-0.86f, 0.55f, 0.82f, 0.86f, 1.12f, 1.24f),                                                       // the dashboard
            B(-0.90f, 0.25f, 1.20f, 0.90f, 1.00f, 2.47f), B(-0.90f, 0.25f, -2.47f, 0.90f, 1.02f, -1.26f),       // bonnet and boot
            B(-0.64f, 0.58f, -0.27f, -0.12f, 1.22f, -0.05f), B(0.12f, 0.58f, -0.27f, 0.64f, 1.22f, -0.05f),     // the backs of the front seats
            B(-0.51f, 1.22f, -0.20f, -0.25f, 1.38f, -0.09f), B(0.25f, 1.22f, -0.20f, 0.51f, 1.38f, -0.09f),     // their headrests
            B(-0.68f, 0.40f, -1.24f, 0.68f, 1.16f, -1.06f),                                                     // the back of the back seat
            B(-0.90f, 0.10f, -2.40f, 0.90f, 0.34f, 2.40f),                                                      // the floor
        };

        /// <summary>Whether a straight look from a to b gets there.</summary>
        public static bool Clear(Vector3 a, Vector3 b)
        {
            foreach (var q in Blocks)
                if (Hits(a, b, q.Low, q.High)) return false;
            return true;
        }

        static bool Hits(Vector3 a, Vector3 b, Vector3 low, Vector3 high)
        {
            float from = 0f, to = 1f;
            return Slab(a.x, b.x - a.x, low.x, high.x, ref from, ref to) && Slab(a.y, b.y - a.y, low.y, high.y, ref from, ref to) && Slab(a.z, b.z - a.z, low.z, high.z, ref from, ref to);
        }

        static bool Slab(float at, float way, float low, float high, ref float from, ref float to)
        {
            if (Mathf.Abs(way) < 1e-6f) return at > low && at < high;
            float p = (low - at) / way, q = (high - at) / way;
            if (p > q) { float r = p; p = q; q = r; }
            from = Mathf.Max(from, p); to = Mathf.Min(to, q);
            return from < to;
        }

        /// <summary>The nearest free place to stand.</summary>
        public static Vector2 Settle(Vector2 p)
        {
            p = Out(p, Vector2.zero, new Vector2(HalfWide, HalfLong));
            p = Out(p, Cruiser, CruiserHalf);
            return new Vector2(Mathf.Clamp(p.x, Low.x, High.x), Mathf.Clamp(p.y, Low.y, High.y));
        }

        static Vector2 Out(Vector2 p, Vector2 mid, Vector2 half)
        {
            float x = p.x - mid.x, y = p.y - mid.y, inX = half.x + Rules.Radius - Mathf.Abs(x), inY = half.y + Rules.Radius - Mathf.Abs(y);
            if (inX <= 0f || inY <= 0f) return p;
            if (inX < inY) p.x = mid.x + (x < 0f ? -1f : 1f) * (half.x + Rules.Radius); else p.y = mid.y + (y < 0f ? -1f : 1f) * (half.y + Rules.Radius);
            return p;
        }

        /// <summary>How far somebody at p stands from the car itself.</summary>
        public static float Gap(Vector2 p) => new Vector2(Mathf.Max(0f, Mathf.Abs(p.x) - HalfWide), Mathf.Max(0f, Mathf.Abs(p.y) - HalfLong)).magnitude;
    }

    /// <summary>Ways round the two cars, corner by corner.</summary>
    public static class Ways
    {
        static readonly Vector2[] corners = Corners();

        static Vector2[] Corners()
        {
            float w = Car.HalfWide + Rules.Radius + 0.12f, l = Car.HalfLong + Rules.Radius + 0.12f, cw = Car.CruiserHalf.x + Rules.Radius + 0.12f, cl = Car.CruiserHalf.y + Rules.Radius + 0.12f;
            var c = Car.Cruiser;
            return new[]
            {
                new Vector2(-w, -l), new Vector2(w, -l), new Vector2(-w, l), new Vector2(w, l),
                c + new Vector2(-cw, -cl), c + new Vector2(cw, -cl), c + new Vector2(-cw, cl), c + new Vector2(cw, cl),
            };
        }

        static bool Free(Vector2 a, Vector2 b) => !Crosses(a, b, Vector2.zero, new Vector2(Car.HalfWide, Car.HalfLong)) && !Crosses(a, b, Car.Cruiser, Car.CruiserHalf);

        static bool Crosses(Vector2 a, Vector2 b, Vector2 mid, Vector2 half)
        {
            float from = 0f, to = 1f;
            for (int k = 0; k < 2; k++)
            {
                float at = a[k], way = b[k] - a[k], low = mid[k] - half[k] - Rules.Radius + 0.02f, high = mid[k] + half[k] + Rules.Radius - 0.02f;
                if (Mathf.Abs(way) < 1e-6f) { if (at <= low || at >= high) return false; continue; }
                float p = (low - at) / way, q = (high - at) / way;
                from = Mathf.Max(from, Mathf.Min(p, q)); to = Mathf.Min(to, Mathf.Max(p, q));
            }
            return from < to;
        }

        /// <summary>Where to walk first to get from a to b, and how far it is in all.</summary>
        public static Vector2 Next(Vector2 a, Vector2 b, out float far)
        {
            far = (b - a).magnitude;
            if (Free(a, b)) return b;
            int n = corners.Length;
            var from = new float[n]; var first = new int[n]; var done = new bool[n];
            for (int i = 0; i < n; i++) { from[i] = Free(a, corners[i]) ? (corners[i] - a).magnitude : 999f; first[i] = i; }
            float best = 999f; int go = -1;
            for (int k = 0; k < n; k++)
            {
                int at = -1;
                for (int i = 0; i < n; i++) if (!done[i] && from[i] < 900f && (at < 0 || from[i] < from[at])) at = i;
                if (at < 0) break;
                done[at] = true;
                if (Free(corners[at], b) && from[at] + (b - corners[at]).magnitude < best) { best = from[at] + (b - corners[at]).magnitude; go = first[at]; }
                for (int i = 0; i < n; i++)
                    if (!done[i] && Free(corners[at], corners[i]) && from[at] + (corners[i] - corners[at]).magnitude < from[i]) { from[i] = from[at] + (corners[i] - corners[at]).magnitude; first[i] = first[at]; }
            }
            if (go < 0) return b;
            far = best;
            return (corners[go] - a).magnitude < 0.12f && go >= 0 ? Beyond(go, b) : corners[go];
        }

        /// <summary>Already at that corner: on to the next.</summary>
        static Vector2 Beyond(int corner, Vector2 b)
        {
            if (Free(corners[corner], b)) return b;
            Vector2 at = corners[corner], best = b;
            float least = 999f;
            foreach (var c in corners)
            {
                if ((c - at).sqrMagnitude < 0.01f || !Free(at, c)) continue;
                float rest = (c - at).magnitude + (b - c).magnitude + (Free(c, b) ? 0f : 3f);
                if (rest < least) { least = rest; best = c; }
            }
            return best;
        }
    }
}
