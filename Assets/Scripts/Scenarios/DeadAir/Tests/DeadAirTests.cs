using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Derelict.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Derelict.Tests
{
    /// <summary>Compiled only once the Test Framework package is installed (Window → Package Manager).</summary>
    public class DeadAirTests
    {
        const float Dt = 1f / 60f;

        /// <summary>Both players do nothing but what they're told for so many seconds.</summary>
        static void Run(ShipSim sim, float seconds, Pad runner = default, Pad op = default)
        {
            for (float t = 0f; t < seconds && sim.Outcome == 0; t += Dt) sim.Step(runner, op, Dt);
        }

        static ShipSim At(Vector2 where, float yaw = 0f, int seed = 1)
        {
            var sim = new ShipSim(seed);
            sim.Runner.At = where;
            sim.Runner.Yaw = yaw;
            return sim;
        }

        static int Gap(Room a, Room b) => Array.FindIndex(Ship.AllGaps, g => g.A == (int)a && g.B == (int)b || g.A == (int)b && g.B == (int)a);
        static int Trap(Room r) => Ship.Gaps + (int)r;

        static bool Happened(ShipSim sim, Happening kind) => sim.Moments.Any(m => m.Kind == kind);

        [Test]
        public void EverywhereCanBeReached()
        {
            var paths = new Paths();
            paths.Measure(Vector2.zero);
            foreach (var b in Ship.AllBooths) Assert.Less(paths.To(b.Hatch), 40f, "control room at " + b.Hatch);
            foreach (var g in Ship.AllGaps) Assert.Less(paths.To(g.At), 40f, "opening at " + g.At);
            foreach (var k in Ship.AllLockers) Assert.Less((Paths.Point(Paths.At(k.At)) - k.At).magnitude, Rules.Reach, "locker at " + k.At);
            foreach (var s in Ship.Starts) Assert.Less(paths.To(s), 40f);
            Assert.Less(Paths.Floor.Count(c => paths.Map[c] >= Paths.Far), 12, "corners nobody can get to");
        }

        [Test]
        public void TheOperatorIsNeverNextDoor()
        {
            var seen = new HashSet<int>();
            for (int seed = 0; seed < 80; seed++)
            {
                var sim = new ShipSim(seed);
                seen.Add(sim.Lair);
                Assert.Greater((sim.Runner.At - Ship.AllBooths[sim.Lair].Hatch).magnitude, 9f, "seed " + seed);
            }
            Assert.AreEqual(Ship.Booths, seen.Count, "every control room gets used");
        }

        [Test]
        public void ShutDoorsStopPeopleUntilTheyAreForced()
        {
            int door = Gap(Room.Aft, Room.Cargo);
            var sim = At(Ship.AllGaps[door].At - new Vector2(0f, 1.1f));
            Assert.IsTrue(sim.Throw(door));
            Run(sim, 2f, new Pad { Move = Vector2.up });
            Assert.AreEqual((int)Room.Aft, Ship.RoomAt(sim.Runner.At), "walked through a shut door");
            Assert.AreEqual(door, sim.InReach());
            Run(sim, Rules.DoorTime + 0.8f, new Pad { Fire = true });
            Assert.IsTrue(Happened(sim, Happening.Forced));
            Run(sim, 1f, new Pad { Move = Vector2.up });
            Assert.AreEqual((int)Room.Cargo, Ship.RoomAt(sim.Runner.At));
            Assert.IsFalse(sim.Throw(door), "a forced door stays jammed for a while");
            Run(sim, Rules.JamTime);
            Assert.IsTrue(sim.Throw(door));
        }

        [Test]
        public void DoorsHurtWhoeverStandsInThem()
        {
            int door = Gap(Room.Aft, Room.Cargo);
            var sim = At(Ship.AllGaps[door].At + new Vector2(0f, 0.05f));
            sim.Throw(door);
            Run(sim, 1f);
            Assert.AreEqual(Rules.Health - Rules.CrushHurt, sim.Runner.Health, 0.1f);
            Assert.Greater(Mathf.Abs(sim.Runner.At.y - Ship.AllGaps[door].At.y), Rules.Radius, "and push them out");
        }

        [Test]
        public void VentsAreForCrawling()
        {
            int vent = Gap(Room.Hydro, Room.Shuttle);
            var from = Ship.AllGaps[vent].At - new Vector2(1.6f, 0f);
            var sim = At(from, 90f);
            Run(sim, 1.5f, new Pad { Move = Vector2.up });
            Assert.AreEqual((int)Room.Hydro, Ship.RoomAt(sim.Runner.At), "walked through a vent upright");
            Run(sim, 2f, new Pad { Move = Vector2.up, Crouch = true });
            Assert.AreEqual((int)Room.Shuttle, Ship.RoomAt(sim.Runner.At));
        }

        [Test]
        public void TheRightHatchWinsAndTheWrongOneGivesAClue()
        {
            for (int b = 0; b < Ship.Booths; b++)
            {
                var o = Ship.AllBooths[b];
                var sim = At(o.Hatch - new Vector2(0f, o.Way * 0.9f), o.Way > 0 ? 0f : 180f, 3);
                Run(sim, Rules.HatchTime + 0.2f, new Pad { Fire = true });
                Assert.AreEqual(b == sim.Lair ? 1 : 0, sim.Outcome, "control room " + b);
                Assert.IsTrue(sim.Opened[b]);
                if (b == sim.Lair) continue;
                Assert.AreEqual((Ship.AllBooths[sim.Lair].Middle - o.Middle).magnitude, sim.Signal(b), 5.01f);
                Run(sim, 1f, new Pad { Move = Vector2.up });
                Assert.Greater((sim.Runner.At.y - o.Hatch.y) * o.Way, 0.5f, "the empty room can be walked into");
            }
        }

        [Test]
        public void SteamScaldsTheWholeRoomAndNobodyElse()
        {
            var sim = At(Ship.AllRooms[(int)Room.Medbay].Middle);
            sim.Throw(Trap(Room.Medbay));
            Run(sim, Rules.SteamWarn - 0.1f);
            Assert.AreEqual(Rules.Health, sim.Runner.Health, "there's a moment's warning");
            Run(sim, Rules.SteamTime + 0.5f);
            Assert.AreEqual(Rules.Health - Rules.SteamHurt * Rules.SteamTime, sim.Runner.Health, 2f);
            Assert.IsFalse(sim.Throw(Trap(Room.Medbay)), "the boiler needs a rest");

            sim = At(new Vector2(8f, 0f));
            sim.Throw(Trap(Room.Medbay));
            Run(sim, 4f);
            Assert.AreEqual(Rules.Health, sim.Runner.Health);
        }

        [Test]
        public void AnAirlockThrowsOutWhoeverIsNearIt()
        {
            foreach (var r in new[] { Room.Cargo, Room.Shuttle, Room.Disposal, Room.Eva })
            {
                var trap = Ship.AllRooms[(int)r].Trap;
                var sim = At(trap - new Vector2(0f, Mathf.Sign(trap.y) * 3f));
                sim.Power = 100f;
                sim.Throw(Trap(r));
                Run(sim, Rules.KlaxonTime + 4f);
                Assert.AreEqual(2, sim.Outcome, r.ToString());
            }
        }

        [Test]
        public void MagneticBootsHoldButNotForEver()
        {
            var trap = Ship.AllRooms[(int)Room.Cargo].Trap;
            var sim = At(trap - new Vector2(0f, 3f));
            sim.Power = 100f;
            sim.Throw(Trap(Room.Cargo));
            Run(sim, Rules.KlaxonTime + 2f, new Pad { Hold = true });
            Assert.AreEqual(0, sim.Outcome);
            Assert.Less((sim.Runner.At - (trap - new Vector2(0f, 3f))).magnitude, 0.6f);
            Assert.Less(sim.Runner.Grip, 0.6f);
        }

        [Test]
        public void AirRunsThroughOpenDoorsAndComesBack()
        {
            int door = Gap(Room.Aft, Room.Cargo);
            var open = At(Ship.Starts[0]);
            open.Power = 100f;
            open.Throw(Trap(Room.Cargo));
            Run(open, Rules.KlaxonTime + Rules.BlowTime);
            var shut = At(Ship.Starts[0]);
            shut.Power = 100f;
            shut.Throw(door); shut.Throw(Gap(Room.Cargo, Room.Hydro)); shut.Throw(Gap(Room.Engine, Room.Cargo));
            Run(shut, 1f);
            shut.Power = 100f;
            shut.Throw(Trap(Room.Cargo));
            Run(shut, Rules.KlaxonTime + Rules.BlowTime);
            Assert.Less(shut.Air[(int)Room.Cargo], 0.2f, "a sealed room empties");
            Assert.Greater(open.Air[(int)Room.Cargo], shut.Air[(int)Room.Cargo] + 0.1f, "an open one is topped up from next door");
            Assert.Less(open.Air[(int)Room.Aft], 0.97f, "which costs next door some");
            Assert.Greater(shut.Air[(int)Room.Aft], 0.99f);
            Run(open, 14f);
            Assert.Greater(open.Air[(int)Room.Cargo], 0.95f);
        }

        [Test]
        public void HoldingTooManyDoorsBlowsTheFuse()
        {
            var sim = At(Ship.Starts[0]);
            for (int i = 0; i < Ship.Gaps; i++) { sim.Power = 100f; sim.Throw(i); }
            sim.Power = 10f;
            Run(sim, 3f);
            Assert.Greater(sim.Blackout, 0f);
            Assert.IsFalse(sim.Want.Any(w => w), "every door opens");
            Assert.IsFalse(sim.Throw(0));
            Run(sim, Rules.BlackoutTime);
            Assert.IsTrue(sim.Throw(0));
        }

        [Test]
        public void TheDotIsOldNewsAndCanBeFooled()
        {
            var sim = At(new Vector2(-8f, 0f), 90f);
            Run(sim, 0.1f);
            var dot = sim.DotAt;
            Assert.Less((dot - sim.Runner.At).magnitude, 0.5f, "a sweep right away");
            Run(sim, Rules.SweepSeconds - 0.5f, new Pad { Move = Vector2.up });
            Assert.AreEqual(dot, sim.DotAt);
            Assert.Greater((dot - sim.Runner.At).magnitude, 5f);
            Run(sim, 0.1f, default, new Pad { Reload = true });
            Assert.Less((sim.DotAt - sim.Runner.At).magnitude, 0.5f, "and one on demand");

            Run(sim, 0.1f, new Pad { Reload = true });
            Assert.AreEqual(Rules.Decoys - 1, sim.Runner.Decoys);
            Run(sim, Rules.SweepSeconds + 0.5f, new Pad { Move = Vector2.up });
            Assert.AreEqual(sim.DecoyAt, sim.DotAt);
        }

        [Test]
        public void EverySwitchCanBeHitWithTheCursor()
        {
            for (int i = 0; i < Ship.Devices; i++)
            {
                var p = Scope.Pixel(Ship.DeviceAt(i));
                Assert.AreEqual(i, Scope.Under(p), "device " + i);
                Assert.IsTrue(p.x > 4f && p.x < Scope.Wide - 4f && p.y > 24f && p.y < Scope.High - 24f, "device " + i + " is off the map");
                for (int k = 0; k < i; k++) Assert.Greater((p - Scope.Pixel(Ship.DeviceAt(k))).magnitude, 11f, $"devices {k} and {i} are on top of each other");
            }
            var sim = At(Ship.Starts[0]);
            int door = Gap(Room.Aft, Room.Fore);
            sim.Cursor = Scope.Pixel(Ship.AllGaps[door].At) + new Vector2(4f, 3f);
            Run(sim, 0.1f, default, new Pad { Fire = true });
            Assert.IsTrue(sim.Want[door]);
        }

        [Test]
        public void CablesRunFromTheOperatorToEverySwitch()
        {
            var line = new List<Vector2>();
            for (int b = 0; b < Ship.Booths; b++)
                for (int d = 0; d < Ship.Devices; d++)
                {
                    Ship.Cable(b, d, line);
                    Assert.AreEqual(Ship.AllBooths[b].Middle, line[0]);
                    Assert.Less((line[line.Count - 1] - Ship.DeviceAt(d)).magnitude, 0.01f);
                }
        }

        [Test]
        public void TheIntruderNeverGetsStuckInAWall()
        {
            var luck = new System.Random(5);
            var sim = At(Ship.Starts[1]);
            for (int i = 0; i < 60 * 150 && sim.Outcome == 0; i++)
            {
                if (i % 40 == 0) sim.Power = 100f;
                sim.Runner.Health = 100f;
                var pad = new Pad { Move = Vector2.up, Look = new Vector2((float)luck.NextDouble() * 12f - 5f, 0f), Crouch = i / 90 % 2 == 0 };
                if (i % 20 == 0) sim.Throw(luck.Next(Ship.Gaps));
                sim.Step(pad, default, Dt);
                Assert.IsFalse(float.IsNaN(sim.Runner.At.x));
                Assert.Less((Ship.Settle(sim.Runner.At, 0.2f, sim.Runner.Tall, sim) - sim.Runner.At).magnitude, 0.15f, "in a wall at " + sim.Runner.At);
            }
        }

        [Test]
        public void TheClockSavesTheOperator()
        {
            var sim = At(Ship.Starts[0]);
            Run(sim, Rules.Seconds + 1f);
            Assert.AreEqual(4, sim.Outcome);
        }

        /// <summary>Bot against bot: evenly matched ones share the wins, and a better one wins more. Prints a table to tune Rules by.</summary>
        [TestCase(0f, 0f, 30, 70)]
        [TestCase(0.5f, 0.5f, 25, 70)]
        [TestCase(1f, 0f, 60, 100)]
        [TestCase(0f, 1f, 0, 35)]
        public void BotsAreEvenlyMatched(float hunter, float op, int least, int most)
        {
            const int games = 40;
            var ends = new int[5];
            float seconds = 0f;
            for (int g = 0; g < games; g++)
            {
                var sim = new ShipSim(g + 1);
                Brain a = new BoarderBrain(sim, hunter, g + 100), b = new OperatorBrain(sim, op, g + 200);
                while (sim.Outcome == 0) sim.Step(a.Think(Dt), b.Think(Dt), Dt);
                ends[sim.Outcome]++;
                seconds += sim.Time;
            }
            string table = $"intruder {hunter}, operator {op}: found {ends[1]}, spaced {ends[2]}, killed {ends[3]}, time {ends[4]} of {games}, {seconds / games:0} s each";
            Debug.Log(table);
            Assert.That(ends[1] * 100 / games, Is.InRange(least, most), table);
        }

        [Test]
        public void TheBlenderLayoutIsUpToDate()
        {
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Art", "DeadAir", "layout.json");
            Assert.AreEqual(Layout.Json().Replace("\r", ""), File.ReadAllText(path).Replace("\r", ""), "Tools / 1v1 Arena / Write Dead Air Layout For Blender");
        }
    }
}
