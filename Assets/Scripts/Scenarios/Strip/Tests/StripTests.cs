using System;
using System.Collections.Generic;
using NUnit.Framework;
using Strip.Sim;
using UnityEngine;

namespace Strip.Tests
{
    public class StripTests
    {
        const float Green = 5f;

        /// <summary>A driver made of rules: revs to leave the line at, and how far past the start of the green to change up. The lever moves through the gate like a hand's would.</summary>
        sealed class Driver
        {
            public float Launch = 5750f, Past = 60f, React;
            /// <summary>For one gear: the lane it pushes to instead of the right one.</summary>
            public int WrongFrom = -1, WrongLane;
            bool easing;

            public Pad Drive(in Car c, float green)
            {
                var p = new Pad { Gas = 1f };
                if (!c.Moving)
                {
                    easing = c.Revs > Launch + (easing ? -60f : 40f);
                    p.Gas = easing ? 0f : 1f;
                    if (c.Fouls > 0 && c.Dead > 0f) return p;
                    if (c.Clock - green > React - 0.1f) Push(ref p, 1);
                    return p;
                }
                if (c.Shifting && c.From > 0) Push(ref p, c.From + 1, c.From);
                else if (c.Gear > 0 && c.Gear < 6 && c.Revs >= Rules.Green[c.Gear - 1] + Past) Push(ref p, c.Gear + 1, c.Gear);
                return p;
            }

            void Push(ref Pad p, int to, int from = 0)
            {
                int lane = from > 0 && from == WrongFrom ? WrongLane : Rules.Lane(to);
                p.Left = lane < 0; p.Right = lane > 0; p.Up = Rules.Row(to) > 0; p.Down = !p.Up;
            }
        }

        static Car Finish(Driver d)
        {
            var c = Car.Fresh();
            for (int i = 0; i < 6000 && !c.Done; i++) c.Step(d.Drive(c, Green), Green);
            return c;
        }

        /// <summary>A car doing this speed in this gear.</summary>
        static Car Rolling(int gear, float revs) => new Car { S = 50f, Gear = gear, Revs = revs, V = revs / Rules.Limit * Rules.Top[gear - 1], Gone = 0.1f, AtSixty = -1f, Finish = -1f, Tick = 960 };

        static Car Hold(Car c, float seconds, Pad pad) { for (int i = 0; i < seconds / Rules.Dt; i++) c.Step(pad, Green); return c; }

        [Test]
        public void AGoodRunTakesAboutTenSecondsAndEveryGear()
        {
            var c = Finish(new Driver());
            Assert.That(c.Elapsed, Is.InRange(9.2f, 10.2f));
            Assert.AreEqual(Start.Perfect, c.Launch);
            Assert.AreEqual(5, c.Shifts); Assert.AreEqual(5, c.Perfects);
            Assert.That(c.Trap * 3.6f, Is.InRange(210f, 260f));
            Assert.That(c.AtSixty - c.Gone, Is.InRange(1.4f, 1.9f));
        }

        [Test]
        public void EveryMistakeCostsTime()
        {
            float best = Finish(new Driver()).Finish;
            float early = Finish(new Driver { Past = -500f }).Finish, earlier = Finish(new Driver { Past = -1800f }).Finish;
            float bog = Finish(new Driver { Launch = 2500f }).Finish, spin = Finish(new Driver { Launch = 8300f }).Finish;
            float skip = Finish(new Driver { WrongFrom = 1, WrongLane = 0 }).Finish, blow = Finish(new Driver { WrongFrom = 2, WrongLane = -1 }).Finish;
            Assert.Greater(early, best + 0.2f); Assert.Greater(earlier, early + 0.4f);
            Assert.Greater(bog, best + 0.3f); Assert.Greater(spin, best + 0.3f);
            Assert.Greater(skip, best + 0.3f); Assert.Greater(blow, best + 1f);
        }

        [Test]
        public void TheLeverGoesWhereItIsPushed()
        {
            for (int lane = -1; lane <= 1; lane++)
                for (int row = -1; row <= 1; row += 2)
                {
                    int gear = Rules.GearAt(lane, row);
                    Assert.AreEqual(lane, Rules.Lane(gear)); Assert.AreEqual(row, Rules.Row(gear));
                    var c = Rolling(row > 0 ? 6 : 5, 1500f); // slow enough for anything
                    if (c.Gear == gear) continue;
                    c = Hold(c, 0.35f, new Pad { Left = lane < 0, Right = lane > 0, Up = row > 0, Down = row < 0 });
                    Assert.AreEqual(gear, c.Gear);
                }
        }

