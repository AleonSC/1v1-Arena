using System;

namespace Belt.Sim
{
    /// <summary>What a label can say.</summary>
    [Flags]
    public enum Sign { None = 0, Kitchen = 1, Toys = 2, Clothes = 4, Tools = 8, Bathroom = 16, Food = 32, Music = 64, Sports = 128 }

    /// <summary>Something that comes along on the belt.</summary>
    public struct Thing
    {
        /// <summary>For Art/MixedSignals/things.py: the model has the same name.</summary>
        public string Model, Name;
        /// <summary>Every label it is right under. None: it's trash.</summary>
        public Sign Fits;
        /// <summary>It looks just like this one until it's turned over. -1: it doesn't look like anything else.</summary>
        public int LooksLike;
        public bool Trash => Fits == Sign.None;
    }

    /// <summary>
    /// Everything there is to sort. Where people could argue, every answer they'd argue for is right: a rubber duck is a toy, lives in the
    /// bathroom.
    /// </summary>
    public static class Things
    {
        public static readonly Thing[] All;
        /// <summary>The good ones come first, then what is plainly trash, then what only shows it underneath.</summary>
        public static readonly int Good, Plain;

        public const int Words = 8;
        static readonly string[] words = { "KITCHEN", "TOYS", "CLOTHES", "TOOLS", "BATHROOM", "FOOD", "MUSIC", "SPORTS" };
        public static string Word(int k) => words[k];
        public static Sign Of(int word) => (Sign)(1 << word);

        static Things()
        {
            const Sign K = Sign.Kitchen, T = Sign.Toys, C = Sign.Clothes, O = Sign.Tools, B = Sign.Bathroom, F = Sign.Food, M = Sign.Music, S = Sign.Sports;
            var good = new (string, string, Sign, string)[]
            {
                ("mug", "Mug", K, "Mug with no bottom"),
                ("pan", "Frying pan", K, "Pan with a hole"),
                ("teapot", "Teapot", K, "Teapot with a hole"),
                ("duck", "Rubber duck", T | B, "Duck with a hole"),
                ("car", "Toy car", T, null),
                ("board", "Skateboard", S | T, null),
                ("skate", "Roller skate", S | T | C, null),
                ("ball", "Ball", T | S, "Punctured ball"),
                ("banana", "Banana", F | K, null),
                ("apple", "Apple", F | K, "Apple with a tenant"),
                ("cheese", "Cheese", F | K, "Moldy cheese"),
                ("sock", "Sock", C, "Sock with a hole"),
                ("shirt", "T-shirt", C, null),
                ("hat", "Hat", C, "Hat with a hole"),
                ("boot", "Rain boot", C, "Leaky boot"),
                ("hammer", "Hammer", O, null),
                ("wrench", "Wrench", O, null),
                ("bucket", "Bucket", O | B, "Bucket with no bottom"),
                ("brush", "Toothbrush", B, null),
                ("soap", "Soap", B | K, "Hairy soap"),
                ("roll", "Toilet paper", B, null),
                ("drum", "Drum", M | T, "Torn drum"),
                ("ukulele", "Ukulele", M, null),
                ("whistle", "Whistle", S | M | T, null),
                ("pin", "Bowling pin", S | T, null),
                ("barrow", "Wheelbarrow", O, null),
            };
            var plain = new (string, string)[] { ("peel", "Banana peel"), ("core", "Apple core"), ("fish", "Fish bones"), ("paper", "Crumpled paper"), ("can", "Crushed can"), ("bulb", "Broken bulb") };
            int sly = 0;
            foreach (var g in good) if (g.Item4 != null) sly++;
            Good = good.Length; Plain = plain.Length;
            All = new Thing[Good + Plain + sly];
            for (int i = 0; i < Good; i++) All[i] = new Thing { Model = good[i].Item1, Name = good[i].Item2, Fits = good[i].Item3, LooksLike = -1 };
            for (int i = 0; i < Plain; i++) All[Good + i] = new Thing { Model = plain[i].Item1, Name = plain[i].Item2, LooksLike = -1 };
            int at = Good + Plain;
            for (int i = 0; i < Good; i++) if (good[i].Item4 != null) All[at++] = new Thing { Model = good[i].Item1 + "_bad", Name = good[i].Item4, LooksLike = i };
        }

        /// <summary>Whether it belongs in that slot, with this word on it.</summary>
        public static bool Right(int kind, int to, int word) => to == Place.Trash ? All[kind].Trash : (All[kind].Fits & Of(word)) != 0;

        /// <summary>What's wrong with it being there, in a word or two.</summary>
        public static string Why(int kind, int to, int word) => All[kind].Trash ? "that's trash" : to == Place.Trash ? "perfectly good" : "not " + words[word].ToLowerInvariant();
    }
}
