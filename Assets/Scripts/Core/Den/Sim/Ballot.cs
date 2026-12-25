namespace Den.Sim
{
    /// <summary>
    /// Which mini-games each player wants to play: one bit each, 64 games at most. A match can only start once both want exactly the same ones.
    /// </summary>
    public sealed class Ballot
    {
        public readonly ulong[] Picks = new ulong[2];
        /// <summary>How many games there are, and whether the second player has a say: a bot hasn't.</summary>
        public int Games;
        public bool Two;

        public ulong All => Games >= 64 ? ulong.MaxValue : (1ul << Games) - 1ul;
        public bool Has(int player, int game) => (Picks[player] >> game & 1ul) != 0;
        public void Flip(int player, int game) => Picks[player] ^= 1ul << game;
        public void Set(int player, ulong picks) => Picks[player] = picks & All;
        public void Copy(int player) => Picks[player] = Picks[1 - player];

        /// <summary>The games only one of them wants.</summary>
        public ulong Apart => Two ? (Picks[0] ^ Picks[1]) & All : 0ul;
        public bool Agreed => (Picks[0] & All) != 0 && Apart == 0;
        /// <summary>What a match would be made of.</summary>
        public ulong Both => (Two ? Picks[0] & Picks[1] : Picks[0]) & All;

        public static int Count(ulong bits)
        {
            int n = 0;
            for (; bits != 0; bits &= bits - 1) n++;
            return n;
        }

        // Floats carry 24 bits exactly, so a set of games travels in three parts.
        public const int Parts = 3;
        public static float Part(ulong bits, int part) => bits >> 22 * part & 0x3FFFFFul;
        public static ulong Join(float a, float b, float c) => One(a) | One(b) << 22 | One(c) << 44;
        static ulong One(float part) => part >= 0f && part < 4194304f ? (ulong)part : 0ul;
    }
}
