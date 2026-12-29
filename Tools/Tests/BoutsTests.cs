using NUnit.Framework;

/// <summary>Best of three: who has the game, and when it's over.</summary>
public class BoutsTests
{
    /// <summary>Plays rounds until the game is decided. Returns how many it took.</summary>
    static int Play(Bouts b, int needed, params int[] winners)
    {
        b.Begin(needed);
        for (int i = 0; i < winners.Length; i++)
        {
            Assert.AreEqual(i + 1, b.Round);
            if (b.End(winners[i])) return i + 1;
            b.Next();
        }
        return -1;
    }

    [TestCase(0, 2, 0, 0)]
    [TestCase(1, 2, 1, 1)]
    [TestCase(0, 3, 0, 1, 0)]
    [TestCase(1, 3, 0, 1, 1)]
    [TestCase(1, 3, 1, 0, 1)]
    public void TwoWinsTakeIt(int winner, int rounds, params int[] results)
    {
        var b = new Bouts();
        Assert.AreEqual(rounds, Play(b, 2, results));
        Assert.AreEqual(winner, b.Winner);
        Assert.AreEqual(2, b.Won[winner]);
    }

    [TestCase(0, 3, -1, 0, 0)]
    [TestCase(1, 5, 0, -1, 1, -1, 1)]
    public void ADrawIsFoughtAgain(int winner, int rounds, params int[] results)
    {
        var b = new Bouts();
        Assert.AreEqual(rounds, Play(b, 2, results));
        Assert.AreEqual(winner, b.Winner);
    }

    [TestCase(-1, -1, -1, -1, -1, -1)]
    [TestCase(-1, 0, 1, -1, -1, -1)]
    [TestCase(0, -1, 0, -1, -1, -1)]
    [TestCase(1, -1, -1, -1, -1, 1)]
    public void ButNotForever(int winner, params int[] results)
    {
        var b = new Bouts();
        Assert.AreEqual(5, Play(b, 2, results));
        Assert.AreEqual(winner, b.Winner);
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(-1)]
    public void OtherGamesAreOverAtOnce(int winner)
    {
        var b = new Bouts();
        Assert.AreEqual(1, Play(b, 1, winner));
        Assert.AreEqual(winner, b.Winner);
        Assert.IsFalse(b.Decider);
    }

    [Test]
    public void OnlyOneAllIsTheDecider()
    {
        var b = new Bouts();
        b.Begin(2);
        Assert.IsFalse(b.Decider);
        b.End(0);
        Assert.IsFalse(b.Decider);
        b.End(1);
        Assert.IsTrue(b.Decider);
    }

    [Test]
    public void TheNextGameStartsFromNothing()
    {
        var b = new Bouts();
        Play(b, 2, 0, 1, 0);
        b.Begin(2);
        Assert.AreEqual(1, b.Round);
        Assert.AreEqual(0, b.Won[0] + b.Won[1]);
        Assert.AreEqual(-1, b.Winner);
    }
}
