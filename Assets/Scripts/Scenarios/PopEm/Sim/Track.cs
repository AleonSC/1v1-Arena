using UnityEngine;

namespace Fair.Sim
{
    /// <summary>
    /// The fair from one end to the other: x to the right, y up, z on. Where the stops are, what stands in the way between them, and where
    /// whatever moves by itself is at any time. Art/PopEm/fair.py builds the same places; change both.
    /// </summary>
    public static class Track
    {
        public const int Stops = 6;
        /// <summary>How far on they are there; how far on they may go before it's cleared.</summary>
        public static readonly float[] Arrive = { -99f, 37f, 84.8f, 197f, 0f, 221f }, Gate = { -0.95f, 43.1f, 89.6f, 203.2f, 0f, 224.2f };
        /// <summary>Seconds from the first one there, and at the most from when both are.</summary>
        public static readonly float[] Longest = { 20f, 24f, 24f, 22f, 22f, 8f }, Both = { 20f, 17f, 17f, 13f, 13f, 6f };

        // ---- the booth
        public static readonly Vector3 BoothEye = new Vector3(0f, 1.78f, -4.35f);
        public const float Side = 1.15f, Line = -1.72f, Board = 1.38f, Wall = 1.56f;
        public static Vector3 Balloon(int i)
        {
            int row = i < 7 ? 0 : i < 13 ? 1 : 2, col = row == 0 ? i : row == 1 ? i - 7 : i - 13;
            return new Vector3((col - (row == 1 ? 2.5f : 3f)) * 0.45f, 2.45f - row * 0.43f, Board);
        }
        public static int Row(int i) => i < 7 ? 0 : i < 13 ? 1 : 2;
        /// <summary>Where the man puts his head up.</summary>
        public static readonly float[] Peeks = { -0.13f, -1.02f, 0.92f };
        public static Vector3 Hat(int n) => new Vector3(Peeks[n % 3], 1.24f, -0.1f);

        // ---- the first leg: everybody runs the other way
        public const int People = 28;
        const float CrowdFrom = 41.5f, CrowdTo = 5f;
        /// <summary>Where one of them is, so many seconds after the shooting got out of hand. yaw: which way they look.</summary>
        public static Vector3 Person(int i, float t, out float yaw)
        {
            float speed = Mathf.Lerp(2.3f, 3.9f, Any(i, 1)), span = CrowdFrom - CrowdTo, gone = Mathf.Repeat(Any(i, 2) * span + speed * t, span), z = CrowdFrom - gone;
            float lane = Mathf.Lerp(-3.9f, 3.9f, (i % 7 + Any(i, 3) * 0.9f) / 6.9f), sway = Mathf.Sin(t * 1.3f + i * 2.1f) * 0.35f, side = lane >= 0f ? 1f : -1f;
            // They come out from behind the stalls, and run off behind them
            float outside = Mathf.Max(Mathf.SmoothStep(1f, 0f, gone / 4f), Mathf.SmoothStep(0f, 1f, (gone - span + 4f) / 4f));
            yaw = 180f + (gone < 4f ? side * 40f * outside : gone > span - 4f ? -side * 50f * outside : Mathf.Cos(t * 1.3f + i * 2.1f) * -8f);
            return new Vector3(Mathf.Lerp(lane + sway, side * 6.6f, outside), 0f, z);
        }
        public const float Head = 1.12f, Wide = 0.5f;

        // ---- the second: from roof to roof
        /// <summary>x, z, how wide, how high the edge is, and the top.</summary>
        public struct Tent { public float X, Z, R, Low, High; public Tent(float x, float z, float r, float low, float high) { X = x; Z = z; R = r; Low = low; High = high; } }
        public static readonly Tent[] Tents =
        {
            new Tent(0f, 50f, 2.0f, 0.95f, 1.6f), new Tent(-2.3f, 55.6f, 2.3f, 2.4f, 3.7f), new Tent(2.6f, 56.4f, 2.0f, 2.5f, 3.6f), new Tent(0.5f, 61.9f, 2.2f, 2.6f, 3.9f),
            new Tent(-2.9f, 67.2f, 2.1f, 2.6f, 4.0f), new Tent(3.0f, 68.0f, 2.1f, 2.6f, 4.0f), new Tent(0.1f, 73.7f, 2.2f, 2.7f, 4.1f), new Tent(-2.7f, 79.4f, 2.0f, 2.7f, 4.1f), new Tent(2.8f, 80.2f, 2.0f, 2.7f, 4.1f),
        };
        /// <summary>From here to there the street is full of people.</summary>
        public const float PackedFrom = 48.4f, PackedTo = 84.2f;
        public static float Roof(in Tent t, float x, float z)
        {
            float r = Mathf.Sqrt((x - t.X) * (x - t.X) + (z - t.Z) * (z - t.Z)) / t.R;
            return r >= 1f ? -1f : t.Low + (t.High - t.Low) * Mathf.Pow(1f - r, 1.35f);
        }

