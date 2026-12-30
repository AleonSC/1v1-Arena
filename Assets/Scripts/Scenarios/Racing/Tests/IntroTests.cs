using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Racing.Sim;

namespace Racing.Tests
{
    /// <summary>What happens before the countdown. How to run these: README, "Tests".</summary>
    public class IntroTests
    {
        static CarPose[] Grid(int circuit) => new Race(Track.Of(circuit)).Cars.Select(c => c.pose).ToArray();

        /// <param name="seen">Called after every picture.</param>
        static Intro Play(int circuit, int me, float rate, Action<Intro> seen = null, float until = Intro.Whole)
        {
            var intro = new Intro(Track.Of(circuit), Grid(circuit), me);
            for (int n = 1; intro.Time < until - 0.0001f; n++)
            {
                intro.Step(Math.Min(n / rate, until));
                seen?.Invoke(intro);
            }
            return intro;
        }

        [Test]
        public void EveryoneStopsWhereTheRaceStartsThem([Values(0, 1, 2, 3, 4)] int circuit, [Values(0, 1)] int me, [Values(20f, 60f, 144f)] float rate)
        {
            CarPose[] grid = Grid(circuit);
            foreach (var a in Play(circuit, me, rate).Cars)
            {
                Assert.IsTrue(a.stopped, $"car {a.car} is still going");
                Assert.AreEqual(grid[a.car].progress, a.s, 0.02f);
                Assert.AreEqual(grid[a.car].x, a.x, 0.001f);
                Assert.AreEqual(0, a.y);
                Assert.AreEqual(0, a.speed);
                Assert.Less(Math.Abs(a.yaw), 0.02f, "it would snap straight as the race takes over");
                Assert.Less(Math.Abs(a.pitch), 0.02f);
            }
        }

        [Test]
        public void EveryoneComesOutOfAPortalAndLandsOnTheRoad([Values(0, 1, 2, 3, 4)] int circuit)
        {
            var heard = new List<Intro.Event>();
            float half = Track.Of(circuit).HalfWidthOf(0);
            Play(circuit, 0, 60f, intro =>
            {
                heard.AddRange(intro.Heard);
                foreach (var a in intro.Cars.Where(a => a.there))
                {
                    Assert.IsFalse(float.IsNaN(a.s + a.x + a.y + a.yaw + a.pitch));
                    Assert.GreaterOrEqual(a.y, 0);
                    Assert.LessOrEqual(a.s, a.toS + 0.001f, "past its place");
                    Assert.Less(Math.Abs(a.x), half - 1, "off the road");
                }
            });
            for (int car = 0; car < Race.CarCount; car++)
            {
                Assert.AreEqual(1, heard.Count(e => e.what == Intro.Cue.Burst && e.car == car), $"car {car} out of its portal");
                Assert.AreEqual(1, heard.Count(e => e.what == Intro.Cue.Land && e.car == car), $"car {car} onto the road");
            }
            Assert.AreEqual(1, heard.Count(e => e.what == Intro.Cue.Music));
            Assert.AreEqual(Intro.Wider.Length, heard.Count(e => e.what == Intro.Cue.Wider));
        }

        [Test]
        public void NothingMovesUntilTheMusic()
        {
            Play(0, 0, 60f, intro => Assert.IsTrue(intro.Time > Intro.Music - 0.3f || intro.Cars.All(a => !a.there)));
            Assert.Less(Intro.Laid(0, 4000), 0, "nothing is there at first");
            Assert.Greater(Intro.LaidBefore(Intro.Low, 4000), 1e5f, "the road has set by the time it is quiet");
            Assert.Greater(Intro.GrownBefore(Intro.Low, 4000), 1e5f, "and so has the world");
            Assert.AreEqual(1, Intro.Sky(Intro.Low));
            Assert.AreEqual(1, Intro.Air(Intro.Low));
        }

        /// <summary>The world never gets ahead of the road it follows.</summary>
        [Test]
        public void TheWorldFollowsTheRoad([Values(3000f, 5000f, 7000f)] float length)
        {
            for (float t = 0, road = -1000, world = -1000; t < Intro.LayTo; t += 0.02f)
            {
                Assert.GreaterOrEqual(Intro.Laid(t, length), road);
                Assert.GreaterOrEqual(Intro.Grown(t, length), world);
                road = Intro.Laid(t, length);
                world = Intro.Grown(t, length);
                if (road < length * 0.6f) Assert.LessOrEqual(world, Math.Max(road, 0), $"at {t}");
            }
        }

        [Test]
        public void WhoComesInLateSeesTheSame([Values(5f, 13f, 20f, 27f)] float at)
        {
            Intro whole = Play(0, 0, 60f, null, at), late = new Intro(Track.Of(0), Grid(0), 0);
            late.Step(at);
            for (int i = 0; i < Race.CarCount; i++)
            {
                Assert.AreEqual(whole.Cars[i].there, late.Cars[i].there);
                Assert.AreEqual(whole.Cars[i].s, late.Cars[i].s, 0.6f);
                Assert.AreEqual(whole.Cars[i].y, late.Cars[i].y, 0.3f);
            }
        }
    }
}
