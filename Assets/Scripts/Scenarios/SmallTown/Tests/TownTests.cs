using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Tiny.Sim;
using UnityEngine;

namespace Tiny.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class TownTests
    {
        const float Dt = 1f / 60f;
        static readonly Vector2 Open = new Vector2(0f, 0f); // the middle of Main Street, nothing near

        static void Run(TownSim sim, float seconds, Pad tiny = default, Pad giant = default)
        {
            for (float t = 0f; t < seconds && sim.Outcome == 0; t += Dt) sim.Step(tiny, giant, Dt);
        }

        static bool Happened(TownSim sim, Happening kind) => sim.Moments.Any(m => m.Kind == kind);

        /// <summary>The tiny one somewhere, the giant's laser and eyes somewhere else, the train far off.</summary>
        static TownSim At(Vector2 tiny, Vector2 aim, int seed = 1)
        {
            var sim = new TownSim(seed);
            sim.Runner.At = tiny;
            sim.Giant.Aim = sim.Giant.Spot = aim;
            sim.Train.S = 20f; sim.Train.Off = 1000f;
            for (int i = 0; i < sim.Got.Length; i++) sim.Got[i] = true; // nothing to pick up by accident
            return sim;
        }

        static int First(Kind what) => Array.FindIndex(Town.Things, t => t.What == what);
        static readonly Pad Shoot = new Pad { Fire = true };
        /// <summary>Long enough to burn someone who stays where they are.</summary>
        const float Burn = Rules.WarmTime + Rules.BurnTime + 0.05f;

        // ---------------------------------------------------------------- the place

        [Test]
        public void EverywhereCanBeReached()
        {
            var paths = new Paths();
            paths.Measure(TownSim.Starts[0], false, 0f, null);
            for (int i = 0; i < Town.GemSpots.Length; i++)
            {
                var g = Town.GemSpots[i];
                Assert.IsTrue(Town.Free(g.At, Rules.Radius), $"gem {i} is inside something");
                Assert.Greater(Town.ToCrack(g.At, out _, out _), Rules.CrackHalf, $"gem {i} has fallen into a crack");
                Assert.Less(paths.To(g.At), 90f, $"gem {i}");
            }
            foreach (var s in TownSim.Starts) { Assert.IsTrue(Town.Free(s, Rules.Radius), "start at " + s); Assert.Less(paths.To(s), 90f, "start at " + s); }
        }

        [Test]
        public void NobodyIsTrappedInAHouse()
        {
            foreach (var h in Town.Houses)
            {
                Assert.GreaterOrEqual(h.Gaps.Length, 2, h.Name);
                foreach (var g in h.Gaps)
                    for (float k = -0.55f; k <= 0.55f; k += 0.05f)
                        Assert.IsTrue(Town.Free(g.At + (g.Across ? Vector2.right : Vector2.up) * k, Rules.Radius), $"{h.Name}: something blocks the way through at {g.At}");
            }
        }

        [Test]
        public void ThingsDoNotStandInCracksOrDoorways()
        {
            for (int i = 0; i < Town.Things.Length; i++)
            {
                var t = Town.Things[i];
                var n = Town.Of(t.What);
                if (n.Trunk > 0f) Assert.Greater(Town.ToCrack(t.At, out _, out _), Rules.CrackHalf + n.Trunk * 0.5f, $"{t.What} {i} at {t.At}");
                foreach (var s in Town.Solids) if (n.Trunk > 0f || n.Box) Assert.IsFalse(t.At.x > s.Low.x && t.At.x < s.High.x && t.At.y > s.Low.y && t.At.y < s.High.y, $"{t.What} {i} at {t.At} is in a wall");
            }
        }

        [Test]
        public void TheRailwayGoesAllTheWayRound()
        {
            Town.Rail(0f, out var last, out float lastYaw);
            for (float s = 0.25f; s <= Town.RailLong; s += 0.25f)
            {
                Town.Rail(s, out var at, out float yaw);
                Assert.That((at - last).magnitude, Is.InRange(0.2f, 0.3f), $"at {s}");
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(yaw, lastYaw)), 5f, $"at {s}");
                last = at; lastYaw = yaw;
            }
            Town.Rail(0f, out var start, out _);
            Assert.Less((last - start).magnitude, 0.5f);
            Town.Rail(Town.StationAt, out var stop, out _);
            Assert.AreEqual(-Town.RailY, stop.y, 0.01f);
            Assert.AreEqual(14f, stop.x, 0.01f);
        }

        [Test]
        public void FifteenGemsHalfOfThemIndoorsAndOneOnTheTrain()
        {
            for (int seed = 1; seed < 40; seed++)
            {
                var sim = new TownSim(seed);
                Assert.AreEqual(Rules.Gems, sim.Gems.Distinct().Count());
                Assert.AreEqual(Rules.Indoors, sim.Gems.Count(g => g < Town.GemSpots.Length && Town.GemSpots[g].In >= 0));
                Assert.AreEqual(1, sim.Gems.Count(g => g == Town.TrainGem));
            }
        }

        // ---------------------------------------------------------------- the laser and the glass

        [Test]
        public void TheLaserBurnsWhoeverStaysInIt()
        {
            var sim = At(Open, Open);
            Run(sim, Rules.WarmTime * 0.9f, default, Shoot);
            Assert.AreEqual(0f, sim.Runner.Heat, "it only glows at first");
            Run(sim, Rules.BurnTime * 0.8f, default, Shoot);
            Assert.IsTrue(Happened(sim, Happening.Singed));
            Assert.AreEqual(0, sim.Outcome, "there's time to get away");
            Run(sim, Rules.BurnTime * 0.5f, default, Shoot);
            Assert.AreEqual(1, sim.Outcome);
        }

        [Test]
        public void RunningGetsOneOutOfItAndTheyCoolOff()
        {
            var sim = At(Open, Open);
            sim.Runner.Yaw = 90f;
            Run(sim, Rules.WarmTime + 0.3f, default, Shoot);
            Assert.Greater(sim.Runner.Heat, 0.2f);
            Run(sim, 1f, new Pad { Move = Vector2.up, Jump = true }, Shoot);
            Assert.AreEqual(0, sim.Outcome);
            Run(sim, Rules.CoolTime);
            Assert.AreEqual(0f, sim.Runner.Heat);
        }

        [Test]
        public void TheSpotIsSlowerThanTheEyes()
        {
            var sim = At(new Vector2(20f, 0f), Open);
            Run(sim, 0.1f, default, Shoot);
            sim.Giant.Aim = new Vector2(20f, 0f);
            Run(sim, 1f, default, Shoot);
            Assert.AreEqual(Rules.SpotSpeed, sim.Giant.Spot.x, 0.2f);
        }

        [Test]
        public void ItRunsDryAndHasToCharge()
        {
            var sim = At(new Vector2(20f, 0f), Open);
            Run(sim, Rules.LaserTime + 0.1f, default, Shoot);
            Assert.IsTrue(sim.Giant.Spent);
            Assert.IsTrue(Happened(sim, Happening.Spent));
            Run(sim, Rules.ChargeTime * Rules.ChargeLeast * 0.8f, default, Shoot);
            Assert.IsFalse(sim.Giant.Firing);
            Run(sim, Rules.ChargeTime * Rules.ChargeLeast * 0.3f);
            Assert.IsFalse(sim.Giant.Spent);
            Run(sim, 0.1f, default, Shoot);
            Assert.IsTrue(sim.Giant.Firing);
        }

        [Test]
        public void ItDoesNotGetIntoACrack()
        {
            var crack = Town.Cracks[0][2];
            var sim = At(crack, crack);
            Town.Ray(sim.Giant.Eye, new Vector3(crack.x, 0f, crack.y), -1, sim.Broken, out int thing, out bool roof);
            Assert.IsTrue(thing < 0 && !roof, "nothing else keeps it off");
            Run(sim, 0.4f);
            Assert.IsTrue(sim.Runner.InCrack);
            Assert.IsFalse(sim.Runner.Exposed);
            sim.Giant.Glass = true; // not even through the glass
            sim.Runner.Heat = 0.8f;
            Run(sim, Rules.LaserTime, default, Shoot);
            Assert.AreEqual(0, sim.Outcome);
            Assert.AreEqual(0f, sim.Runner.Heat, "they cool off down there");
        }

        [Test]
        public void ClimbingOutOfACrackIsBackIntoTheLaser()
        {
            var crack = Town.Cracks[0][2];
            var sim = At(crack, crack);
            Run(sim, 0.4f);
            for (float t = 0f; t < 1f && sim.Runner.InCrack; t += Dt) sim.Step(new Pad { Move = Vector2.right }, default, Dt);
            Run(sim, Rules.ClimbTime + 0.05f);
            Assert.IsFalse(sim.Runner.InCrack);
            sim.Giant.Aim = sim.Runner.At;
            Run(sim, Burn, default, Shoot);
            Assert.AreEqual(1, sim.Outcome);
        }

        [Test]
        public void TheGlassMakesThingsCloserAndHotterButNotForLong()
        {
            var tap = new Pad { Jump = true };
            float Heat(bool glass)
            {
                var sim = At(Open, Open);
                sim.Giant.GlassRest = 0f;
                if (glass) sim.Step(default, tap, Dt);
                Assert.AreEqual(glass, sim.Giant.Glass);
                Run(sim, Rules.WarmTime + 0.3f, default, Shoot);
                return sim.Runner.Heat;
            }
            Assert.Greater(Heat(true), Heat(false) * 1.3f);

            var it = At(new Vector2(-24f, 9.7f), Open);
            it.Giant.GlassRest = 0f;
            it.Step(default, tap, Dt);
            it.Step(default, default, Dt);
            Run(it, Rules.GlassTime - 0.2f);
            Assert.IsTrue(it.Giant.Glass);
            Run(it, 0.3f);
            Assert.IsFalse(it.Giant.Glass);
            it.Step(default, tap, Dt);
            it.Step(default, default, Dt);
            Assert.IsFalse(it.Giant.Glass, "not again already");
            Run(it, Rules.GlassWait);
            it.Step(default, tap, Dt);
            it.Step(default, default, Dt);
            Run(it, 1f);
            it.Step(default, tap, Dt);
            Assert.IsFalse(it.Giant.Glass, "they can put it away");
            Assert.Less(it.Giant.GlassRest, Rules.GlassWait * 0.6f, "and get it back sooner");
        }

        [Test]
        public void ThroughTheGlassTheyNoticeMore()
        {
            float Seen(bool glass)
            {
                var sim = At(Open, Open);
                sim.Giant.Glass = glass;
                Run(sim, 2f);
                return sim.Runner.Seen;
            }
            Assert.Greater(Seen(true), Seen(false) * 1.8f);
        }

        [Test]
        public void CracksRunUnderWallsAndOneClimbsOutByPushing()
        {
            var line = Town.Cracks[1]; // from the diner to the bakery
            var sim = At(line[4], new Vector2(20f, 0f));
            Run(sim, 0.4f);
            for (float t = 0f; t < 3f && sim.Runner.At.y < line[5].y - 0.3f; t += Dt)
            {
                Town.ToCrack(sim.Runner.At, out _, out _);
                sim.Runner.Yaw = TownSim.Bearing(line[5] - sim.Runner.At);
                sim.Step(new Pad { Move = Vector2.up }, default, Dt);
            }
            Assert.IsTrue(sim.Runner.InCrack);
            Assert.AreEqual("Bakery", Town.Houses[Town.HouseAt(sim.Runner.At)].Name);
            Run(sim, 0.8f, new Pad { Move = Vector2.left });
            Assert.IsFalse(sim.Runner.InCrack);
            Assert.AreEqual(0f, sim.Runner.Sunk);
        }

        [Test]
        public void ADiveGoesOverACrack()
        {
            var sim = At(new Vector2(-9.2f, -0.6f), new Vector2(20f, 0f));
            sim.Runner.Yaw = 90f;
            Run(sim, Rules.DiveTime + Rules.DiveLie, new Pad { Move = Vector2.up, Jump = true });
            Assert.IsFalse(Happened(sim, Happening.Drop));
            Assert.Greater(sim.Runner.At.x, -6.4f);
        }

        [Test]
        public void ARoofKeepsTheLaserOffUntilItIsOpen()
        {
            int bakery = Array.FindIndex(Town.Houses, h => h.Name == "Bakery");
            var spot = new Vector2(-24f, 9.7f);
            var sim = At(spot, spot);
            sim.Giant.Round = 330f;
            Run(sim, Rules.LaserTime, default, Shoot);
            Assert.AreEqual(0, sim.Outcome);
            Assert.AreEqual(0f, sim.Runner.Heat);
            Assert.IsFalse(sim.Runner.Exposed);
            sim = At(spot, spot);
            sim.Giant.Round = 330f;
            Run(sim, Rules.LiftTime + 0.1f, default, new Pad { Aim = true, Move = Vector2.up }); // from higher up, to see over the walls
            Assert.AreEqual(bakery, sim.Giant.Open);
            Run(sim, Burn, default, new Pad { Aim = true, Fire = true });
            Assert.AreEqual(1, sim.Outcome);
        }

        [Test]
        public void LettingGoPutsTheRoofBack()
        {
            var sim = At(Open, new Vector2(-24f, 9.7f));
            sim.Giant.Round = 0f;
            Run(sim, 1.2f, default, new Pad { Aim = true });
            Assert.GreaterOrEqual(sim.Giant.Open, 0);
            Run(sim, Rules.LowerTime + 0.1f);
            Assert.AreEqual(-1, sim.Giant.Roof);
        }

        [Test]
        public void WhatTheyHideUnderHasToBurnFirst()
        {
            foreach (var kind in new[] { Kind.Car, Kind.Bench, Kind.Stall, Kind.Oak, Kind.Bush })
            {
                int i = kind == Kind.Bush ? Array.FindIndex(Town.Things, t => t.What == Kind.Bush && t.At.y > 24f) : First(kind);
                var under = Town.Things[i].At + (kind == Kind.Oak ? new Vector2(0.9f, 0f) : Vector2.zero);
                var sim = At(under, under);
                if (kind == Kind.Bush) sim.Giant.Round = 0f;
                var flat = new Pad { Crouch = true };
                Assert.AreEqual(i, Town.Under(under, sim.Broken), kind.ToString());
                Run(sim, Rules.WarmTime + Rules.Burns(kind) * 0.8f, flat, Shoot);
                Assert.AreEqual(i, sim.Giant.Burning, kind.ToString());
                Assert.AreEqual(0f, sim.Runner.Heat, kind + ": not while it stands");
                Assert.IsFalse(sim.Broken[i], kind.ToString());
                Run(sim, Rules.Burns(kind) * 0.3f, flat, Shoot);
                Assert.IsTrue(sim.Broken[i], kind.ToString());
                Run(sim, Rules.BurnTime + 0.1f, flat, Shoot);
                Assert.AreEqual(1, sim.Outcome, kind + ": and then them");
            }
        }

        [Test]
        public void HousesAreInTheWaySoTheyHaveToWalkRound()
        {
            var behind = new Vector2(-13f, 12.4f); // the toy shop
            var sim = At(behind, behind);
            Run(sim, Rules.LaserTime, default, Shoot);
            Assert.AreEqual(0f, sim.Runner.Heat);
            sim = At(behind, behind);
            Run(sim, 180f / Rules.WalkSpeed + 0.2f, default, new Pad { Move = Vector2.right });
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(sim.Giant.Round, 0f)), 15f);
            Run(sim, Burn, default, Shoot);
            Assert.AreEqual(1, sim.Outcome);
        }

        [Test]
        public void WhatTheGiantLooksAtStaysPutWhileTheyWalkAndLean()
        {
            var sim = At(Open, new Vector2(5f, 5f));
            Run(sim, 1f, default, new Pad { Move = new Vector2(0.6f, 1f) });
            Assert.Less((sim.Giant.Aim - new Vector2(5f, 5f)).magnitude, 0.05f);
            sim.Step(default, new Pad { Look = new Vector2(10f, 0f) }, Dt);
            Assert.Greater((sim.Giant.Aim - new Vector2(5f, 5f)).magnitude, 2f);
        }

        [Test]
        public void LeaningTakesThemUpAndOutOverTheTown()
        {
            var sim = At(new Vector2(-24f, 9.7f), Open);
            Run(sim, Rules.RiseTime, default, new Pad { Move = Vector2.down });
            var low = sim.Giant.Eye;
            Assert.AreEqual(Rules.EyeLow, low.y, 0.1f);
            Run(sim, Rules.RiseTime + 0.1f, default, new Pad { Move = Vector2.up });
            var high = sim.Giant.Eye;
            Assert.AreEqual(Rules.EyeHigh, high.y, 0.1f);
            Assert.Less(Mathf.Abs(high.z), Town.North, "over the town");
            Assert.Greater(Mathf.Abs(low.z), Town.North, "beside it");
        }

        // ---------------------------------------------------------------- the tiny one

        [Test]
        public void OnlyWhoeverLiesFlatFitsUnderACar()
        {
            var car = Town.Things[First(Kind.Car)];
            Assert.IsFalse(Town.Free(car.At, Rules.Radius));
            Assert.IsTrue(Town.Free(car.At, Rules.Radius, true));
            var sim = At(car.At + new Vector2(0f, -3f), new Vector2(20f, 0f));
            sim.Runner.Yaw = 0f;
            Run(sim, 2f, new Pad { Move = Vector2.up });
            Assert.Less(sim.Runner.At.y, car.At.y - 1.2f);
            Run(sim, 1f, new Pad { Move = Vector2.up, Crouch = true });
            Assert.Greater(sim.Runner.At.y, car.At.y - 1f);
            Run(sim, 0.1f);
            Assert.IsTrue(sim.Runner.Duck, "no room to get up");
        }

        [Test]
        public void RunningInTheOpenIsNoticedSneakingLessAndIndoorsForgotten()
        {
            float Seen(Vector2 at, Pad pad, float seconds)
            {
                var sim = At(at, Open);
                sim.Runner.Yaw = 90f;
                Run(sim, seconds, pad);
                return sim.Runner.Seen;
            }
            float run = Seen(Open + new Vector2(-5f, 0.4f), new Pad { Move = Vector2.up }, 1.5f), sneak = Seen(Open + new Vector2(-2f, 0.4f), new Pad { Move = Vector2.up, Crouch = true }, 1.5f), still = Seen(Open, default, 1.5f);
            Assert.Greater(run, sneak); Assert.Greater(sneak, still); Assert.Greater(still, 0f);
            var home = At(new Vector2(-24f, 9.7f), Open);
            home.Runner.Seen = 0.9f;
            Run(home, 1.5f);
            Assert.Less(home.Runner.Seen, 0.4f);
        }

        [Test]
        public void LongEnoughInTheOpenAndTheGiantKnows()
        {
            var sim = At(Open, Open + new Vector2(0f, -4f));
            Run(sim, Rules.NoticeStill + 0.5f);
            Assert.Greater(sim.Runner.Shown, 0f);
            Assert.IsTrue(Happened(sim, Happening.Spotted));
            sim.Runner.At = new Vector2(-24f, 9.7f);
            Run(sim, Rules.SpottedHold + 0.1f);
            Assert.AreEqual(0f, sim.Runner.Shown);
        }

        [Test]
        public void NobodyTellsThemFromAFigureWhileTheyStandStill()
        {
            var figure = Town.Things[Array.FindIndex(Town.Things, t => t.What == Kind.Figure && t.At.x > 8f && t.At.y < 4f && t.At.y > 3f)];
            var sim = At(figure.At + new Vector2(-1f, -0.6f), Open);
            Run(sim, 6f);
            Assert.IsTrue(sim.Runner.Exposed);
            Assert.IsTrue(sim.Runner.Posing);
            Assert.AreEqual(0f, sim.Runner.Seen);
        }

        [Test]
        public void HousesAndTreesKeepTheirShadowSideOutOfSight()
        {
            var south = new Vector3(0f, 40f, -37f);
            Assert.IsTrue(Town.Sees(south, new Vector3(0f, 0.6f, 0f), -1, null));
            Assert.IsFalse(Town.Sees(south, new Vector3(-13f, 0.6f, 12.4f), -1, null), "behind the toy shop");
            Assert.IsTrue(Town.Sees(new Vector3(-13f, 40f, 37f), new Vector3(-13f, 0.6f, 12.4f), -1, null), "from the other side");
        }

        [Test]
        public void AGemTakesAMomentAndTenAreEnough()
        {
            var sim = At(Open, new Vector2(20f, 0f));
            for (int i = 0; i < Rules.Needed; i++)
            {
                int g = Array.FindIndex(sim.Gems, s => s < Town.GemSpots.Length && !Taken(sim, s));
                sim.Got[g] = false;
                sim.Runner.At = sim.GemAt(g);
                Run(sim, Rules.GemTime * 0.7f);
                Assert.IsFalse(sim.Got[g]);
                Run(sim, Rules.GemTime * 0.5f);
                Assert.IsTrue(sim.Got[g]);
                taken.Add(sim.Gems[g]);
            }
            Assert.AreEqual(2, sim.Outcome);
        }

        [Test]
        public void AGemGivesTheGiantOnlyAGeneralIdea()
        {
            float nearest = 99f, furthest = 0f;
            for (int seed = 1; seed <= 40; seed++)
            {
                var sim = At(Open, new Vector2(20f, 0f), seed);
                Assert.AreEqual(0f, sim.Hint.Left);
                int g = seed % (Rules.Gems - 1); // any but the one on the train
                sim.Got[g] = false;
                sim.Runner.At = sim.GemAt(g);
                Run(sim, Rules.GemTime + 0.1f);
                Assert.IsTrue(sim.Got[g]);
                Assert.Greater(sim.Hint.Left, Rules.HintTime - 0.2f);
                float off = (sim.Hint.At - sim.Runner.At).magnitude;
                Assert.Less(off, Rules.HintWide, "outside the ring");
                Assert.IsTrue(Mathf.Abs(sim.Hint.At.x) <= Town.East && Mathf.Abs(sim.Hint.At.y) <= Town.North, "off the table");
                nearest = Mathf.Min(nearest, off); furthest = Mathf.Max(furthest, off);
                Run(sim, Rules.HintTime);
                Assert.AreEqual(0f, sim.Hint.Left);
            }
            Assert.Greater(furthest - nearest, 3f, "always as far off");
        }

        readonly System.Collections.Generic.HashSet<int> taken = new System.Collections.Generic.HashSet<int>();
        bool Taken(TownSim sim, int spot) => taken.Contains(spot);
        [SetUp] public void Clean() => taken.Clear();

        [Test]
        public void TheClockIsOnTheGiantsSide()
        {
            var sim = At(new Vector2(-24f, 9.7f), Open);
            Run(sim, Rules.Seconds + 1f);
            Assert.AreEqual(3, sim.Outcome);
        }

        [Test]
        public void ADecoyRunsOffByItself()
        {
            var sim = At(Open, new Vector2(20f, 0f));
            sim.Step(new Pad { Fire = true }, default, Dt);
            Assert.AreEqual(Rules.Decoys - 1, sim.Runner.Decoys);
            Run(sim, 2f);
            Assert.Greater((sim.Decoy.At - Open).magnitude, 1.5f);
            Run(sim, Rules.DecoyTime);
            Assert.LessOrEqual(sim.Decoy.Left, 0f);
        }

        // ---------------------------------------------------------------- the train

        [Test]
        public void TheTrainStopsAtTheStationAndTakesPassengers()
        {
            var sim = At(new Vector2(-24f, 9.7f), Open);
            sim.Train.Off = 0f; sim.Train.S = Town.StationAt - 12f;
            Run(sim, 5f);
            Assert.Greater(sim.Train.Waiting, 0f);
            sim.Train.Wagon(1, out var at, out _);
            sim.Runner.At = at + new Vector2(0f, 2.2f);
            Assert.AreEqual(1, sim.Boardable(sim.Runner.At));
            sim.Step(new Pad { Fire = true }, default, Dt);
            Assert.AreEqual(1, sim.Runner.Riding);
            Run(sim, 6f);
            Assert.Greater((sim.Runner.At - at).magnitude, 4f);
            sim.Step(new Pad { Fire = true }, default, Dt);
            Assert.AreEqual(-1, sim.Runner.Riding);
            Assert.IsTrue(Town.Free(sim.Runner.At, Rules.Radius));
        }

        [Test]
        public void TheLaserTakesItOffTheRailsAndThrowsThePassengerOut()
        {
            var sim = At(Open, new Vector2(20f, 0f));
            sim.Train.Off = 0f; sim.Train.S = Town.StationAt; sim.Train.Waiting = 3f;
            sim.Runner.Riding = 1;
            sim.Train.Wagon(1, out var at, out _);
            sim.Giant.Aim = sim.Giant.Spot = at;
            for (int i = 0; i < sim.Broken.Length; i++) sim.Broken[i] = true; // no trees in the way
            Run(sim, Rules.WarmTime + Rules.WagonBurn + 0.05f, default, Shoot);
            Assert.AreEqual(0, sim.Outcome);
            Assert.AreEqual(-1, sim.Runner.Riding);
            Assert.Greater(sim.Train.Off, 0f);
            Assert.Greater(sim.Runner.Down, 0f);
        }

        [Test]
        public void StandingOnTheRailsHurtsButDoesNotKill()
        {
            var sim = At(new Vector2(-8f, -22f), Open);
            sim.Train.Off = 0f; sim.Train.S = Town.StationAt + 1f; sim.Train.Speed = 5f;
            Run(sim, 6f);
            Assert.IsTrue(Happened(sim, Happening.Bumped));
            Assert.AreEqual(0, sim.Outcome);
        }

        // ---------------------------------------------------------------- the computer players

        static (int outcome, float time, int gems) Match(int seed, float tiny, float giant)
        {
            var sim = new TownSim(seed);
            Brain a = new TinyBrain(sim, tiny, seed + 100), b = new GiantBrain(sim, giant, seed + 200);
            while (sim.Outcome == 0) sim.Step(a.Think(Dt), b.Think(Dt), Dt);
            return (sim.Outcome, sim.Time, sim.Runner.Gems);
        }

        [Test]
        public void EitherSideCanWin()
        {
            var all = Enumerable.Range(1, 24).AsParallel().Select(i => Match(i, 0.6f, 0.6f)).ToArray();
            int gems = all.Count(m => m.outcome == 2);
            Debug.Log($"Small Town: the tiny one wins {gems} of {all.Length}, after {all.Average(m => m.time):F0} s, with {all.Average(m => m.gems):F1} gems");
            Assert.That(gems, Is.InRange(5, 19));
            Assert.Greater(all.Average(m => m.time), 40f);
        }

        [Test]
        public void SkillCounts()
        {
            int Wins(float tiny, float giant) => Enumerable.Range(1, 16).AsParallel().Count(i => Match(i, tiny, giant).outcome == 2);
            Assert.Greater(Wins(1f, 0f), Wins(0f, 1f) + 3);
        }

        [Test]
        public void TheSameSeedGivesTheSameMatch() => Assert.AreEqual(Match(5, 0.5f, 0.5f), Match(5, 0.5f, 0.5f));

        [Test]
        public void BlenderHasTheSameTown()
        {
            string file = Path.Combine(Directory.GetCurrentDirectory(), "Art", "SmallTown", "town.json");
            if (!File.Exists(file)) Assert.Ignore("no Art folder here");
            Assert.AreEqual(Layout.Json(), File.ReadAllText(file).Replace("\r\n", "\n"), "Tools / 1v1 Arena / Write Town Layout For Blender, then build the models again");
        }
    }
}
