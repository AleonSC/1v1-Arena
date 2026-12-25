using System;
using System.IO;
using System.Linq;
using Abduction.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Abduction.Tests
{
    /// <summary>Compiled only once the Test Framework package is installed (Window → Package Manager).</summary>
    public class TakenTests
    {
        const float Dt = 1f / 60f;

        static void Run(TakenSim sim, float seconds, Pad farmer = default, Pad alien = default)
        {
            for (float t = 0f; t < seconds && sim.Outcome == 0; t += Dt) sim.Step(farmer, alien, Dt);
        }

        static bool Happened(TakenSim sim, Happening kind) => sim.Moments.Any(m => m.Kind == kind);

        /// <summary>No cows to get in the way, and the farmer out in the corn.</summary>
        static TakenSim Quiet(int seed = 1)
        {
            var sim = new TakenSim(seed);
            foreach (var c in sim.Cows) c.Gone = true;
            sim.Farmer.At = new Vector2(-30f, -24f);
            return sim;
        }

        /// <summary>The ship is down in the yard and the alien stands somewhere.</summary>
        static TakenSim OnFoot(Vector2 alien, float yaw, Vector2 farmer, float farmerYaw = 0f)
        {
            var sim = Quiet();
            sim.Ship.At = new Vector2(-1f, 11f);
            sim.Ship.State = ShipPhase.Parked; sim.Ship.Landed = 1f;
            sim.Alien.Out = true; sim.Alien.At = alien; sim.Alien.Yaw = yaw;
            sim.Farmer.At = farmer; sim.Farmer.Yaw = farmerYaw;
            return sim;
        }

        [Test]
        public void EverywhereCanBeReached()
        {
            var paths = new Paths();
            paths.Measure(Vector2.zero);
            for (int i = 0; i < Farm.Hideouts.Length; i++)
            {
                var h = Farm.Hideouts[i];
                Assert.Less((Farm.Settle(h.Door, Rules.Radius, null) - h.Door).magnitude, 0.01f, $"{h.What} {i}: something is in front of it");
                Assert.Less((Paths.Point(Paths.At(h.Door)) - h.Door).magnitude, 0.75f, $"{h.What} {i}");
                Assert.Less(paths.To(h.Door), 60f, $"{h.What} {i}");
            }
            foreach (var g in Farm.GunSpots) Assert.Less((Paths.Point(Paths.At(g)) - g).magnitude, Rules.Reach, "shotgun at " + g);
            foreach (var g in Farm.GunSpots) Assert.Less(paths.To(g), 60f, "shotgun at " + g);
            foreach (var r in Farm.Rackets) Assert.Less(paths.To(r), 60f, "racket at " + r);
            foreach (var s in Farm.FarmerStarts) { Assert.Less(paths.To(s), 60f); Assert.Less((Farm.Settle(s, Rules.Radius, null) - s).magnitude, 0.01f, "start at " + s); }
            foreach (var c in Farm.CowStarts) Assert.Less((Farm.Settle(c, 0.62f, null) - c).magnitude, 0.01f, "cow at " + c);
            Assert.Less(Paths.Floor.Count(c => paths.Map[c] >= Paths.Far), 12, "corners nobody can get to");
        }

        [Test]
        public void TheBeamTakesARoofAndThenWhatIsUnderIt()
        {
            var sim = Quiet();
            var hay = Farm.Hideouts[0];
            sim.Ship.At = hay.At;
            int roof = Farm.RoofOver(hay.At);
            Run(sim, Rules.RoofTime + 0.1f, default, new Pad { Fire = true });
            Assert.IsTrue(sim.Ripped[roof]);
            Assert.IsFalse(sim.Gone[0]);
            Run(sim, Rules.HideoutTime + 0.1f, default, new Pad { Fire = true });
            Assert.IsTrue(sim.Gone[0]);
        }

        [Test]
        public void WhoeverHidesInWhatTheBeamTakesFallsOutWithATracker()
        {
            var sim = Quiet();
            int stack = Array.FindIndex(Farm.Hideouts, h => h.What == Cover.Stack);
            sim.Farmer.At = Farm.Hideouts[stack].Door; sim.Farmer.Hidden = stack; sim.Farmer.In = 1f;
            sim.Ship.At = Farm.Hideouts[stack].At;
            Run(sim, Rules.HideoutTime + 0.1f, default, new Pad { Fire = true });
            Assert.AreEqual(-1, sim.Farmer.Hidden);
            Assert.AreEqual(Rules.TrackerTimes, sim.Farmer.Calls);
        }

        [Test]
        public void ARoofKeepsTheBeamOff()
        {
            var sim = Quiet();
            sim.Farmer.At = sim.Ship.At = new Vector2(-13f, 8f);
            Run(sim, Rules.TagTime * 1.4f, default, new Pad { Fire = true });
            Assert.AreEqual(0, sim.Farmer.Calls, "under a roof");
            sim = Quiet();
            sim.Farmer.At = sim.Ship.At = new Vector2(0f, -10f);
            Run(sim, Rules.TagTime * 1.4f, default, new Pad { Fire = true });
            Assert.AreEqual(Rules.TrackerTimes, sim.Farmer.Calls, "in the open");
        }

        [Test]
        public void TheShipLandsByItselfWhenItsBatteryIsEmptyAndAlwaysFindsRoom()
        {
            for (int x = -36; x <= 36; x += 6)
                for (int z = -30; z <= 30; z += 6)
                {
                    var sim = Quiet();
                    sim.Ship.At = new Vector2(x, z); sim.Ship.Battery = 0.01f;
                    Run(sim, Rules.LandTime + 0.3f);
                    Assert.AreEqual(ShipPhase.Parked, sim.Ship.State, $"from {x}, {z}");
                    Assert.Less((Farm.Settle(sim.Ship.At, Rules.ShipWide, null) - sim.Ship.At).magnitude, 0.01f, $"from {x}, {z}");
                    Assert.IsTrue(sim.Alien.Out);
                }
        }

        [Test]
        public void AFullBatteryLastsAboutThreeQuartersOfAMinute()
        {
            var sim = Quiet();
            Run(sim, 200f, default, new Pad { Move = Vector2.up });
            Assert.IsTrue(sim.Alien.Out);
            Assert.That(100f / Rules.FlyDrain, Is.InRange(40f, 60f));
            Assert.That(100f / (Rules.FlyDrain + Rules.BeamDrain), Is.InRange(20f, 35f));
        }

        [Test]
        public void DraggedToTheShipIsTheEnd()
        {
            var sim = OnFoot(new Vector2(-1f, 5f), 0f, new Vector2(-1f, 6f));
            Run(sim, Dt * 1.5f, default, new Pad { Fire = true });
            Assert.IsTrue(sim.Farmer.Held);
            Run(sim, 10f, default, new Pad { Move = Vector2.up });
            Assert.AreEqual(1, sim.Outcome);
        }

        [Test]
        public void HammeringTheButtonGetsLooseAndTakesLongerEachTime()
        {
            int Presses(TakenSim sim)
            {
                int n = 0;
                for (; sim.Farmer.Held && n < 200; n++) { sim.Step(new Pad { Fire = true }, default, Dt); for (int i = 0; i < 7; i++) sim.Step(default, default, Dt); }
                return n;
            }
            var s = OnFoot(new Vector2(0f, -8f), 0f, new Vector2(0f, -7f));
            Run(s, Dt * 1.5f, default, new Pad { Fire = true });
            int first = Presses(s);
            Assert.That(first, Is.InRange((int)Rules.LooseFirst, (int)Rules.LooseFirst + 6));
            Assert.Greater(s.Farmer.Safe, 0f);
            Run(s, Rules.SafeTime + 1f);
            s.Farmer.At = s.Alien.At + Vector2.up; s.Alien.Yaw = 0f;
            Run(s, Dt * 1.5f, default, new Pad { Fire = true });
            Assert.IsTrue(s.Farmer.Held);
            Assert.Greater(Presses(s), first + 3);
        }

        [Test]
        public void SearchingTheRightPlaceFindsThem()
        {
            int box = Array.FindIndex(Farm.Hideouts, h => h.What == Cover.Outhouse);
            var h = Farm.Hideouts[box];
            var sim = OnFoot(h.Door, h.Turn + 180f, h.Door);
            sim.Farmer.Hidden = box; sim.Farmer.In = 1f;
            Run(sim, Rules.SearchTime + 0.1f, default, new Pad { Fire = true });
            Assert.IsTrue(sim.Farmer.Held);
            Assert.IsTrue(Happened(sim, Happening.Found));
        }

        [Test]
        public void HidingWorksUntilItGetsWarm()
        {
            int box = Array.FindIndex(Farm.Hideouts, h => h.What == Cover.Kennel);
            var sim = OnFoot(Farm.Hideouts[box].Door + new Vector2(0f, 6f), 0f, Farm.Hideouts[box].Door);
            sim.Farmer.Hidden = box; sim.Farmer.In = 1f;
            sim.Alien.PulseWait = 0f;
            Run(sim, 1f, default, new Pad { Aim = true });
            Assert.AreEqual(0f, sim.Farmer.Shown, "still cold");
            Run(sim, Rules.WarmTime);
            Run(sim, 0.5f, default, new Pad { Aim = true });
            Assert.Greater(sim.Farmer.Shown, 0f, "warm by now");
        }

        [Test]
        public void TheTorchDazzlesAndTheGunKnocksDown()
        {
            var sim = OnFoot(new Vector2(0f, -4f), 180f, new Vector2(0f, -10f));
            Run(sim, Rules.GlareTime + 0.1f, new Pad { Aim = true });
            Assert.Greater(sim.Alien.Dazzled, 0f);
            sim.Farmer.Shells = Rules.Shells;
            sim.Step(new Pad { Reload = true }, default, Dt);
            Assert.Greater(sim.Alien.Down, 0f);
            Assert.AreEqual(Rules.Shells - 1, sim.Farmer.Shells);
        }

        [Test]
        public void TheWiresStayDoneAndEndInFlight()
        {
            var sim = OnFoot(new Vector2(30f, -28f), 0f, new Vector2(-1f, 9.8f));
            Run(sim, Rules.WireTime * 0.5f, new Pad { Fire = true });
            float half = sim.Ship.Wired;
            Assert.That(half, Is.InRange(0.45f, 0.55f));
            Assert.IsTrue(Happened(sim, Happening.Heard), "the alien hears it from anywhere");
            Run(sim, 2f);
            Assert.AreEqual(half, sim.Ship.Wired);
            Run(sim, Rules.WireTime * 0.6f, new Pad { Fire = true });
            Assert.AreEqual(2, sim.Outcome);
        }

        [Test]
        public void ARacketStartsLateAndCoversFootsteps()
        {
            var at = Farm.Rackets[(int)Racket.Tv] + new Vector2(0f, -1f);
            var sim = OnFoot(new Vector2(8f, -14f), 90f, at);
            Run(sim, Rules.UseTime + 0.1f, new Pad { Fire = true });
            Assert.IsFalse(sim.Loud((int)Racket.Tv));
            Run(sim, Rules.NoiseDelay + 0.1f);
            Assert.IsTrue(sim.Loud((int)Racket.Tv));
            int before = sim.MomentCount;
            Run(sim, 1.5f, new Pad { Move = Vector2.up });
            for (int i = before; i < sim.MomentCount; i++) Assert.AreNotEqual(Happening.Heard, sim.Moments[i % TakenSim.Kept].Kind);
        }

        [Test]
        public void DawnBelongsToTheFarmer()
        {
            var sim = Quiet();
            sim.Clock = 0.5f;
            Run(sim, 1f);
            Assert.AreEqual(3, sim.Outcome);
        }

        [Test]
        public void TheSameSeedPlaysTheSame()
        {
            string Play()
            {
                var sim = new TakenSim(11);
                Brain farmer = new FarmerBrain(sim, 0.6f, 3), alien = new AlienBrain(sim, 0.6f, 4);
                while (sim.Outcome == 0) sim.Step(farmer.Think(Dt), alien.Think(Dt), Dt);
                return $"{sim.Outcome} {sim.Time} {sim.Farmer.At} {sim.Alien.At} {sim.MomentCount}";
            }
            Assert.AreEqual(Play(), Play());
        }

        [Test]
        public void BlenderHasTheSameFarm()
        {
            string file = Path.Combine(Directory.GetCurrentDirectory(), "Art", "Taken", "farm.json");
            if (!File.Exists(file)) Assert.Ignore("no Art folder here");
            Assert.AreEqual(Layout.Json(), File.ReadAllText(file).Replace("\r\n", "\n"), "Tools / 1v1 Arena / Write Farm Layout For Blender, then build the models again");
        }
    }
}
