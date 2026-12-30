using System;
using System.Linq;
using Foresight;
using NUnit.Framework;
using Splash.Sim;
using UnityEngine;

namespace Splash.Tests
{
    /// <summary>The rules of Splash Page. How to run these: README, "Tests".</summary>
    public class SplashTests
    {
        /// <summary>Two who stand this far apart, on the left and on the right.</summary>
        static Game At(float gap, float meter = 0f)
        {
            var g = new Game();
            g.P[0].X = -gap / 2f; g.P[1].X = gap / 2f;
            g.P[0].Meter = meter;
            return g;
        }

        /// <summary>Steps on. a and b: what they hold in step n.</summary>
        static void Run(Game g, int steps, Func<int, int> a = null, Func<int, int> b = null)
        {
            for (int n = 0; n < steps; n++) g.Step(a?.Invoke(n) ?? 0, b?.Invoke(n) ?? 0);
        }

        static Func<int, int> Tap(int key, int at = 0) => n => n == at || n == at + 1 ? key : 0;
        static int Count(Game g, Ev kind) { int c = 0; for (int i = Mathf.Max(0, g.Moments.Count - Game.Kept); i < g.Moments.Count; i++) if (g.Moments[i].Kind == kind) c++; return c; }

        [TestCase(Keys.Hail, 300f), TestCase(Keys.Crescent, 300f), TestCase(Keys.Riser, 200f), TestCase(Keys.Vanish, 500f), TestCase(Keys.Splash, 900f)]
        public void EveryMoveLands(int key, float gap)
        {
            var g = At(gap, Rules.Bar * Rules.Bars);
            Run(g, 160, Tap(key));
            Assert.Less(g.P[1].Hp, Rules.Health);
            Assert.AreEqual(Rules.Health, g.P[0].Hp);
        }

        [TestCase(Keys.Hail), TestCase(Keys.Crescent), TestCase(Keys.Riser)]
        public void NothingReachesAcrossTheStage(int key)
        {
            var g = At(900f);
            Run(g, 90, Tap(key));
            Assert.AreEqual(Rules.Health, g.P[1].Hp);
        }

        [Test]
        public void BothSidesAreTheSame()
        {
            for (int key = Keys.Hail; key <= Keys.Splash; key <<= 1)
            {
                Game a = At(280f, 300f), b = At(280f);
                b.P[1].Meter = 300f; b.P[0].Meter = 0f; a.P[1].Meter = 0f;
                Run(a, 200, n => n < 40 ? key : 0);
                Run(b, 200, null, n => n < 40 ? key : 0);
                Assert.AreEqual(a.P[1].Hp, b.P[0].Hp, 1e-3f, "damage of " + key);
                Assert.AreEqual(a.P[1].X, -b.P[0].X, 0.01f, "where it ends, " + key);
            }
        }

        [Test]
        public void TwoWhoDoTheSameAreHurtTheSame()
        {
            var g = At(300f);
            Run(g, 200, n => n < 30 ? Keys.Crescent : 0, n => n < 30 ? Keys.Crescent : 0);
            Assert.Less(g.P[0].Hp, Rules.Health);
            Assert.AreEqual(g.P[0].Hp, g.P[1].Hp);
        }

        [Test]
        public void AGuardHolds([Values(Keys.Hail, Keys.Crescent, Keys.Riser, Keys.Splash)] int key)
        {
            var g = At(260f, 300f);
            Run(g, 20, null, _ => Keys.Down);
            Run(g, 130, Tap(key), _ => Keys.Down);
            Assert.Zero(Count(g, Ev.Hit));
            Assert.Greater(Count(g, Ev.Block), 0);
            Assert.Greater(g.P[1].Hp, Rules.Health * 0.88f);
            Assert.Less(g.P[1].Hp, Rules.Health);
        }

        [Test]
        public void AGuardBreaksInTheEnd()
        {
            var g = At(260f);
            Run(g, 20, null, _ => Keys.Down);
            for (int i = 0; i < 5 && Count(g, Ev.Break) == 0; i++) Run(g, 60, Tap(Keys.Crescent), _ => Keys.Down);
            Assert.AreEqual(1, Count(g, Ev.Break));
        }

        [Test]
        public void AGuardJustInTimeCostsNothing()
        {
            var g = At(260f);
            Run(g, 60, Tap(Keys.Crescent), n => n >= 11 && n < 20 ? Keys.Down : 0);
            Assert.AreEqual(1, Count(g, Ev.Sharp));
            Assert.AreEqual(Rules.Health, g.P[1].Hp);
            Assert.AreEqual(Rules.Guard, g.P[1].Guard);
            Assert.Greater(g.P[1].Meter, Rules.Bar * Rules.FirstBars);
        }

        /// <summary>Somebody who vanishes comes from behind: a guard that was up already looks the wrong way, one raised anew doesn't.</summary>
        [Test]
        public void VanishGoesRoundAGuard()
        {
            var g = At(400f, 100f);
            Run(g, 20, null, _ => Keys.Down);
            Run(g, 60, Tap(Keys.Vanish), _ => Keys.Down);
            Assert.Less(g.P[1].Hp, Rules.Health * 0.95f);
            g = At(400f, 100f);
            Run(g, 20, null, _ => Keys.Down);
            Run(g, 60, Tap(Keys.Vanish), n => n < 14 || n > 17 ? Keys.Down : 0);
            Assert.Greater(g.P[1].Hp, Rules.Health * 0.95f);
            Assert.AreEqual(1, Count(g, Ev.Block));
        }

