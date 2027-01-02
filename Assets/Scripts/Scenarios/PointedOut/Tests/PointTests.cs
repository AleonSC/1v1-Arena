using System.Linq;
using NUnit.Framework;
using Pointed.Sim;
using UnityEngine;

namespace Pointed.Tests
{
    /// <summary>The rules of Pointed Out, its crowd and its bots. How to run these: README, "Tests".</summary>
    public class PointTests
    {
        static Stick Idle(Match g, int who) => who == g.Seeks ? new Stick { Seeks = true, Who = Match.Nobody, Hand = new Vector2(-40f, -40f) } : new Stick { Yaw = g.Yaw, Pitch = g.Pitch };
        static void Run(Match g, float seconds, Stick? hide = null, Stick? seek = null)
        {
            Stick h = hide ?? Idle(g, g.Hides), s = seek ?? Idle(g, g.Seeks);
            for (int i = 0; i < Mathf.RoundToInt(seconds * 60f) && !g.Over; i++) g.Step(g.Hides == 0 ? h : s, g.Hides == 0 ? s : h);
        }
        static int Many(Match g, Ev kind) => g.Events.Count(e => e.Kind == kind);

        /// <summary>The number the crowd comes to: if this changes, both machines still have to agree about it.</summary>
        [Test]
        public void TheSameNumberGivesTheSameCrowd()
        {
            var a = Crowd.Of(5); Crowd.Of(6); var b = Crowd.Of(5);
            Assert.AreNotSame(a, b);
            Assert.AreEqual(a.All.Count, b.All.Count);
            for (int i = 0; i < a.All.Count; i++)
            {
                Assert.AreEqual((a.All[i].X, a.All[i].Z), (b.All[i].X, b.All[i].Z));
                Assert.IsTrue(a.All[i].Look.Same(b.All[i].Look));
                Assert.AreEqual(a.All[i].At(77f), b.All[i].At(77f));
            }
            Assert.AreEqual(a.Tickets, b.Tickets);
            Assert.AreEqual(a.Start, b.Start);
        }

        [Test]
        public void EverybodyHasRoom([NUnit.Framework.Range(1, 12)] int seed)
        {
            var c = Crowd.Of(seed);
            Assert.Greater(c.All.Count, 2500);
            int strolls = c.All.Count(v => v.Way != null);
            TestContext.WriteLine($"{c.All.Count} visitors, {strolls} of them stroll");
            Assert.Greater(strolls, 250);
            foreach (var v in c.All)
            {
                Assert.IsTrue(Hall.Free(v.X, v.Z, 39));
                Assert.IsFalse(v.Look.Same(c.Wanted), "a second one who looks just the same");
                Assert.Less((v.At(0f) - new Vector2(v.X, v.Z) * 0.01f).magnitude, 0.61f);
                if (v.Way == null) continue;
                Vector2 was = v.At(0f);
                for (float t = 0.1f; t < 40f; t += 0.1f)
                {
                    var at = v.At(t);
                    Assert.IsTrue(Hall.Free(Mathf.RoundToInt(at.x * 100f), Mathf.RoundToInt(at.y * 100f), 25), "they walk through something");
                    Assert.Less((at - was).magnitude, 0.2f);
                    was = at;
                }
            }
            foreach (var t in c.Tickets) Assert.IsTrue(Hall.Free(Mathf.RoundToInt(t.x * 100f), Mathf.RoundToInt(t.y * 100f), 99));
            Assert.AreEqual(Rules.Lookalikes, c.Lookalikes.Distinct().Count());
        }

        [Test]
        public void NoCornerOfTheHallIsShutOff() => Assert.GreaterOrEqual(Brain.Reached(new Vector2(17.5f, 0f)), Brain.Open - 2);

        [Test]
        public void StandingByATicketTakesIt()
        {
            var g = new Match(3, 1) { };
            g.At = g.Crowd.Tickets[4];
            Run(g, 0.9f);
            Assert.AreEqual(0, g.Got);
            Run(g, 0.2f);
            Assert.AreEqual(1, g.Got);
            Assert.IsTrue(g.Gone[4]);
            Assert.Less((g.Hint - g.Crowd.Tickets[4]).magnitude, Rules.HintWide);
            Assert.Greater(g.Hinted, 4.5f);
            Run(g, 5f);
            Assert.AreEqual(0f, g.Hinted);
        }

