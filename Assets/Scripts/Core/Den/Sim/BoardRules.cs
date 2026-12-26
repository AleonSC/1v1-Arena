using System;
using System.Collections.Generic;

namespace Den.Sim
{
    // Chess and checkers without turns: the rules only. Fast.cs makes a game for the table in the nook of them. Squares are numbered as
    // in Pieces: side 0 starts on rows 0 and up, side 1 on rows 7 and down.

    public enum PieceKind : byte { Pawn, Knight, Bishop, Rook, Queen, King, Man, Crowned }

    public sealed class BoardPiece
    {
        public int Owner;
        public PieceKind Kind;
        /// <summary>Where it stands, or where it will land while Flying.</summary>
        public int Square;
        public bool Moved, Flying, Dead;
    }

    public struct BoardMove
    {
        public int To;
        /// <summary>A square whose piece is taken without landing on it (checkers jump, en passant). -1 = none.</summary>
        public int Over;
        /// <summary>Castling: the rook's trip. -1 = none.</summary>
        public int RookFrom, RookTo;
        /// <summary>Goes over whatever is in between.</summary>
        public bool Hop;
        /// <summary>An enemy was there to be taken when the move was made.</summary>
        public bool Capture;

        public BoardMove(int to, bool capture = false, bool hop = false, int over = -1)
        {
            To = to; Capture = capture; Hop = hop; Over = over; RookFrom = RookTo = -1;
        }
    }

    /// <summary>A piece on its way to a square. It can't be taken until it lands.</summary>
    public sealed class Flight
    {
        public BoardPiece Piece, Rook;
        public BoardMove Move;
        public int From, Steps, Passed;
        public float Time, Duration;

        public float Left => Duration - Time;
        /// <summary>0..1 of the way there, easing in and out.</summary>
        public float Along { get { float t = Math.Max(0f, Math.Min(1f, Time / Duration)); return t * t * (3f - 2f * t); } }
        /// <summary>It has come as far as the next square on its way.</summary>
        public bool Next => Passed + 1 < Steps && Along * Steps >= Passed + 1;
    }

    /// <summary>
    /// There are no turns. Each side moves whenever it likes, one piece at a time: a move takes a moment to travel, and the next one can
    /// start when it has landed. Whatever enemy stands on the landing square at that instant is taken, so a target that has already
    /// left has dodged.
    /// </summary>
    public abstract class BoardRules
    {
        public const int Size = 8;

        public readonly BoardPiece[] Cells = new BoardPiece[Size * Size]; // standing pieces only
        public readonly List<BoardPiece> Pieces = new List<BoardPiece>(); // everything still in play
        public readonly Flight[] Flights = new Flight[2];
        public int Winner { get; private set; } = -1;
        /// <summary>How often something has taken off or landed.</summary>
        public int Events { get; private set; }

        readonly List<BoardPiece> spare = new List<BoardPiece>();
        readonly List<BoardMove> scratch = new List<BoardMove>(32);

        // ---------------------------------------------------------------- per game

        public abstract float Value(PieceKind kind);
        /// <summary>Every move the piece could make from piece.Square as the board stands.</summary>
        public abstract void Legal(BoardPiece piece, List<BoardMove> into);
        public abstract bool HasLost(int player);
        /// <summary>What a piece turns into on this square (itself if nothing happens).</summary>
        public abstract PieceKind KindAfter(BoardPiece piece, int square);
        /// <summary>Everything where it begins. first: the side with the white pieces.</summary>
        public abstract void Lay(int first);
        protected virtual void OnLaunch(Flight f) { }

        // ---------------------------------------------------------------- helpers

        public static int At(int column, int row) => row * Size + column;
        public static int Column(int square) => square % Size;
        public static int Row(int square) => square / Size;
        public static bool Inside(int column, int row) => column >= 0 && column < Size && row >= 0 && row < Size;
        public static int Distance(int a, int b) => Math.Max(Math.Abs(Column(a) - Column(b)), Math.Abs(Row(a) - Row(b)));
        /// <summary>Row counted from the player's own side.</summary>
        public static int Advance(int player, int square) => player == 0 ? Row(square) : Size - 1 - Row(square);
        /// <summary>+1 or -1: which way the player's pieces march.</summary>
        public static int Forward(int player) => player == 0 ? 1 : -1;

