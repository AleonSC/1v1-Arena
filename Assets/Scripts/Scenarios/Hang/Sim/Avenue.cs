using Foresight;
using UnityEngine;

namespace Hang.Sim
{
    /// <summary>One building on the avenue.</summary>
    public struct Lot
    {
        /// <summary>From here to there along the avenue, counted from the start of its block, and how high it is.</summary>
        public float From, To, High;
        /// <summary>Dice of its own, 0 to 1, for how it looks.</summary>
        public float Seed, Shade, Extra;
        /// <summary>How much of it goes straight up: lines hold up to there.</summary>
        public float Front => High > Avenue.Tall ? High * 0.55f : High * 0.8f;
    }

    /// <summary>
    /// The avenue: blocks of buildings with a side street after each. A handful of different blocks that come round again and again, so it
    /// never ends. The same number makes the same avenue on both machines.
    /// </summary>
    public sealed class Avenue
    {
        public const int Blocks = 12;
        public const float Block = 64f, Gap = 18f, Pitch = Block + Gap;
        const float Low = 62f, High = 150f;
        public const float Tall = 78f;

        /// <summary>By block, then side: 0 is the left one (x below 0).</summary>
        public readonly Lot[][] Lots = new Lot[Blocks * 2][];

        public Avenue(int seed)
        {
            var dice = new Dice(seed);
            float Any() => (float)dice.NextDouble();
            for (int n = 0; n < Lots.Length; n++)
            {
                var row = new System.Collections.Generic.List<Lot>();
                for (float at = 0f; at < Block - 1f;)
                {
                    float wide = Mathf.Min(Block - at, 17f + Any() * 15f);
                    if (Block - at - wide < 13f) wide = Block - at;
                    float tall = Any();
                    row.Add(new Lot { From = at, To = at + wide, High = Low + tall * tall * (High - Low), Seed = Any(), Shade = Any(), Extra = Any() });
                    at += wide;
                }
                Lots[n] = row.ToArray();
            }
        }

        public static int Round(int block) { int n = block % Blocks; return n < 0 ? n + Blocks : n; }
        public Lot[] Row(int block, float side) => Lots[Round(block) * 2 + (side > 0f ? 1 : 0)];

        /// <summary>Where a line can hold, as near to this height and this far up the avenue as there is a wall. least: no lower than this, if the roof allows it.</summary>
        public Vector3 Hold(float side, float z, float y, float least = 0f)
        {
            int at = Mathf.FloorToInt(z / Pitch);
            float best = float.MaxValue;
            var hold = new Vector3(side * Rules.Half, y, z);
            for (int n = at - 1; n <= at + 1; n++)
                foreach (var l in Row(n, side))
                {
                    float there = Mathf.Clamp(z, n * Pitch + l.From + 1f, n * Pitch + l.To - 1f), top = l.Front - 0.5f, off = Mathf.Abs(there - z) + Mathf.Max(0f, y - top) * 0.6f;
                    if (off >= best) continue;
                    best = off;
                    hold = new Vector3(side * Rules.Half, Mathf.Min(Mathf.Max(Mathf.Min(y, top), least), l.High - 0.5f), there);
                }
            return hold;
        }
    }
}