        [Test]
        public void TenTicketsAreEnough()
        {
            var g = new Match(3, 0);
            for (int i = 0; i < Rules.Needed; i++) { Assert.IsFalse(g.Over); g.At = g.Crowd.Tickets[i]; Run(g, 1.1f); }
            Assert.AreEqual(End.Away, g.End);
            Assert.AreEqual(1, g.Winner);
        }

        [Test]
        public void WhenTheTimeIsUpTheSeekerWins()
        {
            var g = new Match(3, 0);
            Run(g, Rules.Seconds + 1f);
            Assert.AreEqual(End.Time, g.End);
            Assert.AreEqual(0, g.Winner);
            Assert.AreEqual(10, Many(g, Ev.Hurry));
        }

        [Test]
        public void ACopiedLookLastsAndThenTakesItsTime()
        {
            var g = new Match(8, 1);
            Run(g, 0.1f, new Stick { Yaw = g.Yaw, Wear = true });
            Assert.AreEqual(1, Many(g, Ev.No));
            var v = g.Crowd.All.First(p => p.Way == null);
            g.At = new Vector2(v.X, v.Z) * 0.01f + new Vector2(0.1f, 0f);
            Run(g, 0.1f, new Stick { Yaw = g.Yaw, Copy = true });
            Assert.AreNotEqual(Match.Nobody, g.Copied);
            Assert.IsTrue(g.Looks.Same(g.Crowd.Wanted), "not worn yet");
            Run(g, 0.1f, new Stick { Yaw = g.Yaw, Wear = true });
            Assert.IsTrue(g.Looks.Same(g.Crowd.All[g.Copied].Look));
            Run(g, 7.8f);
            Assert.Greater(g.Wear, 0f);
            Run(g, 0.3f);
            Assert.IsTrue(g.Looks.Same(g.Crowd.Wanted));
            Run(g, 0.1f, new Stick { Yaw = g.Yaw, Wear = true });
            Assert.AreEqual(0f, g.Wear);
            Run(g, 20f);
            Run(g, 0.1f, new Stick { Yaw = g.Yaw, Wear = true });
            Assert.Greater(g.Wear, 7f, "and it is the same look again");
        }

        [Test]
        public void PointingOutTheHiderEndsIt()
        {
            var g = new Match(4, 0);
            Run(g, 0.5f, null, new Stick { Seeks = true, Click = true, Who = Match.Hider, Hand = g.At });
            Assert.AreEqual(End.Found, g.End);
            Assert.AreEqual(0, g.Winner);
        }

        [Test]
        public void ALookDoesNotSaveThemFromAClick()
        {
            var g = new Match(4, 0) { Copied = 3, Wear = 5f };
            Run(g, 0.5f, null, new Stick { Seeks = true, Click = true, Who = Match.Hider, Hand = g.At });
            Assert.AreEqual(End.Found, g.End);
        }

        [Test]
        public void AWrongClickCostsTime()
        {
            var g = new Match(4, 0);
            var click = new Stick { Seeks = true, Click = true, Who = 20, Hand = g.Crowd.All[20].At(0f) };
            Run(g, 0.5f, null, click);
            Assert.AreEqual(1, Many(g, Ev.Miss));
            Assert.Greater(g.Glass, 3.8f);
            Run(g, 1f);
            Run(g, 1f, null, new Stick { Seeks = true, Click = true, Who = Match.Hider, Hand = g.At });
            Assert.IsFalse(g.Over, "it is an hourglass");
            Run(g, 2.5f);
            Assert.AreEqual(1, Many(g, Ev.Ready));
            Run(g, 0.5f, null, new Stick { Seeks = true, Click = true, Who = Match.Hider, Hand = g.At });
            Assert.IsTrue(g.Over);
        }

