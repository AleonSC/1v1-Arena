using System;
using System.Collections.Generic;
using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>The games with the whole deck. What goes for every game on the table is in TableTests.cs.</summary>
    public class CardTests
    {
        static readonly Toy[] Decks = { Toy.Blackjack, Toy.Poker, Toy.War, Toy.Fish, Toy.Eights };

        static CardGame New(Toy kind, int first = 0, int seed = 5)
        {
            CardGame g = kind switch { Toy.Blackjack => new Blackjack(), Toy.Poker => new Poker(), Toy.War => new War(), Toy.Fish => new Fish(), _ => (CardGame)new Eights() };
            g.Clear(first, seed);
            return g;
        }

        static int Any(TableGame b, System.Random dice)
        {
            int pick = -1, n = 0;
            for (int m = 0; m < TableGame.Choices; m++) if (b.Fits(m) && dice.Next(++n) == 0) pick = m;
            return pick;
        }

        /// <summary>A card by its name: rank and suit, as in "Th".</summary>
        static int Card(string name) => "A23456789TJQK".IndexOf(name[0]) * 4 + "hsdc".IndexOf(name[1]);
        static int[] Cards(string names) => names.Split(' ').Select(Card).ToArray();

        // ------------------------------------------------------------------ poker

        static int Worth(string names) { var c = Cards(names); return Poker.Value(c, c.Length); }

        [Test]
        public void PokerHandsAreWorthWhatTheyShouldBe()
        {
            string[] up = // each beats the one before it
            {
                "2h 4s 6d 8c Th", "2h 4s 6d 9c Th", "3h 4s 6d 9c Th", "2h 2s 4d 5c 6h", "2h 2s 4d 5c 7h", "Ah As 4d 5c 7h", "2h 2s 3d 3c 4h", "2h 2s 3d 3c Ah", "4h 4s 2d 2c 3h", "2h 2s 2d 3c 4h", "Kh Ks Kd 3c 4h",
                "Ah 2s 3d 4c 5h", "2h 3s 4d 5c 6h", "Th Js Qd Kc Ah", "2h 4h 6h 8h Th", "3h 4h 6h 8h Th", "2h 3h 4h 5h 7h Ks Kd".Replace("7h", "Jh"), "2h 2s 2d 3c 3h", "2h 2s 2d Ac Ah", "3h 3s 3d 2c 2h", "2h 2s 2d 2c 3h", "2h 2s 2d 2c Ah",
                "Ah 2h 3h 4h 5h", "2s 3s 4s 5s 6s", "Tc Jc Qc Kc Ac",
            };
            for (int i = 1; i < up.Length; i++) Assert.Greater(Worth(up[i]), Worth(up[i - 1]), $"{up[i]} against {up[i - 1]}");
            Assert.AreEqual(Poker.Kind.TwoPair, Poker.Of(Worth("Kh Ks 3d 3c 2h 2s Ah"))); Assert.AreEqual(13, Poker.Named(Worth("Kh Ks 3d 3c 2h 2s Ah")));
            Assert.AreEqual(Poker.Kind.FullHouse, Poker.Of(Worth("Kh Ks Kd 3d 3c 3h As"))); Assert.AreEqual(14, Poker.Named(Worth("Ah Ts 2d 4c 6h")));
            Assert.AreEqual(Worth("2h 4s 6d 8c Th"), Worth("2s 4h 6c 8d Ts"), "suits don't matter");
        }

        /// <summary>The best of the 21 ways to take five out of seven, the slow way.</summary>
        static long Slow(int[] seven)
        {
            long best = -1;
            for (int a = 0; a < 7; a++)
                for (int b = a + 1; b < 7; b++)
                {
                    var five = seven.Where((_, i) => i != a && i != b).ToArray();
                    var groups = five.GroupBy(CardGame.High).OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key).ToArray();
                    var ranks = groups.Select(g => g.Key).ToArray();
                    int[] counts = groups.Select(g => g.Count()).ToArray();
                    bool flush = five.All(c => CardGame.Suit(c) == CardGame.Suit(five[0])), wheel = ranks.SequenceEqual(new[] { 14, 5, 4, 3, 2 }), straight = ranks.Length == 5 && ranks[0] - ranks[4] == 4 || wheel;
                    int kind = straight && flush ? 8 : counts[0] == 4 ? 7 : counts[0] == 3 && counts[1] == 2 ? 6 : flush ? 5 : straight ? 4 : counts[0] == 3 ? 3 : counts[0] == 2 && counts[1] == 2 ? 2 : counts[0] == 2 ? 1 : 0;
                    if (wheel) ranks = new[] { 5 };
                    long v = kind;
                    for (int i = 0; i < 5; i++) v = v * 16 + (i < ranks.Length && !(straight && i > 0) ? ranks[i] : 0);
                    best = Math.Max(best, v);
                }
            return best;
        }

        [Test]
        public void PokerFindsTheBestFiveOfSeven()
        {
            var dice = new System.Random(4);
            int[] Seven() => Enumerable.Range(0, 52).OrderBy(_ => dice.Next()).Take(dice.Next(3) == 0 ? 52 : 52).Take(7).ToArray();
            for (int i = 0; i < 6000; i++)
            {
                int[] a = Seven(), b = Seven();
                if (i % 2 == 0) { a = a.Select(c => c % 20).Distinct().ToArray(); b = b.Select(c => c % 20).Distinct().ToArray(); if (a.Length < 7 || b.Length < 7) continue; } // few ranks: a lot of pairs and more
                long sa = Slow(a), sb = Slow(b);
                Assert.AreEqual(Math.Sign(sa.CompareTo(sb)), Math.Sign(Poker.Value(a, 7).CompareTo(Poker.Value(b, 7))), $"{string.Join(",", a)} against {string.Join(",", b)}");
                Assert.AreEqual(sa >> 20, (long)Poker.Of(Poker.Value(a, 7)));
            }
        }

        [Test]
        public void InPokerNoChipGetsLost()
        {
            var dice = new System.Random(12);
            int shows = 0, folds = 0, splits = 0, runs = 0, hands = 0;
            for (int game = 0; game < 400; game++)
            {
                var b = (Poker)New(Toy.Poker, game, dice.Next(65536));
                while (!b.Over)
                {
                    Assert.AreEqual(Poker.All, b.Stack(0) + b.Stack(1) + (b.Playing ? b.Pot : 0));
                    Assert.IsTrue(b.Stack(0) >= 0 && b.Stack(1) >= 0);
                    int move = dice.Next(3) > 0 && b.Playing ? Poker.Call : Any(b, dice), was = b.Turn;
                    bool dealt = !b.Playing;
                    int button = b.Button;
                    Assert.IsTrue(b.Play(move));
                    if (dealt) { hands++; Assert.AreEqual(1 - button, b.Button, "they take turns to deal"); }
                    if (b.Playing) continue;
                    if (b.Folded) { folds++; Assert.AreEqual(1 - was, b.Won); Assert.AreEqual(0f, b.Suspense); }
                    else
                    {
                        shows++;
                        int x = b.Worthy(0, 5), y = b.Worthy(1, 5);
                        Assert.AreEqual(x > y ? 0 : y > x ? 1 : Poker.Split, b.Won);
                        if (b.Won == Poker.Split) splits++;
                        if (b.Seen(0f) < 5) { runs++; Assert.Greater(b.Suspense, 2f, "one by one"); }
                        Assert.AreEqual(5, b.Seen(b.Suspense));
                        if (b.Won != Poker.Split) Assert.AreEqual(b.Points(b.Won) - b.Pot, b.Tally(b.Won, 0f), "nobody knows yet");
                    }
                }
                Assert.AreEqual(Poker.All, b.Stack(b.Winner));
            }
            Assert.Greater(shows, 100); Assert.Greater(folds, 100); Assert.Greater(splits, 5); Assert.Greater(runs, 50); Assert.Greater(hands, 500);
        }

        [Test]
        public void InPokerTheDealerGoesFirstAndThenSecond()
        {
            var b = (Poker)New(Toy.Poker, 1);
            Assert.AreEqual(1, b.Button); Assert.AreEqual(1, b.Turn); Assert.AreEqual(1, b.Stake(1)); Assert.AreEqual(2, b.Stake(0));
            Assert.AreEqual(1, b.ToCall(1));
            b.Play(Poker.Call);
            Assert.AreEqual(0, b.Turn, "the big blind may still raise"); Assert.AreEqual(0, b.Seen(9f)); Assert.IsFalse(b.Fits(Poker.Fold), "there's nothing to pay");
            b.Play(Poker.Call);
            Assert.AreEqual(3, b.Seen(9f)); Assert.AreEqual(0, b.Seen(0f)); Assert.AreEqual(0, b.Turn);
            b.Play(Poker.Call);
            Assert.AreEqual(3, b.Seen(0f), "they don't go back into the deck"); Assert.AreEqual(1, b.Turn);
            b.Play(Poker.Raise);
            Assert.AreEqual(0, b.Turn); Assert.AreEqual(b.Stake(1), b.ToCall(0)); Assert.GreaterOrEqual(b.Stake(1), 2);
            b.Play(Poker.Fold);
            Assert.AreEqual(1, b.Won); Assert.AreEqual(Poker.Begin + 2, b.Stack(1)); Assert.AreEqual(0, b.Turn, "the other one deals");
            Assert.IsTrue(b.Play(Poker.Deal)); Assert.AreEqual(0, b.Button);
        }

        // ------------------------------------------------------------------ blackjack

        [Test]
        public void TheBankKeepsToItsRulesAndPays()
        {
            var dice = new System.Random(3);
            int naturals = 0, pushes = 0, busts = 0, doubles = 0, ends = 0, all = 0;
            for (int game = 0; game < 600; game++)
            {
                var b = (Blackjack)New(Toy.Blackjack, game, dice.Next(65536));
                int[] had = { b.Points(0), b.Points(1) };
                int hand = 0;
                while (!b.Over)
                {
                    Assert.AreEqual(hand, b.Hand);
                    if (b.Betting && !b.Shown && b.Stake(0) + b.Stake(1) == 0) { had[0] = b.Points(0); had[1] = b.Points(1); }
                    int move = Any(b, dice), side = b.Turn;
                    if (move == Blackjack.Double) doubles++;
                    bool betting = b.Betting;
                    if (b.Shown) { had[0] = b.Points(0); had[1] = b.Points(1); }
                    if (!betting) Assert.Less(b.Total(side), 21, "nobody is asked who can't get any better");
                    b.Play(move);
                    if (!b.Shown || betting && b.Has(0) == 0) continue;
                    hand++; all++;
                    int bank = b.Total(Blackjack.Bank);
                    bool any = false;
                    for (int s = 0; s < 2; s++)
                    {
                        Assert.AreEqual(had[s] + b.Gain(s), b.Points(s));
                        Assert.IsTrue(b.Points(s) >= 0, "nobody gets into debt");
                        any |= b.Total(s) <= 21 && !b.Natural(s);
                        int mine = b.Total(s), sign = mine > 21 ? -1 : b.Natural(s) != b.Natural(Blackjack.Bank) ? b.Natural(s) ? 1 : -1 : bank > 21 || mine > bank ? 1 : mine == bank ? 0 : -1;
                        Assert.AreEqual(sign, Math.Sign(b.Gain(s)));
                        if (b.Natural(s)) naturals++; if (sign == 0) pushes++; if (mine > 21) busts++;
                    }
                    if (any) { Assert.GreaterOrEqual(bank, 17); Assert.Less(b.Total(Blackjack.Bank, b.Has(Blackjack.Bank) - 1, out _), b.Has(Blackjack.Bank) > 2 ? 17 : 22); }
                    else Assert.AreEqual(2, b.Has(Blackjack.Bank), "there's nobody to beat");
                    Assert.AreEqual(1, b.Seen(0f)); Assert.AreEqual(b.Has(Blackjack.Bank), b.Seen(b.Suspense));
                }
                Assert.IsTrue(hand == Blackjack.Hands || b.Points(0) == 0 || b.Points(1) == 0);
                if (hand < Blackjack.Hands) ends++;
            }
            Assert.Greater(naturals, 50); Assert.Greater(pushes, 50); Assert.Greater(busts, 200); Assert.Greater(doubles, 100); Assert.Greater(ends, 10);
            Assert.Greater(naturals / (all * 2f), 0.03f); Assert.Less(naturals / (all * 2f), 0.07f); // 1 in 21
        }

        [Test]
        public void EveryCardInBlackjackIsAnotherOne()
        {
            var dice = new System.Random(5);
            for (int game = 0; game < 200; game++)
                for (var b = (Blackjack)New(Toy.Blackjack, game, game * 31); !b.Over; b.Play(Any(b, dice)))
                {
                    var all = new List<int>();
                    for (int w = 0; w < 3; w++) for (int i = 0; i < b.Has(w); i++) all.Add(b.Card(w, i));
                    Assert.AreEqual(all.Count, all.Distinct().Count());
                }
        }

        // ------------------------------------------------------------------ war

        [Test]
        public void InWarTheHigherCardTakesThemAll()
        {
            var dice = new System.Random(6);
            int wars = 0, draws = 0;
            for (int game = 0; game < 500; game++)
            {
                var b = (War)New(Toy.War, game, dice.Next(65536));
                int[] had = new int[2];
                while (!b.Over)
                {
                    Assert.AreEqual((game + b.Count) & 1, b.Turn, "in turns");
                    b.Play(0);
                    if (b.Wars > 0) wars++;
                    if (!b.Ended) { Assert.AreEqual(had[0], b.Points(0)); Assert.AreEqual(had[1], b.Points(1)); continue; }
                    if (b.Took >= 0) had[b.Took] += b.Taken; else { had[0] += b.Taken / 2; had[1] += b.Taken / 2; }
                    Assert.AreEqual(had[0], b.Points(0)); Assert.AreEqual(had[1], b.Points(1));
                }
                Assert.AreEqual(CardGame.Cards, had[0] + had[1]);
                if (b.Winner < 0) { draws++; Assert.AreEqual(had[0], had[1]); } else Assert.Greater(had[b.Winner], had[1 - b.Winner]);
            }
            Assert.Greater(wars, 300);
            Assert.Less(draws, 60);
        }

        // ------------------------------------------------------------------ go fish

        [Test]
        public void InGoFishYouGetThemAllOrGoFishing()
        {
            var dice = new System.Random(7);
            int got = 0, fished = 0, lucky = 0;
            for (int game = 0; game < 300; game++)
            {
                var b = (Fish)New(Toy.Fish, game, dice.Next(65536));
                Assert.AreEqual(38, b.Pond);
                while (!b.Over)
                {
                    int me = b.Turn, r = Any(b, dice), theirs = b.Has(1 - me, r), pond = b.Pond, mine = b.Hand(me);
                    Assert.Greater(b.Has(me, r), 0);
                    b.Play(r);
                    Assert.AreEqual(r, b.Asked); Assert.AreEqual(me, b.Asker); Assert.AreEqual(theirs, b.Got); Assert.AreEqual(0, b.Has(1 - me, r));
                    if (theirs > 0) { got++; Assert.IsFalse(b.Fished); }
                    else if (b.Fished) fished++; else Assert.AreEqual(0, pond, "there's nothing to fish");
                    if (b.Lucky) lucky++;
                    bool stays = theirs > 0 || b.Lucky;
                    if (!b.Over && b.Hand(0) > 0 && b.Hand(1) > 0) Assert.AreEqual(stays ? me : 1 - me, b.Turn);
                    int books = b.Points(0) + b.Points(1);
                    Assert.AreEqual(CardGame.Cards, b.Hand(0) + b.Hand(1) + b.Pond + books * 4);
                    for (int s = 0; s < 2; s++) { for (int k = 0; k < CardGame.Ranks; k++) Assert.Less(b.Has(s, k), 4, "a book is laid down"); if (b.Pond > 0) Assert.Greater(b.Hand(s), 0, "they draw new ones"); }
                }
                Assert.AreEqual(13, b.Points(0) + b.Points(1));
            }
            Assert.Greater(got, 1000); Assert.Greater(fished, 1000); Assert.Greater(lucky, 50);
        }

        // ------------------------------------------------------------------ crazy eights

        [Test]
        public void InCrazyEightsYouFollowSuitOrRankOrPlayAnEight()
        {
            var dice = new System.Random(8);
            int eights = 0, passes = 0, stuck = 0, moves = 0;
            for (int game = 0; game < 400; game++)
            {
                var b = (Eights)New(Toy.Eights, game, dice.Next(65536));
                while (!b.Over)
                {
                    int me = b.Turn, move = game % 2 == 0 ? Any(b, dice) : b.Think(2, dice), top = b.Top, suit = b.Next, had = b.Hand(me), left = b.Left;
                    b.Play(move); moves += game % 2;
                    if (move < 52)
                    {
                        Assert.IsTrue(CardGame.Suit(move) == suit || CardGame.Rank(move) == CardGame.Rank(top)); Assert.AreNotEqual(7, CardGame.Rank(move));
                        Assert.AreEqual(move, b.Top); Assert.AreEqual(CardGame.Suit(move), b.Next); Assert.AreEqual(had - 1, b.Hand(me)); Assert.AreEqual(1 - me, b.Turn);
                    }
                    else if (move == Eights.Draw) { Assert.AreEqual(had + 1, b.Hand(me)); Assert.AreEqual(left - 1, b.Left); Assert.AreEqual(me, b.Turn); }
                    else if (move == Eights.Pass) { passes++; Assert.AreEqual(1 - me, b.Turn); }
                    else { eights++; Assert.AreEqual(7, CardGame.Rank(b.Top)); Assert.AreEqual((move - Eights.Wild) % 4, b.Next); }
                }
                if (b.Points(0) > 0 && b.Points(1) > 0) stuck += game % 2; // whoever draws for the fun of it runs out of deck
                if (b.Winner >= 0) Assert.Less(b.Points(b.Winner), b.Points(1 - b.Winner)); else Assert.AreEqual(b.Points(0), b.Points(1));
            }
            Assert.Greater(eights, 200); Assert.Greater(passes, 100); Assert.Less(stuck, 30);
            TestContext.Progress.WriteLine($"eights: {stuck} of 200 ran out of deck, {moves / 200f:0} moves each");
        }

        // ------------------------------------------------------------------ pointing

        /// <summary>Every move can be reached with the keys and with the mouse, and nothing else can be done.</summary>
        [Test]
        public void EverythingThatCanBeDoneCanBePointedAt([ValueSource(nameof(Decks))] Toy kind)
        {
            var dice = new System.Random(9);
            for (int game = 0; game < 12; game++)
                for (var b = New(kind, game, game * 977); !b.Over; b.Play(Any(b, dice)))
                {
                    int side = b.Turn;
                    var can = new HashSet<int>();
                    for (int m = 0; m < TableGame.Choices; m++) if (b.Fits(m)) can.Add(m);
                    // From where their hand starts, and from anywhere it may have been before.
                    var seen = new HashSet<int>();
                    var next = new Queue<int>();
                    void See(int h) { Assert.IsTrue(h >= 0 && h <= b.Far, $"{h}"); if (seen.Add(h)) next.Enqueue(h); }
                    See(b.Settle(side, dice.Next(b.Far + 1), true));
                    var reached = new HashSet<int>();
                    while (next.Count > 0)
                    {
                        int h = next.Dequeue(), aim = b.Aim(h);
                        if (aim >= 0) reached.Add(aim);
                        Assert.AreEqual(h, b.Settle(side, h, false), "it stays there");
                        foreach (var (x, y) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) See(b.Beside(side, h, x, y));
                        if (b is Eights e && h < 52 && CardGame.Rank(h) == 7) See(e.PickUp(side, h)); else if (b is Eights && aim < 0 && Eights.Picked(h) >= 0) See(Eights.Picked(h)); // and puts it back
                    }
                    CollectionAssert.AreEquivalent(can, reached, $"{kind} after {b.Count}");
                    if (b.Offers(b.Settle(side, 0, true)) > 0) continue;
                    var touched = new HashSet<int>();
                    for (int c = 0; c < 52; c++) { int h = b.Touch(side, c); if (h < 0) continue; Assert.AreEqual(h, b.Settle(side, h, false)); if (b.Aim(h) >= 0) touched.Add(b.Aim(h)); else if (b is Eights e && CardGame.Rank(c) == 7) for (int s = 0; s < 4; s++) touched.Add(b.Offer(e.PickUp(side, c), s)); }
                    can.Remove(Eights.Pass); touched.Remove(Eights.Pass); // there may be no deck left to point at
                    CollectionAssert.AreEquivalent(can, touched);
                }
        }

        // ------------------------------------------------------------------ where everything lies

        /// <summary>Half of what a card takes up along the table and across it.</summary>
        static Vector2 Takes(Lie l)
        {
            float a = (l.Yaw + 180f * l.Side) * Mathf.Deg2Rad, s = Mathf.Abs(Mathf.Sin(a)), c = Mathf.Abs(Mathf.Cos(a)), x = Floor.CardLong * 0.5f * l.Size * Mathf.Cos(l.Lean * Mathf.Deg2Rad), z = Floor.CardWide * 0.5f * l.Size;
            return new Vector2(x * c + z * s, x * s + z * c);
        }

        [Test]
        public void EveryCardAndChipIsOnTheTableAndNotInAnother([ValueSource(nameof(Decks))] Toy kind)
        {
            var dice = new System.Random(10);
            var table = Floor.Thing("GameTable");
            var lies = new Lie[52];
            for (int game = 0; game < 25; game++)
                for (var b = New(kind, game, game * 577); ; b.Play(Any(b, dice)))
                {
                    foreach (float t in new[] { 0f, 0.5f, 1.2f, 2f, 9f })
                    {
                        for (int c = 0; c < 52; c++) lies[c] = default;
                        b.Arrange(t, lies);
                        int[] held = new int[2];
                        for (int c = 0; c < 52; c++)
                        {
                            var l = lies[c];
                            Assert.Greater(l.Size, 0f, $"card {c} is nowhere, {t} s after move {b.Count}");
                            var half = Takes(l);
                            Assert.Less(Mathf.Abs(l.At.x - table.At.x) + half.x, table.Half.x, $"card {c} hangs over"); Assert.Less(Mathf.Abs(l.At.z - table.At.y) + half.y, table.Half.y, $"card {c} hangs over");
                            Assert.Greater(l.At.y - Mathf.Sin(l.Lean * Mathf.Deg2Rad) * Floor.CardLong * 0.5f * l.Size, Floor.TableTop, "in the table");
                            Assert.Less(l.At.y, Floor.TableTop + 0.08f);
                            if (l.Lean > 0f) { held[l.Side]++; Assert.Less(Mathf.Abs(l.At.z - table.At.y) + half.y, b.RackWide / 2f - 0.006f, "past the end of the rack"); Assert.AreEqual(l.Side, l.For, "only for them"); Assert.IsTrue(b.Racks); }
                        }
                        // Two that lie flat may be on top of each other, but never at the same height. And nothing lies where a rack stands.
                        for (int c = 0; c < 52; c++)
                            for (int d = c + 1; d < 52; d++)
                            {
                                Lie p = lies[c], q = lies[d];
                                Vector2 a = Takes(p), o = Takes(q);
                                if (Mathf.Abs(p.At.x - q.At.x) >= a.x + o.x - 0.002f || Mathf.Abs(p.At.z - q.At.z) >= a.y + o.y - 0.002f) continue;
                                if (p.Lean > 0f && q.Lean > 0f) { Assert.Greater((p.At - q.At).magnitude, 0.004f, "the same place in the rack"); continue; }
                                Assert.IsFalse(p.Lean > 0f || q.Lean > 0f, $"{(p.Lean > 0f ? c : d)} stands on {(p.Lean > 0f ? d : c)}");
                                Assert.Greater(Mathf.Abs(p.At.y - q.At.y), 0.0004f, $"{c} is in {d}, {t} s after move {b.Count}");
                            }
                        if (b.Racks) for (int c = 0; c < 52; c++) if (lies[c].Lean == 0f && Mathf.Abs(lies[c].At.z - table.At.y) < b.RackWide / 2f) Assert.Less(Mathf.Abs(lies[c].At.x - table.At.x) + Takes(lies[c]).x, CardGame.RackAt - 0.012f, $"{c} is under the rack");
                        int chips = 0;
                        for (int i = 0; i < b.Heaps; i++)
                        {
                            int worth = b.Heap(i, t, out var at);
                            Assert.GreaterOrEqual(worth, 0); chips += (worth + b.Worth - 1) / b.Worth;
                            if (b.Racks) Assert.IsTrue(Mathf.Abs(at.z - table.At.y) - 0.036f > b.RackWide / 2f || Mathf.Abs(at.x - table.At.x) + 0.036f < CardGame.RackAt - 0.012f, "a heap on the rack");
                            Assert.Less(Mathf.Abs(at.x - table.At.x) + 0.045f, table.Half.x); Assert.Less(Mathf.Abs(at.z - table.At.y) + 0.045f, table.Half.y);
                        }
                        if (kind == Toy.Poker) Assert.LessOrEqual(chips, CardGame.Chips);
                    }
                    if (b.Over) break;
                }
        }

        [Test]
        public void NobodySeesWhatIsNotForThem()
        {
            var dice = new System.Random(11);
            var lies = new Lie[52];
            for (int game = 0; game < 20; game++)
            {
                for (var b = (Poker)New(Toy.Poker, game, game); !b.Over; b.Play(Any(b, dice)))
                    for (float t = 0f; t < 6f; t += 0.5f)
                    {
                        b.Arrange(t, lies);
                        for (int s = 0; s < 2; s++) for (int i = 0; i < 2; i++) { var l = lies[b.Hole(s, i)]; if (b.Playing || b.Folded) Assert.IsFalse(l.Up && l.For != s, "their cards stay their own"); }
                        for (int i = 0; i < 5; i++) if (i >= b.Seen(t)) Assert.IsFalse(lies[b.Board(i)].Up, "not yet");
                    }
                for (var b = (Blackjack)New(Toy.Blackjack, game, game); !b.Over; b.Play(Any(b, dice)))
                {
                    if (b.Has(Blackjack.Bank) == 0 || b.Shown) continue;
                    b.Arrange(9f, lies);
                    Assert.IsTrue(lies[b.Card(Blackjack.Bank, 0)].Up); Assert.IsFalse(lies[b.Card(Blackjack.Bank, 1)].Up);
                }
                for (var b = (Fish)New(Toy.Fish, game, game); !b.Over; b.Play(Any(b, dice)))
                {
                    b.Arrange(9f, lies);
                    for (int c = 0; c < 52; c++) for (int s = 0; s < 2; s++) if (b.Holds(s, c)) Assert.AreEqual(s, lies[c].For);
                    Assert.AreEqual(b.Pond, lies.Count(l => !l.Up));
                }
            }
        }

        // ------------------------------------------------------------------ somebody to play against

        static float Rate(Toy kind, int good, int bad, int games)
        {
            var dice = new System.Random(77);
            float won = 0f;
            for (int i = 0; i < games; i++)
            {
                var b = New(kind, i / 2, dice.Next(65536));
                while (!b.Over) Assert.IsTrue(b.Play(b.Think((b.Turn == i % 2) ? good : bad, dice)));
                won += b.Winner == i % 2 ? 1f : b.Winner < 0 ? 0.5f : 0f;
            }
            return won / games;
        }

        [Test]
        public void ABetterBotWinsMoreOftenAtCardsToo()
        {
            foreach (var (kind, games, least) in new[] { (Toy.Blackjack, 1500, 0.56f), (Toy.Poker, 160, 0.62f), (Toy.Fish, 600, 0.56f), (Toy.Eights, 600, 0.60f) })
            {
                float hard = Rate(kind, 2, 0, games), fair = Rate(kind, 1, 0, games);
                TestContext.Progress.WriteLine($"{kind}: hard {hard:0.00}, normal {fair:0.00} against easy");
                Assert.Greater(hard, least, $"{kind}, hard against easy"); Assert.Greater(fair, 0.5f, $"{kind}, normal against easy");
            }
        }
    }
}
