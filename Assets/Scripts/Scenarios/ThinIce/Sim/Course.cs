using UnityEngine;

namespace Skate.Sim
{
    /// <summary>
    /// Where a race is run: a line of ice with bends in it, and thin ice here and there. Places on it are told by how far along (s)
    /// and how far to the right of the middle (x) they are. Art/ThinIce/maps.py reads the bends from here for the models: after a change, make those again.
    /// </summary>
    public sealed class Course
    {
        /// <summary>The same for all of them, and so is how wide the ice is.</summary>
        public const float Length = 940f, RunOut = 80f, Before = 24f;
        /// <summary>How long a bend takes to begin and to end.</summary>
        const float Ease = 16f;

        // ---------------------------------------------------------------- the maps

        /// <summary>Bends: from, to, and radius; right is positive. Thin ice: 15 places it may be. The order counts: a race's number says which map it is on.</summary>
        public static readonly Course[] All =
        {
            // The old one: from the fields into the town.
            new Course("Canal", "Old Canal", new[] { (92f, 156f, 72f), (258f, 340f, -50f), (424f, 496f, 52f), (584f, 636f, -44f), (712f, 768f, 44f) },
                P(150f, 2.3f, 2.4f, 1.9f), P(206f, 0f, 2.6f, 1.7f), P(248f, 2.9f, 2.2f, 1.7f), P(300f, 2.2f, 2.4f, 1.8f), P(362f, 1.2f, 2.8f, 2.2f),
                P(405f, 3.1f, 2.4f, 1.6f), P(462f, 2.1f, 2.4f, 1.9f), P(520f, 0f, 3.0f, 2.0f), P(556f, 3.0f, 2.2f, 1.7f), P(610f, 2.0f, 2.2f, 1.8f),
                P(664f, 1.5f, 2.8f, 2.3f), P(700f, 3.0f, 2.2f, 1.7f), P(742f, 2.2f, 2.2f, 1.8f), P(806f, 0.3f, 2.8f, 2.0f), P(858f, 2.4f, 2.6f, 2.1f)),
            // Long sweeping bends between the mountains, which hardly ever stop.
            new Course("Fjord", "Northern Lights", new[] { (74f, 196f, -84f), (232f, 356f, 78f), (404f, 508f, -66f), (548f, 640f, 62f), (694f, 790f, -70f) },
                P(120f, 2.2f, 2.8f, 1.9f), P(168f, 2.8f, 2.4f, 1.7f), P(214f, 0f, 2.8f, 1.8f), P(276f, 2.4f, 2.6f, 1.8f), P(326f, 1.9f, 2.6f, 1.9f),
                P(380f, 0.4f, 3.0f, 2.1f), P(446f, 2.4f, 2.6f, 1.8f), P(488f, 2.9f, 2.4f, 1.6f), P(528f, 1.2f, 2.8f, 2.1f), P(590f, 2.3f, 2.4f, 1.8f),
                P(626f, 2.9f, 2.2f, 1.6f), P(668f, 0f, 3.0f, 2.1f), P(740f, 2.3f, 2.6f, 1.8f), P(812f, 1.3f, 2.8f, 2.2f), P(864f, 2.5f, 2.6f, 2.0f)),
            // Long straights along the quays, and short sharp corners round the piers.
            new Course("Harbour", "Icebound Harbour", new[] { (128f, 172f, 38f), (200f, 244f, -38f), (372f, 420f, -40f), (560f, 602f, 37f), (628f, 672f, -39f), (776f, 822f, 40f) },
                P(66f, 2.6f, 2.6f, 1.9f), P(108f, 0f, 2.6f, 1.7f), P(186f, 1.6f, 2.4f, 1.9f), P(262f, 2.8f, 2.4f, 1.8f), P(304f, 0.6f, 3.0f, 2.2f),
                P(346f, 2.9f, 2.4f, 1.7f), P(436f, 1.4f, 2.8f, 2.1f), P(480f, 2.8f, 2.6f, 1.8f), P(522f, 0f, 3.0f, 2.2f), P(615f, 2.2f, 2.2f, 1.8f),
                P(692f, 2.7f, 2.4f, 1.8f), P(734f, 0.3f, 2.8f, 2.0f), P(764f, 3.0f, 2.2f, 1.6f), P(838f, 2.2f, 2.6f, 2.0f), P(880f, 0.8f, 2.8f, 2.1f)),
            // Laid out with a ruler: a zigzag through the gardens, then straight at the palace.
            new Course("Palace", "Winter Palace", new[] { (106f, 160f, -46f), (178f, 232f, 46f), (250f, 304f, -46f), (430f, 520f, 58f), (562f, 652f, -58f) },
                P(64f, 0f, 2.6f, 1.8f), P(134f, 2.3f, 2.2f, 1.8f), P(169f, 1.8f, 2.2f, 1.7f), P(241f, 1.8f, 2.2f, 1.7f), P(326f, 2.8f, 2.4f, 1.8f),
                P(368f, 0.4f, 3.0f, 2.2f), P(408f, 2.9f, 2.4f, 1.7f), P(476f, 2.2f, 2.6f, 1.9f), P(540f, 0f, 2.8f, 1.9f), P(604f, 2.3f, 2.6f, 1.8f),
                P(676f, 2.8f, 2.4f, 1.8f), P(714f, 0.5f, 3.0f, 2.2f), P(756f, 2.7f, 2.4f, 1.9f), P(806f, 0f, 2.8f, 2.0f), P(858f, 2.4f, 2.6f, 2.1f)),
        };

