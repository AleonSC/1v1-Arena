using System.IO;
using System.Text;
using FloorIsLava.Sim;
using NUnit.Framework;
using UnityEngine;

namespace FloorIsLava.Tests
{
    public class LavaTests
    {
        const float Dt = 1f / 60f;

        /// <summary>One bot alone in the house. ways: which way to take through each part, or null.</summary>
        static (float time, int burns, string log) Run(int[] ways, float skill, int seed)
        {
            var sim = new LavaSim();
            var brain = new Brain(sim, 0, skill, seed, ways);
            var log = new StringBuilder();
            int burnt = 0;
            while (sim.Outcome == 0)
            {
                var away = sim.Kids[1];
                away.At = new Vector3(4.5f, House.Upper + 0.1f, 0.4f); away.Vel = Vector3.zero; away.Ghost = 9f;
                sim.Step(brain.Think(Dt), default, Dt);
                if (sim.Kids[0].Burns == burnt) continue;
                burnt = sim.Kids[0].Burns;
                log.Append($"  burnt at {sim.Kids[0].At}, {sim.Time:F1} s, on the way to {brain.Going}\n");
            }
            return (sim.Outcome == 1 && sim.Kids[0].Doing == Doing.Safe ? sim.Time : -1f, burnt, log.ToString());
        }

        [Test]
        public void EveryWayThroughTheHouseWorks()
        {
            var wrong = new StringBuilder();
            for (int part = 0; part < Brain.Ways.Length; part++)
                for (int way = 0; way < Brain.Ways[part].Length; way++)
                {
                    var ways = new[] { 1, 1, 0, 0, 2, 0 };
                    ways[part] = way;
                    int burns = 0;
                    for (int seed = 1; seed <= 4; seed++)
                    {
                        var (time, burnt, log) = Run(ways, 1f, seed);
                        burns += burnt;
                        if (time < 0f || seed == 4 && burns > 3) wrong.Append($"part {part}, way {way}: {time:F1} s, {burns} burns\n{log}");
                    }
                }
            Assert.IsEmpty(wrong.ToString());
        }

        [TestCase(0f, 50f, 100f), TestCase(0.5f, 35f, 65f), TestCase(1f, 25f, 45f)]
        public void TheBotGetsToTheCouch(float skill, float least, float most)
        {
            const int runs = 24;
            float all = 0f;
            for (int seed = 1; seed <= runs; seed++)
            {
                var (time, _, log) = Run(null, skill, seed);
                Assert.Greater(time, 0f, $"seed {seed} never got there\n{log}");
                all += time;
            }
            Debug.Log($"skill {skill}: {all / runs:F0} s on average");
            Assert.That(all / runs, Is.InRange(least, most));
        }

        [Test]
        public void TwoBotsRaceFairly()
        {
            int one = 0, two = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                var sim = new LavaSim();
                Brain a = new Brain(sim, 0, 0.7f, seed), b = new Brain(sim, 1, 0.7f, seed + 500);
                while (sim.Outcome == 0)
                {
                    sim.Step(a.Think(Dt), b.Think(Dt), Dt);
                    foreach (var k in sim.Kids) Assert.That(k.At.x + k.At.y + k.At.z, Is.InRange(-100f, 100f), "out of this world");
                }
                if (sim.Outcome == 1) one++; else if (sim.Outcome == 2) two++;
            }
            Assert.That(one, Is.InRange(8, 32), $"{one} to {two}");
        }

        [Test]
        public void NobodyGetsThroughTheWalls()
        {
            var random = new System.Random(3);
            float Any(float a, float b) => a + (b - a) * (float)random.NextDouble();
            for (int go = 0; go < 60; go++)
            {
                var sim = new LavaSim();
                var room = House.Rooms[go % House.Rooms.Length];
                var kid = sim.Kids[0];
                kid.Put(new Vector3(Mathf.Lerp(room.From.x, room.To.x, 0.5f), room.From.y + 2f, Mathf.Lerp(room.From.z, room.To.z, 0.5f)));
                Vector2 way = Vector2.zero;
                for (int i = 0; i < 600; i++)
                {
                    if (i % 40 == 0) way = new Vector2(Any(-1f, 1f), Any(-1f, 1f)).normalized;
                    sim.Step(new Pad { Move = way, Jump = i % 9 == 0, Hold = true, Look = new Vector2(Any(-6f, 6f), 0f) }, default, Dt);
                    bool inside = false;
                    foreach (var r in House.Rooms) inside |= r.Holds(kid.At + Vector3.up * 0.7f);
                    Assert.IsTrue(inside || kid.Doing == Doing.Burn, $"{kid.At} is outside, {kid.Doing}, {i} steps from {room.Name}");
                }
            }
        }

        static LavaSim On(string name, out Kid kid)
        {
            var sim = new LavaSim();
            kid = sim.Kids[0];
            while (sim.Time < 0.1f) sim.Step(default, default, Dt);
            var s = sim.House.Named(name);
            kid.Put(new Vector3(s.At.x, s.Top + 0.02f, s.At.z));
            return sim;
        }

