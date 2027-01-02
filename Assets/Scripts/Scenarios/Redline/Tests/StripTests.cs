using System;
using System.Collections.Generic;
using NUnit.Framework;
using Strip.Sim;
using UnityEngine;

namespace Strip.Tests
{
    public class StripTests
    {
        static readonly Chart First = Chart.Of(0);

        /// <summary>A driver made of rules: how far off the beat they are, and what they leave out.</summary>
        sealed class Driver
        {
            /// <summary>Seconds after the beat, for the pedal, for the lever and for the start.</summary>
            public float Tap, Shift, React;
            /// <summary>Every so many taps they leave one out, or put one in where none belongs.</summary>
            public int Skip = 9999, Extra = 9999;
            /// <summary>The gear they never change out of.</summary>
            public int Stay = -1;

            public Pad Drive(in Car c, Chart chart)
            {
                // The step to come is the one that counts.
                float now = c.Clock + Rules.Dt - chart.Green;
                var p = new Pad();
                if (c.Note < chart.Taps.Length) { float at = chart.Taps[c.Note] + Tap; p.Gas = c.Note % Skip != Skip - 1 && now >= at && now < at + 0.05f; }
                if (c.Note % Extra == Extra - 1 && c.Note > 3) { float wrong = chart.Taps[c.Note] - 0.17f; p.Gas |= now >= wrong && now < wrong + 0.03f; }
                float push = chart.Due(c.Gear) + (c.Gear == 0 ? React : Shift);
                if (c.Gear < Rules.Gears && c.Gear != Stay && now >= push && c.Tick % 10 < 5) { if (Rules.Row(c.Gear + 1) > 0) p.Up = true; else p.Down = true; }
                return p;
            }
        }

        static Car Finish(Driver d, int run = 0, int song = 0)
        {
            var c = Car.Fresh(); var chart = Chart.Of(run, song);
            for (int i = 0; i < 9000 && !c.Done; i++) c.Step(d.Drive(c, chart), chart);
            return c;
        }

