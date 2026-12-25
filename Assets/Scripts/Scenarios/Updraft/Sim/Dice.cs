namespace Fold.Sim
{
    /// <summary>Random numbers that come out the same on every machine.</summary>
    public struct Dice
    {
        uint state;
        public Dice(int seed, uint what)
        {
            state = (uint)seed * 2654435761u + what * 40503u + 77u;
            if (state == 0) state = 1;
            for (int i = 0; i < 8; i++) Roll();
        }

        /// <summary>0 up to, but not quite, 1.</summary>
        public float Roll()
        {
            state ^= state << 13; state ^= state >> 17; state ^= state << 5;
            return (state & 0xffffff) / 16777216f;
        }
        public float Roll(float from, float to) => from + (to - from) * Roll();
        public int Pick(int count) => (int)(Roll() * count);
    }
}
