using Foresight;

namespace Pointed.Sim
{
    /// <summary>The 55 colours of the whole picture, by their numbers. Hex says what they are.</summary>
    public static class Hue
    {
        public const byte Floor = 0, Dark = 1, Red = 2, Grey1 = 3, Grey2 = 4, Brown = 5, Black = 6, Night = 7, Navy = 8, Rust = 9, Slate3 = 10, Skin3 = 11, Slate2 = 12, Maroon = 13, Silver = 14, Wine = 15,
            White = 16, Tan = 17, Stone = 18, Umber = 19, Steel = 20, Skin2 = 21, Scarlet = 22, Leather = 23, Violet0 = 24, Sand = 25, Blue0 = 26, Violet1 = 27, Blue1 = 28, Gold = 29, Pine = 30, Violet2 = 31,
            Butter = 32, Orange = 33, Amber = 34, Skin0 = 35, Green0 = 36, Plum = 37, Teal1 = 38, Green1 = 39, Pink1 = 40, Blue2 = 41, Teal0 = 42, Pink0 = 43, Skin1 = 44, Coral = 45, Lime = 46, Yellow = 47,
            Teal2 = 48, Peach = 49, Pink2 = 50, Lime2 = 51, Ice = 52, Sky = 53, Lilac = 54;

        public static readonly int[] Hex =
        {
            0x7f838c, 0x20222a, 0xa8232f, 0x373a44, 0x565a66, 0x5a3a34, 0x0b0a12, 0x1b1830, 0x2c2a4a, 0x74401f, 0x6b7391, 0x8a5e50, 0x454a6b, 0x3a1420, 0xc9d2dc, 0x6e1a2c,
            0xfbf7ee, 0xc98a42, 0xb0a893, 0x4a2614, 0x98a3b8, 0xbb8a72, 0xdd3a3a, 0xa3622c, 0x3b1a66, 0xd9cdb0, 0x1d2c78, 0x6c2fa6, 0x2f51c4, 0xe6b566, 0x173a2c, 0xa05ae0,
            0xf7de8c, 0xd97516, 0xf7a81f, 0xffe6c4, 0x1f6b3a, 0x7a1a5c, 0x15648c, 0x37a046, 0xf26cb0, 0x5a83f0, 0x0e3a56, 0xc23a8c, 0xffc99a, 0xf56a4f, 0x7bcf4a, 0xffd23c,
            0x1f94c9, 0xff9d6b, 0xffb0d2, 0xc5ec6a, 0xa6ecf5, 0x4cc4ee, 0xd49bf5,
        };
    }

    /// <summary>The kinds of visitors. What they look like is in PointedOut/Folk.cs.</summary>
    public enum Kind { Short, Coat, Long, Dress, Striped, Afro, Bald, Cap, Beanie, Bucket, Hood, Wizard, Mushroom, Knight, Fairy, Robot, Straw, Pirate, Viking, Cat, Astronaut, Crown, Pumpkin, Alien, Count }

    /// <summary>What somebody wears: which kind they are, and the colour of each of their eight parts.</summary>
    public sealed class Look
    {
        public const int Skin = 0, Hair = 1, Top = 2, Top2 = 3, Legs = 4, Shoe = 5, Hat = 6, Extra = 7, Parts = 8;
        public readonly Kind Kind;
        public readonly byte[] Ink;

        public Look(Kind kind, params byte[] ink) { Kind = kind; Ink = ink; }
        Look But(int part, byte ink) { var c = (byte[])Ink.Clone(); c[part] = ink; return new Look(Kind, c); }
        Look As(Kind kind) => new Look(kind, (byte[])Ink.Clone());

        public bool Same(Look o)
        {
            if (Kind != o.Kind) return false;
            for (int i = 0; i < Parts; i++) if (Ink[i] != o.Ink[i]) return false;
            return true;
        }