        static Car Hold(Car c, float seconds, Pad pad, Chart chart = null)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Rules.Dt); i++) c.Step(pad, chart ?? First);
            return c;
        }

        /// <summary>A car that did everything right, this many seconds after green.</summary>
        static Car Until(float now, Driver d = null, Chart chart = null)
        {
            var c = Car.Fresh(); chart ??= First; d ??= new Driver();
            while (c.Clock - chart.Green < now) c.Step(d.Drive(c, chart), chart);
            return c;
        }

        [Test]
        public void APerfectRunHitsEveryBeat()
        {
            for (int run = 0; run < Rules.MostRuns; run++)
            for (int song = 0; song < Tour.Places; song++)
            {
                var c = Finish(new Driver(), run, song);
                Assert.That(c.Finish, Is.InRange(17f, 21f), $"run {run}, song {song}");
                Assert.That(c.Trap * 3.6f, Is.InRange(170f, 260f));
                Assert.AreEqual(Rules.Gears, c.Gear); Assert.AreEqual(Rules.Gears, c.Perfects); Assert.AreEqual(0, c.Fouls + c.Ground);
                Assert.AreEqual(c.Chances, c.Hits); Assert.AreEqual(c.Hits, c.Best); Assert.AreEqual(1f, c.Groove);
            }
        }

        [Test]
        public void KeepingTimeIsWhatWins()
        {
            float best = Finish(new Driver()).Finish, good = Finish(new Driver { Tap = 0.075f, Shift = 0.1f, React = 0.1f }).Finish;
            float some = Finish(new Driver { Skip = 4 }).Finish, none = Finish(new Driver { Skip = 1 }).Finish, wild = Finish(new Driver { Extra = 3 }).Finish;
            Assert.Greater(good, best + 0.2f); Assert.Greater(some, best + 0.15f); Assert.Greater(none, some + 0.8f); Assert.Greater(wild, best + 0.02f);
            // Every gear counts, and not changing at all counts most.
            Assert.Greater(Finish(new Driver { Shift = 0.4f }).Finish, best + 0.8f);
            for (int gear = 1; gear < Rules.Gears; gear++) Assert.Greater(Finish(new Driver { Stay = gear }).Finish, best + (gear == Rules.Gears - 1 ? 0.45f : 1.5f), "gear " + gear);
            // Leaving late.
            Assert.Greater(Finish(new Driver { React = 0.5f }).Finish, best + 0.4f);
        }

        [Test]
        public void HammeringThePedalDoesNotHelp()
        {
            var c = Car.Fresh(); var d = new Driver { Skip = 1 };
            while (!c.Done) { var p = d.Drive(c, First); p.Gas = c.Tick % 14 < 7; c.Step(p, First); }
            Assert.Greater(c.Finish, Finish(new Driver { Tap = 0.075f, Shift = 0.1f }).Finish + 0.5f);
            Assert.Less(c.Best, 12);
        }

        [Test]
        public void ChartsCanBePlayed()
        {
            for (int run = 0; run < Rules.MostRuns; run++)
            for (int song = 0; song < Tour.Places; song++)
            {
                var chart = Chart.Of(run, song);
                Assert.AreEqual(Rules.Gears, chart.Shifts.Length); Assert.AreEqual(0f, chart.Shifts[0]);
                Assert.Greater(chart.Green - Rules.Ambers * chart.Beat, Rules.RollTime + 0.2f);
                if (run > 0) for (int other = 0; other < Tour.Places; other++) Assert.Greater(chart.Tempo, Chart.Of(run - 1, other).Tempo);
                for (int bar = 0; bar < Chart.Bars; bar++) Assert.AreEqual(8, chart.Bar(bar).Length);
                // One press never counts for two, and there's a moment to breathe before the lever.
                for (int i = 1; i < chart.Taps.Length; i++) Assert.GreaterOrEqual(chart.Taps[i] - chart.Taps[i - 1], 0.17f);
                foreach (float s in chart.Shifts) if (s > 0f) foreach (float t in chart.Taps) Assert.That(Mathf.Abs(t - s), Is.GreaterThan(chart.Beat * 0.9f).Or.GreaterThan(Rules.Good + Rules.ShiftGood));
                foreach (float s in chart.Shifts) Assert.AreEqual(0f, Mathf.Abs(s / chart.Beat - Mathf.Round(s / chart.Beat / 4f) * 4f), 1e-3f);
            }
        }

        [Test]
        public void EverySongIsPlayedDifferently()
        {
            for (int run = 0; run < Rules.MostRuns; run++)
                for (int a = 0; a < Tour.Places; a++)
                {
                    var one = Chart.Of(run, a);
                    // None of them is much more work than another, and all change gear on the same beats.
                    Assert.That(one.Taps.Length, Is.InRange(Chart.Of(run).Taps.Length * 0.8f, Chart.Of(run).Taps.Length * 1.25f), $"run {run}, song {a}");
                    for (int g = 0; g < Rules.Gears; g++) Assert.AreEqual(Chart.Of(run).Shifts[g] / Chart.Of(run).Beat, one.Shifts[g] / one.Beat, 1e-2f);
                    for (int b = 0; b < a; b++)
                    {
                        int same = 0;
                        for (int bar = 0; bar < 12; bar++) if (one.Bar(bar) == Chart.Of(run, b).Bar(bar)) same++;
                        Assert.Less(same, 8, $"run {run}, songs {a} and {b}");
                    }
                }
        }

        [Test]
        public void NoTwoRunsOfAMatchAreInTheSamePlace()
        {
            Assert.GreaterOrEqual(Tour.Places, Rules.MostRuns);
            Assert.AreEqual(Tour.Places, Tour.Where.Length); Assert.AreEqual(Tour.Places, Tour.Songs.Length);
            var first = new int[Tour.Places];
            for (int seed = 1; seed < 1000; seed++)
            {
                var seen = new HashSet<int>();
                for (int run = 0; run < Rules.MostRuns; run++) { int at = Tour.At(seed, run); Assert.That(at, Is.InRange(0, Tour.Places - 1)); Assert.IsTrue(seen.Add(at)); }
                first[Tour.At(seed, 0)]++;
                for (int last = -1; last < Tour.Places; last++) Assert.AreNotEqual(last, Tour.At(Tour.Fresh(seed, last), 0));
            }
            foreach (int n in first) Assert.Greater(n, 120); // each of them about as often
        }

        [Test]
        public void BothSidesAreInTheSamePlace()
        {
            for (int seed = 1; seed < 40; seed += 7)
            {
                var net = new Net(seed, 0.05f, 0.02f);
                Driver a = new Driver(), b = new Driver { Tap = 0.07f, Shift = 0.09f };
                var places = new HashSet<int>();
                Assert.AreEqual(0, net.Guest.Meet.Seed); // not told yet
                for (int i = 0; i < 60 * 150 && net.Host.Meet.Champion < 0; i++)
                {
                    net.Frame(1f / 60f, a.Drive(net.Host.Meet.Cars[0], net.Host.Meet.Chart), b.Drive(net.Guest.Meet.Cars[1], net.Guest.Meet.Chart));
                    if (!net.Guest.Ready || net.Guest.Meet.Run != net.Host.Meet.Run) continue;
                    Assert.AreSame(net.Host.Meet.Chart, net.Guest.Meet.Chart);
                    places.Add(net.Guest.Meet.Place);
                }
                Assert.AreEqual(0, net.Host.Meet.Champion); Assert.AreEqual(2, places.Count);
            }
        }

        [Test]
        public void TapsAreGradedByTheBeat()
        {
            Grade At(float off) { var c = Until(First.Taps[4] + off - Rules.Dt * 0.5f, new Driver { Skip = 5 }); int was = c.Tapped; c = Hold(c, Rules.Dt, new Pad { Gas = true }); Assert.AreEqual(was + 1, c.Tapped); return c.LastTap; }
            Assert.AreEqual(Grade.Perfect, At(0f)); Assert.AreEqual(Grade.Perfect, At(-0.04f)); Assert.AreEqual(Grade.Perfect, At(0.04f));
            Assert.AreEqual(Grade.Good, At(-0.08f)); Assert.AreEqual(Grade.Good, At(0.08f)); Assert.AreEqual(Grade.Stray, At(-0.2f));
            var late = Until(First.Taps[4] + 0.12f, new Driver { Skip = 5 });
            Assert.AreEqual(Grade.Missed, late.LastTap); Assert.AreEqual(0, late.Streak);
        }

        [Test]
        public void ShiftsAreGradedByTheBeat()
        {
            for (int gear = 1; gear < Rules.Gears; gear++)
            {
                Car At(float off) { var c = Until(First.Due(gear) + off - Rules.Dt * 0.5f, new Driver { Stay = gear }); Assert.AreEqual(gear, c.Gear); bool to = Rules.Row(gear + 1) > 0; return Hold(c, Rules.Dt, new Pad { Up = to, Down = !to }); }
                Assert.AreEqual(Grade.Perfect, At(0f).LastShift); Assert.AreEqual(Grade.Good, At(-0.1f).LastShift); Assert.AreEqual(Grade.Good, At(0.1f).LastShift);
                Assert.AreEqual(Grade.Late, At(0.3f).LastShift); Assert.AreEqual(gear + 1, At(0.3f).Gear);
                var early = At(-0.4f);
                Assert.AreEqual(Grade.Early, early.LastShift); Assert.AreEqual(gear, early.Gear); Assert.AreEqual(1, early.Ground);
            }
        }

        [Test]
        public void TheNeedleIsInTheGreenWhenTheBeatComes()
        {
            for (int run = 0; run < 3; run++)
                for (int gear = 1; gear < Rules.Gears; gear++)
                for (int song = 0; song < Tour.Places; song++)
                {
                    var chart = Chart.Of(run, song); var d = new Driver { Stay = gear };
                    Assert.Less(Until(chart.Due(gear) - 0.45f, d, chart).Revs, Rules.GreenLow, $"run {run}, gear {gear}");
                    Assert.That(Until(chart.Due(gear), d, chart).Revs, Is.InRange(Rules.GreenLow, Rules.GreenHigh));
                    var over = Until(chart.Due(gear) + 0.4f, d, chart);
                    Assert.IsTrue(over.Over(chart)); Assert.Greater(over.Revs, Rules.GreenHigh - 500f);
                    Assert.Less(Hold(over, 0.3f, default, chart).V, over.V); // and it goes no faster there
                }
        }

        [Test]
        public void TheLeverOnlyGoesWhereTheNextGearIs()
        {
            // Pushing on the way it already points does nothing, whenever that is.
            var c = Until(First.Due(1) - Rules.Dt, new Driver { Stay = 1 });
            c = Hold(c, 0.05f, new Pad { Up = true });
            Assert.AreEqual(1, c.Gear); Assert.AreEqual(0, c.Ground);
            // Held, it changes gear once.
            c = Hold(c, 1f, new Pad { Down = true });
            Assert.AreEqual(2, c.Gear); Assert.AreEqual(2, c.Shifted);
            for (int gear = 1; gear <= Rules.Gears; gear++) { Assert.AreEqual(gear % 2 == 1 ? 1 : -1, Rules.Row(gear)); Assert.AreEqual((gear + 1) / 2 - 2, Rules.Lane(gear)); }
        }

        [Test]
        public void ARedLightKillsTheEngineForAWhile()
        {
            var c = Finish(new Driver { React = -0.5f });
            Assert.GreaterOrEqual(c.Fouls, 1);
            Assert.GreaterOrEqual(c.Gone, Rules.Penalty * First.Beat - 0.01f);
            Assert.Greater(c.Finish, Finish(new Driver()).Finish + 0.8f);
        }

        [Test]
        public void NobodyMovesBeforeGreenAndEverybodyIsAtTheLine()
        {
            var c = Hold(Car.Fresh(), Rules.RollTime + 0.3f, new Pad { Gas = true });
            Assert.AreEqual(0f, c.S, 1e-3f); Assert.AreEqual(0f, c.V, 1e-3f);
            // A touch early is still a start, but nobody moves before it's green.
            c = Until(-0.05f, new Driver { React = -0.09f });
            Assert.AreEqual(1, c.Gear); Assert.AreEqual(0f, c.S, 1e-3f); Assert.AreEqual(0, c.Fouls);
            Assert.AreEqual(0f, c.Gone);
        }

        [Test]
        public void ACarStopsAfterTheLine()
        {
            var c = Hold(Finish(new Driver()), 24f, default);
            Assert.Less(c.V, 1f); Assert.Less(c.S, 960f);
        }

        [Test]
        public void SomeoneWhoNeverMovesLoses()
        {
            var host = new Host(5);
            var d = new Driver();
            for (int i = 0; i < 60 * 150 && host.Meet.Champion < 0; i++) host.Run(1f / 60f, default, d.Drive(host.Meet.Cars[1], host.Meet.Chart), true);
            Assert.AreEqual(1, host.Meet.Champion); Assert.AreEqual(2, host.Meet.Wins[1]); Assert.AreEqual(0, host.Meet.Wins[0]);
            Assert.AreEqual(0f, host.Meet.Slips[0].Time); Assert.Greater(host.Meet.Slips[1].Time, 14f);
        }

        [Test]
        public void ARunEndsEvenIfNobodyMoves()
        {
            var host = new Host(5);
            for (int i = 0; i < 60 * 400 && host.Meet.Champion < 0; i++) host.Run(1f / 60f, default, default, true);
            Assert.AreEqual(Meet.Nobody, host.Meet.Champion); Assert.AreEqual(0, host.Meet.Wins[0] + host.Meet.Wins[1]);
            // One who gets there late still beats one who never left.
            host = new Host(5);
            var slow = new Driver { React = 5f };
            for (int i = 0; i < 60 * 400 && host.Meet.Champion < 0; i++) host.Run(1f / 60f, default, slow.Drive(host.Meet.Cars[1], host.Meet.Chart), true);
            Assert.AreEqual(1, host.Meet.Champion);
        }

        [Test]
        public void TheEventsTellTheStory()
        {
            var host = new Host(9);
            Driver a = new Driver(), b = new Driver { Shift = 0.3f, React = 0.2f };
            for (int i = 0; i < 60 * 150 && host.Meet.Champion < 0; i++) host.Run(1f / 60f, a.Drive(host.Meet.Cars[0], host.Meet.Chart), b.Drive(host.Meet.Cars[1], host.Meet.Chart), true);
            int Count(Happening kind, int who = 0) { int n = 0; foreach (var m in host.Happened) if (m.Kind == kind && m.Who == who) n++; return n; }
            Assert.AreEqual(2, Count(Happening.Run)); Assert.AreEqual(6, Count(Happening.Amber)); Assert.AreEqual(2, Count(Happening.Green));
            Assert.AreEqual(2, Count(Happening.Launch)); Assert.AreEqual(2, Count(Happening.Launch, 1)); Assert.AreEqual(10, Count(Happening.Shift));
            Assert.Greater(Count(Happening.Tap), 60); Assert.AreEqual(Count(Happening.Tap), Count(Happening.Tap, 1), 14);
            Assert.AreEqual(2, Count(Happening.Finish)); Assert.AreEqual(1, Count(Happening.Won)); Assert.AreEqual(1, Count(Happening.Match));
            Assert.IsTrue(host.Happened.Exists(m => m.Kind == Happening.Shift && m.Who == 1 && m.What == (int)Grade.Late));
        }

        static float Drive(float skill, int seed, int run, out Car c)
        {
            var brain = new Brain(skill, seed); var chart = Chart.Of(run, seed % Tour.Places);
            c = Car.Fresh();
            while (!c.Done) c.Step(brain.Think(c, chart), chart);
            return c.Finish;
        }

        [Test]
        public void BetterBotsAreFaster()
        {
            float Mean(float skill)
            {
                float sum = 0f, hits = 0f;
                for (int i = 0; i < 90; i++) { float t = Drive(skill, i * 7 + 1, i % 3, out var c); Assert.Less(t, 29f, "seed " + i); sum += t; hits += (float)c.Hits / c.Chances; }
                Debug.Log($"Redline's bot at {skill}: {sum / 90f:0.00} s, {hits / 0.9f:0} % of the beats");
                return sum / 90f;
            }
            float easy = Mean(0f), medium = Mean(0.5f), hard = Mean(1f), best = Finish(new Driver()).Finish;
            Assert.Greater(easy, medium + 0.3f); Assert.Greater(medium, hard + 0.3f); Assert.Greater(hard, best - 0.5f);
        }

        [Test]
        public void ACarSurvivesTheTape()
        {
            var c = Hold(Until(6.1f), 0.05f, new Pad { Gas = true, Up = true });
            var data = new float[Car.Size];
            var t = new Hockey.Sim.Tape(data).Start(true); c.Sync(t);
            Assert.AreEqual(Car.Size, t.At);
            var d = default(Car); d.Sync(t.Start(false));
            Assert.AreEqual(c, d);
            var m = new Meet(); t = new Hockey.Sim.Tape(new float[Meet.Size]).Start(true); m.Sync(t);
            Assert.AreEqual(Meet.Size, t.At);
        }

        /// <summary>A cable between two machines, with messages that take a while, and never the same while.</summary>
        sealed class Net
        {
            public readonly Host Host; public Guest Guest;
            readonly List<(float at, float[] d)> toGuest = new List<(float, float[])>(), toHost = new List<(float, float[])>();
            readonly System.Random dice = new System.Random(3);
            public float Time, Delay, Jitter, Back;
            public bool On = true, Cut;
            public Net(int seed, float delay, float jitter, float back = -1f) { Host = new Host(seed, null, true); Guest = new Guest(); Delay = delay; Jitter = jitter; Back = back < 0f ? delay : back; }

            public void Frame(float dt, Pad one, Pad two, bool watch = false)
            {
                Time += dt;
                toHost.RemoveAll(m => { if (m.at > Time) return false; Host.Receive(m.d); return true; });
                Host.Run(dt, one, default, On);
                if (!Cut) toGuest.Add((Time + Delay + (float)dice.NextDouble() * Jitter, (float[])Host.Write(null).Clone()));
                toGuest.RemoveAll(m => { if (m.at > Time) return false; Guest.Receive(m.d); return true; });
                Guest.Run(dt, two);
                var d = Guest.Write(null);
                if (d != null && !Cut) toHost.Add((Time + Back + (float)dice.NextDouble() * Jitter, d));
            }
        }

        [TestCase(0.01f, 0f)] [TestCase(0.06f, 0.03f)] [TestCase(0.15f, 0.08f)]
        public void OnlineBothSidesAgree(float delay, float jitter)
        {
            var net = new Net(21, delay, jitter);
            Driver a = new Driver { Tap = 0.07f, Shift = 0.09f }, b = new Driver();
            float worst = 0f;
            for (int i = 0; i < 60 * 150 && net.Host.Meet.Champion < 0; i++)
            {
                net.Frame(1f / 60f, a.Drive(net.Host.Meet.Cars[0], net.Host.Meet.Chart), b.Drive(net.Guest.Meet.Cars[1], net.Guest.Meet.Chart));
                // Each side sees the other's car about where it is.
                if (net.Host.Meet.Run == net.Guest.Meet.Run && net.Host.Now > 0f && net.Host.Meet.Winner < 0 && net.Guest.Ready)
                {
                    worst = Mathf.Max(worst, Mathf.Abs(net.Host.At(1) - net.Guest.At(1)), Mathf.Abs(net.Host.At(0) - net.Guest.At(0)));
                    Assert.Less(Mathf.Abs(net.Host.Clock - net.Guest.Clock), 0.06f + jitter * 0.6f);
                }
            }
            for (int i = 0; i < 60; i++) net.Frame(1f / 60f, default, default);
            Assert.AreEqual(1, net.Host.Meet.Champion); Assert.AreEqual(1, net.Guest.Meet.Champion);
            Assert.AreEqual(net.Host.Meet.Slips[1].Time, net.Guest.Meet.Slips[1].Time, 1e-3f);
            Assert.AreEqual(net.Host.Meet.Slips[0].Time, net.Guest.Meet.Slips[0].Time, 1e-3f);
            Assert.Less(worst, 5f + jitter * 60f);
        }

        [TestCase(0.01f, 0f)] [TestCase(0.06f, 0.03f)] [TestCase(0.15f, 0.08f)]
        public void TheJoinerIsJudgedByTheMusicTheyHear(float delay, float jitter)
        {
            // The song and the notes on screen go by the joiner's clock. So must their car, in every run and not only the first.
            var net = new Net(21, delay, jitter);
            Driver a = new Driver { Tap = 0.07f, Shift = 0.09f }, b = new Driver();
            float worst = 0f;
            int runs = 0;
            for (int i = 0; i < 60 * 150 && net.Host.Meet.Champion < 0; i++)
            {
                net.Frame(1f / 60f, a.Drive(net.Host.Meet.Cars[0], net.Host.Meet.Chart), b.Drive(net.Guest.Meet.Cars[1], net.Guest.Meet.Chart));
                if (!net.Guest.Running) continue;
                runs = Mathf.Max(runs, net.Guest.Meet.Run + 1);
                worst = Mathf.Max(worst, Mathf.Abs(net.Guest.Clock - net.Guest.Meet.Cars[1].Clock));
            }
            Assert.GreaterOrEqual(runs, 2);
            Assert.Less(worst, 1.5f * Rules.Dt);
        }

        [Test]
        public void ASlowConnectionDoesNotChangeWhoWins()
        {
            // The joiner is a hair faster, and the host hears of it a fifth of a second late.
            var net = new Net(4, 0.2f, 0.05f);
            Driver a = new Driver { React = 0.08f }, b = new Driver();
            for (int i = 0; i < 60 * 150 && net.Host.Meet.Champion < 0; i++) net.Frame(1f / 60f, a.Drive(net.Host.Meet.Cars[0], net.Host.Meet.Chart), b.Drive(net.Guest.Meet.Cars[1], net.Guest.Meet.Chart));
            Assert.AreEqual(1, net.Host.Meet.Champion); Assert.AreEqual(2, net.Host.Meet.Wins[1]);
        }

        [Test]
        public void AJoinerWhoGoesQuietIsNotWaitedForForever()
        {
            var net = new Net(4, 0.03f, 0f);
            Driver a = new Driver(), b = new Driver();
            for (int i = 0; i < 60 * 60 && net.Host.Meet.Winner < 0; i++)
            {
                if (net.Host.Now > 4f) net.Cut = true;
                net.Frame(1f / 60f, a.Drive(net.Host.Meet.Cars[0], net.Host.Meet.Chart), b.Drive(net.Guest.Meet.Cars[1], net.Guest.Meet.Chart));
            }
            Assert.AreEqual(0, net.Host.Meet.Winner);
        }

        [Test]
        public void SomeoneWhoComesBackGetsTheirCarBack()
        {
            var net = new Net(4, 0.03f, 0f);
            Driver a = new Driver(), b = new Driver();
            bool back = false;
            for (int i = 0; i < 60 * 60 && net.Host.Meet.Shown < 0.5f; i++)
            {
                if (!back && net.Host.Now > 4f) { back = true; net.Guest = new Guest(); }
                net.Frame(1f / 60f, a.Drive(net.Host.Meet.Cars[0], net.Host.Meet.Chart), b.Drive(net.Guest.Meet.Cars[1], net.Guest.Meet.Chart));
                if (back && net.Guest.Ready) Assert.Greater(net.Guest.Meet.Cars[1].S, 40f);
            }
            Assert.IsTrue(back); Assert.GreaterOrEqual(net.Host.Meet.Winner, 0);
            Assert.That(net.Host.Meet.Cars[1].Finish, Is.InRange(17f, 21f));
        }

        [Test]
        public void ASpectatorSeesBothCars()
        {
            var host = new Host(8, new Brain(0.5f, 3));
            var guest = new Guest(true);
            var a = new Driver();
            int launches = 0, shifts = 0;
            for (int i = 0; i < 60 * 150 && host.Meet.Champion < 0; i++)
            {
                host.Run(1f / 60f, a.Drive(host.Meet.Cars[0], host.Meet.Chart), default, true);
                if (i % 2 == 0) guest.Receive(host.Write(null));
                guest.Run(1f / 60f, default);
                Assert.IsNull(guest.Write(null));
                foreach (var m in guest.Happened) { if (m.Kind == Happening.Launch) launches++; if (m.Kind == Happening.Shift) shifts++; }
                guest.Happened.Clear();
                if (i > 60 && host.Meet.Run == guest.Meet.Run && host.Clock > 0.5f) for (int c = 0; c < 2; c++) Assert.Less(Mathf.Abs(host.At(c) - guest.At(c)), 4f);
            }
            Assert.GreaterOrEqual(launches, 4); Assert.Greater(shifts, 15);
        }

        [Test]
        public void NothingHappensBeforeTheRoundIsOn()
        {
            var net = new Net(3, 0.02f, 0f) { On = false };
            for (int i = 0; i < 120; i++) net.Frame(1f / 60f, new Pad { Gas = true }, new Pad { Gas = true });
            Assert.AreEqual(0, net.Host.Meet.Tick); Assert.IsTrue(net.Guest.Ready); Assert.IsFalse(net.Guest.Running); Assert.AreEqual(Rules.RollFrom, net.Guest.At(1));
        }
    }
}
