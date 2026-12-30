using System;
using System.Collections.Generic;

namespace Den.Sim
{
    /// <summary>
    /// Some of the mini-games, by number: one bit each. A single ulong isn't enough, there are more than 64 of them, and C# shifts round
    /// and round: 1ul &lt;&lt; 64 is 1ul &lt;&lt; 0. A game there's no room for throws, rather than standing for another one.
    /// </summary>
    public readonly struct GameSet : IEquatable<GameSet>
    {
        /// <summary>How many games there's room for. For more: another ulong.</summary>
        public const int Most = 128;

        readonly ulong low, high;

        GameSet(ulong low, ulong high) { this.low = low; this.high = high; }

        /// <summary>The first so many games.</summary>
        public static GameSet First(int games)
        {
            if (games < 0 || games > Most) throw new ArgumentOutOfRangeException(nameof(games), games, "GameSet has no room for that many");
            return games <= 64 ? new GameSet(Ones(games), 0ul) : new GameSet(ulong.MaxValue, Ones(games - 64));
        }
        static ulong Ones(int n) => n == 64 ? ulong.MaxValue : (1ul << n) - 1ul;

        /// <summary>Just this one.</summary>
        public static GameSet Only(int game)
        {
            if (game < 0 || game >= Most) throw new ArgumentOutOfRangeException(nameof(game), game, "GameSet has no room for that one");
            return game < 64 ? new GameSet(1ul << game, 0ul) : new GameSet(0ul, 1ul << game - 64);
        }

        public bool Has(int game) => !(this & Only(game)).Empty;
        public bool Empty => (low | high) == 0ul;
        public int Count => Bits(low) + Bits(high);
        static int Bits(ulong v) { int n = 0; for (; v != 0; v &= v - 1) n++; return n; }

        /// <summary>These, but none of those.</summary>
        public GameSet Without(GameSet those) => new GameSet(low & ~those.low, high & ~those.high);

        public static GameSet operator &(GameSet a, GameSet b) => new GameSet(a.low & b.low, a.high & b.high);
        public static GameSet operator |(GameSet a, GameSet b) => new GameSet(a.low | b.low, a.high | b.high);
        public static GameSet operator ^(GameSet a, GameSet b) => new GameSet(a.low ^ b.low, a.high ^ b.high);

        public static bool operator ==(GameSet a, GameSet b) => a.low == b.low && a.high == b.high;
        public static bool operator !=(GameSet a, GameSet b) => !(a == b);
        public bool Equals(GameSet other) => this == other;
        public override bool Equals(object other) => other is GameSet set && this == set;
        public override int GetHashCode() => unchecked(low.GetHashCode() * 397 ^ high.GetHashCode());
        public override string ToString()
        {
            var games = new List<int>();
            for (int i = 0; i < Most; i++) if (Has(i)) games.Add(i);
            return "{" + string.Join(",", games) + "}";
        }

        // ------------------------------------------------------------------ on the line

        /// <summary>How many floats it travels in: they carry 24 bits exactly, and get 16.</summary>
        public const int Floats = Most / 16;

        /// <summary>16 bits of it, of the games from 16 * i on.</summary>
        public int Part(int i) => (int)((i < 4 ? low >> 16 * i : high >> 16 * (i - 4)) & 0xFFFFul);

        public void Write(List<float> to) { for (int i = 0; i < Floats; i++) to.Add(Part(i)); }

        public static GameSet Read(float[] from, ref int at)
        {
            ulong low = 0ul, high = 0ul;
            for (int i = 0; i < Floats; i++)
            {
                float v = from[at++];
                ulong part = v >= 0f && v < 65536f ? (ulong)v : 0ul;
                if (i < 4) low |= part << 16 * i; else high |= part << 16 * (i - 4);
            }
            return new GameSet(low, high);
        }
    }
}
