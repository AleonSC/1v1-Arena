using NUnit.Framework;
using Move = SumoGrapple.Move;

/// <summary>The grapple in Sumo Ring: only its rules, the rest of the game needs Unity.</summary>
public class SumoTests
{
    const float Dt = 1f / 60f;

    /// <summary>Both keep doing the same thing until it's decided. Returns how many seconds that took.</summary>
    static float Play(SumoGrapple g, Move one, Move two)
    {
        float t = 0f;
        for (; g.Winner < 0; t += Dt)
        {
            Assert.Less(t, 20f, "it never ends");
            if (one == Move.Yank) g.Yank(0);
            if (two == Move.Yank) g.Yank(1);
            g.Tick(Dt, one == Move.Push, two == Move.Push);
        }
        return t;
    }

    /// <summary>Until the next beat is judged, or shown and done with.</summary>
    static void Next(SumoGrapple g, bool push0 = false, bool push1 = false)
    {
        bool was = g.Revealing;
        for (int n = 0; n < 600 && g.Revealing == was; n++) g.Tick(Dt, push0, push1);
        Assert.AreNotEqual(was, g.Revealing);
    }

    [Test]
    public void EveryMoveBeatsOneOther([Values] Move winner)
    {
        Move loser = winner == Move.Push ? Move.Brace : winner == Move.Brace ? Move.Yank : Move.Push;
        var g = new SumoGrapple(1, false, false, false);
        Play(g, winner, loser);
        Assert.AreEqual(0, g.Winner);
        g = new SumoGrapple(0, false, false, false);
        Play(g, loser, winner);
        Assert.AreEqual(1, g.Winner);
    }

    [Test]
    public void WhoeverDoesNothingHasTimeToReadIt()
    {
        Assert.Greater(Play(new SumoGrapple(0, false, false, true), Move.Brace, Move.Push), 6f, "the first of a round");
        Assert.Greater(Play(new SumoGrapple(0, false, false, false), Move.Brace, Move.Push), 5f, "the next ones");
    }

    [Test]
    public void OneBeatNeverDecidesIt([Values(0, 1)] int planter, [Values] bool giant0, [Values] bool giant1)
    {
        var g = new SumoGrapple(planter, giant0, giant1, false);
        Next(g, push0: true);
        Assert.AreEqual(0, g.LastWinner);
        Next(g, push0: true);
        Assert.AreEqual(-1, g.Winner);
    }

    [Test]
    public void AnEvenFightGoesToWhoeverPlanted([Values(0, 1)] int planter, [Values] Move both)
    {
        var g = new SumoGrapple(planter, false, false, false);
        Play(g, both, both);
        Assert.AreEqual(SumoGrapple.Beats, g.Played);
        Assert.AreEqual(planter, g.Winner);
    }

    [Test]
    public void ATapLeftOverFromADashIsNoYank()
    {
        var g = new SumoGrapple(0, false, false, true);
        g.Yank(1);
        Assert.AreEqual(Move.Brace, g.Choice(1, false));
        for (float t = 0f; t < SumoGrapple.Settle + Dt; t += Dt) g.Tick(Dt, false, false);
        g.Yank(1);
        Assert.AreEqual(Move.Yank, g.Choice(1, true));
    }

    [Test]
    public void TheResultIsShownBeforeAnythingElseHappens()
    {
        var g = new SumoGrapple(0, false, false, false);
        Next(g, push1: true);
        Assert.IsTrue(g.Revealing);
        g.Yank(0);
        Assert.AreEqual(Move.Brace, g.Choice(0, false), "nobody can choose meanwhile");
        Next(g);
        Next(g, push1: true);
        Assert.AreEqual(-1, g.Winner, "the last one is shown too");
        Next(g);
        Assert.AreEqual(1, g.Winner);
    }
}