        /// <summary>Those who are looked for, one of them each game: skin, hair, top, its stripes, legs, shoes, hat, and what they carry.</summary>
        public static readonly Look[] Wanted =
        {
            new Look(Kind.Bucket, Hue.Skin1, Hue.Umber, Hue.Yellow, Hue.Blue1, Hue.Rust, Hue.White, Hue.Yellow, Hue.Scarlet),
            new Look(Kind.Beanie, Hue.Skin1, Hue.Brown, Hue.Scarlet, Hue.White, Hue.Blue1, Hue.Umber, Hue.Scarlet, Hue.White),
            new Look(Kind.Straw, Hue.Skin2, Hue.Dark, Hue.Pink1, Hue.White, Hue.Teal1, Hue.White, Hue.Gold, Hue.Scarlet),
            new Look(Kind.Cap, Hue.Brown, Hue.Dark, Hue.Green1, Hue.Yellow, Hue.Blue0, Hue.White, Hue.Orange, Hue.Yellow),
            new Look(Kind.Hood, Hue.Skin0, Hue.Orange, Hue.Violet2, Hue.Yellow, Hue.Dark, Hue.Scarlet, Hue.Violet2, Hue.Lime),
            new Look(Kind.Afro, Hue.Rust, Hue.Pink0, Hue.Yellow, Hue.White, Hue.Blue1, Hue.White, Hue.Scarlet, Hue.Scarlet),
        };

        /// <summary>People who look nearly like them.</summary>
        public Look[] Nearly()
        {
            byte Not(int part, byte one, byte other) => Ink[part] == one ? other : one;
            return new[]
            {
                But(Top, Not(Top, Hue.White, Hue.Red)), But(Top2, Not(Top2, Hue.Red, Hue.Green0)), But(Hat, Not(Hat, Hue.White, Hue.Blue1)), But(Legs, Not(Legs, Hue.Navy, Hue.Rust)).But(Extra, Not(Extra, Hue.Green0, Hue.Scarlet)),
                But(Hair, Not(Hair, Hue.Gold, Hue.Umber)).But(Top, Not(Top, Hue.Stone, Hue.Sand)),
                As(Kind.Striped), As(Kind == Kind.Cap ? Kind.Beanie : Kind.Cap), As(Kind == Kind.Beanie ? Kind.Bucket : Kind.Beanie).But(Extra, Hue.Yellow), As(Kind == Kind.Hood ? Kind.Bucket : Kind.Hood), As(Kind.Short),
            };
        }

        // ---------------------------------------------------------------- somebody at random

        /// <summary>How many there are of each kind, next to the others.</summary>
        static readonly int[] often = { 16, 11, 13, 8, 6, 6, 5, 8, 6, 3, 6, 5, 5, 6, 4, 4, 5, 4, 3, 5, 3, 3, 3, 4 };

        static readonly byte[]
            skins = { Hue.Skin0, Hue.Skin1, Hue.Skin1, Hue.Skin2, Hue.Skin2, Hue.Skin3, Hue.Rust, Hue.Brown },
            hairs = { Hue.Dark, Hue.Dark, Hue.Umber, Hue.Brown, Hue.Rust, Hue.Tan, Hue.Gold, Hue.Stone, Hue.Umber, Hue.Black, Hue.Orange, Hue.Pink0 },
            cloth = { Hue.Red, Hue.Wine, Hue.Grey1, Hue.Grey2, Hue.Dark, Hue.Slate2, Hue.Slate3, Hue.Navy, Hue.Brown, Hue.Rust, Hue.Tan, Hue.Leather, Hue.Silver, Hue.White, Hue.Violet1, Hue.Green0, Hue.Blue1, Hue.Teal1, Hue.Stone, Hue.Scarlet, Hue.Violet0, Hue.Pine, Hue.Sand, Hue.Steel, Hue.Maroon },
            down = { Hue.Dark, Hue.Grey1, Hue.Navy, Hue.Slate2, Hue.Brown, Hue.Umber, Hue.Blue0, Hue.Grey2, Hue.Maroon, Hue.Stone },
            shoes = { Hue.Dark, Hue.Brown, Hue.White, Hue.Grey1, Hue.Umber },
            loud = { Hue.Scarlet, Hue.Violet2, Hue.Blue2, Hue.Green1, Hue.Amber, Hue.White, Hue.Pink1, Hue.Teal2, Hue.Red, Hue.Violet1, Hue.Gold, Hue.Blue1 };

