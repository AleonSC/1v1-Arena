using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// What the right hand of somebody at the table does: takes a disc off their pile and holds it over the place they've chosen, picks up
    /// a man, or points at a card, and goes back to the table. Every machine works that out for itself, for both sides, from whose turn it
    /// is and Guest.Hover. Without turns both are at it all the time, and go along with whatever they've moved.
    /// </summary>
    public sealed class TableHand
    {
        /// <summary>How far it is off the table, 0 to 1, and where the disc in it is, or would be.</summary>
        public float Lift;
        public Vector3 At;
        public bool Holding;
        /// <summary>How far that disc has been turned on edge since it lay on the pile, 0 to 1.</summary>
        public float Tilt;
        float clock;

        /// <summary>How many discs this side has used of its half: they take turns, or nearly.</summary>
        public static int Used(TableGame board, int side) => (board.Count + (board.First == side ? 1 : 0)) / 2;

        /// <summary>Over a column, just above the rack.</summary>
        public static Vector3 Over(int column) => Floor.Hole(Mathf.Clamp(column, 0, Four.Wide - 1), Four.Tall + 0.75f);

        /// <summary>A place in the room as the guest on this side of the table sees it: to their right, up from their floor, and ahead.</summary>
        public static Vector3 Own(int side, Vector3 p)
        {
            Vector3 right = Floor.Right(side), ahead = Floor.Ahead(side), off = p;
            foreach (var s in Floor.Seats) if (s.Kind == Rest.Stool && s.Style == side) off = p - new Vector3(s.At.x, Floor.NookUp, s.At.y);
            return new Vector3(Vector3.Dot(off, right), off.y, Vector3.Dot(off, ahead));
        }

        /// <summary>Where the hand goes for what they point at, once it holds what it has to.</summary>
        public static Vector3 Target(TableGame board, Toy kind, int side, int hover)
        {
            if (board is CardGame cards) return cards.Reach(side, hover);
            if (board is Tower tower) return tower.Reach(side, hover);
            switch (kind)
            {
                case Toy.Four: return Over(hover);
                case Toy.Flip: return Floor.Place(kind, Mathf.Clamp(hover, 0, Flip.Cells - 1)) + Vector3.up * 0.05f;
                case Toy.Chess: case Toy.FastChess: case Toy.Draughts: case Toy.FastDraughts: return Over((Pieces)board, kind, side, hover);
                default: return Floor.Place(kind, Mathf.Clamp(hover, 0, Pairs.Cards - 1)) + Vector3.up * 0.035f;
            }
        }

        /// <summary>How far above a piece's foot they hold it.</summary>
        public static float Grip(PieceKind kind) => kind >= PieceKind.Man ? Floor.ManThick * 0.5f : Floor.High(kind) * 0.72f;

        static Vector3 Over(Pieces board, Toy kind, int side, int hover)
        {
            int cell = Pieces.Pointed(hover), picked = Pieces.Picked(hover);
            if (board is Fast fast)
            {
                var f = fast.Flying(side);
                if (f != null) return Way(kind, f) + Vector3.up * (Grip(f.Piece.Kind) + 0.012f);
                if (picked >= 0 && board.Whose(picked) == side) return Floor.Place(kind, picked) + Vector3.up * (Grip(board.Kind(picked)) + 0.014f);
            }
            else if (picked >= 0 && board.Whose(picked) == side) // in their hand: above all the others, but for its own square
                return Floor.Place(kind, cell) + Vector3.up * (Grip(board.Kind(picked)) + (board.Dark ? 0.050f : cell == picked ? 0.022f : 0.070f));
            return Floor.Place(kind, cell) + Vector3.up * (0.025f + (board.Whose(cell) >= 0 ? Floor.High(board.Kind(cell)) : 0.010f));
        }

        /// <summary>Where a piece is that has been moved without waiting for a turn: over the others, or along the board.</summary>
        public static Vector3 Way(Toy kind, Flight f, bool rook = false)
        {
            float k = f.Along;
            Vector3 from = Floor.Place(kind, rook ? f.Move.RookFrom : f.From), to = Floor.Place(kind, rook ? f.Move.RookTo : f.Move.To);
            bool over = f.Move.Hop && !(f.Rook != null && !rook); // of the two that castle it's the rook that goes over
            return Vector3.Lerp(from, to, k) + Vector3.up * (over ? 4f * k * (1f - k) * (kind == Toy.FastChess ? 0.075f : 0.035f) : 0.004f);
        }

        public void Step(GameTable table, Party party, int side, float dt)
        {
            var board = table.Board;
            var kind = table.Kind;
            bool turn = table.On(party) && !table.Pouring && board.Active(side);
            bool own = kind == Toy.Four || kind == Toy.Flip; // they've discs of their own
            Vector3 pile = own ? Floor.Pile(kind, side, Used(board, side)) : Floor.Pile(Toy.Four, side, 0);
            if (!turn)
            {
                Holding = false;
                clock = 0f;
                Lift = Mathf.MoveTowards(Lift, 0f, dt * 2.6f);
                return;
            }
            int hover = party.Guests[table.Who[side]].Hover;
            if (Lift <= 0f) At = pile + Vector3.up * 0.03f;
            clock += dt;
            Lift = Mathf.MoveTowards(Lift, 1f, dt * 5f);
            if (own) { if (!Holding && (At - pile).magnitude < 0.02f && Lift >= 0.8f || clock > 0.7f) Holding = true; }
            else if (board is Tower built) { Build(built, side, hover, dt); return; }
            else Holding = board is Pieces men && !board.Turnless && Pieces.Picked(hover) >= 0 && men.Whose(Pieces.Picked(hover)) == side;

            Vector3 to = own && !Holding ? pile : Target(board, kind, side, hover);
            if (kind == Toy.Four)
            {
                // Up and over the rack's edge rather than through it.
                float top = Over(0).y, high = Mathf.Clamp01((At.y - Floor.TableTop - 0.1f) / (top - Floor.TableTop - 0.12f));
                if (Holding) to.x = Mathf.Lerp(pile.x, to.x, high * high);
            }
            else to.y += Mathf.Min(0.05f, new Vector2(to.x - At.x, to.z - At.z).magnitude * 0.4f); // over what lies there
            float along = 1f - Mathf.Exp(-dt * (board is Fast fast && fast.Flying(side) != null ? 26f : 13f)), up = 1f - Mathf.Exp(-dt * (Holding ? 15f : 11f));
            At = new Vector3(Mathf.Lerp(At.x, to.x, along), Mathf.Lerp(At.y, to.y, up), Mathf.Lerp(At.z, to.z, along));
            Tilt = Holding && kind == Toy.Four ? Mathf.Clamp01((At.y - Floor.TableTop) / 0.16f - 0.4f) : 0f;
        }

        /// <summary>At the tower: round its corner and not through it, and with a block in it wherever that goes.</summary>
        void Build(Tower tower, int side, int hover, float dt)
        {
            Holding = tower.Held || tower.Pulled > 0.02f;
            Tilt = 0f;
            Vector3 to = Target(tower, Toy.Tower, side, hover);
            float along = 1f - Mathf.Exp(-dt * (Holding ? 40f : 13f)), up = 1f - Mathf.Exp(-dt * (Holding ? 40f : 12f));
            if (!Holding) to -= Floor.Ahead(side) * Mathf.Min(0.06f, new Vector2(to.x - At.x, to.z - At.z).magnitude * 0.8f);
            At = new Vector3(Mathf.Lerp(At.x, to.x, along), Mathf.Lerp(At.y, to.y, up), Mathf.Lerp(At.z, to.z, along));
        }
    }
}
