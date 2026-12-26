using System;
using System.Collections.Generic;
using System.IO;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>Chess, and chess and checkers without turns.</summary>
    public class MenTests
    {
        const float Frame60 = 1f / 60f;

        /// <summary>A square by its name. White is side 0 here, whose own row is the first, and column 0 is on their right: the h-file.</summary>
        static int At(string name) => (name[1] - '1') * 8 + 7 - (name[0] - 'a');
        static int Move(string name) => At(name.Substring(0, 2)) * 64 + At(name.Substring(2, 2));

        static byte[] Bytes(TableGame b) { var all = new byte[TableGame.Size]; b.Save(all); return all; }

        /// <summary>A position as chess players write it down.</summary>
        static Chess Set(string fen)
        {
            var part = fen.Split(' ');
            var bytes = new byte[TableGame.Size];
            for (int i = 0; i < 32; i++) bytes[i] = 0x66;
            int row = 7, file = 0;
            foreach (char c in part[0])
            {
                if (c == '/') { row--; file = 0; continue; }
                if (char.IsDigit(c)) { file += c - '0'; continue; }
                int what = "pnbrqk".IndexOf(char.ToLower(c)) + 1, cell = row * 8 + 7 - file++;
                bytes[cell / 2] = (byte)(bytes[cell / 2] & ~(15 << (cell & 1) * 4) | 6 + (char.IsUpper(c) ? what : -what) << (cell & 1) * 4);
            }
            int rights = 0;
            foreach (char c in part[2]) if (c != '-') rights |= 1 << "KQkq".IndexOf(c);
            bytes[32] = (byte)((part[1] == "b" ? 2 : 0) | rights << 2);
            bytes[35] = (byte)(part[3] == "-" ? 0 : At(part[3]) + 1);
            var b = new Chess();
            b.Load(bytes);
            return b;
        }

        static long Count(Chess b, int depth)
        {
            long n = 0;
            var from = Bytes(b);
            var next = depth > 1 ? new Chess() : null;
            for (int m = 0; m < b.Range; m++)
            {
                if (!b.Fits(m)) continue;
                if (depth == 1) { n++; continue; }
                next.Load(from);
                Assert.IsTrue(next.Play(m));
                n += Count(next, depth - 1);
            }
            return n;
        }

        // How many ways there are to go on, so many moves ahead: everybody who writes a chess program compares these.
        [TestCase("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq -", 4, 197281)]
        [TestCase("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq -", 3, 97862)]
        [TestCase("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - -", 4, 43238)]
        [TestCase("r4rk1/1pp1qppp/p1np1n2/2b1p1B1/2B1P1b1/P1NP1N2/1PP1QPPP/R4RK1 w - -", 3, 89890)]
        public void ChessKnowsEveryMove(string fen, int depth, long ways) => Assert.AreEqual(ways, Count(Set(fen), depth));

        [Test]
        public void TheBoardLiesTheRightWay()
        {
            for (int first = 0; first < 2; first++)
            {
                var b = (Chess)TableTests.New(Toy.Chess, first);
                Assert.AreEqual(first, b.Turn, "white begins");
                int n = 0;
                for (int m = 0; m < b.Range; m++) if (b.Fits(m)) n++;
                Assert.AreEqual(20, n);
                // Each queen on her own colour. The square on everybody's right is a light one: that's 0 and 63.
                for (int c = 0; c < 64; c++)
                    if (b.Whose(c) >= 0 && b.Kind(c) == PieceKind.Queen) Assert.AreEqual(b.Whose(c) == first, (c / 8 + c % 8) % 2 == 0, $"the queen of side {b.Whose(c)}");
                var fast = (Fast)TableTests.New(Toy.FastChess, first);
                for (int c = 0; c < 64; c++) { Assert.AreEqual(b.Whose(c), fast.Whose(c)); if (b.Whose(c) >= 0) Assert.AreEqual(b.Kind(c), fast.Kind(c)); }
                Assert.IsTrue(b.Moves(first, b.Start(first)) && fast.Moves(1 - first, fast.Start(1 - first)), "their hand is over a pawn");
            }
        }

        [Test]
        public void MateEndsItAndStalemateDoesNotWin()
        {
            var b = (Chess)TableTests.New(Toy.Chess);
            foreach (string m in new[] { "f2f3", "e7e5", "g2g4", "d8h4" }) { Assert.IsFalse(b.Over); Assert.IsTrue(b.Play(Move(m)), m); }
            Assert.IsTrue(b.Check); Assert.IsTrue(b.Over); Assert.AreEqual(1, b.Winner);
            b = Set("7k/5Q2/8/6K1/8/8/8/8 b - -");
            Assert.IsFalse(b.Check); Assert.IsTrue(b.Over && b.Stale); Assert.AreEqual(-1, b.Winner);
            b = Set("7k/8/8/6K1/8/8/8/5N2 w - -");
            Assert.IsTrue(b.Over && b.Bare); Assert.AreEqual(-1, b.Winner);
            Assert.IsFalse(Set("7k/8/8/6K1/8/8/8/5R2 w - -").Over);
        }

        [Test]
        public void KingsCastlePawnsPassAndBecomeQueens()
        {
            var b = Set("r3k2r/8/8/8/8/8/8/R3K2R w KQkq -");
            Assert.IsTrue(b.Play(Move("e1g1")));
            Assert.AreEqual(PieceKind.Rook, b.Kind(At("f1"))); Assert.AreEqual(-1, b.Whose(At("h1")));
            Assert.IsFalse(b.Fits(Move("e8g8")), "through where the rook looks"); Assert.IsTrue(b.Play(Move("e8c8")));
            Assert.AreEqual(PieceKind.Rook, b.Kind(At("d8")));
            b = Set("4k3/8/8/8/4p3/8/3P4/4K3 w - -");
            Assert.IsTrue(b.Play(Move("d2d4")) && b.Play(Move("e4d3")), "in passing");
            Assert.AreEqual(-1, b.Whose(At("d4"))); Assert.AreEqual(38, b.Points(0)); Assert.AreEqual(39, b.Points(1));
            b = Set("7k/3P4/8/8/8/8/8/4K3 w - -");
            Assert.IsTrue(b.Play(Move("d7d8")));
            Assert.AreEqual(PieceKind.Queen, b.Kind(At("d8"))); Assert.IsTrue(b.Check);
        }

        [Test]
        public void ABotSeesWhatIsInFrontOfIt()
        {
            for (int i = 0; i < 10; i++)
            {
                var dice = new System.Random(i);
                Assert.AreEqual(Move("a1a8"), Set("6k1/5ppp/8/8/8/8/8/R5K1 w - -").Think(1 + i % 2, dice), "mate in one");
                Assert.AreEqual(Move("e4d5"), Set("4k3/8/8/3q4/4P3/8/8/4K3 w - -").Think(i % 3, dice), "a queen for nothing");
                Assert.AreNotEqual(Move("d1d5"), Set("3rk3/2p1p3/4p3/3p4/8/8/8/3QK3 w - -").Think(1 + i % 2, dice), "a queen for a pawn");
            }
        }

        [Test]
        public void ABotGetsAKingToTheEdge()
        {
            // Against somebody who does anything at all it has to come to an end.
            int won = 0;
            for (int i = 0; i < 8; i++)
            {
                var dice = new System.Random(i);
                var b = Set("8/8/8/3k4/8/8/8/QR2K3 w - -");
                while (!b.Over) b.Play(b.Turn == 0 ? b.Think(2, dice) : TableTests.Any(b, dice, 1));
                if (b.Winner == 0) won++;
            }
            Assert.GreaterOrEqual(won, 7);
        }

        // ------------------------------------------------------------------ without turns

        static Fast New(bool chess, int first = 0) => (Fast)TableTests.New(chess ? Toy.FastChess : Toy.FastDraughts, first);
        static void Run(Fast b, float seconds) { for (float t = 0f; t < seconds; t += Frame60) b.Tick(Frame60, true); }

        [Test]
        public void BothMoveAtOnceButOnePieceAtATime()
        {
            var b = New(true);
            Assert.IsTrue(b.Play(0, Move("e2e4"))); Assert.IsTrue(b.Play(1, Move("e7e5")));
            Assert.IsFalse(b.Fits(0, Move("d2d4")), "one at a time");
            Assert.AreEqual(-1, b.Whose(At("e2"))); Assert.AreEqual(-1, b.Whose(At("e4")), "it isn't there yet");
            Run(b, 0.5f);
            Assert.AreEqual(0, b.Whose(At("e4"))); Assert.AreEqual(1, b.Whose(At("e5")));
            Assert.IsTrue(b.Play(0, Move("d2d4"))); Run(b, 0.5f);
            Assert.AreEqual(2, b.Moved(0)); Assert.AreEqual(1, b.Moved(1)); Assert.AreEqual(6, b.Count & 255, "off and on again");
        }

        [Test]
        public void WhoeverHasLeftInTimeHasDodged()
        {
            foreach (bool dodges in new[] { false, true })
            {
                var b = New(true);
                foreach (var (side, move) in new[] { (0, "e2e4"), (1, "d7d5") }) { Assert.IsTrue(b.Play(side, Move(move))); Run(b, 0.6f); }
                Assert.IsTrue(b.Play(0, Move("e4d5")));
                Run(b, 0.1f);
                if (dodges) Assert.IsTrue(b.Play(1, Move("d5d4")));
                Run(b, 0.6f);
                Assert.AreEqual(dodges ? 0 : 1, b.Points(0)); Assert.AreEqual(0, b.Whose(At("d5")));
            }
        }

        [Test]
        public void WhoeverTakesTheKingHasWon()
        {
            var b = New(true);
            foreach (string m in new[] { "e2e4", "d1h5", "h5f7" }) { Assert.IsFalse(b.Danger(1)); Assert.IsTrue(b.Play(0, Move(m)), m); Run(b, 0.8f); }
            Assert.IsTrue(b.Danger(1)); Assert.IsFalse(b.Over);
            Assert.IsTrue(b.Play(0, Move("f7e8"))); Run(b, 0.5f);
            Assert.IsTrue(b.Over); Assert.AreEqual(0, b.Winner); Assert.IsFalse(b.Timed);
        }

        [Test]
        public void TheClockStartsWithTheFirstMoveAndTheBiggerArmyWins([Values] bool chess)
        {
            var b = New(chess);
            Run(b, 10f);
            Assert.AreEqual(b.Whole, b.Left);
            var dice = new System.Random(4);
            b.Play(0, TableTests.Any(b, dice, 0));
            Run(b, b.Whole - 1f);
            Assert.IsFalse(b.Over);
            Run(b, 1.1f);
            Assert.IsTrue(b.Over && b.Timed); Assert.AreEqual(-1, b.Winner, "nobody has taken anything");
            if (!chess) return;
            b = New(true);
            foreach (string m in new[] { "e2e4", "d1h5", "h5h7" }) { b.Play(0, Move(m)); Run(b, 0.8f); }
            Run(b, b.Whole);
            Assert.IsTrue(b.Timed); Assert.AreEqual(0, b.Winner);
        }

        [Test]
        public void EveryFastGameEndsAndFitsIntoItsBytes([Values] bool chess)
        {
            var dice = new System.Random(3);
            int[] won = new int[3];
            var copy = New(chess);
            for (int game = 0; game < 40; game++)
            {
                var b = New(chess, game);
                float time = 0f;
                for (int n = 0; !b.Over; n++)
                {
                    int side = dice.Next(2), m = TableTests.Any(b, dice, side);
                    if (m >= 0) Assert.IsTrue(b.Play(side, m));
                    for (int f = dice.Next(12); f >= 0; f--) { b.Tick(Frame60, true); time += Frame60; }
                    var bytes = Bytes(b);
                    copy.Load(bytes);
                    CollectionAssert.AreEqual(bytes, Bytes(copy));
                    Assert.AreEqual(b.Over, copy.Over); Assert.AreEqual(b.Winner, copy.Winner); Assert.AreEqual(b.Timed, copy.Timed);
                    if (n % 7 > 0) continue;
                    for (int s = 0; s < 2; s++) { Assert.AreEqual(b.Points(s), copy.Points(s)); for (int k = 0; k < b.Range; k++) if (b.Fits(s, k) != copy.Fits(s, k)) Assert.Fail($"move {k} of a copy"); }
                }
                Assert.Less(time, b.Whole + 2f);
                for (int k = 0; k < b.Range; k++) Assert.IsFalse(b.Fits(k), "it's over");
                won[b.Winner + 1]++;
            }
            Assert.Greater(won[1], 5); Assert.Greater(won[2], 5);
        }

        static Party AtTheTable(Toy kind, int seed)
        {
            var p = new Party(seed);
            p.Guests[0].Resume(11); p.Guests[1].Resume(12);
            Run(p, 0.5f, true);
            Assert.IsTrue(p.Table.Ask(p, p.Guests[0], kind));
            Run(p, 0.6f, true);
            return p;
        }

        static void Run(Party p, float seconds, bool ours)
        {
            for (float t = 0f; t < seconds; t += Frame60)
            {
                p.Share();
                foreach (var g in p.Guests) if (g.Here) g.Step(Frame60, Vector2.zero, p);
                p.Table.Step(p, ours, Frame60);
            }
        }

        [Test]
        public void OnlineAVisitorsPieceGoesOffAtOnceAndGoesOnSmoothly([Values(Toy.FastChess, Toy.FastDraughts)] Toy kind)
        {
            var dice = new System.Random(8);
            Party host = AtTheTable(kind, 5), guest = AtTheTable(kind, 6);
            var late = new Queue<(int at, byte[] table, int put)>();
            var back = new Queue<(int at, int put)>();
            int moves = 0, refused = 0, games = 0, before = host.Table.Number, same = 0;
            float went = 0f; int flies = -1;
            for (int f = 0; f < 60 * 420; f++)
            {
                bool quiet = f % 900 > 780; // now and then nobody does anything, and then both see the same
                if (f % 2 == 0)
                {
                    var ms = new MemoryStream();
                    host.Table.Write(new BinaryWriter(ms));
                    late.Enqueue((f + 5 + dice.Next(6), ms.ToArray(), host.Guests[0].Put));
                    back.Enqueue((f + 5 + dice.Next(6), guest.Guests[1].Put));
                }
                while (late.Count > 0 && late.Peek().at <= f) { var m = late.Dequeue(); guest.Table.Read(new BinaryReader(new MemoryStream(m.table))); guest.Guests[0].Put = m.put; }
                while (back.Count > 0 && back.Peek().at <= f) host.Guests[1].Put = back.Dequeue().put;
                Run(host, Frame60 * 0.5f, true); Run(guest, Frame60 * 0.5f, false);
                var ours = (Fast)guest.Table.Board;
                var flight = ours.Flying(1);
                if (flies >= 0)
                {
                    int now = flight == null ? -1 : flight.From * 64 + flight.Move.To;
                    if (now == flies) { Assert.GreaterOrEqual(flight.Time, went - 0.005f, "it jumps back"); went = flight.Time; }
                    else { if (went < 0.3f && !ours.Over) refused++; flies = -1; }
                }
                if (!quiet && dice.Next(10) == 0) host.Table.Play(host, host.Guests[0], TableTests.Any(host.Table.Board, dice, 0));
                if (!quiet && dice.Next(10) == 0 && TableTests.Any(ours, dice, 1) is int go && go >= 0 && guest.Table.Play(guest, guest.Guests[1], go))
                {
                    moves++;
                    flight = ours.Flying(1);
                    Assert.IsNotNull(flight, "at once");
                    flies = go; went = flight.Time;
                }
                if (f % 900 == 899 && host.Table.Number == guest.Table.Number && !host.Table.Pouring)
                {
                    byte[] a = Bytes(host.Table.Board), b = Bytes(ours);
                    a[47] = a[48] = b[47] = b[48] = 0; // the clock is a little behind
                    if (!((Fast)host.Table.Board).Over) { CollectionAssert.AreEqual(a, b); same++; }
                }
                if (host.Table.Number != before) { before = host.Table.Number; games++; }
            }
            Assert.Greater(moves, 200); Assert.Greater(games, 0); Assert.Greater(same, 5);
            Assert.Less(refused, moves / 8, $"of {moves}");
        }

        [Test]
        public void AVisitorsMoveThatCameTooLateIsForgotten()
        {
            var p = AtTheTable(Toy.FastChess, 5);
            var b = (Fast)p.Table.Board;
            var g = p.Guests[1];
           
            int blocked = 6 * 8 + 2, onto = 4 * 8 + 2, first = 1 * 8 + 2;
            Assert.IsTrue(b.Fits(1, blocked * 64 + onto));
            // Their pawn wants to go two squares, but ours has got there first.
            foreach (int to in new[] { 3, 4 }) { Assert.IsTrue(p.Table.Play(p, p.Guests[0], first * 64 + to * 8 + 2)); Run(p, 0.6f, true); first = to * 8 + 2; }
            g.Put = ((p.Table.Number & 63) * 64 + b.Moved(1)) * TableGame.Choices + blocked * 64 + onto + 1;
            Run(p, 0.1f, true);
            Assert.AreEqual(1, b.Moved(1)); Assert.IsNull(b.Flying(1)); Assert.AreEqual(1, b.Whose(blocked));
            Run(p, 1f, true);
            Assert.AreEqual(1, b.Moved(1), "once is once");
        }
    }
}
