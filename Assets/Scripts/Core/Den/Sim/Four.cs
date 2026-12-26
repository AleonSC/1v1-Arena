using System;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Connect Four: the rack and its rules. Two sides take turns, a disc falls to the lowest free place of its column, and four in a
    /// row win. The discs of each side are bits, a column after the other with a spare one on top, so that rows never run into each other.
    /// </summary>
    public sealed class Four : TableGame
    {
        public const int Wide = 7, Tall = 6, Most = Wide * Tall;
        const int Up = Tall + 1;

        /// <summary>Which column each disc went into, from the first to the last.</summary>
        public readonly byte[] Moves = new byte[Most];
        readonly ulong[] discs = new ulong[2];
        readonly int[] high = new int[Wide];

        public override int Turn => (First + Count) & 1;
        public override bool Over => Winner >= 0 || Count == Most;
        public int High(int column) => high[column];
        public override bool Fits(int column) => column >= 0 && column < Wide && high[column] < Tall && !Over;

        static ulong Bit(int column, int row) => 1ul << (column * Up + row);

        /// <summary>Whose disc is there: 0, 1, or -1.</summary>
        public int At(int column, int row) => (discs[0] & Bit(column, row)) != 0 ? 0 : (discs[1] & Bit(column, row)) != 0 ? 1 : -1;

        public override void Clear(int first, int seed = 0)
        {
            First = first & 1; Count = 0; Winner = -1;
            discs[0] = discs[1] = 0;
            Array.Clear(high, 0, Wide);
        }

        public override bool Play(int column)
        {
            if (!Fits(column)) return false;
            int side = Turn;
            discs[side] |= Bit(column, high[column]++);
            Moves[Count++] = (byte)column;
            if (Wins(discs[side])) Winner = side;
            return true;
        }

        /// <summary>Takes the last disc out again.</summary>
        public void Undo()
        {
            int column = Moves[--Count];
            discs[Turn] &= ~Bit(column, --high[column]);
            Winner = -1;
        }

        static readonly int[] Ways = { 1, Up, Up - 1, Up + 1 }; // up, along, and both slants

        static bool Wins(ulong d)
        {
            foreach (int way in Ways)
            {
                ulong two = d & d >> way;
                if ((two & two >> 2 * way) != 0) return true;
            }
            return false;
        }

        /// <summary>Whether this place is part of the four (or more) that won.</summary>
        public bool Lined(int column, int row)
        {
            if (Winner < 0) return false;
            ulong d = discs[Winner], line = 0;
            foreach (int way in Ways)
            {
                ulong two = d & d >> way, start = two & two >> 2 * way;
                line |= start | start << way | start << 2 * way | start << 3 * way;
            }
            return (line & Bit(column, row)) != 0;
        }

        // ------------------------------------------------------------------ somebody to play against

        /// <summary>The places that would make four for these discs, whether they can be reached yet or not.</summary>
        static ulong Threats(ulong d, ulong free)
        {
            ulong all = 0;
            foreach (int way in Ways)
            {
                ulong up1 = d << way, up2 = up1 << way, up3 = up2 << way, dn1 = d >> way, dn2 = dn1 >> way, dn3 = dn2 >> way;
                all |= up1 & up2 & up3 | dn1 & up1 & up2 | dn1 & dn2 & up1 | dn1 & dn2 & dn3;
            }
            return all & free;
        }

        static int Bits(ulong v) { int n = 0; for (; v != 0; v &= v - 1) n++; return n; }

        static readonly int[] Middle = { 3, 2, 4, 1, 5, 0, 6 };

        /// <summary>How good it looks for whoever's turn it is.</summary>
        protected override int Judge()
        {
            ulong mine = discs[Turn], theirs = discs[Turn ^ 1], free = 0;
            for (int c = 0; c < Wide; c++) for (int r = high[c]; r < Tall; r++) free |= Bit(c, r);
            const ulong centre = 0x3Ful << 3 * Up, beside = 0x3Ful << 2 * Up | 0x3Ful << 4 * Up;
            return 12 * (Bits(Threats(mine, free)) - Bits(Threats(theirs, free))) + 3 * (Bits(mine & centre) - Bits(theirs & centre)) + Bits(mine & beside) - Bits(theirs & beside);
        }

        int Search(int depth, int least, int most)
        {
            if (Winner >= 0) return Count - 1000; // the last disc won: the later, the better for whoever loses
            if (Count == Most) return 0;
            if (depth == 0) return Judge();
            foreach (int c in Middle)
            {
                if (!Play(c)) continue;
                int worth = -Search(depth - 1, -most, -least);
                Undo();
                if (worth > least) least = worth;
                if (least >= most) break;
            }
            return least;
        }

        /// <summary>The column to play. ahead: how many discs they look ahead. wobble: how far off their judgement is.</summary>
        public int Think(int ahead, float wobble, System.Random dice)
        {
            int best = -1;
            float most = float.MinValue;
            foreach (int c in Middle)
            {
                if (!Play(c)) continue;
                int enough = best < 0 ? -10000 : (int)Mathf.Floor(most - wobble * 0.5f); // what's worse than this can't become the best
                float worth = -Search(ahead - 1, -10000, -enough) + ((float)dice.NextDouble() - 0.5f) * wobble;
                Undo();
                if (worth > most) { most = worth; best = c; }
            }
            return best;
        }

        static readonly int[] Ahead = { 2, 4, 6 };
        static readonly float[] Slip = { 0.3f, 0.08f, 0f }, Wobble = { 14f, 5f, 0.5f };

        public override int Think(int skill, System.Random dice) => Think(dice.NextDouble() < Slip[skill] ? 1 : Ahead[skill], Wobble[skill], dice);

        // ------------------------------------------------------------------ pointing: at a column

        public override int Far => Wide - 1;
        public override int Start(int side) => Wide / 2;
        public override int Hint(int move, float left, System.Random dice) => left < 0.35f ? move : Mathf.Clamp(move + dice.Next(-2, 3), 0, Wide - 1);

        // ------------------------------------------------------------------ for the other machines

        public override void Save(byte[] to)
        {
            to[0] = (byte)First; to[1] = (byte)Count;
            for (int i = 0; i < Most; i += 2) to[2 + i / 2] = (byte)((i < Count ? Moves[i] : 0) | (i + 1 < Count ? Moves[i + 1] : 0) << 4);
        }

        public override void Load(byte[] from)
        {
            Clear(from[0]);
            int count = from[1];
            for (int i = 0; i < Most && i < count; i++) Play(from[2 + i / 2] >> (i & 1) * 4 & 15);
        }
    }
}
