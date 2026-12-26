using System;

namespace Den.Sim
{
    /// <summary>
    /// Chess, with everything that belongs to it: castling, taking a pawn in passing, and a pawn on the last row becomes a queen. The
    /// side that begins has the white pieces. A move is from * 64 + to.
    /// </summary>
    public sealed class Chess : Pieces
    {
        /// <summary>This many moves without a pawn moved or anything taken, and it's a draw.</summary>
        public const int Patience = 100;
        /// <summary>What a side's pieces are worth altogether, in pawns.</summary>
        public const int Army = 39;

        readonly sbyte[] at = new sbyte[Cells]; // PieceKind + 1, below zero for side 1's
        readonly ulong[] goes = new ulong[Cells]; // where each piece of whoever's turn it is can go
        readonly int[] king = { -1, -1 };
        int turn, quiet, rights, passing = -1; // rights: who may still castle, a bit for each rook. passing: the square that a pawn has just skipped
        bool any, bare;

        /// <summary>The king of whoever's turn it is can be taken.</summary>
        public bool Check { get; private set; }
        /// <summary>The last move, or -1.</summary>
        public int From { get; private set; } = -1;
        public int To { get; private set; } = -1;

        public override int Range => Cells * Cells;
        public override int Turn => turn;
        public override bool Over => !any || bare || quiet >= Patience;
        public override float Pause => 0.4f;
        /// <summary>Nobody can move, but no king is in danger.</summary>
        public bool Stale => !any && Winner < 0;
        /// <summary>There's too little left to win with.</summary>
        public bool Bare => bare;

        static readonly PieceKind[] back = { PieceKind.Rook, PieceKind.Knight, PieceKind.Bishop, PieceKind.Queen, PieceKind.King, PieceKind.Bishop, PieceKind.Knight, PieceKind.Rook };
        /// <summary>What stands in a column of the back rows: a queen begins on her own colour, so it's the other way round for side 0.</summary>
        public static PieceKind Back(int first, int column) => back[first == 0 ? Side - 1 - column : column];
        int Home => First == 0 ? 3 : 4; // the column of the kings

        public override int Whose(int cell) => at[cell] > 0 ? 0 : at[cell] < 0 ? 1 : -1;
        public override PieceKind Kind(int cell) => (PieceKind)(Math.Abs((int)at[cell]) - 1);
        /// <summary>Where a side's king is, or -1.</summary>
        public int King(int side) => king[side];

        public static int Worth(PieceKind kind)
        {
            switch (kind)
            {
                case PieceKind.Pawn: return 1;
                case PieceKind.Knight: case PieceKind.Bishop: return 3;
                case PieceKind.Rook: return 5;
                case PieceKind.Queen: return 9;
                default: return 0;
            }
        }

        /// <summary>What they've taken, in pawns.</summary>
        public override int Points(int side)
        {
            int left = 0;
            for (int c = 0; c < Cells; c++) if (Whose(c) == 1 - side) left += Worth(Kind(c));
            return Math.Max(0, Army - left);
        }

        public override bool Fits(int move) => move >= 0 && move < Cells * Cells && (goes[move / Cells] >> move % Cells & 1) != 0 && !Over;
        public override bool Moves(int side, int cell) => side == turn && goes[cell] != 0 && !Over;
        public override int Between(int side, int from, int to) => side == turn && from >= 0 && Fits(from * Cells + to) ? from * Cells + to : -1;
        public override int Start(int side) => (side == 0 ? 1 : 6) * Side + Home;

        public override void Clear(int first, int seed)
        {
            First = turn = first & 1; Count = quiet = 0; Winner = From = To = passing = -1;
            rights = 15;
            Array.Clear(at, 0, Cells);
            for (int c = 0; c < Side; c++)
            {
                at[c] = (sbyte)((int)Back(First, c) + 1); at[7 * Side + c] = (sbyte)-at[c];
                at[Side + c] = 1; at[6 * Side + c] = -1;
            }
            Settle();
        }

