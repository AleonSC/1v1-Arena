using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Buzz.Sim;
using NUnit.Framework;
using UnityEngine;
using Tape = Foresight.Tape;

namespace Buzz.Tests
{
    public class BuzzTests
    {
        static readonly Solid[] walls = new Solid[Map.All.Length];
        /// <summary>What drones bump into on a map.</summary>
        public static Solid Walls(int map) => walls[map] ??= new Solid(File.ReadAllBytes(Path.GetFullPath(Path.Combine(Here(), "../../../../Resources/BuzzOff", Map.All[map].Folder, "Solid.bytes"))));
        static Solid House => Walls(0);
        static readonly Course Course = Map.All[0].Course; // where a test needs no more than some course, it is the house's
        static readonly int[] maps = Enumerable.Range(0, Map.All.Length).ToArray();
        static string Here([CallerFilePath] string file = "") => Path.GetDirectoryName(file);

        /// <summary>Player 1 at s on the course, already flying along it; Player 2 far behind, unless told otherwise.</summary>
        static Race At(float s, float other = float.NaN, bool empty = true, int map = 0)
        {
            var race = new Race(Map.All[map], empty ? new Solid() : Walls(map));
            Put(race, 0, s);
            Put(race, 1, float.IsNaN(other) ? s - 60f : other);
            return race;
        }

        static void Put(Race race, int who, float s)
        {
            var Course = race.Map.Course;
            ref var d = ref race.D[who];
            d.S = d.Best = s; d.Pos = Course.At(s); d.Speed = Rules.Cruise; d.Vel = Course.Way(s) * d.Speed; d.Lap = Mathf.Max(0, Mathf.FloorToInt(s / Course.Length));
            Race.Point(Course.Way(s), out d.Yaw, out d.Pitch);
        }

        static List<Moment> Run(Race race, int steps, Stick a = default, Stick b = default)
        {
            var all = new List<Moment>();
            for (int n = 0; n < steps; n++) { race.Events.Clear(); race.Step(a, b); all.AddRange(race.Events); }
            return all;
        }

        static Stick Fly(float x, float y) => new Stick { Fly = new Vector2(x, y) };
        static readonly Stick Boost = new Stick { Boost = true }, Brake = new Stick { Brake = true };

        // ---------------------------------------------------------------- the course

        [Test]
        public void TheCourseIsARing([ValueSource(nameof(maps))] int map)
        {
            var Course = Map.All[map].Course;
            Assert.Less((Course.At(0f) - Course.At(Course.Length)).magnitude, 0.01f);
            for (float s = 0f; s < Course.Length; s += 0.5f)
            {
                Assert.AreEqual(1f, Course.Way(s).magnitude, 0.01f);
                Assert.Less((Course.At(s + 0.5f) - Course.At(s)).magnitude, 0.56f, "at " + s);
                Assert.AreEqual(0f, Mathf.Abs(Mathf.Repeat(Course.Near(Course.At(s), s) - s + 5f, Course.Length) - 5f), 0.15f, "at " + s);
            }
        }

        [Test]
        public void ADroneFitsThroughAllOfIt([ValueSource(nameof(maps))] int map)
        {
            var Course = Map.All[map].Course;
            for (float s = 0f; s < Course.Length; s += 0.1f) Assert.Greater(Walls(map).At(Course.At(s)), Rules.Body + 0.1f, $"at {s:0.0}, {Map.All[map].Place(s).Key}, {Course.At(s)}");
        }

        [Test]
        public void EveryHoopHangsOnTheWay([ValueSource(nameof(maps))] int map)
        {
            var Course = Map.All[map].Course;
            for (int h = 0; h < Course.Hoops; h++)
            {
                var mid = Course.Hoop(h, out var way);
                Assert.AreEqual(1f, way.magnitude, 0.01f);
                Assert.Less((mid - Course.At(Course.HoopS(h))).magnitude, 1.6f, "hoop " + h);
                Assert.Greater(Walls(map).At(mid), Rules.Body, "hoop " + h);
            }
        }

