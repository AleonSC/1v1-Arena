namespace Den.Sim
{
    /// <summary>
    /// Which mini-games everyone wants to play: GameSet.Most games at most. It's counted for the two who hold the controllers of
    /// one TV: their match can only start once both want exactly the same ones, and have said that they're ready.
    /// </summary>
    public sealed class Ballot
    {
        public readonly GameSet[] Picks = new GameSet[Party.Most];
        /// <summary>How many games there are.</summary>
        public int Games;
        /// <summary>Whose picks count, by number in the room. Blue: -1 if there's nobody else who has a say. A bot hasn't.</summary>
        public int Red, Blue = -1;

        public bool Two => Blue >= 0;
        public GameSet All => GameSet.First(Games);
        public bool Has(int player, int game) => player >= 0 && Picks[player].Has(game);
        public void Flip(int player, int game) => Picks[player] ^= GameSet.Of(game);
        public void Set(int player, GameSet picks) => Picks[player] = picks & All;
        public int Other(int player) => player == Red ? Blue : Red;
        public void Copy(int player) => Picks[player] = Picks[Other(player)];

        /// <summary>The games only one of them wants.</summary>
        public GameSet Apart => Two ? (Picks[Red] ^ Picks[Blue]) & All : default;
        public bool Agreed => !(Picks[Red] & All).None && Apart.None;
        /// <summary>What a match would be made of.</summary>
        public GameSet Both => (Two ? Picks[Red] & Picks[Blue] : Picks[Red]) & All;

        /// <summary>The most that Terms can be: a float carries it exactly.</summary>
        public const int MostTerms = (1 << 20) - 1;

        /// <summary>
        /// A number for the match as it would be now: other games, players or rules make another one. Players say they're ready for that number,
        /// so they never are for something they haven't seen. to: how many wins. wild: whether the Handoff may turn up. Never 0.
        /// </summary>
        public int Terms(int to, bool wild)
        {
            ulong hash = 14695981039346656037; // FNV-1a, but by whole numbers
            void Add(ulong v) => hash = unchecked((hash ^ v) * 1099511628211);
            for (int part = 0; part < Parts; part++) Add(Bits(Both, part));
            Add((ulong)to); Add(wild ? 1ul : 0ul); Add((ulong)Red); Add((ulong)(Blue + 1));
            return 1 + (int)((hash ^ hash >> 32) % MostTerms);
        }

        // Floats carry 24 bits exactly, so a set of games travels in six parts: three for each half of it.
        public const int Parts = 6;
        static ulong Bits(GameSet games, int part) => (part < 3 ? games.Low : games.High) >> 22 * (part % 3) & 0x3FFFFFul;
        public static float Part(GameSet games, int part) => Bits(games, part);
        public static GameSet Join(float a, float b, float c, float d, float e, float f) =>
            new GameSet(One(a) | One(b) << 22 | One(c) << 44, One(d) | One(e) << 22 | One(f) << 44);
        static ulong One(float part) => part >= 0f && part < 4194304f ? (ulong)part : 0ul;
    }
}
