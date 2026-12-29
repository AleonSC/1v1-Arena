using UnityEngine;

namespace Train
{
    /// <summary>
    /// Every colour of Last Train, as a printer would order them: for each thing one ink where the sun is on it, one for the rest and
    /// one for its shadows. The shaders know the rows by number (see Train.cginc), so new ones go at the end.
    /// </summary>
    public static class TrainInk
    {
        public const int Rows = 32;

        static readonly (string Kind, string Lit, string Mid, string Dark)[] table =
        {
            ("Sky", "000000", "000000", "000000"), // 0: TrainPage paints it
            ("Rock", "f7b552", "de5a34", "6b2a50"),
            ("Sand", "f9d58b", "f0a94c", "c9603c"),
            ("Leaf", "6fb08f", "2c7d74", "1f3154"),
            ("Wood", "edbd78", "c07a45", "5a2d48"),
            ("Paint", "df6a42", "a93a34", "451f45"),
            ("Iron", "93b0aa", "456a72", "1f1b3a"),
            ("Brass", "fbd268", "dc9128", "6b2a50"),
            ("Cloth", "fbecc6", "d8b07c", "8c5560"),
            ("Leather", "cc8242", "85452c", "3c1d3a"),
            ("Skin", "f8c795", "d98c56", "85403f"),
            ("Hair", "4b2b45", "2b1b38", "1f1b3a"),
            ("Glow", "ffe9a0", "ffe9a0", "ffe9a0"),
            ("Green", "6fa39a", "2f6a70", "1f1b3a"),   // 13: paint that isn't red
            ("Murk", "6a4468", "38244a", "1f1b3a"),    // 14: dark cloth and leather
            ("Smoke", "fff6dd", "f6d7a4", "dd9a74"),
            ("Red", "ee3e26", "b81f22", "5c1236"),     // 16 and 17: whose coat it is
            ("Blue", "3f8ae0", "1f55aa", "152a62"),
            ("Dyed", "fbecc6", "d8b07c", "8c5560"),    // nobody's
            ("Fire", "ffcf3a", "ffcf3a", "ffcf3a"),
            ("Flash", "fff6dd", "fff6dd", "fff6dd"),   // 20
            ("Blood", "d8321f", "a01c22", "5c1236"),
            ("Cave", "3a2148", "3a2148", "1f1b3a"),    // 22: inside the mountain
            ("Plain", "f6e6bd", "d8b07c", "8c5560"),
            ("Dust", "fbe3b0", "f0bb74", "d08a5a"),
            ("Streak", "fff0c4", "fff0c4", "fff0c4"),  // 25: gets no lines round it
        };

        /// <summary>Which row a material has. Without one of its own it's as plain as paper.</summary>
        public static int Row(string kind)
        {
            for (int i = 1; i < table.Length; i++) if (table[i].Kind == kind) return i;
            return 23;
        }

        /// <summary>All of them, for the page: a row for each, and lit, mid and dark next to each other.</summary>
        public static byte[] Bytes()
        {
            var b = new byte[Rows * 4 * 4];
            for (int i = 0; i < table.Length; i++)
                for (int k = 0; k < 4; k++)
                {
                    int c = System.Convert.ToInt32(k == 0 ? table[i].Lit : k == 1 ? table[i].Mid : table[i].Dark, 16), at = (i * 4 + k) * 4;
                    b[at] = (byte)(c >> 16); b[at + 1] = (byte)(c >> 8); b[at + 2] = (byte)c; b[at + 3] = 255;
                }
            return b;
        }
    }
}
