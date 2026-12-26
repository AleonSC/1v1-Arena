using System;

namespace Den.Sim
{
    /// <summary>
    /// Reversi: a disc has to catch some of the other side's between itself and another one of yours, and those are turned over. Whoever
    /// can't do that sits out. Whoever has more discs when nobody can wins. A place is row * 8 + column: the rows run from side 0 to
    /// side 1, the columns from the wall into the room.
    /// </summary>
    public sealed class Flip : TableGame
    {
        public const int Side = 8, Cells = Side * Side;
        const ulong NotLast = 0x7F7F7F7F7F7F7F7Ful, NotFirst = 0xFEFEFEFEFEFEFEFEul; // columns

        readonly ulong[] discs = new ulong[2];
        ulong open; // where whoever's turn it is can go
        int turn;
        /// <summary>Where the last disc went, or -1.</summary>
        public int Last { get; private set; } = -1;

        public override int Turn => turn;
        public override bool Over => open == 0;
        public override int Far => Cells - 1;
        public override float Pause => 0.55f;

        static ulong Bit(int cell) => 1ul << cell;

        /// <summary>Whose disc is there: 0, 1, or -1.</summary>
        public int At(int cell) => (discs[0] & Bit(cell)) != 0 ? 0 : (discs[1] & Bit(cell)) != 0 ? 1 : -1;
        public override int Points(int side) => Bits(discs[side]);
        public override bool Fits(int move) => move >= 0 && move < Cells && (open & Bit(move)) != 0;

        static int Bits(ulong v) { int n = 0; for (; v != 0; v &= v - 1) n++; return n; }

        public override void Clear(int first, int seed)
        {
            First = turn = first & 1; Count = 0; Winner = Last = -1;
            discs[0] = Bit(3 * Side + 4) | Bit(4 * Side + 3);
            discs[1] = Bit(3 * Side + 3) | Bit(4 * Side + 4);
            open = Open(discs[turn], discs[turn ^ 1]);
        }

        static ulong Step(ulong b, int way)
        {
            switch (way)
            {
                case 0: return (b & NotLast) << 1;
                case 1: return (b & NotFirst) >> 1;
                case 2: return b << 8;
                case 3: return b >> 8;
                case 4: return (b & NotLast) << 9;
                case 5: return (b & NotFirst) >> 9;
                case 6: return (b & NotFirst) << 7;
                default: return (b & NotLast) >> 7;
            }
        }

        static ulong Open(ulong mine, ulong theirs)
        {
            ulong free = ~(mine | theirs), all = 0;
            for (int way = 0; way < 8; way++)
            {
                ulong run = Step(mine, way) & theirs;
                for (int i = 0; i < 5 && run != 0; i++) run |= Step(run, way) & theirs;
                all |= Step(run, way) & free;
            }
            return all;
        }

        /// <summary>What a disc there would turn over.</summary>
        static ulong Turned(ulong mine, ulong theirs, int cell)
        {
            ulong all = 0;
            for (int way = 0; way < 8; way++)
            {
                ulong run = 0, at = Step(Bit(cell), way);
                while ((at & theirs) != 0) { run |= at; at = Step(at, way); }
                if ((at & mine) != 0) all |= run;
            }
            return all;
        }

        public override bool Play(int move)
        {
            if (!Fits(move)) return false;
            ulong turned = Turned(discs[turn], discs[turn ^ 1], move);
            discs[turn] |= turned | Bit(move);
            discs[turn ^ 1] &= ~turned;
            Last = move;
            Count++;
            turn ^= 1;
            Settle();
            return true;
        }

        /// <summary>Whose turn it really is, and whether it's over.</summary>
        void Settle()
        {
            open = Open(discs[turn], discs[turn ^ 1]);
            if (open == 0)
            {
                open = Open(discs[turn ^ 1], discs[turn]);
                if (open != 0) turn ^= 1; // they sit out
            }
            int ahead = Bits(discs[0]) - Bits(discs[1]);
            Winner = open != 0 || ahead == 0 ? -1 : ahead > 0 ? 0 : 1;
        }

        public override int Start(int side) => side == 0 ? 3 * Side + 3 : 4 * Side + 4;

        public override int Hint(int move, float left, Random dice)
        {
            if (left < 0.35f) return move;
            int n = dice.Next(Bits(open));
            for (int c = 0; c < Cells; c++) if (Fits(c) && n-- == 0) return c;
            return move;
        }

        // ------------------------------------------------------------------ somebody to play against

        // A corner is never turned over again. What's next to it gives it away.
        static readonly int[] Worth =
        {
            100, -20, 10,  5,  5, 10, -20, 100,
            -20, -50, -2, -2, -2, -2, -50, -20,
             10,  -2,  1,  1,  1,  1,  -2,  10,
              5,  -2,  1,  0,  0,  1,  -2,   5,
              5,  -2,  1,  0,  0,  1,  -2,   5,
             10,  -2,  1,  1,  1,  1,  -2,  10,
            -20, -50, -2, -2, -2, -2, -50, -20,
            100, -20, 10,  5,  5, 10, -20, 100,
        };
        static readonly int[] Order = Sorted();

        static int[] Sorted()
        {
            var all = new int[Cells];
            for (int i = 0; i < Cells; i++) all[i] = i;
            Array.Sort(all, (a, b) => Worth[a] != Worth[b] ? Worth[b] - Worth[a] : a - b);
            return all;
        }

        protected override int Try(int i) => i < Cells ? Order[i] : -1;
        protected override TableGame Twin() => new Flip();
        protected override void Copy(TableGame from)
        {
            var f = (Flip)from;
            discs[0] = f.discs[0]; discs[1] = f.discs[1]; open = f.open; turn = f.turn; Last = f.Last; Count = f.Count; First = f.First; Winner = f.Winner;
        }

        protected override int Judge()
        {
            int sum = 0;
            ulong mine = discs[turn], theirs = discs[turn ^ 1];
            for (int c = 0; c < Cells; c++) sum += (mine & Bit(c)) != 0 ? Worth[c] : (theirs & Bit(c)) != 0 ? -Worth[c] : 0;
            return sum + 6 * (Bits(open) - Bits(Open(theirs, mine)));
        }

        static readonly int[] Ahead = { 1, 2, 4 };
        static readonly float[] Wobble = { 70f, 25f, 3f };

        public override int Think(int skill, Random dice)
        {
            int left = Cells - Bits(discs[0] | discs[1]);
            return Best(skill == 2 && left <= 8 ? 8 : Ahead[skill], Wobble[skill], dice);
        }

        // ------------------------------------------------------------------ for the other machines

        public override void Save(byte[] to)
        {
            for (int side = 0; side < 2; side++) for (int i = 0; i < 8; i++) to[side * 8 + i] = (byte)(discs[side] >> 8 * i);
            to[16] = (byte)(First | turn << 1); to[17] = (byte)Count; to[18] = (byte)(Last + 1);
        }

        public override void Load(byte[] from)
        {
            for (int side = 0; side < 2; side++) { discs[side] = 0; for (int i = 0; i < 8; i++) discs[side] |= (ulong)from[side * 8 + i] << 8 * i; }
            discs[1] &= ~discs[0];
            First = from[16] & 1; turn = from[16] >> 1 & 1; Count = from[17]; Last = Math.Min((int)from[18], Cells) - 1;
            Settle();
        }
    }
}
