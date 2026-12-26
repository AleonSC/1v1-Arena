using System;
using System.Collections.Generic;
using System.Linq;

namespace Quiz.Sim
{
    /// <summary>Makes questions up on the spot: sums, letters, and whether anybody has been paying attention. They never run out.</summary>
    public static class Maker
    {
        static readonly string[] Words = { "PARACHUTE", "TRAPDOOR", "BANANA", "MISSISSIPPI", "ELEPHANT", "TELEVISION", "SPAGHETTI", "BUMBLEBEE", "ZUCCHINI", "BALLOON", "COCKROACH", "KANGAROO", "PINEAPPLE", "BUBBLEGUM", "TOOTHBRUSH", "MOZZARELLA", "UMBRELLA", "CROCODILE", "ALPHABET", "VOLCANO" };
        static readonly string[] Short = { "SLIME", "ROBOT", "PIZZA", "GHOST", "LEMON", "TIGER", "CLOWN", "WITCH", "PIANO", "SHARK", "MONKEY", "CASTLE", "PICKLE", "ROCKET", "DONKEY" };
        static readonly string[] Days = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
        static readonly string[] Months = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };
        static readonly string[][] Spelling =
        {
            new[] { "Necessary", "Neccessary", "Necesary", "Neccesary" }, new[] { "Embarrass", "Embarass", "Embarras", "Emberrass" },
            new[] { "Separate", "Seperate", "Separete", "Seperete" }, new[] { "Definitely", "Definately", "Definitly", "Definatly" },
            new[] { "Rhythm", "Rythm", "Rhythym", "Rithm" }, new[] { "Accommodate", "Acommodate", "Accomodate", "Acomodate" },
            new[] { "Weird", "Wierd", "Weerd", "Wired up" }, new[] { "Restaurant", "Restaraunt", "Resturant", "Restaurent" },
            new[] { "Broccoli", "Brocolli", "Brocoli", "Broccolli" }, new[] { "Tomorrow", "Tommorow", "Tomorow", "Tommorrow" },
            new[] { "Beginning", "Begining", "Beggining", "Beginnning" }, new[] { "Millennium", "Millenium", "Milennium", "Milenium" },
        };

        /// <summary>asked: what has been asked in this game, for those who remember.</summary>
        public static Question Make(int level, Random dice, List<Question> asked)
        {
            var q = new Question { Quick = true, Level = level, Topic = "Quick one" };
            for (int tries = 0; tries < 20; tries++)
                switch (dice.Next(11))
                {
                    case 0: Sum(q, dice); return q;
                    case 1: Times(q, dice); return q;
                    case 2: Next(q, dice); return q;
                    case 3: HowMany(q, dice); return q;
                    case 4: Backwards(q, dice); return q;
                    case 5: Later(q, dice); return q;
                    case 6: Spell(q, dice); return q;
                    case 7: Biggest(q, dice); return q;
                    case 8: case 9: if (Remember(q, dice, asked)) return q; break;
                    case 10: Count(q, dice); return q;
                }
            Sum(q, dice);
            return q;
        }

