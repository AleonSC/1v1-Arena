using System;
using System.Linq;
using NUnit.Framework;
using Pursuit.Sim;
using UnityEngine;

namespace Pursuit.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class PursuitTests
    {
        const float Dt = 1f / 60f;
        const int Cop = Rules.Cop, Robber = Rules.Robber;
        static readonly Pedals gas = new Pedals { Gas = 1f };

        /// <summary>No traffic near, the head start over, and both cars where they're wanted.</summary>
        static ChaseSim Empty(Vector2 cop, float copYaw, Vector2 robber, float robberYaw)
        {
            var sim = new ChaseSim(5) { Time = Rules.HeadStart };
            foreach (var d in sim.Drivers) { d.Car.At = new Vector2(500f, 500f); d.Car.Wet = 1e9f; }
            sim.Cars[Cop].Put(cop, copYaw); sim.Cars[Robber].Put(robber, robberYaw);
            for (int i = 0; i < 2; i++) for (int g = 0; g < 3; g++) sim.Rest[i, g] = 0f;
            return sim;
        }

        static void Run(ChaseSim sim, float seconds, Pedals cop = default, Pedals robber = default)
        {
            for (float t = 0f; t < seconds && sim.Outcome == Ending.None; t += Dt)
            {
                foreach (var d in sim.Drivers) d.Car.Wet = 1e9f;
                sim.Step(cop, robber, Dt);
            }
        }

        static bool Happened(ChaseSim sim, Happening kind, int who = -2) => sim.Moments.Any(m => m.Kind == kind && (who == -2 || m.Who == who));

        // ---------------------------------------------------------------- the city

        [Test]
        public void TheStreetsAreClear()
        {
            for (int i = 0; i < Streets.Dots.Length; i++)
                foreach (var l in Streets.Links[i])
                {
                    Vector2 a = Streets.Dots[i], b = Streets.Dots[l.To];
                    Assert.IsTrue(City.Clear(a, b, 0.9f), $"a building between {a} and {b}");
                    if (l.Jump || Array.IndexOf(Streets.ExitDots, i) >= 0 || Array.IndexOf(Streets.ExitDots, l.To) >= 0) continue;
                    foreach (var w in City.Walls) Assert.IsFalse(City.Crosses(w, a, b, 0.9f), $"a wall between {a} and {b}");
                    foreach (var p in City.Posts)
                    {
                        float along = Mathf.Clamp01(Vector2.Dot(p.At - a, b - a) / (b - a).sqrMagnitude);
                        Assert.Greater((a + (b - a) * along - p.At).magnitude, p.Radius + 1f, $"a post between {a} and {b}");
                    }
                }
        }

        [Test]
        public void EverythingCanBeReached()
        {
            var route = new Route();
            route.Measure(City.Crossing(3, 3), Vector2.zero, false);
            foreach (int d in Streets.SiteDots.Concat(Streets.ExitDots)) Assert.Less(route.Cost[d], 700f, "no way to " + Streets.Dots[d]);
            Assert.GreaterOrEqual(City.Sites.Length, Rules.Bags + 2, "the robber has to have a choice");
            foreach (var s in City.Sites) foreach (var b in City.Solids) Assert.IsFalse(City.Crosses(b, s.At - Vector2.one, s.At + Vector2.one, 2f), s.Name);
        }

        [Test]
        public void ThingsStandWhereTheyShould()
        {
            foreach (var p in City.Props)
            {
                Assert.IsFalse(City.OnRoad(p.At), $"{p.What} on the road at {p.At}");
                foreach (var b in City.Buildings) Assert.IsFalse(b.Holds(p.At), $"{p.What} in a building at {p.At}");
            }
            Assert.Greater(City.Props.Length, 250);
        }

        /// <summary>Blender builds the city from this file. Write it again with Tools > 1v1 Arena > Write City Layout For Blender.</summary>
        [Test]
        public void TheModelsAreMadeFromThisMap()
        {
            string path = System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, "Art", "Getaway", "city.json");
            Assert.AreEqual(Layout.Json(), System.IO.File.ReadAllText(path).Replace("\r\n", "\n"));
        }

        // ---------------------------------------------------------------- driving

        [Test]
        public void ACarGetsUpToSpeedAndStops()
        {
            var sim = Empty(new Vector2(-190f, 0f), Mathf.PI / 2f, new Vector2(-150f, 200f), Mathf.PI / 2f);
            Run(sim, 5f, gas);
            Assert.That(sim.Cars[Cop].Speed, Is.InRange(33f, 43f));
            Assert.Less(Mathf.Abs(sim.Cars[Cop].At.y), 0.1f, "straight on");
            Run(sim, 2.2f, new Pedals { Brake = 1f });
            Assert.Less(sim.Cars[Cop].Speed, 14.5f);
        }

        [Test]
        public void NitroIsFasterAndRunsOut()
        {
            var sim = Empty(new Vector2(-150f, 204f), Mathf.PI / 2f, new Vector2(-190f, 0f), Mathf.PI / 2f);
            sim.Cars[Robber].Nitro = 1f; sim.Cars[Robber].Going = new Vector2(20f, 0f);
            Run(sim, 2.6f, default, new Pedals { Gas = 1f, Nitro = true });
            Assert.Greater(sim.Cars[Robber].Speed, 42f);
            Run(sim, 0.4f, default, new Pedals { Gas = 1f, Nitro = true });
            Assert.Less(sim.Cars[Robber].Nitro, 0.06f);
        }

        /// <summary>From a street into the one across it, at a speed where only the handbrake gets it round.</summary>
        [Test]
        public void TheHandbrakeGetsItRoundTheCorner()
        {
            float Out(bool drift)
            {
                var sim = Empty(new Vector2(-150f, 204f), 0f, new Vector2(-136f, 40f), 0f);
                var car = sim.Cars[Robber];
                car.Going = new Vector2(0f, 26f);
                Run(sim, 1.5f, default, new Pedals { Gas = 0.6f, Steer = 1f, Drift = drift });
                return Mathf.Abs(car.Yaw);
            }
            Assert.Greater(Out(true), Out(false) * 1.12f);
        }

        [Test]
        public void ASpinComesToRest()
        {
            var sim = Empty(new Vector2(-150f, 204f), 0f, new Vector2(-190f, 0f), Mathf.PI / 2f);
            var car = sim.Cars[Robber];
            car.Going = new Vector2(24f, 0f); car.Turning = 6f; car.Upset = 1f;
            Run(sim, 0.6f, default, default);
            Assert.Greater(Mathf.Abs(car.SlideAngle), 0.5f, "a hard shove spins it");
            Run(sim, 3f, default, default);
            Assert.Less(Mathf.Abs(car.Turning), 0.3f);
        }

        [Test]
        public void WallsStopIt()
        {
            var sim = Empty(new Vector2(-150f, 204f), 0f, new Vector2(-170f, 20f), 0f); // into the houses across the street
            Run(sim, 3f, default, new Pedals { Gas = 1f });
            foreach (var b in City.Buildings) Assert.IsFalse(b.Holds(sim.Cars[Robber].At));
            Assert.IsTrue(Happened(sim, Happening.Crash, Robber));
        }

        [Test]
        public void NobodyLeavesTheMap()
        {
            for (int seed = 0; seed < 8; seed++)
            {
                var dice = new System.Random(seed);
                var sim = new ChaseSim(seed);
                var p = new Pedals[2];
                for (int i = 0; i < 60 * 40 && sim.Outcome == Ending.None; i++)
                {
                    if (i % 30 == 0) for (int k = 0; k < 2; k++) p[k] = new Pedals { Gas = 1f, Steer = (float)dice.NextDouble() * 2f - 1f, Nitro = dice.Next(3) == 0, Drift = dice.Next(3) == 0, Brake = dice.Next(4) == 0 ? 1f : 0f, Use = dice.Next(8) };
                    sim.Step(p[0], p[1], Dt);
                    if (i % 4 != 0) continue;
                    foreach (var c in sim.All)
                    {
                        // Not one Assert for each: that takes longer than the game.
                        if (float.IsNaN(c.At.x + c.At.y + c.Yaw + c.High) || Mathf.Max(Mathf.Abs(c.At.x), Mathf.Abs(c.At.y)) > City.Edge + 78f) Assert.Fail($"seed {seed}: {c.At}");
                        foreach (var b in City.Buildings) if (Mathf.Abs(c.At.x - b.Mid.x) < b.Half.x - 1f && Mathf.Abs(c.At.y - b.Mid.y) < b.Half.y - 1f) Assert.Fail($"seed {seed}: in a building at {c.At}");
                    }
                }
            }
        }

        [Test]
        public void TheOpenBridgeTakesARun()
        {
            Vector2 at = new Vector2(City.Line(City.JumpA), 40f);
            var sim = Empty(new Vector2(150f, -204f), 0f, at, 0f);
            sim.Cars[Robber].Going = new Vector2(0f, 24f);
            Run(sim, 4f, default, gas);
            Assert.IsFalse(Happened(sim, Happening.Splash));
            Assert.Greater(sim.Cars[Robber].At.y, City.WaterHigh + 4f, "over");
            Assert.AreEqual(100f, sim.Cars[Robber].Health);

            sim = Empty(new Vector2(150f, -204f), 0f, new Vector2(at.x, 82f), 0f);
            sim.Cars[Robber].Going = new Vector2(0f, 9f);
            Run(sim, 5f, default, new Pedals { Gas = 0.35f });
            Assert.IsTrue(Happened(sim, Happening.Splash, Robber), "too slow");
            Assert.IsTrue(Happened(sim, Happening.Back, Robber));
            Assert.Less(sim.Cars[Robber].Health, 100f);
        }

        [Test]
        public void OverTheRailingIsTheHarbour()
        {
            foreach (var way in new[] { Vector2.down, Vector2.right })
            {
                var sim = Empty(new Vector2(-150f, 204f), 0f, way * (City.Rim - 4f), Mathf.Atan2(way.x, way.y));
                var car = sim.Cars[Robber];
                car.Going = way * 36f; car.High = 3f; car.Flying = true;
                Run(sim, 5f, default, gas);
                Assert.IsTrue(Happened(sim, Happening.Splash, Robber));
                Assert.IsTrue(Happened(sim, Happening.Back, Robber));
                Assert.Less(Mathf.Max(Mathf.Abs(car.At.x), Mathf.Abs(car.At.y)), City.Rim, "back in town");
            }
        }

        // ---------------------------------------------------------------- the gadgets

        [Test]
        public void SpikesPopTheRobbersTyres()
        {
            var sim = Empty(new Vector2(-190f, 0f), Mathf.PI / 2f, new Vector2(-176f, 0f), Mathf.PI / 2f);
            sim.Cars[Cop].Going = sim.Cars[Robber].Going = new Vector2(26f, 0f);
            Run(sim, 2f, new Pedals { Gas = 0.7f, Use = 1 }, new Pedals { Gas = 0.7f });
            Assert.IsTrue(Happened(sim, Happening.Popped, Robber));
            Assert.Greater(sim.Cars[Robber].Flat, 0f);
            Assert.AreEqual(0f, sim.Cars[Cop].Flat, "not the cop's own");
            Assert.Greater(sim.Rest[Cop, 0], 5f);
        }

        [Test]
        public void TheRoadblockIsAheadOfThem()
        {
            var sim = Empty(new Vector2(-196f, 0f), Mathf.PI / 2f, new Vector2(-170f, 0f), Mathf.PI / 2f);
            sim.Cars[Robber].Going = new Vector2(25f, 0f);
            Run(sim, 0.1f, new Pedals { Use = 2 }, gas);
            var at = Streets.Blocks[sim.Block].At;
            Assert.AreEqual(0f, at.y, 0.1f, "on the same street");
            Assert.That(at.x - sim.Cars[Robber].At.x, Is.InRange(Rules.BlockNear - 5f, Rules.BlockFar));
            // Right through the middle of it.
            Run(sim, 5f, default, gas);
            Assert.IsTrue(sim.BlockBroken);
            Assert.That(sim.Cars[Robber].Health, Is.InRange(70f, 95f));
        }

        [Test]
        public void TheHelicopterSeesThroughEverything()
        {
            var sim = Empty(new Vector2(-190f, 204f), 0f, new Vector2(136f, -150f), 0f);
            Run(sim, 3f);
            Assert.IsFalse(sim.Seen);
            sim.Disguise = 5f;
            Run(sim, 0.1f, new Pedals { Use = 4 });
            Run(sim, 5f);
            Assert.IsTrue(sim.Lit); Assert.IsTrue(sim.Seen);
            Assert.AreEqual(0f, sim.Disguise);
            sim.Rest[Robber, 2] = 0f;
            Run(sim, 0.1f, default, new Pedals { Use = 4 });
            Assert.IsTrue(Happened(sim, Happening.NotReady, Robber), "no changing in the spotlight");
        }

        [Test]
        public void OilSpinsTheCop()
        {
            var sim = Empty(new Vector2(-190f, 0f), Mathf.PI / 2f, new Vector2(-165f, 0f), Mathf.PI / 2f);
            sim.Cars[Cop].Going = sim.Cars[Robber].Going = new Vector2(26f, 0f);
            Run(sim, 1.6f, new Pedals { Gas = 0.7f }, new Pedals { Gas = 0.7f, Use = 1 });
            Assert.IsTrue(Happened(sim, Happening.Slipped, Cop));
            Assert.Greater(Mathf.Abs(sim.Cars[Cop].SlideAngle), 0.25f);
            Assert.IsFalse(Happened(sim, Happening.Slipped, Robber));
        }

        [Test]
        public void SmokeHidesTheRobber()
        {
            var sim = Empty(new Vector2(-190f, 0f), Mathf.PI / 2f, new Vector2(-150f, 0f), Mathf.PI / 2f);
            sim.Cars[Robber].Going = new Vector2(20f, 0f);
            Run(sim, 0.5f, default, gas);
            Assert.IsTrue(sim.Seen);
            Run(sim, 3f, default, new Pedals { Gas = 0.5f, Use = 2 });
            Assert.IsFalse(sim.Seen);
            Assert.IsTrue(Happened(sim, Happening.Lost));
        }

        [Test]
        public void NitroStillPressedDoesNotSpoilADisguise()
        {
            var sim = new ChaseSim(3);
            var go = new Pedals { Gas = 1f, Nitro = true };
            for (int i = 0; i < 60; i++) sim.Step(default, go, Dt);
            sim.Rest[Rules.Robber, 2] = 0f;
            go.Use = 4;
            sim.Step(default, go, Dt);
            go.Use = 0;
            for (int i = 0; i < 20; i++) sim.Step(default, go, Dt);
            Assert.Greater(sim.Disguise, 0f); Assert.IsFalse(sim.Cars[Rules.Robber].Boosting);
            sim.Step(default, new Pedals { Gas = 1f }, Dt);
            for (int i = 0; i < 3; i++) sim.Step(default, go, Dt);
            Assert.AreEqual(0f, sim.Disguise);
        }

        [Test]
        public void ADisguiseLastsUntilABump()
        {
            var sim = Empty(new Vector2(-190f, 0f), Mathf.PI / 2f, new Vector2(-130f, 0f), Mathf.PI / 2f);
            Run(sim, 3f, default, new Pedals { Use = 4 });
            Assert.Greater(sim.Disguise, 0f); Assert.IsFalse(sim.Seen);
            sim.Cars[Cop].Put(new Vector2(-139f, 0f), Mathf.PI / 2f); sim.Cars[Cop].Going = new Vector2(20f, 0f);
            Run(sim, 0.5f);
            Assert.AreEqual(0f, sim.Disguise);
            Assert.IsTrue(Happened(sim, Happening.Unmasked));
        }

        // ---------------------------------------------------------------- winning

        [Test]
        public void FourBagsAndOut()
        {
            var sim = Empty(new Vector2(200f, -200f), 0f, Vector2.zero, 0f);
            var gate = City.Exits[0];
            sim.Cars[Robber].Put(gate.Gate.Mid - gate.Way * 12f, Mathf.Atan2(gate.Way.x, gate.Way.y));
            Run(sim, 2f, default, gas);
            Assert.AreEqual(Ending.None, sim.Outcome, "it's shut");
            for (int i = 0; i < Rules.Bags; i++)
            {
                Assert.IsFalse(sim.Open);
                sim.Cars[Robber].Put(City.Sites[i].At, 0f);
                Run(sim, Rules.LoadTime + 0.1f);
                Assert.AreEqual(i + 1, sim.Got);
            }
            Assert.IsTrue(sim.Open);
            sim.Cars[Robber].Put(gate.Gate.Mid - gate.Way * 12f, Mathf.Atan2(gate.Way.x, gate.Way.y));
            Run(sim, 4f, default, gas);
            Assert.AreEqual(Ending.Escaped, sim.Outcome);
        }

        [Test]
        public void NoBagAtFullSpeed()
        {
            var at = City.Sites[0].At;
            var sim = Empty(new Vector2(200f, -200f), 0f, at - new Vector2(7f, 0f), Mathf.PI / 2f);
            sim.Cars[Robber].Going = new Vector2(24f, 0f);
            Run(sim, 0.7f, default, gas);
            Assert.AreEqual(0, sim.Got);
        }

        [Test]
        public void StandingNextToTheCopIsAnArrest()
        {
            var sim = Empty(new Vector2(-190f, 0f), Mathf.PI / 2f, new Vector2(-185f, 0f), Mathf.PI / 2f);
            Run(sim, Rules.BustTime - 0.2f);
            Assert.AreEqual(Ending.None, sim.Outcome);
            Run(sim, 0.4f);
            Assert.AreEqual(Ending.Busted, sim.Outcome);
        }

        [Test]
        public void RammingWrecksTheRobber()
        {
            var sim = Empty(new Vector2(-190f, 0f), Mathf.PI / 2f, new Vector2(-150f, 0f), Mathf.PI / 2f);
            for (int i = 0; i < 12 && sim.Outcome == Ending.None; i++)
            {
                sim.Cars[Robber].Put(new Vector2(-150f, 0f), Mathf.PI / 2f);
                sim.Cars[Cop].Put(new Vector2(-165f, 0f), Mathf.PI / 2f); sim.Cars[Cop].Going = new Vector2(24f, 0f);
                Run(sim, 0.7f, gas);
            }
            Assert.AreEqual(Ending.Wrecked, sim.Outcome);
            Assert.Greater(sim.Cars[Cop].Health, 20f, "the one that rams comes off better");
        }

        [Test]
        public void TimeIsOnTheCopsSide()
        {
            var sim = Empty(new Vector2(200f, -200f), 0f, new Vector2(-200f, 200f), 0f);
            sim.Time = Rules.Seconds - 1f;
            Run(sim, 1.5f);
            Assert.AreEqual(Ending.Sealed, sim.Outcome);
        }

        [Test]
        public void TheTrafficKeepsMoving()
        {
            var sim = new ChaseSim(3);
            float[] gone = new float[Rules.Traffic];
            sim.Cars[Cop].Put(new Vector2(-170f, -170f), 0f); sim.Cars[Robber].Put(new Vector2(170f, -100f), 0f); // both out of the way
            for (int i = 0; i < 60 * 30; i++) { sim.Step(default, default, Dt); for (int k = 0; k < gone.Length; k++) gone[k] += sim.Drivers[k].Car.Speed * Dt; }
            Assert.Greater(gone.Count(g => g > 150f), Rules.Traffic - 5, string.Join(" ", gone.Select(g => Mathf.RoundToInt(g))));
            Assert.Less(sim.Drivers.Count(d => !City.OnRoad(d.Car.At)), 4, "on the pavement");
        }

        // ---------------------------------------------------------------- the bots

        static Ending Play(int seed, float cop, float robber, out ChaseSim sim)
        {
            sim = new ChaseSim(seed);
            var c = new CopBrain(sim, cop, seed + 1);
            var r = new RobberBrain(sim, robber, seed + 2);
            while (sim.Outcome == Ending.None) sim.Step(c.Think(Dt), r.Think(Dt), Dt);
            return sim.Outcome;
        }

        [Test]
        public void TheBotsGiveEachOtherAGame()
        {
            const int games = 40;
            int away = 0; float time = 0f, bags = 0f;
            for (int i = 0; i < games; i++) { if (Play(100 + i, 0.6f, 0.6f, out var sim) == Ending.Escaped) away++; time += sim.Time; bags += sim.Got; }
            Assert.That(away / (float)games, Is.InRange(0.28f, 0.68f), "how often the robber gets away");
            Assert.That(time / games, Is.InRange(35f, 110f), "seconds");
            Assert.Greater(bags / games, 2.2f);
        }

        [Test]
        public void ABetterDriverWinsMore()
        {
            int good = 0, bad = 0;
            for (int i = 0; i < 24; i++) { if (Play(300 + i, 0.2f, 1f, out _) == Ending.Escaped) good++; if (Play(300 + i, 1f, 0.2f, out _) == Ending.Escaped) bad++; }
            Assert.Greater(good, bad + 2);
        }

        [Test]
        public void TheSameSeedIsTheSameChase()
        {
            Play(7, 0.5f, 0.5f, out var a); Play(7, 0.5f, 0.5f, out var b);
            Assert.AreEqual(a.Time, b.Time); Assert.AreEqual(a.MomentCount, b.MomentCount); Assert.AreEqual(a.Cars[1].At, b.Cars[1].At);
        }
    }
}
