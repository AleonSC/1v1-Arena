using UnityEngine;

namespace Splash
{
    /// <summary>What a fighter is coloured with. Rai has a jacket and a scarf; Gozu a mask, horns, a pelt, beads and a sash.</summary>
    public sealed class Cloth
    {
        public Pair Skin, Hair, Under, Jacket, Trim, Pants, Scarf, Wrap, Shoe, Mask, Beads, Horn, Fur, Iron, Claw;
        /// <summary>Sheen and Gleam: light on what is black. Fold: where cloth is darkest. Mark and Paint: what an oni has on his skin and on his mask.</summary>
        public Fill Sheen, Gleam, Fold, Mark, Paint, Iris, White;

        public Cloth All(Fill f)
        {
            var p = new Pair(f);
            return new Cloth { Skin = p, Hair = p, Jacket = p, Trim = p, Pants = p, Scarf = p, Wrap = p, Shoe = p, Mask = p, Beads = p, Horn = p, Under = p, Fur = p, Iron = p, Claw = p, Sheen = f, Gleam = f, Fold = f, Mark = f, Paint = f, Iris = f, White = f };
        }
    }

    /// <summary>
    /// Ink: black on white with dots for the greys. The only colours are what the two of them wear round the neck or the waist, their
    /// health, and whatever hits.
    /// </summary>
    public sealed class Look
    {
        public static readonly Color32 K = Fill.Hex(0x0e0d10), P = Fill.Hex(0xf7f7f4), White = Fill.Hex(0xffffff), Black = Fill.Hex(0x000000);
        public static readonly Color32 Red = Fill.Hex(0xe3211b), Blue = Fill.Hex(0x2f55e8);
        public static readonly Fill T1 = new Fill(P, 0.136f), T2 = new Fill(P, 0.214f), T3 = new Fill(P, 0.293f), Coal = Fill.Hex(0x2b2a30);
        /// <summary>Whose colour: 0 red, 1 blue.</summary>
        public static readonly Color32[] Own = { Red, Blue };
        /// <summary>A blow, from its brightest to its darkest.</summary>
        public static readonly Color32[][] Heat =
        {
            new[] { White, White, Fill.Hex(0xff4a26), Red, Red, K },
            new[] { White, White, Fill.Hex(0x4f8bff), Blue, Blue, K },
        };

        public Fill Ink = K;
        public Cloth[] Of = new Cloth[2];

        public static readonly Look Page = new Look
        {
            Of = new[]
            {
                new Cloth
                {
                    Skin = new Pair(P, T2), Hair = new Pair(White, T1), Under = new Pair(T2, T3), Jacket = new Pair(K), Trim = new Pair(P), Pants = new Pair(P, T3), Scarf = new Pair(Red, Fill.Hex(0x8f0d10)),
                    Wrap = new Pair(P, T2), Shoe = new Pair(K), Mask = new Pair(P), Beads = new Pair(P), Horn = new Pair(P), Fur = new Pair(P), Iron = new Pair(K), Claw = new Pair(P),
                    Sheen = Fill.Hex(0x6c6c73), Gleam = Fill.Hex(0x6c6c73), Fold = K, Mark = K, Paint = K, Iris = Red, White = White,
                },
                new Cloth
                {
                    Skin = new Pair(P, T3), Hair = new Pair(K), Under = new Pair(K), Jacket = new Pair(K), Trim = new Pair(P), Pants = new Pair(Coal, K), Scarf = new Pair(Blue, Fill.Hex(0x16247a)),
                    Wrap = new Pair(P, T2), Shoe = new Pair(K), Mask = new Pair(White, T2), Beads = new Pair(Blue, Fill.Hex(0x16247a)), Horn = new Pair(P, T3), Fur = new Pair(White, T2), Iron = new Pair(Coal, K), Claw = new Pair(Coal, K),
                    Sheen = Fill.Hex(0x77777d), Gleam = Fill.Hex(0x6c6c73), Fold = K, Mark = K, Paint = Blue, Iris = Fill.Hex(0x58a0ff), White = White,
                },
            },
        };

        /// <summary>The frame in which it lands: white on black.</summary>
        public static readonly Look Flash = Lit();
        /// <summary>Only the outline of them, filled in.</summary>
        public static readonly Look Shadow = new Look { Of = new[] { Page.Of[0].All(K), Page.Of[1].All(K) } };

        static Look Lit()
        {
            var l = new Look { Ink = Black };
            for (int i = 0; i < 2; i++)
            {
                var c = Page.Of[i].All(White);
                c.Jacket = new Pair(Black); c.Iris = Black; c.Fold = c.Mark = Black; c.Scarf = Page.Of[i].Scarf;
                if (i == 1) { c.Pants = c.Iron = c.Hair = new Pair(Black); c.Paint = Black; }
                l.Of[i] = c;
            }
            return l;
        }
    }
}