        // ------------------------------------------------------------------ the moves

        static readonly int[] leaps = { 1, 2, 2, 1, 2, -1, 1, -2, -1, -2, -2, -1, -2, 1, -1, 2 }, ways = { 1, 0, 0, 1, -1, 0, 0, -1, 1, 1, -1, 1, -1, -1, 1, -1 }; // straight first, then the slants

        static int Next(int cell, int columns, int rows)
        {
            int column = cell % Side + columns, row = cell / Side + rows;
            return column < 0 || column >= Side || row < 0 || row >= Side ? -1 : row * Side + column;
        }

        /// <summary>A side could take what's on this square.</summary>
        bool Hit(int cell, int by)
        {
            int own = by == 0 ? 1 : -1;
            for (int s = -1; s <= 1; s += 2) { int c = Next(cell, s, -own); if (c >= 0 && at[c] == own) return true; }
            for (int i = 0; i < 16; i += 2)
            {
                int c = Next(cell, leaps[i], leaps[i + 1]);
                if (c >= 0 && at[c] == own * 2) return true;
                int slides = i < 8 ? 4 : 3; // rook or bishop
                bool near = true;
                for (c = Next(cell, ways[i], ways[i + 1]); c >= 0; c = Next(c, ways[i], ways[i + 1]), near = false)
                {
                    int there = at[c] * own;
                    if (there == 0) continue;
                    if (there == slides || there == 5 || near && there == 6) return true;
                    break;
                }
            }
            return false;
        }

        /// <summary>Writes down every move of a side, but for whether it leaves its king in danger. Returns how many.</summary>
        int Moves(int side, int[] into, bool takesOnly)
        {
            int n = 0, own = side == 0 ? 1 : -1;
            for (int from = 0; from < Cells && n < Most - 32; from++)
            {
                int what = at[from] * own;
                if (what <= 0) continue;
                if (what == 1)
                {
                    int one = Next(from, 0, own);
                    if (one < 0) continue;
                    if (at[one] == 0 && (!takesOnly || one / Side == (side == 0 ? 7 : 0)))
                    {
                        into[n++] = from * Cells + one;
                        int two = Next(one, 0, own);
                        if (from / Side == (side == 0 ? 1 : 6) && at[two] == 0) into[n++] = from * Cells + two;
                    }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        int c = Next(from, s, own);
                        if (c >= 0 && (at[c] * own < 0 || c == passing && at[c] == 0 && at[c - own * Side] == -own)) into[n++] = from * Cells + c;
                    }
                    continue;
                }
                if (what == 2)
                {
                    for (int i = 0; i < 16; i += 2) { int c = Next(from, leaps[i], leaps[i + 1]); if (c >= 0 && (at[c] * own < 0 || at[c] == 0 && !takesOnly)) into[n++] = from * Cells + c; }
                    continue;
                }
                for (int i = what == 3 ? 8 : 0; i < (what == 4 ? 8 : 16); i += 2)
                    for (int c = Next(from, ways[i], ways[i + 1]); c >= 0; c = Next(c, ways[i], ways[i + 1]))
                    {
                        if (at[c] * own > 0) break;
                        if (at[c] != 0 || !takesOnly) into[n++] = from * Cells + c;
                        if (at[c] != 0 || what == 6) break;
                    }
                if (what != 6 || takesOnly || (rights >> side * 2 & 3) == 0 || Hit(from, 1 - side)) continue;
                for (int way = -1; way <= 1; way += 2)
                {
                    if ((rights >> side * 2 + (way > 0 ? 1 : 0) & 1) == 0) continue;
                    int corner = from / Side * Side + (way > 0 ? 7 : 0), c = from + way;
                    while (c != corner && at[c] == 0) c += way;
                    if (c == corner && !Hit(from + way, 1 - side)) into[n++] = from * Cells + from + 2 * way; // where the king ends up is looked at like for any other move
                }
            }
            return n;
        }

