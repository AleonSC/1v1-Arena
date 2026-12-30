using System;
using System.Collections.Generic;

namespace Den.Sim
{
    /// <summary>
    /// The album with the boombox's tapes, without what's on them (that's Soundtracks.cs): how its pages turn, and which tapes somebody has.
    /// The first round of a game that they win, no matter against whom, gets them that game's music.
    /// </summary>
    public static class TapeBook
    {
        /// <summary>A page has three across and five down. Two of them lie open.</summary>
        public const int Across = 3, Down = 5, Page = Across * Down, Spread = Page * 2;

        public static int Spreads(int count) => Math.Max(1, (count + Spread - 1) / Spread);

        /// <summary>The one next to it on the open pages, or on the next two.</summary>
        public static int Next(int from, int x, int y, int count)
        {
            if (count <= 0) return 0;
            int spread = from / Spread, k = from % Spread, across = k / Page * Across + k % Across + x, down = Math.Max(0, Math.Min(Down - 1, k % Page / Across + y));
            if (across < 0) { if (spread == 0) return from; spread--; across = Across * 2 - 1; }
            if (across >= Across * 2) { if (spread + 1 >= Spreads(count)) return from; spread++; across = 0; }
            int to = spread * Spread + across / Across * Page + down * Across + across % Across;
            if (to < count) return to;
            // Nothing there: on the last pages that's the last one, unless they only wanted to go down from it.
            return y > 0 && x == 0 ? from : count - 1;
        }

        /// <summary>How often the button has to be pressed to get from one tape to another. Everybody in the room presses the same one, and all that's kept is how often. count: with "off".</summary>
        public static int Presses(int now, int to, int count) => ((to - now) % count + count) % count;

        /// <summary>game: its type's name, or null for a tape that everybody has.</summary>
        public static bool Has(Record of, string game) => game == null || of.Of(Need.Win, game) > 0;

        /// <summary>Those of these games whose music is theirs now and wasn't before, each once.</summary>
        public static List<string> New(Record before, Record now, IEnumerable<string> games)
        {
            var got = new List<string>();
            foreach (string g in games) if (g != null && Has(now, g) && !Has(before, g) && !got.Contains(g)) got.Add(g);
            return got;
        }
    }
}
