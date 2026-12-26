using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Den.Sim
{
    /// <summary>What can be in the fridge.</summary>
    public enum Food : byte { None, Pizza, Wings, Cookie, Soda, Mac, Garlic }

    /// <summary>Something to eat, and what good it does in a match.</summary>
    public sealed class Dish
    {
        public Food Food;
        public string Name;
        /// <summary>What the catalogue asks for it, in cents, and for how many weeks it's in the mail.</summary>
        public int Price, Weeks;
        /// <summary>It goes through the microwave first.</summary>
        public bool Hot;
        /// <summary>What it does, for the fridge door and before a game, and the same in as few words as it takes.</summary>
        public string Does, Short;
    }

    /// <summary>The kitchen next to the nook: what there is to eat, and how long that takes.</summary>
    public static class Kitchen
    {
        public static readonly Dish[] Menu =
        {
            new Dish { Food = Food.Pizza, Name = "Pizza Slice", Price = 250, Weeks = 2, Hot = true, Does = "The first round you lose doesn't count.", Short = "First loss doesn't count" },
            new Dish { Food = Food.Wings, Name = "Hot Wings", Price = 275, Weeks = 2, Hot = true, Does = "The next win is worth 2 points: yours or theirs.", Short = "Next win counts double" },
            new Dish { Food = Food.Cookie, Name = "Fortune Cookie", Price = 150, Weeks = 1, Does = "Once a match you can swap the next game for another one.", Short = "Swap one game" },
            new Dish { Food = Food.Soda, Name = "Grape Soda", Price = 125, Weeks = 1, Does = "Draws go to you.", Short = "Draws go to you" },
            new Dish { Food = Food.Mac, Name = "Mac & Cheese", Price = 225, Weeks = 2, Hot = true, Does = "When they need just one more and you're behind, your next win is worth 2.", Short = "Comeback counts double" },
            new Dish { Food = Food.Garlic, Name = "Garlic Bread", Price = 175, Weeks = 1, Hot = true, Does = "Whatever the other one ate does nothing.", Short = "Their snack does nothing" },
        };

        /// <summary>What it is, or null for nothing.</summary>
        public static Dish Of(Food food) => food > Food.None && (int)food <= Menu.Length ? Menu[(int)food - 1] : null;
        public static bool Hot(Food food) => Of(food) is Dish d && d.Hot;

        // ------------------------------------------------------------------ a meal, in seconds

        /// <summary>The fridge is open, they have it, and it's shut again.</summary>
        public const float OpenAt = 0.45f, GrabAt = 0.95f, ShutAt = 1.45f;
        /// <summary>Something hot: they're at the microwave with its door open, it's in there, it hums, it dings, they have it again, and that's shut.</summary>
        public const float NextAt = 1.85f, InAt = 2.20f, HumAt = 2.60f, DingAt = 4.00f, OutAt = 4.60f, DoneAt = 4.95f;
        /// <summary>They've turned round with it, and bite: from then on.</summary>
        public const float TurnTime = 0.45f, BiteEvery = 0.62f, SwallowTime = 0.5f;
        public const int Bites = 3;

        /// <summary>When they turn round to the room with it.</summary>
        public static float EatsAt(Food food) => Hot(food) ? DoneAt : ShutAt;
        /// <summary>When they bite for the so-manieth time, from 0. The last bite is all that's left of it.</summary>
        public static float BiteAt(Food food, int bite) => EatsAt(food) + TurnTime + 0.35f + bite * BiteEvery;
        /// <summary>It's gone, and does what it does.</summary>
        public static float EatenAt(Food food) => BiteAt(food, Bites - 1) + 0.12f;
        public static float MealTime(Food food) => EatenAt(food) + SwallowTime;
        /// <summary>How many bites are out of it.</summary>
        public static int Bitten(Food food, float clock)
        {
            int n = 0;
            while (n < Bites && clock >= BiteAt(food, n)) n++;
            return n;
        }

        /// <summary>How far the fridge's door is open while they get something out, 0 to 1, and the microwave's.</summary>
        public static float Fridge(float clock) => Q.Ease(0.10f, OpenAt + 0.05f, clock) * (1f - Q.Ease(GrabAt + 0.12f, ShutAt, clock));
        public static float Micro(Food food, float clock) => !Hot(food) ? 0f
            : Math.Max(Q.Ease(NextAt - 0.2f, NextAt + 0.1f, clock) * (1f - Q.Ease(InAt + 0.1f, HumAt, clock)), Q.Ease(DingAt + 0.08f, DingAt + 0.38f, clock) * (1f - Q.Ease(OutAt + 0.05f, DoneAt, clock)));
        /// <summary>The light in the microwave, its plate going round, and its hum.</summary>
        public static bool Hums(Food food, float clock) => Hot(food) && clock >= HumAt && clock < DingAt;
        /// <summary>It's in their hand.</summary>
        public static bool Holds(Food food, float clock) => food != Food.None && clock >= GrabAt && clock < EatenAt(food) && !Cooks(food, clock);
        /// <summary>It's in the microwave.</summary>
        public static bool Cooks(Food food, float clock) => Hot(food) && clock >= InAt && clock < OutAt;
    }

    /// <summary>What somebody has in the fridge, and what they've eaten that they haven't played with yet. It's one snack a match, so nobody eats while they still have that.</summary>
    public sealed class Fridge
    {
        public const int Most = 9;
        readonly int[] has = new int[Kitchen.Menu.Length + 1];
        public Food Eaten;

        /// <summary>What a kid finds in there the first time: leftovers.</summary>
        public static Fridge Leftovers()
        {
            var f = new Fridge();
            f.Put(Food.Pizza); f.Put(Food.Cookie); f.Put(Food.Soda);
            return f;
        }

        public int Of(Food food) => Kitchen.Of(food) != null ? has[(int)food] : 0;
        public int Count { get { int n = 0; foreach (int k in has) n += k; return n; } }

        /// <summary>False if there's no room for another one.</summary>
        public bool Put(Food food)
        {
            if (Kitchen.Of(food) == null || has[(int)food] >= Most) return false;
            has[(int)food]++;
            return true;
        }

        /// <summary>Out of the fridge and eaten. False if there's none, or they've had something already.</summary>
        public bool Eat(Food food)
        {
            if (Eaten != Food.None || Of(food) == 0) return false;
            has[(int)food]--;
            Eaten = food;
            return true;
        }

        /// <summary>By name, so that it doesn't matter what's added to the menu later.</summary>
        public string Save()
        {
            var s = new StringBuilder("1|").Append(Eaten).Append('|');
            foreach (var d in Kitchen.Menu) if (has[(int)d.Food] > 0) s.Append(d.Food).Append('=').Append(has[(int)d.Food].ToString(CultureInfo.InvariantCulture)).Append(';');
            return s.ToString();
        }

        public static Fridge Load(string text)
        {
            if (string.IsNullOrEmpty(text)) return Leftovers();
            var f = new Fridge();
            var p = text.Split('|');
            if (p.Length != 3 || p[0] != "1") return Leftovers();
            f.Eaten = Named(p[1]);
            foreach (string entry in p[2].Split(';'))
            {
                int cut = entry.IndexOf('=');
                if (cut <= 0 || !int.TryParse(entry.Substring(cut + 1), NumberStyles.None, CultureInfo.InvariantCulture, out int n)) continue;
                var food = Named(entry.Substring(0, cut));
                if (food != Food.None) f.has[(int)food] = Math.Min(n, Most);
            }
            return f;
        }

        static Food Named(string name)
        {
            foreach (var d in Kitchen.Menu) if (d.Food.ToString() == name) return d.Food;
            return Food.None;
        }
    }

    /// <summary>
    /// What two players ate before a match, and what it does to the score. Every game counts the same: it only looks at who won a round.
    /// Handoffs have points of their own and don't come by here.
    /// </summary>
    public sealed class Perks
    {
        /// <summary>By side: red, blue.</summary>
        public readonly Food[] Ate = new Food[2];
        /// <summary>It has done what it does. Soda and garlic bread go on all match.</summary>
        public readonly bool[] Used = new bool[2];
        /// <summary>What did something in the last round, or None, and whose it was.</summary>
        public Food Did;
        public int By;

        public void Begin(Food red, Food blue)
        {
            Ate[0] = red; Ate[1] = blue;
            Used[0] = Used[1] = false;
            Did = Food.None; By = 0;
        }

        /// <summary>The other one's garlic bread keeps it from working. Against more garlic bread that's all it does.</summary>
        public bool Off(int side) => Ate[side] != Food.None && Ate[1 - side] == Food.Garlic;
        /// <summary>It still does something.</summary>
        public bool On(int side) => Ate[side] != Food.None && !Used[side] && !Off(side);
        bool Has(int side, Food food) => Ate[side] == food && On(side);

        /// <summary>How a normal round counts. result: who won it, or -1. scores: before it. gains: what each of them gets.</summary>
        public void Round(int result, int red, int blue, int toWin, int[] gains)
        {
            gains[0] = gains[1] = 0;
            Did = Food.None; By = 0;
            int winner = result;
            if (winner < 0)
            {
                bool one = Has(0, Food.Soda), two = Has(1, Food.Soda);
                if (one == two) return; // both of them: then it's a draw after all
                winner = one ? 0 : 1;
                Note(Food.Soda, winner);
                gains[winner] = 1;
                return;
            }
            int loser = 1 - winner, ahead = winner == 0 ? blue : red, own = winner == 0 ? red : blue;
            if (Has(loser, Food.Pizza)) { Used[loser] = true; Note(Food.Pizza, loser); return; }
            int worth = 1;
            for (int side = 0; side < 2; side++)
            {
                if (!Has(side, Food.Wings)) continue;
                Used[side] = true;
                if (worth == 1 || side == winner) Note(Food.Wings, side);
                worth = 2;
            }
            if (worth == 1 && Has(winner, Food.Mac) && ahead == toWin - 1 && own < ahead) { worth = 2; Used[winner] = true; Note(Food.Mac, winner); }
            gains[winner] = Math.Max(0, Math.Min(worth, toWin - own)); // nobody ends up with more than it takes
        }

        /// <summary>They may still swap the game that's next.</summary>
        public bool MaySwap(int side) => Has(side, Food.Cookie);

        public bool Swap(int side)
        {
            if (!MaySwap(side)) return false;
            Used[side] = true;
            return true;
        }

        void Note(Food food, int side) { Did = food; By = side; }

        /// <summary>For the other machines.</summary>
        public void Write(BinaryWriter w)
        {
            w.Write((byte)Ate[0]); w.Write((byte)Ate[1]);
            w.Write((byte)((Used[0] ? 1 : 0) | (Used[1] ? 2 : 0) | By << 2));
            w.Write((byte)Did);
        }

        public void Read(BinaryReader r)
        {
            Food Next() { var food = (Food)r.ReadByte(); return Kitchen.Of(food) != null ? food : Food.None; }
            Ate[0] = Next(); Ate[1] = Next();
            int bits = r.ReadByte();
            Used[0] = (bits & 1) != 0; Used[1] = (bits & 2) != 0; By = bits >> 2 & 1;
            Did = Next();
        }

        /// <summary>What did something, in one line under the points. name: what the player is called.</summary>
        public string Say(string name)
        {
            switch (Did)
            {
                case Food.Pizza: return $"{name} had pizza: that one didn't count";
                case Food.Wings: return $"{name} had hot wings: worth 2";
                case Food.Soda: return $"{name} had soda: the draw counts";
                case Food.Mac: return $"{name} had mac & cheese: worth 2";
                default: return "";
            }
        }
    }
}
