using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TrafficStop.Sim;
using UnityEngine;

namespace TrafficStop.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class StopTests
    {
        const float Dt = 1f / 60f;
        static readonly Vector2 AtWindow = new Vector2(-1.36f, 0.28f);

        static void Run(StopSim sim, float seconds, Pad driver = default, Pad officer = default)
        {
            for (float t = 0f; t < seconds && sim.Outcome == 0; t += Dt) sim.Tick(driver, officer, Dt);
        }
        static bool Happened(StopSim sim, Happening kind) => sim.Moments.Any(m => m.Kind == kind);
        static bool Happened(StopSim sim, Happening kind, int what) => sim.Moments.Any(m => m.Kind == kind && Mathf.RoundToInt(m.What) == what);

        /// <summary>At the side of the road with these spots rigged. The officer stands at the cruiser looking away, and nothing goes wrong by itself.</summary>
        static StopSim Stopped(params int[] rigged)
        {
            var sim = new StopSim(3);
            foreach (int i in rigged) sim.Rigged[i] = true;
            sim.DriverReady = sim.OfficerReady = true;
            sim.Tick(default, default, Dt);
            Assert.AreEqual(Phase.Stop, sim.Phase);
            sim.Since = Rules.GetOut;
            sim.Officer.Yaw = 180f;
            return sim;
        }

        static void Face(StopSim sim, Vector3 at)
        {
            for (int k = 0; k < 3; k++) // the eyes move along when they look behind them
            {
                var to = at - Car.EyeAt(sim.Driver.Yaw);
                sim.Driver.Yaw = StopSim.Bearing(new Vector2(to.x, to.z));
                sim.Driver.Pitch = Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            }
        }
        static void Watch(StopSim sim, Vector2 from, Vector3 at)
        {
            sim.Officer.At = from;
            var to = at - sim.Officer.Eye;
            sim.Officer.Yaw = StopSim.Bearing(new Vector2(to.x, to.z));
            sim.Officer.Pitch = Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
        }
        static readonly Pad Hold = new Pad { Fire = true };

        static void Hide(StopSim sim, int spot)
        {
            Face(sim, Car.Bag); Run(sim, Rules.TakeTime + 0.1f, Hold);
            Face(sim, Car.Spots[spot].At); Run(sim, Car.Spots[spot].Takes + 0.1f, Hold);
            Run(sim, 0.05f);
        }

        // ---------------------------------------------------------------- before the stop

        [Test]
        public void TheDriverCanPointAtEverything()
        {
            for (int i = 0; i < Car.Spots.Length; i++)
            {
                var sim = new StopSim(1);
                Face(sim, Car.Spots[i].At);
                sim.Tick(Hold, default, Dt);
                Assert.IsTrue(sim.Rigged[i], Car.Spots[i].Name);
                Assert.AreEqual(1, sim.RiggedCount);
            }
        }

        [Test]
        public void NoMoreThanFiveSpotsAndAnyOfThemCanBeUndone()
        {
            var sim = new StopSim(1);
            for (int i = 0; i < 7; i++) { Face(sim, Car.Spots[i].At); sim.Tick(Hold, default, Dt); sim.Tick(default, default, Dt); }
            Assert.AreEqual(Rules.Rigs, sim.RiggedCount);
            Face(sim, Car.Spots[0].At); sim.Tick(Hold, default, Dt);
            Assert.IsFalse(sim.Rigged[0]);
        }

        [Test]
        public void WhatIsNotChosenIsChosenForThem()
        {
            var sim = new StopSim(5);
            Run(sim, Rules.RigSeconds + 0.1f);
            Assert.AreEqual(Phase.Stop, sim.Phase);
            Assert.AreEqual(Rules.Rigs, sim.RiggedCount);
            Assert.AreEqual(Rules.Packages, sim.Driver.Bag);
        }

        [Test]
        public void OldPartsAreCrookedToo()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var sim = new StopSim(seed);
                Run(sim, Rules.RigSeconds + 0.1f);
                Assert.AreEqual(Rules.Decoys, Enumerable.Range(0, Car.Spots.Length).Count(i => sim.Crooked[i] && !sim.Rigged[i]));
            }
        }

        // ---------------------------------------------------------------- hands

        [Test]
        public void EveryRiggedSpotTakesWhatItHolds()
        {
            for (int i = 0; i < Car.Spots.Length; i++)
            {
                var sim = Stopped(i);
                for (int k = 0; k < Car.Spots[i].Holds; k++) Hide(sim, i);
                Assert.AreEqual(Car.Spots[i].Holds, sim.Inside[i], Car.Spots[i].Name);
                Assert.AreEqual(Rules.Packages - Car.Spots[i].Holds, sim.Left);
                Face(sim, Car.Bag); Run(sim, Rules.TakeTime + 0.1f, Hold);
                Face(sim, Car.Spots[i].At); Run(sim, 3f, Hold);
                Assert.AreEqual(Car.Spots[i].Holds, sim.Inside[i], "it's full");
                Assert.IsTrue(sim.Driver.Holding);
            }
        }

        [Test]
        public void ASpotThatWasNotRiggedIsNoUse()
        {
            var sim = Stopped(Car.Glovebox);
            Hide(sim, Car.Burger);
            Assert.AreEqual(0, sim.Hidden);
            Assert.IsTrue(sim.Driver.Holding);
        }

        [Test]
        public void LettingGoHalfwayPutsNothingAway()
        {
            var sim = Stopped(Car.Radio);
            Face(sim, Car.Bag); Run(sim, Rules.TakeTime + 0.1f, Hold);
            Face(sim, Car.Spots[Car.Radio].At); Run(sim, Car.Spots[Car.Radio].Takes * 0.7f, Hold);
            Run(sim, 0.1f); Run(sim, Car.Spots[Car.Radio].Takes * 0.7f, Hold);
            Assert.AreEqual(0, sim.Hidden);
        }

        [Test]
        public void APackageGoesBackIntoTheBagWithAFreshPress()
        {
            var sim = Stopped(Car.Radio);
            Face(sim, Car.Bag); Run(sim, 2f, Hold);
            Assert.IsTrue(sim.Driver.Holding, "holding on doesn't put it back");
            Run(sim, 0.1f); Run(sim, Rules.BackTime + 0.1f, Hold);
            Assert.IsFalse(sim.Driver.Holding);
            Assert.AreEqual(Rules.Packages, sim.Driver.Bag);
        }

        // ---------------------------------------------------------------- the officer's eyes

        [Test]
        public void HoldingItUpAtTheWindowGetsThemCaught()
        {
            var sim = Stopped(Car.Radio);
            sim.Driver.Holding = true; sim.Driver.Bag--;
            Watch(sim, AtWindow, Car.Held);
            Run(sim, Rules.SureTime * 1.6f);
            Assert.AreEqual(Ending.RedHanded, sim.Ending);
            Assert.AreEqual(1, sim.Outcome);
        }

        [Test]
        public void DownInTheLapItTakesFarLonger()
        {
            var sim = Stopped(Car.Radio);
            sim.Driver.Holding = true; sim.Driver.Bag--; sim.Driver.Low = 1f;
            Watch(sim, AtWindow, Car.Lap);
            Run(sim, Rules.SureTime * 2f, new Pad { Crouch = true });
            Assert.AreEqual(0, sim.Outcome);
        }

        [Test]
        public void NobodySeesThroughMetal()
        {
            Assert.IsTrue(Car.Clear(new Vector3(-1.36f, Rules.EyeHigh, 0.28f), Car.Bag), "standing at the window they see the bag");
            Assert.IsTrue(Car.Clear(new Vector3(-1.36f, Rules.EyeHigh, 0.28f), Car.Lap), "and the lap");
            Assert.IsFalse(Car.Clear(new Vector3(-0.3f, Rules.EyeHigh, -6f), Car.Lap), "not from the cruiser");
            Assert.IsFalse(Car.Clear(new Vector3(-1.4f, 0.9f, 0.3f), Car.Lap), "nor through the door");
            Assert.IsFalse(Car.Clear(new Vector3(-1.25f, Rules.EyeHigh, 0.2f), Car.Spots[Car.Dome].At), "the roof hides the dome light");
            Assert.IsTrue(Car.Clear(new Vector3(-1.25f, Rules.EyeLow, 0.2f), Car.Spots[Car.Dome].At + Vector3.down * 0.06f), "until they bend down");
        }

        [Test]
        public void LookingTheOtherWayTheySeeNothing()
        {
            var sim = Stopped(Car.Radio);
            sim.Driver.Holding = true; sim.Driver.Bag--;
            sim.Officer.At = AtWindow; sim.Officer.Yaw = -90f;
            Run(sim, 4f);
            Assert.AreEqual(0f, sim.Sure);
        }

        [Test]
        public void GlimpsesMakeThemSuspicious()
        {
            var sim = Stopped(Car.Radio);
            sim.Driver.Holding = true; sim.Driver.Bag--;
            Watch(sim, AtWindow, Car.Held);
            Run(sim, Rules.SureTime * 0.5f);
            Assert.Greater(sim.Suspicion, Rules.StartSuspicion + 0.05f);
            Assert.IsTrue(Happened(sim, Happening.Spotted));
        }

        [Test]
        public void ASlapOnTheRoofShakesTheDriver()
        {
            var sim = Stopped(Car.Radio);
            Face(sim, Car.Bag); Run(sim, Rules.TakeTime + 0.1f, Hold);
            Face(sim, Car.Spots[Car.Radio].At); Run(sim, 1f, Hold);
            Assert.AreEqual(Job.Stash, sim.Driver.Doing);
            sim.Officer.At = AtWindow;
            sim.Tick(Hold, new Pad { Jump = true }, Dt);
            sim.Tick(Hold, default, Dt);
            Assert.AreEqual(Job.None, sim.Driver.Doing);
            Assert.Greater(sim.Driver.Startled, 0f);
            Assert.IsTrue(Happened(sim, Happening.Fumbled));
            Assert.Greater(sim.Officer.SlapWait, 1f);
        }

        // ---------------------------------------------------------------- the talk

        static StopSim Asked()
        {
            var sim = Stopped(Car.Radio);
            sim.Officer.At = AtWindow;
            sim.Tick(default, Hold, Dt);
            Assert.AreEqual(Step.Answer, sim.Step);
            Run(sim, Rules.AskTime + 0.05f);
            return sim;
        }
        static Pad Say(StopSim sim, bool right)
        {
            int i = Array.FindIndex(sim.Options, o => (o == sim.Story[sim.Topic]) == right);
            return new Pad { Move = i == 0 ? Vector2.left : i == 1 ? Vector2.up : Vector2.right };
        }

        [Test]
        public void TheRightAnswerCostsNothing()
        {
            var sim = Asked();
            Assert.AreEqual(3, sim.Options.Distinct().Count());
            float was = sim.Suspicion;
            sim.Tick(Say(sim, true), default, Dt);
            Assert.IsTrue(Happened(sim, Happening.Right));
            Assert.AreEqual(was, sim.Suspicion);
            Run(sim, Rules.WriteTime + 0.1f);
            Assert.AreEqual(1, sim.Answered);
            Assert.AreEqual(Step.Ask, sim.Step);
        }

        [Test]
        public void AWrongAnswerAndNoAnswerBothCost()
        {
            var sim = Asked();
            sim.Tick(Say(sim, false), default, Dt);
            Assert.AreEqual(Rules.StartSuspicion + Rules.WrongWorth, sim.Suspicion, 0.001f);
            sim = Asked();
            Run(sim, Rules.AnswerTime + 0.1f);
            Assert.AreEqual(Rules.StartSuspicion + Rules.SilentWorth, sim.Suspicion, 0.001f);
        }

        [Test]
        public void StallingWorksOncePerQuestion()
        {
            var sim = Asked();
            float left = sim.AnswerLeft;
            sim.Tick(new Pad { Move = Vector2.down }, default, Dt);
            Assert.Greater(sim.AnswerLeft, left + Rules.StallTime - 0.1f);
            Run(sim, 1f);
            left = sim.AnswerLeft;
            sim.Tick(new Pad { Move = Vector2.down }, default, Dt);
            Assert.Less(sim.AnswerLeft, left);
        }

        [Test]
        public void NobodyAsksThroughTheWrongWindow()
        {
            var sim = Stopped(Car.Radio);
            sim.Officer.At = new Vector2(1.4f, 0.2f);
            Assert.AreEqual(Reach.None, sim.InReach());
        }

        [Test]
        public void TheClockForAnAnswerStopsWhileTheOfficerIsBusy()
        {
            var sim = Asked();
            sim.Start(Nuisance.Radio);
            float left = sim.AnswerLeft;
            Run(sim, 3f);
            Assert.AreEqual(left, sim.AnswerLeft, 0.02f);
        }

        // ---------------------------------------------------------------- what gets in the way

        [Test]
        public void TheRadioTakesTheirEyesUntilTheCodeIsIn()
        {
            var sim = Stopped(Car.Radio);
            sim.Driver.Holding = true; sim.Driver.Bag--;
            Watch(sim, AtWindow, Car.Held);
            sim.Start(Nuisance.Radio);
            Assert.IsTrue(sim.Blind);
            var keys = new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
            Run(sim, 2f);
            Assert.AreEqual(0f, sim.Sure);
            var o = sim.Officer;
            Assert.Greater(Vector3.Angle(StopSim.Way(o.Yaw, o.Pitch), Car.Held - o.Eye), 90f, "they turn their back to the car");
            for (int k = 0; k < Rules.CallLength; k++) { sim.Tick(default, new Pad { Move = keys[sim.Code[sim.CodeAt]] }, Dt); sim.Tick(default, default, Dt); }
            Assert.AreEqual(Nuisance.None, sim.Trouble);
            Assert.IsFalse(sim.Blind);
        }

        [Test]
        public void AWrongKeyStartsTheCodeAgainAndItGivesUpInTheEnd()
        {
            var sim = Stopped(Car.Radio);
            sim.Start(Nuisance.Radio);
            var keys = new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
            sim.Tick(default, new Pad { Move = keys[sim.Code[0]] }, Dt); sim.Tick(default, default, Dt);
            Assert.AreEqual(1, sim.CodeAt);
            sim.Tick(default, new Pad { Move = keys[(sim.Code[1] + 1) % 4] }, Dt);
            Assert.AreEqual(0, sim.CodeAt);
            Run(sim, Rules.CallGivesUp);
            Assert.AreEqual(Nuisance.None, sim.Trouble);
        }

        [Test]
        public void TheTruckIsHeardBeforeItBlinds()
        {
            var sim = Stopped(Car.Radio);
            sim.Start(Nuisance.Truck);
            Run(sim, Rules.HornTime * 0.8f);
            Assert.IsFalse(sim.Blind);
            Run(sim, Rules.HornTime * 0.4f);
            Assert.IsTrue(sim.Blind);
            Run(sim, Rules.BlindTime);
            Assert.AreEqual(Nuisance.None, sim.Trouble);
        }

        [Test]
        public void WithoutTheirHatTheyAskNothing()
        {
            for (int seed = 1; seed < 30; seed++)
            {
                var sim = new StopSim(seed) { DriverReady = true, OfficerReady = true };
                sim.Tick(default, default, Dt);
                sim.Since = Rules.GetOut;
                sim.Officer.At = AtWindow;
                sim.Start(Nuisance.Hat);
                Assert.AreNotEqual(Reach.Ask, sim.InReach());
                Assert.Less((Car.Settle(sim.HatAt) - sim.HatAt).magnitude, 0.01f, "it lies where nobody can get to it");
                sim.Officer.At = sim.HatAt;
                sim.Tick(default, default, Dt);
                Assert.IsTrue(Happened(sim, Happening.HatHop), "it's off again the first time");
                sim.Officer.At = Car.Settle(sim.HatAt);
                sim.Tick(default, Hold, Dt);
                Assert.IsFalse(sim.Officer.HatOff);
                Assert.AreEqual(Nuisance.None, sim.Trouble);
            }
        }

        [Test]
        public void TheSirenIsSwitchedOffAtTheCruiserOrWithTheHeadset()
        {
            var sim = Stopped(Car.Radio);
            sim.Officer.At = AtWindow;
            sim.Start(Nuisance.Siren);
            Run(sim, 2f, default, Hold);
            Assert.AreEqual(Nuisance.Siren, sim.Trouble);
            sim.Officer.At = Car.CruiserDoor;
            Run(sim, Rules.SwitchTime + 0.1f, default, Hold);
            Assert.AreEqual(Nuisance.None, sim.Trouble);
            sim.Tool = Tool.Headset;
            sim.Officer.At = AtWindow;
            sim.Start(Nuisance.Siren);
            Run(sim, Rules.SwitchTime + 0.1f, default, Hold);
            Assert.AreEqual(Nuisance.None, sim.Trouble);
        }

        [Test]
        public void SomethingAlwaysComesUpAndNeverTheSameTwice()
        {
            var sim = Stopped(Car.Radio);
            var seen = new System.Collections.Generic.List<Nuisance>();
            var was = Nuisance.None;
            for (float t = 0f; t < 110f && sim.Outcome == 0; t += Dt)
            {
                sim.Tick(default, default, Dt);
                if (sim.Trouble != was && sim.Trouble != Nuisance.None) seen.Add(sim.Trouble);
                was = sim.Trouble;
                if ((was == Nuisance.Hat || was == Nuisance.Siren) && sim.TroubleFor > 3f) { sim.Tool = Tool.Headset; sim.Officer.At = sim.HatAt; sim.Tick(default, Hold, Dt); if (was == Nuisance.Siren) Run(sim, 1f, default, Hold); }
            }
            Assert.Greater(seen.Count, 4);
            for (int i = 1; i < seen.Count; i++) Assert.AreNotEqual(seen[i - 1], seen[i]);
        }

        [Test]
        public void LookOverThereTurnsTheirHead()
        {
            var sim = Stopped(Car.Radio);
            sim.Driver.Holding = true; sim.Driver.Bag--; sim.Driver.Low = 1f;
            Watch(sim, AtWindow, Car.Held);
            sim.Since += 2f;
            sim.Tick(new Pad { Jump = true, Crouch = true }, default, Dt);
            Assert.IsTrue(sim.Blind);
            Run(sim, 0.4f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(sim.Officer.Yaw, sim.Officer.AwayYaw)), 1f);
            Assert.AreEqual(Rules.LookTheres - 1, sim.Driver.LooksLeft);
            sim.Tick(new Pad { Jump = true }, default, Dt);
            Assert.AreEqual(Rules.LookTheres - 1, sim.Driver.LooksLeft, "not twice at once");
        }

        // ---------------------------------------------------------------- the search, and the end

        static StopSim Searching(params int[] full)
        {
            var sim = Stopped(full);
            foreach (int i in full) sim.Inside[i]++;
            sim.Driver.Bag = 0;
            sim.Open(0f);
            Run(sim, Rules.WindowsDown + 0.05f);
            return sim;
        }

        /// <summary>The officer goes to a spot by themselves and looks into it.</summary>
        static void LookInto(StopSim sim, int spot)
        {
            float side = Car.Spots[spot].At.x > 0.1f ? 1f : -1f, z = Car.Spots[spot].At.z * 0.8f;
            sim.Officer.At = new Vector2(side * 1.21f, z > 0f && z < 0.25f ? z + 0.2f : z);
            sim.Officer.Yaw = side * -90f;
            Run(sim, 0.8f);
            for (int k = 0; k < 4; k++) { Watch(sim, sim.Officer.At, Car.Spots[spot].At); Run(sim, 0.1f); }
            Assert.AreEqual(spot, sim.Officer.Aim, $"{Car.Spots[spot].Name} from {sim.Officer.Eye}");
            Run(sim, 2.2f, default, Hold);
        }

        [Test]
        public void EverySpotCanBeSearched()
        {
            for (int i = 0; i < Car.Spots.Length; i++)
            {
                var sim = Searching(i);
                LookInto(sim, i);
                Assert.AreEqual(Ending.Found, sim.Ending, Car.Spots[i].Name);
            }
        }

        [Test]
        public void OutOfLooksTheDriverGoesFree()
        {
            var sim = Searching(Car.Horn);
            Assert.AreEqual(3, sim.Budget, "two, and one for the crowbar");
            LookInto(sim, Car.Door);
            Assert.AreEqual(1, sim.Budget, "what's built in costs two");
            LookInto(sim, Car.Visor);
            Assert.AreEqual(Ending.NothingFound, sim.Ending);
            Assert.AreEqual(2, sim.Outcome);
        }

        [Test]
        public void MoreSuspicionMoreLooks()
        {
            Assert.AreEqual(2, Rules.BudgetFor(0.1f));
            Assert.AreEqual(3, Rules.BudgetFor(Rules.Wary));
            Assert.AreEqual(4, Rules.BudgetFor(1f));
        }

        [Test]
        public void WhatIsStillInTheBagIsFoundAtOnce()
        {
            var sim = Stopped(Car.Radio);
            sim.Open(0f);
            Run(sim, Rules.WindowsDown + 0.1f);
            Assert.AreEqual(Ending.PlainSight, sim.Ending);
        }

        [Test]
        public void TheDogKnowsWhereMostOfItIs()
        {
            var sim = Searching(Car.Bear, Car.CoolBox, Car.Visor);
            sim.Tool = Tool.Dog;
            sim.Tick(default, new Pad { Reload = true }, Dt);
            Assert.IsTrue(Happened(sim, Happening.Sniff, 2));
            sim = Searching(Car.Radio);
            sim.Tool = Tool.Dog;
            sim.Tick(default, new Pad { Reload = true }, Dt);
            Assert.AreEqual(0, sim.SniffSaid);
        }

        [Test]
        public void AFullSpotMakesTheHeartRaceAndMissedBeatsShow()
        {
            var sim = Searching(Car.Visor);
            sim.Officer.At = new Vector2(3f, -4f);
            Run(sim, 2f);
            float calm = sim.Driver.BeatLasts;
            sim.Officer.At = new Vector2(-1.21f, 0.4f); sim.Officer.Yaw = 90f;
            Run(sim, 1.5f);
            Assert.Less(sim.Driver.BeatLasts, calm - 0.1f);
            Run(sim, 6f);
            Assert.IsTrue(Happened(sim, Happening.Flinch), "nobody kept calm");
        }

        [Test]
        public void KeepingTheBeatKeepsTheirNerve()
        {
            var sim = Searching(Car.Visor);
            sim.Officer.At = new Vector2(3f, -4f);
            bool was = false;
            for (float t = 0f; t < 20f; t += Dt)
            {
                bool now = !was && Mathf.Abs(sim.Driver.Beat - 0.5f) * sim.Driver.BeatLasts < 0.05f;
                sim.Tick(new Pad { Fire = now }, default, Dt);
                was = now || was && Mathf.Abs(sim.Driver.Beat - 0.5f) * sim.Driver.BeatLasts < 0.1f;
            }
            Assert.IsFalse(Happened(sim, Happening.Flinch));
            Assert.Greater(sim.Driver.Nerve, 0.9f);
        }

        [Test]
        public void AShiftThatEndsLetsThemGo()
        {
            var sim = Stopped(Car.Radio);
            for (int i = 0; i < 60 * 130 && sim.Outcome == 0; i++) sim.Tick(default, default, Dt);
            Assert.AreEqual(Ending.ShiftOver, sim.Ending);
            Assert.AreEqual(2, sim.Outcome);
        }

        [Test]
        public void TooMuchSuspicionStartsTheSearchByItself()
        {
            var sim = Stopped(Car.Radio);
            sim.Suspicion = 1f;
            sim.Tick(default, default, Dt);
            Assert.AreEqual(Phase.Search, sim.Phase);
        }

        // ---------------------------------------------------------------- places

        [Test]
        public void ThereIsAWayRoundBothCars()
        {
            var dice = new System.Random(5);
            for (int k = 0; k < 300; k++)
            {
                Vector2 at = Car.Settle(new Vector2(Mathf.Lerp(Car.Low.x, Car.High.x, (float)dice.NextDouble()), Mathf.Lerp(Car.Low.y, Car.High.y, (float)dice.NextDouble())));
                Vector2 to = Car.Settle(new Vector2(Mathf.Lerp(Car.Low.x, Car.High.x, (float)dice.NextDouble()), Mathf.Lerp(Car.Low.y, Car.High.y, (float)dice.NextDouble())));
                Vector2 from = at;
                for (int i = 0; i < 60 * 40 && (to - at).magnitude > 0.1f; i++) { var go = Ways.Next(at, to, out _) - at; at = Car.Settle(at + go.normalized * Mathf.Min(go.magnitude, Rules.WalkSpeed * Dt)); }
                Assert.Less((to - at).magnitude, 0.15f, $"from {from} to {to}, stuck at {at}");
            }
        }

        [Test]
        public void BlenderHasTheSameCar()
        {
            string file = Path.Combine(Directory.GetCurrentDirectory(), "Art", "Cause", "car.json");
            Assert.AreEqual(Layout.Json(), File.ReadAllText(file).Replace("\r\n", "\n"), "Tools / 1v1 Arena / Write Car Layout For Blender, then build the models again");
        }

        [Test, Explicit("Writes Art/Cause/car.json, like the menu item in Unity.")]
        public void WriteTheCarForBlender() => File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), "Art", "Cause", "car.json"), Layout.Json());

        // ---------------------------------------------------------------- the computer players

        static StopSim Bots(int seed, float driver, float officer)
        {
            var sim = new StopSim(seed);
            var a = new DriverBrain(sim, driver, seed * 7 + 1); var b = new OfficerBrain(sim, officer, seed * 13 + 5);
            for (int i = 0; i < 60 * 260 && sim.Outcome == 0; i++) sim.Tick(a.Think(Dt), b.Think(Dt), Dt);
            return sim;
        }

        [Test]
        public void TheComputerPlaysItToTheEndAndNeitherSideAlwaysWins()
        {
            var games = Enumerable.Range(1, 160).Select(i => Bots(i, 0.5f, 0.5f)).ToArray();
            Assert.IsTrue(games.All(g => g.Outcome != 0), "unfinished");
            int driver = games.Count(g => g.Outcome == 2);
            Assert.That(driver, Is.InRange(160 * 30 / 100, 160 * 70 / 100));
            Assert.Greater(games.Average(g => g.Hidden), 3.0);
            Assert.IsTrue(games.Any(g => g.Ending == Ending.RedHanded) && games.Any(g => g.Ending == Ending.Found) && games.Any(g => g.Ending == Ending.NothingFound));
        }

        [Test]
        public void ABetterComputerWinsMore()
        {
            int good = Enumerable.Range(1, 120).Count(i => Bots(i, 1f, 0f).Outcome == 2), bad = Enumerable.Range(1, 120).Count(i => Bots(i, 0f, 1f).Outcome == 2);
            Assert.Greater(good, bad + 20);
        }

        [Test, Explicit("For balancing: prints how the computer players do against each other.")]
        public void Balance()
        {
            foreach (var (d, o) in new[] { (0.5f, 0.5f), (0f, 0f), (1f, 1f), (0f, 1f), (1f, 0f) })
            {
                var games = Enumerable.Range(1, 300).AsParallel().Select(i => Bots(i, d, o)).ToArray();
                Debug.Log($"driver {d} officer {o}: driver wins {games.Count(g => g.Outcome == 2) / 3f:0}%, "
                    + string.Join(", ", games.GroupBy(g => g.Ending).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count() / 3f:0}%"))
                    + $"; {games.Average(g => g.Time):0} s, suspicion {games.Average(g => g.Suspicion):0.00}, hidden {games.Average(g => g.Hidden):0.0}, answered {games.Average(g => g.Answered):0.0}, looked into {games.Average(g => g.Opened.Count(q => q)):0.0}; "
                    + string.Join(", ", games.GroupBy(g => g.Tool).OrderBy(g => g.Key).Select(g => $"{g.Key} {100f * g.Count(q => q.Outcome == 1) / g.Count():0}%")));
            }
        }
    }
}