        static void Wait(LavaSim sim, float seconds, Pad pad = default) { for (float t = 0f; t < seconds; t += Dt) { sim.Step(pad, default, Dt); pad.Jump = pad.Act = false; } }

        [Test]
        public void TheCarpetIsSafeUntilItMelts()
        {
            var sim = new LavaSim();
            Wait(sim, Rules.MeltStart - 0.2f);
            Assert.AreEqual(0, sim.Kids[0].Burns);
            Wait(sim, 0.5f);
            Assert.AreEqual(1, sim.Kids[0].Burns);
            Assert.AreEqual(1, sim.Kids[1].Burns);
            Wait(sim, Rules.BurnTime + 0.3f);
            Assert.AreEqual(Doing.Ground, sim.Kids[0].Doing, "back on something safe");
        }

        [Test]
        public void ABurnTakesYouBackToWhereYouStood()
        {
            var sim = On("Pool", out var kid);
            Wait(sim, 0.6f);
            Vector3 stood = kid.At;
            kid.Burn(1f);
            Wait(sim, Rules.BurnTime + 0.1f);
            Assert.Less((kid.At - stood).magnitude, 0.4f);
            Assert.AreEqual("Pool", kid.Ground.Name);
        }

        [Test]
        public void WhatFloatsSinksUnderYou()
        {
            var sim = On("Box2", out var kid);
            Wait(sim, 0.6f);
            Assert.AreEqual(0, kid.Burns);
            Wait(sim, 0.8f);
            Assert.AreEqual(1, kid.Burns);
            Wait(sim, Rules.RiseTime);
            Assert.Greater(sim.House.Named("Box2").Top, House.Upper + 0.3f, "it comes up again");
        }

        [Test]
        public void ACushionInTheLavaIsAStepAndInTheBackAShove()
        {
            var sim = On("Pool", out var kid);
            Kid other = sim.Kids[1];
            var cushion = sim.Cushions[0];
            cushion.State = Cushion.Is.Lying; cushion.At = kid.At;
            Wait(sim, 0.1f);
            Assert.AreEqual(0, kid.Holds);
            kid.Yaw = 0f;
            Wait(sim, 1.3f, new Pad { Act = true });
            Assert.AreEqual(Cushion.Is.Afloat, cushion.State);
            Assert.That(cushion.At.z - kid.At.z, Is.InRange(2.5f, 4.5f));
            kid.Put(cushion.At + Vector3.up * 0.05f);
            Wait(sim, 0.4f);
            Assert.AreEqual(0, kid.Burns, "it carries you for a moment");

            kid.Put(new Vector3(1.6f, 0.9f, -4.4f));
            other.Put(new Vector3(-2f, 0.5f, -4.1f));
            cushion = sim.Cushions[1];
            cushion.State = Cushion.Is.Lying; cushion.At = kid.At;
            Wait(sim, 0.2f);
            kid.Yaw = -90f;
            Wait(sim, 1f, new Pad { Act = true });
            Assert.AreEqual(1, other.Burns, "off the pouf and into the lava");
        }

        [Test]
        public void TheBookcaseFallsWhenYouRunIntoItAndStaysABridge()
        {
            var sim = On("Piano", out var kid);
            var shelf = sim.House.Shelf;
            kid.Yaw = -90f;
            for (int i = 0; i < 40; i++) sim.Step(new Pad { Move = Vector2.up }, default, Dt);
            Wait(sim, 2f);
            Assert.IsTrue(sim.House.Fallen);
            Assert.That(shelf.Top, Is.InRange(0.5f, 0.62f));
            kid.Put(shelf.At + Vector3.up * 0.4f);
            Wait(sim, 0.6f);
            Assert.AreSame(shelf, kid.Ground);
        }

        [Test]
        public void WhenTimeIsUpWhoeverGotFurtherWins()
        {
            var sim = On("Pool", out _);
            sim.Kids[1].Put(sim.House.Named("Desk").At + Vector3.up * 0.5f);
            sim.Clock = 0.3f;
            Wait(sim, 0.5f);
            Assert.AreEqual(1, sim.Outcome);
        }

        [Test]
        public void TheCourseGoesOneWay()
        {
            float along = 0f;
            for (int i = 0; i + 1 < House.Path.Length; i++)
                for (float t = 0f; t < 1f; t += 0.05f)
                {
                    float next = House.Along(Vector3.Lerp(House.Path[i], House.Path[i + 1], t), along, out _);
                    Assert.GreaterOrEqual(next, along - 0.01f);
                    along = next;
                }
            Assert.Greater(along, 60f);
        }

        [Test]
        public void TheBlenderLayoutIsUpToDate()
        {
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Art", "TheFloorIsLava", "layout.json");
            Assert.AreEqual(Layout.Json().Replace("\r", ""), File.ReadAllText(path).Replace("\r", ""), "Tools / 1v1 Arena / Write Lava Layout For Blender, then build the house again (see Art/TheFloorIsLava/README.md)");
        }
    }
}
