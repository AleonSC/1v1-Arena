using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Den.Sim
{
    /// <summary>
    /// A copy of all that a player has, as text: a line for each thing, by the name it's saved under. Lines that this version of the game knows nothing about stay in it.
    /// Where it's kept, and when, is in Core/Den/Keeper.cs.
    /// </summary>
    public sealed class Keepsake
    {
        const string First = "1v1 Arena 1", Last = "end";

        /// <summary>When it was written. A later one is always higher.</summary>
        public long Stamp;
        public readonly SortedDictionary<string, string> Lines = new SortedDictionary<string, string>(System.StringComparer.Ordinal);

        public string Save()
        {
            var s = new StringBuilder(First).Append('\n').Append(Stamp.ToString(CultureInfo.InvariantCulture)).Append('\n');
            foreach (var l in Lines) s.Append(l.Key).Append('=').Append(l.Value.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\r", "\\r")).Append('\n');
            return s.Append(Last).Append('\n').ToString();
        }

        /// <summary>Null if it isn't one, or not all of it is there.</summary>
        public static Keepsake Load(string text)
        {
            var rows = (text ?? "").Replace("\r", "").TrimEnd('\n').Split('\n');
            if (rows.Length < 3 || rows[0] != First || rows[rows.Length - 1] != Last || !long.TryParse(rows[1], NumberStyles.None, CultureInfo.InvariantCulture, out long stamp)) return null;
            var k = new Keepsake { Stamp = stamp };
            for (int i = 2; i < rows.Length - 1; i++)
            {
                int cut = rows[i].IndexOf('=');
                if (cut > 0) k.Lines[rows[i].Substring(0, cut)] = Plain(rows[i].Substring(cut + 1));
            }
            return k;
        }

        static string Plain(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            var to = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] != '\\' || i + 1 == s.Length) { to.Append(s[i]); continue; }
                char c = s[++i];
                to.Append(c == 'n' ? '\n' : c == 'r' ? '\r' : c);
            }
            return to.ToString();
        }

        /// <summary>
        /// Whether the copy counts, and not what this install of the game has. own: when that was last copied, or 0 if it never was. bare: nobody has played here yet.
        /// What somebody has played for and never copied is never given up for something else.
        /// </summary>
        public bool Counts(long own, bool bare) => own > 0 ? Stamp > own : bare;
    }
}
