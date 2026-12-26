using System;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Crazy Eights: put down a card of the same suit or the same rank as the last one. An eight always goes, and whoever puts it down says
    /// which suit comes next. If you can't or don't want to, draw up to three and then pass. Whoever has none left wins; if the deck runs out
    /// and both have to pass, whoever has fewer.
    /// </summary>
    public sealed class Eights : CardGame
    {
        public const int Each = 7, Most = 3; // cards at the start, and how many you may draw in one go
        /// <summary>Moves: a card that isn't an eight, one from the deck, enough of that, and an eight (its suit * 4 + the one they want).</summary>
        public const int Draw = 52, Pass = 53, Wild = 64;
        /// <summary>To point at: a card or the deck, as the moves are, and while they hold an eight one of the suits, or to put it back.</summary>
        const int Back = Wild + Suits * Suits;
        public const int Eight = 7; // its rank: the ace is 0

        ulong side1, played; // whose each card is once it has been drawn, and whether it has been played
        int drawn, top, suit, turn, drew, passes;

        public override int Turn => turn;
        public override bool Over => Hand(0) == 0 || Hand(1) == 0 || passes >= 2;
        public override bool Secret => true;
        public override int Points(int side) => Hand(side);
        public override float Pause => Count == 0 ? Each * 2 * Deals + 0.6f : 0.45f;

        public bool Holds(int side, int card) => Place[card] < drawn && (played >> card & 1) == 0 && (int)(side1 >> card & 1) == side;
        public int Hand(int side) { int n = 0; for (int c = 0; c < Cards; c++) if (Holds(side, c)) n++; return n; }
        /// <summary>The last card that was put down, the suit that has to follow it, whether somebody chose that, and how many are left to draw.</summary>
        public int Top => top;
        public int Next => suit;
        public bool Called => Rank(top) == Eight && Count > 0;
        public int Left => Cards - drawn;
        /// <summary>How many whoever's turn it is has drawn.</summary>
        public int Drew => drew;

        public override void Clear(int first, int seed)
        {
            First = turn = first & 1; Count = 0; Winner = -1; drew = passes = 0;
            Shuffle(seed);
            side1 = 0;
            for (int i = 0; i < Each * 2; i++) if ((i & 1) == 1) side1 |= 1ul << Order[i];
            drawn = Each * 2 + 1;
            top = Order[drawn - 1]; suit = Suit(top);
            played = 1ul << top;
        }

        /// <summary>It may follow the last one.</summary>
        public bool Follows(int card) => Rank(card) == Eight || Suit(card) == suit || Rank(card) == Rank(top);

        public override bool Fits(int move)
        {
            if (move < 0 || Over) return false;
            if (move < Cards) return Rank(move) != Eight && Holds(turn, move) && Follows(move);
            if (move == Draw) return drew < Most && drawn < Cards;
            if (move == Pass) return drew >= Most || drawn >= Cards;
            return move >= Wild && move < Wild + Suits * Suits && Holds(turn, Eight * Suits + (move - Wild) / Suits);
        }

        public override bool Play(int move)
        {
            if (!Fits(move)) return false;
            Count++;
            if (move == Draw)
            {
                int c = Order[drawn++];
                if (turn == 1) side1 |= 1ul << c; else side1 &= ~(1ul << c);
                drew++; passes = 0;
                return true;
            }
            if (move == Pass) passes = drawn >= Cards ? passes + 1 : 0;
            else
            {
                top = move < Cards ? move : Eight * Suits + (move - Wild) / Suits;
                suit = move < Cards ? Suit(move) : (move - Wild) % Suits;
                played |= 1ul << top;
                passes = 0;
            }
            drew = 0;
            turn = 1 - turn;
            Settle();
            return true;
        }

        void Settle()
        {
            int a = Hand(0), b = Hand(1);
            Winner = !Over || a == b ? -1 : a < b ? 0 : 1;
        }

        // ------------------------------------------------------------------ where everything lies

        const float Deals = 0.07f;
        static readonly Vector3 deck = Spot(0, 0f, 0.036f), pile = Spot(0, 0f, -0.036f);
        /// <summary>Where the last card lies.</summary>
        public static Vector3 Pile => pile;

        public override void Arrange(float clock, Lie[] all)
        {
            for (int i = 0; i < Cards; i++)
            {
                int c = Order[i];
                bool wait = Count == 0 && clock < Mathf.Min(i, Each * 2) * Deals;
                if (i >= drawn || wait) all[c] = Piled(deck, Cards - 1 - i);
                else if ((played >> c & 1) != 0) all[c] = Flat(pile + Vector3.up * (c == top ? Thin * Cards : Thin * i * 0.9f), 0, true, c * 37 % 17 - 8f);
            }
            for (int s = 0; s < 2; s++)
            {
                int me = s;
                Rack(s, c => Holds(me, c) && !(Count == 0 && clock < Place[c] * Deals), Sorted, 1f, all);
                if (s == turn && !Over) for (int c = 0; c < Cards; c++) if (Holds(s, c)) all[c].Dim = !Follows(c);
            }
        }

        public override Vector3 Reach(int side, int hover) => hover == Draw ? deck + Vector3.up * 0.06f : base.Reach(side, hover);

        // ------------------------------------------------------------------ pointing

        static bool Picking(int hover) => hover >= Wild;
        public override int Far => Back + Suits - 1;
        /// <summary>The eight they've taken out of their rack, and are about to choose a suit for, or -1.</summary>
        public static int Picked(int hover) => hover >= Back ? Eight * Suits + hover - Back : hover >= Wild ? Eight * Suits + (hover - Wild) / Suits : -1;
        /// <summary>What to point at once they've taken it: the suit that they have most of.</summary>
        public int PickUp(int side, int card) => Wild + Suit(card) * Suits + Favourite(side);

        public override int Offers(int hover) => Picking(hover) ? Suits + 1 : 0;
        public override int Offer(int hover, int i) => i < Suits ? Wild + Suit(Picked(hover)) * Suits + i : -1;
        public override int Offered(int hover) => hover >= Back ? Suits : (hover - Wild) % Suits;
        public override int Offering(int hover, int i) => i < Suits ? Wild + Suit(Picked(hover)) * Suits + i : Back + Suit(Picked(hover));

        public override int Beside(int side, int hover, int x, int y)
        {
            if (Picking(hover)) return Offering(hover, Mathf.Clamp(Offered(hover) + x - y, 0, Suits));
            if (hover == Draw) return y < 0 || x != 0 ? Nearest(side, Cards / 2) : hover;
            if (y > 0) return Draw;
            int at = Sorted(hover), best = hover, least = int.MaxValue;
            for (int c = 0; c < Cards && x != 0; c++)
            {
                int off = (Sorted(c) - at) * x;
                if (Holds(side, c) && off > 0 && off < least) { least = off; best = c; }
            }
            return best;
        }

        /// <summary>By suit, with the eights at the end.</summary>
        static int Sorted(int card) => Rank(card) == Eight ? 100 + Suit(card) : Suit(card) * 16 + Rank(card);

        /// <summary>Of the cards in their hand, the one that's nearest to that place in the row. If there's one that goes, one of those.</summary>
        int Nearest(int side, int hover)
        {
            int best = Draw, least = int.MaxValue;
            for (int c = 0; c < Cards; c++)
            {
                if (!Holds(side, c)) continue;
                int off = Mathf.Abs(Sorted(c) - Sorted(hover)) + (Follows(c) ? 0 : 1000);
                if (off < least) { least = off; best = c; }
            }
            return best;
        }

        public override int Settle(int side, int hover, bool anew)
        {
            if (Picking(hover)) return turn == side && !Over && Holds(side, Picked(hover)) ? hover : Nearest(side, Cards / 2);
            if (hover == Draw && !anew) return hover;
            if (!anew && hover < Cards && Holds(side, hover)) return hover;
            int near = Nearest(side, hover < Cards ? hover : Cards / 2);
            return anew && !Follows(near) ? Draw : near;
        }

        public override int Start(int side) => Nearest(side, Cards / 2);
        public override int Aim(int hover) => hover == Draw ? Fits(Draw) ? Draw : Fits(Pass) ? Pass : -1 : Fits(hover) ? hover : -1;
        public override int Touch(int side, int card) => Holds(side, card) ? card : Place[card] >= drawn ? Draw : -1;
        public override bool Touched(int hover, int card) => card == (Picking(hover) ? Picked(hover) : hover);
        public override bool Marked(int hover, out Vector3 at) { at = deck + Vector3.up * (Thin * Left); return hover == Draw; }

        public override int Hint(int move, float left, System.Random dice)
        {
            if (move == Pass) return Draw;
            if (move >= Wild) return left < 0.8f ? move : Eight * Suits + (move - Wild) / Suits;
            return left < 0.35f || move == Draw ? move : Nearest(turn, dice.Next(Cards));
        }

        // ------------------------------------------------------------------ somebody to play against

        int Favourite(int side)
        {
            int best = 0, most = -1;
            for (int s = 0; s < Suits; s++)
            {
                int n = 0;
                for (int c = s; c < Cards; c += Suits) if (Rank(c) != Eight && Holds(side, c)) n++;
                if (n > most) { most = n; best = s; }
            }
            return best;
        }

        public override int Think(int skill, System.Random dice)
        {
            int best = -1, n = 0;
            double top_ = 0;
            for (int m = 0; m < Wild + Suits * Suits; m++)
            {
                if (!Fits(m)) continue;
                n++;
                double worth = dice.NextDouble();
                if (skill > 0)
                {
                    if (m == Draw || m == Pass) worth -= 100;
                    else if (m >= Wild) worth += ((m - Wild) % Suits == Favourite(turn) ? 0 : -20) - (skill == 2 ? 50 : 0); // they keep those for when they need them
                    else if (skill == 2)
                    {
                        // Something that leaves them more to go on with.
                        for (int c = 0; c < Cards; c++) if (c != m && Holds(turn, c)) worth += Suit(c) == Suit(m) ? 2 : Rank(c) == Rank(m) ? 1 : 0;
                    }
                }
                if (best < 0 || worth > top_) { top_ = worth; best = m; }
            }
            return best;
        }

        // ------------------------------------------------------------------ for the other machines

        public override void Save(byte[] to)
        {
            Put(to, 0, (ulong)Seed, 2); Put(to, 2, side1, 7); Put(to, 9, played, 7);
            to[16] = (byte)drawn; to[17] = (byte)top; to[18] = (byte)Count;
            to[19] = (byte)(First | turn << 1 | suit << 2 | drew << 4 | passes << 6);
        }

        public override void Load(byte[] from)
        {
            Shuffle((int)Get(from, 0, 2));
            side1 = Get(from, 2, 7); played = Get(from, 9, 7);
            drawn = Mathf.Clamp((int)from[16], Each * 2 + 1, Cards); top = Mathf.Min((int)from[17], Cards - 1); Count = from[18];
            First = from[19] & 1; turn = from[19] >> 1 & 1; suit = from[19] >> 2 & 3; drew = from[19] >> 4 & 3; passes = Mathf.Min(from[19] >> 6, 2);
            played |= 1ul << top;
            Settle();
        }
    }
}
