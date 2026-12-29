using UnityEngine;

namespace Rip.Sim
{
    public enum Place : byte { Canyon, Volcano }

    /// <summary>Something round that stands in the way, or a pool of lava to fall into.</summary>
    public struct Lump
    {
        public Vector2 At;
        /// <summary>How wide, from its middle, and how high it stands: less than 0 is a pool.</summary>
        public float Wide, High;
        public bool Pool => High < 0f;
        public Lump(float x, float y, float wide, float high) { At = new Vector2(x, y); Wide = wide; High = high; }
    }

    /// <summary>
    /// Where they fight: a wide, shallow bowl of rock, with things in it to be thrown against. Part of its edge is a cliff wall, and
    /// the rest is open. Art/Ripcord/places.py reads the numbers out of this very file, so that what is seen is what is there.
    /// </summary>
    public sealed class Ground
    {
        /// <summary>From the middle to the edge. The floor rises towards it, and for the last bit faster.</summary>
        public const float Edge = 8.5f;
        const float Bowl = 0.026f, Lip = 7.5f, Steeper = 0.22f;
        /// <summary>A pool has a rim round it, so wide: nobody just rolls in.</summary>
        public const float Rim = 0.9f;

        public static float Height(float r)
        {
            float up = Mathf.Max(0f, r - Lip);
            return Bowl * r * r + Steeper * up * up;
        }

        public static float Slope(float r) => 2f * Bowl * r + 2f * Steeper * Mathf.Max(0f, r - Lip);

        public readonly Lump[] Lumps;
        /// <summary>Where the edge is open: the middle of each opening, in degrees round from +x, and half of how wide it is.</summary>
        public readonly Vector2[] Open;
        /// <summary>Where the second player stands to shout: a ledge on top of the cliff, so far from the middle. The first has the same on the other side.</summary>
        public readonly Vector3 Ledge;
        /// <summary>How high whatever is outside the open edges lies: a sea of lava, or nothing for a long way down.</summary>
        public readonly float Below;

        Ground(Vector2[] open, Vector3 ledge, float below, Lump[] lumps) { Open = open; Ledge = ledge; Below = below; Lumps = lumps; }

        public Vector3 Stand(int p) => new Vector3(p == 0 ? -Ledge.x : Ledge.x, Ledge.y, Ledge.z);

        static readonly Ground canyon = new Ground(
            new[] { new Vector2(94f, 33f), new Vector2(269f, 47f) }, new Vector3(8.41f, 3.45f, 5.05f), -30f,
            new[]
            {
                // A spine of rock at the back, and boulders.
                new Lump(-1.7f, 4.95f, 0.80f, 0.8f), new Lump(-0.4f, 5.3f, 0.85f, 1.3f), new Lump(0.95f, 5.35f, 0.92f, 1.8f), new Lump(2.2f, 5.0f, 0.82f, 1.1f),
                new Lump(-5.6f, 3.1f, 0.90f, 0.95f), new Lump(5.7f, -1.9f, 0.80f, 0.85f), new Lump(-4.1f, -4.9f, 0.68f, 0.7f),
            });

        static readonly Ground volcano = new Ground(
            new[] { new Vector2(90f, 25f), new Vector2(-32f, 21f), new Vector2(212f, 21f), new Vector2(270f, 17f) }, new Vector3(8.23f, 3.70f, 4.75f), -1.3f,
            new[]
            {
                new Lump(-1.0f, 5.2f, 1.05f, -1f), new Lump(5.0f, -3.4f, 1.05f, -1f), new Lump(-5.4f, -2.7f, 0.95f, -1f),
                // Columns that stand up out of the floor.
                new Lump(2.3f, 4.5f, 0.76f, 1.0f), new Lump(3.45f, 3.85f, 0.76f, 0.65f), new Lump(-4.9f, 2.6f, 0.76f, 0.9f), new Lump(0.6f, -5.3f, 0.76f, 0.55f),
            });

        public static Ground Of(Place p) => p == Place.Canyon ? canyon : volcano;

        /// <summary>Whether something half this wide fits over the edge here.</summary>
        public bool Gap(Vector2 at, float half)
        {
            float turn = Mathf.Atan2(at.y, at.x) * Mathf.Rad2Deg, less = Mathf.Asin(Mathf.Clamp01(half / Edge)) * Mathf.Rad2Deg;
            foreach (var g in Open) if (Mathf.Abs(Mathf.DeltaAngle(turn, g.x)) < g.y - less) return true;
            return false;
        }

        /// <summary>Whether there is room for a blade here, with some to spare.</summary>
        public bool Free(Vector2 at, float room)
        {
            foreach (var l in Lumps) if ((l.At - at).magnitude < l.Wide + room) return false;
            return at.magnitude < Edge - room;
        }

        /// <summary>The way to go round whatever is ahead, for somebody at `at` who wants to go along `way`.</summary>
        public Vector2 Round(Vector2 at, Vector2 way, float wide, float sees)
        {
            var go = way;
            foreach (var l in Lumps)
            {
                Vector2 to = l.At - at;
                float ahead = Vector2.Dot(to, way), aside = way.x * to.y - way.y * to.x, need = l.Wide + wide + (l.Pool ? 0.45f : 0.2f);
                if (ahead <= 0f || ahead > sees + need || Mathf.Abs(aside) >= need) continue;
                float hard = (1f - Mathf.Abs(aside) / need * 0.6f) * Mathf.Clamp01(1.3f - (ahead - need) / sees);
                go += new Vector2(way.y, -way.x) * ((aside >= 0f ? 1f : -1f) * hard * 1.3f);
            }
            return go.normalized;
        }
    }
}
