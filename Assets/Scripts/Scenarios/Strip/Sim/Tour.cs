namespace Strip.Sim
{
    /// <summary>
    /// Where the runs of a match are held. Every place has a song of its own (its bars are in Chart.cs, the band is in StripSongs.cs), and
    /// no two runs of a match are in the same one: there are as many as a match can have runs.
    /// </summary>
    public static class Tour
    {
        /// <summary>The number of a place is also the number of its song.</summary>
        public const int Desert = 0, City = 1, Beach = 2, Lake = 3, Blossom = 4, Places = 5;

        /// <summary>For the caption at the start of a run.</summary>
        public static readonly string[] Where = { "LAST CHANCE, SUNDOWN", "DOWNTOWN, MIDNIGHT", "OCEAN DRIVE, HIGH NOON", "FROZEN LAKE, POLAR NIGHT", "BLOSSOM PASS, DAYBREAK" };
        public static readonly string[] Songs = { "GASOLINE SERMON", "NEON HEARTBEAT", "SURF THE GEARBOX", "BLACK ICE", "PETAL TO THE METAL" };

        /// <summary>The place of a run. The same from the same seed on every machine. seed: 1 and up.</summary>
        public static int At(int seed, int run)
        {
            var order = new int[Places];
            for (int i = 0; i < Places; i++) order[i] = i;
            if (seed > 0)
            {
                var dice = new Dice(seed);
                for (int i = Places - 1; i > 0; i--)
                {
                    int k = (int)(dice.Next() * (i + 1));
                    (order[i], order[k]) = (order[k], order[i]);
                }
            }
            return order[(run % Places + Places) % Places];
        }

        /// <summary>The first seed from this one on that doesn't begin in the place the last match ended in. last: -1 if there was none.</summary>
        public static int Fresh(int seed, int last)
        {
            while (At(seed, 0) == last) seed++;
            return seed;
        }
    }
}