        public static Look Any(Dice dice)
        {
            byte Pick(byte[] from) => from[dice.Next(from.Length)];
            int all = 0, kind = 0;
            foreach (int n in often) all += n;
            for (int n = dice.Next(all); n >= often[kind]; kind++) n -= often[kind];
            var c = new[] { Pick(skins), Pick(hairs), Pick(cloth), Pick(cloth), Pick(down), Pick(shoes), Pick(loud), Pick(loud) };
            void Set(int part, params byte[] from) => c[part] = Pick(from);
            switch ((Kind)kind)
            {
                case Kind.Mushroom: Set(Hat, Hue.Scarlet, Hue.Red, Hue.Scarlet, Hue.Violet1, Hue.Green1); break;
                case Kind.Knight: Set(Top, Hue.Steel, Hue.Slate3, Hue.Silver, Hue.Grey2); c[Legs] = Hue.Slate2; break;
                case Kind.Robot: Set(Top, Hue.Tan, Hue.Silver, Hue.Steel); c[Hat] = c[Top]; Set(Extra, Hue.Sky, Hue.Lime2, Hue.Coral); break;
                case Kind.Straw: Set(Hat, Hue.Gold, Hue.Butter, Hue.Tan); break;
                case Kind.Pirate: Set(Hat, Hue.Dark, Hue.Black, Hue.Wine); Set(Top, Hue.Wine, Hue.Blue0, Hue.Dark); c[Top2] = Hue.White; break;
                case Kind.Viking: c[Hat] = Hue.Steel; Set(Hair, Hue.Orange, Hue.Gold, Hue.Rust); Set(Extra, Hue.Brown, Hue.Umber); break;
                case Kind.Astronaut: c[Top] = Hue.White; c[Legs] = Hue.Silver; c[Shoe] = c[Top2] = c[Extra] = Hue.Steel; Set(Hat, Hue.Amber, Hue.Teal1); break;
                case Kind.Crown: c[Hat] = Hue.Yellow; Set(Top, Hue.Violet1, Hue.Red, Hue.Blue1); Set(Extra, Hue.Red, Hue.Violet0); break;
                case Kind.Pumpkin: c[Hat] = Hue.Orange; c[Extra] = Hue.Green0; Set(Top, Hue.Dark, Hue.Violet0, Hue.Pine); break;
                case Kind.Alien: Set(Skin, Hue.Lime, Hue.Lime2, Hue.Green1); Set(Top, Hue.Violet1, Hue.Steel, Hue.Silver); break;
                case Kind.Wizard: Set(Top, Hue.Blue1, Hue.Violet1, Hue.Blue0, Hue.Violet0, Hue.Pine); c[Hat] = c[Top]; Set(Hair, Hue.Silver, Hue.White, Hue.Steel); c[Extra] = c[Top2] = Hue.Yellow; break;
                case Kind.Fairy: Set(Extra, Hue.Silver, Hue.Ice, Hue.Pink2, Hue.White); Set(Top, Hue.Pink1, Hue.White, Hue.Lime, Hue.Violet2); break;
                case Kind.Bucket: Set(Hat, Hue.Stone, Hue.Pine, Hue.Red, Hue.Sand, Hue.Yellow, Hue.White); Set(Top, Hue.White, Hue.Red, Hue.Green0, Hue.Violet1, Hue.Sand); Set(Top2, Hue.Red, Hue.Dark, Hue.White, Hue.Violet0); break;
            }
            return new Look((Kind)kind, c);
        }
    }
}
