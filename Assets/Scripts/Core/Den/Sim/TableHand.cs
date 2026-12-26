using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// What the right hand of somebody at the table does: takes a disc off their pile and holds it over the place they've chosen, picks up
    /// a man, or points at a card, and goes back to the table. Every machine works that out for itself, for both sides, from whose turn it
    /// is and Guest.Hover.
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

        /// <summary>A place in the room as the guest on this side of the table sees it: to their right, up, and ahead.</summary>
        public static Vector3 Own(int side, Vector3 p)
        {
            Vector3 right = Floor.Right(side), ahead = Floor.Ahead(side), off = p;
            foreach (var s in Floor.Seats) if (s.Kind == Rest.Stool && s.Style == side) off = p - new Vector3(s.At.x, 0f, s.At.y);
            return new Vector3(Vector3.Dot(off, right), off.y, Vector3.Dot(off, ahead));
        }

        /// <summary>Where the hand goes for what they point at, once it holds what it has to.</summary>
        public static Vector3 Target(TableGame board, Toy kind, int side, int hover)
        {
            if (board is CardGame cards) return cards.Reach(side, hover);
            switch (kind)
            {
                case Toy.Four: return Over(hover);
                case Toy.Flip: return Floor.Place(kind, Mathf.Clamp(hover, 0, Flip.Cells - 1)) + Vector3.up * 0.05f;
                case Toy.Draughts: return Floor.Place(kind, Draughts.Pointed(hover)) + Vector3.up * (Draughts.Picked(hover) >= 0 ? 0.055f : 0.035f);
                default: return Floor.Place(kind, Mathf.Clamp(hover, 0, Pairs.Cards - 1)) + Vector3.up * 0.035f;
            }
        }

        public void Step(GameTable table, Party party, int side, float dt)
        {
            var board = table.Board;
            var kind = table.Kind;
            bool turn = table.On(party) && !table.Pouring && !board.Over && board.Turn == side;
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
            else Holding = kind == Toy.Draughts && Draughts.Picked(hover) >= 0;

            Vector3 to = own && !Holding ? pile : Target(board, kind, side, hover);
            if (kind == Toy.Four)
            {
                // Up and over the rack's edge rather than through it.
                float top = Over(0).y, high = Mathf.Clamp01((At.y - Floor.TableTop - 0.1f) / (top - Floor.TableTop - 0.12f));
                if (Holding) to.x = Mathf.Lerp(pile.x, to.x, high * high);
            }
            else to.y += Mathf.Min(0.05f, new Vector2(to.x - At.x, to.z - At.z).magnitude * 0.4f); // over what lies there
            float along = 1f - Mathf.Exp(-dt * 13f), up = 1f - Mathf.Exp(-dt * (Holding ? 15f : 11f));
            At = new Vector3(Mathf.Lerp(At.x, to.x, along), Mathf.Lerp(At.y, to.y, up), Mathf.Lerp(At.z, to.z, along));
            Tilt = Holding && kind == Toy.Four ? Mathf.Clamp01((At.y - Floor.TableTop) / 0.16f - 0.4f) : 0f;
        }
    }
}
