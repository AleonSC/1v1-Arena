using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Den.Sim
{
    /// <summary>What can be changed about a guest, in the order it's saved: only ever add at the end. The wardrobe has an order of its own, Locker.Shown. Entrance is how they come on before a match: its items are those of the enum with that name.</summary>
    public enum Wear { Hat, Face, Hair, Dye, Top, Legs, Shoes, Back, Pad, Skin, Entrance, Neck, Wrist }

    /// <summary>What has to be done to get something. Win: rounds won of one mini-game. Trust: handoffs where both cases were full. Buy: it's in the mail-order catalogue, see Shop.cs.</summary>
    public enum Need { Free, Rounds, Matches, Played, Streak, Games, Hard, Online, Win, Trust, Buy }

    /// <summary>Something to wear. Model: which one of Art/Den/kid.py's, wear.py's or trinkets.py's; Paint and Trim: its colours (a dye with one only takes at the tips: that's the colour of the roots); Cloth: its pattern; Print: what's on the chest, from 1.</summary>
    public sealed class Item
    {
        public string Name, Model, Cloth, Game;
        public uint Paint, Trim;
        public int Print, Count;
        public Need Need;
        /// <summary>It lights up.</summary>
        public bool Bright;
        /// <summary>A controller's cord: how many loops of it are left over to lie about on the floor, and its colour.</summary>
        public int Loops;
        public uint Cord = 0x1A1A1C;
        /// <summary>In the catalogue: what it costs in cents, how many weeks it takes to come, and what it says there.</summary>
        public int Price, Weeks;
        public string Blurb;
    }

    /// <summary>What somebody has on: an item for every kind of Wear.</summary>
    public struct Outfit
    {
        public const int Parts = 13, Floats = (Parts + 2) / 3;
        long low, high;  // eight to each

        public int this[Wear w]
        {
            get => (int)(((int)w < 8 ? low : high) >> ((int)w % 8 * 8) & 0xFF);
            set
            {
                int s = (int)w % 8 * 8;
                if ((int)w < 8) low = low & ~(0xFFL << s) | (long)(value & 0xFF) << s;
                else high = high & ~(0xFFL << s) | (long)(value & 0xFF) << s;
            }
        }

        /// <summary>How they come on before a match.</summary>
        public Entrance Comes => (Entrance)this[Wear.Entrance];

        public bool Same(in Outfit o) => low == o.low && high == o.high;

        /// <summary>Three to a float, which holds that many exactly.</summary>
        public void Write(List<float> to)
        {
            for (int i = 0; i < Floats; i++)
            {
                int v = 0;
                for (int k = 0; k < 3; k++) if (i * 3 + k < Parts) v |= this[(Wear)(i * 3 + k)] << k * 8;
                to.Add(v);
            }
        }

        public static Outfit Read(float[] from, ref int at)
        {
            var o = new Outfit();
            for (int i = 0; i < Floats; i++)
            {
                int v = (int)from[at++];
                for (int k = 0; k < 3; k++) if (i * 3 + k < Parts) o[(Wear)(i * 3 + k)] = v >> k * 8 & 0xFF;
            }
            return o.Proper();
        }

        /// <summary>The same, less anything that doesn't exist: another version of the game may know more.</summary>
        public Outfit Proper()
        {
            var o = this;
            for (int i = 0; i < Parts; i++) if (o[(Wear)i] >= Locker.All((Wear)i).Length) o[(Wear)i] = 0;
            return o;
        }

        public override string ToString()
        {
            var s = new string[Parts];
            for (int i = 0; i < Parts; i++) s[i] = this[(Wear)i].ToString(CultureInfo.InvariantCulture);
            return string.Join(",", s);
        }

        public static Outfit Parse(string text, Outfit fallback)
        {
            var p = (text ?? "").Split(',');
            // From when nobody could pick an entrance yet, or wear anything round their neck and wrists.
            if (p.Length != Parts && p.Length != (int)Wear.Neck && p.Length != (int)Wear.Entrance) return fallback;
            var o = new Outfit();
            for (int i = 0; i < p.Length; i++)
            {
                if (!int.TryParse(p[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) || v < 0 || v > 255) return fallback;
                o[(Wear)i] = v;
            }
            return o.Proper();
        }
    }

    /// <summary>What a player has done so far, over all matches.</summary>
    public sealed class Record
    {
        public int Rounds, Matches, Played, Streak, BestStreak, Hard, Online, Trusts;
        const string Trusted = "~trust", Own = "~own:"; // saved like a mini-game, with a name that none can have
        /// <summary>Chess, with turns or without, which has moved from the TV to the table in the nook. It's still saved by its old name, so that nobody loses what they've won with it.</summary>
        public const string Chess = "SpeedChess";
        /// <summary>What has come out of the catalogue, by name.</summary>
        public readonly HashSet<string> Bought = new HashSet<string>();
        /// <summary>Rounds won of each mini-game, by its type's name.</summary>
        public readonly Dictionary<string, int> Wins = new Dictionary<string, int>();

        public void Round(string game, bool won)
        {
            if (!won) { Streak = 0; return; }
            Rounds++;
            if (++Streak > BestStreak) BestStreak = Streak;
            Wins.TryGetValue(game, out int n);
            Wins[game] = n + 1;
        }

        /// <summary>A win at the table in the nook. It's not a round: it says nothing about how they do at the TV.</summary>
        public void Table(string game)
        {
            Wins.TryGetValue(game, out int n);
            Wins[game] = n + 1;
        }

        public void Match(bool won, bool hardBot, bool online)
        {
            Played++;
            if (!won) return;
            Matches++;
            if (hardBot) Hard++;
            if (online) Online++;
        }

        public int Of(Need need, string game = null)
        {
            switch (need)
            {
                case Need.Rounds: return Rounds;
                case Need.Matches: return Matches;
                case Need.Played: return Played;
                case Need.Streak: return BestStreak;
                case Need.Games: return Wins.Count;
                case Need.Hard: return Hard;
                case Need.Online: return Online;
                case Need.Trust: return Trusts;
                case Need.Win: return game != null && Wins.TryGetValue(game, out int n) ? n : 0;
                case Need.Buy: return 0;
                default: return int.MaxValue;
            }
        }

        public bool Has(Item i) => i.Need == Need.Free || (i.Need == Need.Buy ? Bought.Contains(i.Name) : Of(i.Need, i.Game) >= i.Count);

        public string Save()
        {
            var s = new StringBuilder("1");
            foreach (int v in new[] { Rounds, Matches, Played, Streak, BestStreak, Hard, Online }) s.Append('|').Append(v.ToString(CultureInfo.InvariantCulture));
            foreach (var w in Wins) s.Append('|').Append(w.Key).Append('=').Append(w.Value.ToString(CultureInfo.InvariantCulture));
            if (Trusts > 0) s.Append('|').Append(Trusted).Append('=').Append(Trusts.ToString(CultureInfo.InvariantCulture));
            foreach (string name in Bought) s.Append('|').Append(Own).Append(name).Append("=1");
            return s.ToString();
        }

        public static Record Load(string text)
        {
            var r = new Record();
            var p = (text ?? "").Split('|');
            if (p.Length < 8 || p[0] != "1") return r;
            int N(string v) => int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n > 0 ? n : 0;
            r.Rounds = N(p[1]); r.Matches = N(p[2]); r.Played = N(p[3]); r.Streak = N(p[4]); r.BestStreak = N(p[5]); r.Hard = N(p[6]); r.Online = N(p[7]);
            for (int i = 8; i < p.Length; i++)
            {
                int cut = p[i].IndexOf('=');
                if (cut <= 0 || !(N(p[i].Substring(cut + 1)) is int n) || n <= 0) continue;
                string of = p[i].Substring(0, cut);
                if (of == Trusted) r.Trusts = n; else if (of.StartsWith(Own, StringComparison.Ordinal)) r.Bought.Add(of.Substring(Own.Length)); else r.Wins[of] = n;
            }
            return r;
        }
    }

    /// <summary>Everything there is to wear, and what each thing takes. Only ever add at the end of a list: outfits are saved by number.</summary>
    public static class Locker
    {
        static Item I(string name, string model, uint paint = 0xFFFFFF, uint trim = 0xFFFFFF, string cloth = null, int print = 0, Need need = Need.Free, int count = 1, string game = null, bool bright = false) =>
            new Item { Name = name, Model = model, Paint = paint, Trim = trim, Cloth = cloth, Print = print, Need = need, Count = count, Game = game, Bright = bright };

        static Item Long(Item i, int loops, uint cord) { i.Loops = loops; i.Cord = cord; return i; }

        /// <summary>Out of the catalogue: cents, weeks in the mail, and what it says about it.</summary>
        static Item Buy(int price, int weeks, string blurb, Item i) { i.Need = Need.Buy; i.Price = price; i.Weeks = weeks; i.Blurb = blurb; return i; }

        static readonly Item[][] items =
        {
            new[] // Hat
            {
                I("Nothing", null), I("Backwards Cap", "Cap", 0xC0392F, 0xF2EEE4), I("Beanie", "Beanie", 0x2F6B4F, 0xF0B429), I("Party Hat", "PartyHat", need: Need.Played), I("Headphones", "Headphones", 0xE4528F, need: Need.Rounds, count: 3),
                I("Bucket Hat", "Bucket", 0x3D6FB4, 0xE8DFC8, need: Need.Matches), I("Cat Ears", "CatEars", need: Need.Games, count: 3), I("Propeller Beanie", "Propeller", 0xF0B429, 0xC0392F, need: Need.Games, count: 8),
                I("Chef's Hat", "ChefHat", need: Need.Win, game: "DumpsterDive"), I("Space Helmet", "SpaceHelmet", need: Need.Win, game: "DeadAir"), I("Pirate Hat", "PirateHat", need: Need.Win, game: "Broadside"),
                I("Wizard Hat", "WizardHat", need: Need.Win, game: "WizardDuel"), I("Viking Helmet", "Viking", need: Need.Win, game: "CastleSiege"), I("Top Hat", "TopHat", need: Need.Win, game: "Masquerade"),
                I("Bunny Ears", "BunnyEars", need: Need.Win, game: "AceHigh"), I("Halo", "Halo", need: Need.Streak, count: 5), I("Crown", "Crown", need: Need.Win, count: 3, game: "CrownClimb"),
                I("Fedora", "Fedora", 0x4A4038, 0x1E1A1C, need: Need.Trust),
                Buy(1295, 3, "Yee, and we cannot stress this enough, haw.", I("Cowboy Hat", "Cowboy", 0x8A5A34, 0x3A2418)), Buy(495, 2, "Goes in one ear and out the other. Completely painless!", I("Arrow Through the Head", "Arrow")),
                // Masks: a whole head each, over whatever hair, face and brows they have. See Mask.cs.
                I("Paper Bag", "MaskBag"), I("Jack-o'-Lantern", "MaskPumpkin", need: Need.Win, game: "UntilSunrise"), I("Rubber Horse", "MaskHorse", need: Need.Win, game: "ClaimJumpers"),
                I("Shark", "MaskShark", need: Need.Win, count: 3, game: "Broadside"), I("TV Head", "MaskTelly", need: Need.Win, game: "DropQuiz"), I("Gorilla", "MaskGorilla", need: Need.Win, count: 3, game: "DumpsterDive"),
                I("Frog", "MaskFrog", need: Need.Win, game: "TheFloorIsLava"), I("Rubber Duck", "MaskDuck", need: Need.Win, game: "MixedSignals"), I("Luchador", "MaskLuchador", need: Need.Win, game: "SumoRing"),
                I("Disco Ball", "MaskDisco", need: Need.Win, game: "Redline"), I("Alien", "MaskAlien", need: Need.Win, game: "Taken"), I("Cheeseburger", "MaskBurger", need: Need.Win, game: "ExpressLane"),
            },
            new[] // Face
            {
                I("Nothing", null), I("Round Glasses", "Glasses", 0x26262A), I("3D Glasses", "Glasses3D", need: Need.Rounds, count: 2), I("Red Nose", "Nose", 0xD8352A, need: Need.Played, count: 5), I("Shades", "Shades", 0x141416, need: Need.Matches, count: 3),
                I("Monocle", "Monocle", need: Need.Win, game: Record.Chess), I("Mustache", "Mustache", need: Need.Win, game: "Heist"), I("Spy Shades", "Shades", 0xC79A3A, need: Need.Trust, count: 3),
                Buy(295, 2, "See bones! See through walls! (Does not do either.)", I("X-Ray Specs", "XRay")), Buy(395, 2, "The eyes really roll. So will your mom's.", I("Googly Glasses", "Googly", 0x26262A)),
            },
            new[] // Hair
            {
                I("Bowl Cut", "Bowl"), I("Curtains", "Curtains"), I("Spikes", "Spikes"), I("Ponytail", "Ponytail"), I("Long", "Long"), I("Afro", "Afro"), I("Buzz Cut", "Buzz"), I("Space Buns", "Buns"), I("Hi-Top", "HiTop"),
                I("Balding", "Balding"), I("Mullet", "Mullet"), I("Curls", "Curls"), I("Butterfly Updo", "Updo"), I("Spiky Knots", "Knots"), I("Butterfly Clips", "Clips"), I("Side Part", "Swoop"), I("Gelled Spikes", "Gelled"),
            },
            new[] // Dye
            {
                I("Brown", null, 0x5A3820), I("Black", null, 0x1E1A1C), I("Blond", null, 0xD9A84E), I("Ginger", null, 0xB4521E), I("Dark Brown", null, 0x35211A), I("Frosted Tips", null, 0xF4DA84, 0x3E2A1C, need: Need.Rounds, count: 4),
                I("Electric Blue", null, 0x2A6FE0, need: Need.Rounds, count: 8), I("Hot Pink", null, 0xE8459A, need: Need.Rounds, count: 14), I("Slime Green", null, 0x62C22E, need: Need.Rounds, count: 25),
                Buy(350, 2, "One tub. One bath towel, ruined forever.", I("Grape Hair Goo", null, 0x6A2FA8)), Buy(350, 2, "Smells like cherry. Do not eat the cherry.", I("Cherry Hair Goo", null, 0xB0182E)),
            },
            new[] // Top
            {
                I("Red Tee", "Tee", 0xC23A30, 0xF2EEE4), I("Striped Tee", "Tee", 0xF0B429, 0x2C4A7C, "Stripes"), I("Teal Tee", "Tee", 0x1F8A86, 0xF2EEE4), I("Grey Hoodie", "Hoodie", 0x8E9098, 0xF2EEE4), I("Flannel Shirt", "Jacket", 0xFFFFFF, 0xE8DFC8, "Plaid"),
                I("Smiley Tee", "Tee", 0x26262A, 0x26262A, null, 1, Need.Rounds), I("Arena Tee", "Tee", 0xF2EEE4, 0xC23A30, null, 2, Need.Matches), I("Denim Jacket", "Jacket", 0x5E83B4, 0xC23A30, "Denim", 0, Need.Matches, 2),
                I("Jazz Windbreaker", "Jacket", 0xFFFFFF, 0x6A3FA0, "Jazz", 0, Need.Rounds, 8), I("Slime Hoodie", "Hoodie", 0x74C63A, 0x26262A, null, 3, Need.Win, 1, "ZombieSurvival"), I("Alien Tee", "Tee", 0x3B2A66, 0x3B2A66, null, 4, Need.Win, 2, "DeadAir"),
                I("Varsity Jacket", "Jacket", 0x24498C, 0xF0B429, "Varsity", 5, Need.Matches, 5), I("Dial-Up Tee", "Tee", 0x2C6FB0, 0xF2EEE4, null, 6, Need.Online), I("Champion Hoodie", "Hoodie", 0x1E1E22, 0xE0A82E, null, 7, Need.Hard),
                I("Solid Gold", "Jacket", 0xE2B03A, 0xF7E6A8, "Shiny", 0, Need.Matches, 15), I("Best Friends Tee", "Tee", 0xF6C6D8, 0xE4528F, null, 8, Need.Trust, 2), I("Detective Jacket", "Jacket", 0xB99A68, 0x7A5C38, null, 0, Need.Trust, 5),
                Buy(995, 3, "No two alike. You get whichever is on top.", I("Tie-Dye Tee", "Tee", 0xFFFFFF, 0xF2EEE4, "TieDye")), Buy(1495, 3, "Grandma-approved. That's the warning.", I("Ugly Sweater", "Hoodie", 0xFFFFFF, 0x9E2A2A, "Knit")),
                Buy(2950, 4, "Makes you 0% faster and 100% louder.", I("Pit Crew Jacket", "Jacket", 0xF2EEE4, 0x1E1E22, "Checker")), Buy(1695, 3, "Nobody will ever find you in the laundry pile.", I("Camo Hoodie", "Hoodie", 0xFFFFFF, 0x2E3420, "Camo")),
                Buy(2250, 4, "So shiny you can check your hair in it.", I("Satin Jacket", "Jacket", 0xE4528F, 0x1FB8A8, "Shiny")), Buy(3495, 5, "No leopards were even asked.", I("Fake Fur Coat", "Jacket", 0xFFFFFF, 0x2A1A12, "Leopard")),
            },
            new[] // Legs
            {
                I("Blue Jeans", "Long", 0x44699E, 0x44699E, "Denim"), I("Black Jeans", "Long", 0x2B2C33, 0x2B2C33, "Denim"), I("Cargo Shorts", "Short", 0xA98F62, 0xA98F62), I("Track Pants", "Long", 0x22262F, 0xF2EEE4), I("Jean Shorts", "Short", 0x6F97C9, 0x6F97C9, "Denim"),
                I("Acid Wash", "Long", 0xB9CFE4, 0xB9CFE4, "Denim", 0, Need.Games, 5), I("Jazz Pants", "Long", 0xFFFFFF, 0x6A3FA0, "Jazz", 0, Need.Rounds, 10), I("Gold Pants", "Long", 0xE2B03A, 0xF7E6A8, "Shiny", 0, Need.Matches, 20),
                Buy(2000, 3, "Our best seller! Room for you and a friend in each leg.", I("Wide-Leg Jeans", "Wide", 0x3C5A8C, 0x3C5A8C, "Denim")), Buy(995, 3, "For bed. For breakfast. For the bus, if you're brave.", I("Pajama Pants", "Long", 0xB4302C, 0x22262F, "Tartan")),
                Buy(2495, 4, "Go swish. Do not use as a parachute.", I("Parachute Pants", "Wide", 0x6A3FA0, 0xF0B429, "Shiny")), Buy(1595, 3, "Your legs? Gone. Vanished. Where are they?", I("Camo Pants", "Long", 0xFFFFFF, 0x2E3420, "Camo")),
                Buy(1395, 3, "Fierce from the waist down.", I("Leopard Pants", "Long", 0xFFFFFF, 0x2A1A12, "Leopard")), Buy(895, 3, "Groovy to the knee.", I("Tie-Dye Shorts", "Short", 0xFFFFFF, 0xF2EEE4, "TieDye")),
            },
            new[] // Shoes
            {
                I("White Kicks", "Shoe", 0xF2EEE4, 0x2C4A7C), I("Red High-Tops", "Shoe", 0xC23A30, 0xF2EEE4), I("Black Skates", "Shoe", 0x26262A, 0xF2EEE4), I("Neon Runners", "Shoe", 0x1FB8A8, 0xE4528F, need: Need.Games, count: 4),
                I("Light-Ups", "Shoe", 0xF2EEE4, 0xFF3A2A, need: Need.Rounds, count: 15, bright: true), I("Gold Kicks", "Shoe", 0xE2B03A, 0xF7E6A8, "Shiny", need: Need.Streak, count: 8),
                Buy(1600, 3, "Radical! Tubular! Other words!", I("Checkerboard Slip-Ons", "Shoe", 0xF2EEE4, 0x1E1E22, "Slips")), Buy(2495, 4, "Seen from space. Heard from the kitchen.", I("Pink Light-Ups", "Shoe", 0xFF7FB8, 0x46E0FF, bright: true)),
            },
            new[] // Back
            {
                I("Nothing", null), I("Backpack", "Backpack", 0x6A3FA0, 0xF0B429, need: Need.Played, count: 3), I("Cape", "Cape", 0xC0392F, need: Need.Matches, count: 4), I("Skateboard", "Board", need: Need.Win, game: "ApexRush"),
                I("Guitar", "Axe", need: Need.Rounds, count: 12), I("Wings", "Wings", need: Need.Win, game: "AirHockey"), I("Teddy", "Cub", need: Need.Games, count: 12),
                I("Briefcase", "Briefcase", 0x5A3420, 0xD8A83C, need: Need.Trust, count: 4),
                Buy(4500, 5, "Real* rocket pack!   *not a real rocket pack", I("Rocket Pack", "Rocket", 0xC8CCD2, 0xD8352A)), Buy(1595, 3, "Invite it in. It has to be invited.", I("Vampire Cape", "Cape", 0x1E1A22)),
                Buy(1895, 3, "Now with a pocket for your other pocket.", I("Neon Backpack", "Backpack", 0xFF4FC0, 0xC8F03A)),
            },
            new[] // Pad
            {
                I("Grey", "Pad", 0xB9B6AE, 0x5C3FA0), I("Black", "Pad", 0x242428, 0xC0392F), I("Red", "Pad", 0xC23A30, 0xF2EEE4), I("Clear Purple", "Pad", 0x7A4FD0, 0xB9A8F0, need: Need.Rounds, count: 5), I("Slime", "Pad", 0x7CD13A, 0x26262A, need: Need.Rounds, count: 10),
                I("Gold", "Pad", 0xE2B03A, 0xC0392F, "Shiny", need: Need.Matches, count: 10), I("Glowstick", "Pad", 0x34F0C0, 0xFF4FC0, need: Need.Online, count: 3, bright: true),
                Long(I("Extension Cord", "Pad", 0x2B2C33, 0xE8792A, need: Need.Played, count: 2), 4, 0xE8691A), Long(I("The Fifty-Footer", "Pad", 0xD9CFB4, 0x8A5A34, need: Need.Rounds, count: 18), 9, 0xD9CFB4),
                Long(I("From Next Door", "Pad", 0x2F6B4F, 0xF0B429, need: Need.Matches, count: 7), 16, 0x3FBF5A), I("Pinky Promise", "Pad", 0xFF7FB8, 0xFFE27A, need: Need.Trust, count: 6, bright: true),
                Buy(1995, 3, "Moo. Fits all consoles in this room.", I("Cow Controller", "Pad", 0xF6F2EA, 0x1E1A1C, "Cow")),
            },
            new[] // Skin
            {
                I("1", null, 0xF3CDB0), I("2", null, 0xE2AE86), I("3", null, 0xC68B5E), I("4", null, 0xA06A42), I("5", null, 0x7A4C2E), I("6", null, 0x54331F),
            },
            new[] // Entrance
            {
                I("Classic", null), I("Superhero", null), I("Moonwalk", null), I("Kickflip", null), I("Power Up", null), I("Ninja", null), I("Rock Star", null),
            },
            new[] // Neck
            {
                I("Nothing", null), I("Puka Shells", "Puka"), I("Yin-Yang Cord", "YinYang"), I("Dog Tags", "DogTags", need: Need.Rounds, count: 6), I("Whistle", "Whistle", 0xC0392F, need: Need.Win, game: "KickTheCan"),
                I("Shark Tooth", "Tooth", need: Need.Games, count: 7), I("Bow Tie", "BowTie", 0xC0392F, 0xF2EEE4, need: Need.Win, count: 3, game: "Masquerade"), I("First Place Medal", "Medal", need: Need.Matches, count: 6),
                I("Dollar Chain", "Dollar", need: Need.Win, count: 3, game: "Heist"), I("Bandana", "Bandana", 0xB4302C, 0xF2EEE4, need: Need.Win, game: "Getaway"), I("Half a Heart", "Heart", need: Need.Trust, count: 7),
                Buy(195, 2, "Tastes like summer, string and neck.", I("Candy Necklace", "Candy")), Buy(2495, 4, "Always right! Twice a day!", I("Giant Clock", "Clock", 0xC23A30)),
                Buy(695, 2, "Aloha from our warehouse in Ohio.", I("Flower Lei", "Lei")),
            },
            new[] // Wrist
            {
                I("Nothing", null), I("Digital Watch", "Digital"), I("Friendship Bracelet", "Friendship"), I("Sweatbands", "Sweatband", 0xF2EEE4, 0xC0392F, need: Need.Played, count: 4), I("Slap Bracelet", "Slap", need: Need.Rounds, count: 9),
                I("Pop Watch", "Pop", need: Need.Games, count: 6), I("Gold Watch", "Gold", need: Need.Matches, count: 8), I("Spiked Cuff", "Spikes", need: Need.Win, game: "FleshWound"), I("Glow Bracelets", "Glow", need: Need.Online, count: 2),
                Buy(1995, 3, "Math class will never see it coming.", I("Calculator Watch", "Calculator")), Buy(295, 2, "Seven of them! Stretchy! Squeaky!", I("Jelly Bracelets", "Jelly")),
                Buy(3495, 5, "Laser not included. We asked.", I("Spy Watch", "Spy")),
            },
        };

        public static Item[] All(Wear w) => items[(int)w];
        public static Item Of(in Outfit o, Wear w)
        {
            var all = items[(int)w];
            int i = o[w];
            return all[i < all.Length ? i : 0];
        }

        /// <summary>The next thing over in a list, round past its ends. owned: only what's theirs counts. Where they are if there's nothing else.</summary>
        public static int Step(Wear w, int from, int way, Record of, bool owned)
        {
            var all = items[(int)w];
            for (int i = 1; i <= all.Length; i++)
            {
                int at = ((from + way * i) % all.Length + all.Length) % all.Length;
                if (!owned || of.Has(all[at])) return at;
            }
            return from;
        }

        public static readonly string[] Titles = { "Hat", "Face", "Hair", "Hair colour", "Top", "Legs", "Shoes", "Back", "Controller", "Skin", "VS entrance", "Neck", "Wrist" };

        /// <summary>The order in which the wardrobe has them: from their head down.</summary>
        public static readonly Wear[] Shown = { Wear.Hat, Wear.Face, Wear.Hair, Wear.Dye, Wear.Neck, Wear.Top, Wear.Wrist, Wear.Legs, Wear.Shoes, Wear.Back, Wear.Pad, Wear.Skin, Wear.Entrance };

        /// <summary>What a player wears before they've ever changed.</summary>
        public static Outfit First(int player)
        {
            var o = new Outfit();
            if (player == 0) { o[Wear.Hat] = 1; o[Wear.Dye] = 0; o[Wear.Top] = 1; o[Wear.Skin] = 1; }
            else if (player == 2) { o[Wear.Hair] = 1; o[Wear.Dye] = 2; o[Wear.Top] = 3; o[Wear.Legs] = 1; o[Wear.Skin] = 4; }
            else if (player == 3) { o[Wear.Hair] = 2; o[Wear.Dye] = 1; o[Wear.Top] = 4; o[Wear.Legs] = 2; o[Wear.Shoes] = 1; o[Wear.Skin] = 0; }
            else { o[Wear.Hair] = 3; o[Wear.Dye] = 4; o[Wear.Top] = 2; o[Wear.Legs] = 4; o[Wear.Shoes] = 1; o[Wear.Pad] = 1; o[Wear.Skin] = 3; }
            return o;
        }

        /// <summary>The bot next door: the harder it plays, the more it has won already.</summary>
        public static Outfit Bot(int skill, int seed)
        {
            var o = new Outfit();
            uint r = (uint)seed * 2654435761u + 77u;
            int Roll(int n) { r ^= r << 13; r ^= r >> 17; r ^= r << 5; return (int)(r % (uint)n); }
            o[Wear.Skin] = Roll(6); o[Wear.Hair] = Roll(9); o[Wear.Dye] = Roll(skill >= 1 ? 7 : 5);
            o[Wear.Top] = skill <= 0 ? Roll(5) : skill == 1 ? 5 + Roll(5) : 11 + Roll(4);
            o[Wear.Legs] = skill >= 2 ? 5 + Roll(3) : Roll(5);
            o[Wear.Shoes] = skill >= 2 ? 3 + Roll(3) : Roll(3);
            o[Wear.Hat] = skill <= 0 ? Roll(3) : skill == 1 ? 3 + Roll(5) : 9 + Roll(8);
            o[Wear.Face] = skill >= 2 ? 4 : Roll(3);
            o[Wear.Back] = skill >= 1 ? Roll(4) : 0;
            o[Wear.Pad] = skill >= 2 ? 5 : 1 + Roll(2);
            o[Wear.Entrance] = Roll(Entrances.Count);
            o[Wear.Neck] = skill <= 0 ? Roll(3) : skill == 1 ? 1 + Roll(5) : 6 + Roll(4);
            o[Wear.Wrist] = skill <= 0 ? Roll(3) : skill == 1 ? 1 + Roll(5) : 6 + Roll(3);
            return o;
        }

        /// <summary>What's still to do for an item, in words. game: how to say a mini-game's name.</summary>
        public static string Ask(Item i, Func<string, string> game)
        {
            string s = i.Count == 1 ? "" : "s";
            switch (i.Need)
            {
                case Need.Rounds: return i.Count == 1 ? "Win a round" : $"Win {i.Count} rounds";
                case Need.Matches: return i.Count == 1 ? "Win a match" : $"Win {i.Count} matches";
                case Need.Played: return i.Count == 1 ? "Play a match" : $"Play {i.Count} matches";
                case Need.Streak: return $"Win {i.Count} rounds in a row";
                case Need.Games: return $"Win at {i.Count} different games";
                case Need.Hard: return i.Count == 1 ? "Beat the hard bot in a match" : $"Beat the hard bot {i.Count} times";
                case Need.Online: return i.Count == 1 ? "Win a match online" : $"Win {i.Count} matches online";
                case Need.Trust: return i.Count == 1 ? "Both hand over a full case" : $"Both hand over a full case, {i.Count} times";
                case Need.Win: return i.Count == 1 ? $"Win a round of {game(i.Game)}" : $"Win {i.Count} round{s} of {game(i.Game)}";
                case Need.Buy: return $"{Catalogue.Money(i.Price)} in the catalogue";
                default: return "";
            }
        }

        /// <summary>Everything that a player can wear now but couldn't when `had` was made.</summary>
        public static List<(Wear, int)> New(Record had, Record has)
        {
            var list = new List<(Wear, int)>();
            for (int w = 0; w < items.Length; w++)
                for (int i = 0; i < items[w].Length; i++)
                    if (has.Has(items[w][i]) && !had.Has(items[w][i])) list.Add(((Wear)w, i));
            return list;
        }

        /// <summary>The cups on the shelf over the couch, left to right.</summary>
        public static readonly Item[] Cups =
        {
            I("First win", "Cup", 0xB9743C, need: Need.Matches), I("Five matches", "Cup", 0xC4C8CE, need: Need.Matches, count: 5), I("Ten matches", "Cup", 0xE8B33A, need: Need.Matches, count: 10), I("Five in a row", "Star", 0xE8B33A, need: Need.Streak, count: 5),
            I("Ten games mastered", "Star", 0xC4C8CE, need: Need.Games, count: 10), I("Hard bot beaten", "Cup", 0x4A8FE0, need: Need.Hard), I("Won online", "Star", 0x46D6A0, need: Need.Online), I("Fifty rounds", "Cup", 0xD050C8, need: Need.Rounds, count: 50),
        };
    }
}
