namespace Den.Sim
{
    /// <summary>
    /// Which mini-games each player wants to play: one bit each. A match can only start once both want exactly the same ones.
    /// </summary>
    public sealed class Ballot
    {
        public readonly uint[] Picks = new uint[2];
        /// <summary>How many games there are, and whether the second player has a say: a bot hasn't.</summary>
        public int Games;
        public bool Two;

        public uint All => Games >= 32 ? uint.MaxValue : (1u << Games) - 1u;
        public bool Has(int player, int game) => (Picks[player] >> game & 1u) != 0;
        public void Flip(int player, int game) => Picks[player] ^= 1u << game;
        public void Set(int player, uint picks) => Picks[player] = picks & All;
        public void Copy(int player) => Picks[player] = Picks[1 - player];

        /// <summary>The games only one of them wants.</summary>
        public uint Apart => Two ? (Picks[0] ^ Picks[1]) & All : 0u;
        public bool Agreed => (Picks[0] & All) != 0 && Apart == 0;
        /// <summary>What a match would be made of.</summary>
        public uint Both => (Two ? Picks[0] & Picks[1] : Picks[0]) & All;

        public static int Count(uint bits)
        {
            int n = 0;
            for (; bits != 0; bits &= bits - 1) n++;
            return n;
        }

        // Floats carry 24 bits exactly, so a set of games travels as two halves.
        public static float Low(uint bits) => bits & 0xFFFFu;
        public static float High(uint bits) => bits >> 16;
        public static uint Join(float low, float high) => (uint)low & 0xFFFFu | ((uint)high & 0xFFFFu) << 16;
    }
}