        static string T(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>The right number and three near it.</summary>
        static void Near(Question q, Random dice, int right, int step = 1)
        {
            var all = new List<int> { right };
            while (all.Count < 4)
            {
                int v = right + step * (dice.Next(9) - 4);
                if (v >= 0 && !all.Contains(v)) all.Add(v);
            }
            q.Deal(all.Select(T).ToArray(), dice);
        }

        static void Sum(Question q, Random dice)
        {
            int most = q.Level == 1 ? 20 : q.Level == 2 ? 60 : 300, a = dice.Next(most / 4, most), b = dice.Next(most / 4, most);
            bool less = a > b && dice.Next(2) == 0;
            q.Topic = "Sums";
            q.Ask = "What is " + T(a) + (less ? " minus " : " plus ") + T(b) + "?";
            Near(q, dice, less ? a - b : a + b, dice.Next(3) == 0 ? 10 : 1);
        }

        static void Times(Question q, Random dice)
        {
            int a = dice.Next(3, 5 + 3 * q.Level), b = dice.Next(3, 10 + q.Level);
            q.Topic = "Sums";
            q.Ask = "What is " + T(a) + " times " + T(b) + "?";
            Near(q, dice, a * b, dice.Next(2) == 0 ? a : 1);
        }

        static void Next(Question q, Random dice)
        {
            int a = dice.Next(1, 9), d = dice.Next(2, 4 + 2 * q.Level), sort = q.Level == 1 ? 0 : dice.Next(3);
            var row = new int[5];
            for (int i = 0; i < 5; i++) row[i] = sort == 0 ? a + d * i : sort == 1 ? a * (1 << i) : a + d * i * (i + 1) / 2;
            q.Topic = "Numbers";
            q.Ask = "What comes next: " + T(row[0]) + ", " + T(row[1]) + ", " + T(row[2]) + ", " + T(row[3]) + "...?";
            Near(q, dice, row[4], sort == 1 ? a : 1);
        }

        static void HowMany(Question q, Random dice)
        {
            string word = Words[dice.Next(Words.Length)];
            q.Topic = "Letters";
            if (dice.Next(2) == 0) { q.Ask = "How many letters are in " + word + "?"; Near(q, dice, word.Length); return; }
            char c = word.GroupBy(x => x).OrderByDescending(g => g.Count()).First().Key;
            q.Ask = "How many times is the letter " + c + " in " + word + "?";
            Near(q, dice, word.Count(x => x == c));
        }

        static void Backwards(Question q, Random dice)
        {
            string word = Short[dice.Next(Short.Length)];
            var turned = new string(word.Reverse().ToArray());
            var four = new List<string> { turned };
            while (four.Count < 4)
            {
                // Two letters the wrong way round.
                var c = turned.ToCharArray();
                int i = dice.Next(c.Length), j = dice.Next(c.Length);
                (c[i], c[j]) = (c[j], c[i]);
                var s = new string(c);
                if (!four.Contains(s) && s != word) four.Add(s);
            }
            q.Topic = "Letters";
            q.Ask = "What is " + word + " backwards?";
            q.Deal(four.ToArray(), dice);
        }

        static void Later(Question q, Random dice)
        {
            var names = q.Level < 3 && dice.Next(2) == 0 ? Days : Months;
            int n = names.Length, from = dice.Next(n), by = dice.Next(2, names == Days ? 5 + 3 * q.Level : 4 + q.Level);
            bool back = dice.Next(2) == 0;
            int right = ((from + (back ? -by : by)) % n + n) % n;
            var four = new List<string> { names[right] };
            while (four.Count < 4) { string s = names[(right + dice.Next(1, n)) % n]; if (!four.Contains(s)) four.Add(s); }
            q.Topic = "Calendar";
            q.Ask = "Which " + (names == Days ? "day" : "month") + " is " + T(by) + (names == Days ? " days " : " months ") + (back ? "before " : "after ") + names[from] + "?";
            q.Deal(four.ToArray(), dice);
        }

        static void Spell(Question q, Random dice)
        {
            q.Topic = "Spelling";
            q.Ask = "Which one is spelled right?";
            q.Deal(Spelling[dice.Next(Spelling.Length)], dice);
        }

        static void Biggest(Question q, Random dice)
        {
            // Sums whose answers lie close together.
            int near = dice.Next(20, 60);
            var worth = new List<int>();
            var four = new List<string>();
            bool most = dice.Next(2) == 0;
            for (int i = 0; i < 4; i++)
            {
                int v = near + (most ? -1 : 1) * i * dice.Next(1, 4);
                while (worth.Contains(v)) v += most ? -1 : 1;
                worth.Add(v);
                int a = dice.Next(5, v - 4);
                four.Add(dice.Next(2) == 0 ? T(a) + " + " + T(v - a) : T(v + a) + " - " + T(a));
            }
            int right = most ? worth.IndexOf(worth.Max()) : worth.IndexOf(worth.Min());
            (four[0], four[right]) = (four[right], four[0]);
            q.Topic = "Sums";
            q.Ask = "Which is the " + (most ? "biggest" : "smallest") + "?";
            q.Deal(four.ToArray(), dice);
        }

        static void Count(Question q, Random dice)
        {
            int length = 9 + 3 * q.Level, n = 0;
            var c = new char[length];
            for (int i = 0; i < length; i++) { c[i] = dice.Next(2) == 0 ? 'O' : 'X'; if (c[i] == 'X') n++; }
            q.Topic = "Look closely";
            q.Ask = "How many X's are there? " + new string(c);
            Near(q, dice, n);
        }

        /// <summary>Was anybody listening?</summary>
        static bool Remember(Question q, Random dice, List<Question> asked)
        {
            var before = asked.Where(x => x.Sort == Sort.Choice && !x.Quick).ToList();
            if (before.Count < 2) return false;
            var one = before[Math.Max(0, before.Count - 1 - dice.Next(3))];
            var others = asked.Where(x => x.Sort == Sort.Choice).SelectMany(x => x.Answers).Where(x => x != one.Truth && !Clash(one, x)).Distinct().ToList();
            if (others.Count < 3) return false;
            q.Topic = "Memory";
            q.Ask = "One of these was a right answer earlier on. Which one?";
            var truths = new HashSet<string>(asked.Select(x => x.Truth));
            others.RemoveAll(truths.Contains);
            if (others.Count < 3) return false;
            var four = new List<string> { one.Truth };
            while (four.Count < 4) { int i = dice.Next(others.Count); four.Add(others[i]); others.RemoveAt(i); }
            q.Deal(four.ToArray(), dice);
            return true;
        }

        static bool Clash(Question one, string answer) => string.IsNullOrEmpty(answer);
    }
}