        struct Was { public sbyte What, Hit; public int HitAt, Rights, Passing, Quiet; }

        /// <summary>Makes a move, whoever's turn it is.</summary>
        Was Do(int move)
        {
            int from = move / Cells, to = move % Cells, what = at[from], own = what > 0 ? 1 : -1, side = what > 0 ? 0 : 1, kind = what * own;
            var was = new Was { What = at[from], HitAt = kind == 1 && to == passing && at[to] == 0 && from % Side != to % Side ? to - own * Side : to, Rights = rights, Passing = passing, Quiet = quiet };
            was.Hit = at[was.HitAt];
            at[was.HitAt] = 0; at[from] = 0;
            at[to] = kind == 1 && to / Side == (side == 0 ? 7 : 0) ? (sbyte)(5 * own) : was.What;
            quiet = kind == 1 || was.Hit != 0 ? 0 : quiet + 1;
            passing = kind == 1 && Math.Abs(to - from) == 2 * Side ? (from + to) / 2 : -1;
            if (kind == 6)
            {
                king[side] = to;
                rights &= ~(3 << side * 2);
                if (Math.Abs(to - from) == 2) { int corner = Corner(side, to > from); at[(from + to) / 2] = at[corner]; at[corner] = 0; }
            }
            if (was.Hit * own == -6) king[1 - side] = -1;
            for (int i = 0; i < 4 && rights != 0; i++) { int c = Corner(i >> 1, (i & 1) != 0); if (c == from || c == to) rights &= ~(1 << i); }
            return was;
        }

        static int Corner(int side, bool last) => (side == 0 ? 0 : 7 * Side) + (last ? 7 : 0);

        void Undo(int move, in Was was)
        {
            int from = move / Cells, to = move % Cells, own = was.What > 0 ? 1 : -1, side = was.What > 0 ? 0 : 1;
            if (was.What * own == 6)
            {
                king[side] = from;
                if (Math.Abs(to - from) == 2) { int corner = Corner(side, to > from); at[corner] = at[(from + to) / 2]; at[(from + to) / 2] = 0; }
            }
            at[to] = 0; at[from] = was.What; at[was.HitAt] = was.Hit;
            if (was.Hit * own == -6) king[1 - side] = was.HitAt;
            rights = was.Rights; passing = was.Passing; quiet = was.Quiet;
        }

        bool Danger(int side) => king[side] < 0 || Hit(king[side], 1 - side);

        /// <summary>What can be done now, and whether it's over.</summary>
        void Settle()
        {
            Array.Clear(goes, 0, Cells);
            any = false;
            Winner = -1;
            Check = false;
            king[0] = king[1] = -1;
            int most = 0, left = 0;
            for (int c = 0; c < Cells; c++)
            {
                if (at[c] == 0) continue;
                if (Kind(c) == PieceKind.King) king[Whose(c)] = c;
                else { left++; most = Math.Max(most, Kind(c) == PieceKind.Pawn ? 9 : Worth(Kind(c))); }
            }
            bare = most <= 3 && left <= 1;
            if (king[0] < 0 || king[1] < 0) { Winner = king[0] >= 0 ? 0 : king[1] >= 0 ? 1 : -1; return; } // only if something went wrong on the way here
            var moves = Room(0);
            int n = Moves(turn, moves, false);
            for (int i = 0; i < n; i++)
            {
                var was = Do(moves[i]);
                bool can = !Danger(turn);
                Undo(moves[i], was);
                if (!can) continue;
                goes[moves[i] / Cells] |= 1ul << moves[i] % Cells;
                any = true;
            }
            Check = Danger(turn);
            if (!any && Check) Winner = 1 - turn;
        }

        public override bool Play(int move)
        {
            if (!Fits(move)) return false;
            Do(move);
            From = move / Cells; To = move % Cells;
            Count++;
            turn ^= 1;
            Settle();
            return true;
        }

