using System;

namespace Den.Sim
{
    /// <summary>
    /// Checkers, as it's played in America: men go forwards on the dark squares and jump over what's in their way, and on again if they
    /// can. Whoever can jump has to. On the far side a man becomes a king, who goes backwards too. Whoever can't move has lost.
    /// The 32 dark squares are numbered row by row from side 0. A move is square * 4 + way; every jump of a row of them is one.
    /// </summary>
    public sealed class Draughts : TableGame
    {
        public const int Side = 8, Squares = 32, Men = 12;
        /// <summary>This many moves without a man moved or anything taken, and it's a draw.</summary>
        public const int Patience = 50;

        readonly sbyte[] at = new sbyte[Squares]; // 1 a man of side 0, 2 a king, below zero side 1's
        readonly bool[] fits = new bool[Squares * 4];
        int turn, quiet;
        bool any, jumps;
        /// <summary>The one that has to go on jumping, or -1.</summary>
        public int Chain { get; private set; } = -1;
        /// <summary>The last move: from where, to where, and what was jumped over, or -1.</summary>
        public int From { get; private set; } = -1;
        public int To { get; private set; } = -1;
        public int Taken { get; private set; } = -1;

        public override int Turn => turn;
        public override bool Over => !any || quiet >= Patience;
        public override float Pause => 0.4f;
        /// <summary>A square of 64, and 64 times the one they've picked a piece up from, plus one.</summary>
        public override int Far => Side * Side * (Side * Side + 1) - 1;

        // Squares by their number, and by their place on the whole board (row * 8 + column).
        public static int Cell(int square) => square / 4 * Side + square % 4 * 2 + (square / 4 & 1);
        public static int Square(int cell) => cell < 0 || cell >= Side * Side || (cell / Side + cell % Side & 1) != 0 ? -1 : cell / Side * 4 + cell % Side / 2;

        static readonly int[] Next = Neighbours();

        static int[] Neighbours()
        {
            var all = new int[Squares * 4];
            for (int s = 0; s < Squares; s++)
                for (int way = 0; way < 4; way++)
                {
                    int row = Cell(s) / Side + (way < 2 ? 1 : -1), column = Cell(s) % Side + ((way & 1) == 0 ? -1 : 1);
                    all[s * 4 + way] = row < 0 || row >= Side || column < 0 || column >= Side ? -1 : Square(row * Side + column);
                }
            return all;
        }

        /// <summary>Whose piece is on a square: 0, 1, or -1. And whether it's a king.</summary>
        public int Who(int square) => at[square] > 0 ? 0 : at[square] < 0 ? 1 : -1;
        public bool King(int square) => at[square] == 2 || at[square] == -2;
        public int Left(int side) { int n = 0; foreach (var p in at) if (side == 0 ? p > 0 : p < 0) n++; return n; }
        /// <summary>How many they've taken.</summary>
        public override int Points(int side) => Math.Max(0, Men - Left(1 - side));

        public override bool Fits(int move) => move >= 0 && move < fits.Length && fits[move] && quiet < Patience;
        /// <summary>Whether whoever's turn it is can do something with this one.</summary>
        public bool Moves(int square) { for (int way = 0; way < 4; way++) if (square >= 0 && Fits(square * 4 + way)) return true; return false; }
        /// <summary>They have to jump.</summary>
        public bool Must => jumps;

        /// <summary>Where a move ends.</summary>
        public int End(int move)
        {
            int to = Next[move];
            return to >= 0 && at[to] != 0 ? Next[to * 4 + (move & 3)] : to;
        }

        public override void Clear(int first, int seed)
        {
            First = turn = first & 1; Count = quiet = 0; Winner = Chain = From = To = Taken = -1;
            for (int s = 0; s < Squares; s++) at[s] = (sbyte)(s < Men ? 1 : s >= Squares - Men ? -1 : 0);
            Settle();
        }

        /// <summary>What can be done now.</summary>
        void Settle()
        {
            jumps = false;
            for (int pass = 0; pass < 2; pass++) // the jumps first: if there are any, nothing else counts
            {
                any = false;
                for (int m = 0; m < fits.Length; m++)
                {
                    int s = m >> 2, way = m & 3, to = Next[m];
                    bool can = Who(s) == turn && (Chain < 0 || Chain == s) && to >= 0 && (King(s) || way < 2 == (turn == 0));
                    if (can && pass == 0) { int on = Next[to * 4 + way]; can = Who(to) == (turn ^ 1) && on >= 0 && at[on] == 0; }
                    else if (can) can = Chain < 0 && at[to] == 0;
                    fits[m] = can;
                    any |= can;
                }
                if (pass == 0 && any) { jumps = true; break; }
            }
            Winner = any ? -1 : turn ^ 1;
        }

