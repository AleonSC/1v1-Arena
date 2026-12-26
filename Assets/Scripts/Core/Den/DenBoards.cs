using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// One of the games on the table in the nook, as you see it. Where everything lies follows from the rules' own state, so it looks the
    /// same on every machine; what has changed since the last frame gets there by itself, and that's all that is remembered here.
    /// </summary>
    public abstract class DenBoard
    {
        protected readonly Transform Root;
        /// <summary>How many pieces have come down since the last frame, how many discs or cards have turned over, and whether they've begun to tidy up.</summary>
        public int Landed { get; protected set; }
        public int Turned { get; protected set; }
        /// <summary>And how many chips have changed hands.</summary>
        public int Paid { get; protected set; }
        public bool Poured { get; private set; }
        /// <summary>Show whoever sits on this side what they can do, or -1.</summary>
        public int Helps = -1;
        bool pouring, shown;

        protected DenBoard(Transform room, string name)
        {
            Root = new GameObject(name).transform;
            Root.SetParent(room, false);
            Root.gameObject.SetActive(false);
        }

        /// <summary>It's on the table. It comes down onto it, for whoever is watching.</summary>
        public void Show(bool on, float since)
        {
            if (on != shown) { shown = on; Root.gameObject.SetActive(on); if (on) Forget(); }
            if (on) Root.localPosition = Vector3.up * (0.16f * (1f - Q.Ease(0.25f, 0.6f, since)));
        }

        public void Step(Party party, TableHand[] hands, float t, float dt)
        {
            Landed = Turned = Paid = 0;
            Poured = party.Table.Pouring && !pouring;
            pouring = party.Table.Pouring;
            Move(party, party.Table, hands, t, dt);
        }

        /// <summary>It hasn't been on the table for a while: everything is where it has to be at once.</summary>
        protected abstract void Forget();
        protected abstract void Move(Party party, GameTable table, TableHand[] hands, float t, float dt);

        protected static float Chance(int i, int salt) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + salt * 78.233f) * 43758.5453f, 1f);

        /// <summary>From one place to another, and up on the way.</summary>
        protected static Vector3 Hop(Vector3 from, Vector3 to, float k, float high)
        {
            Vector3 p = Vector3.Lerp(from, to, Q.Ease(k));
            p.y += Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * high;
            return p;
        }

        /// <summary>So many copies of a part of the games' model.</summary>
        protected Transform[] Copies(Transform one, int n)
        {
            var all = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                all[i] = i == 0 ? one : Object.Instantiate(one.gameObject, Root).transform;
                all[i].name = one.name + " " + (i + 1);
            }
            return all;
        }

        protected Transform Part(DenModel games, string name)
        {
            var part = games.Joint(name, Vector3.zero);
            part.SetParent(Root, false);
            part.localPosition = Vector3.zero;
            part.localRotation = Quaternion.identity;
            return part;
        }

        protected void Lay(DenModel games, string board)
        {
            var at = Floor.Thing("GameTable").At;
            Part(games, board).localPosition = new Vector3(at.x, Floor.TableTop, at.y);
        }
    }

    /// <summary>A bright frame round what somebody points at: a square of a board, or a card.</summary>
    public sealed class DenMark
    {
        readonly Transform at;
        readonly Renderer face;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        public DenMark(Transform room)
        {
            const float wide = 0.045f;
            var corners = new Vector3[8];
            var paint = new Color[8];
            var sides = new int[24];
            for (int i = 0; i < 4; i++)
            {
                float x = i == 0 || i == 3 ? -0.5f : 0.5f, z = i < 2 ? 0.5f : -0.5f;
                corners[i] = new Vector3(x, 0f, z);
                corners[i + 4] = new Vector3(x * (1f - wide * 2f), 0f, z * (1f - wide * 2f));
                int n = (i + 1) % 4;
                new[] { i, n, n + 4, i, n + 4, i + 4 }.CopyTo(sides, i * 6); // clockwise from above
            }
            for (int i = 0; i < 8; i++) paint[i] = Color.white; // alpha 1: it takes the tint
            var mesh = new Mesh { name = "Mark", vertices = corners, colors = paint, uv = new Vector2[8], triangles = sides };
            mesh.RecalculateNormals();
            var go = new GameObject("Mark");
            at = go.transform;
            at.SetParent(room, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            face = go.AddComponent<MeshRenderer>();
            face.sharedMaterial = DenLook.Get("Glow", false);
            face.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(false);
        }

        public void Hide() { if (at.gameObject.activeSelf) at.gameObject.SetActive(false); }

        /// <summary>size: along the table and across it.</summary>
        public void Show(Vector3 where, Vector2 size, Color c, float t)
        {
            if (!at.gameObject.activeSelf) at.gameObject.SetActive(true);
            at.localPosition = where;
            at.localScale = new Vector3(size.x, 1f, size.y);
            block.SetColor("_Tint", c);
            block.SetColor("_Glow", new Color(0f, 0f, 0f, 0.75f + 0.25f * Mathf.Sin(t * 6f)));
            face.SetPropertyBlock(block);
        }
    }

    // ==================================================================== Reversi

    /// <summary>The board, its discs, and the piles next to it. A disc that was caught turns over a little later the further it is from the one that caught it.</summary>
    public sealed class DenFlip : DenBoard
    {
        const float Down = 0.16f, Over = 0.30f;
        const int Each = 30;

        readonly Transform[] discs, piles, dots; // one for every square, and those that haven't been played
        readonly int[] whose = new int[Flip.Cells];
        readonly float[] clock = new float[Flip.Cells];
        readonly bool[] fresh = new bool[Flip.Cells]; // it has only just been put there
        readonly Vector3[] from = new Vector3[Flip.Cells];
        int number = -1, count = -1;

        public DenFlip(Transform room, DenModel games) : base(room, "Reversi")
        {
            Lay(games, "FlipBoard");
            var all = Copies(Part(games, "FlipDisc"), Flip.Cells + Each * 2 + 24);
            discs = new Transform[Flip.Cells]; piles = new Transform[Each * 2]; dots = new Transform[24];
            System.Array.Copy(all, 0, discs, 0, discs.Length);
            System.Array.Copy(all, discs.Length, piles, 0, piles.Length);
            System.Array.Copy(all, discs.Length + piles.Length, dots, 0, dots.Length);
            foreach (var d in dots) d.localScale = new Vector3(0.24f, 0.24f, 0.24f);
        }

        protected override void Forget() => number = -1;

        /// <summary>Dark is on top for side 0.</summary>
        static Quaternion Facing(float side) => Quaternion.Euler(0f, 0f, 180f * side);

        protected override void Move(Party party, GameTable table, TableHand[] hands, float t, float dt)
        {
            var board = (Flip)table.Of(Toy.Flip);
            bool known = number != table.Number || Mathf.Abs(board.Count - count) > 1;
            number = table.Number; count = board.Count;
            if (table.Pouring) { Tidy(table, board); return; }

            for (int side = 0; side < 2; side++)
                for (int n = 0; n < Each; n++)
                {
                    var disc = piles[side * Each + n];
                    int used = TableHand.Used(board, side);
                    bool held = hands[side].Holding && n == Mathf.Min(used, Each - 1);
                    On(disc, n >= used || held);
                    disc.localPosition = held ? hands[side].At : Floor.Pile(Toy.Flip, side, n);
                    disc.localRotation = Facing(side);
                }

            for (int c = 0; c < discs.Length; c++)
            {
                int now = board.At(c);
                if (now != whose[c] || known)
                {
                    fresh[c] = whose[c] < 0 && !known;
                    if (fresh[c]) from[c] = hands[now].At;
                    clock[c] = known || now < 0 ? 9f : fresh[c] ? 0f : -Down - 0.09f * (Reach(board.Last, c) - 1);
                    whose[c] = now;
                }
                On(discs[c], now >= 0);
                if (now < 0) continue;
                float was = clock[c];
                clock[c] += dt;
                Vector3 place = Floor.Place(Toy.Flip, c) + Vector3.up * (Floor.FlipThick * 0.5f);
                if (fresh[c])
                {
                    if (was < Down && clock[c] >= Down) Landed++;
                    discs[c].localPosition = Vector3.Lerp(from[c], place, Mathf.Clamp01(clock[c] / Down));
                    discs[c].localRotation = Facing(now);
                    continue;
                }
                float k = Mathf.Clamp01(clock[c] / Over);
                if (was < Over && clock[c] >= Over) Turned++;
                discs[c].localPosition = place + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.032f);
                discs[c].localRotation = Facing(Mathf.Lerp(1 - now, now, Q.Ease(k)));
            }

            // Where they can go: a small dot each.
            int shown = 0;
            if (Helps == board.Turn && !board.Over && table.Clock > board.Pause)
                for (int c = 0; c < Flip.Cells && shown < dots.Length; c++)
                    if (board.Fits(c)) { dots[shown].localPosition = Floor.Place(Toy.Flip, c); dots[shown].localRotation = Facing(board.Turn); On(dots[shown++], true); }
            for (; shown < dots.Length; shown++) On(dots[shown], false);
        }

        static int Reach(int a, int b) => a < 0 ? 1 : Mathf.Max(1, Mathf.Max(Mathf.Abs(a / 8 - b / 8), Mathf.Abs(a % 8 - b % 8)));

        internal static void On(Transform it, bool on) { if (it.gameObject.activeSelf != on) it.gameObject.SetActive(on); }

        /// <summary>Everything goes back onto the piles, but for the four that are always there.</summary>
        void Tidy(GameTable table, Flip board)
        {
            foreach (var d in dots) On(d, false);
            int gone = 0, all = Mathf.Max(1, board.Count);
            int[] left = { TableHand.Used(board, 0), TableHand.Used(board, 1) };
            for (int c = 0; c < discs.Length; c++)
            {
                int now = board.At(c);
                if (now < 0) continue;
                Vector3 place = Floor.Place(Toy.Flip, c) + Vector3.up * (Floor.FlipThick * 0.5f);
                bool first = (c / 8 == 3 || c / 8 == 4) && (c % 8 == 3 || c % 8 == 4);
                int side = first ? (c / 8 == c % 8 ? 1 : 0) : left[0] >= left[1] ? 0 : 1; // as in Flip.Clear
                float k = Mathf.Clamp01((table.Clock - 0.1f - 0.75f * (first ? 0.5f : gone / (float)all)) / 0.45f);
                Vector3 to = place;
                if (!first) { to = Floor.Pile(Toy.Flip, side, Mathf.Max(0, --left[side])); gone++; }
                discs[c].localPosition = Hop(place, to, k, first && side == now ? 0f : 0.07f);
                discs[c].localRotation = Facing(Mathf.Lerp(now, side, Q.Ease(k)));
            }
        }
    }

    // ==================================================================== checkers

    /// <summary>The board and its 24 men, each of which is always the same one.</summary>
    public sealed class DenDraughts : DenBoard
    {
        const float Slide = 0.26f;
        static readonly Color[] Paints = { DenLook.Rgb(0xD5302A), DenLook.Rgb(0xF3E9D2) };

        sealed class Man
        {
            public Transform At;
            public GameObject Crown;
            public Renderer Face;
            public Vector3 From, To;
            public float Clock = 9f, Wait, High;
            public Color Paint;
        }

        readonly DenModel games;
        readonly Man[] men = new Man[Draughts.Men * 2];
        readonly Transform[] dots;
        readonly int[] on = new int[Draughts.Squares]; // which man is there, or -1
        readonly int[] taken = new int[2];
        int number = -1, count = -1;

        public DenDraughts(Transform room, DenModel games) : base(room, "Checkers")
        {
            this.games = games;
            Lay(games, "CheckBoard");
            var one = Part(games, "Man");
            Part(games, "Crown").SetParent(one, false);
            var all = Copies(one, men.Length + 4);
            dots = new[] { all[men.Length], all[men.Length + 1], all[men.Length + 2], all[men.Length + 3] };
            for (int i = 0; i < all.Length; i++)
            {
                var man = new Man { At = all[i], Crown = all[i].Find("Crown").gameObject };
                foreach (var r in all[i].GetComponentsInChildren<Renderer>(true)) if (!r.transform.IsChildOf(man.Crown.transform)) man.Face = r;
                if (i < men.Length) { men[i] = man; continue; }
                all[i].localScale = new Vector3(0.42f, 0.25f, 0.42f);
                man.Crown.SetActive(false);
                if (man.Face != null) games.Paint(man.Face, DenLook.Rgb(0xFFD34A), Color.white);
            }
        }

        protected override void Forget() => number = -1;

        static Vector3 Place(int square) => Floor.Place(Toy.Draughts, Draughts.Cell(square));

        void Send(Man m, Vector3 to, float wait, float high)
        {
            m.From = m.At.localPosition; m.To = to; m.Wait = wait; m.High = high; m.Clock = 0f;
        }

        protected override void Move(Party party, GameTable table, TableHand[] hands, float t, float dt)
        {
            var board = (Draughts)table.Of(Toy.Draughts);
            if (table.Pouring) { Tidy(table); number = -1; count = -1; foreach (var d in dots) DenFlip.On(d, false); return; }
            if (number == table.Number && board.Count == count + 1) Played(board, hands);
            if (number != table.Number || board.Count != count || !Right(board)) Sort(board);
            number = table.Number; count = board.Count;

            // Whoever holds one has it in their hand.
            int turn = board.Turn, lifted = -1, hover = 0;
            if (table.On(party) && !board.Over)
            {
                hover = party.Guests[table.Who[turn]].Hover;
                int square = Draughts.Square(Draughts.Picked(hover));
                if (square >= 0 && board.Who(square) == turn && hands[turn].Holding) lifted = on[square];
            }
            for (int s = 0; s < on.Length; s++)
            {
                if (on[s] < 0) continue;
                var m = men[on[s]];
                bool may = Helps == turn && lifted < 0 && board.Moves(s) && table.Clock > board.Pause, won = board.Over && board.Winner == board.Who(s);
                Tint(m, on[s] / Draughts.Men, may ? 0.10f + 0.10f * Mathf.Sin(t * 5f) : won ? 0.18f + 0.18f * Mathf.Sin(t * 9f) : 0f);
                bool crown = board.King(s) && m.Clock > m.Wait + Slide;
                if (m.Crown.activeSelf != crown) { m.Crown.SetActive(crown); if (crown && m.Clock < 1f) Turned++; }
            }
            for (int i = 0; i < men.Length; i++)
            {
                var m = men[i];
                if (i == lifted) { m.At.localPosition = m.From = hands[turn].At - Vector3.up * (Floor.ManThick * 0.5f); m.Clock = 9f; m.To = m.From; continue; }
                float was = m.Clock;
                m.Clock += dt;
                float end = m.Wait + Slide;
                if (was < end && m.Clock >= end) Landed++;
                m.At.localPosition = Hop(m.From, m.To, Mathf.Clamp01((m.Clock - m.Wait) / Slide), m.High);
            }
            // Put down again without a move.
            for (int s = 0; s < on.Length; s++)
                if (on[s] >= 0 && on[s] != lifted && men[on[s]].To != Place(s)) Send(men[on[s]], Place(s), 0f, 0f);

            // Where the one they hold can go.
            int shown = 0, from = Draughts.Square(Draughts.Picked(hover));
            if (Helps == turn && lifted >= 0)
                for (int way = 0; way < 4; way++)
                    if (board.Fits(from * 4 + way)) { dots[shown].localPosition = Place(board.End(from * 4 + way)); DenFlip.On(dots[shown++], true); }
            for (; shown < dots.Length; shown++) DenFlip.On(dots[shown], false);
        }

        void Tint(Man m, int side, float shine)
        {
            Color c = Color.Lerp(Paints[side], Color.white, Mathf.Max(0f, shine));
            if (m.Face == null || c == m.Paint) return;
            m.Paint = c;
            games.Paint(m.Face, c, c);
        }

        void Played(Draughts board, TableHand[] hands)
        {
            if (board.From < 0 || board.To < 0 || on[board.From] < 0) return;
            int i = on[board.From];
            on[board.From] = -1; on[board.To] = i;
            Send(men[i], Place(board.To), 0f, board.Taken >= 0 ? 0.045f : 0.012f);
            if (board.Taken < 0 || on[board.Taken] < 0) return;
            int gone = on[board.Taken], by = 1 - gone / Draughts.Men;
            on[board.Taken] = -1;
            men[gone].Crown.SetActive(false);
            Tint(men[gone], 1 - by, 0f);
            Send(men[gone], Floor.Won(Toy.Draughts, by, taken[by]++), 0.16f, 0.09f);
        }

        /// <summary>Everybody is where the rules have them.</summary>
        bool Right(Draughts board)
        {
            for (int s = 0; s < on.Length; s++) if ((on[s] < 0 ? -1 : on[s] / Draughts.Men) != board.Who(s)) return false;
            return true;
        }

        /// <summary>Puts them all where they have to be.</summary>
        void Sort(Draughts board)
        {
            int[] next = { 0, 0 };
            for (int s = 0; s < on.Length; s++)
            {
                int side = board.Who(s);
                on[s] = side < 0 ? -1 : side * Draughts.Men + Mathf.Min(next[side]++, Draughts.Men - 1);
                if (side >= 0) Set(men[on[s]], Place(s));
            }
            for (int side = 0; side < 2; side++)
            {
                taken[1 - side] = 0;
                for (int n = next[side]; n < Draughts.Men; n++)
                {
                    var m = men[side * Draughts.Men + n];
                    Set(m, Floor.Won(Toy.Draughts, 1 - side, taken[1 - side]++));
                    m.Crown.SetActive(false);
                    Tint(m, side, 0f);
                }
            }
        }

        static void Set(Man m, Vector3 at) { m.From = m.To = m.At.localPosition = at; m.Clock = 9f; m.Wait = m.High = 0f; }

        /// <summary>Back to where they began.</summary>
        void Tidy(GameTable table)
        {
            for (int i = 0; i < men.Length; i++)
            {
                var m = men[i];
                int side = i / Draughts.Men, n = i % Draughts.Men;
                if (table.Clock < 0.05f) { m.From = m.At.localPosition; m.Crown.SetActive(false); Tint(m, side, 0f); }
                Vector3 home = Place(side == 0 ? n : Draughts.Squares - Draughts.Men + n);
                m.At.localPosition = Hop(m.From, home, Mathf.Clamp01((table.Clock - 0.1f - 0.7f * n / Draughts.Men) / 0.45f), 0.08f);
            }
        }
    }

    // ==================================================================== pairs

    /// <summary>The 24 cards. They're dealt from the middle of the table at the beginning, and gathered up there at the end.</summary>
    public sealed class DenPairs : DenBoard
    {
        const float Over = 0.24f, Deal = 0.022f, Fly = 0.28f;

        /// <summary>One of them, for DenCards to copy.</summary>
        public readonly Transform Card;
        readonly DenModel games;
        readonly Transform[] cards;
        readonly Renderer[] faces;
        readonly int[] shows = new int[Pairs.Cards], owner = new int[Pairs.Cards];
        readonly float[] up = new float[Pairs.Cards], clock = new float[Pairs.Cards]; // how far it's turned face up; since it was won
        readonly Vector3[] won = new Vector3[Pairs.Cards], from = new Vector3[Pairs.Cards];
        readonly int[] has = new int[2];
        int number = -1;
        float dealt;

        public DenPairs(Transform room, DenModel games) : base(room, "Pairs")
        {
            this.games = games;
            var one = Part(games, "CardFace");
            Part(games, "CardBack").SetParent(one, false);
            Card = one;
            cards = Copies(one, Pairs.Cards);
            faces = new Renderer[cards.Length];
            for (int c = 0; c < cards.Length; c++)
            {
                shows[c] = owner[c] = -1;
                foreach (var r in cards[c].GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("CardFace")) faces[c] = r;
            }
        }

        protected override void Forget() => number = -1;

        static Vector3 Deck(int c) => new Vector3(Floor.NookX, Floor.TableTop + 0.0012f * (c + 1), Floor.NookZ);

        void Put(int c, Vector3 at, float turn)
        {
            cards[c].localPosition = at + Vector3.up * (Mathf.Sin(turn * Mathf.PI) * Floor.CardWide * 0.55f);
            cards[c].localRotation = Quaternion.Euler(180f * (1f - turn), 0f, 0f);
        }

        protected override void Move(Party party, GameTable table, TableHand[] hands, float t, float dt)
        {
            var board = (Pairs)table.Of(Toy.Pairs);
            for (int c = 0; c < cards.Length; c++)
            {
                int card = board.Rank(c) * CardGame.Suits + (board.Black(c) ? 1 : 0);
                if (card == shows[c] || faces[c] == null) continue;
                shows[c] = card;
                games.Place(faces[c], DenLook.CardAt(card));
            }
            if (table.Pouring)
            {
                for (int c = 0; c < cards.Length; c++)
                {
                    if (table.Clock < 0.05f) from[c] = cards[c].localPosition;
                    float k = Mathf.Clamp01((table.Clock - 0.05f - 0.6f * Chance(c, 5)) / 0.5f);
                    up[c] = Mathf.MoveTowards(up[c], 0f, k > 0f ? dt / Over : 0f);
                    Put(c, Hop(from[c], Deck(c), k, 0.05f), up[c]);
                }
                number = -1;
                return;
            }
            bool late = false; // it was well on its way when we came
            if (number != table.Number)
            {
                late = board.Count > 0;
                dealt = late ? 9f : 0f;
                number = table.Number;
                has[0] = has[1] = 0;
                for (int c = 0; c < cards.Length; c++) { owner[c] = -1; up[c] = 0f; }
            }
            dealt += dt;

            // The second card of a pair can be seen before they're taken away, and two that aren't one lie there for a while.
            bool shut = board.Two >= 0 && table.Clock > Pairs.Look - Over;
            for (int c = 0; c < cards.Length; c++)
            {
                int whose = board.Whose(c);
                if (whose != owner[c])
                {
                    owner[c] = whose;
                    clock[c] = late ? 9f : 0f;
                    if (late) up[c] = 1f;
                    if (whose >= 0) won[c] = Floor.Won(Toy.Pairs, whose, has[whose]++);
                }
                bool open = whose >= 0 || (c == board.One || c == board.Two) && !shut;
                float was = up[c];
                up[c] = Mathf.MoveTowards(up[c], open ? 1f : 0f, dt / Over);
                if (was == 0f != (up[c] == 0f)) Turned++;
                Vector3 place = Floor.Place(Toy.Pairs, c) + Vector3.up * 0.001f;
                if (whose >= 0)
                {
                    clock[c] += dt;
                    const float wait = Pairs.Joy - Fly - 0.05f;
                    if (clock[c] - dt < wait + Fly && clock[c] >= wait + Fly) Landed++;
                    Put(c, Hop(place, won[c], Mathf.Clamp01((clock[c] - wait) / Fly), 0.05f), up[c]);
                }
                else if (dealt < 1.2f)
                {
                    float k = Mathf.Clamp01((dealt - Deal * (cards.Length - 1 - c)) / Fly);
                    if (k >= 1f && dealt - dt - Deal * (cards.Length - 1 - c) < Fly && c % 3 == 0) Landed++;
                    Put(c, Hop(Deck(c), place, k, 0.03f), 0f);
                }
                else Put(c, place, up[c]);
            }
        }
    }
}
