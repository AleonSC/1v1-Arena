using System;

namespace Den.Sim
{
    /// <summary>
    /// Some of the mini-games: one bit each, 128 games at most. It's its own type rather than a ulong because a shift by 64 or more starts
    /// again from the first bit without a word: with more than 64 games, picking the 65th picked the first one as well.
    /// </summary>
    public readonly struct GameSet : IEquatable<GameSet>
    {
        /// <summary>The most games there can be. For more, it needs another half, and Ballot more parts.</summary>
        public const int Most = 128;

        /// <summary>The first 64 games, and the others.</summary>
        public readonly ulong Low, High;
        public GameSet(ulong low, ulong high) { Low = low; High = high; }

        /// <summary>One game.</summary>
        public static GameSet Of(int game)
        {
            if (game < 0 || game >= Most) throw new ArgumentOutOfRangeException(nameof(game), game, $"A GameSet holds {Most} games");
            return game < 64 ? new GameSet(1ul << game, 0ul) : new GameSet(0ul, 1ul << game - 64);
        }

        /// <summary>The first so many games.</summary>
        public static GameSet First(int games)
        {
            if (games < 0 || games > Most) throw new ArgumentOutOfRangeException(nameof(games), games, $"A GameSet holds {Most} games");
            return new GameSet(Ones(games), Ones(games - 64));
        }
        static ulong Ones(int bits) => bits >= 64 ? ulong.MaxValue : bits <= 0 ? 0ul : (1ul << bits) - 1ul;

        public bool Has(int game) => game >= 0 && game < Most && ((game < 64 ? Low >> game : High >> game - 64) & 1ul) != 0;
        public bool None => (Low | High) == 0ul;
        public int Count
        {
            get
            {
                int n = 0;
                for (ulong bits = Low; bits != 0; bits &= bits - 1) n++;
                for (ulong bits = High; bits != 0; bits &= bits - 1) n++;
                return n;
            }
        }

        public static GameSet operator &(GameSet a, GameSet b) => new GameSet(a.Low & b.Low, a.High & b.High);
        public static GameSet operator |(GameSet a, GameSet b) => new GameSet(a.Low | b.Low, a.High | b.High);
        public static GameSet operator ^(GameSet a, GameSet b) => new GameSet(a.Low ^ b.Low, a.High ^ b.High);
        public static GameSet operator ~(GameSet a) => new GameSet(~a.Low, ~a.High);
        public static bool operator ==(GameSet a, GameSet b) => a.Low == b.Low && a.High == b.High;
        public static bool operator !=(GameSet a, GameSet b) => !(a == b);
        public bool Equals(GameSet other) => this == other;
        public override bool Equals(object other) => other is GameSet set && this == set;
        public override int GetHashCode() => unchecked(Low.GetHashCode() * 397 ^ High.GetHashCode());
        public override string ToString() => $"{High:X16}{Low:X16}";
    }
}
