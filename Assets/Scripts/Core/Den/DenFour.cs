using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// The rack on the table with its 42 discs (Art/Den/four.py): on their piles, in somebody's fingers, falling down a column, and
    /// pouring out at the end. Where each of them is follows from the table's list of moves, so a rack looks the same on every machine.
    /// </summary>
    public sealed class DenFour
    {
        const float Fall = 6.5f, Bounce = 0.24f; // it's all a little slower than it really is, to be seen
        const int Each = Four.Most / 2;

        static readonly Color[] Paints = { DenLook.Rgb(0xD5302A), DenLook.Rgb(0xF2B51D) };

        /// <summary>The right hands of whoever sits there.</summary>
        public readonly FourHand[] Hands = { new FourHand(), new FourHand() };
        /// <summary>How many discs have hit the bottom of their column since the last frame, and whether it's all come pouring out.</summary>
        public int Landed { get; private set; }
        public bool Poured { get; private set; }

        readonly DenModel model;
        readonly Transform bar;
        readonly Vector3 shut;
        readonly Transform[] discs = new Transform[Four.Most];  // red's 21, then yellow's
        readonly Renderer[] faces = new Renderer[Four.Most];
        readonly byte[] moves = new byte[Four.Most];            // the ones that have been seen
        readonly Vector3[] from = new Vector3[Four.Most];       // where each was let go
        readonly float[] clock = new float[Four.Most], tilt = new float[Four.Most];
        readonly bool[] lit = new bool[Four.Most];
        readonly int[] high = new int[Four.Wide];
        int seen, first, number = -1;
        bool pouring;

        public DenFour(Transform room)
        {
            model = DenLook.Add("Four", room);
            var at = Floor.Thing("FourTable").At;
            model.Root.localPosition = new Vector3(at.x, Floor.TableTop, at.y);
            model.Root.localRotation = Quaternion.Euler(0f, 90f, 0f);
            bar = model.Joint("Bar", Vector3.zero);
            shut = bar.position;
            var disc = model.Joint("Disc", Vector3.zero);
            disc.SetParent(room, false);
            disc.localPosition = Vector3.zero;
            disc.localRotation = Quaternion.identity;
            for (int i = 0; i < discs.Length; i++)
            {
                discs[i] = i == 0 ? disc : Object.Instantiate(disc.gameObject, room).transform;
                discs[i].name = "Disc " + (i + 1);
                faces[i] = discs[i].GetComponentInChildren<Renderer>(true);
                lit[i] = true;
            }
        }

        static float Chance(int i, int salt) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + salt * 78.233f) * 43758.5453f, 1f);

        void Put(int i, Vector3 at, float onEdge)
        {
            discs[i].localPosition = at;
            discs[i].localRotation = Quaternion.Euler(0f, 0f, 90f * onEdge);
        }

        void Paint(int i, bool shine, float t)
        {
            if (!shine && !lit[i] || faces[i] == null) return;
            lit[i] = shine;
            Color c = Paints[i / Each];
            if (shine) c = Color.Lerp(c, Color.white, 0.12f + 0.38f * (0.5f + 0.5f * Mathf.Sin(t * 9f)));
            model.Paint(faces[i], c, c);
        }

        /// <summary>One frame: the hands first, since the discs in them go where they go.</summary>
        public void Step(Party party, float t, float dt)
        {
            var table = party.Table;
            var board = table.Board;
            Landed = 0;
            Poured = table.Pouring && !pouring;
            pouring = table.Pouring;
            for (int side = 0; side < 2; side++) Hands[side].Step(table, party, side, dt);

            // What's new since the last frame. A rack that was already full when we came in hasn't got to fall all over again.
            if (table.Number != number || board.First != first) { number = table.Number; first = board.First; seen = 0; }
            for (int i = 0; i < Mathf.Min(seen, board.Count); i++) if (moves[i] != board.Moves[i]) seen = i;
            seen = Mathf.Min(seen, board.Count);
            bool known = board.Count - seen > 2;
            for (; seen < board.Count; seen++)
            {
                int side = first + seen & 1, disc = side * Each + seen / 2;
                moves[seen] = board.Moves[seen];
                from[seen] = discs[disc].localPosition; tilt[seen] = 1f - Mathf.Clamp01(Quaternion.Angle(discs[disc].localRotation, Quaternion.Euler(0f, 0f, 90f)) / 90f);
                clock[seen] = known ? 9f : 0f;
            }

            for (int side = 0; side < 2; side++)
                for (int n = FourHand.Used(board, side); n < Each; n++)
                {
                    bool held = Hands[side].Holding && n == FourHand.Used(board, side);
                    Put(side * Each + n, held ? Hands[side].At : Floor.Pile(side, n), held ? Hands[side].Tilt : 0f);
                    Paint(side * Each + n, false, t);
                }

            System.Array.Clear(high, 0, high.Length);
            for (int i = 0; i < board.Count; i++)
            {
                int side = first + i & 1, disc = side * Each + i / 2, column = board.Moves[i], row = high[column]++;
                if (table.Pouring) { Pour(disc, side, i / 2, column, row, table.Clock); Paint(disc, false, t); continue; }
                float was = clock[i];
                clock[i] += dt;
                Drop(disc, i, column, row, was);
                Paint(disc, board.Lined(column, row) && clock[i] > 0.6f, t);
            }

            float open = table.Pouring ? Q.Ease(0f, 0.14f, table.Clock) * (1f - Q.Ease(1.05f, 1.35f, table.Clock)) : 0f;
            bar.position = shut + Vector3.forward * (0.05f * open);
        }

        /// <summary>Out of the hand and into the slot, down the column, and a small bounce.</summary>
        void Drop(int disc, int i, int column, int row, float was)
        {
            Vector3 mouth = Floor.Hole(column, Four.Tall + 0.2f), end = Floor.Hole(column, row);
            float into = Mathf.Clamp((mouth - from[i]).magnitude * 1.3f, 0.06f, 0.2f), fall = Mathf.Sqrt(2f * (mouth.y - end.y) / Fall), now = clock[i];
            if (was < into + fall && now >= into + fall) Landed++;
            if (now < into)
            {
                float k = now / into;
                Vector3 p = Vector3.Lerp(from[i], mouth, k);
                p.y += Mathf.Sin(k * Mathf.PI) * 0.02f + Mathf.Max(0f, mouth.y - from[i].y) * k * (1f - k); // from the pile: up first
                Put(disc, p, Mathf.Lerp(tilt[i], 1f, k));
                return;
            }
            now -= into;
            Vector3 at = new Vector3(mouth.x, mouth.y - 0.5f * Fall * now * now, mouth.z);
            if (now >= fall)
            {
                float v = Fall * fall * Bounce, late = now - fall;
                at.y = end.y + Mathf.Max(0f, v * late - 0.5f * Fall * late * late);
            }
            Put(disc, at, 1f);
        }

        /// <summary>Through the bottom, all over the table, and back onto the pile it came from.</summary>
        void Pour(int disc, int side, int n, int column, int row, float now)
        {
            Vector3 start = Floor.Hole(column, row), pile = Floor.Pile(side, n);
            float wait = 0.1f + 0.02f * row + 0.05f * Chance(disc, 1), floor = Floor.TableTop + Floor.DiscThick * (0.5f + Mathf.Floor(Chance(disc, 2) * 2f));
            float fall = Mathf.Sqrt(2f * (start.y - floor) / Fall), t = now - wait;
            if (t <= 0f) { Put(disc, start, 1f); return; }
            float down = Mathf.Clamp01(t / fall), out_ = Q.Ease(fall * 0.75f, fall + 0.2f, t);
            Vector3 heap = new Vector3(start.x + (disc % 2 == 0 ? -1f : 1f) * (0.03f + 0.09f * Chance(disc, 3)), floor, start.z + 0.05f * (Chance(disc, 4) - 0.5f));
            Vector3 at = new Vector3(Mathf.Lerp(start.x, heap.x, out_), Mathf.Lerp(start.y, floor, down * down), Mathf.Lerp(start.z, heap.z, out_));
            // Then everybody tidies up their own, the bottom of each pile first.
            float home = Q.Ease(0f, 0.3f, now - 0.72f - 0.4f * (1f - n / (float)Each));
            Vector3 p = Vector3.Lerp(at, pile, home);
            p.y += Mathf.Sin(home * Mathf.PI) * 0.09f;
            Put(disc, p, (1f - out_) * (1f - home));
        }
    }
}