        [Test]
        public void SidewaysMayComeABitLate()
        {
            // Down first, and right a moment later: that's sixth, not fourth.
            var c = Hold(Rolling(5, 8000f), 0.04f, new Pad { Gas = 1f, Down = true });
            c = Hold(c, 0.3f, new Pad { Gas = 1f, Down = true, Right = true });
            Assert.AreEqual(6, c.Gear);
            // Letting go of left just after pushing up is still third.
            c = Hold(Rolling(2, 8000f), 0.05f, new Pad { Gas = 1f, Up = true, Left = true });
            c = Hold(c, 0.3f, new Pad { Gas = 1f, Up = true });
            Assert.AreEqual(3, c.Gear); Assert.AreEqual(Grade.Perfect, c.Last);
            // But holding it isn't.
            c = Hold(Rolling(2, 8000f), 0.3f, new Pad { Gas = 1f, Up = true, Left = true });
            Assert.AreEqual(Grade.Blown, c.Last); Assert.AreEqual(0, c.Gear); Assert.Greater(c.Damage, 0f);
        }

        [Test]
        public void HoldingTheLeverChangesGearOnce()
        {
            var c = Hold(Rolling(3, 8000f), 1f, new Pad { Gas = 1f, Down = true });
            Assert.AreEqual(4, c.Gear); Assert.AreEqual(1, c.Shifts);
            c = Hold(c, 1f, new Pad { Gas = 1f }); // it stays in when let go of
            Assert.AreEqual(4, c.Gear); Assert.AreEqual(1, c.Shifts);
        }

        [Test]
        public void ShiftsAreGradedByTheRevs()
        {
            for (int gear = 1; gear < 6; gear++)
            {
                float green = Rules.Green[gear - 1];
                Assert.AreEqual(Grade.Perfect, Next(gear, green + 50f)); Assert.AreEqual(Grade.Perfect, Next(gear, Rules.Limit - 250f));
                Assert.AreEqual(Grade.Good, Next(gear, green - 200f)); Assert.AreEqual(Grade.Early, Next(gear, green - Rules.Nearly - 200f));
                var c = Hold(Rolling(gear, Rules.Limit - 20f), 0.5f, new Pad { Gas = 1f }); // too long at full revs
                Assert.AreEqual(Grade.Late, Shift(c, gear).Last);
            }
        }
        static Grade Next(int gear, float revs) => Shift(Rolling(gear, revs), gear).Last;
        static Car Shift(Car c, int gear) { int to = gear + 1; return Hold(c, 0.4f, new Pad { Gas = 1f, Left = Rules.Lane(to) < 0, Right = Rules.Lane(to) > 0, Up = Rules.Row(to) > 0, Down = Rules.Row(to) < 0 }); }

        [Test]
        public void TheGreenLastsLongEnoughToHit()
        {
            for (int gear = 1; gear < 6; gear++)
            {
                var c = Rolling(gear, Rules.Green[gear - 1]);
                int steps = 0;
                while (c.Cut <= 0f && steps < 1000) { c.Step(new Pad { Gas = 1f }, Green); steps++; }
                Assert.Greater(steps * Rules.Dt, 0.16f, "gear " + gear);
            }
        }

        [Test]
        public void TheRevsCanBeHeldForTheLaunch()
        {
            // On and off the pedal, five times a second: a thumb can do that.
            var c = Car.Fresh();
            float low = 99999f, high = 0f; bool on = true;
            for (int i = 0; i < 480; i++)
            {
                if (i % 12 == 0) on = c.Revs < 5750f;
                c.Step(new Pad { Gas = on ? 1f : 0f }, 60f);
                if (i > 200) { low = Mathf.Min(low, c.Revs); high = Mathf.Max(high, c.Revs); }
            }
            Assert.Greater(low, Rules.LaunchLow); Assert.Less(high, Rules.LaunchHigh);
        }

        [Test]
        public void ARedLightKillsTheEngineForAWhile()
        {
            var c = Finish(new Driver { React = -0.3f });
            Assert.AreEqual(1, c.Fouls);
            Assert.Greater(c.Gone, Rules.Penalty);
            Assert.Greater(c.Finish, Finish(new Driver()).Finish + 1f);
        }

        [Test]
        public void NobodyMovesBeforeGreenAndEverybodyIsAtTheLine()
        {
            var c = Hold(Car.Fresh(), Rules.RollTime + 0.5f, new Pad { Gas = 1f });
            Assert.AreEqual(0f, c.S, 1e-3f); Assert.AreEqual(0f, c.V, 1e-3f);
            for (int seed = 1; seed < 500; seed++)
                for (int run = 0; run < 3; run++) Assert.That(Rules.GreenAt(seed, run) - Rules.Ambers * Rules.AmberGap, Is.InRange(Rules.RollTime + 0.5f, Rules.HoldMax));
        }

