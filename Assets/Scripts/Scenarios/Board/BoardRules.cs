using System;
using System.Collections.Generic;

// Turn-free board games: the rules only, with no Unity types, so they can be tested on their own.
// Squares are numbered rank * 8 + file. Player 1 starts on ranks 0+, Player 2 on ranks 7 and below.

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
}

public enum MoveResult { Illegal, Started, Queued }

/// <summary>
/// There are no turns. Each player moves whenever they like, one piece at a time: a move takes a moment to
/// travel, and the next one starts when it lands (it can be lined up early). Whatever enemy stands on the
/// landing square at that instant is taken, so a target that has already left has dodged.
/// </summary>
public abstract class BoardRules
{
    public const int Size = 8;

    public readonly BoardPiece[] Cells = new BoardPiece[Size * Size]; // standing pieces only
    public readonly List<BoardPiece> Pieces = new List<BoardPiece>(); // everything still in play
    public readonly Flight[] Flights = new Flight[2];
    public readonly int[] MoveCount = new int[2];
    public int Winner { get; private set; } = -1;

    public event Action<Flight> Launched;
    /// <summary>The flight, and whether it took something.</summary>
    public event Action<Flight, bool> Landed;
    public event Action<BoardPiece> Taken, Promoted;
    /// <summary>A target got away. The argument is the player who dodged.</summary>
    public event Action<int> Dodged;
    /// <summary>A lined-up move was no longer possible when its time came.</summary>
    public event Action<int> QueueDropped;

    readonly BoardPiece[] queuedPiece = new BoardPiece[2];
    readonly int[] queuedTo = { -1, -1 };
    readonly List<BoardMove> scratch = new List<BoardMove>(32);

    // ---------------------------------------------------------------- per game

    public abstract float Value(PieceKind kind);
    /// <summary>Every move the piece could make from piece.Square as the board stands.</summary>
    public abstract void Legal(BoardPiece piece, List<BoardMove> into);
    protected abstract bool HasLost(int player);
    /// <summary>What a piece turns into on this square (itself if nothing happens).</summary>
    public abstract PieceKind KindAfter(BoardPiece piece, int square);
    protected virtual void OnLaunch(Flight f) { }

    // ---------------------------------------------------------------- helpers

    public static int At(int file, int rank) => rank * Size + file;
    public static int File(int square) => square % Size;
    public static int Rank(int square) => square / Size;
    public static bool Inside(int file, int rank) => file >= 0 && file < Size && rank >= 0 && rank < Size;
    public static int Distance(int a, int b) => Math.Max(Math.Abs(File(a) - File(b)), Math.Abs(Rank(a) - Rank(b)));
    /// <summary>Rank counted from the player's own side.</summary>
    public static int Advance(int player, int square) => player == 0 ? Rank(square) : Size - 1 - Rank(square);
    /// <summary>+1 or -1: which way the player's pieces march.</summary>
    public static int Forward(int player) => player == 0 ? 1 : -1;

    protected BoardPiece Add(int owner, PieceKind kind, int square)
    {
        var p = new BoardPiece { Owner = owner, Kind = kind, Square = square };
        Cells[square] = p;
        Pieces.Add(p);
        return p;
    }

    public float Army(int player)
    {
        float sum = 0f;
        foreach (var p in Pieces) if (p.Owner == player) sum += Value(p.Kind);
        return sum;
    }