        public override int Hint(int move, float left, Random dice)
        {
            int from = move / Cells;
            if (left < 0.35f) return Point(move % Cells, from);
            if (left < 0.65f) return Point(from, from);
            for (int i = 0; i < 20; i++) { int c = dice.Next(Cells); if (Moves(turn, c)) return Point(c, -1); }
            return Point(from, -1);
        }

        // ------------------------------------------------------------------ somebody to play against

        const int Most = 512, Deepest = 12, Lost = 100000;
        int[][] room;
        int looked, enough;
        int[] Room(int level) { room ??= new int[Deepest][]; return room[level] ??= new int[Most]; }

        static readonly int[] value = { 100, 320, 330, 500, 900, 0 };
        static int Middle(int cell) => (int)(3.5f - Math.Max(Math.Abs(cell % Side - 3.5f), Math.Abs(cell / Side - 3.5f))); // 0 at the edge, 3 in the middle

        /// <summary>How good it looks for a side.</summary>
        int Judge(int side)
        {
            int sum = 0, all = 0;
            int army0 = 0, army1 = 0;
            for (int c = 0; c < Cells; c++) { int what = at[c]; if (what > 1) army0 += value[what - 1]; else if (what < -1) army1 += value[-what - 1]; }
            for (int c = 0; c < Cells; c++)
            {
                int what = at[c];
                if (what == 0) continue;
                int own = what > 0 ? 1 : -1, up = own > 0 ? c / Side : 7 - c / Side, column = c % Side, middle = Middle(c), good;
                bool late = (own > 0 ? army1 : army0) < 1400;
                switch (what * own)
                {
                    case 1: good = 100 + up * up * (late ? 3 : 1) + (column == 3 || column == 4 ? up * 6 : 0); break;
                    case 2: good = 310 + middle * 12 + (up == 0 ? -10 : 0); break;
                    case 3: good = 325 + middle * 6 + (up == 0 ? -10 : 0); break;
                    case 4: good = 500 + (up == 6 ? 15 : 0) + (column == 3 || column == 4 ? 6 : 0); break;
                    case 5: good = 900 + middle * 2; break;
                    default: good = late ? middle * 12 : -up * 25 + (column < 3 || column > 5 ? 20 : 0); break;
                }
                sum += own * good;
                all++;
            }
            // Whoever is well ahead drives the other king to the edge, and brings their own.
            int ahead = army0 - army1;
            if (Math.Abs(ahead) >= 400 && Math.Min(army0, army1) < 700 && king[0] >= 0 && king[1] >= 0)
            {
                int away = Math.Abs(king[0] % Side - king[1] % Side) + Math.Abs(king[0] / Side - king[1] / Side);
                sum += Math.Sign(ahead) * ((3 - Middle(king[ahead > 0 ? 1 : 0])) * 25 + (14 - away) * 6);
            }
            return side == 0 ? sum : -sum;
        }

        /// <summary>The best takes first: the most for the least.</summary>
        void Order(int[] moves, int n)
        {
            for (int i = 0; i < n; i++)
            {
                int hit = Math.Abs((int)at[moves[i] % Cells]), what = Math.Abs((int)at[moves[i] / Cells]);
                moves[i] |= (hit == 0 ? 0 : 8 + hit * 8 - what) << 12;
            }
            Array.Sort(moves, 0, n);
            Array.Reverse(moves, 0, n);
            for (int i = 0; i < n; i++) moves[i] &= Cells * Cells - 1;
        }

