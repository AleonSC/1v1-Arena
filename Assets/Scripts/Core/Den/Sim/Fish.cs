using System;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Go Fish: ask the other one for a rank that you have yourself. If they have any you get them all and ask again; if not you go fish,
    /// and if you draw what you asked for it's still your turn. Four of a kind are a book, and whoever has more of the thirteen at the end
    /// wins. A move is the rank that's asked for.
    /// </summary>
    public sealed class Fish : CardGame
    {
        public const int Each = 7, Again = 5; // cards at the start, and for somebody who has run out
        /// <summary>When they answer, when a card from the pond gets to whoever fished it, and how long until a book is put down.</summary>
        public const float Answers = 1.0f, Fishes = 0.75f, Books = 0.75f;

        ulong side1;       // whose each card is, once it's out of the pond
        int drawn, made, by1, fresh; // ranks: laid down, by side 1, and just now
        int turn;
        int asker, asked = -1, moved, more0, more1; // the last question, the suits that changed hands, and how many cards each drew because they'd run out
        bool fished;
        readonly int[] knows = new int[2], tried = new int[2]; // what a bot remembers: ranks that the other one has, and that they've asked for in vain

        public override int Turn => turn;
        public override bool Over => made == (1 << Ranks) - 1;
        public override bool Secret => true;
        public override int Points(int side) => Many((ulong)(side == 0 ? made & ~by1 : made & by1));
        public override int Tally(int side, float clock) => Points(side) - (clock < Down ? Many((ulong)(side == 0 ? fresh & ~by1 : fresh & by1)) : 0);

        bool Out(int card) => Place[card] < drawn;
        int Whose(int card) => (int)(side1 >> card & 1);
        bool Made(int rank) => (made >> rank & 1) != 0;
        /// <summary>It's in this side's hand.</summary>
        public bool Holds(int side, int card) => Out(card) && !Made(Rank(card)) && Whose(card) == side;
        public int Has(int side, int rank) { int n = 0; for (int s = 0; s < Suits; s++) if (Holds(side, rank * Suits + s)) n++; return n; }
        public int Hand(int side) { int n = 0; for (int c = 0; c < Cards; c++) if (Holds(side, c)) n++; return n; }
        public int Pond => Cards - drawn;

        /// <summary>The last question: who asked, for what (-1: nobody has yet), how many they got, whether they went fishing, and whether they caught just that.</summary>
        public int Asker => asker;
        public int Asked => asked;
        public int Got => Many((ulong)moved);
        public bool Fished => fished;
        public bool Lucky => fished && Rank(Order[Mathf.Clamp(Caught, 0, Cards - 1)]) == asked;
        int Caught => drawn - 1 - more0 - more1;
        /// <summary>The books that have just been laid down.</summary>
        public int Fresh => fresh;

        public override void Clear(int first, int seed)
        {
            First = turn = asker = first & 1; Count = 0; Winner = -1;
            side1 = 0; made = by1 = fresh = moved = more0 = more1 = 0; asked = -1; fished = false;
            knows[0] = knows[1] = tried[0] = tried[1] = 0;
            Shuffle(seed);
            drawn = 0;
            for (int i = 0; i < Each * 2; i++) Draw(i & 1);
            Lay();
        }

        void Draw(int side)
        {
            int c = Order[drawn++];
            if (side == 1) side1 |= 1ul << c; else side1 &= ~(1ul << c);
        }

        /// <summary>Lays down every book, and gives new cards to whoever has none left.</summary>
        void Lay()
        {
            for (bool again = true; again;)
            {
                again = false;
                for (int r = 0; r < Ranks; r++)
                    for (int s = 0; s < 2; s++)
                    {
                        if (Has(s, r) < Suits) continue;
                        made |= 1 << r; fresh |= 1 << r;
                        if (s == 1) by1 |= 1 << r;
                    }
                for (int s = 0; s < 2; s++)
                {
                    if (Hand(s) > 0) continue;
                    for (int i = 0; i < Again && drawn < Cards; i++) { Draw(s); if (s == 0) more0++; else more1++; again = true; }
                }
            }
            knows[0] &= ~made; knows[1] &= ~made;
            if (Over) { Winner = Points(0) > Points(1) ? 0 : 1; return; }
            if (Hand(turn) == 0) turn = 1 - turn; // nothing left to ask with, and nothing to draw
        }

        public override bool Fits(int move) => move >= 0 && move < Ranks && !Over && Has(turn, move) > 0;

        public override bool Play(int move)
        {
            if (!Fits(move)) return false;
            int me = turn, other = 1 - me, bit = 1 << move;
            Count++;
            asker = me; asked = move; moved = fresh = more0 = more1 = 0; fished = false;
            for (int s = 0; s < Suits; s++) if (Holds(other, move * Suits + s)) moved |= 1 << s;
            knows[other] |= bit; // whoever asks has one
            if (moved != 0)
            {
                for (int s = 0; s < Suits; s++) if ((moved >> s & 1) != 0) side1 ^= 1ul << move * Suits + s;
                knows[me] &= ~bit; tried[me] = 0;
            }
            else
            {
                knows[me] &= ~bit; tried[me] |= bit;
                if (drawn < Cards) { fished = true; Draw(me); }
                if (!Lucky) turn = other;
            }
            Lay();
            return true;
        }

        // ------------------------------------------------------------------ when what is to be seen

        const float Deals = 0.07f;
        /// <summary>When the cards get to whoever asked, and when books and new cards go where they belong.</summary>
        float Lands => asked < 0 ? 0f : fished ? Answers + Fishes : Answers;
        float Down => asked < 0 ? Each * 2 * Deals + 0.3f : fresh != 0 || more0 + more1 > 0 ? Lands + Books : Lands;
        public override float Pause => Down + (asked < 0 ? 0.3f : 0.45f);
        public override float Suspense => Over ? Down + 0.2f : 0f;

        /// <summary>Whose hand it's in by then: 0, 1, -1 for the pond, or 2 for a book.</summary>
        int At(int card, float clock)
        {
            int place = Place[card], rank = Rank(card), side = Whose(card);
            if (place >= drawn) return -1;
            if (asked < 0) { if (place < Each * 2 && clock < place * Deals || place >= Each * 2 && clock < Down) return -1; }
            else
            {
                if (place >= drawn - more0 - more1 && clock < Down) return -1;
                if (clock < Lands)
                {
                    if (fished && place == Caught) return -1;
                    if (rank == asked && (moved >> Suit(card) & 1) != 0) side = 1 - asker;
                }
            }
            if (!Made(rank) || clock < Down && (fresh >> rank & 1) != 0) return side;
            return 2;
        }

        static int Shape(int i, int salt) => (int)((uint)(i * 7919 + salt * 104729) * 2654435761u >> 16) & 1023;

        public override void Arrange(float clock, Lie[] all)
        {
            for (int c = 0; c < Cards; c++)
            {
                int at = At(c, clock), i = Place[c], rank = Rank(c);
                if (at == -1)
                {
                    // The pond: they lie all over each other in the middle.
                    float way = i * 2.39996f, far = Mathf.Sqrt(((i * 23 % Cards) + 0.5f) / Cards);
                    all[c] = Flat(Spot(0, Mathf.Cos(way) * far * 0.050f, Mathf.Sin(way) * far * 0.125f, Thin * (Cards - 1 - i)), 0, false, Shape(i, 3) * 0.352f);
                }
                else if (at == 2)
                {
                    // By their left hand, each over the one before it, so that you still see which it is.
                    int side = (by1 >> rank) & 1, n = 0;
                    for (int r = 0; r < rank; r++) if (Made(r) && (by1 >> r & 1) == side && !(clock < Down && (fresh >> r & 1) != 0)) n++;
                    all[c] = Flat(Spot(side, 0.095f - 0.0225f * n, -0.248f + 0.0012f * Suit(c), 0.0032f * n + Thin * (Suits - 1 - Suit(c))), side, true);
                }
            }
            for (int s = 0; s < 2; s++) { int me = s; Rack(s, c => At(c, clock) == me, c => c, 0.42f, all); }
        }

        // ------------------------------------------------------------------ pointing: at a rank in your hand

        public override int Far => Ranks - 1;
        public override int Beside(int side, int hover, int x, int y)
        {
            for (int r = hover + x; x != 0 && r >= 0 && r < Ranks; r += x) if (Has(side, r) > 0) return r;
            return hover;
        }
        public override int Settle(int side, int hover, bool anew)
        {
            for (int k = 0; k < Ranks; k++)
            {
                if (hover + k < Ranks && Has(side, hover + k) > 0) return hover + k;
                if (hover - k >= 0 && Has(side, hover - k) > 0) return hover - k;
            }
            return hover;
        }
        public override int Start(int side) => Settle(side, Ranks / 2, true);
        public override int Touch(int side, int card) => Holds(side, card) ? Rank(card) : -1;
        public override bool Touched(int hover, int card) => Rank(card) == hover;
        public override int Hint(int move, float left, System.Random dice) => left < 0.35f ? move : Settle(turn, dice.Next(Ranks), false);

        // ------------------------------------------------------------------ somebody to play against

        public override int Think(int skill, System.Random dice)
        {
            int best = -1;
            double top = -1.0;
            for (int r = 0; r < Ranks; r++)
            {
                int n = Has(turn, r);
                if (n == 0) continue;
                double worth = dice.NextDouble();
                if (skill > 0)
                {
                    if ((knows[turn] >> r & 1) != 0 && (skill == 2 || dice.Next(10) < 6)) worth += 20 + n;
                    if ((tried[turn] >> r & 1) != 0 && skill == 2) worth -= 0.9; // they said no a moment ago
                    worth += n * (skill == 2 ? 0.5 : 0.25);
                }
                if (best < 0 || worth > top) { top = worth; best = r; }
            }
            if (skill == 2 && Many((ulong)tried[turn]) >= 3) tried[turn] = 0; // that was a while ago
            return best;
        }

        // ------------------------------------------------------------------ for the other machines

        public override void Save(byte[] to)
        {
            Put(to, 0, (ulong)Seed, 2);
            Put(to, 2, side1, 7);
            Put(to, 9, (ulong)(uint)(made | by1 << 13) | (ulong)fresh << 26, 5);
            to[14] = (byte)drawn; to[15] = (byte)Count;
            to[16] = (byte)(First | turn << 1 | asker << 2 | (fished ? 8 : 0) | moved << 4);
            to[17] = (byte)(asked + 1); to[18] = (byte)more0; to[19] = (byte)more1;
        }

        public override void Load(byte[] from)
        {
            Shuffle((int)Get(from, 0, 2));
            const int every = (1 << Ranks) - 1;
            side1 = Get(from, 2, 7);
            ulong books = Get(from, 9, 5);
            made = (int)(books & every); by1 = (int)(books >> 13 & every) & made; fresh = (int)(books >> 26 & every) & made;
            drawn = Mathf.Clamp((int)from[14], Each * 2, Cards); Count = from[15];
            First = from[16] & 1; turn = from[16] >> 1 & 1; asker = from[16] >> 2 & 1; fished = (from[16] & 8) != 0; moved = from[16] >> 4;
            asked = Mathf.Min((int)from[17], Ranks) - 1;
            more0 = Mathf.Min((int)from[18], drawn - Each * 2); more1 = Mathf.Min((int)from[19], drawn - Each * 2 - more0);
            // A book has four cards that have all been drawn. What nobody can have, or can't go on with, is put right.
            for (int c = 0; c < Cards; c++) if (Made(Rank(c)) && !Out(c)) { made &= ~(1 << Rank(c)); }
            by1 &= made; fresh &= made;
            Winner = Over ? Points(0) > Points(1) ? 0 : 1 : -1;
            if (!Over && (Hand(0) == 0 || Hand(1) == 0 || Whole())) Lay();
        }

        /// <summary>Somebody holds four of a kind.</summary>
        bool Whole()
        {
            for (int r = 0; r < Ranks; r++) if (Has(0, r) == Suits || Has(1, r) == Suits) return true;
            return false;
        }
    }
}
