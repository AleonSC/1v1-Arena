using System.IO;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    public class FourTests
    {
        const float Frame60 = 1f / 60f;

        static Four Played(string columns, int first = 0)
        {
            var b = new Four();
            b.Clear(first);
            foreach (char c in columns) Assert.IsTrue(b.Drop(c - '0'), $"{c} of {columns}");
            return b;
        }

        [Test]
        public void FourInARowWinsEveryWay()
        {
            Assert.AreEqual(0, Played("0101010").Winner, "up");
            Assert.AreEqual(0, Played("0011223").Winner, "along");
            Assert.AreEqual(1, Played("0011223", 1).Winner, "whoever began");
            Assert.AreEqual(0, Played("01122323363").Winner, "rising");
            Assert.AreEqual(0, Played("65544343303").Winner, "falling");
            Assert.AreEqual(-1, Played("001122").Winner, "three aren't enough");
            Assert.AreEqual(-1, Played("444444" + "55" + "0").Winner, "not over the top of one column into the next");
        }

        [Test]
        public void EveryFourIsFoundAndNothingElse()
        {
            // The slow way, place by place, for a few thousand games.
            var dice = new System.Random(4);
            int wins = 0, draws = 0;
            for (int game = 0; game < 3000; game++)
            {
                var b = Played("", game);
                while (!b.Over)
                {
                    int c = dice.Next(Four.Wide);
                    if (!b.Fits(c)) { Assert.IsFalse(b.Drop(c)); continue; }
                    Assert.IsTrue(b.Drop(c));
                    Assert.AreEqual(Slow(b), b.Winner);
                }
                if (b.Winner >= 0) wins++; else draws++;
                int lined = 0;
                for (int c = 0; c < Four.Wide; c++) for (int r = 0; r < Four.Tall; r++) if (b.Lined(c, r)) { lined++; Assert.AreEqual(b.Winner, b.At(c, r)); }
                Assert.IsTrue(b.Winner < 0 ? lined == 0 : lined >= 4);
                Assert.IsFalse(b.Fits(0) || b.Drop(3), "it's over");
            }
            Assert.Greater(wins, 2900); Assert.Greater(draws, 0);
        }

        static int Slow(Four b)
        {
            for (int c = 0; c < Four.Wide; c++)
                for (int r = 0; r < Four.Tall; r++)
                    foreach (var (x, y) in new[] { (1, 0), (0, 1), (1, 1), (1, -1) })
                    {
                        int who = b.At(c, r), n = 0;
                        for (int i = 0; i < 4 && who >= 0; i++) if (c + i * x < Four.Wide && r + i * y >= 0 && r + i * y < Four.Tall && b.At(c + i * x, r + i * y) == who) n++;
                        if (n == 4) return who;
                    }
            return -1;
        }

        // ------------------------------------------------------------------ at the table

        const int Red = 11, Yellow = 12; // their seats

        static Party AtTheTable()
        {
            Assert.AreEqual(0, Floor.Seats[Red].Style); Assert.AreEqual(1, Floor.Seats[Yellow].Style);
            var p = new Party();
            p.Guests[0].Resume(Red); p.Guests[1].Resume(Yellow);
            Run(p, 0.5f);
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
                Assert.IsTrue(p.Table.Drop(p, g, c - '0'));
                Assert.IsFalse(p.Table.Drop(p, g, c - '0'), "one at a time");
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
            Run(p, FourTable.Rest);
            Assert.IsTrue(t.Pouring);
            Run(p, FourTable.Pour + 0.5f);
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
            Assert.IsFalse(p.Table.Drop(p, p.Guests[p.Table.Board.Turn], 0), "nobody to play against");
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
        public void OnlineYourOwnDiscFallsAtOnceAndBothRacksEndUpTheSame()
        {
            var dice = new System.Random(8);
            Party host = AtTheTable(), guest = AtTheTable();
            var late = new System.Collections.Generic.Queue<(int at, byte[] table, int put, int hover)>();
            var back = new System.Collections.Generic.Queue<(int at, int put)>();
            int games = 0, before = host.Table.Number;
            for (int f = 0; f < 60 * 240; f++)
            {
                if (f % 2 == 0)
                {
                    var ms = new MemoryStream();
                    host.Table.Write(new BinaryWriter(ms));
                    Assert.AreEqual(FourTable.Size, ms.Length);
                    late.Enqueue((f + 5 + dice.Next(6), ms.ToArray(), host.Guests[0].Put, 0));
                    back.Enqueue((f + 5 + dice.Next(6), guest.Guests[1].Put));
                }
                while (late.Count > 0 && late.Peek().at <= f) { var m = late.Dequeue(); guest.Table.Read(new BinaryReader(new MemoryStream(m.table))); guest.Guests[0].Put = m.put; }
                while (back.Count > 0 && back.Peek().at <= f) host.Guests[1].Put = back.Dequeue().put;
                Run(host, Frame60 * 0.5f); Run(guest, Frame60 * 0.5f, false);
                if (dice.Next(12) == 0) host.Table.Drop(host, host.Guests[0], dice.Next(Four.Wide));
                if (dice.Next(12) == 0)
                {
                    int n = guest.Table.Board.Count;
                    if (guest.Table.Drop(guest, guest.Guests[1], dice.Next(Four.Wide))) Assert.AreEqual(n + 1, guest.Table.Board.Count, "at once");
                }
                Assert.LessOrEqual(Mathf.Abs(host.Table.Board.Count - guest.Table.Board.Count), host.Table.Number == guest.Table.Number ? 1 : Four.Most);
                if (host.Table.Number == guest.Table.Number)
                    for (int i = 0; i < Mathf.Min(host.Table.Board.Count, guest.Table.Board.Count); i++) Assert.AreEqual(host.Table.Board.Moves[i], guest.Table.Board.Moves[i], $"disc {i}");
                if (host.Table.Number != before) { before = host.Table.Number; games++; }
            }
            Assert.Greater(games, 5);
            Assert.AreEqual(games, host.Table.Wins[0] + host.Table.Wins[1], 2f);
        }

        [Test]
        public void NonsenseFromTheLineDoesNoHarm()
        {
            var dice = new System.Random(2);
            var p = AtTheTable();
            var junk = new byte[FourTable.Size];
            for (int i = 0; i < 3000; i++)
            {
                dice.NextBytes(junk);
                p.Table.Read(new BinaryReader(new MemoryStream(junk)));
                p.Guests[1].Put = dice.Next();
                p.Guests[0].Put = -dice.Next();
                Run(p, Frame60 * 1.5f, i % 2 == 0);
                Assert.LessOrEqual(p.Table.Board.Count, Four.Most);
            }
        }

        // ------------------------------------------------------------------ a computer-controlled one

        static int Match(int red, int yellow, int seed, out float slowest)
        {
            var bots = new[] { new FourBot(seed), new FourBot(seed + 100) };
            var skill = new[] { red, yellow };
            var p = AtTheTable();
            var clock = new System.Diagnostics.Stopwatch();
            slowest = 0f;
            for (int f = 0; f < 60 * 200 && !p.Table.Board.Over; f++)
            {
                for (int s = 0; s < 2; s++) { clock.Restart(); bots[s].Step(p.Table, p, p.Guests[s], skill[s], Frame60); slowest = Mathf.Max(slowest, (float)clock.Elapsed.TotalMilliseconds); }
                Run(p, Frame60 * 0.5f);
            }
            Assert.IsTrue(p.Table.Board.Over, "they get to an end");
            return p.Table.Board.Winner;
        }

        [Test]
        public void ABetterBotWinsMoreOften()
        {
            int hard = 0, easy = 0;
            for (int i = 0; i < 12; i++)
            {
                bool swap = i % 2 == 1;
                int w = Match(swap ? 0 : 2, swap ? 2 : 0, i, out _);
                if (w == (swap ? 1 : 0)) hard++; else if (w >= 0) easy++;
            }
            Assert.Greater(hard, 8, $"hard {hard}, easy {easy}");
        }

        [Test]
        public void ABotTakesAWinAndStopsYours()
        {
            foreach (int ahead in new[] { 2, 4, 6 })
            {
                Assert.AreEqual(3, Played("001122").Think(ahead, 14f, new System.Random(1)), "wins");
                Assert.AreEqual(0, Played("01010").Think(ahead, 14f, new System.Random(1)), "blocks");
            }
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

        // ------------------------------------------------------------------ hands

        [Test]
        public void TheirHandsGetEverywhereAndNotThroughTheRack()
        {
            var p = AtTheTable();
            var hands = new[] { new FourHand(), new FourHand() };
            var pose = new Stance();
            var dice = new System.Random(6);
            float top = Floor.Hole(0, Four.Tall).y;
            for (int turns = 0; turns < 60; turns++)
            {
                int side = p.Table.Board.Turn, column = dice.Next(Four.Wide);
                if (p.Table.Board.Over || p.Table.Pouring) { Run(p, 1f); continue; }
                p.Guests[side].Hover = column;
                for (int f = 0; f < 75; f++)
                {
                    Run(p, Frame60 * 0.5f);
                    for (int s = 0; s < 2; s++)
                    {
                        hands[s].Step(p.Table, p, s, Frame60);
                        Vector3 at = hands[s].At;
                        if (hands[s].Holding) Assert.IsTrue(at.y - Floor.DiscRound > top - 0.006f || Mathf.Abs(at.x - Floor.Hole(0, 0).x) > 0.03f, $"through the rack at {at}, frame {f}");
                        pose.Lift = hands[s].Lift; pose.Disc = FourHand.Own(s, at);
                        pose.Take(p.Guests[s], turns + f * Frame60, 0f, at);
                        Vector3 end = pose.At[(int)Limb.ForeR] + pose.Turn[(int)Limb.ForeR] * new Vector3(0f, -Frame.Fore * pose.LongR, 0f);
                        Assert.Less((end - pose.At[(int)Limb.HandR]).magnitude, 0.004f, "the hand came off");
                        if (hands[s].Lift >= 1f) Assert.Less((pose.At[(int)Limb.HandR] - pose.Disc).magnitude, 0.115f, $"it can't reach {pose.Disc}");
                        Assert.Less(pose.LongR, 1.3f, $"a very long arm, for {pose.Disc}");
                    }
                }
                Assert.IsTrue(hands[side].Holding);
                Assert.Less((hands[side].At - FourHand.Over(column)).magnitude, 0.004f);
                p.Table.Drop(p, p.Guests[side], column);
            }
        }

        [Test]
        public void TheRackAndTheDiscsFitOnTheTable()
        {
            var table = Floor.Thing("FourTable");
            for (int side = 0; side < 2; side++)
                for (int n = 0; n < Four.Most / 2; n++)
                {
                    var at = Floor.Pile(side, n);
                    Assert.Less(Mathf.Abs(at.x - table.At.x) + Floor.DiscRound, table.Half.x); Assert.Less(Mathf.Abs(at.z - table.At.y) + Floor.DiscRound, table.Half.y);
                    Assert.Greater(Mathf.Abs(at.x - table.At.x), 0.1f, "in the rack's way");
                    Assert.Greater(FourHand.Own(side, at).x, 0.05f, "by their right hand"); Assert.Greater(FourHand.Own(side, at).z, 0.12f);
                }
            for (int c = 0; c < Four.Wide; c++) Assert.Less(Mathf.Abs(Floor.Hole(c, 0).z - table.At.y) + Floor.RackStep / 2f, table.Half.y);
            Assert.Greater(Floor.RackStep, Floor.DiscRound * 2f);
        }

        [Test]
        public void TheBlenderLayoutIsUpToDate()
        {
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Art", "Den", "layout.json");
            Assert.AreEqual(Floor.Json().Replace("\r", ""), File.ReadAllText(path).Replace("\r", ""), "Tools / 1v1 Arena / Write Den Layout For Blender, then build the room again (see Art/Den/README.md)");
        }
    }
}
