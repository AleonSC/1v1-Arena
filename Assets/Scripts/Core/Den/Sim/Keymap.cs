using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Den.Sim
{
    /// <summary>
    /// The keys one player has moved in one game. A game always asks for its own keys, the ones in its Briefing, and this says
    /// which one to look at instead. They go by the names on the picture of the keyboard (see GameManager.Controls.cs).
    /// </summary>
    public sealed class Keymap
    {
        /// <summary>Everything a key can be moved to. Esc and the gamepads stay as they are.</summary>
        public static readonly string[] Names =
        {
            "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R", "S", "T", "U", "V", "W", "X", "Y", "Z",
            "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "`", "-", "=", "[", "]", "\\", ";", "'", ",", ".", "/",
            "Space", "Enter", "Tab", "Backspace", "Caps", "Left Shift", "Right Shift", "Left Ctrl", "Right Ctrl", "Left Alt", "Right Alt",
            "Up", "Left", "Down", "Right", "Click", "Right click", "Middle click", "Mouse 4", "Mouse 5",
        };
        static readonly HashSet<string> known = new HashSet<string>(Names);
        /// <summary>Whether it is a key that can be moved, and moved to: not the mouse itself, or its wheel.</summary>
        public static bool Knows(string key) => known.Contains(key);

        readonly Dictionary<string, string> moved = new Dictionary<string, string>(); // a key of the game, and the one that does its work

        public bool Empty => moved.Count == 0;
        public IEnumerable<KeyValuePair<string, string>> Moved => moved;

        /// <summary>The key that does the work of this one. Null if none does: it has gone to another, which wasn't its own to begin with.</summary>
        public string Now(string key) => moved.TryGetValue(key, out string to) ? to : moved.ContainsValue(key) ? null : key;

        /// <summary>
        /// From now on `to` does the work of `key`. own: the keys this player has in the game. If `to` was busy with one of those,
        /// the two swap, so nothing is ever out of reach: returns that one, or null.
        /// </summary>
        public string Bind(string key, string to, ICollection<string> own)
        {
            string was = Now(key), other = null;
            if (was == to) return null;
            foreach (string k in own) if (k != key && Now(k) == to) { other = k; break; }
            foreach (string k in new List<string>(moved.Keys)) if (moved[k] == to) moved.Remove(k);
            Put(key, to);
            if (other != null && was != null) Put(other, was);
            return other;
        }

        void Put(string key, string to) { if (key == to) moved.Remove(key); else moved[key] = to; }

        /// <summary>These go back to where they were.</summary>
        public void Reset(IEnumerable<string> own) { foreach (string key in new List<string>(own)) moved.Remove(key); }

        /// <summary>
        /// Two players at one keyboard, each with the keys that are theirs in the game. One they both have is the first player's to move.
        /// What somebody moved while they had the keyboard to themselves may be in the other's way now: that goes back for the time being.
        /// </summary>
        public static Keymap Both(Keymap first, ICollection<string> firsts, Keymap second, ICollection<string> seconds)
        {
            var both = new Keymap();
            var all = new List<string>(firsts);
            foreach (string key in firsts) if (first.moved.TryGetValue(key, out string to)) both.moved[key] = to;
            foreach (string key in seconds)
            {
                if (firsts.Contains(key)) continue;
                all.Add(key);
                if (second.moved.TryGetValue(key, out string to)) both.moved[key] = to;
            }
            for (bool again = true; again;)
            {
                again = false;
                foreach (string key in all)
                {
                    if (!both.moved.TryGetValue(key, out string to) || !all.Exists(k => k != key && (both.moved.TryGetValue(k, out string at) ? at : k) == to)) continue;
                    both.moved.Remove(key);
                    again = true;
                }
            }
            return both;
        }

        /// <summary>Forgets what didn't survive that, before somebody moves another key on the strength of what they see.</summary>
        public void Settle(Keymap both, IEnumerable<string> own)
        {
            foreach (string key in new List<string>(own)) if (moved.TryGetValue(key, out string to) && both.Now(key) != to) moved.Remove(key);
        }

        // ------------------------------------------------------------------ in words

        // Letters, digits and marks only as they stand on a key, and the directions not in lower case: "the right stick" isn't a key.
        static readonly Regex words = new Regex(
            @"(?<![A-Za-z0-9])(?:(?<arrows>(?i:(?:the |an )?arrows?(?: keys)?))|(?<wasd>WASD)|(?<ijkl>IJKL)|(?<right>(?i:r(?:ight)?[ -](?:shift|ctrl|click)))|(?<left>(?i:l(?:eft)?[ -](?:shift|ctrl|click)))" +
            @"|(?<word>(?i:shift|ctrl|click|space|enter|comma|period|slash|semicolon|quote)|Up|Down|Left|Right|UP|DOWN|LEFT|RIGHT)|(?<one>[A-Z0-9]))(?![A-Za-z0-9])|(?:(?<=\[)|^)(?<one>[,./;'])(?:(?=\])|$)");

        /// <summary>"Hold [Space]", but with the keys as they are now. For what a game says about its keys, and nothing longer.</summary>
        public string Say(string text) => Empty ? text : words.Replace(text, Said);

        string Said(Match m)
        {
            string said = m.Value, was = said;
            if (m.Groups["arrows"].Success) return Row(said, " ", "Up", "Left", "Down", "Right");
            if (m.Groups["wasd"].Success) return Row(said, "", "W", "A", "S", "D");
            if (m.Groups["ijkl"].Success) return Row(said, "", "I", "J", "K", "L");
            if (!m.Groups["one"].Success)
            {
                string last = said.Substring(said.LastIndexOfAny(new[] { ' ', '-' }) + 1).ToLowerInvariant();
                bool right = m.Groups["right"].Success;
                switch (last)
                {
                    case "shift": was = right ? "Right Shift" : "Left Shift"; break;
                    case "ctrl": was = right ? "Right Ctrl" : "Left Ctrl"; break;
                    case "click": was = right ? "Right click" : "Click"; break;
                    case "comma": was = ","; break;
                    case "period": was = "."; break;
                    case "slash": was = "/"; break;
                    case "semicolon": was = ";"; break;
                    case "quote": was = "'"; break;
                    default: was = char.ToUpperInvariant(last[0]) + last.Substring(1); break;
                }
            }
            string now = Now(was);
            return now == was ? said : Like(said, Label(now));
        }

        /// <summary>Several keys that go by one name: that still holds as long as none has moved.</summary>
        string Row(string said, string between, params string[] keys)
        {
            bool same = true;
            foreach (string key in keys) same &= Now(key) == key;
            if (same) return said;
            var now = Array.ConvertAll(keys, key => Label(Now(key)));
            string row = string.Join(Array.Exists(now, key => key.Length > 1) ? " " : between, now);
            return said == said.ToUpperInvariant() ? row.ToUpperInvariant() : row;
        }

        /// <summary>In capitals if the word it replaces was, and without any if that had none.</summary>
        static string Like(string said, string now) =>
            said.Length == 1 || now.Length == 1 ? now : said == said.ToUpperInvariant() ? now.ToUpperInvariant() : char.IsLower(said[0]) ? now.ToLowerInvariant() : now;

        /// <summary>What to call a key in a sentence. What's between brackets is drawn as a key, so those need a name.</summary>
        public static string Label(string key) => key == null ? "-" : key == "[" ? "Left bracket" : key == "]" ? "Right bracket" : key;

        // ------------------------------------------------------------------ kept

        /// <summary>None of these signs is on a key that has a name here.</summary>
        internal const char Next = '|', Goes = '>', Game = '~', Has = ':';

        internal string Save()
        {
            var text = new StringBuilder();
            foreach (var pair in moved) text.Append(text.Length > 0 ? Next.ToString() : "").Append(pair.Key).Append(Goes).Append(pair.Value);
            return text.ToString();
        }

        /// <summary>Leaves out what isn't a key, and what can't be: two things on one.</summary>
        internal static Keymap Load(string text)
        {
            var map = new Keymap();
            foreach (string pair in text.Split(Next))
            {
                int at = pair.IndexOf(Goes);
                if (at < 0) continue;
                string key = pair.Substring(0, at), to = pair.Substring(at + 1);
                if (key != to && Knows(key) && Knows(to) && !map.moved.ContainsKey(key) && !map.moved.ContainsValue(to)) map.moved[key] = to;
            }
            return map;
        }

        public override string ToString() => Save();
    }

    /// <summary>A player's own keys in every game, by the game's name. The Profile keeps them.</summary>
    public sealed class Keymaps
    {
        readonly Dictionary<string, Keymap> games = new Dictionary<string, Keymap>();

        public Keymap Of(string game)
        {
            if (!games.TryGetValue(game, out var map)) games[game] = map = new Keymap();
            return map;
        }

        public string Save()
        {
            var text = new StringBuilder();
            foreach (var game in games)
                if (!game.Value.Empty) text.Append(text.Length > 0 ? Keymap.Game.ToString() : "").Append(game.Key).Append(Keymap.Has).Append(game.Value.Save());
            return text.ToString();
        }

        public static Keymaps Load(string text)
        {
            var all = new Keymaps();
            foreach (string game in text.Split(Keymap.Game))
            {
                int at = game.IndexOf(Keymap.Has);
                if (at > 0) all.games[game.Substring(0, at)] = Keymap.Load(game.Substring(at + 1));
            }
            return all;
        }
    }
}
