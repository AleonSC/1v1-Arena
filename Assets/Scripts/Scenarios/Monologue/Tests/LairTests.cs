using Lair.Sim;
using NUnit.Framework;
using UnityEngine;

/// <summary>What The Monologue promises, tried out without a screen. Window > General > Test Runner > EditMode.</summary>
public class LairTests
{
    const float Dt = 1f / 60f;
    static readonly Pad Nothing = default, Talk = new Pad { Act = true };

    static Pad Go(float x, float y = 0f, bool hit = false) => new Pad { Move = new Vector2(x, y), Hit = hit };

    /// <summary>A hero on some floor, standing where asked.</summary>
    static LairSim At(int floor, float x)
    {
        var sim = new LairSim(3);
        sim.Hero.Floor = floor; sim.Hero.X = x; sim.Hero.Facing = Plan.Way(floor);
        return sim;
    }

    static int Find(int floor, Trap kind)
    {
        for (int i = floor * Plan.PerFloor; i < (floor + 1) * Plan.PerFloor; i++) if (Plan.Kind(i) == kind) return i;
        return -1;
    }

    /// <summary>Moves the villain's hand to a trap and pulls the lever.</summary>
    static void Spring(LairSim sim, int trap, bool high, Pad hero = default)
    {
        while (sim.Villain.Hand != trap % Plan.PerFloor)
        {
            sim.Step(hero, Go(Mathf.Sign(trap % Plan.PerFloor - sim.Villain.Hand)), Dt);
            sim.Step(hero, Nothing, Dt);
        }
        sim.Step(hero, Go(0f, high ? 1f : -1f), Dt);
        Assert.AreEqual(Phase.Warn, sim.Traps[trap].Phase);
    }

    static bool Heard(LairSim sim, Happening kind, int what = -1)
    {
        for (int i = Mathf.Max(0, sim.Moments.Count - LairSim.Kept); i < sim.Moments.Count; i++)
            if (sim.Moments[i].Kind == kind && (what < 0 || sim.Moments[i].What == what)) return true;
        return false;
    }

    [Test]
    public void EverySpeechCanBeFinishedAndTakesAboutAsLong([Values(0, 1, 2)] int speech)
    {
        var sim = new LairSim(1);
        sim.Villain.Speech = speech;
        while (sim.Outcome == 0) sim.Step(Nothing, Talk, Dt);
        Assert.AreEqual(2, sim.Outcome);
        Assert.AreEqual(1f, sim.Charge, 0.001f);
        Assert.That(sim.Time, Is.InRange(35f, 38f));
    }

    [Test]
    public void AVillainWhoOnlyTalksIsBeatenByAHeroWhoOnlyRuns()
    {
        var sim = new LairSim(1);
        while (sim.Outcome == 0) sim.Step(Go(Plan.Way(sim.Hero.Floor)), Talk, Dt);
        Assert.AreEqual(1, sim.Outcome);
        Assert.That(sim.Charge, Is.GreaterThan(0.85f), "but only just");
    }

    [Test]
    public void TheLaserOnlyChargesDuringTheSpeechAndKeepsWhatItHas()
    {
        var sim = new LairSim(1);
        for (int i = 0; i < 300; i++) sim.Step(Nothing, Nothing, Dt);
        Assert.AreEqual(0f, sim.Charge);
        for (int i = 0; i < 100; i++) sim.Step(Nothing, Talk, Dt);
        float had = sim.Charge;
        Assert.That(had, Is.GreaterThan(0f));
        for (int i = 0; i < 100; i++) sim.Step(Nothing, Nothing, Dt);
        Assert.AreEqual(had, sim.Charge, 0.0001f);
    }

    [Test]
    public void NoTrapsWhileTalking()
    {
        var sim = new LairSim(1);
        for (int i = 0; i < 200; i++)
            sim.Step(Nothing, new Pad { Act = true, Move = new Vector2(i % 20 < 10 ? 1f : -1f, i % 14 < 7 ? 1f : -1f) }, Dt);
        Assert.AreEqual(1, sim.Villain.Hand);
        foreach (var t in sim.Traps) Assert.AreEqual(Phase.Ready, t.Phase);
    }

    [Test]
    public void SlideUnderAHighBeamAndJumpALowOne([Values(true, false)] bool high, [Values(true, false)] bool right)
    {
        int trap = Find(2, Trap.Laser);
        var sim = At(2, Plan.At(trap));
        Spring(sim, trap, high);
        for (int i = 0; i < 90; i++)
        {
            bool now = sim.Traps[trap].Phase == Phase.Warn && sim.Traps[trap].Since > Rules.Warn(Trap.Laser) - 0.1f;
            sim.Step(Go(0f, !now ? 0f : high == right ? -1f : 1f), Nothing, Dt);
        }
        Assert.AreEqual(!right, Heard(sim, Happening.Caught, (int)Trap.Laser));
    }