        [Test]
        public void ACarStopsAfterTheLine()
        {
            var c = Finish(new Driver());
            Hold(c, 12f, default);
            c = Hold(c, 12f, default);
            Assert.Less(c.V, 1f); Assert.Less(c.S, 720f);
        }

        [Test]
        public void SomeoneWhoNeverMovesLoses()
        {
            var host = new Host(5);
            var d = new Driver();
            for (int i = 0; i < 60 * 80 && host.Meet.Champion < 0; i++) host.Run(1f / 60f, default, d.Drive(host.Meet.Cars[1], host.Meet.Green), true);
            Assert.AreEqual(1, host.Meet.Champion); Assert.AreEqual(2, host.Meet.Wins[1]); Assert.AreEqual(0, host.Meet.Wins[0]);
            Assert.AreEqual(0f, host.Meet.Slips[0].Elapsed); Assert.Greater(host.Meet.Slips[1].Elapsed, 9f);
        }

        [Test]
        public void ARunEndsEvenIfNobodyMoves()
        {
            var host = new Host(5);
            for (int i = 0; i < 60 * 250 && host.Meet.Champion < 0; i++) host.Run(1f / 60f, default, default, true);
            Assert.AreEqual(Meet.Nobody, host.Meet.Champion); Assert.AreEqual(0, host.Meet.Wins[0] + host.Meet.Wins[1]);
            // One who gets there late still beats one who never left.
            host = new Host(5);
            var slow = new Driver { React = 9f };
            for (int i = 0; i < 60 * 200 && host.Meet.Champion < 0; i++) host.Run(1f / 60f, default, slow.Drive(host.Meet.Cars[1], host.Meet.Green), true);
            Assert.AreEqual(1, host.Meet.Champion);
        }

        [Test]
        public void TheEventsTellTheStory()
        {
            var host = new Host(9);
            Driver a = new Driver(), b = new Driver { WrongFrom = 2, WrongLane = -1 };
            for (int i = 0; i < 60 * 120 && host.Meet.Champion < 0; i++) host.Run(1f / 60f, a.Drive(host.Meet.Cars[0], host.Meet.Green), b.Drive(host.Meet.Cars[1], host.Meet.Green), true);
            int Count(Happening kind, int who = 0) { int n = 0; foreach (var m in host.Happened) if (m.Kind == kind && m.Who == who) n++; return n; }
            Assert.AreEqual(2, Count(Happening.Run)); Assert.AreEqual(6, Count(Happening.Amber)); Assert.AreEqual(2, Count(Happening.Green));
            Assert.AreEqual(2, Count(Happening.Launch)); Assert.AreEqual(2, Count(Happening.Launch, 1)); Assert.AreEqual(10, Count(Happening.Shift));
            Assert.AreEqual(2, Count(Happening.Finish)); Assert.AreEqual(1, Count(Happening.Won)); Assert.AreEqual(1, Count(Happening.Match));
            Assert.IsTrue(host.Happened.Exists(m => m.Kind == Happening.Shift && m.Who == 1 && m.What == (int)Grade.Blown));
        }

        [TestCase(0f)] [TestCase(0.5f)] [TestCase(1f)]
        public void BotsFinish(float skill)
        {
            float sum = 0f; int n = 60;
            for (int i = 0; i < n; i++)
            {
                var brain = new Brain(skill, i * 7 + 1);
                var c = Car.Fresh();
                while (!c.Done) c.Step(brain.Think(c, Green, 0), Green);
                Assert.Less(c.Finish, 20f, "seed " + i);
                sum += c.Finish;
            }
            Assert.That(sum / n, Is.InRange(9.6f, 11.6f));
        }

        [Test]
        public void BetterBotsAreFaster()
        {
            float Mean(float skill) { float sum = 0f; for (int i = 0; i < 80; i++) { var b = new Brain(skill, i + 1); var c = Car.Fresh(); while (!c.Done) c.Step(b.Think(c, Green, 0), Green); sum += c.Finish; } return sum / 80f; }
            float easy = Mean(0f), medium = Mean(0.5f), hard = Mean(1f);
            Assert.Greater(easy, medium + 0.15f); Assert.Greater(medium, hard + 0.15f);
        }

