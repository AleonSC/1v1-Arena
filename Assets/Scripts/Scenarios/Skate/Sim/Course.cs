using UnityEngine;

namespace Skate.Sim
{
    /// <summary>
    /// The canal: a line with bends in it, and thin ice here and there. Places on it are told by how far along (s) and how far to
    /// the right of the middle (x) they are. Art/Skate/base.py works out the same line for the models: change both.
    /// </summary>
    public static class Course
    {
        public const float Length = 940f, RunOut = 80f, Before = 24f;
        /// <summary>How long a bend takes to begin and to end.</summary>
        const float Ease = 16f;

        /// <summary>Bends: from, to, and radius. Right is positive.</summary>
        static readonly (float from, float to, float radius)[] bends =
        {
            (92f, 156f, 72f), (258f, 340f, -50f), (424f, 496f, 52f), (584f, 636f, -44f), (712f, 768f, 44f),
        };

        const float Every = 0.5f;
        static readonly int count = (int)((Length + RunOut + Before) / Every) + 2;
        static readonly Vector2[] line = new Vector2[count];
        static readonly float[] ways = new float[count];

        static Course()
        {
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
        public static float Bend(float s)
        {
            foreach (var b in bends)
                if (s > b.from && s < b.to) return Mathf.Clamp01(Mathf.Min(s - b.from, b.to - s) / Ease) / b.radius;
            return 0f;
        }

        /// <summary>0 on a straight, 1 in the middle of a bend.</summary>
        public static float Bent(float s) => Mathf.Clamp01(Mathf.Abs(Bend(s)) * 44f);

        /// <summary>The next bend after s: where it begins, and 1 for right or -1 for left. 0 if there is none.</summary>
        public static int NextBend(float s, out float at)
        {
            foreach (var b in bends) if (s < b.to) { at = b.from; return b.radius > 0f ? 1 : -1; }
            at = 0f;
            return 0;
        }

        /// <summary>Where that is on the map (x and z), and which way the canal goes there, in radians from +z to the right.</summary>
        public static Vector2 At(float s, float x, out float way)
        {
            float t = Mathf.Clamp((s + Before) / Every, 0f, count - 1.001f);
            int i = (int)t;
            t -= i;
            way = Mathf.Lerp(ways[i], ways[i + 1], t);
            return Vector2.Lerp(line[i], line[i + 1], t) + new Vector2(Mathf.Cos(way), -Mathf.Sin(way)) * x;
        }

        public static Vector2 At(float s, float x) => At(s, x, out _);

        // ---------------------------------------------------------------- thin ice

        public struct Patch { public float S, X, Long, Wide; }
        public const int Patches = 15;

        /// <summary>Where thin ice may be. Which side it is on, and a few metres either way, differ from race to race.</summary>
        static readonly Patch[] spots =
        {
            P(150f, 2.3f, 2.4f, 1.9f), P(206f, 0f, 2.6f, 1.7f), P(248f, 2.9f, 2.2f, 1.7f), P(300f, 2.2f, 2.4f, 1.8f), P(362f, 1.2f, 2.8f, 2.2f),
            P(405f, 3.1f, 2.4f, 1.6f), P(462f, 2.1f, 2.4f, 1.9f), P(520f, 0f, 3.0f, 2.0f), P(556f, 3.0f, 2.2f, 1.7f), P(610f, 2.0f, 2.2f, 1.8f),
            P(664f, 1.5f, 2.8f, 2.3f), P(700f, 3.0f, 2.2f, 1.7f), P(742f, 2.2f, 2.2f, 1.8f), P(806f, 0.3f, 2.8f, 2.0f), P(858f, 2.4f, 2.6f, 2.1f),
        };
        static Patch P(float s, float x, float along, float wide) => new Patch { S = s, X = x, Long = along, Wide = wide };

        public static Patch[] Lay(int seed)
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