    [Test]
    public void TheTrapdoorDropsHimOneFloor()
    {
        int trap = Find(3, Trap.Trapdoor);
        var sim = At(3, Plan.At(trap));
        Spring(sim, trap, true);
        for (int i = 0; i < 100; i++) sim.Step(Nothing, Nothing, Dt);
        Assert.AreEqual(2, sim.Hero.Floor);
        Assert.AreEqual(0f, sim.Hero.Y);
    }

    [Test]
    public void TheSharksSendHimBackToTheStart()
    {
        int trap = Find(0, Trap.Sharks);
        var sim = At(0, Plan.At(trap));
        Spring(sim, trap, true);
        for (int i = 0; i < 200; i++) sim.Step(Nothing, Nothing, Dt);
        Assert.AreEqual(Plan.Start + 0.6f, sim.Hero.X, 0.1f);
    }

    [Test]
    public void ThePressOnlyFlattensWhoIsUnderIt([Values(0f, 2.4f)] float beside)
    {
        int trap = Find(1, Trap.Press);
        var sim = At(1, Plan.At(trap) + beside);
        Spring(sim, trap, true);
        for (int i = 0; i < 40; i++) sim.Step(Nothing, Nothing, Dt);
        Assert.AreEqual(beside == 0f ? Doing.Flat : Doing.Free, sim.Hero.Doing);
    }

    [Test]
    public void HenchmenOnlyHitAHeroWhoStandsStill([Values(true, false)] bool still)
    {
        int trap = Find(0, Trap.Henchmen);
        var sim = At(0, 4f);
        Spring(sim, trap, true);
        int shots = 0, seen = sim.Moments.Count;
        for (int i = 0; i < 400; i++)
        {
            float way = i / 30 % 2 == 0 ? 1f : -1f; // to and fro, out of reach of their fists
            sim.Step(still ? Nothing : Go(sim.Hero.X > 5f ? -1f : sim.Hero.X < 3f ? 1f : way), Nothing, Dt);
            for (; seen < sim.Moments.Count; seen++) if (sim.Moments[seen].Kind == Happening.Shot) { shots++; if (!still) Assert.AreEqual(0, sim.Moments[seen].What & 1); }
            if (still && Heard(sim, Happening.Caught)) return;
        }
        Assert.IsFalse(still, "nobody hit him");
        Assert.That(shots, Is.GreaterThan(1));
    }

    [Test]
    public void AOneLinerCostsTheVillainTheSentence()
    {
        int trap = Find(1, Trap.Press);
        var sim = At(1, Plan.At(trap) - 2.4f);
        for (int i = 0; i < 260; i++) sim.Step(Nothing, Talk, Dt);
        int sentence = sim.Villain.Sentence;
        Assert.That(sim.Villain.Into, Is.GreaterThan(0.2f));
        sim.Step(Go(0f, 0f, true), Nothing, Dt);
        Assert.IsFalse(Heard(sim, Happening.Quip), "there was nothing to joke about yet");
        Spring(sim, trap, true);
        for (int i = 0; i < 90 && sim.Hero.Chance <= 0f; i++) sim.Step(Nothing, Nothing, Dt);
        Assert.That(sim.Hero.Chance, Is.GreaterThan(0f));
        sim.Step(Go(0f, 0f, true), Talk, Dt);
        Assert.IsTrue(Heard(sim, Happening.Quip));
        Assert.AreEqual(sentence, sim.Villain.Sentence);
        Assert.AreEqual(0f, sim.Villain.Into);
        Assert.That(sim.Villain.Lost, Is.GreaterThan(0.5f));
        for (int i = 0; i < 30; i++) sim.Step(Nothing, Talk, Dt);
        Assert.AreEqual(0f, sim.Villain.Into, "he is still looking for his page");
    }