        [Test]
        public void NobodyWalksThroughTheStage()
        {
            var g = new Match(4, 0) { At = new Vector2(-3f, 20f) };
            Run(g, 12f, new Stick { Yaw = 180f, Move = new Vector2(0f, 1f), Run = true });
            Assert.Greater(g.At.y, 13f);
            Assert.IsTrue(Hall.Free(Mathf.RoundToInt(g.At.x * 100f), Mathf.RoundToInt(g.At.y * 100f), 20));
        }

        /// <summary>Most make room for the pointer, but whoever stays isn't sure to be the hider.</summary>
        [Test]
        public void TheCrowdMakesRoomForThePointer()
        {
            var g = new Match(4, 0);
            int rooted = g.Crowd.All.Count(v => v.Shy <= 0f);
            Assert.That(rooted, Is.InRange(g.Crowd.All.Count * 0.12f, g.Crowd.All.Count * 0.18f));
            Assert.That(g.Crowd.Lookalikes.Count(i => g.Crowd.All[i].Shy > 0f), Is.InRange(1, 10), "lookalikes are like everybody else");
            Assert.LessOrEqual(g.Crowd.All.Max(v => v.Leave), Rules.Stroll * 1.3f, "nobody runs: no faster than those who stroll");
            int moved = 0;
            for (int n = 0; n < g.Crowd.All.Count; n += 40)
            {
                g.Pointer = g.Crowd.All[n].At(g.Time) + new Vector2(0.4f, 0.3f);
                for (int i = 0; i < g.Crowd.All.Count; i++)
                {
                    var v = g.Crowd.All[i]; Vector2 home = v.At(g.Time), at = g.Where(i);
                    if (at == home) continue;
                    moved++;
                    Assert.Greater(v.Shy, 0f);
                    Assert.Less((at - home).magnitude, 6f);
                    Assert.IsTrue(Hall.Free(Mathf.RoundToInt(at.x * 100f), Mathf.RoundToInt(at.y * 100f), 20), "into something");
                }
            }
            Assert.Greater(moved, 200);
            g.Glass = 1f;
            for (int i = 0; i < g.Crowd.All.Count; i++) Assert.AreEqual(g.Crowd.All[i].At(g.Time), g.Where(i), "an hourglass is nothing to be afraid of");
        }

        /// <summary>Two bots that are equally good win about equally often, whichever side they are on.</summary>
        [Test]
        public void TheBotsAreAMatchForEachOther([Values(0f, 0.5f, 1f)] float skill)
        {
            const int games = 120;
            var ends = new int[4];
            int tickets = 0, wrong = 0, worn = 0;
            float time = 0f, still = 0f;
            for (int i = 0; i < games; i++)
            {
                var g = new Match(100 + i, i & 1);
                Brain a = new Brain(skill, i * 2 + 1), b = new Brain(skill, i * 2 + 2);
                while (!g.Over) { g.Step(a.Think(g, 0), b.Think(g, 1)); if (g.Speed < 0.1f) still += Rules.Frame; }
                ends[(int)g.End]++; tickets += g.Got; time += g.Time; wrong += Many(g, Ev.Miss); worn += Many(g, Ev.Wear);
            }
            TestContext.WriteLine($"skill {skill}: found {ends[1]}, away {ends[2]}, time {ends[3]}; {tickets / (float)games:0.0} tickets, {time / games:0} s, {still / games:0} s of it still, {wrong / (float)games:0.0} wrong clicks, {worn / (float)games:0.0} looks worn");
            Assert.That(ends[2], Is.InRange(games * 0.33f, games * 0.67f));
            Assert.Greater(worn, games);
        }

        /// <summary>A better one wins more often on both sides.</summary>
        [Test]
        public void TheBetterBotWins()
        {
            for (int side = 0; side < 2; side++)
            {
                int won = 0;
                const int games = 60;
                for (int i = 0; i < games; i++)
                {
                    var g = new Match(300 + i, side);
                    Brain a = new Brain(1f, i * 2 + 1), b = new Brain(0f, i * 2 + 2);
                    while (!g.Over) g.Step(a.Think(g, 0), b.Think(g, 1));
                    if (g.Winner == 0) won++;
                }
                TestContext.WriteLine($"the better one {(side == 0 ? "seeks" : "hides")}: won {won} of {games}");
                Assert.Greater(won, games * 0.55f);
            }
        }
    }
}