        /// <summary>An empty board.</summary>
        public virtual void Clear()
        {
            spare.AddRange(Pieces);
            Pieces.Clear();
            Array.Clear(Cells, 0, Cells.Length);
            Flights[0] = Flights[1] = null;
            Winner = -1;
            Events = 0;
        }

        /// <summary>One more piece. While it's flying it isn't on its square yet.</summary>
        public virtual BoardPiece Add(int owner, PieceKind kind, int square, bool flying = false)
        {
            BoardPiece p;
            if (spare.Count > 0) { p = spare[spare.Count - 1]; spare.RemoveAt(spare.Count - 1); } else p = new BoardPiece();
            p.Owner = owner; p.Kind = kind; p.Square = square; p.Flying = flying; p.Moved = p.Dead = false;
            if (!flying) Cells[square] = p;
            Pieces.Add(p);
            return p;
        }

        public float Army(int player)
        {
            float sum = 0f;
            foreach (var p in Pieces) if (p.Owner == player) sum += Value(p.Kind);
            return sum;
        }

        /// <summary>Could the enemy take this piece right now, or is something already on its way to do so?</summary>
        public bool Threatened(BoardPiece piece)
        {
            if (piece == null || piece.Dead || piece.Flying) return false;
            var f = Flights[1 - piece.Owner];
            if (f != null && (f.Move.To == piece.Square || f.Move.Over == piece.Square)) return true;
            foreach (var enemy in Pieces)
            {
                if (enemy.Owner == piece.Owner || enemy.Flying) continue;
                scratch.Clear();
                Legal(enemy, scratch);
                foreach (var m in scratch) if (m.Capture && (m.To == piece.Square || m.Over == piece.Square)) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- moving

        /// <summary>The move of the player's piece on one square to another. False if there's none.</summary>
        public bool Find(int player, int from, int to, out BoardMove move)
        {
            move = default;
            var piece = Cells[from];
            if (piece == null || piece.Owner != player) return false;
            scratch.Clear();
            Legal(piece, scratch);
            foreach (var m in scratch) if (m.To == to) { move = m; return true; }
            return false;
        }

        /// <summary>Whether the player's piece on this square can go anywhere.</summary>
        public bool Moves(int player, int square)
        {
            var piece = Cells[square];
            if (piece == null || piece.Owner != player) return false;
            scratch.Clear();
            Legal(piece, scratch);
            return scratch.Count > 0;
        }

        public void Launch(int from, BoardMove move, float time)
        {
            var piece = Cells[from];
            int steps = Distance(from, move.To);
            var f = new Flight { Piece = piece, Move = move, From = from, Steps = steps, Duration = FlightTime(steps), Time = time };
            Lift(piece, move.To);
            if (move.RookFrom >= 0) { f.Rook = Cells[move.RookFrom]; Lift(f.Rook, move.RookTo); }
            Flights[piece.Owner] = f;
            Events++;
            OnLaunch(f);
        }

        /// <summary>One that has been in the air for a while already.</summary>
        public void Resume(int player, Flight f)
        {
            while (f.Next) f.Passed++;
            Flights[player] = f;
        }

        /// <summary>Long moves are easier to see coming.</summary>
        public static float FlightTime(int steps) => 0.25f + 0.07f * steps;

        void Lift(BoardPiece piece, int to)
        {
            Cells[piece.Square] = null;
            piece.Square = to;
            piece.Flying = true;
            piece.Moved = true;
        }

        public void Step(float dt)
        {
            // When both land in the same frame, the one that got there first is standing when the other arrives.
            int first = Flights[0] != null && Flights[1] != null && Flights[1].Left < Flights[0].Left ? 1 : 0;
            Go(first, dt);
            Go(1 - first, dt);
        }

        void Go(int player, float dt)
        {
            var f = Flights[player];
            if (f == null || Winner >= 0) return;
            f.Time += dt;
            if (!f.Move.Hop)
            {
                int dx = Math.Sign(Column(f.Move.To) - Column(f.From)), dy = Math.Sign(Row(f.Move.To) - Row(f.From));
                while (f.Next)
                {
                    f.Passed++;
                    int square = f.From + (dy * Size + dx) * f.Passed;
                    if (Cells[square] == null) continue;
                    Land(player, f, square); // someone stepped into the way: hit them instead
                    return;
                }
            }
            if (f.Time >= f.Duration) Land(player, f, f.Move.To);
        }

        void Land(int player, Flight f, int square)
        {
            Flights[player] = null;
            Events++;
            Take(player, square);
            if (f.Move.Over >= 0) Take(player, f.Move.Over);
            PutDown(f.Piece, square);
            if (f.Rook != null) { Take(player, f.Rook.Square); PutDown(f.Rook, f.Rook.Square); }
            f.Piece.Kind = KindAfter(f.Piece, square);
        }

        void Take(int by, int square)
        {
            var victim = Cells[square];
            if (victim == null || victim.Owner == by) return;
            Cells[square] = null;
            victim.Dead = true;
            Pieces.Remove(victim);
            if (Winner < 0 && HasLost(victim.Owner)) Winner = by;
        }

        void PutDown(BoardPiece piece, int square)
        {
            Cells[square] = piece;
            piece.Square = square;
            piece.Flying = false;
        }
    }

    /// <summary>Chess without turns. There is no check or mate: you win by actually taking the king.</summary>
    public sealed class ChessRules : BoardRules
    {
        static readonly int[,] Knight = { { 1, 2 }, { 2, 1 }, { 2, -1 }, { 1, -2 }, { -1, -2 }, { -2, -1 }, { -2, 1 }, { -1, 2 } };
        static readonly int[,] Around = { { 1, 0 }, { 0, 1 }, { -1, 0 }, { 0, -1 }, { 1, 1 }, { -1, 1 }, { -1, -1 }, { 1, -1 } }; // straight first, then diagonal

        readonly BoardPiece[] kings = new BoardPiece[2];
        /// <summary>The pawn that each side has just moved two squares, if that was its last move.</summary>
        public readonly BoardPiece[] Double = new BoardPiece[2];

        public BoardPiece King(int player) => kings[player];

        public override void Clear()
        {
            base.Clear();
            kings[0] = kings[1] = Double[0] = Double[1] = null;
        }

        public override BoardPiece Add(int owner, PieceKind kind, int square, bool flying = false)
        {
            var p = base.Add(owner, kind, square, flying);
            if (kind == PieceKind.King) kings[owner] = p;
            return p;
        }

        public override void Lay(int first)
        {
            Clear();
            for (int p = 0; p < 2; p++)
                for (int column = 0; column < Size; column++)
                {
                    Add(p, Chess.Back(first, column), At(column, p == 0 ? 0 : 7));
                    Add(p, PieceKind.Pawn, At(column, p == 0 ? 1 : 6));
                }
        }

        public override float Value(PieceKind kind)
        {
            switch (kind)
            {
                case PieceKind.Pawn: return 1f;
                case PieceKind.Knight: case PieceKind.Bishop: return 3f;
                case PieceKind.Rook: return 5f;
                case PieceKind.Queen: return 9f;
                default: return 0f; // both sides always have their king, so it isn't counted
            }
        }

        public override bool HasLost(int player) => kings[player] == null || kings[player].Dead;
        public override PieceKind KindAfter(BoardPiece piece, int square) =>
            piece.Kind == PieceKind.Pawn && Advance(piece.Owner, square) == Size - 1 ? PieceKind.Queen : piece.Kind;

        protected override void OnLaunch(Flight f) =>
            Double[f.Piece.Owner] = f.Piece.Kind == PieceKind.Pawn && f.Steps == 2 ? f.Piece : null;

        public override void Legal(BoardPiece piece, List<BoardMove> into)
        {
            int column = Column(piece.Square), row = Row(piece.Square);
            switch (piece.Kind)
            {
                case PieceKind.Pawn: Pawn(piece, column, row, into); break;
                case PieceKind.Knight:
                    for (int i = 0; i < 8; i++) Reach(piece, column + Knight[i, 0], row + Knight[i, 1], true, into);
                    break;
                case PieceKind.Bishop: Slide(piece, column, row, 4, 8, into); break;
                case PieceKind.Rook: Slide(piece, column, row, 0, 4, into); break;
                case PieceKind.Queen: Slide(piece, column, row, 0, 8, into); break;
                case PieceKind.King:
                    for (int i = 0; i < 8; i++) Reach(piece, column + Around[i, 0], row + Around[i, 1], false, into);
                    Castle(piece, 7, into);
                    Castle(piece, 0, into);
                    break;
            }
        }

        /// <summary>Adds the square if it's free or holds an enemy. True if a slider could carry on past it.</summary>
        bool Reach(BoardPiece piece, int column, int row, bool hop, List<BoardMove> into)
        {
            if (!Inside(column, row)) return false;
            var there = Cells[At(column, row)];
            if (there != null && there.Owner == piece.Owner) return false;
            into.Add(new BoardMove(At(column, row), there != null, hop));
            return there == null;
        }

        void Slide(BoardPiece piece, int column, int row, int from, int to, List<BoardMove> into)
        {
            for (int d = from; d < to; d++)
                for (int k = 1; k < Size; k++)
                    if (!Reach(piece, column + Around[d, 0] * k, row + Around[d, 1] * k, false, into)) break;
        }

        void Pawn(BoardPiece piece, int column, int row, List<BoardMove> into)
        {
            int ahead = row + Forward(piece.Owner);
            if (!Inside(column, ahead)) return;
            if (Cells[At(column, ahead)] == null)
            {
                into.Add(new BoardMove(At(column, ahead)));
                int two = ahead + Forward(piece.Owner);
                if (Advance(piece.Owner, piece.Square) == 1 && Cells[At(column, two)] == null) into.Add(new BoardMove(At(column, two)));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                if (!Inside(column + side, ahead)) continue;
                var there = Cells[At(column + side, ahead)];
                if (there != null && there.Owner != piece.Owner) into.Add(new BoardMove(At(column + side, ahead), true));
                var beside = Cells[At(column + side, row)];
                if (there == null && beside != null && beside == Double[1 - piece.Owner]) // en passant
                    into.Add(new BoardMove(At(column + side, ahead), true, false, beside.Square));
            }
        }

        void Castle(BoardPiece king, int rookColumn, List<BoardMove> into)
        {
            if (king.Moved) return;
            int row = Row(king.Square), column = Column(king.Square), way = Math.Sign(rookColumn - column);
            var rook = Cells[At(rookColumn, row)];
            if (rook == null || rook.Moved || rook.Kind != PieceKind.Rook || rook.Owner != king.Owner) return;
            for (int c = column + way; c != rookColumn; c += way) if (Cells[At(c, row)] != null) return;
            into.Add(Castles(king.Square, column + 2 * way));
        }

        /// <summary>The king's trip to a column two further, and the rook's around it.</summary>
        public static BoardMove Castles(int from, int column)
        {
            int row = Row(from), way = Math.Sign(column - Column(from));
            return new BoardMove(At(column, row), hop: true) { RookFrom = At(way > 0 ? 7 : 0, row), RookTo = At(column - way, row) };
        }
    }

    /// <summary>
    /// Checkers without turns. Jumps are never forced, and a multi-jump is just several quick moves.
    /// The square a piece is heading for is reserved, because checkers can't be taken by landing on them.
    /// </summary>
    public sealed class CheckersRules : BoardRules
    {
        public override void Lay(int first)
        {
            Clear();
            for (int square = 0; square < Size * Size; square++)
            {
                int row = Row(square);
                if (Dark(square) && (row < 3 || row > 4)) Add(row < 3 ? 0 : 1, PieceKind.Man, square);
            }
        }

        public static bool Dark(int square) => (Column(square) + Row(square)) % 2 == 0;

        public override float Value(PieceKind kind) => kind == PieceKind.Crowned ? 2f : 1f;
        public override bool HasLost(int player)
        {
            foreach (var p in Pieces) if (p.Owner == player) return false;
            return true;
        }
        public override PieceKind KindAfter(BoardPiece piece, int square) =>
            Advance(piece.Owner, square) == Size - 1 ? PieceKind.Crowned : piece.Kind;

        bool Free(int square)
        {
            if (Cells[square] != null) return false;
            foreach (var f in Flights) if (f != null && f.Move.To == square) return false;
            return true;
        }

        public override void Legal(BoardPiece piece, List<BoardMove> into)
        {
            int column = Column(piece.Square), row = Row(piece.Square), ahead = Forward(piece.Owner);
            for (int dy = -1; dy <= 1; dy += 2)
            {
                if (dy != ahead && piece.Kind != PieceKind.Crowned) continue;
                for (int dx = -1; dx <= 1; dx += 2)
                {
                    if (!Inside(column + dx, row + dy)) continue;
                    int near = At(column + dx, row + dy);
                    if (Free(near)) { into.Add(new BoardMove(near)); continue; }
                    var there = Cells[near];
                    if (there == null || there.Owner == piece.Owner || !Inside(column + 2 * dx, row + 2 * dy)) continue;
                    int far = At(column + 2 * dx, row + 2 * dy);
                    if (Free(far)) into.Add(new BoardMove(far, true, true, near));
                }
            }
        }
    }
}
