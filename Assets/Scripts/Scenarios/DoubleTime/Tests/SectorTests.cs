using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sector.Sim;
using UnityEngine;

namespace Sector.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class SectorTests
    {
        static readonly Stick none = default, fire = new Stick { Fire = true };

        /// <summary>Somebody who presses the right thing, off by that much, except on these.</summary>
        sealed class Finger
        {
            public Func<Match, int, float> Off = (g, n) => 0f;
            public Stick Think(Match g, int who)
            {
                ref var r = ref g.P[who];
                if (r.Down || !g.Find(r, r.First, out var n) || Match.Until(r, n) + Off(g, r.First) > Rules.Dt * 1.01f) return none;
                if (n.Kind != Kind.Aim) return fire;
                return new Stick { Left = n.Way == 0, Right = n.Way == 1, Up = n.Way == 2, Down = n.Way == 3 };
            }
        }

        static List<Moment> Play(Match g, Func<Stick> a, Func<bool> until, float most = 150f)
        {
            var all = new List<Moment>();
            for (int i = 0; i < most / Rules.Dt && !until(); i++) { g.Step(a(), none); all.AddRange(g.Events.Where(e => e.Who == 0)); g.Events.Clear(); }
            return all;
        }

        [Test]
        public void PerfectShotsMakeThemFaster()
        {
            var g = new Match(1); var f = new Finger();
            var all = Play(g, () => f.Think(g, 0), () => g.Over);
            TestContext.WriteLine($"{g.Time:F1} s, {all.Count(e => e.Kind == Ev.Shot)} targets");
            Assert.AreEqual(0, g.Winner);
            Assert.IsTrue(all.Where(e => e.Kind == Ev.Shot || e.Kind == Ev.Pull || e.Kind == Ev.Load).All(e => e.Quality == 3));
            Assert.AreEqual(g.Course.Marks.Sum(m => m.Length), all.Count(e => e.Kind == Ev.Shot));
            Assert.IsTrue(all.Where(e => e.Kind == Ev.Fire).All(e => e.Much == 10));
            Assert.AreEqual(6, all.Count(e => e.Kind == Ev.Load), "two cells for a perfect one");
            Assert.AreEqual(Rules.Fast, g.P[0].Speed, 0.001f);
            Assert.That(g.Time, Is.InRange(40f, 65f));
        }

        [Test]
        public void EveryZapCostsABarUntilTheyAreStunned()
        {
            var g = new Match(1);
            g.P[0].Speed = Rules.Fast;
            var bars = new List<int>();
            for (int i = 0; i < 40f / Rules.Dt && !g.P[0].Stunned; i++) { g.Step(none, none); foreach (var e in g.Events) if (e.Who == 0 && e.Kind == Ev.Zap) { bars.Add(Rules.Tier(g.P[0].Speed)); Assert.AreEqual(bars.Count, g.P[0].Charge); } g.Events.Clear(); }
            Assert.AreEqual("3 2 1 0", string.Join(" ", bars));
            Assert.IsTrue(g.P[0].Down, "the fifth is the stun");
            Assert.AreEqual(0, g.P[0].Charge);
        }

        [Test]
        public void FromTheStartItTakesThree()
        {
            var g = new Match(1);
            var all = Play(g, () => none, () => g.P[0].Stunned);
            Assert.AreEqual(2, all.Count(e => e.Kind == Ev.Zap));
            Assert.AreEqual(Ev.Stun, all.Last().Kind);
        }

        /// <summary>Missing it costs nothing yet. It zaps them when they come past, and each one only does that once.</summary>
        [Test]
        public void ATargetZapsThemAsTheyComePast()
        {
            var g = new Match(1); var f = new Finger { Off = (m, n) => n == 1 ? 9f : 0f };
            Play(g, () => f.Think(g, 0), () => g.P[0].Angry != 0);
            float speed = 0f, there = g.Course.Place(0, g.Course.Marks[0][1].Beat) + Rules.Range - Rules.Arc;
            Assert.Less(g.P[0].At, there - 2f);
            var all = Play(g, () => { speed = g.P[0].Speed; return f.Think(g, 0); }, () => g.P[0].Charge > 0);
            Assert.That(g.P[0].At, Is.InRange(there - 0.2f, there + 0.2f));
            Assert.AreEqual(speed - Rules.Bar, g.P[0].Speed, 1e-4f);
            Assert.AreEqual(1, all.Count(e => e.Kind == Ev.Zap));
            all = Play(g, () => f.Think(g, 0), () => g.P[0].Phase == Phase.Aim);
            Assert.AreEqual(0, all.Count(e => e.Kind == Ev.Zap));
            Assert.AreEqual(0, g.P[0].Charge, "it wears off as they get faster");
        }

        /// <summary>None is left behind: whatever is missed has zapped them before the board, unless they were stunned meanwhile.</summary>
        [Test]
        public void EveryMissIsPaidFor([Values(1, 2, 3)] int seed)
        {
            var g = new Match(seed); var b = new Brain(0f, seed); var dice = new System.Random(seed);
            Stick Clumsy() { var s = b.Think(g, 0); return dice.NextDouble() < 0.3 ? none : s; }
            int open = 0;
            while (!g.Over)
            {
                g.Step(Clumsy(), none);
                foreach (var e in g.Events) if (e.Who == 0) { if (e.Kind == Ev.Miss) open++; else if (e.Kind == Ev.Zap) open--; else if (e.Kind == Ev.Stun) open = 0; else if (e.Kind == Ev.Pull) Assert.AreEqual(0, open); }
                g.Events.Clear();
                Assert.LessOrEqual(open, 4);
            }
        }

        /// <summary>The song stops with them, they are counted in for two beats, and nothing has to be hit before that. And nobody is stunned in mid-air.</summary>
        [Test]
        public void TheyRecover([Values(1, 2, 3)] int seed, [Values(0, 4, 9, 14)] int first)
        {
            var g = new Match(seed); var f = new Finger { Off = (m, n) => n < first ? 0f : 9f };
            Play(g, () => f.Think(g, 0), () => g.P[0].Stunned);
            float beat = g.P[0].Beat, at = g.P[0].At;
            Play(g, () => none, () => g.P[0].StunFor > 1f);
            Assert.AreEqual(beat, g.P[0].Beat);
            g.Course.Hop(g.P[0].At, out float up, out float low);
            Assert.AreEqual(0f, up + low);
            Play(g, () => none, () => !g.P[0].Down);
            Assert.AreEqual(3, Rules.Tier(g.P[0].Speed) + 1);
            Assert.IsTrue(g.Find(g.P[0], g.P[0].First, out var next));
            Assert.Greater(Match.Until(g.P[0], next), 2f * Match.Spb(g.P[0]));
            Assert.GreaterOrEqual(g.P[0].At, at);
        }

        [Test]
        public void WhoeverDoesNothingStillGetsSomewhere()
        {
            var g = new Match(4);
            Play(g, () => none, () => g.P[0].Phase == Phase.Load, 115f);
            Assert.AreEqual(Phase.Load, g.P[0].Phase, "a run of stuns has to end at the board");
            Assert.AreEqual(0, g.P[0].Score1);
        }

        [Test]
        public void ShotsAtNothingCostALittle()
        {
            var g = new Match(1);
            Play(g, () => none, () => g.P[0].Beat > 0.5f);
            g.Step(fire, none);
            Assert.AreEqual(1f - Rules.Dry, g.P[0].Speed, 1e-4f);
        }

        [TestCase(0f, 3), TestCase(0.06f, 2), TestCase(-0.06f, 2), TestCase(0.11f, 1), TestCase(-0.11f, 1)]
        public void TimingDecides(float off, int quality)
        {
            var g = new Match(1); var f = new Finger { Off = (m, n) => off };
            var all = Play(g, () => f.Think(g, 0), () => g.P[0].Beat > 9f);
            Assert.IsTrue(all.Count > 2 && all.All(e => e.Kind == Ev.Shot && e.Quality == quality && (Mathf.Abs(off) < 0.01f || e.Late == off > 0f)), string.Join(", ", all.Select(e => e.Kind + " " + e.Quality)));
        }

        [Test]
        public void TheWrongWayMissesTheMiddle()
        {
            var g = new Match(1); var f = new Finger();
            Play(g, () => f.Think(g, 0), () => g.P[0].Phase == Phase.Aim);
            Assert.AreEqual(Rules.Away, g.P[0].Sights.magnitude, 0.01f);
            Stick Wrong() { var s = f.Think(g, 0); return s.Fire || !s.Any ? s : new Stick { Left = s.Right, Right = s.Left, Up = s.Down, Down = s.Up }; }
            var all = Play(g, Wrong, () => g.P[0].Phase == Phase.Load);
            Assert.Less(all.First(e => e.Kind == Ev.Fire).Much, 6);
        }

        [Test]
        public void ABullseyeIsAFlyingStart()
        {
            Assert.Greater(Rules.Tier(Rules.Start(10)), Rules.Tier(Rules.Start(0)));
            var g = new Match(2); var f = new Finger();
            Play(g, () => f.Think(g, 0), () => g.P[0].Leg == 1);
            Assert.AreEqual(Rules.Start(10), g.P[0].Speed, 1e-4f);
        }

        /// <summary>They only ever run forwards, and without jumps.</summary>
        [Test]
        public void TheirFeetFollowTheSong([Values(1, 2, 3, 4)] int seed)
        {
            var g = new Match(seed); var b = new[] { new Brain(0f, seed), new Brain(0.5f, seed + 9) };
            var was = new float[2];
            while (!g.Over && g.Time < 150f)
            {
                g.Step(b[0].Think(g, 0), b[1].Think(g, 1)); g.Events.Clear();
                for (int i = 0; i < 2; i++) { Assert.GreaterOrEqual(g.P[i].At, was[i]); Assert.Less((g.P[i].At - was[i]) / Rules.Dt, 16f, $"{g.P[i].Phase}, beat {g.P[i].Beat} of leg {g.P[i].Leg}, stunned {g.P[i].Stunned}"); was[i] = g.P[i].At; }
            }
            Assert.IsTrue(g.Over);
        }

        [Test]
        public void BetterBotsWin()
        {
            string Text(float s) => s.ToString("0.0");
            foreach (var (a, b) in new[] { (0f, 0.5f), (0.5f, 1f) })
            {
                int wins = 0, stuns = 0; float time = 0f;
                const int Games = 120;
                for (int i = 0; i < Games; i++)
                {
                    var g = new Match(i); Brain x = new Brain(a, i), y = new Brain(b, i + 500);
                    while (!g.Over) { g.Step(x.Think(g, 0), y.Think(g, 1)); foreach (var e in g.Events) if (e.Kind == Ev.Stun) stuns++; g.Events.Clear(); }
                    wins += g.Winner; time += g.Time;
                }
                TestContext.WriteLine($"{Text(b)} beats {Text(a)} in {wins * 100 / Games}%, {time / Games:F1} s, {stuns / (float)Games:F2} stuns");
                Assert.Greater(wins, Games * 6 / 10);
                Assert.Less(time / Games, Rules.Seconds * 0.7f);
            }
        }

        /// <summary>Every target stands on something that is in the recording.</summary>
        [Test]
        public void TheSongHasEveryBeat()
        {
            for (int leg = 0; leg < Rules.Legs; leg++)
                foreach (var (phase, from, to) in new[] { (Phase.Run, -4f, 32.5f), (Phase.Aim, 0f, 9f), (Phase.Load, 0f, 30f), (Phase.Done, 0f, 60f) })
                {
                    if (leg == 2 && (phase == Phase.Aim || phase == Phase.Load)) continue;
                    for (float b = from; b < to; b += 0.25f) { float at = Song.Beat(phase, leg, b); Assert.IsTrue(at >= Song.From && at < Song.Cut || at >= Song.Goes && at < Song.End, $"{phase} {leg} {b}: {at}"); }
                }
        }

        [Test]
        public void ThereIsTimeForEveryTarget()
        {
            foreach (var leg in new Course(1).Marks)
            {
                Assert.LessOrEqual(leg.Length, 48);
                for (int i = 1; i < leg.Length; i++) Assert.GreaterOrEqual(leg[i].Beat - leg[i - 1].Beat, 0.5f);
            }
        }
    }
}
