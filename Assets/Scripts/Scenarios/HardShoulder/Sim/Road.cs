using UnityEngine;

namespace Shoulder.Sim
{
    public enum Thing { Car, Works, Cones, Sign }

    /// <summary>Something in the way.</summary>
    public struct Block
    {
        public Thing Kind;
        /// <summary>Its number, for good, and which of several looks it has.</summary>
        public int Id, Look;
        /// <summary>Across the road, and how far ahead of the truck's middle.</summary>
        public float X, Z;
        public float Wide => Kind == Thing.Car ? 0.95f : Kind == Thing.Works ? 1.35f : 1.0f;
        public float Long => Kind == Thing.Car ? 2.3f : 0.4f;
    }

    /// <summary>
    /// What stands on the freeway. All of it follows from the seed and how far the truck has come, so nothing has to be kept or sent.
    /// It comes in rows, and a way through is always left: one lane that is free from row to row, never more than one lane further.
    /// </summary>
    public sealed class Road
    {
        public const int Lanes = 4;
        public const float Lane = 3.7f, Barrier = 8.6f, First = 210f, Sight = 260f;
        /// <summary>Cars roll along: they come closer this much slower than things that stand.</summary>
        const float Rolling = 0.8f;
        const int Most = 110;

        readonly float[] rows = new float[Most];
        readonly int[] free = new int[Most];
        readonly Block[][] things = new Block[Most][];

        public static float At(int lane) => (lane - (Lanes - 1) * 0.5f) * Lane;
        /// <summary>The lane that is open in this row.</summary>
        public int Free(int row) => free[Mathf.Clamp(row, 0, Most - 1)];
        public float Row(int row) => rows[Mathf.Clamp(row, 0, Most - 1)];
        public const int Rows = Most;
        public Block[] In(int row) => things[row];

        public Road(int seed)
        {
            var dice = new Foresight.Dice(seed * 31 + 7);
            int open = 1 + dice.Next(2), sign = 5 + dice.Next(3);
            float at = First;
            for (int r = 0; r < Most; r++)
            {
                rows[r] = at;
                float hard = Mathf.Clamp01(r / 34f);
                at += Mathf.Lerp(66f, 50f, hard) + (float)dice.NextDouble() * 9f;
                if (r == sign)
                {
                    sign += 6 + dice.Next(3);
                    free[r] = open;
                    things[r] = new[] { new Block { Kind = Thing.Sign, Id = r * 8 + 7, Look = dice.Next(4) } };
                    continue;
                }
                // Mostly the way through moves on, and where it was there's something in the way
                int was = open;
                if (dice.NextDouble() < 0.72f) open += open == 0 ? 1 : open == Lanes - 1 ? -1 : dice.Next(2) * 2 - 1;
                free[r] = open;
                bool works = r % 11 > 6;
                var all = new System.Collections.Generic.List<Block>();
                for (int lane = 0; lane < Lanes; lane++)
                {
                    if (lane == open || lane != was && dice.NextDouble() > 0.5f + 0.3f * hard) continue;
                    var kind = works ? dice.NextDouble() < 0.55 ? Thing.Works : Thing.Cones : Thing.Car;
                    all.Add(new Block { Kind = kind, Id = r * 8 + lane, Look = dice.Next(12), X = At(lane) + ((float)dice.NextDouble() - 0.5f) * 0.5f });
                }
                things[r] = all.ToArray();
            }
        }

        /// <summary>How far ahead of the truck this one is, once it has come so far.</summary>
        public float Ahead(in Block b, float dist) => (rows[b.Id >> 3] - dist) * (b.Kind == Thing.Car ? Rolling : 1f);

        /// <summary>The first row that isn't behind the truck yet.</summary>
        public int Next(float dist, float behind = 0f)
        {
            int r = 0;
            while (r < Most - 1 && rows[r] < dist - behind) r++;
            return r;
        }

        /// <summary>Metres until the next low sign is over the truck's cab.</summary>
        public float Sign(float dist)
        {
            for (int r = Next(dist, 14f); r < Most; r++) if (things[r].Length > 0 && things[r][0].Kind == Thing.Sign) return rows[r] - dist;
            return 1e4f;
        }
    }
}
