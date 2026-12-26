using System;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// War: half the deck each, and both turn over their top card. The higher one takes both; if they're the same it's war: three more face
    /// down, and one that counts. Once through the deck, and whoever has taken the most cards wins. Nobody decides anything, so all there is
    /// to know is how it was shuffled and how often somebody has turned one over.
    /// </summary>
    public sealed class War : CardGame
    {
        public const int Each = Cards / 2;
        /// <summary>How long you can look at what they've turned over before it's taken away.</summary>
        const float Look = 1.1f;

        readonly int[] used = new int[2];
        readonly sbyte[] taker = new sbyte[Cards];
        readonly byte[] level = new byte[Cards];
        readonly int[] has = new int[2];
        int from;          // the first card of each pile that's in the battle going on, or that has just ended
        bool open, ended;  // there's a battle on, or it's over and still lies there

        public override int Turn => (First + Count) & 1;
        public override bool Over => ended && used[0] == Each && used[1] == Each;
        public override int Far => 0;
        public override int Offers(int hover) => 1;
        public override int Offer(int hover, int i) => 0;
        public override float Pause => Count == 0 ? 0.7f : ended ? Look + 0.35f : (Count & 1) == 0 ? 1.0f : 0.4f;
        public override float Suspense => Over ? Look : 0f;
        public override int Points(int side) => has[side];
        public override int Tally(int side, float clock) => ended && clock < Look ? has[side] - (Took == side ? 2 * (used[0] - from) : Took < 0 ? used[0] - from : 0) : has[side];

        static int Mine(int side, int k) => k * 2 + side;
        int Card(int side, int k) => Order[Mine(side, k)];

        /// <summary>They're the same: it's war, and how many times over.</summary>
        public int Wars => open && used[0] == used[1] ? (used[0] - from + 3) / 4 : 0;
        /// <summary>The battle that lies there is over, who has won it (-1: nobody, and they ran out of cards) and how many cards.</summary>
        public bool Ended => ended;
        public int Took => ended ? taker[Card(0, from)] == taker[Card(1, from)] ? taker[Card(0, from)] : -1 : -1;
        public int Taken => ended ? 2 * (used[0] - from) : 0;

        public override void Clear(int first, int seed)
        {
            First = first & 1; Count = 0; Winner = -1;
            used[0] = used[1] = has[0] = has[1] = from = 0;
            open = ended = false;
            for (int c = 0; c < Cards; c++) taker[c] = -1;
            Shuffle(seed);
        }

        public override bool Fits(int move) => move == 0 && !Over;

        public override bool Play(int move)
        {
            if (!Fits(move)) return false;
            int side = Turn;
            if (ended) { ended = false; from = used[0]; }
            // One card, or three and one: as many as there are.
            used[side] += open && used[side] > from ? Mathf.Min(4, Each - used[side]) : 1;
            Count++;
            if (used[0] != used[1]) return true; // now the other one
            int a = High(Card(0, used[0] - 1)), b = High(Card(1, used[1] - 1));
            open = a == b && used[0] < Each;
            if (open) return true;
            ended = true;
            for (int k = from; k < used[0]; k++)
                for (int s = 0; s < 2; s++) Take(Card(s, k), a > b ? 0 : b > a ? 1 : s);
            if (Over) Winner = has[0] > has[1] ? 0 : has[1] > has[0] ? 1 : -1;
            return true;
        }

        void Take(int card, int by) { taker[card] = (sbyte)by; level[card] = (byte)has[by]++; }

        public override int Think(int skill, System.Random dice) => 0;

        // ------------------------------------------------------------------ where everything lies

        public override Vector3 Reach(int side, int hover) => Pile(side) + Vector3.up * 0.045f;
        public override int Touch(int side, int card) => (Place[card] & 1) == side && Place[card] / 2 >= used[side] ? 0 : -1;
        static Vector3 Pile(int side) => Spot(side, -0.165f, 0.10f);

        public override void Arrange(float clock, Lie[] all)
        {
            // The two rows of a war lie across from each other, from side 0's left to their right.
            int most = Mathf.Max(used[0], used[1]) - from - 1;
            float wide = most / 4 * 0.095f, step = wide > 0.34f ? 0.34f / wide : 1f;
            for (int i = 0; i < Cards; i++)
            {
                int c = Order[i], side = i & 1, k = i / 2, n = k - from;
                bool there = n >= 0 && (taker[c] < 0 || ended && clock < Look);
                if (k >= used[side]) all[c] = Piled(Pile(side), Each - 1 - k, side);
                else if (there)
                {
                    bool counts = n % 4 == 0 || k == used[side] - 1; // the last one does, even if there weren't three to go below it
                    float along = (n / 4 * 0.095f + (n % 4) * 0.021f) * step - wide * step * 0.5f;
                    all[c] = Flat(Spot(side, -0.050f, side == 0 ? along : -along, 0.0008f * n), side, counts);
                }
                else if (taker[c] >= 0) all[c] = Piled(Spot(taker[c], -0.165f, -0.12f), level[c], taker[c]);
            }
        }

        // ------------------------------------------------------------------ for the other machines

        public override void Save(byte[] to) { Put(to, 0, (ulong)Seed, 2); to[2] = (byte)First; to[3] = (byte)Count; }

        public override void Load(byte[] from_)
        {
            int count = from_[3];
            Clear(from_[2], (int)Get(from_, 0, 2));
            while (Count < count && Play(0)) { }
        }
    }
}
