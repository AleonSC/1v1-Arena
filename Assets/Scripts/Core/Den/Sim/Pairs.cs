using System;

namespace Den.Sim
{
    /// <summary>
    /// Pairs, with twelve red cards and twelve black ones face down: turn two over. If they're the same they're yours and you go again,
    /// otherwise everybody has seen them and they're turned back. A place is row * 6 + column: the rows run from side 0 to side 1, the
    /// columns from the wall into the room.
    /// </summary>
    public sealed class Pairs : TableGame
    {
        public const int Rows = 4, Columns = 6, Cards = Rows * Columns;
        /// <summary>How long two that aren't the same lie there for all to see, and two that are.</summary>
        public const float Look = 1.5f, Joy = 1.0f;

        readonly byte[] order = new byte[Cards]; // rank * 2, plus 1 if it's a black one
        readonly sbyte[] whose = new sbyte[Cards];
        int seed, turn, found;
        /// <summary>The cards that have been turned over, or -1. If there are two, they aren't the same and get turned back by themselves.</summary>
        public int One { get; private set; } = -1;
        public int Two { get; private set; } = -1;

        public override int Turn => turn;
        public override bool Over => found == Cards / 2;
        public override int Far => Cards - 1;
        public override float Pause => Two >= 0 ? Look : Count == 0 ? 0.8f : One < 0 ? Joy : 0.35f; // at first they're being dealt

        /// <summary>Which card lies there: 0 (an ace) to 11 (a queen), and black or red.</summary>
        public int Rank(int card) => order[card] >> 1;
        public bool Black(int card) => (order[card] & 1) != 0;
        /// <summary>The side that has it, or -1 if it's still on the table.</summary>
        public int Whose(int card) => whose[card];
        public override int Points(int side) { int n = 0; foreach (var w in whose) if (w == side) n++; return n / 2; }

        public override void Clear(int first, int seed)
        {
            First = turn = first & 1; Count = found = 0; Winner = One = Two = -1;
            for (int i = 0; i < Cards; i++) { whose[i] = -1; seen[i] = -1; }
            Shuffle(seed);
        }

        void Shuffle(int seed)
        {
            this.seed = seed & 0xFFFF;
            uint r = (uint)this.seed * 2654435761u + 12345u;
            for (int i = 0; i < Cards; i++) order[i] = (byte)i;
            for (int i = Cards - 1; i > 0; i--)
            {
                r ^= r << 13; r ^= r >> 17; r ^= r << 5;
                int k = (int)(r % (uint)(i + 1));
                byte was = order[i]; order[i] = order[k]; order[k] = was;
            }
        }

        public override bool Fits(int move) => move >= 0 && move < Cards && whose[move] < 0 && (Two >= 0 || move != One);

        public override bool Play(int move)
        {
            if (!Fits(move)) return false;
            Count++;
            seen[move] = Count;
            if (Two >= 0) One = Two = -1;
            if (One < 0) { One = move; return true; }
            if (Rank(One) != Rank(move)) { Two = move; turn ^= 1; return true; }
            whose[One] = whose[move] = (sbyte)turn;
            One = -1;
            found++;
            Settle();
            return true;
        }

        void Settle()
        {
            int ahead = Points(0) - Points(1);
            Winner = !Over || ahead == 0 ? -1 : ahead > 0 ? 0 : 1;
        }

        public override int Start(int side) => side == 0 ? Columns + 3 : 2 * Columns + 2;

        public override int Hint(int move, float left, Random dice)
        {
            if (left < 0.35f) return move;
            for (int i = 0; i < 9; i++) { int c = dice.Next(Cards); if (Fits(c)) return c; }
            return move;
        }

        // ------------------------------------------------------------------ somebody to play against

        readonly int[] seen = new int[Cards]; // when each card was last turned over: Count, or -1
        static readonly float[] Memory = { 0.45f, 0.75f, 0.97f }, Fades = { 0.94f, 0.97f, 0.995f };

        /// <summary>Whether a bot still knows what lies there. It's always the same for the same moment, so they don't remember and forget from one second to the next.</summary>
        bool Knows(int card, int skill)
        {
            if (seen[card] < 0) return false;
            double luck = Math.Abs(Math.Sin((seen[card] * 31 + card) * 12.9898 + seed) * 43758.5453) % 1.0;
            return luck < Memory[skill] * Math.Pow(Fades[skill], Count - seen[card]);
        }

        public override int Think(int skill, Random dice)
        {
            bool second = One >= 0 && Two < 0;
            for (int a = 0; a < Cards; a++)
            {
                if (!Fits(a) || !Knows(a, skill)) continue;
                if (second) { if (Rank(a) == Rank(One)) return a; continue; }
                for (int b = a + 1; b < Cards; b++) if (Fits(b) && Knows(b, skill) && Rank(a) == Rank(b)) return a;
            }
            // One that's new to them, then.
            int pick = -1, n = 0;
            for (int pass = 0; pass < 2 && pick < 0; pass++)
                for (int c = 0; c < Cards; c++) if (Fits(c) && (pass > 0 || !Knows(c, skill)) && dice.Next(++n) == 0) pick = c;
            return pick;
        }

        // ------------------------------------------------------------------ for the other machines

        public override void Save(byte[] to)
        {
            Array.Clear(to, 0, 6);
            for (int i = 0; i < Cards; i++) to[i / 4] |= (byte)(whose[i] + 1 << i % 4 * 2);
            to[6] = (byte)seed; to[7] = (byte)(seed >> 8); to[8] = (byte)(First | turn << 1); to[9] = (byte)Count; to[10] = (byte)(One + 1); to[11] = (byte)(Two + 1);
        }

        public override void Load(byte[] from)
        {
            Shuffle(from[6] | from[7] << 8);
            var has = new int[Cards / 2];
            for (int i = 0; i < Cards; i++) { whose[i] = (sbyte)(Math.Min(from[i / 4] >> i % 4 * 2 & 3, 2) - 1); if (whose[i] >= 0) has[Rank(i)]++; }
            found = 0;
            for (int i = 0; i < Cards; i++) if (whose[i] >= 0 && has[Rank(i)] < 2) whose[i] = -1; // nobody has half a pair
            foreach (int n in has) if (n == 2) found++;
            First = from[8] & 1; turn = from[8] >> 1 & 1; Count = from[9];
            int Which(int i) { int c = Math.Min((int)from[i], Cards) - 1; return c >= 0 && whose[c] >= 0 ? -1 : c; }
            One = Which(10); Two = Which(11);
            if (One < 0 || One == Two || Two >= 0 && Rank(One) == Rank(Two)) Two = -1;
            Settle();
        }
    }
}
