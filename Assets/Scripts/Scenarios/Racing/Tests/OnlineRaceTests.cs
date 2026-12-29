using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Racing.Sim;
using UnityEngine;

namespace Racing.Tests
{
    /// <summary>The host's race and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineRaceTests
    {
        static readonly Track Track = new Track();

        /// <summary>Two machines and the time that everything takes from one to the other.</summary>
        sealed class Line
        {
            public readonly Race Host = new Race(Track, 1f, 7);
            public readonly Hands Hands = new Hands(7);
            public readonly Follower Joiner = new Follower(Track);
            readonly Driver red = new Driver(0, 1f, 3), blue = new Driver(1, 1f, 4);
            readonly System.Random random = new System.Random(5);
            readonly List<(double at, float[] data)> down = new List<(double, float[])>(), up = new List<(double, float[])>();
            readonly double latency, jitter, hostFrame, joinerFrame;
            /// <summary>What the joiner presses, given their own race. Null: what a good driver would.</summary>
            public Func<Race, CarInput> Press;
            /// <summary>After every frame of the joiner's, and after every step of the host's.</summary>
            public Action Seen, Stepped;
            double clock, hostNext, joinerNext = 0.003, wordNext, begins = 1;
            float leftover;
            CarInput held;
            public double Clock => clock;

            public Line(double latency, double jitter, double hostFps, double joinerFps)
            {
                this.latency = latency; this.jitter = jitter;
                hostFrame = 1 / hostFps; joinerFrame = 1 / joinerFps;
            }

            void Send(List<(double at, float[] data)> way, float[] data)
            {
                if (data == null) return;
                double at = clock + latency + jitter * random.NextDouble();
                if (way.Count > 0) at = Math.Max(at, way[way.Count - 1].at); // nothing overtakes
                way.Add((at, (float[])data.Clone()));
            }

            static IEnumerable<float[]> Arrived(List<(double at, float[] data)> way, double now)
            {
                while (way.Count > 0 && way[0].at <= now) { var data = way[0].data; way.RemoveAt(0); yield return data; }
            }

            public void Run(double seconds)
            {
                for (double end = clock + seconds; clock < end;)
                {
                    if (hostNext <= joinerNext) { clock = hostNext; hostNext += hostFrame; HostFrame(); }
                    else { clock = joinerNext; joinerNext += joinerFrame; JoinerFrame(); }
                }
            }

            void HostFrame()
            {
                foreach (var d in Arrived(up, clock)) { Hands.Hear(d, Host.Tick); held = Presses.Unpack(d[Presses.Head]); }
                bool running = clock >= begins;
                int stride = Mathf.CeilToInt((float)hostFrame / Race.Dt);
                // The numbers are taken before the race moves on, as in GameManager.
                float[] word = clock >= wordNext ? Hands.Write(Host, running && Host.Tick > 0 ? 1 : 0, leftover, stride) : null;
                if (word != null) { wordNext = clock + 1 / 30.0; Send(down, word); }
                if (!running) return;
                for (leftover += (float)hostFrame; leftover >= Race.Dt; leftover -= Race.Dt)
                {
                    Host.Step(new[] { red.Drive(Host, Host.Cars[0], Race.Dt), Hands.For(Host.Tick + 1, held) });
                    Stepped?.Invoke();
                }
            }

            void JoinerFrame()
            {
                foreach (var d in Arrived(down, clock)) Joiner.Receive(d);
                Send(up, Joiner.Send());
                Joiner.Run((float)joinerFrame, Press != null ? Press(Joiner.Race) : blue.Drive(Joiner.Race, Joiner.Race.Cars[1], (float)joinerFrame));
                Seen?.Invoke();
            }
        }

        /// <summary>Everything in a race that isn't dice, the road, or only about the latest step.</summary>
        static void Compare(object a, object b, string path, HashSet<object> been, List<string> wrong)
        {
            if (a == null || b == null) { if (a != b) wrong.Add(path); return; }
            Type type = a.GetType();
            if (type.IsPrimitive || type.IsEnum) { if (!a.Equals(b)) wrong.Add($"{path}: {a} and {b}"); return; }
            if (a is Delegate || a is System.Random || a is Track || a is string) return;
            if (a is Fork) { if (a != b) wrong.Add(path); return; }
            if (!type.IsValueType && !been.Add(a)) return;
            if (a is IList list)
            {
                for (int i = 0; i < list.Count; i++) Compare(list[i], ((IList)b)[i], $"{path}[{i}]", been, wrong);
                return;
            }
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (!new[] { "previous", "wallHit", "landing", "bump", "padHit", "slingshot" }.Contains(field.Name) || type != typeof(Car))
                    Compare(field.GetValue(a), field.GetValue(b), path + "." + field.Name, been, wrong);
        }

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
                var wrong = new List<string>();
                Compare(host, copy, "race", new HashSet<object>(), wrong);
                CollectionAssert.IsEmpty(wrong, "not sent, at step " + i);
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
        public void TheJoinersCarGoesWhereTheySeeItGo(double latency, double jitter, double hostFps, double joinerFps)
        {
            var line = new Line(latency, jitter, hostFps, joinerFps);
            var mine = new Dictionary<int, CarPose>();
            var theirs = new Dictionary<int, CarPose>();
            var off = new List<float>();
            var rival = new List<float>();
            float jump = 0;
            CarPose last = default;
            bool inside = true; // or nowhere yet
            line.Seen = () =>
            {
                var race = line.Joiner.Race;
                if (!line.Joiner.Ready || race.Tick == 0) return;
                mine[race.Tick] = race.Cars[1].pose;
                theirs[race.Tick] = race.Cars[0].pose;
                Car car = race.Cars[1];
                CarPose shown = line.Joiner.Shown(1, CarPose.Lerp(car.previous, car.pose, line.Joiner.Blend));
                if (last.lane == shown.lane && !car.Inside && !inside) jump = Math.Max(jump, Math.Abs(shown.x - last.x));
                last = shown;
                inside = car.Inside;
            };
            line.Stepped = () =>
            {
                if (line.Host.Time < 3) return;
                if (mine.TryGetValue(line.Host.Tick, out var a) && !line.Host.Cars[1].Inside) off.Add(Away(a, line.Host.Cars[1].pose));
                if (theirs.TryGetValue(line.Host.Tick, out var b) && !line.Host.Cars[0].Inside) rival.Add(Away(b, line.Host.Cars[0].pose));
            };
            line.Run(1.5);
            int late = line.Hands.Late;
            line.Run(60);
            late = line.Hands.Late - late;
            off.Sort();
            rival.Sort();
            float usual = off[off.Count / 2], most = off[off.Count * 97 / 100];
            TestContext.WriteLine($"off by {usual:0.000} m, 97% within {most:0.000} m; rival {rival[rival.Count / 2]:0.000} m, 97% within {rival[rival.Count * 97 / 100]:0.000} m; {late} of {line.Host.Tick} steps without what was pressed; ahead by {line.Joiner.Lead} steps; largest step sideways {jump:0.00} m; {line.Joiner.EventCount} events, {line.Host.Items.EventCount} on the host's");
            Assert.Less(usual, 0.05f);
            Assert.Less(most, 1f);
            Assert.Less(jump, 0.6f, "their car jumped");
            Assert.Less(late, line.Host.Tick / 50);
            Assert.Greater(line.Host.Cars[1].pose.progress, 3000, "they should have got somewhere");
        }

        static float Away(CarPose a, CarPose b)
        {
            Track.Shift(ref a, b.lane);
            return Mathf.Sqrt((a.progress - b.progress) * (a.progress - b.progress) + (a.x - b.x) * (a.x - b.x));
        }

        [Test]
        public void TheWheelAnswersAtOnce()
        {
            var line = new Line(0.08, 0.01, 60, 60);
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
            var line = new Line(latency, 0.02, 60, 60);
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
            var line = new Line(0.04, 0.005, 60, 60);
            line.Run(5);
            Assert.Greater(line.Joiner.Race.Tick, 300);
            var race = new Race(Track, 1f, 8);
            line.Joiner.Receive(new Hands(8).Write(race, 0, 0, 2));
            line.Joiner.Run(1 / 60f, new CarInput { throttle = 1 });
            Assert.AreEqual(0, line.Joiner.Race.Tick);
            Assert.AreEqual(race.Cars[1].pose, line.Joiner.Shown(1, line.Joiner.Race.Cars[1].pose));
            Assert.AreEqual(8, line.Joiner.Send()[0]);
        }

        /// <summary>The host's machine hangs for a while: the joiner waits, and finds their way back.</summary>
        [Test]
        public void ItSettlesAgainAfterAHitch()
        {
            var line = new Line(0.04, 0.005, 60, 60);
            line.Run(8);
            for (int i = 0; i < 40; i++) line.Joiner.Run(1 / 60f, new CarInput { throttle = 1 }); // nothing arrives any more
            Assert.LessOrEqual(line.Joiner.Lead, 60);
            line.Run(8);
            Assert.That(line.Joiner.Lead, Is.InRange(5, 40));
            Assert.Less(Away(line.Joiner.Race.Cars[1].pose, line.Host.Cars[1].pose), 60);
        }
    }
}