        [Test]
        public void NothingWithoutTheMeterForIt()
        {
            var g = At(300f, 60f);
            Run(g, 100, n => n == 0 ? Keys.Vanish : n == 40 ? Keys.Splash : 0);
            Assert.AreEqual(2, Count(g, Ev.Short));
            Assert.AreEqual(Rules.Health, g.P[1].Hp);
        }

        [Test]
        public void ThePanelsLeaveTimeForAGuard()
        {
            var g = At(700f, 300f);
            Run(g, 160, Tap(Keys.Splash), n => n > 45 ? Keys.Down : 0);
            Assert.AreEqual(1, Count(g, Ev.Cut));
            Assert.AreEqual(1, Count(g, Ev.Block) + Count(g, Ev.Sharp));
        }

        /// <summary>The string a newcomer is told of: hold Hail, then Crescent, Riser, Vanish.</summary>
        [Test]
        public void TheLongStringIsOneCombo()
        {
            var g = At(300f, 100f);
            int most = 0;
            Run(g, 400, n =>
            {
                var p = g.P[0];
                most = Mathf.Max(most, g.P[1].Combo);
                if (p.Act != Act.Attack) return n == 0 ? Keys.Hail : 0;
                if (p.Move == Move.Hail) return p.Part == 2 && p.Touch == 2 && p.F > Rules.HailLast + 2 ? Keys.Crescent : Keys.Hail;
                if (p.Touch != 2) return 0;
                return p.Move == Move.Crescent ? Keys.Riser : p.Move == Move.Riser ? Keys.Vanish : 0;
            });
            TestContext.WriteLine($"{most} hits, {Rules.Health - g.P[1].Hp:0} damage");
            Assert.AreEqual(Rules.HailMost + 4, most);
            Assert.That(Rules.Health - g.P[1].Hp, Is.InRange(200f, 420f));
        }

        [Test]
        public void NoStringGoesOnForever()
        {
            // Somebody who hammers everything, on somebody who does nothing
            for (int seed = 0; seed < 12; seed++)
            {
                var g = At(280f, 300f);
                var dice = new System.Random(seed);
                int most = 0, key = 0;
                for (int i = 0; i < 1500 && !g.Over; i++)
                {
                    if (i % 3 == 0) key = 1 << 4 + dice.Next(5);
                    g.Step(i % 3 == 2 ? 0 : key, 0);
                    most = Mathf.Max(most, g.P[1].Combo);
                }
                Assert.LessOrEqual(most, 20);
            }
        }

        [Test]
        public void NobodyLeavesTheStageOrTheOther()
        {
            for (int seed = 0; seed < 6; seed++)
            {
                var g = new Game(); Brain a = new Brain(0.8f, seed), b = new Brain(0.5f, seed + 50);
                while (!g.Over)
                {
                    g.Step(a.Think(g, 0), b.Think(g, 1));
                    foreach (var p in g.P) { Assert.LessOrEqual(Mathf.Abs(p.X), Rules.Wall + 0.01f); Assert.LessOrEqual(p.Y, 0.001f); Assert.GreaterOrEqual(p.Y, -900f); }
                    Assert.LessOrEqual(Mathf.Abs(g.P[0].X - g.P[1].X), Rules.Apart + 60f);
                }
            }
        }

        [Test]
        public void TimeUpGoesByHealth()
        {
            var g = At(300f);
            g.Left = 200;
            Run(g, 60, Tap(Keys.Crescent));
            Run(g, 300);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(0, g.Winner);
            g = At(300f);
            g.Left = 5;
            Run(g, 10);
            Assert.AreEqual(-1, g.Winner);
        }

        /// <summary>Better bots win, and rounds are neither over at once nor always out of time.</summary>
        [Test]
        public void BotsFightAsWellAsTheyShould()
        {
            (int won, float seconds, int times) Play(float good, float bad, int games)
            {
                int won = 0, times = 0; float seconds = 0f;
                for (int i = 0; i < games; i++)
                {
                    var g = new Game(); int side = i & 1;
                    Brain a = new Brain(good, i * 2 + 1), b = new Brain(bad, i * 2 + 2);
                    while (!g.Over) { int x = a.Think(g, side), y = b.Think(g, 1 - side); g.Step(side == 0 ? x : y, side == 0 ? y : x); }
                    if (g.Winner == side) won++;
                    if (g.Left == 0) times++;
                    seconds += g.Tick / 60f;
                }
                return (won, seconds / games, times);
            }
            foreach (float s in new[] { 0f, 0.5f, 1f })
            {
                var even = Play(s, s, 40);
                TestContext.WriteLine($"skill {s}: {even.seconds:0} s on average, {even.times} of 40 out of time");
                Assert.That(even.seconds, Is.InRange(14f, 74f));
            }
            var uneven = Play(1f, 0f, 40);
            TestContext.WriteLine($"the best against the worst: {uneven.won} of 40");
            Assert.Greater(uneven.won, 34);
            var half = Play(1f, 0.5f, 40);
            TestContext.WriteLine($"the best against the middling: {half.won} of 40");
            Assert.Greater(half.won, 24);
        }
    }
}