        public override bool Play(int move)
        {
            if (!Fits(move)) return false;
            From = move >> 2; To = End(move); Taken = jumps ? Next[move] : -1;
            quiet = jumps || !King(From) ? 0 : quiet + 1;
            at[To] = at[From]; at[From] = 0;
            if (Taken >= 0) at[Taken] = 0;
            bool crowned = !King(To) && To / 4 == (turn == 0 ? Side - 1 : 0);
            if (crowned) at[To] = (sbyte)(turn == 0 ? 2 : -2);
            Count++;
            Chain = -1;
            if (Taken >= 0 && !crowned) // and on, if it can
            {
                Chain = To;
                Settle();
                if (jumps) return true;
                Chain = -1;
            }
            turn ^= 1;
            Settle();
            return true;
        }

        // ------------------------------------------------------------------ pointing

        /// <summary>What they point at: a square of 64, and the one they've picked a piece up from, or -1.</summary>
        public static int Pointed(int hover) => hover % (Side * Side);
        public static int Picked(int hover) => hover / (Side * Side) - 1;
        public static int Point(int cell, int picked) => cell + Side * Side * (picked + 1);

        public override int Start(int side) => side == 0 ? Cell(9) : Cell(22);

        public override int Aim(int hover)
        {
            int from = Square(Picked(hover)), to = Square(Pointed(hover));
            for (int way = 0; from >= 0 && way < 4; way++) if (Fits(from * 4 + way) && End(from * 4 + way) == to) return from * 4 + way;
            return -1;
        }

        public override int Hint(int move, float left, Random dice)
        {
            int from = Cell(move >> 2);
            if (left < 0.35f || Chain >= 0) return Point(left < 0.35f ? Cell(End(move)) : from, from);
            if (left < 0.65f) return Point(from, from);
            for (int i = 0; i < 9; i++) { int s = dice.Next(Squares); if (Moves(s)) return Point(Cell(s), -1); }
            return Point(from, -1);
        }

        // ------------------------------------------------------------------ somebody to play against

        protected override bool Restless => jumps;
        protected override TableGame Twin() => new Draughts();
        protected override void Copy(TableGame from)
        {
            var d = (Draughts)from;
            Array.Copy(d.at, at, Squares); Array.Copy(d.fits, fits, fits.Length);
            turn = d.turn; quiet = d.quiet; any = d.any; jumps = d.jumps; Chain = d.Chain; From = d.From; To = d.To; Taken = d.Taken; Count = d.Count; First = d.First; Winner = d.Winner;
        }

        protected override int Judge()
        {
            int sum = 0, all = 0;
            for (int s = 0; s < Squares; s++)
            {
                int who = Who(s);
                if (who < 0) continue;
                int row = who == 0 ? s / 4 : Side - 1 - s / 4, column = Cell(s) % Side;
                int worth = King(s) ? 160 + (row > 1 && row < 6 && column > 1 && column < 6 ? 12 : 0) : 100 + row * 3 + (row == 0 ? 10 : 0) + (column > 1 && column < 6 ? 3 : 0);
                sum += who == turn ? worth : -worth;
                all += worth;
            }
            return sum + sum * 300 / Math.Max(300, all); // the fewer there are, the more one of them counts: whoever is ahead swaps
        }

        static readonly int[] Ahead = { 1, 3, 6 };
        static readonly float[] Wobble = { 90f, 30f, 4f };

        public override int Think(int skill, Random dice) => Best(Ahead[skill], Wobble[skill], dice);

        // ------------------------------------------------------------------ for the other machines

        public override void Save(byte[] to)
        {
            for (int s = 0; s < Squares; s += 2) to[s / 2] = (byte)(at[s] + 2 | at[s + 1] + 2 << 4);
            to[16] = (byte)(First | turn << 1); to[17] = (byte)Count; to[18] = (byte)quiet;
            to[19] = (byte)(Chain + 1); to[20] = (byte)(From + 1); to[21] = (byte)(To + 1); to[22] = (byte)(Taken + 1);
        }

        public override void Load(byte[] from)
        {
            for (int s = 0; s < Squares; s++) at[s] = (sbyte)(Math.Min(from[s / 2] >> (s & 1) * 4 & 15, 4) - 2);
            First = from[16] & 1; turn = from[16] >> 1 & 1; Count = from[17]; quiet = Math.Min((int)from[18], Patience);
            int Which(int i) => Math.Min((int)from[i], Squares) - 1;
            Chain = Which(19); From = Which(20); To = Which(21); Taken = Which(22);
            Settle();
            if (Chain >= 0 && !jumps) { Chain = -1; Settle(); }
        }
    }
}
