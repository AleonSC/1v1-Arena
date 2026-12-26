using System;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Texas hold'em for two: two cards each, five for both, and the best five of those seven win. Whoever deals pays the small blind and
    /// goes first, but goes second once there are cards on the table. The blinds go up every few hands, so somebody runs out of chips
    /// before long, and then it's over.
    /// </summary>
    public sealed class Poker : CardGame
    {
        public const int Begin = 40, All = Begin * 2;
        public const int Fold = 0, Call = 1, Raise = 2, AllIn = 3, Deal = 4;
        public const int Split = 2;
        static readonly int[] Blinds = { 1, 2, 3, 5, 10, 20 };
        const int Every = 3; // hands until they go up

        readonly int[] stack = new int[2], bet = new int[2];
        readonly bool[] done = new bool[2]; // they've had their say about the last raise
        int pot, street, was, button, turn, hand, step, won, last;
        bool playing, folded;

        /// <summary>Which hand it is, from 0, and who deals.</summary>
        public int Hand => hand;
        public int Button => button;
        /// <summary>A hand is being played. If not it has ended, and the next one has to be dealt.</summary>
        public bool Playing => playing;
        /// <summary>What everybody has put in. After the hand: what there was to win.</summary>
        public int Pot => pot + (playing ? bet[0] + bet[1] : 0);
        /// <summary>Who has won the hand, or Split. And because the other one gave up.</summary>
        public int Won => won;
        public bool Folded => folded;
        /// <summary>The last thing that somebody did, and how much a side has put in since the last card.</summary>
        public int Last => last;
        public int Stake(int side) => playing ? bet[side] : 0;
        public int Stack(int side) => stack[side];

        public override int Turn => turn;
        public override bool Over => !playing && (stack[0] == 0 || stack[1] == 0);
        public override bool Secret => true;
        public override bool Blind => playing;
        public override int Points(int side) => stack[side];
        public override int Tally(int side, float clock) => stack[side] - (!playing && clock < Suspense ? Prize(side) : 0);
        int Prize(int side) => won == side ? pot : won == Split ? pot / 2 + (side != button ? pot & 1 : 0) : 0;

        /// <summary>The small blind of a hand; the big one is twice that.</summary>
        public static int Small(int hand) => Blinds[Mathf.Min(hand / Every, Blinds.Length - 1)];

        /// <summary>A side's two cards, and the five on the table.</summary>
        public int Hole(int side, int i) => Order[i * 2 + side];
        public int Board(int i) => Order[4 + i];
        static int Open(int street) => street == 0 ? 0 : street + 2;
        /// <summary>How many of those can be seen by now.</summary>
        public int Seen(float clock)
        {
            int n = Open(was), now = Open(street);
            while (n < now && clock >= Comes(n)) n++;
            return n;
        }

        public override void Clear(int first, int seed)
        {
            First = first & 1; Count = 0; Winner = -1;
            stack[0] = stack[1] = Begin;
            Seed = seed & 0xFFFF;
            hand = 0; button = First; last = Deal;
            Begins();
        }

        void Begins()
        {
            Shuffle(Seed, hand);
            playing = true; folded = false; won = -1;
            pot = street = was = 0;
            done[0] = done[1] = false;
            int small = Small(hand);
            step = small * 2;
            bet[button] = Mathf.Min(small, stack[button]); bet[1 - button] = Mathf.Min(small * 2, stack[1 - button]);
            for (int s = 0; s < 2; s++) stack[s] -= bet[s];
            turn = button;
            Goes(1 - button);
        }

        /// <summary>They have something to say: they have chips, and either there's something to pay or they haven't been asked yet by somebody who has some too.</summary>
        bool Asked(int s) => stack[s] > 0 && (bet[s] < bet[1 - s] || !done[s] && stack[1 - s] > 0);

        /// <summary>After what this side has done: who's next, or which card.</summary>
        void Goes(int side)
        {
            if (Asked(1 - side)) { turn = 1 - side; return; }
            if (Asked(side)) { turn = side; return; }
            Collect();
            if (street == 3 || stack[0] == 0 || stack[1] == 0) { street = 3; Showdown(); return; }
            street++;
            done[0] = done[1] = false;
            step = Small(hand) * 2;
            turn = 1 - button;
        }

        void Collect()
        {
            int both = Mathf.Min(bet[0], bet[1]);
            for (int s = 0; s < 2; s++) { stack[s] += bet[s] - both; bet[s] = 0; } // nobody can lose more than the other one has
            pot += both * 2;
        }

        void Showdown()
        {
            int a = Best(0), b = Best(1);
            Ends(a > b ? 0 : b > a ? 1 : Split);
        }

        void Ends(int by)
        {
            won = by; playing = false;
            for (int s = 0; s < 2; s++) stack[s] += Prize(s);
            turn = 1 - button; // they deal the next one
            Winner = stack[0] == 0 ? 1 : stack[1] == 0 ? 0 : -1;
        }

        /// <summary>What a side has to pay to stay in, and what a raise or everything they have costs them.</summary>
        public int ToCall(int s) => Mathf.Min(stack[s], Mathf.Max(0, bet[1 - s] - bet[s]));
        public int Raises(int s)
        {
            int call = ToCall(s), most = stack[1 - s];
            return call + Mathf.Min(most, Mathf.Max(step, (Pot + call) / 2));
        }
        public int Everything(int s) => Mathf.Min(stack[s], ToCall(s) + stack[1 - s]);

        public override bool Fits(int move)
        {
            if (!playing) return move == Deal && !Over;
            int call = ToCall(turn);
            switch (move)
            {
                case Fold: return call > 0;
                case Call: return true;
                case Raise: return stack[1 - turn] > 0 && Raises(turn) < Everything(turn);
                case AllIn: return stack[1 - turn] > 0 && stack[turn] > call;
                default: return false;
            }
        }

        public override bool Play(int move)
        {
            if (!Fits(move)) return false;
            int s = turn;
            Count++;
            last = move;
            if (move == Deal) { hand = Mathf.Min(hand + 1, 255); button = 1 - button; Begins(); return true; }
            was = street;
            if (move == Fold)
            {
                pot += bet[0] + bet[1]; bet[0] = bet[1] = 0;
                folded = true;
                Ends(1 - s);
                return true;
            }
            int call = ToCall(s), pay = move == Call ? call : move == Raise ? Raises(s) : Everything(s);
            stack[s] -= pay; bet[s] += pay;
            done[s] = true;
            if (move != Call) { done[1 - s] = false; step = Mathf.Max(step, pay - call); }
            Goes(s);
            return true;
        }

        // ------------------------------------------------------------------ what a hand is worth

        public enum Kind { High, Pair, TwoPair, Three, Straight, Flush, FullHouse, Four, StraightFlush }

        readonly int[] seven = new int[7];

        int Best(int side) => Worthy(side, 5);

        /// <summary>The best that a side can make of their two cards and so many of those on the table: more is better, and Of says what it is.</summary>
        public int Worthy(int side, int board)
        {
            seven[0] = Hole(side, 0); seven[1] = Hole(side, 1);
            for (int i = 0; i < board; i++) seven[2 + i] = Board(i);
            return Value(seven, 2 + board);
        }

        public static Kind Of(int value) => (Kind)(value >> 20);
        /// <summary>The rank that a hand is named after, from 2 to 14.</summary>
        public static int Named(int value) => value >> 16 & 15;

        /// <summary>The highest straight among these ranks (bit 14 is the ace, and so is bit 1), or 0.</summary>
        static int Straight(int ranks)
        {
            for (int top = 14; top >= 5; top--) if ((ranks >> top - 4 & 31) == 31) return top;
            return 0;
        }

        /// <summary>The best five of up to seven cards.</summary>
        public static int Value(int[] cards, int n)
        {
            int ranks = 0, hearts = 0, spades = 0, diamonds = 0, clubs = 0;
            ulong many = 0; // four bits for each rank
            for (int i = 0; i < n; i++)
            {
                int r = High(cards[i]), bit = r == 14 ? 1 << 14 | 2 : 1 << r;
                ranks |= bit; many += 1ul << r * 4;
                switch (Suit(cards[i])) { case 0: hearts |= bit; break; case 1: spades |= bit; break; case 2: diamonds |= bit; break; default: clubs |= bit; break; }
            }
            int flush = Five(hearts) ? hearts : Five(spades) ? spades : Five(diamonds) ? diamonds : Five(clubs) ? clubs : 0;
            if (flush != 0) { int top = Straight(flush); if (top > 0) return Made(Kind.StraightFlush, top); }
            int four = 0, three = 0, pair = 0, second = 0;
            for (int r = 14; r >= 2; r--)
            {
                int k = (int)(many >> r * 4 & 15);
                if (k == 4 && four == 0) four = r;
                else if (k >= 3 && three == 0) three = r;
                else if (k >= 2) { if (pair == 0) pair = r; else if (second == 0) second = r; }
            }
            if (four > 0) return Made(Kind.Four, four, Top(ranks, 1, four));
            if (three > 0 && pair > 0) return Made(Kind.FullHouse, three, pair << 12);
            if (flush != 0) return Made(Kind.Flush, 0, Top(flush, 5));
            int straight = Straight(ranks);
            if (straight > 0) return Made(Kind.Straight, straight);
            if (three > 0) return Made(Kind.Three, three, Top(ranks, 2, three));
            if (second > 0) return Made(Kind.TwoPair, pair, second << 12 | Top(ranks, 1, pair, second) >> 4);
            if (pair > 0) return Made(Kind.Pair, pair, Top(ranks, 3, pair));
            return Made(Kind.High, 0, Top(ranks, 5));
        }

        static bool Five(int ranks) => Many((ulong)(ranks & ~2)) >= 5;
        static int Made(Kind kind, int rank, int rest = 0) => (int)kind << 20 | rank << 16 | rest;

        /// <summary>The highest so many, but for one or two that have been counted already: four bits each. If it's all five, the first one gives the hand its name.</summary>
        static int Top(int ranks, int n, int but = 0, int or = 0)
        {
            int all = 0, at = n == 5 ? 16 : 12;
            for (int r = 14; r >= 2 && n > 0; r--)
            {
                if ((ranks >> r & 1) == 0 || r == but || r == or) continue;
                all |= r << at;
                at -= 4; n--;
            }
            return all;
        }

        // ------------------------------------------------------------------ when what is to be seen

        const float Deals = 0.14f;
        bool Runs => !playing && !folded && was < 3; // nobody has anything left to say: the rest of the cards come one by one
        /// <summary>When a card on the table is turned over, after the move that brought it.</summary>
        float Comes(int i) => Runs ? 1.5f + (i < 3 ? 0.15f * (i - Open(was)) : 0.9f * (i - Mathf.Max(3, Open(was)) + (was == 0 ? 1 : 0))) : 0.35f + 0.15f * (i - Open(was));
        const float Shows = 0.6f; // their own
        public override float Suspense => playing || folded ? 0f : Runs ? Comes(4) + 1.0f : Shows + 0.7f;
        public override float Pause => !playing ? Suspense + 0.7f : last == Deal ? 4 * Deals + 0.4f : was != street ? 0.9f : 0.4f;

        public override float Linger => playing ? 0f : 1.2f;

        public override void Arrange(float clock, Lie[] all)
        {
            for (int i = 0; i < Cards; i++) all[Order[i]] = Piled(Spot(0, 0f, -0.215f), Cards - 1 - i);
            int seen = Seen(clock);
            bool told = !playing && !folded && clock >= Suspense;
            for (int i = 0; i < seen; i++) all[Board(i)] = Flat(Spot(0, 0f, (i - 2) * 0.054f), 0, true);
            for (int s = 0; s < 2; s++)
            {
                if (!playing && !folded && clock >= Shows) for (int i = 0; i < 2; i++) all[Hole(s, i)] = Flat(Spot(s, -0.088f, (i - 0.5f) * 0.054f), s, true);
                else if (folded && won != s) for (int i = 0; i < 2; i++) all[Hole(s, i)] = Flat(Spot(s, -0.088f, (i - 0.5f) * 0.030f, 0.0008f * i), s, false, 14f - 22f * i);
                else
                {
                    int me = s; // the first one that's dealt goes to whoever doesn't deal
                    Rack(s, c => (c == Hole(me, 0) || c == Hole(me, 1)) && !(last == Deal && clock < Deals * ((c == Hole(me, 0) ? 0 : 2) + (me == button ? 1 : 0))), c => -High(c) * 4 - Suit(c), 1f, all);
                }
            }
            if (!told) return;
            // The five that have won.
            for (int s = 0; s < 2; s++)
                for (int i = 0; i < 7; i++)
                {
                    int c = i < 2 ? Hole(s, i) : Board(i - 2);
                    all[c].Dim = i < 2 ? won != Split && won != s || !Needed(s, c) : !(won != 1 && Needed(0, c) || won != 0 && Needed(1, c));
                }
        }

        readonly int[] six = new int[7];

        /// <summary>Without this card their hand would be worth less.</summary>
        bool Needed(int side, int card)
        {
            int n = 0;
            for (int i = 0; i < 7; i++) { int c = i < 2 ? Hole(side, i) : Board(i - 2); if (c != card) six[n++] = c; }
            return Value(six, n) < Worthy(side, 5);
        }

        public override float RackWide => 0.16f; // there have to be chips next to it

        public override int Heaps => 5;
        public override int Worth => 2;
        public override int Heap(int i, float clock, out Vector3 at)
        {
            int side = i / 3;
            bool ends = !playing && clock < Suspense;
            if (i == 2) { at = Spot(0, 0f, 0.21f); return playing ? pot : ends || clock < 0.3f ? pot : 0; }
            bool stake = i == 1 || i == 3;
            if (i > 2) side = 1;
            at = stake ? Spot(side, -0.085f, 0.13f) : Spot(side, -0.165f, -0.155f);
            return stake ? Stake(side) : stack[side] - (!playing && (ends || clock < 0.3f) ? Prize(side) : 0);
        }

        // ------------------------------------------------------------------ pointing

        public override int Far => 3;
        public override int Offers(int hover) => Over ? 0 : playing ? 4 : 1;
        public override int Offer(int hover, int i) => playing ? i : Deal;

        public override int Settle(int side, int hover, bool anew) => base.Settle(side, anew && playing ? Call : hover, anew && !playing);

        // ------------------------------------------------------------------ somebody to play against

        readonly int[] rest = new int[Cards], ours = new int[7], theirs = new int[7];

        /// <summary>How often they'd win from here, as far as they can tell from their own cards and the table: 0 to 1.</summary>
        public float Chance(int side, int tries, System.Random dice)
        {
            int board = Open(street), n = 0;
            for (int i = 0; i < Cards; i++) if (i / 2 >= 2 || i % 2 != side) { if (i < 4 || i >= 4 + board) rest[n++] = Order[i]; }
            ours[0] = Hole(side, 0); ours[1] = Hole(side, 1);
            float sum = 0f;
            for (int t = 0; t < tries; t++)
            {
                for (int i = 0; i < 7 - board; i++) { int k = i + dice.Next(n - i), c = rest[i]; rest[i] = rest[k]; rest[k] = c; }
                theirs[0] = rest[0]; theirs[1] = rest[1];
                for (int i = 0; i < 5; i++) ours[2 + i] = theirs[2 + i] = i < board ? Board(i) : rest[2 + i - board];
                int a = Value(ours, 7), b = Value(theirs, 7);
                sum += a > b ? 1f : a == b ? 0.5f : 0f;
            }
            return sum / tries;
        }

        static readonly int[] Tries = { 12, 80, 240 };

        public override int Think(int skill, System.Random dice)
        {
            if (!playing) return Deal;
            int call = ToCall(turn);
            double luck = dice.NextDouble();
            float good = Chance(turn, Tries[skill], dice);
            int Or(int move, int other) => Fits(move) ? move : other;
            if (skill == 0) // likes to see what happens
            {
                if (call > 0 && good < 0.45f && luck < 0.35) return Fold;
                return luck > 0.88 ? Or(Raise, Call) : luck > 0.86 ? Or(AllIn, Call) : Call;
            }
            if (call == 0)
            {
                if (good > 0.86f && luck < 0.25) return Or(AllIn, Call);
                if (good > (skill == 2 ? 0.58f : 0.66f) && luck < 0.8) return Or(Raise, Or(AllIn, Call));
                return luck < (skill == 2 ? 0.10 : 0.04) ? Or(Raise, Call) : Call; // a bluff
            }
            // What it costs, next to what there is to win. Somebody who bets has something, most of the time.
            float price = call / (float)(Pot + call), fear = skill == 2 ? 0.05f + 0.10f * Mathf.Min(1f, call / (float)Begin) : 0.02f;
            if (good > 0.78f && luck < 0.65) return Or(Raise, Or(AllIn, Call));
            return good > price + fear ? Call : skill == 2 && luck < 0.04 ? Or(Raise, Fold) : Fold;
        }

        // ------------------------------------------------------------------ for the other machines

        public override void Save(byte[] to)
        {
            Put(to, 0, (ulong)Seed, 2);
            to[2] = (byte)Count; to[3] = (byte)hand; to[4] = (byte)stack[0]; to[5] = (byte)bet[0]; to[6] = (byte)bet[1]; to[7] = (byte)pot; to[8] = (byte)step;
            to[9] = (byte)(First | button << 1 | turn << 2 | (done[0] ? 8 : 0) | (done[1] ? 16 : 0) | (playing ? 32 : 0) | (folded ? 64 : 0));
            to[10] = (byte)(street | was << 2 | last << 4);
            to[11] = (byte)(won + 1);
        }

        public override void Load(byte[] from)
        {
            Count = from[2]; hand = from[3];
            Shuffle((int)Get(from, 0, 2), hand);
            int how = from[9];
            First = how & 1; button = how >> 1 & 1; turn = how >> 2 & 1; done[0] = (how & 8) != 0; done[1] = (how & 16) != 0; playing = (how & 32) != 0; folded = (how & 64) != 0 && !playing;
            street = from[10] & 3; was = Mathf.Min(from[10] >> 2 & 3, street); last = Mathf.Min(from[10] >> 4, Deal);
            // However it's shared out, there are as many chips as there always were.
            int left = All;
            int Some(int most) { int v = Mathf.Clamp(most, 0, left); left -= v; return v; }
            pot = from[7]; bet[0] = from[5]; bet[1] = from[6];
            if (playing) { pot = Some(pot); bet[0] = Some(bet[0]); bet[1] = Some(bet[1]); }
            else { pot = Mathf.Min(pot, All); bet[0] = bet[1] = 0; }
            stack[0] = Some(from[4]); stack[1] = left;
            step = Mathf.Clamp((int)from[8], 1, All);
            won = playing ? -1 : Mathf.Clamp(from[11] - 1, 0, Split);
            Winner = playing ? -1 : stack[0] == 0 ? 1 : stack[1] == 0 ? 0 : -1;
        }
    }
}