        [Test]
        public void NeverTheSameMapTwice()
        {
            for (int last = -1; last < Map.All.Length; last++)
                for (float roll = 0f; roll <= 1f; roll += 0.01f)
                {
                    int n = Map.Another(last, roll);
                    Assert.IsTrue(n >= 0 && n < Map.All.Length);
                    if (Map.All.Length > 1) Assert.AreNotEqual(last, n);
                }
            Assert.AreSame(Map.All[0], Map.Of(-3)); Assert.AreSame(Map.All[0], Map.Of(99));
        }

        /// <summary>Whatever moves is as fast as it says it is, or drones would be hit by nothing.</summary>
        [Test]
        public void WhatMovesGoesWhereItSays([ValueSource(nameof(maps))] int map)
        {
            var near = new List<Thing>(); var soon = new List<Thing>();
            foreach (var m in Map.All[map].Movers)
                for (float t = 0f; t < 30f; t += 0.37f)
                {
                    var p = m.At(t);
                    near.Clear(); soon.Clear();
                    m.Near(p, t, near); m.Near(p, t + 0.002f, soon);
                    Assert.AreEqual(m.Solid.Length, near.Count);
                    for (int i = 0; i < near.Count && i < soon.Count; i++)
                    {
                        Assert.Less((near[i].A - p).magnitude, m.Reach + 0.01f, m.Kind + ": Reach");
                        var going = (soon[i].A - near[i].A) / 0.002f;
                        Assert.Less((going - near[i].GoingAt(near[i].A)).magnitude, 1f + going.magnitude * 0.25f, $"{m.Kind} {i} at {t}");
                    }
                }
        }

        // ---------------------------------------------------------------- flying

        [Test]
        public void RightIsRightAndUpIsUp()
        {
            var race = At(200f);
            Course.Across(200f, out var right, out var up);
            var from = race.D[0].Pos;
            Run(race, 24, Fly(1f, 0f));
            Assert.Greater(Vector3.Dot(race.D[0].Pos - from, right), 0.05f);
            race = At(200f);
            Run(race, 24, Fly(0f, 1f));
            Assert.Greater(race.D[0].Nose.y, Course.Way(200f).y + 0.1f);
            Assert.Greater(Vector3.Dot(race.D[0].Pos - from, up), 0.05f);
        }

        [Test]
        public void HandsOffItFindsItsOwnWayRound([ValueSource(nameof(maps))] int map)
        {
            var Course = Map.All[map].Course;
            var race = At(0f, empty: false, map: map);
            for (int n = 0; n < 120 * 70 && race.D[0].Best < Course.Length; n++) race.Step(default, default);
            Assert.GreaterOrEqual(race.D[0].Best, Course.Length);
        }

        [Test]
        public void BoostIsFasterAndEmptiesTheBattery()
        {
            var a = At(120f); var b = At(120f);
            Run(a, 90, Boost); Run(b, 90);
            Assert.Greater(a.D[0].S, b.D[0].S + 0.8f);
            Assert.Less(a.D[0].Charge, b.D[0].Charge - 0.2f);
            float least = 1f;
            for (int n = 0; n < 240; n++) { a.Step(Boost, default); least = Mathf.Min(least, a.D[0].Charge); } // there's a hoop on the way after that
            Assert.Less(least, 0.05f);
        }

        [Test]
        public void TheBrakeTurnsTighter()
        {
            var a = At(200f); var b = At(200f);
            Run(a, 30, new Stick { Fly = Vector2.right, Brake = true }); Run(b, 30, Fly(1f, 0f));
            Assert.Less(a.D[0].Speed, b.D[0].Speed);
            Assert.Greater(Mathf.Abs(Race.Apart(At(200f).D[0].Yaw, a.D[0].Yaw)), Mathf.Abs(Race.Apart(At(200f).D[0].Yaw, b.D[0].Yaw)));
        }

        /// <summary>Degrees between its nose and the course.</summary>
        static float Astray(in Drone d) => Vector3.Angle(d.Nose, Course.Way(d.S));

        [Test]
        public void HeldAllTheWayOverItStillFliesOnwards([Values(-1f, 0f, 1f)] float x, [Values(-1f, 0f, 1f)] float y)
        {
            for (float s = 0f; s < Course.Length; s += 23f)
            {
                var race = At(s);
                for (int n = 0; n < 180; n++)
                {
                    race.D[0].Safe = 1f; // nothing that moves counts
                    race.Step(Fly(x, y), default);
                    Assert.Less(Astray(race.D[0]), 85f, $"from {s}, step {n}");
                }
                Assert.Greater(race.D[0].Best, s + 5f, "from " + s);
            }
        }

