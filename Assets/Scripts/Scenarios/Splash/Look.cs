using UnityEngine;

namespace Splash
{
    /// <summary>What a fighter is coloured with. Rai has a jacket and a scarf; Gozu a mask, horns, beads and a sash.</summary>
    public sealed class Cloth
    {
        public Pair Skin, Hair, Jacket, Trim, Pants, Scarf, Wrap, Shoe, Mask, Beads, Horn;
        public Fill Sheen, Iris, White;

        public Cloth All(Fill f)
        {
            var p = new Pair(f);
            return new Cloth { Skin = p, Hair = p, Jacket = p, Trim = p, Pants = p, Scarf = p, Wrap = p, Shoe = p, Mask = p, Beads = p, Horn = p, Sheen = f, Iris = f, White = f };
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
        public static readonly Fill T1 = new Fill(P, 0.136f), T2 = new Fill(P, 0.214f), T3 = new Fill(P, 0.293f), Dark = new Fill(K, 0.107f);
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
                    Skin = new Pair(P, T1), Hair = new Pair(P, T1), Jacket = new Pair(K), Trim = new Pair(P), Pants = new Pair(P, T1), Scarf = new Pair(Red, Fill.Hex(0x8f0d10)),
                    Wrap = new Pair(P, T1), Shoe = new Pair(K), Mask = new Pair(P), Beads = new Pair(P), Horn = new Pair(P), Sheen = Fill.Hex(0x8d8d92), Iris = Red, White = White,
                },
                new Cloth
                {
                    Skin = new Pair(T1, T3), Hair = new Pair(K), Jacket = new Pair(K), Trim = new Pair(P), Pants = new Pair(Dark, K), Scarf = new Pair(Blue, Fill.Hex(0x16247a)),
                    Wrap = new Pair(P, T2), Shoe = new Pair(K), Mask = new Pair(P, T1), Beads = new Pair(P, T2), Horn = new Pair(P, T2), Sheen = Fill.Hex(0x77777d), Iris = Fill.Hex(0x2f6bff), White = White,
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
                c.Jacket = new Pair(Black); c.Sheen = White; c.Iris = Black; c.Scarf = Page.Of[i].Scarf;
                if (i == 1) c.Pants = new Pair(Black);
                l.Of[i] = c;
            }
            return l;
        }
    }
}