        // ---- the water guns, up on their stage
        public const float Stage = 3f, StageFrom = 84.2f, StageTo = 90.4f, Clowns = 93.2f;
        public static Vector3 Clown(int i) => new Vector3((i - 2) * 1.15f, Stage + 1.72f, Clowns);
        /// <summary>How far open its mouth is, 0 to 1.</summary>
        public static float Mouth(int i, float t) => Mathf.Clamp01(1.9f * Mathf.Sin(t * (1.15f + 0.13f * (i % 3)) + i * 2.3f) + 0.95f);
        public static float Turn(int i, float t) => 38f * Mathf.Sin(t * 0.9f + i * 1.9f);

        // ---- the third: under water
        public const float WaterFrom = 82f, WaterTo = 195.5f, Water = 0f;
        public enum Junk { Barrel, Post, Roof, Log, Ramp }
        /// <summary>What drifts there: x and z, how wide and long it is from its middle, and how high.</summary>
        public struct Thing { public Junk Kind; public float X, Z, W, L, H; }
        public static readonly Thing[] Things = Drift();
        static Thing[] Drift()
        {
            var all = new Thing[27];
            for (int i = 0; i < all.Length; i++)
            {
                float z = 101f + i * 3.35f, u = Any(i, 11);
                var kind = i % 9 == 4 ? Junk.Ramp : i % 6 == 3 ? Junk.Log : i % 7 == 5 ? Junk.Roof : i % 3 == 0 ? Junk.Post : Junk.Barrel;
                var t = new Thing { Kind = kind, X = Mathf.Lerp(-4.4f, 4.4f, Mathf.Repeat(i * 0.382f + u * 0.25f, 1f)), Z = z, W = 0.45f, L = 0.45f, H = 1.5f };
                if (kind == Junk.Ramp) { t.W = 0.95f; t.L = 1.2f; t.H = 0.6f; }
                if (kind == Junk.Log) { t.X *= 0.35f; t.W = 2.4f; t.L = 0.28f; t.H = 0.42f; }
                if (kind == Junk.Roof) { t.X = t.X > 0f ? 3.4f : -3.4f; t.W = 1.35f; t.L = 0.9f; t.H = 1.3f; }
                if (kind == Junk.Post) { t.W = t.L = 0.22f; t.H = 3f; }
                all[i] = t;
            }
            return all;
        }
        public static float Wave(float x, float z, float t) => 0.09f * Mathf.Sin(z * 0.9f - t * 3.1f) + 0.05f * Mathf.Sin(x * 1.3f + z * 0.5f - t * 2.2f);

        // ---- ski ball
        public const float Machines = 207.7f, LipFrom = 204.4f, LipTo = 207.2f, LipHigh = 1.15f;
        public const int Lanes = 3, Each = 4;
        public static float Lane(int m) => (m - 1) * 2.25f;
        /// <summary>The holes lie in a board that leans back. i: machine times four, plus which hole.</summary>
        public static Vector3 Hole(int i)
        {
            float up = new[] { -0.52f, -0.06f, 0.38f, 0.92f }[i % Each];
            return new Vector3(Lane(i / Each), 2.25f + up * 0.86f, Machines + 0.35f + up * 0.52f);
        }
        public static float HoleSize(int i) => new[] { 0.26f, 0.21f, 0.18f, 0.16f }[i % Each];

        // ---- the fourth: up the prizes
        public const float Shelf = 211f, ShelfHigh = 13f, ShelfWide = 2.9f;
        public const int Prizes = 7;
        /// <summary>What somebody up there throws down. False: just now, nothing.</summary>
        public static bool Prize(int i, float t, out Vector3 at)
        {
            float every = Mathf.Lerp(2.6f, 4.2f, Any(i, 21)), run = t + every * Any(i, 22), n = Mathf.Floor(run / every), gone = run - n * every;
            float x = Mathf.Lerp(-2.6f, 2.6f, (i + Any(i + (int)n * 13, 23)) / Prizes), y = ShelfHigh + 1.0f + 2.2f * gone - 5.2f * gone * gone;
            if (y < ShelfHigh * 0.8f) y = ShelfHigh * 0.8f - (gone - 0.94f) * 7.4f; // from there on as fast as it gets
            at = new Vector3(x, y, Shelf - 0.45f);
            return y > 0.2f;
        }

        // ---- the hoop, from above
        public static readonly Vector3 Ring = new Vector3(0f, 12f, 214.7f);
        public const float RingSize = 0.85f;
        public static Vector3 Seat(int who) => new Vector3(who == 0 ? -0.95f : 0.95f, ShelfHigh, 213.35f);
        public static Vector3 HoopEye(int who) => new Vector3(who == 0 ? -0.5f : 0.5f, 15.3f, 214.45f);
        public static readonly float[] Circles = { 0.3f, 0.85f, 1.5f };
        /// <summary>The target on the ground doesn't keep still either. Hit, it turns over, and it takes this long until it's back.</summary>
        public const float Flip = 0.6f;
        public static Vector3 Bullseye(float t) => new Vector3(2.5f * Mathf.Sin(t * 0.95f), 0.05f, Ring.z + 1.5f * Mathf.Sin(t * 1.55f + 0.6f));

