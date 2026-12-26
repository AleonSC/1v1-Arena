using System;
using System.IO;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Connect Four: the rack and its rules. Two sides take turns, a disc falls to the lowest free place of its column, and four in a
    /// row win. The discs of each side are bits, a column after the other with a spare one on top, so that rows never run into each other.
    /// </summary>
    public sealed class Four
    {
        public const int Wide = 7, Tall = 6, Most = Wide * Tall;
        const int Up = Tall + 1;

        /// <summary>Which column each disc went into, from the first to the last.</summary>
        public readonly byte[] Moves = new byte[Most];
        public int Count { get; private set; }
        /// <summary>The side that began.</summary>
        public int First { get; private set; }
        /// <summary>The side that has won, or -1.</summary>
        public int Winner { get; private set; } = -1;
        readonly ulong[] discs = new ulong[2];
        readonly int[] high = new int[Wide];

        /// <summary>Whose turn it is.</summary>
        public int Turn => (First + Count) & 1;
        public bool Over => Winner >= 0 || Count == Most;
        public int High(int column) => high[column];
        public bool Fits(int column) => column >= 0 && column < Wide && high[column] < Tall && !Over;

        static ulong Bit(int column, int row) => 1ul << (column * Up + row);

        /// <summary>Whose disc is there: 0, 1, or -1.</summary>
        public int At(int column, int row) => (discs[0] & Bit(column, row)) != 0 ? 0 : (discs[1] & Bit(column, row)) != 0 ? 1 : -1;

        public void Clear(int first)
        {
            First = first & 1; Count = 0; Winner = -1;
            discs[0] = discs[1] = 0;
            Array.Clear(high, 0, Wide);
        }

        public bool Drop(int column)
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
        int Judge()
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
                if (!Drop(c)) continue;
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
                if (!Drop(c)) continue;
                int enough = best < 0 ? -10000 : (int)Mathf.Floor(most - wobble * 0.5f); // what's worse than this can't become the best
                float worth = -Search(ahead - 1, -10000, -enough) + ((float)dice.NextDouble() - 0.5f) * wobble;
                Undo();
                if (worth > most) { most = worth; best = c; }
            }
            return best;
        }
    }

    /// <summary>
    /// The table with the rack on it, for two who wait for a TV. Whoever's room it is decides who plays, when a game begins and when it's
    /// poured out. The discs come from the guests: each says which one they've dropped (Guest.Put), and every machine puts it into its own
    /// rack as soon as it hears of it, so that nobody waits for their own disc.
    /// </summary>
    public sealed class FourTable
    {
        /// <summary>How long you can look at a finished game, and how long it takes to run out of the rack.</summary>
        public const float Rest = 4.5f, Pour = 1.5f, Thud = 0.3f;

        public readonly Four Board = new Four();
        /// <summary>Which game it is: 0 to 255 and round again.</summary>
        public int Number;
        /// <summary>Whom this game is between, by their sides, and how many each has won since they sat down together.</summary>
        public readonly int[] Who = { -1, -1 }, Wins = new int[2];
        /// <summary>The rack is open at the bottom.</summary>
        public bool Pouring;
        /// <summary>Seconds since the last disc, or since it was opened.</summary>
        public float Clock;
        int next, seen;

        /// <summary>Whoever sits at this side, or -1.</summary>
        public static int Sitting(Party party, int side)
        {
            for (int p = 0; p < Party.Most; p++) if (party.Guests[p].Side == side && party.Guests[p].Now == Doing.Seated) return p;
            return -1;
        }

        /// <summary>Both are there and a game is on, or has just ended.</summary>
        public bool On(Party party) => Who[0] >= 0 && Sitting(party, 0) == Who[0] && Sitting(party, 1) == Who[1];

        /// <summary>It's this guest's turn, and the last disc is out of the way.</summary>
        public bool May(Party party, Guest g) => g.Side >= 0 && On(party) && !Pouring && !Board.Over && Board.Turn == g.Side && Clock > Thud;

        /// <summary>A guest drops a disc. False if they can't.</summary>
        public bool Drop(Party party, Guest g, int column)
        {
            if (!May(party, g) || !Board.Fits(column)) return false;
            g.Put = Token(column);
            Hear(party);
            Clock = 0f;
            return true;
        }

        /// <summary>Which game, which disc of it and which column, in one number that never comes twice.</summary>
        int Token(int column) => ((Number * (Four.Most + 1)) + Board.Count) * Four.Wide + column + 1;

        /// <summary>Puts in whatever the two say they've dropped.</summary>
        void Hear(Party party)
        {
            for (int more = 0; more < 2 && On(party) && !Pouring && !Board.Over; more++)
            {
                int column = party.Guests[Who[Board.Turn]].Put - Token(0);
                if (!Board.Fits(column)) return;
                Board.Drop(column);
            }
        }

        /// <summary>One frame, on every machine. ours: it's our room, so what we say goes.</summary>
        public void Step(Party party, bool ours, float dt)
        {
            Hear(party);
            int now = (Number * 64 + Board.Count) * 2 + (Pouring ? 1 : 0);
            Clock = now == seen ? Clock + dt : 0f;
            if (!ours) { seen = now; return; }
            if (now != seen && Board.Winner >= 0 && !Pouring) Wins[Board.Winner]++;
            seen = now;

            if (Pouring) { if (Clock > Pour) Begin(next); return; }
            if (Board.Over && Clock > Rest) { Empty(Board.Winner >= 0 ? 1 - Board.Winner : 1 - Board.First); return; } // whoever lost begins
            int one = Sitting(party, 0), two = Sitting(party, 1);
            // Whoever has gone home doesn't come back to their game.
            for (int side = 0; side < 2; side++) if (Who[side] >= 0 && !party.Guests[Who[side]].Here) { Forget(0); return; }
            if (one < 0 || two < 0 || one == Who[0] && two == Who[1]) return; // they can get up and come back to it
            Forget(party.Guests[one].Clock >= party.Guests[two].Clock ? 0 : 1); // new here: whoever has waited begins
            Who[0] = one; Who[1] = two;
        }

        void Forget(int first)
        {
            Who[0] = Who[1] = -1;
            Wins[0] = Wins[1] = 0;
            if (Board.Count > 0) Empty(first); else Begin(first);
        }

        void Empty(int first) { next = first; Pouring = true; Clock = 0f; }

        void Begin(int first)
        {
            Pouring = false;
            Clock = 0f;
            Number = Number + 1 & 255;
            Board.Clear(first);
        }

        /// <summary>Nobody has ever sat here: for when we get into another room.</summary>
        public void Reset()
        {
            Who[0] = Who[1] = -1;
            Wins[0] = Wins[1] = 0;
            Number = 0;
            Begin(0);
        }

        // ------------------------------------------------------------------ for the other machines

        public const int Size = 7 + Four.Most / 2;

        public void Write(BinaryWriter w)
        {
            w.Write((byte)Number); w.Write((sbyte)Who[0]); w.Write((sbyte)Who[1]);
            w.Write((byte)Mathf.Min(Wins[0], 255)); w.Write((byte)Mathf.Min(Wins[1], 255));
            w.Write((byte)(Board.First | (Pouring ? 2 : 0))); w.Write((byte)Board.Count);
            for (int i = 0; i < Four.Most; i += 2) w.Write((byte)((i < Board.Count ? Board.Moves[i] : 0) | (i + 1 < Board.Count ? Board.Moves[i + 1] : 0) << 4));
        }

        /// <summary>What the owner's machine says. What we've dropped since then goes in again at the next step.</summary>
        public void Read(BinaryReader r)
        {
            Number = r.ReadByte();
            for (int side = 0; side < 2; side++) Who[side] = Mathf.Clamp(r.ReadSByte(), -1, Party.Most - 1);
            if (Who[0] < 0 || Who[1] < 0 || Who[0] == Who[1]) Who[0] = Who[1] = -1;
            Wins[0] = r.ReadByte(); Wins[1] = r.ReadByte();
            int how = r.ReadByte(), count = r.ReadByte();
            Pouring = (how & 2) != 0;
            Board.Clear(how);
            for (int i = 0; i < Four.Most; i += 2)
            {
                int two = r.ReadByte();
                if (i < count) Board.Drop(two & 15);
                if (i + 1 < count) Board.Drop(two >> 4);
            }
        }
    }

    /// <summary>What a computer-controlled guest does at the table: thinks for a moment with a disc in their hand, and lets go of it.</summary>
    public sealed class FourBot
    {
        static readonly int[] Ahead = { 2, 4, 6 };
        static readonly float[] Slip = { 0.3f, 0.08f, 0f }, Wobble = { 14f, 5f, 0.5f };
        readonly System.Random dice;
        int plan = -1, at = -1;
        float wait, look;

        public FourBot(int seed) => dice = new System.Random(seed);

        /// <summary>skill: 0 to 2.</summary>
        public void Step(FourTable table, Party party, Guest g, int skill, float dt)
        {
            if (!table.May(party, g)) { plan = -1; return; }
            int now = table.Number * 64 + table.Board.Count;
            if (plan < 0 || now != at)
            {
                at = now;
                skill = Mathf.Clamp(skill, 0, 2);
                plan = table.Board.Think(dice.NextDouble() < Slip[skill] ? 1 : Ahead[skill], Wobble[skill], dice);
                wait = 0.8f + (float)dice.NextDouble() * 1.1f;
                look = 0.35f;
            }
            wait -= dt; look -= dt;
            if (look <= 0f || wait < 0.35f)
            {
                look = 0.35f + (float)dice.NextDouble() * 0.3f;
                g.Hover = wait < 0.35f ? plan : Mathf.Clamp(plan + dice.Next(-2, 3), 0, Four.Wide - 1);
            }
            if (wait <= 0f) table.Drop(party, g, plan);
        }
    }
}
