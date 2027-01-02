using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using Racing.Sim;
using UnityEngine;

namespace Racing.Tests
{
    /// <summary>The host's race and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineRaceTests
    {
        static readonly Track Track = Track.Of(Layout.City);

        /// <summary>Two machines. Both cars are driven by bots, unless Press says something else for the joiner's.</summary>
        sealed class Two
        {
            public readonly Race Host;
            public readonly Hands Hands;
            public readonly RaceFollower Joiner;
            public readonly Line<Moment> Line;
            /// <summary>What the joiner presses, given their own race. Null: what a good driver would.</summary>
            public Func<Race, CarInput> Press;
            readonly Driver red = new Driver(0, 1f, 3), blue = new Driver(1, 1f, 4);

            public Two(double latency, double jitter, double hostFps, double joinerFps, int circuit = Layout.City)
            {
                Track track = Track.Of(circuit);
                Host = new Race(track, 1f, 7);
                Hands = new Hands(7, Presses.Taps, circuit);
                Joiner = new RaceFollower(track);
                Line = new Line<Moment>(Host, Hands, Joiner, Race.Dt, latency, jitter, hostFps, joinerFps)
                {
                    Step = bits => Host.Step(new[] { red.Drive(Host, Host.Cars[0], Race.Dt), Presses.Unpack((int)bits) }),
                    Press = () => Presses.Pack(Press != null ? Press(Joiner.Race) : blue.Drive(Joiner.Race, Joiner.Race.Cars[1], (float)(1 / joinerFps))),
                };
            }

            public void Run(double seconds) => Line.Run(seconds);
        }

        /// <summary>What isn't sent: dice, and what is only about the latest step.</summary>
        static bool Skip(FieldInfo field) =>
            field.FieldType == typeof(System.Random)
            || field.DeclaringType == typeof(Car) && new[] { "previous", "wallHit", "landing", "bump", "padHit", "slingshot" }.Contains(field.Name);

        [Test]
        public void TheWholeRaceGoesOverTheLine()
        {
            var host = new Race(Track, 1f, 7);
            var red = new Driver(0, 1f, 3);
            var blue = new Driver(1, 0.97f, 4);
            var copy = new Race(Track, 1f, 7);
            var tape = new Tape();
            for (int i = 0; i < 120 * 150; i++)
            {
                host.Step(new[] { red.Drive(host, host.Cars[0], Race.Dt), blue.Drive(host, host.Cars[1], Race.Dt) });
                if (i % 397 != 0) continue;
                host.Sync(tape.Start(true));
                copy.Sync(tape.Start(false));
                Assert.IsEmpty(Copies.Compare(host, copy, Skip), "not sent, at step " + i);
            }
            Assert.Greater(host.Cars.Sum(c => c.uses), 5, "nothing much happened");
        }

        [Test]
        public void WhatIsPressedGoesInOneNumber()
        {
            foreach (float steer in new[] { -1f, -0.3f, 0f, 0.01f, 1f })
                for (int buttons = 0; buttons < 16; buttons++)
                    for (int scroll = -1; scroll <= 1; scroll++)
                    {
                        var input = new CarInput { steer = steer, throttle = 1, brake = 0.5f, drift = (buttons & 1) != 0, boost = (buttons & 2) != 0, use = (buttons & 4) != 0, phase = (buttons & 8) != 0, scroll = scroll };
                        CarInput there = Presses.Unpack(Presses.Pack(input));
                        Assert.AreEqual(steer, there.steer, 0.005f);
                        Assert.AreEqual(1f, there.throttle);
                        Assert.AreEqual(0.5f, there.brake, 0.02f);
                        Assert.AreEqual((input.drift, input.boost, input.use, input.phase, input.scroll), (there.drift, there.boost, there.use, there.phase, there.scroll));
                        Assert.AreEqual(there, Presses.Unpack(Presses.Pack(there)), "twice is something else than once");
                    }
        }

        /// <summary>The point of it all: what the joiner sees their car do is what it does on the host's machine, however far away that is.</summary>
        [TestCase(0.002, 0.002, 60, 60)]
        [TestCase(0.030, 0.010, 60, 144)]
        [TestCase(0.060, 0.015, 144, 60)]
        [TestCase(0.120, 0.030, 60, 60)]
        [TestCase(0.060, 0.015, 60, 60, Layout.Harbour)]
        [TestCase(0.060, 0.015, 60, 60, Layout.Pass)]
        [TestCase(0.060, 0.015, 60, 60, Layout.Mesa)]
        [TestCase(0.060, 0.015, 60, 60, Layout.Orbit)]
        public void TheJoinersCarGoesWhereTheySeeItGo(double latency, double jitter, double hostFps, double joinerFps, int circuit = Layout.City)
        {
            var line = new Two(latency, jitter, hostFps, joinerFps, circuit);
            Track track = Track.Of(circuit);
            var mine = new Dictionary<int, CarPose>();
            var theirs = new Dictionary<int, CarPose>();
            var off = new List<float>();
            var rival = new List<float>();
            float jump = 0;
            CarPose last = default;
            bool inside = true; // or nowhere yet
            line.Line.Seen = () =>
            {
                var race = line.Joiner.Race;
                if (!line.Joiner.Ready || race.Tick == 0) return;
                mine[race.Tick] = race.Cars[1].pose;
                theirs[race.Tick] = race.Cars[0].pose;
                Car car = race.Cars[1];
                CarPose shown = line.Joiner.Shown(1, CarPose.Lerp(car.previous, car.pose, line.Joiner.Blend));
                if (last.lane == shown.lane && !car.Inside && !inside) jump = Math.Max(jump, Math.Abs(shown.x - last.x - car.side / (float)joinerFps)); // more than its own way there
                last = shown;
                inside = car.Inside;
            };
            line.Line.Stepped = () =>
            {
                if (line.Host.Time < 3) return;
                if (mine.TryGetValue(line.Host.Tick, out var a) && !line.Host.Cars[1].Inside) off.Add(Away(track, a, line.Host.Cars[1].pose));
                if (theirs.TryGetValue(line.Host.Tick, out var b) && !line.Host.Cars[0].Inside) rival.Add(Away(track, b, line.Host.Cars[0].pose));
            };
            line.Run(1.5);
            int late = line.Hands.Late;
            line.Run(60);
            late = line.Hands.Late - late;
            off.Sort();
            rival.Sort();
            float usual = off[off.Count / 2], most = off[off.Count * 97 / 100];
            TestContext.WriteLine($"off by {usual:0.000} m, 97% within {most:0.000} m; rival {rival[rival.Count / 2]:0.000} m, 97% within {rival[rival.Count * 97 / 100]:0.000} m; {late} of {line.Host.Tick} steps without what was pressed; ahead by {line.Joiner.Lead} steps; largest jump sideways {jump:0.00} m; {line.Joiner.EventCount} events, {line.Host.Items.EventCount} on the host's");
            Assert.Less(usual, 0.05f);
            Assert.Less(most, 1f);
            Assert.Less(jump, 0.6f, "their car jumped");
            Assert.Less(late, line.Host.Tick / 50);
            Assert.Greater(line.Host.Cars[1].pose.progress, 3000, "they should have got somewhere");
        }

        static float Away(Track track, CarPose a, CarPose b)
        {
            track.Shift(ref a, b.lane);
            return Mathf.Sqrt((a.progress - b.progress) * (a.progress - b.progress) + (a.x - b.x) * (a.x - b.x));
        }

        [Test]
        public void TheJoinerIsToldWhichCircuitItIs([Values(0, 1, 2, 3, 4)] int circuit)
        {
            var race = new Race(Track.Of(circuit), 1f, 7);
            float[] sent = new Hands(7, Presses.Taps, circuit).Write(race, 0, 0, 2);
            Assert.AreEqual(circuit, Word.Of(sent).About);
            Assert.Greater(sent.Length, 40, "ApexRush.Mirrored takes anything shorter for nothing");
        }

        [Test]
        public void TheWheelAnswersAtOnce()
        {
            var line = new Two(0.08, 0.01, 60, 60);
            float steer = 0;
            line.Press = race => new CarInput { throttle = 1, steer = steer };
            line.Run(4);
            float before = line.Joiner.Race.Cars[1].pose.wheel;
            steer = 1;
            line.Run(0.05);
            Assert.Greater(line.Joiner.Race.Cars[1].pose.wheel, before + 0.02f, "within three frames, on a line that takes ten for there and back");
        }

        /// <summary>A tap that is over before the host hears of it is still a tap, and only one.</summary>
        [Test]
        public void TapsCountOnceHoweverFarAway([Values(0.002, 0.06, 0.15)] double latency)
        {
            var line = new Two(latency, 0.02, 60, 60);
            bool tap = false;
            line.Press = race => new CarInput { throttle = 0.3f, phase = tap };
            line.Run(4);
            tap = true;
            line.Run(1 / 60.0);
            tap = false;
            line.Run(0.6);
            Assert.Greater(line.Host.Cars[1].recharge, Items.PhaseWait - 1.2f, "it was lost");
            int seen = line.Joiner.Events.Count(e => e.what == Happening.PhaseOut);
            line.Run(1.6);
            Assert.AreEqual(1, seen);
            Assert.AreEqual(1, line.Joiner.Events.Count(e => e.what == Happening.PhaseIn));
            Assert.AreEqual(1, line.Joiner.Events.Count(e => e.what == Happening.PhaseOut));
        }

        [Test]
        public void AnotherRaceStartsAfresh()
        {
            var line = new Two(0.04, 0.005, 60, 60);
            line.Run(5);
            Assert.Greater(line.Joiner.Race.Tick, 300);
            var race = new Race(Track, 1f, 8);
            line.Joiner.Receive(new Hands(8, Presses.Taps).Write(race, 0, 0, 2));
            line.Joiner.Run(1 / 60f, Presses.Pack(new CarInput { throttle = 1 }));
            Assert.AreEqual(0, line.Joiner.Race.Tick);
            Assert.AreEqual(race.Cars[1].pose, line.Joiner.Shown(1, line.Joiner.Race.Cars[1].pose));
            Assert.AreEqual(8, line.Joiner.Send()[0]);
        }

        /// <summary>The host's machine hangs for a while: the joiner waits, and finds their way back.</summary>
        [Test]
        public void ItSettlesAgainAfterAHitch()
        {
            var line = new Two(0.04, 0.005, 60, 60);
            line.Run(8);
            for (int i = 0; i < 40; i++) line.Joiner.Run(1 / 60f, Presses.Pack(new CarInput { throttle = 1 })); // nothing arrives any more
            Assert.LessOrEqual(line.Joiner.Lead, 60);
            line.Run(8);
            Assert.That(line.Joiner.Lead, Is.InRange(5, 40));
            Assert.Less(Away(Track, line.Joiner.Race.Cars[1].pose, line.Host.Cars[1].pose), 60);
        }
    }
}
