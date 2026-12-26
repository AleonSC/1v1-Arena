using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// What the right hand of somebody at the table does: takes a disc off their pile, holds it over the column they've chosen, lets go
    /// and goes back to the table. Every machine works that out for itself, for both sides, from whose turn it is and Guest.Hover.
    /// </summary>
    public sealed class FourHand
    {
        /// <summary>How far it is off the table, 0 to 1, and where the disc in it is, or would be.</summary>
        public float Lift;
        public Vector3 At;
        public bool Holding;
        /// <summary>How far that disc has been turned on edge since it lay on the pile, 0 to 1.</summary>
        public float Tilt;
        float clock;

        /// <summary>How many discs this side has used.</summary>
        public static int Used(Four board, int side) => (board.Count + (board.First == side ? 1 : 0)) / 2;

        /// <summary>Over a column, just above the rack.</summary>
        public static Vector3 Over(int column) => Floor.Hole(Mathf.Clamp(column, 0, Four.Wide - 1), Four.Tall + 0.75f);

        /// <summary>A place in the room as the guest on this side of the table sees it: to their right, up, and ahead.</summary>
        public static Vector3 Own(int side, Vector3 p)
        {
            Vector3 right = Floor.Right(side), ahead = Floor.Ahead(side), off = p;
            foreach (var s in Floor.Seats) if (s.Kind == Rest.Stool && s.Style == side) off = p - new Vector3(s.At.x, 0f, s.At.y);
            return new Vector3(Vector3.Dot(off, right), off.y, Vector3.Dot(off, ahead));
        }

        public void Step(FourTable table, Party party, int side, float dt)
        {
            var board = table.Board;
            bool turn = table.On(party) && !table.Pouring && !board.Over && board.Turn == side;
            Vector3 pile = Floor.Pile(side, Mathf.Min(Used(board, side), Four.Most / 2 - 1));
            if (!turn)
            {
                Holding = false;
                clock = 0f;
                Lift = Mathf.MoveTowards(Lift, 0f, dt * 2.6f);
                return;
            }
            if (Lift <= 0f) At = pile + Vector3.up * 0.03f;
            clock += dt;
            Lift = Mathf.MoveTowards(Lift, 1f, dt * 5f);
            if (!Holding && (At - pile).magnitude < 0.02f && Lift >= 0.8f || clock > 0.7f) Holding = true;

            Vector3 to = Holding ? Over(party.Guests[table.Who[side]].Hover) : pile;
            // Up and over the rack's edge rather than through it.
            float top = Over(0).y, high = Mathf.Clamp01((At.y - Floor.TableTop - 0.1f) / (top - Floor.TableTop - 0.12f));
            if (Holding) to.x = Mathf.Lerp(pile.x, to.x, high * high);
            float along = 1f - Mathf.Exp(-dt * 13f), up = 1f - Mathf.Exp(-dt * (Holding ? 15f : 11f));
            At = new Vector3(Mathf.Lerp(At.x, to.x, along), Mathf.Lerp(At.y, to.y, up), Mathf.Lerp(At.z, to.z, along));
            Tilt = Holding ? Mathf.Clamp01((At.y - Floor.TableTop) / 0.16f - 0.4f) : 0f;
        }
    }
}
