using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Robbery.Sim;
using UnityEngine;

namespace Robbery.Tests
{
    /// <summary>Compiled only once the Test Framework package is installed (Window → Package Manager).</summary>
    public class HeistTests
    {
        const float Dt = 1f / 60f;

        /// <summary>Both players do nothing but what they're told for so many seconds.</summary>
        static void Run(HeistSim sim, float seconds, Pad thief = default, Pad guard = default)
        {
            for (float t = 0f; t < seconds; t += Dt) sim.Step(thief, guard, Dt);
        }

        /// <summary>The thief stands at a case that is on show, facing it, and the guard is far away.</summary>
        static HeistSim AtCase(int loot, int seed = 1)
        {
            var sim = new HeistSim(seed);
            sim.OnShow[loot] = true;
            var from = Museum.Cases[loot] + new Vector2(0f, loot == Museum.Star ? 1.35f : 1.1f);
            if (loot != Museum.Star && Mathf.Abs(from.y) > 14.5f) from = Museum.Cases[loot] - new Vector2(0f, 1.1f);
            sim.Thief.At = from;
            sim.Thief.Yaw = HeistSim.Bearing(Museum.Cases[loot] - from);
            sim.Guard.At = new Vector2(19f, 15f) * (Museum.Cases[loot].x > 0f ? -0.9f : 0.9f);
            return sim;
        }

        [Test]
        public void EveryCaseAndEveryWayOutCanBeReached()
        {
            var paths = new Paths();
            paths.Measure(new Vector2(0f, -14.5f));
            for (int i = 0; i < Museum.Cases.Length; i++) Assert.Less(paths.To(Museum.Cases[i]), 60f, Museum.LootNames[i]);
            foreach (var e in Museum.Exits) Assert.Less(paths.To(e.At), 60f, e.Name);
            Assert.Less(Paths.Floor.Count(c => paths.Map[c] >= Paths.Far), 20, "corners nobody can get to");
        }

        [Test]
        public void EveryRoundIsSetUpFairly()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var sim = new HeistSim(seed);
                Assert.AreEqual(2, sim.Usable.Count(u => u), "ways out");
                Assert.AreEqual(Rules.OnShow, sim.OnShow.Count(o => o), "loot on show");
                Assert.IsTrue(sim.OnShow[Museum.Star]);
                Assert.Greater((sim.Thief.At - sim.Guard.At).magnitude, 10f, "they start too close, seed " + seed);
            }
        }

        [Test]
        public void HoldingFireCutsTheGlassAndTakesTheLoot()
        {
            for (int loot = 0; loot < Museum.Cases.Length; loot++)
            {
                var sim = AtCase(loot);
                Assert.AreEqual(loot, sim.CaseInReach(), Museum.LootNames[loot]);
                float needs = loot == Museum.Star ? Rules.StarTime : Rules.CutTime;
                Run(sim, needs * 0.8f, new Pad { Fire = true });
                Assert.IsEmpty(sim.Thief.Carried, "too soon");
                Run(sim, needs * 0.3f, new Pad { Fire = true });
                CollectionAssert.Contains(sim.Thief.Carried, loot);
                Assert.AreEqual(HeistSim.Worth(loot), sim.Thief.Worth);
            }
        }

        [Test]
        public void EnoughLootStartsTheLockdownAndADoorEndsIt()
        {
            var sim = AtCase(Museum.Star);
            sim.Thief.Carried.AddRange(new[] { 0, 1 });
            Run(sim, Rules.StarTime * 1.1f, new Pad { Fire = true });
            Assert.IsTrue(sim.Locked);
            Assert.LessOrEqual(sim.Clock, Rules.EscapeSeconds);

            int way = Array.IndexOf(sim.Usable, true);
            sim.Thief.At = Museum.Exits[way].At + HeistSim.Heading(Museum.Exits[way].In) * 1f;
            Run(sim, Rules.ExitTime * 1.2f, new Pad { Fire = true });
            Assert.AreEqual(1, sim.Outcome, "the thief should be away");
        }

        [Test]
        public void ThePoliceComeWhenTheTimeIsUp()
        {
            var sim = new HeistSim(4);
            sim.Guard.At = new Vector2(-sim.Thief.At.x, -sim.Thief.At.y);
            Run(sim, Rules.StealSeconds + 1f);
            Assert.AreEqual(3, sim.Outcome);
        }

        [Test]
        public void ComputerPlayersAlwaysFinishInsideTheBuilding()
        {
            int away = 0, caught = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                var sim = new HeistSim(seed);
                float skill = seed % 3 / 2f;
                var thief = new ThiefBrain(sim, skill, seed);
                var guard = new GuardBrain(sim, skill, seed + 50);
                while (sim.Outcome == 0 && sim.Time < 300f)
                {
                    sim.Step(thief.Think(Dt), guard.Think(Dt), Dt);
                    foreach (var at in new[] { sim.Thief.At, sim.Guard.At })
                    {
                        Assert.Less(Mathf.Abs(at.x), Museum.East, "through a wall");
                        Assert.Less(Mathf.Abs(at.y), Museum.North, "through a wall");
                    }
                }
                Assert.AreNotEqual(0, sim.Outcome, "seed " + seed + " never ended");
                if (sim.Outcome == 1) away++; else caught++;
            }
            Assert.Greater(away, 0, "the thief never wins");
            Assert.Greater(caught, 0, "the guard never wins");
        }

        [Test]
        public void BlenderBuiltTheMuseumTheRulesPlayIn()
        {
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Art", "Heist", "layout.json");
            string Plain(string s) => s.Replace("\r", "");
            Assert.AreEqual(Plain(Layout.Json()), Plain(File.ReadAllText(path)), "run Tools / 1v1 Arena / Write Heist Layout For Blender, then build the museum again (see Art/Heist/README.md)");
        }
    }
}