    /// <summary>Straight after a trap one is often still in the air: then it is said on landing, not wasted on a punch.</summary>
    [Test]
    public void AOneLinerInTheAirWaitsForTheGround()
    {
        int trap = Find(1, Trap.Press);
        var sim = At(1, Plan.At(trap) - 2.4f);
        Spring(sim, trap, true);
        for (int i = 0; i < 90 && sim.Hero.Chance <= 0f; i++) sim.Step(Nothing, Nothing, Dt);
        sim.Step(Go(0f, 1f), Nothing, Dt);
        for (int i = 0; i < 5; i++) sim.Step(Nothing, Nothing, Dt);
        Assert.IsFalse(sim.Hero.Grounded);
        sim.Step(Go(0f, 0f, true), Nothing, Dt);
        Assert.IsFalse(Heard(sim, Happening.Swing));
        Assert.IsFalse(Heard(sim, Happening.Quip));
        for (int i = 0; i < 60; i++) sim.Step(Nothing, Nothing, Dt);
        Assert.IsTrue(Heard(sim, Happening.Quip));
    }

    [Test]
    public void APunchCanBeCutShort([Values(1f, -1f)] float by)
    {
        var sim = At(1, 5f);
        sim.Step(Go(0f, 0f, true), Nothing, Dt);
        Assert.AreEqual(Doing.Punch, sim.Hero.Doing);
        sim.Step(Go(0f, by), Nothing, Dt);
        Assert.IsTrue(Heard(sim, by > 0f ? Happening.Jump : Happening.Slide));
    }

    /// <summary>Whatever happens to him, he gets there bit by bit.</summary>
    [Test]
    public void NobodyIsEverSuddenlySomewhereElse()
    {
        for (int seed = 0; seed < 40; seed++)
        {
            var sim = new LairSim(seed);
            var a = new Brain(sim, true, 0.4f, seed * 3 + 1);
            var b = new Brain(sim, false, 0.8f, seed * 5 + 2);
            while (sim.Outcome == 0)
            {
                float x = sim.Hero.X, y = sim.Hero.Floor * Plan.Pitch + sim.Hero.Y;
                bool tube = sim.Hero.Doing == Doing.Tube;
                sim.Step(a.Think(Dt), b.Think(Dt), Dt);
                Assert.Less(Mathf.Abs(sim.Hero.X - x), 12f * Dt, $"{sim.Hero.Doing} at {sim.Time}");
                if (!tube) Assert.Less(Mathf.Abs(sim.Hero.Floor * Plan.Pitch + sim.Hero.Y - y), 16f * Dt, $"{sim.Hero.Doing} at {sim.Time}");
            }
        }
    }

    [Test]
    public void WhenTimeRunsOutHelpArrives()
    {
        var sim = new LairSim(1);
        while (sim.Outcome == 0) sim.Step(Nothing, Nothing, Dt);
        Assert.AreEqual(1, sim.Outcome);
        Assert.IsTrue(sim.Late);
        Assert.AreEqual(Rules.Seconds, sim.Time, 0.1f);
    }

    [Test]
    public void EveryTrapHasALineForIt()
    {
        Assert.AreEqual(5, Speech.Quips.Length);
        foreach (var lines in Speech.Quips) Assert.AreEqual(3, lines.Length);
        for (int f = 0; f < Plan.Floors; f++) Assert.That(Find(f, Trap.Henchmen) >= 0 || Find(f, Trap.Laser) >= 0);
    }

    [Test]
    public void BotsAlwaysFinishAndEitherSideCanWin()
    {
        int hero = 0, all = 60;
        for (int seed = 0; seed < all; seed++)
        {
            var sim = new LairSim(seed);
            var a = new Brain(sim, true, 0.5f, seed * 3 + 1);
            var b = new Brain(sim, false, 0.5f, seed * 5 + 2);
            for (int i = 0; i < 125 * 60 && sim.Outcome == 0; i++)
            {
                sim.Step(a.Think(Dt), b.Think(Dt), Dt);
                Assert.That(sim.Hero.X, Is.InRange(-Plan.Tube, Plan.Tube));
                Assert.That(sim.Hero.Floor, Is.InRange(0, Plan.Floors - 1));
            }
            Assert.AreNotEqual(0, sim.Outcome);
            if (sim.Outcome == 1) hero++;
        }
        Assert.That(hero, Is.InRange(all / 4, all * 5 / 6));
    }

    [Test]
    public void TheSameSeedPlaysTheSame()
    {
        float[] ends = new float[2];
        for (int k = 0; k < 2; k++)
        {
            var sim = new LairSim(11);
            var a = new Brain(sim, true, 0.7f, 1);
            var b = new Brain(sim, false, 0.7f, 2);
            while (sim.Outcome == 0) sim.Step(a.Think(Dt), b.Think(Dt), Dt);
            ends[k] = sim.Time * 100f + sim.Moments.Count;
        }
        Assert.AreEqual(ends[0], ends[1]);
    }
}
