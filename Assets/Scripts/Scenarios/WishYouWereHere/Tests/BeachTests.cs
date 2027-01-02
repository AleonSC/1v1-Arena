using System;
using System.Linq;
using Beach.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Beach.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class BeachTests
    {
        static readonly Stick still = default;
        static void Run(Game g, float seconds, Func<Stick> a = null, Func<Stick> b = null) { for (int i = 0; i < Mathf.RoundToInt(seconds / Rules.Frame); i++) g.Step(a?.Invoke() ?? still, b?.Invoke() ?? still); }
        static void Give(Game g, int p, Kind what, float water) { g.P[p].Holds = (int)what; g.Items[(int)what].By = p; g.Items[(int)what].Water = water; }
        static int Many(Game g, Ev kind, int who = 0) => g.Events.Count(e => e.Kind == kind && e.Who == who);
        /// <summary>Until the pelican sees that spot, or doesn't.</summary>
        static void Until(Game g, Vector2 spot, bool sees, float least) { for (int i = 0; i < 9000; i++) { bool all = true; for (float t = 0f; t < least; t += 0.05f) all &= g.Pelican.Sees(g.Time + t, spot) == sees; if (all) return; g.Step(still, still); } Assert.Fail("never"); }
        static readonly Vector2 sea = new Vector2(3f, Shore.Edge(3f) + 1f);

        [Test]
        public void FromTheSeaIntoTheTank()
        {
            var g = new Game(3); var me = g.P[0];
            me.Pos = g.Items[(int)Kind.Bowl].Pos + new Vector2(0f, -0.7f);
            Run(g, 0.05f, () => new Stick { Use = true });
            Assert.AreEqual((int)Kind.Bowl, me.Holds);
            me.Pos = sea; Until(g, sea, false, 2.4f); me.Pos = sea;
            Run(g, 2.1f, () => new Stick { Use = true });
            Assert.AreEqual(12f, g.Items[(int)Kind.Bowl].Water, 1e-3f);
            Assert.AreEqual(1, Many(g, Ev.Full));
            me.Pos = Shore.Tanks[0] + new Vector2(0f, -1.4f);
            Run(g, 0.05f);
            Run(g, 1.4f, () => new Stick { Use = true });
            Assert.AreEqual(12f, me.Tank, 0.2f);
            Assert.AreEqual(0f, g.Items[(int)Kind.Bowl].Water);
            Assert.AreEqual(1, Many(g, Ev.Pour));
            Assert.AreEqual((int)Kind.Bowl, me.Holds, "still in their hands");
        }

        [Test]
        public void RunningSpillsAndWalkingHardlyDoes()
        {
            float Left(bool run) { var g = new Game(3); Give(g, 0, Kind.Pail, 8f); g.P[0].Pos = new Vector2(-4f, -2.9f); Run(g, 1.5f, () => new Stick { Move = Vector2.right, Run = run }); return g.Items[(int)Kind.Pail].Water; }
            Assert.Greater(Left(false), 7.7f);
            Assert.That(Left(true), Is.InRange(5.5f, 7.2f));
        }

        [Test]
        public void ThePaddleKnocksHalfOfItOut()
        {
            var g = new Game(3); Give(g, 1, Kind.Pot, 16f);
            g.P[0].Pos = new Vector2(1f, -1f); g.P[1].Pos = new Vector2(2f, -1f); g.P[0].Yaw = 0f;
            Run(g, 0.05f, () => new Stick { Hit = true });
            Assert.AreEqual(8f, g.Items[(int)Kind.Pot].Water, 0.01f);
            Assert.AreEqual(Act.Stumble, g.P[1].Act);
            Run(g, 1.2f);
            g.P[0].Pos = new Vector2(1f, -1f); g.P[1].Pos = new Vector2(2f, -1f); g.P[0].Yaw = 0f;
            Run(g, 0.05f, () => new Stick { Hit = true });
            Assert.AreEqual(8f, g.Items[(int)Kind.Pot].Water, 0.1f, "not twice in a row");
        }

        [Test]
        public void NobodySwingsWithABathtub()
        {
            var g = new Game(3); Give(g, 0, Kind.Tub, 0f);
            g.P[0].Pos = new Vector2(1f, -1f); g.P[1].Pos = new Vector2(2f, -1f); g.P[0].Yaw = 0f;
            Run(g, 0.05f, () => new Stick { Hit = true });
            Assert.AreEqual(Act.Free, g.P[1].Act);
            Assert.AreEqual(1, Many(g, Ev.No));
        }

        [Test]
        public void ThePelicanEmptiesWhatItSeesFilled()
        {
            var g = new Game(3); Give(g, 0, Kind.Tub, 5f);
            Until(g, sea, true, Rules.Sure + 0.2f); g.P[0].Pos = sea;
            Run(g, Rules.Sure + 0.1f, () => new Stick { Use = true });
            Assert.AreEqual(1, Many(g, Ev.Seen));
            Assert.AreEqual(0f, g.Items[(int)Kind.Tub].Water);
            Assert.AreEqual(Act.Told, g.P[0].Act);
            // Only taking is forbidden
            g = new Game(3); Give(g, 0, Kind.Tub, 5f);
            Until(g, sea, true, Rules.Sure + 0.2f); g.P[0].Pos = sea;
            Run(g, Rules.Sure + 0.1f);
            Assert.AreEqual(0, Many(g, Ev.Seen));
        }

        [Test]
        public void ItLooksAtBothSidesAboutAsMuch()
        {
            float left = 0f, right = 0f, naps = 0f;
            for (int seed = 0; seed < 60; seed++)
            {
                var p = new Pelican(new Foresight.Dice(seed));
                for (float t = 0f; t < Rules.Seconds; t += 0.1f) { if (p.Dozes(t)) naps += 0.1f; else if (p.At(t) < 0f) left += 0.1f; else right += 0.1f; Assert.LessOrEqual(Mathf.Abs(p.At(t + 0.1f) - p.At(t)), Rules.GazeSpeed * 0.1f + 1e-3f, "it jumps"); }
            }
            TestContext.WriteLine($"left {left / 60f:0} s, right {right / 60f:0} s, asleep {naps / 60f:0} s");
            Assert.That(left / right, Is.InRange(0.85f, 1.18f));
            Assert.That(naps / 60f, Is.InRange(12f, 45f));
        }

        [Test]
        public void WhatIsPutDownStaysAndCanBeTakenByAnybody()
        {
            var g = new Game(3); Give(g, 0, Kind.Pail, 8f); foreach (int i in Enumerable.Range(0, g.Items.Length)) if (i != (int)Kind.Pail) g.Items[i].Pos = new Vector2(-6f, 3f);
            g.P[0].Pos = new Vector2(1f, -1f);
            Run(g, 0.05f, () => new Stick { Use = true });
            Assert.AreEqual(Swimmer.Nothing, g.P[0].Holds);
            g.P[0].Pos = new Vector2(-1f, -1f); g.P[1].Pos = g.Items[(int)Kind.Pail].Pos + Vector2.right * 0.6f;
            Run(g, 0.05f, null, () => new Stick { Use = true });
            Assert.AreEqual((int)Kind.Pail, g.P[1].Holds);
            Assert.AreEqual(8f, g.Items[(int)Kind.Pail].Water, 0.01f);
        }

        [Test]
        public void SprintingIsMoreThanTwiceAsFast()
        {
            float Far(bool run) { var g = new Game(3); g.P[0].Pos = new Vector2(-4f, -2.65f); Run(g, 1f, () => new Stick { Move = Vector2.right, Run = run }); return g.P[0].Pos.x + 4f; }
            Assert.Greater(Far(true), 2f * Far(false));
        }

        [Test]
        public void ThreeThingsCanBePunctured()
        {
            var g = new Game(3); var me = g.P[0];
            foreach (var k in new[] { Kind.Pail, Kind.Pot, Kind.Tub, Kind.Bowl })
            {
                me.Pos = g.Items[(int)k].Pos + new Vector2(0f, -0.7f); me.Yaw = 90f;
                Run(g, 0.05f, () => new Stick { Poke = true });
                Run(g, 1f);
            }
            Assert.AreEqual(3, Many(g, Ev.Pop)); Assert.AreEqual(1, Many(g, Ev.No)); Assert.AreEqual(0, me.Pokes);
            Assert.AreEqual(3, g.Items.Count(i => i.Holed)); Assert.IsFalse(g.Items[(int)Kind.Bowl].Holed);
        }

        [Test]
        public void AHoleLetsTheWaterOutButNotIntoTheSea()
        {
            var g = new Game(3); Give(g, 1, Kind.Pail, 10f);
            g.P[0].Pos = new Vector2(1f, -1f); g.P[1].Pos = new Vector2(2f, -1f); g.P[0].Yaw = 0f;
            Run(g, 0.05f, () => new Stick { Poke = true });
            Assert.IsTrue(g.Items[(int)Kind.Pail].Holed, "in the other one's hands");
            Assert.AreEqual(Act.Free, g.P[1].Act, "and that is all");
            Run(g, 2f);
            Assert.That(g.Items[(int)Kind.Pail].Water, Is.InRange(6.5f, 8f));
            // It still fills, and is told to be full only once
            g = new Game(3); Give(g, 0, Kind.Pail, 0f); g.Items[(int)Kind.Pail].Holed = true;
            Until(g, sea, false, 3f); g.P[0].Pos = sea;
            Run(g, 2.5f, () => new Stick { Use = true });
            Assert.AreEqual(10f, g.Items[(int)Kind.Pail].Water, 1e-3f); Assert.AreEqual(1, Many(g, Ev.Full));
            // And what is poured is counted
            g.P[0].Pos = Shore.Tanks[0] + new Vector2(0f, -1.4f); Run(g, 0.05f);
            Run(g, 1.4f, () => new Stick { Use = true });
            Assert.AreEqual(1, Many(g, Ev.Pour)); Assert.Greater(g.P[0].Tank, 9.5f);
        }

        [Test]
        public void WhoeverWakesThePelicanSetsItOnTheOther()
        {
            var g = new Game(3); var me = g.P[0]; var foe = g.P[1];
            for (int i = 0; i < 9000 && !(g.Dozes && g.Pelican.Dozes(g.Time + 3f)); i++) g.Step(still, still);
            Assert.IsTrue(g.Dozes);
            Give(g, 1, Kind.Tub, 0f);
            foe.Pos = new Vector2(5f, Shore.Edge(5f) + 1f);
            // Not from afar
            me.Pos = new Vector2(0f, 2.8f); Run(g, 0.05f, () => new Stick { Use = true });
            Assert.IsTrue(g.Dozes); Assert.AreEqual(0, Many(g, Ev.Wake)); Run(g, 0.05f);
            me.Pos = new Vector2(0f, 3.9f); Run(g, 0.05f, () => new Stick { Use = true });
            Assert.AreEqual(1, Many(g, Ev.Wake)); Assert.IsFalse(g.Dozes);
            Run(g, 2.9f, null, () => new Stick { Use = true });
            Assert.AreEqual(1, Many(g, Ev.Seen, 1)); Assert.AreEqual(0f, g.Items[(int)Kind.Tub].Water);
            // Later it goes by its plan again
            Run(g, 8f);
            Assert.AreEqual(g.Pelican.At(g.Time), g.Gaze, 1e-3f); Assert.AreEqual(g.Pelican.Dozes(g.Time), g.Dozes);
        }

        [Test]
        public void ThePelicanCannotBeWokenWhileItIsAwake()
        {
            var g = new Game(3); Assert.IsFalse(g.Dozes);
            g.P[0].Pos = new Vector2(0f, 3.9f); Run(g, 0.05f, () => new Stick { Use = true });
            Assert.AreEqual(0, Many(g, Ev.Wake)); Assert.AreEqual(0f, g.Woke);
        }

        [Test]
        public void AFullTankWinsAtOnce()
        {
            var g = new Game(3); Give(g, 1, Kind.Pail, 8f); g.P[1].Tank = Rules.Tank - 2f; g.P[1].Pos = Shore.Tanks[1] + new Vector2(0f, -1.4f);
            Run(g, 1f, null, () => new Stick { Use = true });
            Assert.IsTrue(g.Over); Assert.AreEqual(1, g.Winner); Assert.AreEqual(1, Many(g, Ev.Brim, 1));
        }

        [Test]
        public void EverythingLiesWhereItCanBeReached()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var g = new Game(seed);
                for (int i = 0; i < g.Items.Length; i++)
                {
                    var at = g.Items[i].Pos;
                    Assert.Less((Shore.Clear(at, Rules.Body) - at).magnitude, 0.6f, $"{(Kind)i} of {seed}");
                    Assert.IsFalse(Shore.Wet(at));
                    for (int k = 0; k < i; k++) Assert.Greater((g.Items[k].Pos - at).magnitude, 0.9f, $"{(Kind)i} and {(Kind)k} of {seed}");
                }
            }
        }

        /// <summary>Two bots: how full the tanks get, and that a better one wins.</summary>
        [Test]
        public void BotsPlayWholeGames([Values(0f, 0.5f, 1f)] float skill)
        {
            var got = new float[24]; int even = 0, first = 0, seen = 0, hits = 0, brims = 0, takes = 0, pops = 0, wakes = 0; float ends = 0f; var used = new int[Shore.Vessels.Length];
            for (int k = 0; k < 12; k++)
            {
                var g = new Game(k + 40); Brain a = new Brain(skill, k), b = new Brain(skill, k + 50);
                while (!g.Over) g.Step(Stick.Unpack(a.Think(g, 0).Pack()), Stick.Unpack(b.Think(g, 1).Pack()));
                got[k * 2] = g.P[0].Tank; ends += g.Time; foreach (var e in g.Events) if (e.Kind == Ev.Pour) used[e.N]++; got[k * 2 + 1] = g.P[1].Tank;
                if (g.Winner < 0) even++; if (g.Winner == 0) first++;
                seen += g.Events.Count(e => e.Kind == Ev.Seen); hits += g.Events.Count(e => e.Kind == Ev.Hit); brims += g.Events.Count(e => e.Kind == Ev.Brim); takes += g.Events.Count(e => e.Kind == Ev.Take); pops += g.Events.Count(e => e.Kind == Ev.Pop); wakes += g.Events.Count(e => e.Kind == Ev.Wake);
            }
            Array.Sort(got);
            TestContext.WriteLine($"skill {skill}: {got[0]:0} to {got[23]:0} litres, half of them above {got[12]:0}; {first} of 12 to the first, {even} draws, {brims} to the brim; a game has {seen / 12f:0.0} whistles, {hits / 12f:0.0} hits, {takes / 12f:0.0} things picked up, {pops / 12f:0.0} holes, {wakes / 12f:0.0} times awake, and lasts {ends / 12f:0} s. Trips: " + string.Join(", ", used.Select((n, i) => $"{(Kind)i} {n}")));
            Assert.Greater(got[0], 15f); Assert.Greater(pops, 0); Assert.Greater(wakes, 0);
        }

        [Test]
        public void TheBetterBotWins()
        {
            int won = 0;
            for (int k = 0; k < 16; k++)
            {
                var g = new Game(k + 90); int good = k % 2; Brain a = new Brain(good == 0 ? 0.9f : 0.2f, k), b = new Brain(good == 1 ? 0.9f : 0.2f, k + 50);
                while (!g.Over) g.Step(a.Think(g, 0), b.Think(g, 1));
                if (g.Winner == good) won++;
            }
            Assert.GreaterOrEqual(won, 12);
        }
    }
}
