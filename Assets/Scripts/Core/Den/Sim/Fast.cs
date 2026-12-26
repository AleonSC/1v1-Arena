using System;

namespace Den.Sim
{
    /// <summary>
    /// Chess or checkers without turns: both sides move whenever they like, one piece at a time, and whatever stands where it lands is
    /// taken. In chess you win by taking the king, in checkers by taking everything. The clock starts with the first move, and when it
    /// has run out whoever has the bigger army wins. A move is from * 64 + to.
    /// </summary>
    public sealed class Fast : Pieces
    {
        public readonly BoardRules Rules;
        readonly ChessRules chess; // or null
        readonly int[] made = new int[2];
        readonly int[] tried = { -1, -1 };    // the last move of each side that we've seen begin here,
        readonly float[] since = new float[2]; // and how long ago that was
        bool over;

        public Fast(bool chess) => Rules = chess ? this.chess = new ChessRules() : (BoardRules)new CheckersRules();

        public bool Chess => chess != null;
        /// <summary>How long a game takes at most, and how much of that is left.</summary>
        public float Whole => Chess ? 120f : 90f;
        public float Left { get; private set; }
        /// <summary>Nobody has lost everything: the time was up.</summary>
        public bool Timed { get; private set; }

        public override int Range => Cells * Cells;
        public override int Turn => First;
        public override bool Over => over;
        public override bool Turnless => true;
        public override float Pause => 0f;
        public override bool Dark => !Chess;
        public override bool Active(int side) => !over;
        public override int Moved(int side) => made[side];
        public Flight Flying(int side) => Rules.Flights[side];

        public override int Whose(int cell) => Rules.Cells[cell]?.Owner ?? -1;
        public override PieceKind Kind(int cell) => Rules.Cells[cell].Kind;

        /// <summary>In chess what they've taken, in pawns. In checkers how many.</summary>
        public override int Points(int side)
        {
            int left = 0;
            foreach (var p in Rules.Pieces) if (p.Owner != side) left += Chess ? Sim.Chess.Worth(p.Kind) : 1;
            return Math.Max(0, (Chess ? Sim.Chess.Army : Draughts.Men) - left);
        }

        /// <summary>Somebody could take this side's king now, or is about to.</summary>
        public bool Danger(int side) => Chess && !over && Rules.Threatened(chess.King(side));

        public override void Clear(int first, int seed)
        {
            First = first & 1; Count = 0; Winner = -1;
            made[0] = made[1] = 0;
            tried[0] = tried[1] = -1;
            over = Timed = false;
            Left = Whole;
            Rules.Lay(First);
        }

        public override bool Fits(int move) => Fits(0, move) || Fits(1, move);
        public override bool Fits(int side, int move) => !over && move >= 0 && move < Cells * Cells && Flying(side) == null && Rules.Find(side, move / Cells, move % Cells, out _);
        public override bool Moves(int side, int cell) => !over && Rules.Moves(side, cell);
        public override int Between(int side, int from, int to) => from >= 0 && Fits(side, from * Cells + to) ? from * Cells + to : -1;
        public override int Start(int side) => Chess ? (side == 0 ? 1 : 6) * Side + (First == 0 ? 3 : 4) : side == 0 ? 2 * Side + 2 : 5 * Side + 5;

        public override bool Play(int move) => Play(0, move) || Play(1, move);
        public override bool Play(int side, int move)
        {
            if (over || move < 0 || move >= Cells * Cells || Flying(side) != null || !Rules.Find(side, move / Cells, move % Cells, out var m)) return false;
            // A visitor's own move is made again whenever the room's owner hasn't heard of it yet. It has come a bit further by then.
            int which = (made[side] & 255) * Range + move;
            if (tried[side] != which) { tried[side] = which; since[side] = 0f; }
            Rules.Launch(move / Cells, m, since[side]);
            made[side]++;
            Count++;
            return true;
        }

        /// <summary>By the time we heard of their move it couldn't be made any more. It doesn't wait until it can.</summary>
        public override void Refuse(int side) => made[side]++;

        public override void Tick(float dt, bool ours)
        {
            for (int side = 0; side < 2; side++) since[side] += dt;
            if (over) return;
            if (Count > 0) Left = Math.Max(0f, Left - dt);
            if (!ours) // what comes of it we'll hear
            {
                foreach (var f in Rules.Flights) if (f != null) f.Time = Math.Min(f.Time + dt, f.Duration);
                return;
            }
            int was = Rules.Events;
            Rules.Step(dt);
            Count += Rules.Events - was;
            if (Rules.Winner >= 0) { Winner = Rules.Winner; over = true; return; }
            if (Left > 0f) return;
            float ahead = Rules.Army(0) - Rules.Army(1);
            Winner = ahead > 0f ? 0 : ahead < 0f ? 1 : -1;
            over = Timed = true;
            Count++;
        }

        public override int Hint(int move, float left, Random dice) => left > 0.5f ? Point(move / Cells, -1) : Point(left > 0f ? move / Cells : move % Cells, move / Cells);

        // ------------------------------------------------------------------ somebody to play against

        readonly BoardBot[] bots = new BoardBot[2];

        /// <summary>What a bot on this side would do. skill: 0 to 2.</summary>
        public int Think(int side, int skill, Random dice)
        {
            if (over || Flying(side) != null) return -1;
            bots[side] ??= new BoardBot(Rules, side, dice.Next());
            return bots[side].Choose(skill * 0.5f, out var piece, out int to) ? piece.Square * Cells + to : -1;
        }

