using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    public class TableTests
    {
        const float Frame60 = 1f / 60f;
        const int Red = 11, Yellow = 12; // the seats at the table

        static readonly Toy[] Toys = (Toy[])Enum.GetValues(typeof(Toy));
        static readonly Toy[] Turns = Array.FindAll(Toys, k => k != Toy.FastChess && k != Toy.FastDraughts); // for the other two: MenTests.cs

        internal static TableGame New(Toy kind, int first = 0, int seed = 5)
        {
            TableGame r = kind switch
            {
                Toy.Four => new Four(), Toy.Flip => new Flip(), Toy.Chess => new Chess(), Toy.FastChess => new Fast(true), Toy.FastDraughts => new Fast(false), Toy.Draughts => new Draughts(), Toy.Pairs => new Pairs(), Toy.Blackjack => new Blackjack(),
                Toy.Poker => new Poker(), Toy.War => new War(), Toy.Fish => new Fish(), Toy.Eights => new Eights(), Toy.Tower => new Tower(), _ => throw new ArgumentException(kind.ToString()),
            };
            r.Clear(first, seed);
            return r;
        }

        static int Any(TableGame b, System.Random dice) => Any(b, dice, b.Turn);
        internal static int Any(TableGame b, System.Random dice, int side)
        {
            int pick = -1, n = 0;
            for (int m = 0; m < b.Range; m++) if (b.Fits(side, m) && dice.Next(++n) == 0) pick = m;
            return pick;
        }

        // ------------------------------------------------------------------ the rules

        [Test]
        public void EveryGameEndsAndFitsIntoItsBytes([ValueSource(nameof(Turns))] Toy kind)
        {
            var dice = new System.Random(3);
            int[] won = new int[3];
            for (int game = 0; game < 150; game++)
            {
                var b = New(kind, game, dice.Next(65536));
                var copy = New(kind);
                Assert.AreEqual(game & 1, b.Turn);
                for (int n = 0; !b.Over; n++)
                {
                    Assert.Less(n, 6000, "it goes on for ever");
                    int m = Any(b, dice);
                    Assert.GreaterOrEqual(m, 0, "nothing left to do, and it isn't over");
                    Assert.IsFalse(b.Play(-1) || b.Play(TableGame.Choices));
                    Assert.IsTrue(b.Play(m));
                    var bytes = new byte[TableGame.Size];
                    b.Save(bytes);
                    copy.Load(bytes);
                    Assert.AreEqual(b.Turn, copy.Turn); Assert.AreEqual(b.Over, copy.Over); Assert.AreEqual(b.Winner, copy.Winner); Assert.AreEqual(b.Count & 255, copy.Count & 255); Assert.AreEqual(b.First, copy.First);
                    for (int k = 0; k < b.Range; k++) if (b.Fits(k) != copy.Fits(k)) Assert.Fail($"move {k} of a copy");
                    for (int side = 0; side < 2; side++) Assert.AreEqual(b.Points(side), copy.Points(side));
                }
                for (int k = 0; k < b.Range; k++) Assert.IsFalse(b.Fits(k), "it's over");
                won[b.Winner + 1]++;
            }
            int often = kind == Toy.Chess ? 3 : 20; // nobody mates by accident very often
            Assert.Greater(won[1], often); Assert.Greater(won[2], often);
        }

        [Test]
        public void ReversiTurnsWhatIsCaught()
        {
            var b = (Flip)New(Toy.Flip);
            Assert.AreEqual(2, b.Points(0)); Assert.AreEqual(2, b.Points(1));
            int n = 0;
            for (int c = 0; c < Flip.Cells; c++) if (b.Fits(c)) n++;
            Assert.AreEqual(4, n);
            Assert.IsTrue(b.Play(2 * 8 + 3)); // next to the other side's, across from one of ours
            Assert.AreEqual(4, b.Points(0)); Assert.AreEqual(1, b.Points(1));
            Assert.AreEqual(0, b.At(3 * 8 + 3));
            Assert.AreEqual(1, b.Turn);
        }

        [Test]
        public void ReversiIsRightTheSlowWayToo()
        {
            var dice = new System.Random(9);
            for (int game = 0; game < 60; game++)
            {
                var b = (Flip)New(Toy.Flip, game);
                while (!b.Over)
                {
                    int side = b.Turn;
                    var was = new int[Flip.Cells];
                    for (int c = 0; c < Flip.Cells; c++) was[c] = b.At(c);
                    for (int c = 0; c < Flip.Cells; c++) Assert.AreEqual(was[c] < 0 && Caught(was, side, c).Count > 0, b.Fits(c), $"at {c}");
                    int m = Any(b, dice);
                    var turned = Caught(was, side, m);
                    b.Play(m);
                    for (int c = 0; c < Flip.Cells; c++) Assert.AreEqual(c == m || turned.Contains(c) ? side : was[c], b.At(c));
                }
            }
        }

        static List<int> Caught(int[] at, int side, int cell)
        {
            var all = new List<int>();
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var run = new List<int>();
                    int x = cell % 8 + dx, y = cell / 8 + dy;
                    while ((dx != 0 || dy != 0) && x >= 0 && x < 8 && y >= 0 && y < 8 && at[y * 8 + x] == 1 - side) { run.Add(y * 8 + x); x += dx; y += dy; }
                    if (run.Count > 0 && x >= 0 && x < 8 && y >= 0 && y < 8 && at[y * 8 + x] == side) all.AddRange(run);
                }
            return all;
        }

        /// <summary>A board from the pieces on it: squares of 32, men and kings of each side.</summary>
        static Draughts Set(int turn, int[] men0, int[] men1, int[] kings0 = null, int[] kings1 = null)
        {
            var bytes = new byte[TableGame.Size];
            var at = new int[Draughts.Squares];
            foreach (int s in men0) at[s] = 1; foreach (int s in men1) at[s] = -1;
            foreach (int s in kings0 ?? new int[0]) at[s] = 2; foreach (int s in kings1 ?? new int[0]) at[s] = -2;
            for (int s = 0; s < Draughts.Squares; s++) bytes[s / 2] |= (byte)(at[s] + 2 << (s & 1) * 4);
            bytes[16] = (byte)(turn << 1);
            var b = new Draughts();
            b.Load(bytes);
            return b;
        }

        static int Square(int row, int column) => Draughts.Square(row * 8 + column);
        static int Move(Draughts b, int from, int to) => b.Aim(Draughts.Point(Draughts.Cell(to), Draughts.Cell(from)));

        [Test]
        public void CheckersBeginsAsItShould()
        {
            var b = (Draughts)New(Toy.Draughts);
            Assert.AreEqual(12, b.Left(0)); Assert.AreEqual(12, b.Left(1));
            int n = 0;
            for (int m = 0; m < b.Range; m++) if (b.Fits(m)) n++;
            Assert.AreEqual(7, n);
            for (int s = 0; s < 32; s++) { Assert.AreEqual(s, Draughts.Square(Draughts.Cell(s))); Assert.AreEqual(0, (Draughts.Cell(s) / 8 + Draughts.Cell(s) % 8) % 2); }
            Assert.AreEqual(-1, Draughts.Square(1), "a light one");
        }

        [Test]
        public void InCheckersYouHaveToJumpAndGoOnJumping()
        {
            // Over one, and from there over the next. Another man could have moved, but may not.
            var b = Set(0, new[] { Square(2, 2), Square(0, 6) }, new[] { Square(3, 3), Square(5, 5), Square(7, 1) });
            Assert.IsTrue(b.Must);
            Assert.IsFalse(b.Moves(Square(0, 6)));
            int m = Move(b, Square(2, 2), Square(4, 4));
            Assert.GreaterOrEqual(m, 0);
            Assert.IsTrue(b.Play(m));
            Assert.AreEqual(Square(3, 3), b.Taken); Assert.AreEqual(0, b.Turn, "and again"); Assert.AreEqual(Square(4, 4), b.Chain);
            Assert.IsTrue(b.Play(Move(b, Square(4, 4), Square(6, 6))));
            Assert.AreEqual(1, b.Turn); Assert.AreEqual(1, b.Left(1)); Assert.AreEqual(11, b.Points(0));
        }

        [Test]
        public void InCheckersAManBecomesAKingAndGoesBack()
        {
            var b = Set(0, new[] { Square(6, 2) }, new[] { Square(5, 7), Square(6, 0) });
            Assert.AreEqual(-1, Move(b, Square(6, 2), Square(5, 1)), "not backwards");
            Assert.IsTrue(b.Play(Move(b, Square(6, 2), Square(7, 3))));
            Assert.IsTrue(b.King(Square(7, 3)));
            Assert.IsTrue(b.Play(Move(b, Square(5, 7), Square(4, 6))));
            Assert.IsTrue(b.Play(Move(b, Square(7, 3), Square(6, 4))), "backwards");
        }

        [Test]
        public void InCheckersWhoeverCannotMoveHasLost()
        {
            var b = Set(1, new[] { Square(2, 0), Square(1, 1), Square(0, 2) }, new[] { Square(3, 1) });
            Assert.IsFalse(b.Over, "it can jump");
            b = Set(1, new[] { Square(0, 0), Square(0, 2) }, new[] { Square(1, 1) });
            Assert.IsTrue(b.Over); Assert.AreEqual(0, b.Winner);
            b = Set(0, new int[0], new[] { Square(6, 0) });
            Assert.IsTrue(b.Over); Assert.AreEqual(1, b.Winner);
        }

        [Test]
        public void PairsKeepsYourTurnForAPairAndShowsWhatIsNot()
        {
            var b = (Pairs)New(Toy.Pairs, 0, 77);
            var where = new Dictionary<int, List<int>>();
            for (int c = 0; c < Pairs.Cards; c++) { if (!where.ContainsKey(b.Rank(c))) where[b.Rank(c)] = new List<int>(); where[b.Rank(c)].Add(c); }
            Assert.AreEqual(12, where.Count);
            foreach (var two in where.Values) { Assert.AreEqual(2, two.Count); Assert.AreNotEqual(b.Black(two[0]), b.Black(two[1])); }
            Assert.IsTrue(b.Play(where[3][0]));
            Assert.IsFalse(b.Fits(where[3][0]), "the same one twice");
            Assert.AreEqual(0, b.Turn);
            Assert.IsTrue(b.Play(where[3][1]));
            Assert.AreEqual(1, b.Points(0)); Assert.AreEqual(0, b.Turn, "again");
            Assert.IsFalse(b.Fits(where[3][0]), "it's gone");
            b.Play(where[1][0]); b.Play(where[2][0]);
            Assert.AreEqual(1, b.Turn);
            Assert.AreEqual(where[1][0], b.One); Assert.AreEqual(where[2][0], b.Two);
            Assert.AreEqual(Pairs.Look, b.Pause);
            Assert.IsTrue(b.Play(where[2][0]), "one of those, now that they've been turned back");
            Assert.AreEqual(-1, b.Two);
            Assert.IsTrue(b.Play(where[2][1]));
            Assert.AreEqual(1, b.Points(1));
        }

        // ------------------------------------------------------------------ at the table

        /// <summary>seed: how the games are shuffled, so that a test goes the same way every time.</summary>
        static Party AtTheTable(Toy kind = Toy.Four, int seed = 5)
        {
            Assert.AreEqual(0, Floor.Seats[Red].Style); Assert.AreEqual(1, Floor.Seats[Yellow].Style);
            var p = new Party(seed);
            p.Guests[0].Resume(Red); p.Guests[1].Resume(Yellow);
            Run(p, 0.5f);
            if (kind != Toy.Four) { Assert.IsTrue(p.Table.Ask(p, p.Guests[0], kind)); Run(p, 0.6f); }
            Assert.AreEqual(kind, p.Table.Kind);
            return p;
        }

        static void Run(Party p, float seconds, bool ours = true)
        {
            for (float t = 0f; t < seconds; t += Frame60)
            {
                p.Share();
                foreach (var g in p.Guests) if (g.Here) g.Step(Frame60, Vector2.zero, p);
                p.Table.Step(p, ours, Frame60);
            }
        }

        static void Play(Party p, string columns)
        {
            foreach (char c in columns)
            {
                var g = p.Guests[p.Table.Who[p.Table.Board.Turn]];
                Assert.IsTrue(p.Table.May(p, g));
                Assert.IsTrue(p.Table.Play(p, g, c - '0'));
                Assert.IsFalse(p.Table.Play(p, g, c - '0'), "one at a time");
                Run(p, 0.5f);
            }
        }

        [Test]
        public void TwoWhoSitDownPlayAndTheLoserBeginsTheNext()
        {
            var p = AtTheTable();
            var t = p.Table;
            CollectionAssert.AreEqual(new[] { 0, 1 }, t.Who);
            Assert.IsTrue(t.On(p));
            CollectionAssert.AreEqual(new[] { -1, -1, -1, -1 }, p.Ports, "nobody gives them a controller");
            Assert.AreEqual(Doing.Seated, p.Guests[0].Now);
            Play(p, t.Board.First == 0 ? "0011223" : "00112233");
            Assert.AreEqual(t.Board.First == 0 ? 0 : 1, t.Board.Winner);
            int won = t.Board.Winner, game = t.Number;
            Assert.AreEqual(1, t.Wins[won]); Assert.AreEqual(0, t.Wins[1 - won]);
            Run(p, GameTable.Rest);
            Assert.IsTrue(t.Pouring);
            Run(p, GameTable.Tidy + 0.5f);
            Assert.IsFalse(t.Pouring);
            Assert.AreEqual(0, t.Board.Count);
            Assert.AreEqual(1 - won, t.Board.Turn);
            Assert.AreEqual(game + 1, t.Number);
            Assert.AreEqual(1, t.Wins[won], "once is once");
        }

        [Test]
        public void AGameWaitsForWhoeverGetsUpButNotForWhoeverGoesHome()
        {
            var p = AtTheTable();
            Play(p, "332");
            p.Guests[1].StandUp();
            Run(p, 2f);
            Assert.IsFalse(p.Table.On(p));
            Assert.IsFalse(p.Table.Play(p, p.Guests[p.Table.Board.Turn], 0), "nobody to play against");
            p.Guests[1].Go(Use.Seat, Yellow);
            Run(p, 4f);
            Assert.IsTrue(p.Table.On(p));
            Assert.AreEqual(3, p.Table.Board.Count, "on with it");

            p.Guests[1].StandUp();
            Run(p, 2f);
            p.Guests[2].Resume(Yellow);
            Run(p, 3f);
            Assert.AreEqual(0, p.Table.Board.Count, "somebody else gets a game of their own");
            CollectionAssert.AreEqual(new[] { 0, 2 }, p.Table.Who);
            Play(p, "4");
            p.Guests[2].Vanish();
            Run(p, 3f);
            Assert.AreEqual(0, p.Table.Board.Count);
            p.Guests[2].Arrive(); p.Guests[2].Resume(Yellow);
            Run(p, 1f);
            Assert.IsTrue(p.Table.On(p));
            Assert.AreEqual(0, p.Table.Board.Count, "an old disc doesn't count in a new game");
        }

        [Test]
        public void AnotherGameComesOffTheShelfUnlessTheyAreInTheMiddleOfOne()
        {
            var p = AtTheTable();
            var t = p.Table;
            p.Guests[2].Resume(4);
            Play(p, "33");
            Assert.IsFalse(t.Ask(p, p.Guests[2], Toy.Pairs), "somebody who only looks on");
            Assert.IsFalse(t.Ask(p, p.Guests[0], Toy.Pairs), "nor one of the two");
            p.Guests[2].Pick = t.Number * (GameTable.Picks / 256) + (int)Toy.Pairs + 1; p.Guests[2].PickFor = 9f; // whatever their machine says
            Run(p, 0.3f);
            Assert.AreEqual(Toy.Four, t.Kind); Assert.AreEqual(2, t.Board.Count);
            p.Guests[2].Pick = 0;

            p.Guests[1].StandUp();
            Run(p, 2f);
            Assert.IsFalse(t.Ask(p, p.Guests[1], Toy.Four), "it's there already");
            Assert.IsTrue(t.Ask(p, p.Guests[1], Toy.Draughts), "nobody plays just now");
            Run(p, 0.1f);
            Assert.AreEqual(Toy.Draughts, t.Kind); Assert.AreEqual(0, t.Board.Count);
            int game = t.Number;
            Run(p, 3f);
            Assert.AreEqual(game, t.Number, "once is once");
            p.Guests[1].Go(Use.Seat, Yellow);
            Run(p, 4f);
            Assert.IsTrue(t.On(p));
            Assert.IsTrue(t.Ask(p, p.Guests[0], Toy.Flip), "before the first move");
            Run(p, 0.6f);
            Assert.AreEqual(Toy.Flip, t.Kind); Assert.AreEqual(1, t.Board.Turn, "you pick, they begin");
            Assert.IsTrue(t.Play(p, p.Guests[1], Any(t.Board, new System.Random(1))));
            Assert.IsFalse(t.Ask(p, p.Guests[0], Toy.Pairs));
            t.Patient = true;
            Assert.IsTrue(t.Ask(p, p.Guests[0], Toy.Pairs), "a bot doesn't mind");
        }

        [Test]
        public void OnlineYourOwnMoveCountsAtOnceAndBothTablesEndUpTheSame([ValueSource(nameof(Turns))] Toy kind)
        {
            var dice = new System.Random(8);
            Party host = AtTheTable(kind, 5), guest = AtTheTable(kind, 6); // shuffled differently: the guest has to hear of the host's
            var late = new Queue<(int at, byte[] table, int put)>();
            var back = new Queue<(int at, int put, int pick)>();
            byte[] a = new byte[TableGame.Size], b = new byte[TableGame.Size];
            int games = 0, before = host.Table.Number, moves = 0, same = 0;
            for (int f = 0; f < 60 * 400 || games == 0 && f < 60 * 4000; f++) // a game of Pairs can take long
            {
                if (f % 2 == 0)
                {
                    var ms = new MemoryStream();
                    host.Table.Write(new BinaryWriter(ms));
                    Assert.AreEqual(GameTable.Size, ms.Length);
                    late.Enqueue((f + 5 + dice.Next(6), ms.ToArray(), host.Guests[0].Put));
                    back.Enqueue((f + 5 + dice.Next(6), guest.Guests[1].Put, guest.Guests[1].Pick));
                }
                while (late.Count > 0 && late.Peek().at <= f) { var m = late.Dequeue(); guest.Table.Read(new BinaryReader(new MemoryStream(m.table))); guest.Guests[0].Put = m.put; }
                while (back.Count > 0 && back.Peek().at <= f) { var m = back.Dequeue(); host.Guests[1].Put = m.put; host.Guests[1].Pick = m.pick; host.Guests[1].PickFor = 1f; }
                Run(host, Frame60 * 0.5f); Run(guest, Frame60 * 0.5f, false);
                if (dice.Next(4) == 0) host.Table.Play(host, host.Guests[0], Any(host.Table.Board, dice));
                if (dice.Next(4) == 0 && guest.Table.May(guest, guest.Guests[1]))
                {
                    int n = guest.Table.Board.Count;
                    Assert.IsTrue(guest.Table.Play(guest, guest.Guests[1], Any(guest.Table.Board, dice)));
                    Assert.AreEqual(n + 1, guest.Table.Board.Count, "at once");
                    moves++;
                }
                if (host.Table.Number == guest.Table.Number)
                {
                    int apart = (host.Table.Board.Count & 255) - (guest.Table.Board.Count & 255);
                    Assert.LessOrEqual(Mathf.Min(Mathf.Abs(apart), 256 - Mathf.Abs(apart)), 1);
                    if (apart == 0 && !host.Table.Pouring && f > 12)
                    {
                        Array.Clear(a, 0, a.Length); Array.Clear(b, 0, b.Length);
                        host.Table.Board.Save(a); guest.Table.Board.Save(b);
                        if (guest.Table.Kind == host.Table.Kind) { CollectionAssert.AreEqual(a, b, $"frame {f}"); same++; }
                    }
                }
                if (host.Table.Number != before) { before = host.Table.Number; games++; }
            }
            Assert.Greater(games, 0); Assert.Greater(moves, 60); Assert.Greater(same, 12000);

            // And another game from a visitor, who has heard which one it is now.
            var last = new MemoryStream();
            host.Table.Write(new BinaryWriter(last));
            guest.Table.Read(new BinaryReader(new MemoryStream(last.ToArray())));
            guest.Table.Patient = host.Table.Patient = true;
            var other = kind == Toy.Pairs ? Toy.Four : Toy.Pairs;
            Assert.IsTrue(guest.Table.Ask(guest, guest.Guests[1], other));
            host.Guests[1].Pick = guest.Guests[1].Pick; host.Guests[1].PickFor = 1f;
            Run(host, 0.1f);
            Assert.AreEqual(other, host.Table.Kind);
        }

        [Test]
        public void EveryMoveFitsIntoAFloat()
        {
            Assert.AreEqual(GameTable.Tokens, (int)(float)GameTable.Tokens); Assert.AreEqual(GameTable.Tokens - 1, (int)(float)(GameTable.Tokens - 1));
            Assert.LessOrEqual(GameTable.Tokens, 1 << 24);
        }

        [Test]
        public void NonsenseFromTheLineDoesNoHarm()
        {
            var dice = new System.Random(2);
            var p = AtTheTable();
            var hands = new[] { new TableHand(), new TableHand() };
            var lies = new Lie[CardGame.Cards];
            var junk = new byte[GameTable.Size];
            for (int i = 0; i < 6000; i++)
            {
                dice.NextBytes(junk);
                if (i % 3 == 0) { junk[1] = 0; junk[2] = 1; junk[5] = (byte)((junk[5] & 1) | i / 3 % Toys.Length << 1); }
                p.Table.Read(new BinaryReader(new MemoryStream(junk)));
                p.Guests[1].Put = dice.Next(3) == 0 ? ((junk[0] & 63) * 64 + (p.Table.Board.Moved(1) & 63)) * TableGame.Choices + dice.Next(p.Table.Board.Range) + 1 : dice.Next();
                p.Guests[0].Put = -dice.Next();
                p.Guests[1].Pick = dice.Next(); p.Guests[1].Hover = dice.Next(p.Table.Board.Far + 1);
                Run(p, Frame60 * 1.5f, i % 2 == 0);
                for (int side = 0; side < 2; side++) hands[side].Step(p.Table, p, side, Frame60);
                var board = p.Table.Board;
                Assert.IsTrue(board.Over || board.Turnless || Any(board, dice) >= 0, "nothing left to do, and it isn't over");
                if (board is CardGame cards) { cards.Arrange((float)dice.NextDouble() * 5f, lies); for (int side = 0; side < 2; side++) cards.Settle(side, p.Guests[1].Hover, false); }
                if (!board.Over) board.Play(board.Think(dice.Next(3) / 2, dice));
            }
        }

        // ------------------------------------------------------------------ a computer-controlled one

        static int Match(Toy kind, int red, int yellow, int seed)
        {
            var bots = new[] { new TableBot(seed), new TableBot(seed + 100) };
            var skill = new[] { red, yellow };
            var p = AtTheTable(kind, seed);
            for (int f = 0; f < 60 * 900 && !p.Table.Board.Over; f++)
            {
                for (int s = 0; s < 2; s++) { bots[s].Step(p.Table, p, p.Guests[s], skill[s], Frame60); Assert.IsTrue(p.Guests[s].Hover >= 0 && p.Guests[s].Hover <= p.Table.Board.Far); }
                Run(p, Frame60 * 0.5f);
            }
            Assert.IsTrue(p.Table.Board.Over, "they get to an end");
            return p.Table.Board.Winner;
        }

        [Test]
        public void ABetterBotWinsMoreOften([Values(Toy.Four, Toy.Flip, Toy.Chess, Toy.FastChess, Toy.Draughts, Toy.FastDraughts, Toy.Pairs, Toy.Tower)] Toy kind) // for the rest it takes more games to see it: CardTests.cs
        {
            int hard = 0, easy = 0;
            for (int i = 0; i < 12; i++)
            {
                bool swap = i % 2 == 1;
                int w = Match(kind, swap ? 0 : 2, swap ? 2 : 0, i);
                if (w == (swap ? 1 : 0)) hard++; else if (w >= 0) easy++;
            }
            Assert.Greater(hard, 7, $"hard {hard}, easy {easy}");
        }

        [Test]
        public void ABotDoesNotKeepThePictureWaiting([Values] Toy kind)
        {
            // The other tests take the processor away from it now and then. That only ever makes a move slower, and the games go the same every time:
            // so if it's too slow, they're played again, and for each move the quickest time counts. A bot that really is too slow is so every time.
            var quickest = new List<double>();
            var clock = new System.Diagnostics.Stopwatch();
            for (int round = 0; round < 5 && (round == 0 || quickest.Average() >= 25.0); round++)
            {
                var dice = new System.Random(5);
                int n = 0;
                for (int game = 0; game < 4; game++)
                    for (var b = New(kind, game, game); !b.Over; n++)
                    {
                        clock.Restart();
                        int m = b.Think(2, dice);
                        double took = clock.Elapsed.TotalMilliseconds;
                        if (round == 0) quickest.Add(took); else quickest[n] = System.Math.Min(quickest[n], took);
                        b.Play(dice.Next(3) == 0 ? Any(b, dice) : m);
                        if (b.Turnless) for (int f = 0; f < 60; f++) b.Tick(Frame60, true);
                    }
                Assert.AreEqual(quickest.Count, n, "the same games");
            }
            Assert.Less(quickest.Average(), 25.0, "milliseconds a move");
        }

        [Test]
        public void ABotComesToTheTableWhenYouSitThere()
        {
            foreach (int mine in new[] { Red, Yellow })
            {
                var p = new Party();
                p.Guests[0].Resume(mine);
                p.Guests[1].Arrive();
                for (float t = 0f; t < 14f; t += Frame60) { p.Lead(p.Guests[1]); Run(p, Frame60 * 0.5f); p.StepDoor(Frame60); }
                Assert.AreEqual(1 - p.Guests[0].Side, p.Guests[1].Side, $"it's at {p.Guests[1].At}, {p.Guests[1].Now}");
                Assert.IsTrue(p.Table.On(p));
                p.Guests[0].Resume(0);
                for (float t = 0f; t < 10f; t += Frame60) { p.Lead(p.Guests[1]); Run(p, Frame60 * 0.5f); }
                Assert.IsTrue(p.Guests[1].Linked, "and back to the TV with you");
            }
        }

        // ------------------------------------------------------------------ the nook

        [Test]
        public void YouGetToTheShelfAndBackFromEverywhere()
        {
            Spot shelf = default;
            foreach (var s in Floor.Spots) if (s.What == Use.Shelf) shelf = s;
            var from = new[] { Floor.Mat, new Vector2(2.1f, 1.5f), new Vector2(-1.5f, -1.9f), new Vector2(1.9f, -0.9f), new Vector2(-4.2f, -2f), Floor.Seats[Red].From, Floor.Seats[Yellow].From, new Vector2(-0.2f, -3.1f), new Vector2(2.2f, -3.4f), new Vector2(3.7f, -2.9f), new Vector2(3.0f, -2.2f) };
            foreach (var start in from)
            {
                var p = new Party();
                var g = p.Guests[0];
                g.Resume(0); g.Seat = -1; g.Set(Doing.Free); g.At = Floor.Clear(start);
                g.Go(Use.Shelf);
                for (float t = 0f; t < 8f && g.Now == Doing.Walking; t += Frame60) Run(p, Frame60 * 0.5f);
                Assert.Less((g.At - shelf.From).magnitude, 0.13f, $"from {start}");
                Assert.AreEqual(Use.Shelf, g.Near(p, out _));
                for (int seat = 0; seat < Floor.Seats.Length; seat++)
                {
                    g.Seat = -1; g.At = shelf.From; g.Go(Use.Seat, seat);
                    Run(p, 10f);
                    Assert.AreEqual(seat, g.Seat); Assert.IsTrue(g.Now >= Doing.Seated && g.Now < Doing.Packing, $"seat {seat} from the shelf: {g.Now} at {g.At}");
                }
            }
        }

        [Test]
        public void NobodyWalksThroughTheNooksWallsOrTheKitchens()
        {
            var dice = new System.Random(4);
            for (int i = 0; i < 20000; i++)
            {
                var p = new Vector2((float)dice.NextDouble() * 15.3f - 10.6f, 2.4f - (float)dice.NextDouble() * 9.4f);
                var q = Floor.Clear(p);
                const float b = Floor.Body - 1e-3f;
                bool Within(float x0, float x1, float z0, float z1) => q.x > x0 + b && q.x < x1 - b && q.y > z0 + b && q.y < z1 - b;
                bool room = Within(-Floor.Wide, Floor.RightWall, -Floor.Deep, Floor.Deep) || Within(Floor.KitchenRight - 1f, -Floor.Wide + 1f, Floor.WayNear, Floor.WayFar) || Within(Floor.RightWall - 1f, Floor.YardLeft + 1f, Floor.YardZ - Floor.YardWide / 2f, Floor.YardZ), nook = q.x > Floor.NookLeft + Floor.Body - 1e-3f && q.x < Floor.NookRight - Floor.Body + 1e-3f && q.y > -Floor.Deep - Floor.NookDeep + Floor.Body - 1e-3f;
                bool kitchen = Within(Floor.KitchenLeft, Floor.KitchenRight, Floor.KitchenNear, Floor.KitchenFar);
                bool garage = Within(Floor.GarageLeft, Floor.GarageRight, Floor.GarageNear, Floor.GarageFar) || Within(Floor.GarageRight - 1f, Floor.KitchenLeft + 1f, Floor.GarageWayNear, Floor.GarageWayFar);
                bool hall = Within(Floor.HallLeft, Floor.HallRight, Floor.HallEnd, -Floor.Deep + 1f), bedroom = Within(Floor.BedLeft, Floor.BedRight, Floor.BedNear, Floor.BedFar) || Within(Floor.BedRight - 1f, Floor.HallLeft + 1f, Floor.BedWayNear, Floor.BedWayFar);
                bool stairs = Within(Floor.StairsLeft, Floor.StairsRight, Floor.StairsNear, Floor.StairsFar) || Within(Floor.StairsLeft, Floor.StairsFoot, Floor.StairsNear, -Floor.Deep + 1f) || Within(Floor.CellarDoorLeft, Floor.CellarDoorRight, Floor.StairsNear, -Floor.Deep + 1f);
                Assert.IsTrue(room || nook || kitchen || garage || hall || bedroom || stairs, $"{p} ends up at {q}");
            }
            // Straight at the wall on either side of it, nobody gets in; through the middle they do.
            foreach (var (x, inside) in new[] { (-0.62f, false), (2.0f, false), (3.0f, false), (3.7f, false), (4.2f, false), (0.67f, true), (-0.2f, true), (1.7f, true), (-1.6f, true), (-1.4f, true), (-1.1f, true), (-0.75f, false), (-2.1f, false), (-2.6f, false) })
            {
                var at = new Vector2(x, -2.1f);
                for (int i = 0; i < 60; i++) at = Floor.Clear(at + Vector2.down * 0.02f);
                Assert.AreEqual(inside, at.y < -Floor.Deep, $"{x} ends up at {at}");
            }
            // The same with the kitchen: in by the doorway, not over the bar.
            foreach (var (z, inside) in new[] { (0.99f, true), (0.80f, true), (1.20f, true), (0.40f, false), (-0.9f, false), (-2.3f, false), (1.8f, false) })
            {
                var at = Floor.Clear(new Vector2(-2.7f, z));
                for (int i = 0; i < 60; i++) at = Floor.Clear(at + Vector2.left * 0.02f);
                Assert.AreEqual(inside, Floor.InKitchen(at), $"{z} ends up at {at}");
            }
        }

        // ------------------------------------------------------------------ hands

        [Test]
        public void TheirHandsGetEverywhere([Values] Toy kind)
        {
            var p = AtTheTable(kind);
            var hands = new[] { new TableHand(), new TableHand() };
            var pose = new Stance();
            var dice = new System.Random(6);
            float top = Floor.Hole(0, Four.Tall).y;
            for (int turns = 0; turns < 60; turns++)
            {
                var board = p.Table.Board;
                int side = board.Turnless ? turns & 1 : board.Turn, move = Any(board, dice, side);
                if (board.Over || p.Table.Pouring) { Run(p, 1f); continue; }
                var g = p.Guests[side];
                g.Hover = board.Hint(move, 0.5f, dice);
                for (int f = 0; f < 110; f++)
                {
                    if (f == 45) g.Hover = board.Hint(move, 0f, dice);
                    Run(p, Frame60 * 0.5f);
                    for (int s = 0; s < 2; s++)
                    {
                        hands[s].Step(p.Table, p, s, Frame60);
                        Vector3 at = hands[s].At;
                        if (kind == Toy.Four && hands[s].Holding) Assert.IsTrue(at.y - Floor.DiscRound > top - 0.006f || Mathf.Abs(at.x - Floor.Hole(0, 0).x) > 0.03f, $"through the rack at {at}, frame {f}");
                        if (hands[s].Lift > 0f) Assert.Greater(at.y, Floor.TableTop - 0.001f, "through the table");
                        pose.Lift = hands[s].Lift; pose.Disc = TableHand.Own(s, at); pose.Low = kind != Toy.Four && kind != Toy.Tower;
                        pose.Take(p.Guests[s], turns + f * Frame60, 0f, at);
                        Vector3 end = pose.At[(int)Limb.ForeR] + pose.Turn[(int)Limb.ForeR] * new Vector3(0f, -Frame.Fore * pose.LongR, 0f);
                        Assert.Less((end - pose.At[(int)Limb.HandR]).magnitude, 0.004f, "the hand came off");
                        if (hands[s].Lift >= 1f) Assert.Less((pose.At[(int)Limb.HandR] - pose.Disc).magnitude, 0.115f, $"it can't reach {pose.Disc}");
                        Assert.Less(pose.LongR, 1.3f, $"a very long arm, for {pose.Disc}");
                    }
                }
                Assert.Less((hands[side].At - TableHand.Target(board, kind, side, g.Hover)).magnitude, 0.006f);
                while (p.Table.Clock <= board.Pause) Run(p, 0.1f);
                Assert.IsTrue(p.Table.Play(p, g, move) || board.Turnless && board.Over);
                if (board.Turnless) Run(p, 0.8f);
            }
        }

        [Test]
        public void EverythingFitsOnTheTable()
        {
            var table = Floor.Thing("GameTable");
            void Fits(Vector3 at, float x, float z, string what)
            {
                Assert.Less(Mathf.Abs(at.x - table.At.x) + x, table.Half.x, what); Assert.Less(Mathf.Abs(at.z - table.At.y) + z, table.Half.y, what);
            }
            foreach (var kind in new[] { Toy.Four, Toy.Flip })
                for (int side = 0; side < 2; side++)
                    for (int n = 0; n < (kind == Toy.Four ? 21 : 30); n++)
                    {
                        var at = Floor.Pile(kind, side, n);
                        Fits(at, Floor.DiscRound, Floor.DiscRound, $"{kind} {n}");
                        Assert.Greater(Mathf.Abs(at.x - table.At.x), kind == Toy.Four ? 0.1f : 4f * Floor.FlipStep + Floor.FlipRound + 0.008f, "in the way");
                        Assert.Greater(TableHand.Own(side, at).x, 0.05f, "by their right hand"); Assert.Greater(TableHand.Own(side, at).z, 0.12f);
                    }
            for (int c = 0; c < Four.Wide; c++) Assert.Less(Mathf.Abs(Floor.Hole(c, 0).z - table.At.y) + Floor.RackStep / 2f, table.Half.y);
            Assert.Greater(Floor.RackStep, Floor.DiscRound * 2f); Assert.Greater(Floor.FlipStep, Floor.FlipRound * 2f); Assert.Greater(Floor.ManStep, Floor.ManRound * 2f);
            for (int side = 0; side < 2; side++)
            {
                for (int n = 0; n < Draughts.Men; n++)
                {
                    var at = Floor.Won(Toy.Draughts, side, n);
                    Fits(at, Floor.ManRound, Floor.ManRound, $"man {n}");
                    Assert.Greater(Mathf.Abs(at.x - table.At.x), 4f * Floor.ManStep + Floor.ManRound + 0.008f, "on the board");
                    Assert.Less(TableHand.Own(side, at).x, -0.05f, "by their left hand");
                }
                for (int n = 0; n < 15; n++)
                {
                    var at = Floor.Won(Toy.Chess, side, n);
                    Fits(at, Floor.ChessRound, Floor.ChessRound, $"chessman {n}");
                    Assert.Greater(Mathf.Abs(at.x - table.At.x), 4f * Floor.ManStep + Floor.ChessRound + 0.008f, "on the board");
                    Assert.Less(TableHand.Own(side, at).x, -0.05f, "by their left hand");
                    for (int i = 0; i < n; i++) Assert.Greater((at - Floor.Won(Toy.Chess, side, i)).magnitude, Floor.ChessRound * 2f);
                }
                for (int n = 0; n < Pairs.Cards; n++)
                {
                    var at = Floor.Won(Toy.Pairs, side, n);
                    Fits(at, Floor.CardLong / 2f, Floor.CardWide / 2f, $"card {n}");
                    Assert.Greater(Mathf.Abs(at.x - table.At.x) - Floor.CardLong / 2f, 2f * (Floor.CardLong + Floor.CardGap) - 0.001f, "among the others");
                }
            }
            for (int c = 0; c < Pairs.Cards; c++) Fits(Floor.Place(Toy.Pairs, c), Floor.CardLong / 2f, Floor.CardWide / 2f, $"card {c}");
        }

        [Test]
        public void TheBlenderLayoutIsUpToDate()
        {
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Art", "Den", "layout.json");
            Assert.AreEqual(Floor.Json().Replace("\r", ""), File.ReadAllText(path).Replace("\r", ""), "Tools / 1v1 Arena / Write Den Layout For Blender, then build the room again (see Art/Den/README.md)");
        }
    }
}
