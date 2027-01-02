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

        /// <summary>On the bridge with a piece in each of these spots, and the others in the river. The officer stands at the cruiser looking away, and nothing goes wrong by itself.</summary>
        static StopSim Stopped(params int[] full)
        {
            var sim = new StopSim(3);
            Array.Clear(sim.Loose, 0, sim.Loose.Length);
            foreach (int i in full) sim.Inside[i]++;
            for (sim.Gone = 0; sim.Gone < Rules.Pieces - full.Length; sim.Gone++) sim.Falls[sim.Gone] = -1f;
            sim.DriverReady = sim.OfficerReady = true;
            sim.Tick(default, default, Dt);
            Assert.AreEqual(Phase.Stop, sim.Phase);
            sim.Since = Rules.GetOut;
            sim.WindowsDown = true;
            sim.TroubleIn = 999f;
            sim.Officer.Yaw = 180f;
            return sim;
        }

        /// <summary>The same with one in hand.</summary>
        static StopSim Caught()
        {
            var sim = Stopped(Car.Radio);
            sim.Inside[Car.Radio] = 0; sim.Driver.Holding = true;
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

        static void Take(StopSim sim, int loose) { Face(sim, Car.Loose[loose]); Run(sim, Rules.TakeTime + 0.1f, Hold); Run(sim, 0.05f); }
        static void Put(StopSim sim, int spot) { Face(sim, Car.Spots[spot].At); Run(sim, Car.Spots[spot].Takes + 0.1f, Hold); Run(sim, 0.05f); }
        static void Fetch(StopSim sim, int spot) { Face(sim, Car.Spots[spot].At); Run(sim, Car.Spots[spot].Takes * Rules.OutAgain + 0.1f, Hold); Run(sim, 0.05f); }
        static void Throw(StopSim sim) { Face(sim, Car.FarWindow); Run(sim, Rules.ThrowTime + 0.1f, Hold); Run(sim, 0.05f); }

        // ---------------------------------------------------------------- hands

        [Test]
        public void EverythingThatLiesAboutCanBePickedUp()
        {
            for (int i = 0; i < Rules.Pieces; i++)
            {
                var sim = new StopSim(1);
                Take(sim, i);
                Assert.IsTrue(sim.Driver.Holding, $"piece {i}");
                Assert.IsFalse(sim.Loose[i], $"piece {i}");
                Assert.AreEqual(Rules.Pieces, sim.Left);
            }
        }

        [Test]
        public void EverySpotTakesWhatItHolds()
        {
            for (int i = 0; i < Car.Spots.Length; i++)
            {
                var sim = new StopSim(1);
                for (int k = 0; k < Car.Spots[i].Holds; k++) { Take(sim, k); Put(sim, i); }
                Assert.AreEqual(Car.Spots[i].Holds, sim.Inside[i], Car.Spots[i].Name);
                Assert.AreEqual(Rules.Pieces - Car.Spots[i].Holds, sim.Left);
                Take(sim, Car.Spots[i].Holds); Put(sim, i);
                Assert.AreEqual(Car.Spots[i].Holds, sim.Inside[i], "it's full");
                Assert.IsTrue(sim.Driver.Holding);
            }
        }

        [Test]
        public void EverythingFitsSomewhere() => Assert.Greater(Car.Spots.Sum(s => s.Holds), Rules.Pieces);

        [Test]
        public void WhatWasHiddenComesOutAgainAndGoesOverTheRailing()
        {
            for (int i = 0; i < Car.Spots.Length; i++)
            {
                var sim = Stopped(i);
                Fetch(sim, i);
                Assert.IsTrue(sim.Driver.Holding, Car.Spots[i].Name);
                Assert.AreEqual(0, sim.Hidden);
                Throw(sim);
                Assert.IsFalse(sim.Driver.Holding, Car.Spots[i].Name);
                Assert.AreEqual(1, sim.Falling);
                Assert.AreEqual(0, sim.Outcome, "not before it's in the water");
                Run(sim, Rules.FallTime);
                Assert.AreEqual(Ending.AllGone, sim.Ending);
                Assert.AreEqual(2, sim.Outcome);
            }
        }

        [Test]
        public void TheWindowIsShutUntilTheFirstQuestion()
        {
            var sim = new StopSim(1) { DriverReady = true, OfficerReady = true };
            Run(sim, Rules.GetOut + 0.1f);
            Take(sim, 0); Throw(sim);
            Assert.IsTrue(sim.Driver.Holding);
            Assert.AreEqual(0, sim.Gone);
            sim.Officer.At = AtWindow;
            sim.Tick(default, Hold, Dt); Throw(sim);
            Assert.AreEqual(1, sim.Gone);
        }

        [Test]
        public void LettingGoHalfwayPutsNothingAway()
        {
            var sim = new StopSim(1);
            Take(sim, 0);
            Face(sim, Car.Spots[Car.Radio].At); Run(sim, Car.Spots[Car.Radio].Takes * 0.7f, Hold);
            Run(sim, 0.1f); Run(sim, Car.Spots[Car.Radio].Takes * 0.7f, Hold);
            Assert.AreEqual(0, sim.Hidden);
        }

        [Test]
        public void OnePressIsForOneThing()
        {
            var sim = Stopped(Car.Radio, Car.Radio == 0 ? 1 : 0);
            Face(sim, Car.Spots[Car.Radio].At); Run(sim, 6f, Hold);
            Assert.IsTrue(sim.Driver.Holding, "holding on doesn't put it back");
            Face(sim, Car.FarWindow); Run(sim, 2f, Hold);
            Assert.IsTrue(sim.Driver.Holding, "nor throw it");
            Run(sim, 0.05f); Run(sim, Rules.ThrowTime + 0.1f, Hold);
            Assert.IsFalse(sim.Driver.Holding);
        }

        [Test]
        public void OldLidsAreCrookedToo()
        {
            for (int seed = 0; seed < 20; seed++) Assert.AreEqual(Rules.Decoys, new StopSim(seed).Crooked.Count(c => c));
        }

        [Test]
        public void TheStopBeginsByItself()
        {
            var sim = new StopSim(5);
            Run(sim, Rules.HideSeconds + 0.1f);
            Assert.AreEqual(Phase.Stop, sim.Phase);
            Assert.AreEqual(Rules.Pieces, sim.Left);
        }

        [Test]
        public void ASplashNearbyIsHeardUnlessItIsLoud()
        {
            var sim = Caught();
            sim.Inside[Car.Visor] = 1; sim.Gone--;
            sim.Officer.At = AtWindow;
            Throw(sim); Run(sim, Rules.FallTime);
            Assert.IsTrue(Happened(sim, Happening.Splash, 1));
            float cooled = Rules.SuspicionCools * (Rules.FallTime + Rules.ThrowTime + 0.3f);
            Assert.That(sim.Suspicion, Is.InRange(Rules.StartSuspicion + Rules.SplashWorth - cooled, Rules.StartSuspicion + Rules.SplashWorth));
            sim = Caught();
            sim.Inside[Car.Visor] = 1; sim.Gone--;
            sim.Officer.At = AtWindow;
            sim.Start(Nuisance.Radio);
            Throw(sim); Run(sim, Rules.FallTime);
            Assert.IsTrue(Happened(sim, Happening.Splash, 0));
            Assert.LessOrEqual(sim.Suspicion, Rules.StartSuspicion);
        }

        [Test]
        public void NobodyHearsWhatIsThrownWhileTheyLookElsewhere()
        {
            var sim = Caught();
            sim.Inside[Car.Visor] = 1; sim.Gone--;
            sim.Officer.At = AtWindow;
            sim.Since += 2f;
            Face(sim, Car.FarWindow);
            sim.Tick(new Pad { Jump = true }, default, Dt);
            Throw(sim);
            Assert.AreEqual(1, sim.Falling);
            Run(sim, Rules.FallTime);
            Assert.AreEqual(0f, sim.Officer.LookAway, "they're looking again by the time it lands");
            Assert.IsTrue(Happened(sim, Happening.Splash, 0));
            Assert.IsFalse(Happened(sim, Happening.Splash, 1));
        }

        [Test]
        public void SuspicionCoolsOnlyWhileTheySeeNothing()
        {
            var sim = Stopped(Car.Radio);
            sim.Suspicion = 0.5f;
            Run(sim, 5f);
            Assert.AreEqual(0.5f - 5f * Rules.SuspicionCools, sim.Suspicion, 0.002f);
            sim = Caught(); sim.Driver.Low = 1f;
            sim.Suspicion = 0.5f;
            Watch(sim, AtWindow, Car.Lap);
            Run(sim, 1f, new Pad { Crouch = true });
            Assert.Greater(sim.Suspicion, 0.5f);
        }

        // ---------------------------------------------------------------- the officer's eyes

        [Test]
        public void HoldingItUpAtTheWindowGetsThemCaught()
        {
            var sim = Caught();
            Watch(sim, AtWindow, Car.Held);
            Run(sim, Rules.SureTime * 1.6f);
            Assert.AreEqual(Ending.RedHanded, sim.Ending);
            Assert.AreEqual(1, sim.Outcome);
        }

        [Test]
        public void DownInTheLapItTakesFarLonger()
        {
            var sim = Caught(); sim.Driver.Low = 1f;
            Watch(sim, AtWindow, Car.Lap);
            Run(sim, Rules.SureTime * 2f, new Pad { Crouch = true });
            Assert.AreEqual(0, sim.Outcome);
        }

        [Test]
        public void NobodySeesThroughMetal()
        {
            Assert.IsTrue(Car.Clear(new Vector3(-1.36f, Rules.EyeHigh, 0.28f), Car.Loose[1]), "standing at the window they see the seat");
            Assert.IsTrue(Car.Clear(new Vector3(-1.36f, Rules.EyeHigh, 0.28f), Car.Lap), "and the lap");
            Assert.IsFalse(Car.Clear(new Vector3(-0.3f, Rules.EyeHigh, -6f), Car.Lap), "not from the cruiser");
            Assert.IsFalse(Car.Clear(new Vector3(-1.4f, 0.9f, 0.3f), Car.Lap), "nor through the door");
            Assert.IsFalse(Car.Clear(new Vector3(-1.25f, Rules.EyeHigh, 0.2f), Car.Spots[Car.Dome].At), "the roof hides the dome light");
            Assert.IsTrue(Car.Clear(new Vector3(-1.25f, Rules.EyeLow, 0.2f), Car.Spots[Car.Dome].At + Vector3.down * 0.06f), "until they bend down");
        }

        [Test]
        public void LookingTheOtherWayTheySeeNothing()
        {
            var sim = Caught();
            sim.Officer.At = AtWindow; sim.Officer.Yaw = -90f;
            Run(sim, 4f);
            Assert.AreEqual(0f, sim.Sure);
        }

        [Test]
        public void GlimpsesMakeThemSuspicious()
        {
            var sim = Caught();
            Watch(sim, AtWindow, Car.Held);
            Run(sim, Rules.SureTime * 0.5f);
            Assert.Greater(sim.Suspicion, Rules.StartSuspicion + 0.05f);
            Assert.IsTrue(Happened(sim, Happening.Spotted));
        }

        [Test]
        public void WhatLiesAboutIsSeenToo()
        {
            var sim = Stopped(Car.Radio);
            sim.Inside[Car.Radio] = 0; sim.Loose[1] = true;
            Watch(sim, AtWindow, Car.Loose[1]);
            Run(sim, Rules.SureTime * 3f);
            Assert.AreEqual(Ending.PlainSight, sim.Ending);
        }

        [Test]
        public void ASlapOnTheRoofShakesTheDriver()
        {
            var sim = Caught();
            Face(sim, Car.Spots[Car.Radio].At); Run(sim, 1f, Hold);
            Assert.AreEqual(Job.Stash, sim.Driver.Doing);
            sim.Officer.At = AtWindow;
            sim.Tick(Hold, new Pad { Jump = true }, Dt);
            sim.Tick(Hold, default, Dt);
            Assert.AreEqual(Job.None, sim.Driver.Doing);
            Assert.Greater(sim.Driver.Startled, 0f);
            Assert.IsFalse(sim.Driver.Holding, "it's on the seat");
            Assert.AreEqual(1, sim.Loose.Count(l => l));
            Assert.AreEqual(1, sim.Left);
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
            Assert.LessOrEqual(sim.Suspicion, was);
            Run(sim, Rules.WriteTime + 0.1f);
            Assert.AreEqual(1, sim.Answered);
            Assert.AreEqual(Step.Ask, sim.Step);
        }

        [Test]
        public void ALieGetsTheOfficerALookAndSoDoesSilence()
        {
            var sim = Asked();
            sim.Tick(Say(sim, false), default, Dt);
            Assert.AreEqual(Phase.Look, sim.Phase);
            sim = Asked();
            Run(sim, Rules.AnswerTime + 0.1f);
            Assert.AreEqual(Phase.Look, sim.Phase);
            sim = Asked();
            sim.Tick(Say(sim, true), default, Dt); Run(sim, 0.5f);
            Assert.AreEqual(Phase.Stop, sim.Phase);
        }

        [Test]
        public void ASlapShavesTimeOffAnAnswerButNeverAllOfIt()
        {
            var sim = Asked();
            float left = sim.AnswerLeft;
            sim.Tick(default, new Pad { Jump = true }, Dt);
            Assert.AreEqual(left - Rules.SlapShaves, sim.AnswerLeft, 0.05f);
            sim = Asked();
            sim.AnswerLeft = 2f;
            sim.Tick(default, new Pad { Jump = true }, Dt);
            Assert.AreEqual(Rules.SlapLeaves, sim.AnswerLeft, 0.05f);
            sim.Tick(default, default, Dt); left = sim.AnswerLeft;
            sim.Tick(default, new Pad { Jump = true }, Dt);
            Assert.AreEqual(left, sim.AnswerLeft, 0.05f, "not twice in a row");
        }

        [Test]
        public void AskingAgainMovesEveryAnswerAndEndsTheStalling()
        {
            var sim = Asked();
            var was = (int[])sim.Options.Clone();
            sim.Tick(default, new Pad { Reload = true }, Dt);
            CollectionAssert.AreEquivalent(was, sim.Options);
            for (int i = 0; i < 3; i++) Assert.AreNotEqual(was[i], sim.Options[i]);
            Run(sim, Rules.PressTime + 0.1f);
            float left = sim.AnswerLeft;
            sim.Tick(new Pad { Move = Vector2.down }, default, Dt);
            Assert.Less(sim.AnswerLeft, left);
            Assert.IsFalse(sim.CanPress);
        }

        [Test]
        public void WhenTheFormIsFullTheCarIsTheirs()
        {
            var sim = Asked();
            for (int n = 0; n < Rules.Questions && sim.Outcome == 0; n++)
            {
                sim.Tick(Say(sim, true), default, Dt); Run(sim, Rules.WriteTime + 0.1f);
                if (sim.Step == Step.Papers)
                {
                    Assert.AreEqual(Rules.PapersAfter, sim.Answered);
                    sim.Officer.At = Car.CruiserDoor;
                    Run(sim, Rules.PapersTime + 0.2f, default, Hold); Run(sim, 0.05f);
                    sim.Officer.At = AtWindow;
                }
                sim.Tick(default, Hold, Dt); Run(sim, Rules.AskTime + 0.05f);
            }
            Assert.AreEqual(Ending.Impounded, sim.Ending);
            Assert.AreEqual(1, sim.Outcome);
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
            var sim = Caught();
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
        public void HeadlightsBlind()
        {
            foreach (var what in new[] { Nuisance.Car, Nuisance.Truck })
            {
                var sim = Caught();
                Watch(sim, AtWindow, Car.Held);
                sim.Start(what);
                Run(sim, Rules.CarBlinds - 0.1f);
                Assert.IsTrue(sim.Blind);
                Assert.AreEqual(0f, sim.Sure);
                Run(sim, 0.2f);
                Assert.AreEqual(what == Nuisance.Truck, sim.Blind, "a truck takes longer");
                Assert.IsTrue(Happened(sim, Happening.CarPasses));
            }
        }

        [Test]
        public void ThereAreAlwaysSignsOfWhatIsComing()
        {
            for (int seed = 1; seed < 12; seed++)
            {
                var sim = new StopSim(seed) { DriverReady = true, OfficerReady = true, Tool = Tool.Headset };
                float warned = -1f; var what = Nuisance.None; int seen = 0, read = 0;
                for (float t = 0f; t < 100f && sim.Outcome == 0; t += Dt)
                {
                    sim.Suspicion = 0f;
                    sim.Officer.At = sim.Trouble == Nuisance.Hat ? sim.HatAt : new Vector2(1.4f, 4f); sim.Officer.Yaw = 90f;
                    sim.Tick(default, new Pad { Fire = sim.Trouble == Nuisance.Siren || sim.Trouble == Nuisance.Hat && (int)(t * 10f) % 2 == 0 }, Dt);
                    for (; read < sim.MomentCount; read++)
                    {
                        var m = sim.Moments[read % StopSim.Kept];
                        if (m.Kind == Happening.Warning) { warned = t; what = (Nuisance)Mathf.RoundToInt(m.What); }
                        if (m.Kind != Happening.Trouble) continue;
                        Assert.AreEqual(what, (Nuisance)Mathf.RoundToInt(m.What));
                        Assert.AreEqual(Rules.Warning(what), t - warned, 0.1f, what.ToString());
                        seen++;
                    }
                }
                Assert.Greater(seen, 4);
            }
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
            sim.TroubleIn = Rules.FirstTrouble;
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
            var sim = Caught(); sim.Driver.Low = 1f;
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

        // ---------------------------------------------------------------- a look, and the end

        static StopSim Looking(params int[] full)
        {
            var sim = Stopped(full);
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
            sim.LookFor = Rules.WindowsDown + 0.1f;
            for (int k = 0; k < 4; k++) { Watch(sim, sim.Officer.At, Car.Spots[spot].At); Run(sim, 0.1f); }
            Assert.AreEqual(spot, sim.Officer.Aim, $"{Car.Spots[spot].Name} from {sim.Officer.Eye}");
            Run(sim, Car.Spots[spot].Hard ? Rules.SearchHard + 0.1f : Rules.SearchEasy + 0.1f, default, Hold);
        }

        [Test]
        public void EverySpotCanBeLookedInto()
        {
            for (int i = 0; i < Car.Spots.Length; i++)
            {
                var sim = Looking(i);
                LookInto(sim, i);
                Assert.AreEqual(Ending.Found, sim.Ending, Car.Spots[i].Name);
            }
        }

        [Test]
        public void ALookThatFindsNothingIsSoonOver()
        {
            var sim = Looking(Car.Horn);
            Assert.AreEqual(2, sim.Budget, "with the crowbar");
            LookInto(sim, Car.Door);
            Assert.AreEqual(1, sim.Budget);
            Assert.AreEqual(Phase.Look, sim.Phase);
            LookInto(sim, Car.Visor);
            Run(sim, 1f);
            Assert.AreEqual(Phase.Stop, sim.Phase);
            Assert.AreEqual(0, sim.Outcome);
            Assert.IsTrue(sim.Crooked[Car.Door] && sim.Crooked[Car.Visor], "nobody tidies up after them");
            sim = Looking(Car.Horn);
            Run(sim, Rules.LookSeconds);
            Assert.AreEqual(Phase.Stop, sim.Phase, "it doesn't take forever either");
        }

        [Test]
        public void WhatStillLiesAboutIsFoundAtOnce()
        {
            var sim = Stopped(Car.Radio);
            sim.Inside[Car.Radio] = 0; sim.Loose[4] = true;
            sim.Open(0f);
            Run(sim, Rules.WindowsDown + 0.1f);
            Assert.AreEqual(Ending.PlainSight, sim.Ending);
        }

        [Test]
        public void ThereIsJustTimeToThrowTheLastOne()
        {
            var sim = Caught();
            Face(sim, Car.FarWindow);
            sim.Open(0f);
            Run(sim, Rules.WindowsDown, Hold);
            Assert.IsFalse(sim.Driver.Holding);
            Run(sim, Rules.FallTime);
            Assert.AreEqual(Ending.AllGone, sim.Ending);
        }

        [Test]
        public void TheDogKnowsWhereMostOfItIs()
        {
            StopSim Dog(params int[] full) { var s = Stopped(full); s.Tool = Tool.Dog; s.Open(0f); Run(s, Rules.WindowsDown + 0.05f); return s; }
            Assert.IsTrue(Happened(Dog(Car.Bear, Car.CoolBox, Car.Visor), Happening.Sniff, 2));
            Assert.AreEqual(0, Dog(Car.Radio).SniffSaid);
            Assert.AreEqual(1, Dog(Car.Radio).Budget);
        }

        [Test]
        public void AFullSpotMakesTheHeartRaceAndMissedBeatsShow()
        {
            var sim = Looking(Car.Visor);
            sim.Officer.At = new Vector2(2.2f, -4f);
            Run(sim, 2f);
            float calm = sim.Driver.BeatLasts;
            sim.LookFor = Rules.WindowsDown + 0.1f;
            sim.Officer.At = new Vector2(-1.21f, 0.4f); sim.Officer.Yaw = 90f;
            Run(sim, 1.5f);
            Assert.Less(sim.Driver.BeatLasts, calm - 0.1f);
            Run(sim, 6f);
            Assert.IsTrue(Happened(sim, Happening.Flinch), "nobody kept calm");
        }

        [Test]
        public void KeepingTheBeatKeepsTheirNerve()
        {
            var sim = Looking(Car.Visor);
            sim.Officer.At = new Vector2(2.2f, -4f);
            bool was = false;
            for (float t = 0f; t < 20f; t += Dt)
            {
                bool now = !was && Mathf.Abs(sim.Driver.Beat - 0.5f) * sim.Driver.BeatLasts < 0.05f;
                sim.LookFor = Rules.WindowsDown + 0.1f;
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
            for (int i = 0; i < 60 * (Rules.StopSeconds + 5) && sim.Outcome == 0; i++) sim.Tick(default, default, Dt);
            Assert.AreEqual(Ending.ShiftOver, sim.Ending);
            Assert.AreEqual(2, sim.Outcome);
        }

        [Test]
        public void TooMuchSuspicionGetsThemALookToo()
        {
            var sim = Stopped(Car.Radio);
            sim.Suspicion = 1f;
            sim.Tick(default, default, Dt);
            Assert.AreEqual(Phase.Look, sim.Phase);
            Run(sim, Rules.LookSeconds + 0.1f);
            Assert.LessOrEqual(sim.Suspicion, Rules.AfterLook, "and then they have it out of their system");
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
            string file = Path.Combine(Directory.GetCurrentDirectory(), "Art", "ProbableCause", "car.json");
            Assert.AreEqual(Layout.Json(), File.ReadAllText(file).Replace("\r\n", "\n"), "Tools / 1v1 Arena / Write Car Layout For Blender, then build the models again");
        }

        [Test, Explicit("Writes Art/ProbableCause/car.json, like the menu item in Unity.")]
        public void WriteTheCarForBlender() => File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), "Art", "ProbableCause", "car.json"), Layout.Json());

        // ---------------------------------------------------------------- the computer players

        /// <summary>One whole game. count: how often everything happened, and last of all how many pieces still lay about when they were pulled over.</summary>
        static StopSim Bots(int seed, float driver, float officer, int[] count = null)
        {
            var sim = new StopSim(seed);
            var a = new DriverBrain(sim, driver, seed * 7 + 1); var b = new OfficerBrain(sim, officer, seed * 13 + 5);
            for (int i = 0; i < 60 * 400 && sim.Outcome == 0; i++)
            {
                int read = sim.MomentCount;
                sim.Tick(a.Think(Dt), b.Think(Dt), Dt);
                for (; count != null && read < sim.MomentCount; read++)
                {
                    var kind = sim.Moments[read % StopSim.Kept].Kind;
                    count[(int)kind]++;
                    if (kind == Happening.PulledOver) count[63] = sim.Left;
                }
            }
            return sim;
        }

        [Test]
        public void TheComputerPlaysItToTheEndAndNeitherSideAlwaysWins()
        {
            var games = Enumerable.Range(1, 160).Select(i => Bots(i, 0.5f, 0.5f)).ToArray();
            Assert.IsTrue(games.All(g => g.Outcome != 0), "unfinished");
            int driver = games.Count(g => g.Outcome == 2);
            Assert.That(driver, Is.InRange(160 * 30 / 100, 160 * 70 / 100));
            // Being caught with it in hand is rare, and takes an officer who looks closely.
            var all = games.Concat(Enumerable.Range(1, 120).Select(i => Bots(i, 1f, 1f))).ToArray();
            foreach (var how in new[] { Ending.RedHanded, Ending.Found, Ending.Impounded, Ending.AllGone }) Assert.IsTrue(all.Any(g => g.Ending == how), how.ToString());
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
                var games = Enumerable.Range(1, 300).AsParallel().Select(i => { var c = new int[64]; return (g: Bots(i, d, o, c), c); }).ToArray();
                float Each(Happening kind) => (float)games.Average(q => q.c[(int)kind]);
                Debug.Log($"driver {d} officer {o}: driver wins {games.Count(q => q.g.Outcome == 2) / 3f:0}%, "
                    + string.Join(", ", games.GroupBy(q => q.g.Ending).OrderBy(q => q.Key).Select(q => $"{q.Key} {q.Count() / 3f:0}%"))
                    + $"; {games.Average(q => q.g.Time) - Rules.HideSeconds:0} s, loose when pulled over {games.Average(q => q.c[63]):0.0}, thrown {Each(Happening.Thrown):0.0}, answered {games.Average(q => q.g.Answered):0.0}, "
                    + $"looks {Each(Happening.LookBegins):0.0}, lies {Each(Happening.Wrong) + Each(Happening.Silent):0.0}, stalls {Each(Happening.Stalled):0.0}, slaps {Each(Happening.Slap):0.0}, again {Each(Happening.Pressed):0.0}, troubles {Each(Happening.Trouble):0.0}; officer "
                    + string.Join(", ", games.GroupBy(q => q.g.Tool).OrderBy(q => q.Key).Select(q => $"{q.Key} {100f * q.Count(r => r.g.Outcome == 1) / q.Count():0}%")));
            }
        }
    }
}