    /// <summary>The player's piece standing on (or about to land on) a square.</summary>
    public BoardPiece Own(int player, int square)
    {
        if (square < 0) return null;
        var f = Flights[player];
        if (f != null && f.Piece.Square == square) return f.Piece;
        if (f != null && f.Rook != null && f.Rook.Square == square) return f.Rook;
        var p = Cells[square];
        return p != null && p.Owner == player ? p : null;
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

    /// <summary>Moves the player could order now. While their last move is in the air, it counts as already landed.</summary>
    public void Preview(BoardPiece piece, List<BoardMove> into)
    {
        var f = Flights[piece.Owner];
        if (f == null) { Legal(piece, into); return; }
        int to = f.Piece.Square, over = f.Move.Over;
        BoardPiece under = Cells[to], jumped = over >= 0 ? Cells[over] : null, underRook = f.Rook != null ? Cells[f.Rook.Square] : null;
        var kind = f.Piece.Kind;
        if (over >= 0) Cells[over] = null;
        Cells[to] = f.Piece;
        f.Piece.Kind = KindAfter(f.Piece, to);
        if (f.Rook != null) Cells[f.Rook.Square] = f.Rook;
        Legal(piece, into);
        f.Piece.Kind = kind;
        if (f.Rook != null) Cells[f.Rook.Square] = underRook;
        Cells[to] = under;
        if (over >= 0) Cells[over] = jumped;
    }

    public MoveResult Order(BoardPiece piece, int to)
    {
        if (piece == null || piece.Dead || Winner >= 0) return MoveResult.Illegal;
        int p = piece.Owner;
        scratch.Clear();
        Preview(piece, scratch);
        int i = scratch.FindIndex(m => m.To == to);
        if (i < 0) return MoveResult.Illegal;
        if (Flights[p] != null) { queuedPiece[p] = piece; queuedTo[p] = to; return MoveResult.Queued; }
        Launch(piece, scratch[i]);
        return MoveResult.Started;
    }

    /// <summary>The square of the player's lined-up move, or -1.</summary>
    public int Queued(int player) => queuedPiece[player] != null ? queuedTo[player] : -1;
    public void Unqueue(int player) { queuedPiece[player] = null; queuedTo[player] = -1; }

    void Launch(BoardPiece piece, BoardMove move)
    {
        int steps = Distance(piece.Square, move.To);
        var f = new Flight { Piece = piece, Move = move, From = piece.Square, Steps = steps, Duration = FlightTime(steps) };
        Lift(piece, move.To);
        if (move.RookFrom >= 0) { f.Rook = Cells[move.RookFrom]; Lift(f.Rook, move.RookTo); }
        Flights[piece.Owner] = f;
        MoveCount[piece.Owner]++;
        OnLaunch(f);
        Launched?.Invoke(f);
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
        Advance(first, dt);
        Advance(1 - first, dt);
    }

    void Advance(int player, float dt)
    {
        var f = Flights[player];
        if (f == null || Winner >= 0) return;
        f.Time += dt;
        if (!f.Move.Hop)
        {
            int dx = Math.Sign(File(f.Move.To) - File(f.From)), dy = Math.Sign(Rank(f.Move.To) - Rank(f.From));
            while (f.Passed + 1 < f.Steps && f.Along * f.Steps >= f.Passed + 1)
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
        bool took = Take(player, square);
        if (f.Move.Over >= 0) took |= Take(player, f.Move.Over);
        PutDown(f.Piece, square);
        if (f.Rook != null) { took |= Take(player, f.Rook.Square); PutDown(f.Rook, f.Rook.Square); }

        Landed?.Invoke(f, took);
        if (f.Move.Capture && !took) Dodged?.Invoke(1 - player);
        var kind = KindAfter(f.Piece, square);
        if (kind != f.Piece.Kind) { f.Piece.Kind = kind; Promoted?.Invoke(f.Piece); }

        if (queuedPiece[player] == null || Winner >= 0) return;
        var next = queuedPiece[player];
        int to = queuedTo[player];
        Unqueue(player);
        if (Order(next, to) == MoveResult.Illegal) QueueDropped?.Invoke(player);
    }

    bool Take(int by, int square)
    {
        var victim = Cells[square];
        if (victim == null || victim.Owner == by) return false;
        Cells[square] = null;
        victim.Dead = true;
        Pieces.Remove(victim);
        if (queuedPiece[victim.Owner] == victim) Unqueue(victim.Owner);
        Taken?.Invoke(victim);
        if (Winner < 0 && HasLost(victim.Owner)) Winner = by;
        return true;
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
    readonly BoardPiece[] doubleStep = new BoardPiece[2]; // the pawn each player just moved two squares, if that was their last move

    public BoardPiece King(int player) => kings[player];

    public ChessRules()
    {
        PieceKind[] back = { PieceKind.Rook, PieceKind.Knight, PieceKind.Bishop, PieceKind.Queen, PieceKind.King, PieceKind.Bishop, PieceKind.Knight, PieceKind.Rook };
        for (int p = 0; p < 2; p++)
            for (int file = 0; file < Size; file++)
            {
                var piece = Add(p, back[file], At(file, p == 0 ? 0 : 7));
                if (piece.Kind == PieceKind.King) kings[p] = piece;
                Add(p, PieceKind.Pawn, At(file, p == 0 ? 1 : 6));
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

    protected override bool HasLost(int player) => kings[player].Dead;
    public override PieceKind KindAfter(BoardPiece piece, int square) =>
        piece.Kind == PieceKind.Pawn && Advance(piece.Owner, square) == Size - 1 ? PieceKind.Queen : piece.Kind;

    protected override void OnLaunch(Flight f) =>
        doubleStep[f.Piece.Owner] = f.Piece.Kind == PieceKind.Pawn && f.Steps == 2 ? f.Piece : null;

    public override void Legal(BoardPiece piece, List<BoardMove> into)
    {
        int file = File(piece.Square), rank = Rank(piece.Square);
        switch (piece.Kind)
        {
            case PieceKind.Pawn: Pawn(piece, file, rank, into); break;
            case PieceKind.Knight:
                for (int i = 0; i < 8; i++) Reach(piece, file + Knight[i, 0], rank + Knight[i, 1], true, into);
                break;
            case PieceKind.Bishop: Slide(piece, file, rank, 4, 8, into); break;
            case PieceKind.Rook: Slide(piece, file, rank, 0, 4, into); break;
            case PieceKind.Queen: Slide(piece, file, rank, 0, 8, into); break;
            case PieceKind.King:
                for (int i = 0; i < 8; i++) Reach(piece, file + Around[i, 0], rank + Around[i, 1], false, into);
                Castle(piece, 7, into);
                Castle(piece, 0, into);
                break;
        }
    }

    /// <summary>Adds the square if it's free or holds an enemy. True if a slider could carry on past it.</summary>
    bool Reach(BoardPiece piece, int file, int rank, bool hop, List<BoardMove> into)
    {
        if (!Inside(file, rank)) return false;
        var there = Cells[At(file, rank)];
        if (there != null && there.Owner == piece.Owner) return false;
        into.Add(new BoardMove(At(file, rank), there != null, hop));
        return there == null;
    }

    void Slide(BoardPiece piece, int file, int rank, int from, int to, List<BoardMove> into)
    {
        for (int d = from; d < to; d++)
            for (int k = 1; k < Size; k++)
                if (!Reach(piece, file + Around[d, 0] * k, rank + Around[d, 1] * k, false, into)) break;
    }

    void Pawn(BoardPiece piece, int file, int rank, List<BoardMove> into)
    {
        int ahead = rank + Forward(piece.Owner);
        if (!Inside(file, ahead)) return;
        if (Cells[At(file, ahead)] == null)
        {
            into.Add(new BoardMove(At(file, ahead)));
            int two = ahead + Forward(piece.Owner);
            if (Advance(piece.Owner, piece.Square) == 1 && Cells[At(file, two)] == null) into.Add(new BoardMove(At(file, two)));
        }
        for (int side = -1; side <= 1; side += 2)
        {
            if (!Inside(file + side, ahead)) continue;
            var there = Cells[At(file + side, ahead)];
            if (there != null && there.Owner != piece.Owner) into.Add(new BoardMove(At(file + side, ahead), true));
            var beside = Cells[At(file + side, rank)];
            if (there == null && beside != null && beside == doubleStep[1 - piece.Owner]) // en passant
                into.Add(new BoardMove(At(file + side, ahead), true, false, beside.Square));
        }
    }

    void Castle(BoardPiece king, int rookFile, List<BoardMove> into)
    {
        if (king.Moved) return;
        int rank = Rank(king.Square), file = File(king.Square), dir = Math.Sign(rookFile - file);
        var rook = Cells[At(rookFile, rank)];
        if (rook == null || rook.Moved || rook.Kind != PieceKind.Rook || rook.Owner != king.Owner) return;
        for (int f = file + dir; f != rookFile; f += dir) if (Cells[At(f, rank)] != null) return;
        into.Add(new BoardMove(At(file + 2 * dir, rank), hop: true) { RookFrom = rook.Square, RookTo = At(file + dir, rank) });
    }
}

/// <summary>
/// Checkers without turns. Jumps are never forced, and a multi-jump is just several quick moves.
/// The square a piece is heading for is reserved, because checkers can't be taken by landing on them.
/// </summary>
public sealed class CheckersRules : BoardRules
{
    public CheckersRules()
    {
        for (int square = 0; square < Size * Size; square++)
        {
            int rank = Rank(square);
            if (Dark(square) && (rank < 3 || rank > 4)) Add(rank < 3 ? 0 : 1, PieceKind.Man, square);
        }
    }

    public static bool Dark(int square) => (File(square) + Rank(square)) % 2 == 0;

    public override float Value(PieceKind kind) => kind == PieceKind.Crowned ? 2f : 1f;
    protected override bool HasLost(int player) => !Pieces.Exists(p => p.Owner == player);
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
        int file = File(piece.Square), rank = Rank(piece.Square), ahead = Forward(piece.Owner);
        for (int dy = -1; dy <= 1; dy += 2)
        {
            if (dy != ahead && piece.Kind != PieceKind.Crowned) continue;
            for (int dx = -1; dx <= 1; dx += 2)
            {
                if (!Inside(file + dx, rank + dy)) continue;
                int near = At(file + dx, rank + dy);
                if (Free(near)) { into.Add(new BoardMove(near)); continue; }
                var there = Cells[near];
                if (there == null || there.Owner == piece.Owner || !Inside(file + 2 * dx, rank + 2 * dy)) continue;
                int far = At(file + 2 * dx, rank + 2 * dy);
                if (Free(far)) into.Add(new BoardMove(far, true, true, near));
            }
        }
    }
}