        // ---- the hammer
        public static readonly Vector3 Pad = new Vector3(0f, 0.3f, 226.2f);
        public const float PadSize = 0.45f;

        // ---- what gets away: balloons and ducks between the stops, worth a shot in passing
        public const int Strays = 8;
        public static Vector3 Stray(int leg, int i, float t)
        {
            float bob = Mathf.Sin(t * 1.7f + i * 1.9f);
            switch (leg)
            {
                case 1: return new Vector3(Mathf.Lerp(-3.2f, 3.2f, Any(i, 31)) + 0.4f * bob, 2.35f + 0.5f * Any(i, 32) + 0.2f * bob, 9f + i * 4.1f);
                case 2: return new Vector3((i % 2 == 0 ? 1f : -1f) * Mathf.Lerp(0.4f, 3.6f, Any(i, 33)), 5.1f + 0.7f * Any(i, 34) + 0.25f * bob, 54f + i * 3.7f);
                case 3: return new Vector3(Mathf.Lerp(-4.3f, 4.3f, Mathf.Repeat(i * 0.618f + 0.2f, 1f)), Water + 0.3f + 0.06f * bob, 106f + i * 10.6f + 0.4f * bob);
                case 4: return new Vector3(Mathf.Lerp(-2.7f, 2.7f, Any(i, 35)) + 0.25f * bob, Mathf.Repeat(t * 1.15f + i * 1.9f, 15.2f) + 0.4f, Shelf - 1.1f - 0.5f * Any(i, 36));
                default: return new Vector3(0f, -9f, 0f);
            }
        }
        public static float StraySize(int leg) => leg == 3 ? 0.34f : 0.24f;

        // ---------------------------------------------------------------- what's underfoot, and in the way

        /// <summary>A box that stands there: until which stop is cleared, or for good.</summary>
        public struct Block { public Vector3 Low, High; public int Until; public Block(float x0, float x1, float y0, float y1, float z0, float z1, int until = 99) { Low = new Vector3(x0, y0, z0); High = new Vector3(x1, y1, z1); Until = until; } }
        public static readonly Block[] Blocks =
        {
            new Block(-2.1f, 2.1f, 0f, 0.97f, -0.67f, -0.17f),       // the booth's counter
            new Block(-2.2f, 2.2f, 0f, 4f, 1.6f, 1.9f, 0),           // and its board
            new Block(-2.7f, 2.7f, 0f, 0.97f, 43.75f, 44.25f),       // the cups' counter
            new Block(-2.7f, 2.7f, 0f, 4f, 45.6f, 45.9f, 1),
            new Block(-4.2f, 4.2f, 0f, Stage, StageFrom, StageTo, 2),
            new Block(-4.2f, 4.2f, 0f, 9f, StageTo, 94.6f, 2),
            new Block(-3.4f, 3.4f, 0f, 5f, LipTo, 208.9f, 3),
            new Block(-3.4f, 3.4f, 0f, ShelfHigh, Shelf, 213.8f),    // the shelves, which have to be climbed
        };

        /// <summary>How far to the side they can go there.</summary>
        public static float HalfWide(float z)
        {
            if (z < -0.2f) return 2.1f;
            if (z < 2.2f) return 1.75f;
            if (z < 42f) return 4.6f;
            if (z < 48.2f) return 2.5f;
            if (z < StageFrom) return 5.4f;
            if (z < 95f) return 3.9f;
            if (z < 203.6f) return 5f;
            if (z < 219f) return 3.1f;
            return 3.6f;
        }

        /// <summary>The floor at a place, not counting tents. y: whoever asks stands about here. cleared: how many stops are.</summary>
        public static float Floor(float x, float y, float z, int cleared)
        {
            float best = 0f;
            foreach (var b in Blocks)
                if (cleared <= b.Until && b.High.y <= y + Rules.Step && x > b.Low.x - 0.1f && x < b.High.x + 0.1f && z > b.Low.z - 0.1f && z < b.High.z + 0.1f) best = Mathf.Max(best, b.High.y);
            if (z > LipFrom && z < LipTo) best = Mathf.Max(best, Slope(z));
            return best;
        }
        public static float Slope(float z) { float u = Mathf.Clamp01((z - LipFrom) / (LipTo - LipFrom)); return LipHigh * u * u * (1.6f - 0.6f * u); }

        /// <summary>Always the same number between 0 and 1.</summary>
        public static float Any(int i, int salt)
        {
            uint h = (uint)(i + 1) * 2654435761u ^ (uint)salt * 2246822519u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
            return (h >> 8) / 16777216f;
        }
    }
}
