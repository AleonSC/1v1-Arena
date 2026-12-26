using Den.Sim;
using NUnit.Framework;

namespace Den.Tests
{
    public class FourTests
    {
        static Four Played(string columns, int first = 0)
        {
            var b = new Four();
            b.Clear(first);
            foreach (char c in columns) Assert.IsTrue(b.Play(c - '0'), $"{c} of {columns}");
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
                    if (!b.Fits(c)) { Assert.IsFalse(b.Play(c)); continue; }
                    Assert.IsTrue(b.Play(c));
                    Assert.AreEqual(Slow(b), b.Winner);
                }
                if (b.Winner >= 0) wins++; else draws++;
                int lined = 0;
                for (int c = 0; c < Four.Wide; c++) for (int r = 0; r < Four.Tall; r++) if (b.Lined(c, r)) { lined++; Assert.AreEqual(b.Winner, b.At(c, r)); }
                Assert.IsTrue(b.Winner < 0 ? lined == 0 : lined >= 4);
                Assert.IsFalse(b.Fits(0) || b.Play(3), "it's over");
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

        [Test]
        public void ABotTakesAWinAndStopsYours()
        {
            foreach (int ahead in new[] { 2, 4, 6 })
            {
                Assert.AreEqual(3, Played("001122").Think(ahead, 14f, new System.Random(1)), "wins");
                Assert.AreEqual(0, Played("01010").Think(ahead, 14f, new System.Random(1)), "blocks");
            }
        }
    }
}
