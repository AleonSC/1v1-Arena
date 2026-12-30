using System.Collections.Generic;
using Den.Sim;
using NUnit.Framework;

namespace Den.Tests
{
    public class TapeBookTests
    {
        [Test]
        public void TheFirstWinGetsTheTapeAndOnlyTheFirst()
        {
            var games = new[] { "Heist", "Redline", "Redline", "Hush" };
            Record before = new Record(), now = new Record();
            now.Round("Heist", false);
            Assert.IsFalse(TapeBook.Has(now, "Heist"));
            Assert.IsEmpty(TapeBook.New(before, now, games));
            now.Round("Redline", true); now.Round("SumoRing", true); // that one has no music
            Assert.AreEqual(new List<string> { "Redline" }, TapeBook.New(before, now, games));
            before = Record.Load(now.Save());
            Assert.IsTrue(TapeBook.Has(before, "Redline"));
            now.Round("Redline", true);
            Assert.IsEmpty(TapeBook.New(before, now, games));
        }

        [Test]
        public void EverybodyHasTheMixtapes() => Assert.IsTrue(TapeBook.Has(new Record(), null));

        [Test]
        public void PressingGetsFromAnyTapeToAnyOther()
        {
            const int count = 7;
            for (int now = 0; now < count; now++)
                for (int to = 0; to < count; to++)
                {
                    int presses = TapeBook.Presses(now, to, count);
                    Assert.That(presses, Is.InRange(0, count - 1));
                    Assert.AreEqual(to, (now + presses) % count);
                }
        }

        [Test]
        public void TheAlbumTurnsItsPages()
        {
            const int count = 73, last = count - 1;
            Assert.AreEqual(3, TapeBook.Spreads(count));
            Assert.AreEqual(2, TapeBook.Spreads(60));
            Assert.AreEqual(1, TapeBook.Next(0, 1, 0, count));
            Assert.AreEqual(3, TapeBook.Next(0, 0, 1, count));
            Assert.AreEqual(TapeBook.Page, TapeBook.Next(2, 1, 0, count), "over to the other page");
            Assert.AreEqual(TapeBook.Spread, TapeBook.Next(TapeBook.Page + 2, 1, 0, count), "and to the next two");
            Assert.AreEqual(TapeBook.Page + 2, TapeBook.Next(TapeBook.Spread, -1, 0, count), "and back");
            Assert.AreEqual(0, TapeBook.Next(0, -1, 0, count));
            Assert.AreEqual(0, TapeBook.Next(0, 0, -1, count));
            Assert.AreEqual(last, TapeBook.Next(last, 0, 1, count));
        }

        [TestCase(1), TestCase(16), TestCase(30), TestCase(31), TestCase(44), TestCase(73), TestCase(90)]
        public void EveryTapeCanBeReachedAndNothingElse(int count)
        {
            var seen = new HashSet<int> { 0 }; var left = new Queue<int>(); left.Enqueue(0);
            while (left.Count > 0)
            {
                int from = left.Dequeue();
                foreach (var (x, y) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int to = TapeBook.Next(from, x, y, count);
                    Assert.That(to, Is.InRange(0, count - 1));
                    if (seen.Add(to)) left.Enqueue(to);
                }
            }
            Assert.AreEqual(count, seen.Count);
        }
    }
}