        int Search(int side, int depth, int least, int most, int level)
        {
            looked++;
            if (king[side] < 0) return level - Lost;
            if (quiet >= Patience) return 0;
            bool takes = depth <= 0;
            if (takes)
            {
                int now = Judge(side);
                if (now >= most || level >= Deepest) return now;
                least = Math.Max(least, now);
            }
            else if (level >= Deepest) return Judge(side);
            var moves = Room(level);
            int n = Moves(side, moves, takes);
            Order(moves, n);
            bool one = false;
            for (int i = 0; i < n && looked < enough; i++)
            {
                var was = Do(moves[i]);
                if (!Danger(side))
                {
                    one = true;
                    least = Math.Max(least, -Search(1 - side, depth - 1, -most, -least, level + 1));
                }
                Undo(moves[i], was);
                if (least >= most) return least;
            }
            if (!takes && !one && looked < enough) return Danger(side) ? level - Lost : 0;
            return least;
        }

        static readonly int[] ahead = { 1, 2, 4 };
        static readonly float[] wobble = { 170f, 45f, 8f };

        public override int Think(int skill, Random dice)
        {
            var mine = new int[Most];
            int n = 0;
            for (int m = 0; m < Cells * Cells; m++) if (goes[m / Cells] == 0) m += Cells - 1; else if (Fits(m)) mine[n++] = m;
            if (n == 0) return -1;
            Order(mine, n);
            var off = new float[n]; // how wrong they are about each move
            for (int i = 0; i < n; i++) off[i] = ((float)dice.NextDouble() - 0.5f) * wobble[skill] - (mine[i] == lastBack[turn] ? 25f : 0f); // not back and forth
            int best = 0;
            looked = 0; enough = 16000;
            for (int depth = 1; depth <= ahead[skill]; depth++)
            {
                int top = -1;
                float worth = float.MinValue;
                for (int k = 0; k < n; k++)
                {
                    int i = k == 0 ? best : k <= best ? k - 1 : k; // what was best before comes first
                    int need = top < 0 ? -2 * Lost : (int)Math.Floor(worth - off[i]) - 1;
                    var was = Do(mine[i]);
                    float now = off[i] - Search(1 - turn, depth - 1, -2 * Lost, -need, 1);
                    Undo(mine[i], was);
                    if (looked >= enough) break;
                    if (now > worth) { worth = now; top = i; }
                }
                if (looked >= enough && depth > 1) break; // not all of them have been looked at: what was best before counts
                if (top >= 0) best = top;
            }
            lastBack[turn] = mine[best] % Cells * Cells + mine[best] / Cells;
            return mine[best];
        }
        readonly int[] lastBack = { -1, -1 };

        // ------------------------------------------------------------------ for the other machines

        public override void Save(byte[] to)
        {
            for (int c = 0; c < Cells; c += 2) to[c / 2] = (byte)(at[c] + 6 | at[c + 1] + 6 << 4);
            to[32] = (byte)(First | turn << 1 | rights << 2); to[33] = (byte)Count; to[34] = (byte)quiet;
            to[35] = (byte)(passing + 1); to[36] = (byte)(From + 1); to[37] = (byte)(To + 1);
        }

        public override void Load(byte[] from)
        {
            for (int c = 0; c < Cells; c++) at[c] = (sbyte)(Math.Min(from[c / 2] >> (c & 1) * 4 & 15, 12) - 6);
            for (int c = 0; c < Side; c++) { if (at[c] == -1) at[c] = 0; if (at[c + 7 * Side] == 1) at[c + 7 * Side] = 0; } // no pawn has ever been there
            First = from[32] & 1; turn = from[32] >> 1 & 1; rights = from[32] >> 2 & 15; Count = from[33]; quiet = Math.Min((int)from[34], Patience);
            int Which(int i) => Math.Min((int)from[i], Cells) - 1;
            passing = Which(35); From = Which(36); To = Which(37);
            if (passing >= 0 && passing / Side != (turn == 0 ? 5 : 2)) passing = -1;
            for (int i = 0; i < 4; i++)
            {
                int side = i >> 1, own = side == 0 ? 1 : -1;
                if (at[Corner(side, (i & 1) != 0)] != 4 * own || at[Corner(side, false) + Home] != 6 * own) rights &= ~(1 << i);
            }
            Settle();
        }
    }
}
