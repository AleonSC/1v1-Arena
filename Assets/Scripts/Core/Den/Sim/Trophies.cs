using System.Globalization;
using System.IO;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// The trophies in the attic: one for the first match somebody has won online, against another player, and one more for every so many. Bots don't count. Whose house it is can move them
    /// about, and everybody who comes by sees them. What isn't won yet stands there under a sheet, and what's new stays under it until its owner gets up there.
    /// </summary>
    public sealed class Trophies
    {
        public const int Count = Floor.Stands;
        /// <summary>The one that wears their own clothes: it's made for the stand in the middle.</summary>
        public const int Statue = Count - 1;
        /// <summary>How many matches have to be won online for each.</summary>
        public static readonly int[] Wins = { 1, 5, 10, 25, 50, 75, 100, 150, 250 };
        public static readonly string[] Names = { "Beginner's Luck", "High Five", "Juice Box Hero", "Sore Thumbs", "Winged Kick", "Loudest Winner", "The Big One", "Heavy Is the Head", "You, in Gold" };
        /// <summary>How many bytes the other machine gets to hear.</summary>
        public const int Size = 2 + 2 + Count;

        /// <summary>How many matches they've won online. More than the last one needs doesn't matter here.</summary>
        public int Won;
        /// <summary>Which trophy stands in each of the places: see Floor.StandAt.</summary>
        public readonly byte[] Place = new byte[Count];
        int seen; // a bit for each that has been unveiled

        public Trophies() { for (int i = 0; i < Count; i++) Place[i] = (byte)i; }

        public bool Has(int trophy) => Won >= Wins[trophy];
        /// <summary>It has been won, and the sheet is off.</summary>
        public bool Shows(int trophy) => Has(trophy) && (seen >> trophy & 1) != 0;
        /// <summary>How many more matches it takes.</summary>
        public int Left(int trophy) => Mathf.Max(0, Wins[trophy] - Won);
        /// <summary>The first of those that have been won and still are under their sheet, or -1.</summary>
        public int Waiting { get { for (int i = 0; i < Count; i++) if (Has(i) && !Shows(i)) return i; return -1; } }
        /// <summary>The next one to win, or -1: they have them all.</summary>
        public int Next { get { for (int i = 0; i < Count; i++) if (!Has(i)) return i; return -1; } }

        public void Unveil(int trophy) { if (Has(trophy)) seen |= 1 << trophy; }
        /// <summary>Where a trophy stands.</summary>
        public int At(int trophy) => System.Array.IndexOf(Place, (byte)trophy);

        /// <summary>The trophy that stands at one place goes to another, and whatever was there comes back. Only one that can be seen can be picked up.</summary>
        public bool Move(int from, int to)
        {
            if (from < 0 || to < 0 || from >= Count || to >= Count || from == to || !Shows(Place[from])) return false;
            byte was = Place[from]; Place[from] = Place[to]; Place[to] = was;
            return true;
        }

        /// <summary>How large a trophy is at a place, next to how it's made: the one in the middle has room for a big one, and the boxes don't.</summary>
        public static float Scale(int trophy, int place) => trophy == Statue ? place == Statue ? 1f : 0.30f : place == Statue ? 2.1f : 1.12f;

        static bool Fits(byte[] place)
        {
            int all = 0;
            foreach (byte p in place) if (p < Count) all |= 1 << p;
            return all == (1 << Count) - 1;
        }

        public string Save()
        {
            string s = "1|" + seen.ToString(CultureInfo.InvariantCulture);
            foreach (byte p in Place) s += "|" + p.ToString(CultureInfo.InvariantCulture);
            return s;
        }

        /// <summary>won: that's in their record, not in here.</summary>
        public static Trophies Load(string text, int won)
        {
            var t = new Trophies { Won = won };
            var p = (text ?? "").Split('|');
            if (p.Length != 2 + Count || p[0] != "1" || !int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int seen)) return t;
            var place = new byte[Count];
            for (int i = 0; i < Count; i++) if (!byte.TryParse(p[2 + i], NumberStyles.Integer, CultureInfo.InvariantCulture, out place[i])) return t;
            if (!Fits(place)) return t;
            place.CopyTo(t.Place, 0);
            t.seen = seen & (1 << Count) - 1;
            return t;
        }

        public void Write(BinaryWriter w)
        {
            w.Write((ushort)Mathf.Clamp(Won, 0, 65535));
            w.Write((ushort)seen);
            w.Write(Place);
        }

        public static Trophies Read(BinaryReader r)
        {
            var t = new Trophies { Won = r.ReadUInt16(), seen = r.ReadUInt16() & (1 << Count) - 1 };
            var place = r.ReadBytes(Count);
            if (place.Length == Count && Fits(place)) place.CopyTo(t.Place, 0);
            return t;
        }
    }
}
