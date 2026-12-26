using System.Collections.Generic;
using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// The deck of cards on the table, whichever game is played with it (but for pairs), with the racks and the chips that some of them
    /// need. The rules say where every card lies (CardGame.Arrange). One that has to be somewhere else than a moment ago flies there, so
    /// dealing, drawing and taking all look right without anybody thinking of them here. And a card that isn't for our eyes is never drawn
    /// with its face: there's only another back on that side.
    /// </summary>
    public sealed class DenCards : DenBoard
    {
        const float Fly = 0.30f, Pop = 0.016f; // how long a card is on its way, and how far one that you point at comes out of the rack
        const float ChipWide = 0.0165f, ChipHigh = 0.0042f, Toss = 0.32f;
        const int Column = 10, Nowhere = CardGame.Cards; // chips on top of each other; the back's number on Cards.png

        /// <summary>The side whose cards our own player may see, or -1.</summary>
        public int Eyes = -1;

        readonly DenModel games;
        readonly Transform[] cards;
        readonly Renderer[] faces, backs;
        readonly Lie[] now = new Lie[CardGame.Cards], goal = new Lie[CardGame.Cards];
        readonly Vector3[] from = new Vector3[CardGame.Cards];
        readonly Quaternion[] turned = new Quaternion[CardGame.Cards];
        readonly float[] size = new float[CardGame.Cards], clock = new float[CardGame.Cards], pop = new float[CardGame.Cards], shade = new float[CardGame.Cards];
        readonly int[] shows = new int[CardGame.Cards];
        readonly Transform[] racks;
        bool fresh = true;

        public DenCards(Transform room, DenModel games, Transform card) : base(room, "Cards")
        {
            this.games = games;
            var one = Object.Instantiate(card.gameObject, Root).transform;
            one.name = "Card";
            cards = Copies(one, CardGame.Cards);
            faces = new Renderer[cards.Length];
            backs = new Renderer[cards.Length];
            for (int c = 0; c < cards.Length; c++)
            {
                shows[c] = -1;
                foreach (var r in cards[c].GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("CardFace")) faces[c] = r; else backs[c] = r;
            }
            racks = Copies(Part(games, "CardRack"), 2);
            chips = Copies(Part(games, "Chip"), CardGame.Chips);
            chipFrom = new Vector3[chips.Length]; chipClock = new float[chips.Length]; chipHeap = new int[chips.Length];
            for (int i = 0; i < chips.Length; i++)
            {
                chipHeap[i] = Bank; chipClock[i] = 9f;
                chips[i].gameObject.SetActive(false);
                foreach (var r in chips[i].GetComponentsInChildren<Renderer>(true)) games.Paint(r, i < 20 ? DenLook.Rgb(0xD0342C) : i < 40 ? DenLook.Rgb(0x2C62C8) : DenLook.Rgb(0x2E2E38), Color.white);
            }
        }

        protected override void Forget() => fresh = true;

        /// <summary>How a card is turned that lies like this. Face down it has been rolled over its long side.</summary>
        static Quaternion Turn(in Lie l) => Quaternion.Euler(0f, 180f * l.Side + l.Yaw, 0f) * Quaternion.Euler(0f, 0f, l.Lean) * Quaternion.Euler(l.Up ? 0f : 180f, 0f, 0f);

        static bool Same(in Lie a, in Lie b) => (a.At - b.At).sqrMagnitude < 1e-8f && a.Up == b.Up && a.Side == b.Side && a.Yaw == b.Yaw && a.Lean == b.Lean && a.Size == b.Size;

        protected override void Move(Party party, GameTable table, TableHand[] hands, float t, float dt)
        {
            if (!(table.Board is CardGame board)) return;
            if (table.Pouring)
            {
                // They're all gathered up in the middle.
                for (int c = 0; c < cards.Length; c++)
                    if (table.Clock > 0.05f + 0.6f * Chance(c, 5) || fresh) goal[c] = new Lie { At = new Vector3(Floor.NookX, Floor.TableTop + 0.001f + CardGame.Thin * c, Floor.NookZ), For = Lie.Everybody, Size = 1f };
            }
            else board.Arrange(table.Clock, goal);

            bool may = Eyes >= 0 && table.On(party) && !table.Pouring && !board.Over && board.Turn == Eyes && table.Clock >= board.Pause;
            int hover = may ? party.Guests[table.Who[Eyes]].Hover : -1;
            for (int c = 0; c < cards.Length; c++)
            {
                if (goal[c].Size <= 0f) continue; // nobody has said yet where it is
                if (fresh) { now[c] = goal[c]; clock[c] = 9f; pop[c] = 0f; }
                else if (!Same(now[c], goal[c]))
                {
                    from[c] = cards[c].localPosition;
                    turned[c] = cards[c].localRotation;
                    size[c] = cards[c].localScale.x;
                    clock[c] = 0f;
                    if (now[c].Up != goal[c].Up) Turned++;
                    now[c] = goal[c];
                }
                Lie l = now[c];
                l.For = goal[c].For;
                clock[c] += dt;
                Quaternion turn = Turn(l);
                pop[c] = Mathf.MoveTowards(pop[c], may && l.For == Eyes && board.Touched(hover, c) ? 1f : 0f, dt * 9f);
                Vector3 at = l.At + turn * Vector3.right * (Pop * Q.Ease(pop[c]));
                float k = Mathf.Clamp01(clock[c] / Fly);
                if (k < 1f)
                {
                    Vector3 way = at - from[c];
                    float far = new Vector2(way.x, way.z).magnitude, high = Mathf.Min(0.06f, far * 0.35f);
                    if (Quaternion.Angle(turned[c], turn) > 35f) high = Mathf.Max(high, 0.034f); // it doesn't roll through the table
                    at = Hop(from[c], at, k, high);
                    turn = Quaternion.Slerp(turned[c], turn, Q.Ease(k));
                }
                else if (clock[c] - dt < Fly && (at - from[c]).sqrMagnitude > 0.0016f) Landed++;
                cards[c].localPosition = at;
                cards[c].localRotation = turn;
                cards[c].localScale = Vector3.one * (k < 1f ? Mathf.Lerp(size[c], l.Size, Q.Ease(k)) : l.Size);

                // What's to be seen of it. On its way it may show both sides.
                bool open = l.Up && (l.For == Lie.Everybody || l.For == Eyes), still = k >= 1f && l.Lean == 0f;
                Face(c, open ? c : Nowhere);
                faces[c].enabled = !still || l.Up;
                backs[c].enabled = !still || !l.Up;
                float dim = goal[c].Dim && open ? 1f : 0f, was = shade[c];
                shade[c] = fresh ? dim : Mathf.MoveTowards(was, dim, dt * 5f);
                if (shade[c] != was) games.Paint(faces[c], Color.Lerp(Color.white, new Color(0.50f, 0.50f, 0.56f), shade[c]), Color.white);
            }

            for (int s = 0; s < 2; s++)
            {
                if (racks[s].gameObject.activeSelf != board.Racks) racks[s].gameObject.SetActive(board.Racks);
                if (!board.Racks) continue;
                racks[s].localPosition = CardGame.Spot(s, -CardGame.RackAt, 0f) + Vector3.down * 0.001f;
                racks[s].localRotation = Quaternion.Euler(0f, 180f * s, 0f);
                racks[s].localScale = new Vector3(1f, 1f, board.RackWide / CardGame.RackLong);
            }
            Pay(board, table, dt);
            fresh = false;
        }

        void Face(int c, int card)
        {
            if (shows[c] == card) return;
            shows[c] = card;
            games.Place(faces[c], DenLook.CardAt(card));
        }

        /// <summary>The card that's under a ray, as it lies there when nobody points at it, or -1.</summary>
        public int Under(Ray ray)
        {
            int best = -1;
            float near = 3f;
            for (int c = 0; c < cards.Length; c++)
            {
                if (now[c].Size <= 0f) continue;
                Quaternion back = Quaternion.Inverse(Turn(now[c]));
                Vector3 p = back * (ray.origin - now[c].At), way = back * ray.direction;
                if (Mathf.Abs(way.y) < 1e-4f) continue;
                float far = -p.y / way.y;
                if (far <= 0f || far >= near) continue;
                p += way * far;
                float half = Floor.CardLong * 0.5f * now[c].Size;
                if (Mathf.Abs(p.z) > Floor.CardWide * 0.5f * now[c].Size || p.x < -half || p.x > half + Pop * pop[c]) continue;
                near = far; best = c;
            }
            return best;
        }

        // ------------------------------------------------------------------ chips

        const int Bank = -1; // they aren't on the table

        readonly Transform[] chips;
        readonly int[] chipHeap;
        readonly Vector3[] chipFrom;
        readonly float[] chipClock;
        readonly List<int>[] heaps = { new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        readonly List<int> spare = new List<int>();
        readonly int[] want = new int[5];
        readonly Vector3[] place = new Vector3[5];

        static Vector3 Till => CardGame.Spot(0, 0f, 0.21f);

        /// <summary>In columns of ten, four of them, and higher if there are more than that.</summary>
        static Vector3 Stacked(Vector3 heap, int i, int n)
        {
            int high = Mathf.Max(Column, (n + 3) / 4), column = i / high, level = i % high;
            const float step = ChipWide + 0.0008f;
            var off = new Vector3((column & 1) == 0 ? -step : step, 0f, (column & 2) == 0 ? -step : step);
            if (n <= high) off = Vector3.zero;
            else if (n <= high * 2) off.z = 0f;
            float a = i * 2.4f;
            return heap + off + new Vector3(Mathf.Cos(a) * 0.0006f, level * ChipHigh, Mathf.Sin(a) * 0.0006f);
        }

        /// <summary>Takes chips off the heaps that have too many and puts them on those that have too few. What there isn't comes from the bank, and what's left goes there.</summary>
        void Pay(CardGame board, GameTable table, float dt)
        {
            for (int h = 0; h < heaps.Length; h++)
            {
                int worth = h < board.Heaps && !table.Pouring ? board.Heap(h, table.Clock, out place[h]) : 0;
                want[h] = (worth + board.Worth - 1) / board.Worth;
                while (heaps[h].Count > want[h]) { spare.Add(heaps[h][heaps[h].Count - 1]); heaps[h].RemoveAt(heaps[h].Count - 1); }
            }
            for (int h = 0; h < heaps.Length; h++)
                while (heaps[h].Count < want[h])
                {
                    int chip = -1;
                    if (spare.Count > 0) { chip = spare[spare.Count - 1]; spare.RemoveAt(spare.Count - 1); }
                    else for (int i = 0; i < chips.Length && chip < 0; i++) if (chipHeap[i] == Bank && chipClock[i] > Toss) chip = i;
                    if (chip < 0) break; // that's all there are
                    if (chipHeap[chip] == Bank) chips[chip].localPosition = Till;
                    Send(chip, h);
                    heaps[h].Add(chip);
                }
            foreach (int chip in spare) Send(chip, Bank);
            spare.Clear();

            for (int h = 0; h < heaps.Length; h++) for (int i = 0; i < heaps[h].Count; i++) Slide(heaps[h][i], Stacked(place[h], i, heaps[h].Count), dt);
            for (int i = 0; i < chips.Length; i++) if (chipHeap[i] == Bank && chipClock[i] <= Toss) Slide(i, Till, dt);
            for (int i = 0; i < chips.Length; i++)
            {
                bool on = chipHeap[i] != Bank || chipClock[i] <= Toss;
                if (chips[i].gameObject.activeSelf != on) chips[i].gameObject.SetActive(on);
            }
        }

        void Send(int chip, int to)
        {
            chipFrom[chip] = chips[chip].localPosition;
            chipClock[chip] = fresh ? 9f : -0.02f * (chip % 8); // not all at once
            chipHeap[chip] = to;
        }

        void Slide(int chip, Vector3 to, float dt)
        {
            float was = chipClock[chip];
            chipClock[chip] += dt;
            float k = Mathf.Clamp01(chipClock[chip] / Toss);
            chips[chip].localPosition = k >= 1f ? Vector3.Lerp(chips[chip].localPosition, to, fresh ? 1f : 1f - Mathf.Exp(-dt * 20f)) : Hop(chipFrom[chip], to, k, 0.05f);
            if (was < Toss && k >= 1f) Paid++;
        }
    }
}
