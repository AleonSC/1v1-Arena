using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tapes.Sim;
using UnityEngine;

namespace Tapes.Tests
{
    /// <summary>The rules of Run It Back. How to run these: README, "Tests".</summary>
    public class TapesTests
    {
        static IEnumerable<string> Lines => Line.All.Select(l => l.Name);
        static Line Of(string name) => Line.All.First(l => l.Name == name);

        static List<Kind> Run(Runner r, float seconds, Func<int, Runner, Pad> pad)
        {
            var made = new List<Kind>();
            for (int i = 0; i < seconds * 60; i++) { r.Go(pad(i, r)); foreach (var e in r.Events) made.Add(e.Kind); }
            return made;
        }

        [TestCaseSource(nameof(Lines))]
        public void EveryLineLandsAndCanBeCopied(string name)
        {
            var reel = Driver.Shoot(Of(name));
            TestContext.WriteLine($"{reel.Seconds:0.0} s: " + string.Join(", ", reel.Moves.Take(reel.Count).Select(m => $"{m.Kind} {m.T:0.0}")));
            Assert.IsTrue(reel.Good);
            Assert.LessOrEqual(reel.Seconds, Rules.Tape);

            Runner r = new Runner { Step = 0 }; var d = new Driver(Of(name)); var c = new Copy(reel); c.Clear();
            var was = new Stick();
            int wait = Mathf.RoundToInt(Rules.Lead * 0.5f * 60f);
            for (int i = 0; i < 60 * 25 && !c.Done; i++) { var s = i < wait ? new Stick() : Stick.Unpack(d.Think(r).Pack()); r.Go(Match.Of(s, was)); was = s; c.Go(r); }
            Assert.GreaterOrEqual(c.Score, 93, "the same again");

            r = new Runner { Step = 0 }; c.Clear();
            for (int i = 0; i < 60 * 70 && !c.Done; i++) { r.Go(default); c.Go(r); }
            Assert.IsTrue(c.Done, "standing still never ends");
            Assert.Less(c.Score, 25, "standing still");

            r = new Runner { Step = 0 }; c.Clear();
            r.Go(default); c.Go(r);
            for (int i = 0; i < 20 && c.Next < reel.Count; i++) c.Skip(r);
            Assert.AreEqual(reel.Count, c.Next, "skipping sticks");
        }

        [Test]
        public void AFrameComesBackAsItWas()
        {
            var r = new Runner { Step = 0 }; var d = new Driver(Of("Hall pass")); var reel = new Reel(); var was = new Stick();
            for (int i = 0; i < 700; i++)
            {
                var s = Stick.Unpack(d.Think(r).Pack());
                r.Go(Match.Of(s, was)); reel.Add(r); was = s;
                Frame a = r.Frame, b = reel.At(i);
                Assert.Less((a.At - b.At).magnitude, 0.01f);
                Assert.AreEqual(a.Mode, b.Mode);
                Assert.Less(Mathf.Abs(Runner.Turned(a.Yaw - b.Yaw)), 0.02f);
                Assert.Less(Mathf.Abs(Runner.Turned(a.Stride - b.Stride)), 0.06f);
                Assert.AreEqual(a.Flip < 0f, b.Flip < 0f);
                if (a.Flip >= 0f) { Assert.AreEqual(a.Flip, b.Flip, 0.04f); Assert.AreEqual(a.FlipKind, b.FlipKind); }
            }
        }

        [Test]
        public void HighFallsNeedARoll()
        {
            var r = new Runner(); r.Reset(new Vector3(20f, 4.2f, -10f), 0f);
            var left = new Vector2(-1f, 0f);
            Run(r, 2, (i, _) => new Pad { Move = left, Hold = true, Jump = i == 5 });
            Assert.IsTrue(r.Bailed);
            r = new Runner(); r.Reset(new Vector3(20f, 4.2f, -10f), 0f);
            Assert.Contains(Kind.Roll, Run(r, 2, (i, q) => new Pad { Move = left, Hold = true, Jump = i == 5, Slide = q.Mode == Mode.Air && q.Vel.y < -8f }));
            Assert.IsFalse(r.Bailed);
        }

        [Test]
        public void FlipsNeedTime()
        {
            var r = new Runner(); Run(r, 1.5f, (i, _) => new Pad { Hold = true, Jump = i == 2, Flip = i == 28 });
            Assert.IsTrue(r.Bailed);
            r = new Runner(); Run(r, 1.5f, (i, _) => new Pad { Hold = true, Jump = i == 2, Flip = i == 6 });
            Assert.IsFalse(r.Bailed);
        }