        [Test]
        public void ATapIsASmallStepAside()
        {
            var race = At(205f); var calm = At(205f);
            Run(race, 12, Fly(1f, 0f)); Run(calm, 12);
            Run(race, 48); Run(calm, 48);
            float aside = (race.D[0].Pos - calm.D[0].Pos).magnitude;
            Assert.Greater(aside, 0.15f);
            Assert.Less(aside, 0.7f);
            Assert.Less(Mathf.Abs(Race.Apart(calm.D[0].Yaw, race.D[0].Yaw)), 6f); // and flies straight on from there
        }

        [Test]
        public void HandsOffItHitsNothingThatStandsStill([ValueSource(nameof(maps))] int map)
        {
            var Course = Map.All[map].Course;
            var race = At(0f, empty: false, map: map);
            for (int n = 0; n < 120 * 70 && race.D[0].Best < Course.Length; n++)
            {
                race.D[0].Safe = 1f; // nothing that moves counts
                race.Step(default, default);
                Assert.AreEqual(0, race.D[0].Crashes, "at " + race.D[0].S);
            }
            Assert.GreaterOrEqual(race.D[0].Best, Course.Length);
        }

        [Test]
        public void TheBotsStickMeansWhatItWants()
        {
            var race = At(205f);
            ref var d = ref race.D[0];
            Course.Across(205f, out var right, out var up);
            var to = (Course.Way(205f) + right * 0.3f - up * 0.2f).normalized;
            for (int n = 0; n < 30; n++) race.Step(new Stick { Fly = race.Steer(d, to, false, false) }, default);
            Assert.Less(Vector3.Angle(d.Nose, to), 5f);
        }

        // ---------------------------------------------------------------- what happens on the way

        [Test]
        public void AHoopChargesOnceAPass()
        {
            var race = At(Course.HoopS(3) - 1f);
            race.D[0].Pos += Course.Hoop(3, out _) - Course.At(Course.HoopS(3));
            float had = race.D[0].Charge;
            var all = Run(race, 40);
            Assert.AreEqual(1, all.Count(m => m.Kind == Happening.Hoop && m.Who == 0 && (int)m.What == 3));
            Assert.Greater(race.D[0].Charge, had + Rules.HoopCharge - 0.01f);
        }

        [Test]
        public void HeadOnIsACrashAndThenItGoesOn()
        {
            var race = At(350f, empty: false); // in the duct, straight at its side
            ref var d = ref race.D[0];
            Course.Across(350f, out var side, out _);
            Race.Point(side, out d.Yaw, out d.Pitch); d.Speed = 12f; d.Vel = side * 12f;
            var all = Run(race, 60);
            Assert.IsTrue(all.Any(m => m.Kind == Happening.Crash && m.Who == 0));
            Assert.AreEqual(1, d.Crashes);
            all = Run(race, 150);
            Assert.IsTrue(all.Any(m => m.Kind == Happening.Back));
            Assert.IsTrue(race.D[0].Flying);
        }

        [Test]
        public void WhoFollowsCloselyTakesTheirCharge()
        {
            var race = At(130f, 131.5f);
            race.D[0].Charge = 0.2f; race.D[1].Charge = 0.8f;
            Run(race, 60, Brake, Brake);
            Assert.Less(race.D[1].Charge, 0.79f);
            Assert.Greater(race.D[0].Charge, 0.21f);
        }

        [Test]
        public void TwoLapsMakeAWinner()
        {
            var race = At(Course.Length * Rules.Laps - 1f);
            var all = Run(race, 60);
            Assert.AreEqual(0, race.Winner);
            Assert.IsTrue(race.D[0].Done);
            Assert.AreEqual(1, all.Count(m => m.Kind == Happening.Finish));
        }

        [Test]
        public void SomethingReachesForWhoeverComesBy([ValueSource(nameof(maps))] int map)
        {
            var race = At(Map.All[map].Reach.S - 9f, map: map);
            Assert.IsTrue(Run(race, 120).Any(m => m.Kind == Happening.Reach));
        }

        // ---------------------------------------------------------------- the same race everywhere

