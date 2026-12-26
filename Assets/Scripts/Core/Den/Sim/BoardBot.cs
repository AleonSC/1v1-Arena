using System;
using System.Collections.Generic;

namespace Den.Sim
{
    /// <summary>
    /// Picks moves for the computer player. It looks one move ahead: what can I win, what am I leaving to be
    /// taken, and which of my pieces should get out of the way. For chess and checkers without turns.
    /// </summary>
    public sealed class BoardBot
    {
        const float KingValue = 60f;

        readonly BoardRules rules;
        readonly int me;
        readonly Random rng;
        readonly List<BoardMove> moves = new List<BoardMove>(32), replies = new List<BoardMove>(32), recaptures = new List<BoardMove>(32);
        readonly List<BoardPiece> mine = new List<BoardPiece>(16);
        BoardPiece lastPiece;
        int lastFrom = -1;

        public BoardBot(BoardRules rules, int player, int seed)
        {
            this.rules = rules; me = player; rng = new Random(seed);
        }

        float Worth(BoardPiece p) => p.Kind == PieceKind.King ? KingValue : rules.Value(p.Kind);

        /// <summary>skill: 0 = careless, 1 = sharp. False if there is nothing to move.</summary>
        public bool Choose(float skill, out BoardPiece piece, out int to)
        {
            piece = null; to = -1;
            float caution = 0.3f + 0.65f * skill, noise = 1.6f - 1.5f * skill, best = float.NegativeInfinity;

            // Picture the enemy's move in progress as already finished: whatever it lands on is lost unless it moves.
            var incoming = rules.Flights[1 - me];
            BoardPiece target = null;
            if (incoming != null)
            {
                int hit = incoming.Move.Over >= 0 ? incoming.Move.Over : incoming.Move.To;
                target = rules.Cells[hit];
                if (target != null && target.Owner != me) target = null;
            }

            mine.Clear();
            foreach (var p in rules.Pieces) if (p.Owner == me && !p.Flying) mine.Add(p);
            foreach (var p in mine)
            {
                moves.Clear();
                rules.Legal(p, moves);
                foreach (var m in moves)
                {
                    float score = Score(p, m, caution) + (float)rng.NextDouble() * noise;
                    if (target != null && target != p) score -= Worth(target) * caution;
                    if (p == lastPiece) score -= m.To == lastFrom ? 0.5f : 0.1f; // don't shuffle back and forth
                    if (score <= best) continue;
                    best = score; piece = p; to = m.To;
                }
            }
            if (piece == null) return false;
            lastPiece = piece; lastFrom = piece.Square;
            return true;
        }

        float Score(BoardPiece piece, BoardMove m, float caution)
        {
            float before = Position(piece);
            var undo = Apply(piece, m);
            // Far-off targets have longer to dodge.
            float gain = undo.Hit != null ? Worth(undo.Hit) * (1f - 0.04f * BoardRules.Distance(undo.From, m.To)) : 0f;
            gain += rules.Value(piece.Kind) - rules.Value(undo.Kind); // promotion
            gain += Position(piece) - before;
            gain -= caution * BestCapture(1 - me);
            gain += 0.3f * Math.Min(4f, BestCapture(me));
            Revert(piece, undo);
            return gain;
        }

        /// <summary>The most a player can net with one capture, allowing for being taken back.</summary>
        float BestCapture(int player)
        {
            float best = 0f;
            for (int s = 0; s < rules.Cells.Length; s++)
            {
                var p = rules.Cells[s];
                if (p == null || p.Owner != player) continue;
                replies.Clear();
                rules.Legal(p, replies);
                for (int i = 0; i < replies.Count; i++)
                {
                    var m = replies[i];
                    if (!m.Capture) continue;
                    var victim = rules.Cells[m.Over >= 0 ? m.Over : m.To];
                    float net = Worth(victim);
                    if (net <= best) continue;
                    var undo = Apply(p, m);
                    if (victim.Kind != PieceKind.King && CanHit(1 - player, m.To)) net -= Worth(p);
                    Revert(p, undo);
                    if (net > best) best = net;
                }
            }
            return best;
        }

        bool CanHit(int player, int square)
        {
            foreach (var p in rules.Cells)
            {
                if (p == null || p.Owner != player) continue;
                recaptures.Clear();
                rules.Legal(p, recaptures);
                foreach (var m in recaptures) if (m.Capture && (m.To == square || m.Over == square)) return true;
            }
            return false;
        }

        /// <summary>Small nudges: develop, push, and close in on the enemy late in the game.</summary>
        float Position(BoardPiece p)
        {
            int column = BoardRules.Column(p.Square), row = BoardRules.Row(p.Square), up = BoardRules.Advance(p.Owner, p.Square);
            float centre = 3.5f - Math.Max(Math.Abs(column - 3.5f), Math.Abs(row - 3.5f)); // 0 edge .. 3 middle
            bool late = rules.Pieces.Count <= 14;
            switch (p.Kind)
            {
                case PieceKind.Pawn: return up * (late ? 0.15f : 0.05f) + (column == 3 || column == 4 ? up * 0.08f : 0f) + (up >= 5 ? (up - 4) * 0.5f : 0f);
                case PieceKind.Knight: case PieceKind.Bishop: return centre * 0.15f - (late ? Near(p) * 0.05f : 0f);
                case PieceKind.Rook: case PieceKind.Queen: return centre * 0.03f - (late ? Near(p) * 0.08f : 0f);
                case PieceKind.King: return -up * (late ? 0f : 0.25f);
                case PieceKind.Man: return up * 0.07f + (up == 0 ? 0.15f : 0f) + centre * 0.03f;
                default: return centre * 0.05f - Near(p) * 0.08f;
            }
        }

        /// <summary>Distance to the enemy king, or in checkers to the closest enemy.</summary>
        float Near(BoardPiece p)
        {
            int best = 8;
            foreach (var e in rules.Pieces)
                if (e.Owner != p.Owner && (e.Kind == PieceKind.King || e.Kind >= PieceKind.Man)) best = Math.Min(best, BoardRules.Distance(p.Square, e.Square));
            return best;
        }

        // ---------------------------------------------------------------- trying a move out on the board

        struct Undo { public int From, HitAt; public BoardPiece Hit; public PieceKind Kind; }

        Undo Apply(BoardPiece piece, BoardMove m)
        {
            var u = new Undo { From = piece.Square, Kind = piece.Kind, HitAt = m.Over >= 0 ? m.Over : m.To };
            u.Hit = rules.Cells[u.HitAt];
            rules.Cells[u.HitAt] = null;
            rules.Cells[u.From] = null;
            rules.Cells[m.To] = piece;
            piece.Square = m.To;
            piece.Kind = rules.KindAfter(piece, m.To);
            return u;
        }

        void Revert(BoardPiece piece, Undo u)
        {
            rules.Cells[piece.Square] = null;
            piece.Square = u.From;
            piece.Kind = u.Kind;
            rules.Cells[u.From] = piece;
            rules.Cells[u.HitAt] = u.Hit;
        }
    }
}
