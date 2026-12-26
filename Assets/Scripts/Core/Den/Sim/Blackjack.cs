using System;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Blackjack: both play against the bank, one after the other, and whoever has more chips after six hands wins. Every hand has a deck of
    /// its own: two cards for whoever bets first, two for the other, two for the bank, and then whatever they ask for, in that order. So it's
    /// enough to know how many each of the three has.
    /// </summary>
    public sealed class Blackjack : CardGame
    {
        public const int Hands = 6, Begin = 20, Bank = 2;
        public const int Hit = 0, Stand = 1, Double = 2, Bet = 3; // and 4 and 5: larger ones
        static readonly int[] Sizes = { 2, 5, 10 };

        enum Step { First, Second, PlayFirst, PlaySecond, Done } // bets, bets, plays, plays
        Step step;
        readonly int[] chips = new int[2], bet = new int[2], n = new int[3];
        int hand, last;

        /// <summary>Which hand it is, from 0.</summary>
        public int Hand => Shown && step == Step.First ? hand + 1 : hand;
        /// <summary>A hand has ended, and its cards still lie there.</summary>
        public bool Shown => n[Bank] > 0 && (step == Step.First || step == Step.Done);
        public bool Betting => step == Step.First || step == Step.Second;
        int Lead(int hand) => (First + hand) & 1;
        int A => Lead(hand);

        public override int Turn => step == Step.First ? Lead(Hand) : step == Step.PlayFirst ? A : step == Step.Done ? A : 1 - A;
        public override bool Over => step == Step.Done;
        public override int Points(int side) => chips[side];
        public override int Tally(int side, float clock) => !Shown ? chips[side] - bet[side] : clock < Suspense ? chips[side] - Gain(side) - bet[side] : chips[side];
        public int Stake(int side) => bet[side];

        /// <summary>The cards of a side, or of the bank, and what they're worth. An ace is 11 while that's not too much.</summary>
        public int Has(int who) => n[who];
        public int Card(int who, int i)
        {
            int a = A, at = i < 2 ? (who == Bank ? 4 : who == a ? 0 : 2) + i : 4 + i + (who == a ? 0 : n[a] - 2) + (who == Bank ? n[1 - a] - 2 : 0);
            return Order[at];
        }
        public int Total(int who, int count, out bool soft)
        {
            int sum = 0, aces = 0;
            for (int i = 0; i < count; i++) { int r = Rank(Card(who, i)); sum += r == 0 ? 11 : Mathf.Min(r + 1, 10); if (r == 0) aces++; }
            while (sum > 21 && aces > 0) { sum -= 10; aces--; }
            soft = aces > 0;
            return sum;
        }
        public int Total(int who) => Total(who, n[who], out _);
        /// <summary>21 with the first two.</summary>
        public bool Natural(int who) => n[who] == 2 && Total(who) == 21;

        /// <summary>What the hand that has just ended has brought them.</summary>
        public int Gain(int side)
        {
            if (!Shown) return 0;
            int mine = Total(side), bank = Total(Bank);
            if (mine > 21) return -bet[side];
            if (Natural(side)) return Natural(Bank) ? 0 : (bet[side] * 3 + 1) / 2;
            if (Natural(Bank)) return -bet[side];
            return bank > 21 || mine > bank ? bet[side] : mine == bank ? 0 : -bet[side];
        }

        public override void Clear(int first, int seed)
        {
            First = first & 1; Count = hand = 0; Winner = -1; last = 7; step = Step.First;
            chips[0] = chips[1] = Begin; bet[0] = bet[1] = n[0] = n[1] = n[2] = 0;
            Shuffle(seed);
        }

        /// <summary>How much that bet is, for somebody who hasn't more than this.</summary>
        public int Much(int side, int i) => i == 0 ? Mathf.Min(Sizes[0], chips[side]) : Sizes[i];

        public override bool Fits(int move)
        {
            if (move < 0 || move > 5 || Over) return false;
            if (Betting) return move >= Bet && chips[Turn] >= Much(Turn, move - Bet);
            return move < Double || move == Double && n[Turn] == 2 && chips[Turn] >= bet[Turn] * 2;
        }

        public override bool Play(int move)
        {
            if (!Fits(move)) return false;
            int side = Turn;
            Count++;
            if (step == Step.First)
            {
                if (Shown) { hand++; n[0] = n[1] = n[2] = 0; Shuffle(Seed, hand); }
                bet[side] = Much(side, move - Bet); bet[1 - side] = 0;
                step = Step.Second;
            }
            else if (step == Step.Second)
            {
                bet[side] = Much(side, move - Bet);
                n[0] = n[1] = n[2] = 2;
                step = Step.PlayFirst;
            }
            else
            {
                if (move == Double) bet[side] *= 2;
                if (move != Stand) n[side]++;
                if (move != Hit) step++;
            }
            last = move;
            while (step == Step.PlayFirst || step == Step.PlaySecond) { if (Total(Turn) < 21) return true; step++; }
            if (step == Step.Done) Settle();
            return true;
        }

        void Settle()
        {
            bool any = false; // somebody whom the bank has to beat
            for (int s = 0; s < 2; s++) any |= Total(s) <= 21 && !Natural(s);
            while (any && Total(Bank) < 17) n[Bank]++;
            int a = Gain(0), b = Gain(1);
            chips[0] += a; chips[1] += b;
            if (hand + 1 >= Hands || chips[0] <= 0 || chips[1] <= 0) Winner = chips[0] > chips[1] ? 0 : chips[1] > chips[0] ? 1 : -1;
            else step = Step.First;
        }

        // ------------------------------------------------------------------ when what is to be seen

        const float Deals = 0.16f, Draws = 0.75f;
        bool Dealt => last >= Bet && last < 6 && step != Step.Second && n[Bank] > 0; // just now
        /// <summary>When the bank turns its second card over.</summary>
        float Turns => Dealt ? 6 * Deals + 0.8f : 0.8f;
        /// <summary>The bank has this many cards by then.</summary>
        public int Seen(float clock) => !Shown ? Mathf.Min(1, n[Bank]) : clock < Turns ? 1 : Mathf.Min(n[Bank], 2 + (int)((clock - Turns) / Draws));
        public override float Suspense => Shown ? Turns + Draws * (n[Bank] - 2) + 0.5f : 0f;
        public override float Pause => Shown ? Suspense + 0.6f : Dealt ? 6 * Deals + 0.35f : 0.4f;

        public override float Linger => Shown ? 1.0f : 0f;

        static float Wide(int n, float step) => Mathf.Min(step, 0.22f / Mathf.Max(1, n - 1));

        public override void Arrange(float clock, Lie[] all)
        {
            int used = n[0] + n[1] + n[2];
            for (int i = 0; i < Cards; i++) all[Order[i]] = Piled(Deck, Cards - 1 - i);
            if (used == 0) return;
            for (int who = 0; who < 3; who++)
                for (int i = 0; i < n[who]; i++)
                {
                    int turn = i * 3 + (who == Bank ? 2 : who == A ? 0 : 1); // one each, and then another
                    if (i < 2 && Dealt && clock < turn * Deals) continue;
                    if (who == Bank && i >= 2 && Seen(clock) <= i) continue;
                    float step = who == Bank ? Wide(n[who], 0.053f) : Wide(n[who], 0.030f), along = (i - (n[who] - 1) * 0.5f) * step;
                    all[Card(who, i)] = who == Bank ? Flat(Spot(0, 0f, along, 0.0008f * i), 0, i == 0 || Seen(clock) > i) : Flat(Spot(who, -0.130f, along, 0.0008f * i), who, true);
                }
        }

        static Vector3 Deck => Spot(0, 0f, -0.215f);

        /// <summary>To the right of a hand, as this side sees it: that's where it says what it's worth.</summary>
        public Vector3 Sum(int who, int eyes)
        {
            float half = (n[who] - 1) * 0.5f * (who == Bank ? Wide(n[who], 0.053f) : Wide(n[who], 0.030f)) + 0.030f;
            return Spot(eyes, who == Bank ? 0f : who == eyes ? -0.130f : 0.130f, half);
        }

        public override Vector3 Reach(int side, int hover) => Betting ? Heaped(side, false) + Vector3.up * 0.06f : Offered(hover) == Hit ? Spot(side, -0.13f, 0.115f, 0.04f) : Spot(side, -0.17f, 0.175f, 0.05f);

        static Vector3 Heaped(int side, bool stake) => stake ? Spot(side, -0.085f, 0.175f) : Spot(side, -0.17f, 0.19f);
        public override int Heaps => 4;
        public override int Heap(int i, float clock, out Vector3 at)
        {
            int side = i / 2;
            bool stake = i == 1 || i == 2;
            at = Heaped(side, stake);
            return !stake ? Tally(side, clock) : Shown && clock >= Suspense ? 0 : bet[side];
        }

        // ------------------------------------------------------------------ pointing

        public override int Far => 2;
        public override int Offers(int hover) => Over ? 0 : 3;
        public override int Offer(int hover, int i) => Betting ? Bet + i : i;

        // ------------------------------------------------------------------ somebody to play against

        /// <summary>What the bank shows, from 2 to 11.</summary>
        int Up { get { int r = Rank(Card(Bank, 0)); return r == 0 ? 11 : Mathf.Min(r + 1, 10); } }

        public override int Think(int skill, System.Random dice)
        {
            int side = Turn;
            if (Betting)
            {
                // Whoever is behind has to catch up, and at the end there's no other hand to do it in.
                int ahead = chips[side] - chips[1 - side], left = Hands - Hand, i = dice.Next(skill == 0 ? 3 : 2);
                if (skill == 2) i = step == Step.Second && ahead > bet[1 - side] * 2 ? 0 : ahead > 0 ? (left == 1 ? 0 : dice.Next(2)) : ahead < -8 || left <= 2 && ahead < 0 ? 2 : 1;
                while (i > 0 && !Fits(Bet + i)) i--;
                return Bet + i;
            }
            int sum = Total(side, n[side], out bool soft), up = Up;
            if (skill == 0) return dice.NextDouble() < (sum < 12 ? 0.95 : sum < 17 ? 0.5 : sum < 19 ? 0.3 : 0.06) ? Hit : Stand;
            if (skill == 1) return sum < 16 || soft && sum < 18 ? Hit : Stand;
            if (Fits(Double) && !soft && (sum == 11 && up < 11 || sum == 10 && up < 10 || sum == 9 && up >= 3 && up <= 6)) return Double;
            if (soft) return sum < 18 || sum == 18 && up >= 9 ? Hit : Stand;
            return sum < 12 || sum == 12 && (up < 4 || up > 6) || sum < 17 && up > 6 ? Hit : Stand;
        }

        // ------------------------------------------------------------------ for the other machines

        public override void Save(byte[] to)
        {
            Put(to, 0, (ulong)Seed, 2); to[2] = (byte)Count; to[3] = (byte)(First | (int)step << 1 | last << 4); to[4] = (byte)hand;
            for (int s = 0; s < 2; s++) { to[5 + s] = (byte)Mathf.Clamp(chips[s], 0, 255); to[7 + s] = (byte)Mathf.Clamp(bet[s], 0, 255); }
            for (int w = 0; w < 3; w++) to[9 + w] = (byte)n[w];
        }

        public override void Load(byte[] from)
        {
            Count = from[2]; First = from[3] & 1; step = (Step)Mathf.Min(from[3] >> 1 & 7, (int)Step.Done); last = from[3] >> 4 & 7;
            hand = Mathf.Min((int)from[4], Hands - 1);
            Shuffle((int)Get(from, 0, 2), hand);
            for (int s = 0; s < 2; s++) { chips[s] = step == Step.Done ? from[5 + s] : Mathf.Max(1, (int)from[5 + s]); bet[s] = from[7 + s]; }
            for (int w = 0; w < 3; w++) n[w] = Mathf.Min((int)from[9 + w], 12);
            bool none = step == Step.Second || step == Step.First && n[Bank] == 0;
            for (int w = 0; w < 3; w++) n[w] = none ? 0 : Mathf.Max(2, n[w]);
            if (step == Step.First && !none && hand == Hands - 1) step = Step.Done; // there's no other one
            Winner = step != Step.Done || chips[0] == chips[1] ? -1 : chips[0] > chips[1] ? 0 : 1;
        }
    }
}