        static Race Bots(int map, int seed, int steps, Action<Race, int> each = null, float good = 0.6f)
        {
            var race = new Race(Map.All[map], Walls(map));
            Brain a = new Brain(good, seed), b = new Brain(good, seed + 1);
            for (int n = 0; n < steps && !(race.D[0].Done && race.D[1].Done); n++) { race.Events.Clear(); race.Step(a.Think(race, 0), b.Think(race, 1)); each?.Invoke(race, n); }
            return race;
        }

        [Test]
        public void ItFitsOnTheTapeAndComesBackTheSame([ValueSource(nameof(maps))] int map)
        {
            var tape = new Tape();
            Race copy = null;
            Bots(map, 5, 2400, (race, n) =>
            {
                if (n == 1200)
                {
                    race.Sync(tape.Start(true));
                    int length = tape.At;
                    copy = new Race(Map.All[map], Walls(map));
                    copy.Sync(tape.Start(false));
                    Assert.AreEqual(length, tape.At);
                }
                else if (copy != null) copy.Step(race.D[0].Held, race.D[1].Held);
                if (copy == null) return;
                for (int p = 0; p < 2; p++)
                {
                    Assert.AreEqual(race.D[p].Pos.x, copy.D[p].Pos.x, 0f, "step " + n);
                    Assert.AreEqual(race.D[p].Charge, copy.D[p].Charge, 0f, "step " + n);
                    Assert.AreEqual(race.D[p].S, copy.D[p].S, 0f, "step " + n);
                }
            });
        }

        /// <summary>On the joiner's machine: see Race.Led.</summary>
        [Test]
        public void WhatOnlyTheHostCanSayIsWaitedFor()
        {
            // Both head for the floor, and only one of them knows how that ends
            var race = At(200f, 210f);
            race.Led = 1;
            for (int i = 0; i < 2; i++) { ref var d = ref race.D[i]; d.Pos.y = 1f; d.Pitch = -70f; d.Vel = d.Nose * 14f; d.Speed = 14f; }
            var all = Run(race, 60);
            Assert.AreEqual(1, all.Count(m => m.Kind == Happening.Crash));
            Assert.AreEqual(State.Tumbling, race.D[1].State);
            Assert.AreEqual(State.Flying, race.D[0].State);

            // They are home, but whether as the first is another matter
            race = At(Rules.Laps * Course.Length - 1f);
            race.D[0].Lap = Rules.Laps - 1;
            race.Led = 0;
            Run(race, 60);
            Assert.IsTrue(race.D[0].Done);
            Assert.AreEqual(-1, race.Winner);
        }

        [Test]
        public void WithTheirHandsOffTheyFlyOn()
        {
            var race = At(200f);
            race.HandsOff = true;
            Run(race, 30, Boost, Boost);
            Assert.IsFalse(race.D[0].Boosting);
            Assert.Greater(race.D[0].S, 201f);
        }

        [Test]
        public void BotsGetHome([ValueSource(nameof(maps))] int map, [Values(0.15f, 0.5f, 1f)] float good)
        {
            var race = Bots(map, 11, (int)Rules.TimeLimit * Rules.StepsPerSecond, null, good);
            Assert.GreaterOrEqual(race.Winner, 0);
            Assert.Less(race.D[race.Winner].Finished, 130f);
        }

        [Test]
        public void NobodyEverLeavesTheMap([ValueSource(nameof(maps))] int map)
        {
            var Course = Map.All[map].Course;
            var dice = new System.Random(3);
            Stick a = default, b = default;
            var race = new Race(Map.All[map], Walls(map));
            for (int n = 0; n < 120 * 90; n++)
            {
                if (n % 30 == 0) { a = Wild(dice); b = Wild(dice); }
                race.Step(a, b);
                for (int p = 0; p < 2; p++)
                {
                    var at = race.D[p].Pos;
                    Assert.IsFalse(float.IsNaN(at.x + at.y + at.z), "step " + n);
                    Assert.Greater(at.y, 0f, "step " + n);
                    Assert.Less((at - Course.At(race.D[p].S)).magnitude, 30f, "step " + n);
                }
            }
        }

        static Stick Wild(System.Random dice) => new Stick { Fly = new Vector2((float)dice.NextDouble() * 2f - 1f, (float)dice.NextDouble() * 2f - 1f), Boost = dice.Next(3) == 0, Brake = dice.Next(4) == 0 };
    }
}