        public override int Think(int skill, Random dice)
        {
            int side = dice.Next(2), move = Think(side, skill, dice);
            return move >= 0 ? move : Think(1 - side, skill, dice);
        }

        // ------------------------------------------------------------------ for the other machines

        public override void Save(byte[] to)
        {
            Array.Clear(to, 0, 49);
            int still = 0;
            foreach (var p in Rules.Pieces)
            {
                if (p.Flying) continue;
                to[p.Square / 2] |= (byte)((int)p.Kind % 6 + 1 + 6 * p.Owner << (p.Square & 1) * 4);
                int corner = Chess && !p.Moved ? Unmoved(p.Square, p.Owner, p.Kind) : -1;
                if (corner >= 0) still |= 1 << corner;
            }
            to[32] = (byte)still;
            for (int side = 0; side < 2; side++)
            {
                var f = Flying(side);
                if (f != null)
                {
                    int i = 33 + side * 4;
                    to[i] = (byte)(f.From | 64 | (f.Move.Capture ? 128 : 0));
                    to[i + 1] = (byte)(f.Move.To | (f.Move.Over >= 0 ? 64 : 0) | (f.Move.Hop ? 128 : 0));
                    to[i + 2] = (byte)((int)f.Piece.Kind | (f.Rook != null ? 64 : 0));
                    to[i + 3] = (byte)Math.Min(255, (int)(f.Time * 255f));
                }
                to[41 + side] = (byte)(Chess && chess.Double[side] != null && !chess.Double[side].Dead ? chess.Double[side].Square + 1 : 0);
                to[43 + side] = (byte)made[side];
            }
            to[45] = (byte)Count;
            to[46] = (byte)(First | Winner + 1 << 1 | (over ? 8 : 0) | (Timed ? 16 : 0));
            int left = (int)Math.Ceiling(Left * 100f - 0.01f);
            to[47] = (byte)left; to[48] = (byte)(left >> 8);
        }

        /// <summary>Which of the six that castle with each other this is, or -1.</summary>
        int Unmoved(int square, int side, PieceKind kind)
        {
            int column = square - (side == 0 ? 0 : 7 * Side);
            return kind == PieceKind.King && column == (First == 0 ? 3 : 4) ? side * 3 : kind == PieceKind.Rook && column == 0 ? side * 3 + 1 : kind == PieceKind.Rook && column == 7 ? side * 3 + 2 : -1;
        }

        public override void Load(byte[] from)
        {
            First = from[46] & 1;
            Count = from[45];
            Rules.Clear();
            for (int c = 0; c < Cells; c++)
            {
                int what = from[c / 2] >> (c & 1) * 4 & 15, owner = what > 6 ? 1 : 0, kind = (what - 1) % 6;
                if (what == 0 || what > 12 || !Chess && (kind > 1 || !CheckersRules.Dark(c))) continue;
                var p = Rules.Add(owner, (PieceKind)(Chess ? kind : kind + (int)PieceKind.Man), c);
                int corner = Unmoved(c, owner, p.Kind);
                p.Moved = !Chess || corner < 0 || (from[32] >> corner & 1) == 0;
            }
            for (int side = 0; side < 2; side++)
            {
                made[side] = from[43 + side];
                Fly(side, from, 33 + side * 4);
                int d = from[41 + side];
                if (Chess && d > 0 && d <= Cells)
                {
                    var f = Flying(side);
                    var pawn = f != null && f.Move.To == d - 1 ? f.Piece : Rules.Cells[d - 1];
                    if (pawn != null && pawn.Owner == side && pawn.Kind == PieceKind.Pawn) chess.Double[side] = pawn;
                }
            }
            Left = Math.Min(Whole, (from[47] | from[48] << 8) / 100f);
            bool lost0 = Rules.HasLost(0), lost1 = Rules.HasLost(1);
            over = (from[46] & 8) != 0 || lost0 || lost1;
            Timed = over && (from[46] & 16) != 0;
            Winner = !over ? -1 : lost0 != lost1 ? lost0 ? 1 : 0 : Math.Min(from[46] >> 1 & 3, 2) - 1;
        }

        void Fly(int side, byte[] from, int i)
        {
            if ((from[i] & 64) == 0) return;
            int start = from[i] & 63, to = from[i + 1] & 63, kind = from[i + 2] & 7;
            if (start == to || (kind >= (int)PieceKind.Man) == Chess) return;
            var move = new BoardMove(to, (from[i] & 128) != 0, (from[i + 1] & 128) != 0);
            if ((from[i + 1] & 64) != 0) move.Over = Chess ? start / Side * Side + to % Side : (start + to) / 2;
            BoardPiece rook = null;
            if ((from[i + 2] & 64) != 0 && start / Side == to / Side && Math.Abs(start - to) == 2)
            {
                move = ChessRules.Castles(start, to % Side);
                rook = Rules.Add(side, PieceKind.Rook, move.RookTo, true);
                rook.Moved = true;
            }
            var piece = Rules.Add(side, (PieceKind)kind, to, true);
            piece.Moved = true;
            int steps = BoardRules.Distance(start, to), which = (made[side] - 1 & 255) * Range + start * Cells + to;
            var f = new Flight { Piece = piece, Rook = rook, Move = move, From = start, Steps = steps, Duration = BoardRules.FlightTime(steps), Time = from[i + 3] / 255f };
            // We've seen it begin here, if it's ours: then it goes on from where it is.
            if (tried[side] == which) f.Time = Math.Min(f.Duration, Math.Max(f.Time, since[side]));
            Rules.Resume(side, f);
        }
    }
}
