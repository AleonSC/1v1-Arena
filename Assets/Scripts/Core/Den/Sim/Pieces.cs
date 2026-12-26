namespace Den.Sim
{
    /// <summary>
    /// A game on a board of 8 by 8 where you pick a piece up and put it down somewhere else. A square is row * 8 + column: row 0 is
    /// side 0's own, column 0 is by the shelf, so it's on the right of whoever sits at side 0.
    /// </summary>
    public abstract class Pieces : TableGame
    {
        public const int Side = 8, Cells = Side * Side;

        /// <summary>A square, and 64 times the one they've picked a piece up from, plus one.</summary>
        public override int Far => Cells * (Cells + 1) - 1;

        /// <summary>What they point at: a square, and the one they've picked a piece up from, or -1.</summary>
        public static int Pointed(int hover) => hover % Cells;
        public static int Picked(int hover) => hover / Cells - 1;
        public static int Point(int cell, int picked) => cell + Cells * (picked + 1);

        /// <summary>Only the dark squares are played on.</summary>
        public virtual bool Dark => false;
        /// <summary>The piece they have to go on with, or -1.</summary>
        public virtual int Held => -1;
        /// <summary>Whose piece stands on a square, or -1, and what it is.</summary>
        public abstract int Whose(int cell);
        public abstract PieceKind Kind(int cell);
        /// <summary>Whether a side can do something with what's on a square.</summary>
        public abstract bool Moves(int side, int cell);
        /// <summary>The move that takes a side's piece from one square to another, or -1.</summary>
        public abstract int Between(int side, int from, int to);

        public override int Aim(int hover) => Aim(Turn, hover);
        public override int Aim(int side, int hover) => Picked(hover) < 0 ? -1 : Between(side, Picked(hover), Pointed(hover));
    }
}