        [Test]
        public void ACarSurvivesTheTape()
        {
            var c = Hold(Rolling(2, 8000f), 0.05f, new Pad { Gas = 1f, Up = true, Left = true });
            var data = new float[Car.Size];
            var t = new Hockey.Sim.Tape(data).Start(true); c.Sync(t);
            Assert.AreEqual(Car.Size, t.At);
            var d = default(Car); d.Sync(t.Start(false));
            Assert.AreEqual(c, d);
            var m = new Meet(1); t = new Hockey.Sim.Tape(new float[Meet.Size]).Start(true); m.Sync(t);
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
            Driver a = new Driver { Past = -300f }, b = new Driver();
            float worst = 0f;
            for (int i = 0; i < 60 * 100 && net.Host.Meet.Champion < 0; i++)
            {
                net.Frame(1f / 60f, a.Drive(net.Host.Meet.Cars[0], net.Host.Meet.Green), b.Drive(net.Guest.Meet.Cars[1], net.Guest.Meet.Green));
                // Each side sees the other's car about where it is.
                if (net.Host.Meet.Run == net.Guest.Meet.Run && net.Host.Now > 0f && net.Host.Meet.Winner < 0 && net.Guest.Ready)
                {
                    worst = Mathf.Max(worst, Mathf.Abs(net.Host.At(1) - net.Guest.At(1)), Mathf.Abs(net.Host.At(0) - net.Guest.At(0)));
                    Assert.Less(Mathf.Abs(net.Host.Clock - net.Guest.Clock), 0.06f + jitter * 0.6f);
                }
            }
            for (int i = 0; i < 60; i++) net.Frame(1f / 60f, default, default);
            Assert.AreEqual(1, net.Host.Meet.Champion); Assert.AreEqual(1, net.Guest.Meet.Champion);
            Assert.AreEqual(net.Host.Meet.Slips[1].Elapsed, net.Guest.Meet.Slips[1].Elapsed, 1e-3f);
            Assert.AreEqual(net.Host.Meet.Slips[0].Elapsed, net.Guest.Meet.Slips[0].Elapsed, 1e-3f);
            Assert.Less(worst, 5f + jitter * 60f);
        }

        [Test]
        public void ASlowConnectionDoesNotChangeWhoWins()
        {
            // The joiner is a hair faster, and the host hears of it a fifth of a second late.
            var net = new Net(4, 0.2f, 0.05f);
            Driver a = new Driver { React = 0.05f }, b = new Driver();
            for (int i = 0; i < 60 * 100 && net.Host.Meet.Champion < 0; i++) net.Frame(1f / 60f, a.Drive(net.Host.Meet.Cars[0], net.Host.Meet.Green), b.Drive(net.Guest.Meet.Cars[1], net.Guest.Meet.Green));
            Assert.AreEqual(1, net.Host.Meet.Champion); Assert.AreEqual(2, net.Host.Meet.Wins[1]);
        }

        [Test]
        public void AJoinerWhoGoesQuietIsNotWaitedForForever()
        {
            var net = new Net(4, 0.03f, 0f);
            Driver a = new Driver(), b = new Driver();
            for (int i = 0; i < 60 * 40 && net.Host.Meet.Winner < 0; i++)
            {
                if (net.Host.Now > 4f) net.Cut = true;
                net.Frame(1f / 60f, a.Drive(net.Host.Meet.Cars[0], net.Host.Meet.Green), b.Drive(net.Guest.Meet.Cars[1], net.Guest.Meet.Green));
            }
            Assert.AreEqual(0, net.Host.Meet.Winner);
        }

        [Test]
        public void SomeoneWhoComesBackGetsTheirCarBack()
        {
            var net = new Net(4, 0.03f, 0f);
            Driver a = new Driver(), b = new Driver();
            bool back = false;
            for (int i = 0; i < 60 * 40 && net.Host.Meet.Shown < 0.5f; i++)
            {
                if (!back && net.Host.Now > 4f) { back = true; net.Guest = new Guest(); }
                net.Frame(1f / 60f, a.Drive(net.Host.Meet.Cars[0], net.Host.Meet.Green), b.Drive(net.Guest.Meet.Cars[1], net.Guest.Meet.Green));
                if (back && net.Guest.Ready) Assert.Greater(net.Guest.Meet.Cars[1].S, 40f);
            }
            Assert.IsTrue(back); Assert.GreaterOrEqual(net.Host.Meet.Winner, 0);
            Assert.That(net.Host.Meet.Cars[1].Finish, Is.InRange(9f, 11.5f));
        }

        [Test]
        public void ASpectatorSeesBothCars()
        {
            var host = new Host(8, new Brain(0.5f, 3));
            var guest = new Guest(true);
            var a = new Driver();
            int launches = 0, shifts = 0;
            for (int i = 0; i < 60 * 100 && host.Meet.Champion < 0; i++)
            {
                host.Run(1f / 60f, a.Drive(host.Meet.Cars[0], host.Meet.Green), default, true);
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
            for (int i = 0; i < 120; i++) net.Frame(1f / 60f, new Pad { Gas = 1f }, new Pad { Gas = 1f });
            Assert.AreEqual(0, net.Host.Meet.Tick); Assert.IsTrue(net.Guest.Ready); Assert.IsFalse(net.Guest.Running); Assert.AreEqual(Rules.RollFrom, net.Guest.At(1));
        }
    }
}