        /// <summary>The map a race with this number is on. The number is all the joiner needs to be told.</summary>
        public static Course Of(int seed) => All[(seed % All.Length + All.Length) % All.Length];

        /// <summary>The number of a race on that map. any: whatever chance came up with.</summary>
        public static int SeedFor(int map, int any) => any * All.Length + map;

        /// <summary>Which one it is, the name of its folder in Resources/ThinIce, and what players call it.</summary>
        public int Index => System.Array.IndexOf(All, this);
        public readonly string Folder, Name;

        // ---------------------------------------------------------------- the line

        readonly (float from, float to, float radius)[] bends;
        const float Every = 0.5f;
        const int count = (int)((Length + RunOut + Before) / Every) + 2;
        readonly Vector2[] line = new Vector2[count];
        readonly float[] ways = new float[count];

        Course(string folder, string name, (float, float, float)[] bends, params Patch[] spots)
        {
            Folder = folder; Name = name; this.bends = bends; this.spots = spots;
            int start = (int)(Before / Every);
            for (int i = start + 1; i < count; i++)
            {
                float mid = (i - start - 0.5f) * Every, half = ways[i - 1] + Bend((i - start - 0.75f) * Every) * Every / 2f;
                ways[i] = ways[i - 1] + Bend(mid) * Every;
                line[i] = line[i - 1] + new Vector2(Mathf.Sin(half), Mathf.Cos(half)) * Every;
            }
            for (int i = start - 1; i >= 0; i--) line[i] = line[i + 1] - new Vector2(0f, Every);
        }

        /// <summary>How sharply the canal turns there: one over the radius, right is positive.</summary>
        public float Bend(float s)
        {
            foreach (var b in bends)
                if (s > b.from && s < b.to) return Mathf.Clamp01(Mathf.Min(s - b.from, b.to - s) / Ease) / b.radius;
            return 0f;
        }

        /// <summary>0 on a straight, 1 in the middle of a bend.</summary>
        public float Bent(float s) => Mathf.Clamp01(Mathf.Abs(Bend(s)) * 44f);

        /// <summary>The next bend after s: where it begins, and 1 for right or -1 for left. 0 if there is none.</summary>
        public int NextBend(float s, out float at)
        {
            foreach (var b in bends) if (s < b.to) { at = b.from; return b.radius > 0f ? 1 : -1; }
            at = 0f;
            return 0;
        }

        /// <summary>Where that is on the map (x and z), and which way the canal goes there, in radians from +z to the right.</summary>
        public Vector2 At(float s, float x, out float way)
        {
            float t = Mathf.Clamp((s + Before) / Every, 0f, count - 1.001f);
            int i = (int)t;
            t -= i;
            way = Mathf.Lerp(ways[i], ways[i + 1], t);
            return Vector2.Lerp(line[i], line[i + 1], t) + new Vector2(Mathf.Cos(way), -Mathf.Sin(way)) * x;
        }

        public Vector2 At(float s, float x) => At(s, x, out _);

        // ---------------------------------------------------------------- thin ice

        public struct Patch { public float S, X, Long, Wide; }
        public const int Patches = 15;

        /// <summary>Where thin ice may be. Which side it is on, and a few metres either way, differ from race to race.</summary>
        readonly Patch[] spots;
        static Patch P(float s, float x, float along, float wide) => new Patch { S = s, X = x, Long = along, Wide = wide };

        public Patch[] Lay(int seed)
        {
            var dice = new Dice(seed * 7919 + 13);
            var all = (Patch[])spots.Clone();
            for (int i = 0; i < all.Length; i++)
            {
                all[i].S += dice.Range(-6f, 6f);
                all[i].X = Mathf.Clamp((dice.Next() < 0.5f ? -1f : 1f) * all[i].X + dice.Range(-0.35f, 0.35f), -3.4f, 3.4f);
            }
            return all;
        }

        /// <summary>Whether a skater there is on it. The edges hold a little better than they look.</summary>
        public static bool On(in Patch p, float s, float x)
        {
            float a = (s - p.S) / (p.Long * 0.9f), b = (x - p.X) / (p.Wide * 0.9f);
            return a * a + b * b < 1f;
        }
    }

    /// <summary>Chance, the same on every machine.</summary>
    public sealed class Dice
    {
        uint now;
        public Dice(int seed) { now = (uint)seed * 2654435761u + 1u; if (now == 0) now = 1; for (int i = 0; i < 4; i++) Next(); }
        public float Next() { now ^= now << 13; now ^= now >> 17; now ^= now << 5; return (now & 0xffffff) / 16777216f; }
        public float Range(float a, float b) => a + (b - a) * Next();
        /// <summary>Mostly near 0, seldom past 2.</summary>
        public float Bell() => (Next() + Next() + Next() + Next() + Next() + Next() - 3f) * 1.41f;
    }
}
