using System;
using System.Collections.Generic;
using System.Text;

namespace Den.Sim
{
    /// <summary>What the list of games on the TV can go by. Saved by number, so new ones go at the end.</summary>
    public enum GameSort { Oldest, Newest, Name, Picked, Wins }

    /// <summary>
    /// The games on the TV: which of them fit what somebody is looking for, and in which order. It says how they're shown and nothing
    /// else: everywhere outside of the list a game keeps its own number, the one in Ballot.
    /// </summary>
    public sealed class GameList
    {
        /// <summary>What it says on the button for each order.</summary>
        public static readonly string[] Sorts = { "OLDEST", "NEWEST", "A TO Z", "PICKED", "MOST WINS" };
        /// <summary>How many letters there is room for.</summary>
        public const int Longest = 18;

        readonly string[][] names, lines; // word by word, in small letters

        /// <summary>lines: what else there is to find a game by, the line below its pictures.</summary>
        public GameList(string[] names, string[] lines)
        {
            this.names = Array.ConvertAll(names, Words);
            this.lines = Array.ConvertAll(lines, Words);
        }

        /// <summary>
        /// The games that fit, by number. The ones whose name begins like that come first, or a word in it does. Then those that have it somewhere
        /// else in their name, and then in their line. Within each of the three it goes by `sort`. score: for Picked and Wins, the highest first.
        /// shown: false for a game that is left out whatever they look for. Null: none is.
        /// </summary>
        public int[] Show(string search, GameSort sort, Func<int, int> score, Func<int, bool> shown = null)
        {
            var words = Words(search);
            var found = new List<(int fit, int key, int game)>();
            for (int i = 0; i < names.Length; i++)
            {
                int fit = shown == null || shown(i) ? Fit(i, words) : -1;
                if (fit >= 0) found.Add((fit, sort == GameSort.Newest ? -i : sort == GameSort.Picked || sort == GameSort.Wins ? -score(i) : 0, i));
            }
            found.Sort((a, b) =>
            {
                int by = a.fit.CompareTo(b.fit);
                if (by == 0 && sort == GameSort.Name) by = string.CompareOrdinal(string.Join(" ", names[a.game]), string.Join(" ", names[b.game]));
                if (by == 0) by = a.key.CompareTo(b.key);
                return by != 0 ? by : a.game.CompareTo(b.game);
            });
            return found.ConvertAll(f => f.game).ToArray();
        }

        /// <summary>How well a game fits: 0 is best, -1 not at all.</summary>
        int Fit(int game, string[] words)
        {
            if (words.Length == 0) return 0;
            string all = string.Concat(words);
            var name = names[game];
            for (int w = 0; w < name.Length; w++) if (string.Concat(new ArraySegment<string>(name, w, name.Length - w)).StartsWith(all, StringComparison.Ordinal)) return 0; // "popem" too
            if (Array.TrueForAll(words, word => Array.Exists(name, n => n.StartsWith(word, StringComparison.Ordinal)))) return 0;
            if (all.Length < 2) return -1; // a single letter is in nearly all of them
            if (Array.TrueForAll(words, word => Array.Exists(name, n => n.Contains(word)))) return 1;
            if (all.Length < 3) return -1;
            bool Begins(string word) => Array.Exists(name, n => n.StartsWith(word, StringComparison.Ordinal)) || Array.Exists(lines[game], n => n.StartsWith(word, StringComparison.Ordinal));
            return Array.TrueForAll(words, Begins) ? 2 : -1;
        }

        /// <summary>
        /// The letters that a name can go on with after these, from A to Z: whoever has only a stick to spell with doesn't have to go past
        /// the others. "" if there are none.
        /// </summary>
        public string Letters(string search)
        {
            string so = string.Concat(Words(search));
            var next = new SortedSet<char>();
            foreach (var name in names)
                for (int w = 0; w < name.Length; w++)
                {
                    string rest = string.Concat(new ArraySegment<string>(name, w, name.Length - w));
                    if (rest.Length > so.Length && rest.StartsWith(so, StringComparison.Ordinal)) next.Add(char.ToUpperInvariant(rest[so.Length]));
                }
            return string.Concat(next);
        }

        /// <summary>"Pop 'Em!" → "pop", "em". An apostrophe is nothing: nobody types it.</summary>
        static string[] Words(string text)
        {
            var s = new StringBuilder();
            foreach (char c in text ?? "")
            {
                if (char.IsLetterOrDigit(c)) s.Append(char.ToLowerInvariant(c));
                else if (c != '\'' && c != '’') s.Append(' ');
            }
            return s.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        }
    }
}
