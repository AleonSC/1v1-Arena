namespace Den.Sim
{
    /// <summary>
    /// Which mini-games everyone wants to play: a GameSet for each of them. It's counted for the two who hold the controllers of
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
        public void Flip(int player, int game) => Picks[player] ^= GameSet.Only(game);
        public void Set(int player, GameSet picks) => Picks[player] = picks & All;
        public int Other(int player) => player == Red ? Blue : Red;
        public void Copy(int player) => Picks[player] = Picks[Other(player)];

        /// <summary>The games only one of them wants.</summary>
        public GameSet Apart => Two ? (Picks[Red] ^ Picks[Blue]) & All : default;
        public bool Agreed => !(Picks[Red] & All).Empty && Apart.Empty;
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
            var both = Both;
            for (int i = 0; i < GameSet.Floats; i++) Add((ulong)both.Part(i));
            Add((ulong)to); Add(wild ? 1ul : 0ul); Add((ulong)Red); Add((ulong)(Blue + 1));
            return 1 + (int)((hash ^ hash >> 32) % MostTerms);
        }
    }
}
