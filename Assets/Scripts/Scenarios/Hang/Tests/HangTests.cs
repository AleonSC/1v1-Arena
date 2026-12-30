using System;
using System.Collections.Generic;
using System.Linq;
using Hang.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hang.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class HangTests
    {
        static readonly Stick none = default, swing = new Stick { Swing = true };

        static void Run(Chase g, float seconds, Func<int, Stick> hands = null)
        {
            for (int i = 0; i < seconds / Rules.Dt && !g.Over; i++) g.Step(hands?.Invoke(0) ?? none, hands?.Invoke(1) ?? none);
        }

        /// <summary>Two next to each other, high up, ready for anything.</summary>
        static Chase Close(float apart = 6f)
        {
            var g = new Chase(3);
            for (int i = 0; i < 2; i++) { g.P[i].At = new Vector3(i == 0 ? -apart / 2f : apart / 2f, 45f, 0f); g.P[i].Kick = g.P[i].Yank = g.P[i].Dodge = 0f; }
            return g;
        }

        [Test]
        public void WhoeverDoesNothingFalls()
        {
            var g = new Chase(1);
            var brain = new Brain(1f, 1);
            for (int i = 0; i < 1200 && !g.Over; i++) g.Step(brain.Think(g, 0), none);
            Assert.AreEqual(0, g.Winner);
            Assert.AreEqual(Doing.Out, g.P[1].Doing);
            Assert.Less(g.Time, 7f);
        }

        [Test]
        public void SwingingKeepsThemUp([Values(1, 2, 3, 4, 5)] int seed)
        {
            var g = new Chase(seed);
            var brains = new[] { new Brain(1f, seed), new Brain(1f, seed + 50) };
            float low = 99f, high = 0f;
            for (int i = 0; i < 90f / Rules.Dt && !g.Over; i++)
            {
                Stick Alone(int who) { var s = brains[who].Think(g, who); s.Kick = s.Yank = s.Dodge = false; return s; }
                g.Step(Alone(0), Alone(1));
                foreach (var p in g.P) { low = Mathf.Min(low, p.At.y); high = Mathf.Max(high, p.At.y); Assert.LessOrEqual(Mathf.Abs(p.At.x), Rules.Wall + 0.001f); }
            }
            TestContext.WriteLine($"between {low:F1} and {high:F1} m");
            Assert.IsFalse(g.Over);
            Assert.Less(high, 75f);
        }

        /// <summary>Holding on for ever doesn't work: the line breaks.</summary>
        [Test]
        public void ALineDoesNotHoldForEver()
        {
            var g = new Chase(2);
            Run(g, Rules.Line + 0.6f, _ => swing);
            Assert.IsTrue(g.Events.Any(e => e.Kind == Ev.Snap));
            Assert.Less(Rules.Holds(90f), Rules.Holds(0f));
        }

        [Test]
        public void LettingGoOnTheWayUpThrowsThemHigher()
        {
            float Top(bool leap)
            {
                var g = new Chase(4);
                g.P[0].At = new Vector3(0f, 24f, 0f); g.P[0].Speed = new Vector3(0f, 8f, Rules.Run);
                g.P[0].First = false; g.P[0].On = leap; g.P[0].Hook = new Vector3(-15f, 60f, -12f); g.P[0].Long = 60f; g.P[0].Doing = leap ? Doing.Swing : Doing.Air;
                float top = 0f;
                for (int i = 0; i < 100; i++) { g.Step(none, none); top = Mathf.Max(top, g.P[0].At.y); }
                return top;
            }
            Assert.Greater(Top(true), Top(false) + 3f);
        }

        [Test]
        public void AKickHitsAndCutsTheLine()
        {
            var g = Close();
            bool first = true;
            Run(g, 0.7f, who => { var s = new Stick { Swing = who == 1, Kick = who == 0 && !first }; if (who == 1) first = false; return s; });
            Assert.IsTrue(g.Events.Any(e => e.Kind == Ev.Hit && e.Who == 1));
            Assert.IsTrue(g.Events.Any(e => e.Kind == Ev.Cut && e.Who == 1));
            Assert.AreEqual(1, g.P[1].Hits);
        }

        [Test]
        public void AKickFromFarAwayFallsShort()
        {
            var g = Close(22f);
            Run(g, 1f, who => new Stick { Kick = who == 0 });
            Assert.IsTrue(g.Events.Any(e => e.Kind == Ev.Whiff && e.Who == 0));
            Assert.AreEqual(0, g.P[1].Hits);
        }

        [Test]
        public void AYankPullsThemOver()
        {
            var g = Close(16f);
            Run(g, 0.32f, who => new Stick { Yank = who == 0 });
            Assert.IsTrue(g.Events.Any(e => e.Kind == Ev.Yank && e.Who == 1));
            Assert.Less(g.P[1].Speed.x, -5f);
            Assert.Greater(g.P[0].Speed.y, 0f);
        }

        /// <summary>Just in time it slows everything down and gives them all of their moves back; too early it is only a miss.</summary>
        [Test]
        public void ADodgeAtTheLastMoment()
        {
            var g = Close();
            for (int i = 0; i < 100 && g.Events.All(e => e.Kind != Ev.Read); i++)
                g.Step(new Stick { Kick = true }, new Stick { Dodge = g.P[0].Doing == Doing.Kick && g.P[0].For > 0.1f });
            Assert.IsTrue(g.Events.Any(e => e.Kind == Ev.Read && e.Who == 1));
            Assert.AreEqual(Rules.Slow, g.Pace);
            Assert.AreEqual(0f, g.P[1].Dodge);
            Assert.AreEqual(Doing.Hurt, g.P[0].Doing);
            Assert.AreEqual(0, g.P[1].Hits);
        }

        [Test]
        public void NobodyIsHitTwiceAtOnce()
        {
            var g = Close();
            int i = 0;
            Run(g, 1.1f, who => new Stick { Kick = who == 0 && (i++ / 20) % 2 == 0, Yank = who == 0 && (i / 20) % 2 == 1 });
            Assert.AreEqual(1, g.P[1].Hits);
        }

        [Test]
        public void AMoveNeedsAFreshPress()
        {
            var g = Close(40f);
            Run(g, 2.4f, who => new Stick { Dodge = true, Swing = true });
            Assert.AreEqual(1, g.Events.Count(e => e.Kind == Ev.Dodge && e.Who == 0));
        }

        /// <summary>A line only ever holds on a wall that is there.</summary>
        [Test]
        public void LinesHoldOnHouses()
        {
            int lines = 0;
            for (int seed = 1; seed < 11; seed++)
            {
                var g = new Chase(seed);
                var brains = new[] { new Brain(0.8f, seed), new Brain(0.8f, seed + 20) };
                for (int i = 0; i < 30f / Rules.Dt && !g.Over; i++)
                {
                    g.Step(brains[0].Think(g, 0), brains[1].Think(g, 1));
                    foreach (var e in g.Events.Where(e => e.Kind == Ev.Throw))
                    {
                        lines++;
                        int block = Mathf.FloorToInt(e.At.z / Avenue.Pitch);
                        float at = e.At.z - block * Avenue.Pitch;
                        Assert.IsTrue(g.Avenue.Row(block, e.At.x).Any(l => at >= l.From && at <= l.To && e.At.y <= l.High), $"nothing at {e.At}");
                    }
                    g.Events.Clear();
                }
            }
            Assert.Greater(lines, 100);
        }

        [Test]
        public void TheAvenueHasNoHoles()
        {
            for (int seed = 0; seed < 30; seed++)
                foreach (var row in new Avenue(seed).Lots)
                {
                    float at = 0f;
                    foreach (var l in row) { Assert.AreEqual(at, l.From, 0.001f); Assert.Greater(l.To - l.From, 12.9f); Assert.GreaterOrEqual(l.Front, 42f); at = l.To; }
                    Assert.AreEqual(Avenue.Block, at, 0.001f);
                }
        }

        static (int wins, float length, int hits, int over) Fight(float red, float blue, int games)
        {
            int wins = 0, hits = 0, over = 0; var lengths = new List<float>();
            for (int s = 0; s < games; s++)
            {
                var g = new Chase(s * 7 + 1);
                var brains = new[] { new Brain(red, s), new Brain(blue, s + 1000) };
                Run(g, Rules.Seconds, who => brains[who].Think(g, who));
                lengths.Add(g.Time); hits += g.P[0].Hits + g.P[1].Hits;
                if (g.Over) { over++; if (g.Winner == 0) wins++; }
            }
            lengths.Sort();
            return (wins, lengths[games / 2], hits, over);
        }

        [Test]
        public void FightsAreFairAndEnd([Values(0.15f, 0.5f, 0.85f)] float skill)
        {
            var f = Fight(skill, skill, 200);
            TestContext.WriteLine($"{f.over} of 200 end by a fall, half of them within {f.length:F0} s; red wins {f.wins}, {f.hits / 200f:F1} hits a round");
            Assert.Greater(f.over, 170);
            Assert.That(f.wins / (float)f.over, Is.InRange(0.4f, 0.6f));
            Assert.That(f.length, Is.InRange(12f, 60f));
        }

        [Test]
        public void TheBetterOneWins()
        {
            var f = Fight(0.85f, 0.15f, 200);
            TestContext.WriteLine($"{f.wins} of {f.over}");
            Assert.Greater(f.wins / (float)f.over, 0.65f);
        }

        [Test]
        public void AStickSurvivesTheLine()
        {
            var s = Stick.Unpack(new Stick { Steer = -1f, Swing = true, Dodge = true }.Pack());
            Assert.AreEqual(-1f, s.Steer); Assert.IsTrue(s.Swing && s.Dodge); Assert.IsFalse(s.Kick || s.Yank || s.Dive);
            Assert.AreEqual(Stick.Taps, new Stick { Kick = true, Yank = true, Dodge = true }.Pack() & 31);
            Assert.AreEqual(0f, Stick.Unpack(default(Stick).Pack()).Steer);
        }
    }
}
