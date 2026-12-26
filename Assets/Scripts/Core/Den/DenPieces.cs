using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// Chess or checkers as you see it, with turns or without: the board, and its pieces, each of which is always the same one. What
    /// stands where comes from the rules; whatever isn't there yet gets there by itself. A piece that nobody waits for is where its
    /// flight has got to.
    /// </summary>
    public sealed class DenPieces : DenBoard
    {
        const int Cells = Pieces.Cells, Slots = Cells + 4; // the squares, and one place for whatever each side has in the air, and for a rook that goes with it
        const float Slide = 0.26f;
        static readonly Color[] Paints = { DenLook.Rgb(0xD5302A), DenLook.Rgb(0xF3E9D2) }, Chessmen = { DenLook.Rgb(0xF3E9D2), DenLook.Rgb(0x2C2A34) };
        static readonly Color Red = DenLook.Rgb(0xFF3B2F);

        sealed class Man
        {
            public Transform At;
            public GameObject Own, Other;     // what it is, and what it can become: a crown on top, or a queen instead
            public Renderer[] Faces;
            public int Paint, Slot = -1;      // which of the two colours; where it stands, or -1 if it was taken
            public int By, Pile = -1;         // then who has it, and its place among theirs
            public PieceKind Kind, Born;
            public Vector3 From, To, Now;
            public float Clock = 9f, Wait, High, Long = Slide, Up;
            public Vector3 Off;               // how far it still is from the hand that holds it
            public bool Held, Loose;          // Loose: it isn't where it was, and nobody has said yet where it is
            public Color Shown;
        }

        readonly DenModel games;
        readonly bool chess;
        readonly Man[] men;
        readonly Transform[] dots;
        readonly Pieces home;                 // how everything stands at the beginning
        readonly int[] on = new int[Slots], want = new int[Slots]; // which man is there; which colour has to be there, or -1
        readonly PieceKind[] kinds = new PieceKind[Slots];
        readonly int[] picked = new int[2], lifted = new int[2], flown = new int[2]; // flown: the last one's way, to tell it from the next
        readonly bool[] pile = new bool[33];
        bool known;
        int homeFor = -1, number = -1;

        /// <summary>checkers: null if that's what this one is. Else it lends the dots that show where a piece can go.</summary>
        public DenPieces(Transform room, DenModel games, DenPieces checkers = null) : base(room, checkers != null ? "Chess" : "Checkers")
        {
            this.games = games;
            chess = checkers != null;
            Lay(games, chess ? "ChessBoard" : "CheckBoard");
            men = new Man[chess ? 32 : Draughts.Men * 2];
            if (chess)
            {
                home = new Chess();
                var queens = Copies(Part(games, "Queen"), 2 + 16);
                var pawns = Copies(Part(games, "Pawn"), 16);
                int n = 0;
                for (int i = 0; i < 16; i++) Add(n++, pawns[i], queens[2 + i], PieceKind.Pawn, i / 8);
                for (int i = 0; i < 2; i++) Add(n++, queens[i], null, PieceKind.Queen, i);
                foreach (var kind in new[] { PieceKind.King, PieceKind.Rook, PieceKind.Knight, PieceKind.Bishop })
                {
                    var all = Copies(Part(games, kind.ToString()), kind == PieceKind.King ? 2 : 4);
                    for (int i = 0; i < all.Length; i++) Add(n++, all[i], null, kind, i % 2);
                }
                dots = Copies(Object.Instantiate(checkers.dots[0].gameObject, Root).transform, 32);
            }
            else
            {
                home = new Draughts();
                var one = Part(games, "Man");
                Part(games, "Crown").SetParent(one, false);
                var all = Copies(one, men.Length + 8);
                for (int i = 0; i < men.Length; i++) Add(i, all[i], all[i].Find("Crown"), PieceKind.Man, i / Draughts.Men);
                dots = new Transform[8];
                for (int i = 0; i < dots.Length; i++)
                {
                    dots[i] = all[men.Length + i];
                    dots[i].Find("Crown").gameObject.SetActive(false);
                    dots[i].localScale = new Vector3(0.42f, 0.25f, 0.42f);
                }
            }
            foreach (var d in dots) foreach (var r in d.GetComponentsInChildren<Renderer>(true)) games.Paint(r, DenLook.Rgb(0xFFD34A), Color.white);
        }

        void Add(int i, Transform at, Transform other, PieceKind kind, int paint)
        {
            var m = men[i] = new Man { At = at, Kind = kind, Born = kind, Paint = paint };
            if (chess && other != null)
            {
                // The queen it can become hangs under the same thing.
                var both = new GameObject(at.name).transform;
                both.SetParent(Root, false);
                at.SetParent(both, false); other.SetParent(both, false);
                m.Own = at.gameObject;
                m.At = both;
            }
            var faces = new System.Collections.Generic.List<Renderer>();
            foreach (var r in m.At.GetComponentsInChildren<Renderer>(true)) if (chess || other == null || !r.transform.IsChildOf(other)) faces.Add(r);
            m.Faces = faces.ToArray();
            if (other != null) { m.Other = other.gameObject; m.Other.SetActive(false); }
        }

        protected override void Forget() => known = false;

        static Vector3 Place(int cell) => Floor.Place(Toy.Draughts, cell);
        Toy Kind => chess ? Toy.FastChess : Toy.FastDraughts; // where things go on the table is the same with turns

        /// <summary>The colour of a side: in chess whoever begins has white.</summary>
        int Paint(Pieces board, int side) => chess && side != board.First ? 1 : chess ? 0 : side;
        int Side(Pieces board, Man m) => chess ? m.Paint ^ board.First : m.Paint;

        protected override void Move(Party party, GameTable table, TableHand[] hands, float t, float dt)
        {
            var board = (Pieces)table.Board;
            var fast = board as Fast;
            if (table.Pouring)
            {
                if (homeFor != table.Next) { homeFor = table.Next; home.Clear(homeFor, 0); }
                board = home;
                fast = null;
            }
            for (int s = 0; s < Slots; s++)
            {
                want[s] = -1;
                if (s >= Cells || board.Whose(s) < 0) continue;
                want[s] = Paint(board, board.Whose(s));
                kinds[s] = board.Kind(s);
            }
            for (int side = 0; side < 2 && fast != null; side++)
            {
                var f = fast.Flying(side);
                int way = f == null ? -1 : f.From * Cells + f.Move.To;
                if (way != flown[side]) { flown[side] = way; Free(Cells + side); Free(Cells + 2 + side); }
                if (f == null) continue;
                want[Cells + side] = Paint(board, side); kinds[Cells + side] = f.Piece.Kind;
                if (f.Rook != null) { want[Cells + 2 + side] = Paint(board, side); kinds[Cells + 2 + side] = PieceKind.Rook; }
            }
            bool new_ = !known;
            Match(table, fast);
            known = true;
            number = table.Number;

            // Whoever holds one has it in their hand. Without turns it's only a little up, until it goes off.
            bool goes = table.On(party) && !table.Pouring && !board.Over;
            for (int side = 0; side < 2; side++)
            {
                picked[side] = lifted[side] = -1;
                if (!goes || !board.Active(side)) continue;
                int cell = Pieces.Picked(party.Guests[table.Who[side]].Hover);
                if (cell < 0 || board.Whose(cell) != side) continue;
                picked[side] = cell;
                if (fast == null && hands[side].Holding) lifted[side] = on[cell];
            }
            for (int i = 0; i < men.Length; i++)
            {
                var m = men[i];
                int side = Side(board, m);
                if (i == lifted[side])
                {
                    Vector3 hand = hands[side].At - Vector3.up * TableHand.Grip(m.Kind);
                    m.Off = (m.Held ? m.Off : m.Now - hand) * Mathf.Exp(-dt * 16f); // it comes to a hand that isn't quite there yet
                    m.Held = true;
                    m.Now = m.From = m.To = hand + m.Off;
                    m.Clock = 9f; m.Up = 0f;
                }
                else if (m.Slot >= Cells) // in the air
                {
                    Vector3 way = TableHand.Way(Kind, fast.Flying(m.Slot - Cells & 1), m.Slot >= Cells + 2);
                    m.Now = Vector3.Lerp(m.Now, way, 1f - Mathf.Exp(-dt * 34f));
                }
                else
                {
                    if (m.Slot >= 0 && m.To != Place(m.Slot)) Send(m, Place(m.Slot), 0f, 0f, 0.16f); // put down again without a move
                    float was = m.Clock, end = m.Wait + m.Long;
                    m.Clock += dt;
                    if (was < end && m.Clock >= end) Landed++;
                    m.Now = Hop(m.From, m.To, Mathf.Clamp01((m.Clock - m.Wait) / m.Long), m.High);
                }
                m.Held = i == lifted[side];
                m.Up = Mathf.MoveTowards(m.Up, fast != null && picked[side] >= 0 && m.Slot == picked[side] ? 0.014f : 0f, dt * 0.12f);
                m.At.localPosition = m.Now + Vector3.up * m.Up;
                if (chess) m.At.localRotation = Quaternion.RotateTowards(m.At.localRotation, Quaternion.LookRotation(Floor.Ahead(side)), new_ ? 360f : dt * 500f);
                // It becomes something else once it's there.
                bool grown = m.Kind != m.Born && (m.Slot >= Cells || m.Clock > m.Wait + m.Long);
                if (m.Other != null && m.Other.activeSelf != grown) { m.Other.SetActive(grown); if (m.Own != null) m.Own.SetActive(!grown); if (grown && m.Clock < 1f) Turned++; }
            }
            Shine(table, board, fast, t);
        }

        /// <summary>Which man is which: whoever isn't where the rules have one goes to the nearest place that lacks one like it, or off the board.</summary>
        void Match(GameTable table, Fast fast)
        {
            bool anew = table.Pouring || number != table.Number; // everything goes back to what it was at first: no pawn stays a queen
            if (!known) for (int s = 0; s < Slots; s++) on[s] = -1;
            foreach (var m in men)
            {
                if (!known) { m.Slot = -1; m.Loose = false; }
                else if (anew && m.Slot < 0) m.Loose = true;
                if (!known || anew) m.Pile = -1;
            }
            for (int s = 0; s < Slots && known; s++)
            {
                if (on[s] < 0) continue;
                var m = men[on[s]];
                if (want[s] == m.Paint && Same(anew ? m.Born : m.Kind, kinds[s])) { m.Kind = kinds[s]; continue; }
                Free(s);
            }
            for (int s = 0; s < Slots; s++)
            {
                if (want[s] < 0 || on[s] >= 0) continue;
                var f = s < Cells ? null : fast.Flying(s - Cells & 1);
                Vector3 there = f == null ? Place(s) : TableHand.Way(Kind, f, s >= Cells + 2);
                int best = -1;
                float least = float.MaxValue;
                for (int i = 0; i < men.Length; i++)
                {
                    var m = men[i];
                    if (m.Slot >= 0 || m.Paint != want[s]) continue;
                    bool same = Same(anew ? m.Born : m.Kind, kinds[s]);
                    if (!same && (anew || m.Born != PieceKind.Pawn || kinds[s] != PieceKind.Queen)) continue;
                    float far = (m.Now - there).magnitude + (same ? 0f : 10f) + (m.Loose ? 0f : 100f);
                    if (far < least) { least = far; best = i; }
                }
                if (best < 0) continue;
                on[s] = best;
                Goes(table, men[best], s, f != null, there, best);
            }
            for (int i = 0; i < men.Length; i++)
            {
                var m = men[i];
                if (m.Slot >= 0 || known && !m.Loose) continue;
                m.Loose = false;
                m.By = 1 - Side((Pieces)table.Board, m);
                System.Array.Clear(pile, 0, pile.Length);
                foreach (var o in men) if (o.Slot < 0 && o.Pile >= 0 && o.By == m.By) pile[o.Pile] = true;
                m.Pile = System.Array.IndexOf(pile, false);
                Vector3 to = Floor.Won(Kind, m.By, Mathf.Min(m.Pile, chess ? 15 : Draughts.Men - 1));
                if (!chess) m.Kind = m.Born;
                if (known) Send(m, to, fast != null ? 0f : 0.14f, 0.10f, 0.30f); else Set(m, to);
            }
        }

        /// <summary>Whoever is there isn't any more.</summary>
        void Free(int slot)
        {
            if (on[slot] < 0) return;
            men[on[slot]].Loose = true;
            men[on[slot]].Slot = -1;
            on[slot] = -1;
        }

        static bool Same(PieceKind a, PieceKind b) => a == b || a >= PieceKind.Man && b >= PieceKind.Man;

        /// <summary>A man goes to where it has to be.</summary>
        void Goes(GameTable table, Man m, int slot, bool air, Vector3 to, int i)
        {
            bool flew = m.Slot < 0 && m.Loose && m.Clock < 0f;
            m.Slot = slot; m.Pile = -1; m.Loose = false; m.Kind = kinds[slot];
            if (air) { if (!known) m.Now = to; m.Clock = -1f; return; }
            if (!known) { Set(m, to); return; }
            if (table.Pouring) { Send(m, to, 0.1f + 0.7f * i / men.Length, chess ? 0.11f : 0.08f, 0.45f); return; }
            if (flew) { Send(m, to, 0f, 0f, 0.05f); return; }
            bool jumps = m.Now.y < Floor.TableTop + Floor.BoardThick + 0.012f && (chess ? m.Kind == PieceKind.Knight || m.Kind == PieceKind.Rook && Mathf.Abs(m.Now.x - to.x) < 0.01f : (m.Now - to).magnitude > Floor.ManStep * 2f);
            Send(m, to, 0f, jumps ? chess ? 0.075f : 0.045f : 0.012f, Slide);
        }

        void Send(Man m, Vector3 to, float wait, float high, float time)
        {
            m.From = m.Now; m.To = to; m.Wait = wait; m.High = high; m.Long = time; m.Clock = 0f;
        }

        static void Set(Man m, Vector3 at) { m.From = m.To = m.Now = at; m.Clock = 9f; m.Wait = m.High = 0f; m.Long = Slide; }

        /// <summary>What can be moved and where to, what's in danger, and who has won.</summary>
        void Shine(GameTable table, Pieces board, Fast fast, float t)
        {
            int shown = 0;
            bool over = board.Over && !table.Pouring, now = !over && !table.Pouring && (fast != null || table.Clock > board.Pause);
            for (int side = 0; side < 2 && now; side++)
            {
                int from = picked[side];
                if (!Helped(side) || from < 0 || fast == null && lifted[side] < 0) continue;
                for (int c = 0; c < Cells; c++)
                {
                    if (board.Between(side, from, c) < 0) continue;
                    if (on[c] >= 0) { hit[c] = true; continue; }
                    if (shown == dots.Length) continue;
                    dots[shown].localPosition = Place(c);
                    DenFlip.On(dots[shown++], true);
                }
            }
            for (; shown < dots.Length; shown++) DenFlip.On(dots[shown], false);
            foreach (var m in men)
            {
                Color c = (chess ? Chessmen : Paints)[m.Paint];
                int side = Side(board, m), cell = m.Slot;
                if (cell >= 0 && cell < Cells)
                {
                    bool may = now && !chess && fast == null && Helped(side) && lifted[side] < 0 && board.Moves(side, cell);
                    if (may) c = Color.Lerp(c, Color.white, Mathf.Max(0f, 0.10f + 0.10f * Mathf.Sin(t * 5f)));
                    if (over && board.Winner == side) c = Color.Lerp(c, chess ? DenLook.Rgb(0xFFD34A) : Color.white, 0.18f + 0.18f * Mathf.Sin(t * 9f));
                    if (hit[cell]) c = Color.Lerp(c, Red, 0.55f + 0.15f * Mathf.Sin(t * 6f));
                    if (m.Kind == PieceKind.King && !table.Pouring && (board is Chess b ? b.Check && b.Turn == side : fast != null && fast.Danger(side))) c = Color.Lerp(c, Red, 0.45f + 0.35f * Mathf.Sin(t * 8f));
                }
                if (c == m.Shown) continue;
                m.Shown = c;
                foreach (var r in m.Faces) games.Paint(r, c, c);
            }
            System.Array.Clear(hit, 0, hit.Length);
        }
        readonly bool[] hit = new bool[Cells];
    }
}
