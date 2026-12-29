using System.Collections.Generic;
using Fighting;
using NUnit.Framework;
using Sim = Fighting.Sim;

/// <summary>Square Up's rules have no Tests/ of their own.</summary>
public class SquareUpTests
{
    /// <summary>Walk up to each other, then one throws and the other breaks out of it. What became of both, every frame: whoever threw first.</summary>
    static List<string> Throw(string id, int thrower, int wait, out bool broke)
    {
        var sim = new Sim(id, id);
        var log = new List<string>();
        broke = false;
        int grabbed = -1;
        for (int t = 0; t < 900 && grabbed < 90; t++)
        {
            bool fight = sim.Phase == Phase.Fight, close = System.Math.Abs(sim.P[0].X - sim.P[1].X) < 75;
            Fighter a = sim.P[thrower], b = sim.P[1 - thrower];
            if (grabbed < 0 && b.St == St.Thrown) grabbed = 0;
            else if (grabbed >= 0) grabbed++;
            int Ahead(int who) => who == 0 ? Pad.R : Pad.L;
            int mine = !fight || grabbed >= 0 ? 0 : !close ? Ahead(thrower) : t % 30 == 0 ? Pad.Throw : 0;
            int theirs = !fight ? 0 : grabbed < 0 ? close ? 0 : Ahead(1 - thrower) : grabbed == wait ? Pad.Throw : 0;
            sim.Step(thrower == 0 ? mine : theirs, thrower == 0 ? theirs : mine);
            foreach (var e in sim.Events) broke |= e.Type == Ev.Tech;
            if (grabbed >= 0) log.Add($"{a.St} {a.F} {a.Stun} {a.Hp} | {b.St} {b.F} {b.Stun} {b.Hp} | {System.Math.Abs(a.X - b.X):0.00}");
            if (broke && log.Count > 0 && sim.Stop == 0 && a.St == St.Block) Assert.AreEqual(a.Stun, b.Stun, "one of them recovers sooner");
        }
        Assert.GreaterOrEqual(grabbed, 0, "nobody got hold of anybody");
        return log;
    }

    [Test]
    public void SeatsDontMatterWhenAThrowIsBroken([Range(0, 9)] int wait)
    {
        foreach (var c in Roster.All)
        {
            var one = Throw(c.Id, 0, wait, out bool first);
            var two = Throw(c.Id, 1, wait, out bool second);
            Assert.AreEqual(first, second, c.Id);
            if (wait < 5) Assert.IsTrue(first, c.Id + " never broke out");
            CollectionAssert.AreEqual(one, two, c.Id);
        }
    }

    /// <summary>From the second round on, the arena's 3-2-1 stands in for it.</summary>
    [Test]
    public void TheIntroCanBeSkipped()
    {
        foreach (var c in Roster.All)
        {
            var sim = new Sim(c.Id, c.Id);
            int time = sim.Time, frames = 0;
            while (sim.Phase == Phase.Intro && frames < 600) { sim.Step(0, 0); frames++; }
            Assert.AreEqual(Phase.Fight, sim.Phase, c.Id);
            Assert.AreEqual(time - 1, sim.Time, "the frame that ends it is the first of the fight");
            Assert.AreEqual(c.Hp, sim.P[0].Hp);
            Assert.Greater(frames, 40, "the joiner only skips what it's this far behind (SkipAhead)");
        }
    }
}
