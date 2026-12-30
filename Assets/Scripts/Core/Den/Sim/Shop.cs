using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Den.Sim
{
    /// <summary>The mail-order catalogue on the kitchen table: which things are on which pages. What they cost is in Locker, for furniture in Furniture, and for food in Kitchen.</summary>
    public static class Catalogue
    {
        public const int Pages = 2, Rows = 3, PerSpread = Pages * Rows;

        /// <summary>Six to a spread, by name: three down the left page, then three down the right one. The pictures in Shop.png are in the same order, and those of the fifth spread in Bling.png. The furniture comes after that and the food last, since they have sheets of their own too: Furniture.png and Snacks.png.</summary>
        public static readonly (string Title, string[] Names)[] Spreads =
        {
            ("Pants! Pants! Pants!", new[] { "Wide-Leg Jeans", "Pajama Pants", "Parachute Pants", "Camo Pants", "Leopard Pants", "Tie-Dye Shorts" }),
            ("Tops they'll talk about", new[] { "Tie-Dye Tee", "Ugly Sweater", "Pit Crew Jacket", "Camo Hoodie", "Satin Jacket", "Fake Fur Coat" }),
            ("Head to toe", new[] { "X-Ray Specs", "Googly Glasses", "Arrow Through the Head", "Cowboy Hat", "Checkerboard Slip-Ons", "Pink Light-Ups" }),
            ("Amazing! Astounding!", new[] { "Rocket Pack", "Vampire Cape", "Cow Controller", "Grape Hair Goo", "Cherry Hair Goo", "Neon Backpack" }),
            ("Bling! Bling!", new[] { "Candy Necklace", "Giant Clock", "Flower Lei", "Calculator Watch", "Jelly Bracelets", "Spy Watch" }),
            ("A room of your own", Pieces(0)),
            ("Somewhere to put it all", Pieces(1)),
            ("Lights! Music! Neon!", Pieces(2)),
            ("Every kid's dream", Pieces(3)),
            ("Make some room!", Pieces(4)),
            ("Batteries not included", Pieces(5)),
            ("Straight from the arcade!", Pieces(6)), // just the one: it has both pages to itself
            ("Midnight snacks!", Array.ConvertAll(Kitchen.Menu, d => d.Name)),
        };
        static string[] Pieces(int spread)
        {
            var some = new string[Math.Min(PerSpread, Furniture.Sold - spread * PerSpread)];
            for (int i = 0; i < some.Length; i++) some[i] = Furniture.All[spread * PerSpread + i].Name;
            return some;
        }
        /// <summary>Where the furniture starts, in places.</summary>
        public static int Homely => Count - PerSpread * (1 + (Furniture.Sold + PerSpread - 1) / PerSpread);
        /// <summary>There's only one thing on this spread, and it's as large as the pages.</summary>
        public static bool Single(int spread) => Spreads[spread].Names.Length == 1;
        static readonly Item[] food = Array.ConvertAll(Kitchen.Menu, d => new Item { Name = d.Name, Need = Need.Buy, Price = d.Price, Weeks = d.Weeks, Blurb = d.Does });

        public static int Count => Spreads.Length * PerSpread;
        /// <summary>What's in a place, counted from the first spread's top left. Null if there's nothing.</summary>
        public static string Name(int place) => Spreads[place / PerSpread].Names is var names && place % PerSpread < names.Length ? names[place % PerSpread] : null;

        /// <summary>What it is for the fridge, or None if it's something to wear.</summary>
        public static Food Snack(string name)
        {
            foreach (var d in Kitchen.Menu) if (d.Name == name) return d.Food;
            return Food.None;
        }

        /// <summary>Which piece of clothing it is. False for food and furniture.</summary>
        public static bool Find(string name, out Wear kind, out int number)
        {
            for (kind = 0; (int)kind < Outfit.Parts; kind++)
            {
                var all = Locker.All(kind);
                for (number = 0; number < all.Length; number++) if (all[number].Need == Need.Buy && all[number].Name == name) return true;
            }
            kind = 0; number = 0;
            return false;
        }

        public static Item Of(string name) => Snack(name) is var snack && snack != Food.None ? food[(int)snack - 1] : Furniture.Find(name) is var piece && piece >= 0 ? Furniture.All[piece].Item : Find(name, out Wear kind, out int number) ? Locker.All(kind)[number] : null;

        public static string Money(int cents) => "$" + (cents / 100).ToString(CultureInfo.InvariantCulture) + "." + (cents % 100).ToString("00", CultureInfo.InvariantCulture);

        /// <summary>Bills first, then coins, in cents.</summary>
        public static readonly int[] Kinds = { 2000, 1000, 500, 100, 25, 10, 5, 1 };
        public const int Bills = 4;

        /// <summary>That much money in as few bills and coins as it takes: how many of each of Kinds.</summary>
        public static int[] Cash(int cents)
        {
            var n = new int[Kinds.Length];
            for (int i = 0; i < n.Length; i++) { n[i] = cents / Kinds[i]; cents %= Kinds[i]; }
            return n;
        }
    }

    /// <summary>
    /// Somebody's life savings, and what they've sent off for. It's a kid's money, so a little is a lot: every round they win pays a dime, whoever wins the match, finishing
    /// one brings their allowance, and the winner gets a prize on top. Every match is also a week in the mail. An order takes three steps: things go on the form, the money goes into the envelope, and that goes through the mail slot.
    /// </summary>
    public sealed class Savings
    {
        /// <summary>In cents: what a kid starts with, what a round pays whoever wins it, and as much as fits in the shoebox.</summary>
        public const int Start = 2135, Round = 10, Most = 99999;

        /// <summary>What finishing a match brings whoever won a round of it: $2 for first to 10, and more for a longer one.</summary>
        public static int Allowance(int toWin) => 20 * toWin;

        /// <summary>What winning a match pays on top: more, the more games it was played with and the longer it was. 50 cents to $2 for first to 10. In whole quarters.</summary>
        public static int Prize(int on, int all, int toWin) => all <= 0 ? 0 : ((50 + 150 * Math.Max(0, Math.Min(on, all)) / all) * toWin / 10 + 12) / 25 * 25;

        public int Cents = Start;
        /// <summary>What's on the order form.</summary>
        public readonly List<string> Order = new List<string>();
        /// <summary>The form and the money are in the envelope, and it's in their hand.</summary>
        public bool Sealed;
        /// <summary>What's in the mail, and for how many more weeks. 0: it's at the front door.</summary>
        public readonly List<(string Name, int Weeks)> Post = new List<(string, int)>();

        public int Total { get { int sum = 0; foreach (string n in Order) sum += Catalogue.Of(n).Price; return sum; } }
        /// <summary>What's left once the order is paid.</summary>
        public int Left => Sealed ? Cents : Cents - Total;
        /// <summary>Parcels at the front door.</summary>
        public int Waiting { get { int n = 0; foreach (var p in Post) if (p.Weeks <= 0) n++; return n; } }

        /// <summary>Weeks until it's here, or -1 if it isn't in the mail.</summary>
        public int Coming(string name)
        {
            foreach (var p in Post) if (p.Name == name) return p.Weeks;
            return -1;
        }

        /// <summary>Onto the order form, or off it again. False if it can't be: they have it, it's in the mail, the envelope is shut, or there isn't enough money.</summary>
        public bool Tick(string name, Record has)
        {
            var item = Catalogue.Of(name);
            if (item == null || Sealed) return false;
            if (Order.Remove(name)) return true;
            if (has.Has(item) || Coming(name) >= 0 || item.Price > Left) return false;
            Order.Add(name);
            return true;
        }

        /// <summary>The money goes into the envelope.</summary>
        public bool Seal()
        {
            if (Sealed || Order.Count == 0 || Total > Cents) return false;
            Cents -= Total;
            return Sealed = true;
        }

        /// <summary>They've thought better of it, and get it all out again.</summary>
        public void Unseal()
        {
            if (!Sealed) return;
            Sealed = false;
            Cents += Total;
        }

        /// <summary>Through the slot in the front door. There's no way back now.</summary>
        public bool Mail()
        {
            if (!Sealed) return false;
            foreach (string n in Order) Post.Add((n, Catalogue.Of(n).Weeks));
            Order.Clear();
            Sealed = false;
            return true;
        }

        public void Earn(int cents) => Cents = Math.Min(Most, Cents + cents);

        /// <summary>A match is over, and the mail moves. How many parcels came.</summary>
        public int Week()
        {
            int came = 0;
            for (int i = 0; i < Post.Count; i++)
            {
                if (Post[i].Weeks <= 0) continue;
                Post[i] = (Post[i].Name, Post[i].Weeks - 1);
                if (Post[i].Weeks == 0) came++;
            }
            return came;
        }

        /// <summary>What's in the first parcel at the door, or null.</summary>
        public string Next { get { foreach (var p in Post) if (p.Weeks <= 0) return p.Name; return null; } }

        /// <summary>Everything to eat that's at the door, out of its boxes. They can order it again.</summary>
        public List<Food> Groceries()
        {
            var bag = new List<Food>();
            foreach (var p in Post) if (p.Weeks <= 0 && Catalogue.Snack(p.Name) != Food.None) bag.Add(Catalogue.Snack(p.Name));
            Post.RemoveAll(p => p.Weeks <= 0 && Catalogue.Snack(p.Name) != Food.None);
            return bag;
        }

        /// <summary>Opens that one, if it's something to keep: it's theirs now. Null if there's none.</summary>
        public string Open(Record has)
        {
            string name = Next;
            if (name == null || Catalogue.Snack(name) != Food.None) return null;
            for (int i = 0; i < Post.Count; i++) if (Post[i].Name == name) { Post.RemoveAt(i); break; }
            has.Bought.Add(name);
            return name;
        }

        public string Save()
        {
            var s = new StringBuilder("1|").Append(Cents.ToString(CultureInfo.InvariantCulture)).Append('|').Append(Sealed ? '1' : '0').Append('|').Append(string.Join(";", Order)).Append('|');
            for (int i = 0; i < Post.Count; i++) s.Append(i > 0 ? ";" : "").Append(Post[i].Name).Append('=').Append(Post[i].Weeks.ToString(CultureInfo.InvariantCulture));
            return s.ToString();
        }

        public static Savings Load(string text)
        {
            var s = new Savings();
            var p = (text ?? "").Split('|');
            if (p.Length != 5 || p[0] != "1" || !int.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out int cents)) return s;
            s.Cents = Math.Min(Most, cents);
            foreach (string n in p[3].Split(';')) if (Catalogue.Of(n) != null && !s.Order.Contains(n)) s.Order.Add(n);
            s.Sealed = p[2] == "1" && s.Order.Count > 0;
            if (!s.Sealed && s.Total > s.Cents) s.Order.Clear(); // prices have gone up
            foreach (string entry in p[4].Split(';'))
            {
                int cut = entry.IndexOf('=');
                if (cut <= 0 || !int.TryParse(entry.Substring(cut + 1), NumberStyles.None, CultureInfo.InvariantCulture, out int weeks)) continue;
                string n = entry.Substring(0, cut);
                if (Catalogue.Of(n) != null && s.Coming(n) < 0 && !s.Order.Contains(n)) s.Post.Add((n, Math.Min(weeks, Catalogue.Of(n).Weeks))); // never longer than it takes now: it used to be counted in rounds
            }
            return s;
        }
    }
}