        [Test]
        public void NobodyGetsStuckOrOut()
        {
            var dice = new System.Random(7);
            for (int g = 0; g < 60; g++)
            {
                var r = new Runner(); float a = 0f; bool hold = false;
                for (int i = 0; i < 60 * 40; i++)
                {
                    if (i % 25 == 0) { a = (float)dice.NextDouble() * 6.3f; hold = dice.NextDouble() < 0.6; }
                    r.Go(new Pad { Move = new Vector2(Mathf.Sin(a), Mathf.Cos(a)), Hold = hold, Jump = hold && dice.NextDouble() < 0.05, Slide = dice.NextDouble() < 0.02, Flip = dice.NextDouble() < 0.02 });
                    Assert.IsTrue(Mathf.Abs(r.At.x) < 24f && Mathf.Abs(r.At.z) < 18f && r.At.y > -0.01f && r.At.y < 9f, $"lost at {r.At}, {r.Mode}");
                    if (r.Mode == Mode.Run) Assert.IsTrue(Yard.Free(r.At.x, r.At.y + 0.01f, r.At.z), $"inside something at {r.At}");
                }
            }
        }

        static float Play(int seed, float skill, int wear, out int misses)
        {
            var g = new Match { Computer = 0, Turn = wear * 2 + 1 }; // the player records on odd turns
            var b = new Brain(skill, seed); g.Puppet = b;
            var d = new Driver(Line.All[seed % Line.All.Length]);
            misses = 0;
            for (int i = 0; i < 60 * 90 && g.Phase != Phase.Verdict; i++)
            {
                g.Step(b.Think(g, 0), g.Phase == Phase.Record && g.Running ? Stick.Unpack(d.Think(g.Runner).Pack()) : new Stick());
                Assert.AreNotEqual(Phase.Ruined, g.Phase);
            }
            Assert.AreEqual(Phase.Verdict, g.Phase, "the computer is stuck");
            for (int i = 0; i < g.Reel.Count; i++) if (g.Reel.Moves[i].Grade == Grade.Missed) misses++;
            return g.Score;
        }

        [Test]
        public void TheComputerGetsWorseWithTheTape()
        {
            var all = new List<float>();
            foreach (float skill in new[] { 0f, 0.5f, 1f })
            {
                var mean = new float[3];
                for (int wear = 0; wear < 3; wear++) for (int i = 0; i < 70; i++) mean[wear] += Play(i, skill, wear, out _) / 70f;
                TestContext.WriteLine($"skill {skill}: {mean[0]:0} {mean[1]:0} {mean[2]:0}");
                Assert.Greater(mean[0], mean[1]); Assert.Greater(mean[1], mean[2]);
                all.Add(mean.Sum());
            }
            Assert.Greater(all[1], all[0]); Assert.Greater(all[2], all[1]);
        }

        /// <summary>A player who never touches anything loses, and in good time.</summary>
        [Test]
        public void WhoeverDoesNothingLoses([Values(0, 1)] int first)
        {
            var g = new Match(first) { Computer = 0 }; var b = new Brain(0.5f, 4); g.Puppet = b;
            int i = 0;
            for (; i < 60 * 400 && !g.Over; i++) g.Step(b.Think(g, 0), default);
            TestContext.WriteLine($"{i / 60} s, {g.Letters[0]} : {g.Letters[1]}");
            Assert.IsTrue(g.Over); Assert.AreEqual(0, g.Winner); Assert.AreEqual(Rules.Word.Length, g.Letters[1]);
        }

        [Test]
        public void ItEndsEvenIfNobodyDoesAnything()
        {
            var g = new Match();
            int i = 0;
            for (; i < 60 * 900 && !g.Over; i++) g.Step(default, default);
            Assert.IsTrue(g.Over); Assert.AreEqual(-1, g.Winner);
        }

        /// <summary>The computer's own tapes: it lands them in a real game, and films most of what the other one does.</summary>
        [Test]
        public void TheComputerRecordsAndFilms()
        {
            int filmed = 0, all = 0;
            for (int seed = 0; seed < 12; seed++)
            {
                var g = new Match { Computer = 0 }; var b = new Brain(0.5f, seed); g.Puppet = b;
                for (int i = 0; i < 60 * 20 && g.Phase == Phase.Record; i++) g.Step(b.Think(g, 0), default);
                Assert.AreEqual(Phase.Copy, g.Phase, "its tape is no good");
                g = new Match(1) { Computer = 0 }; b = new Brain(0.5f, seed); g.Puppet = b;
                var d = new Driver(Line.All[seed % 7]);
                for (int i = 0; i < 60 * 20 && g.Phase == Phase.Record; i++) g.Step(b.Think(g, 0), g.Running ? Stick.Unpack(d.Think(g.Runner).Pack()) : new Stick());
                for (int i = 0; i < g.Reel.Count; i++) { all++; if (g.Reel.Moves[i].Filmed) filmed++; }
            }
            TestContext.WriteLine($"{filmed} of {all}");
            Assert.Greater(filmed, all * 3 / 4);
        }
    }
}
