using System.Linq;
using Cursed.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Cursed.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class CurseTests
    {
        const float Dt = 1f / 60f;

        static void Run(CurseSim sim, float seconds, Pad cursed = default, Pad free = default)
        {
            int holder = sim.Holder;
            for (float t = 0f; t < seconds && sim.Outcome == 0; t += Dt) sim.Step(holder == 0 ? cursed : free, holder == 0 ? free : cursed, Dt);
        }

        /// <summary>The two of them in the foyer, the cursed one looking at the other; it is as far off as it gets.</summary>
        static CurseSim FaceToFace(float gap, int seed = 1)
        {
            var sim = new CurseSim(seed);
            var room = House.Rooms[(int)Place.Foyer];
            sim.Cursed.At = Open(room.Middle);
            sim.Cursed.Yaw = Enumerable.Range(0, 36).Select(i => i * 10f).First(yaw => Paths.Straight(sim.Cursed.At, sim.Cursed.At + CurseSim.Heading(yaw) * (gap + 0.5f)));
            sim.Free.At = sim.Cursed.At + CurseSim.Heading(sim.Cursed.Yaw) * gap;
            sim.It = Paths.Floor.Select(Paths.Point).OrderByDescending(p => (p - sim.Cursed.At).sqrMagnitude).First();
            return sim;
        }

        static Vector2 Open(Vector2 near) => Paths.Floor.Select(Paths.Point).OrderBy(p => (p - near).sqrMagnitude).First();

        [Test]
        public void EveryRoomCanBeReached()
        {
            var paths = new Paths();
            paths.Measure(Open(House.Rooms[(int)Place.Foyer].Middle));
            for (int i = 0; i < House.Rooms.Length; i++) Assert.Less(paths.To(Open(House.Rooms[i].Middle)), 60f, ((Place)i).ToString());
            Assert.Less(Paths.Floor.Count(c => paths.Map[c] >= Paths.Far), 20, "corners nobody can get to");
        }

        [Test]
        public void NobodyStartsNextToAnybody()
        {
            var paths = new Paths();
            for (int seed = 0; seed < 60; seed++)
            {
                var sim = new CurseSim(seed);
                paths.Measure(sim.Cursed.At);
                Assert.Greater(paths.To(sim.Free.At), 8f, "the players, seed " + seed);
                Assert.Greater(paths.To(sim.It), 9f, "it, seed " + seed);
            }
        }

        [Test]
        public void ItAlwaysGetsThere()
        {
            for (int seed = 0; seed < 25; seed++)
            {
                var sim = new CurseSim(seed);
                int holder = sim.Holder;
                Run(sim, 60f);
                Assert.AreEqual(1, sim.Outcome, "seed " + seed);
                Assert.AreEqual(holder, sim.Holder);
            }
        }

        [Test]
        public void ItGivesThemTimeAtTheStart()
        {
            for (int seed = 0; seed < 25; seed++)
            {
                var sim = new CurseSim(seed);
                var from = sim.It;
                Run(sim, Rules.WakeTime - 0.1f);
                Assert.Less((sim.It - from).magnitude, 0.01f, "it waits, seed " + seed);
                Run(sim, 10f);
                Assert.Less(sim.ItSpeed, 2f, "it's slow, seed " + seed);
                Assert.AreEqual(0, sim.Outcome, "seed " + seed);
            }
        }

        [Test]
        public void ALungePassesTheCurseOn()
        {
            var sim = FaceToFace(2f);
            int holder = sim.Holder;
            Run(sim, 0.4f, new Pad { Fire = true });
            Assert.AreEqual(1 - holder, sim.Holder);
            Assert.AreEqual(1, sim.Passes);
            Assert.Greater(sim.Pause, 0f, "it stops for a moment");
        }

        [Test]
        public void ALungeFromTooFarMisses()
        {
            var sim = FaceToFace(5f);
            int holder = sim.Holder;
            Run(sim, 0.5f, new Pad { Fire = true });
            Assert.AreEqual(holder, sim.Holder);
            Assert.Greater(sim.Cursed.Miss, 0f);
        }

        [Test]
        public void ItCannotBeGivenStraightBack()
        {
            var sim = FaceToFace(1.2f);
            Run(sim, 0.1f, new Pad { Fire = true });
            Assert.AreEqual(1, sim.Passes);
            int holder = sim.Holder;
            // They stay within reach, and the one who has it now keeps trying.
            for (float t = 0f; t < Rules.SafeTime + 3f && sim.Passes == 1; t += Dt)
            {
                sim.Cursed.Yaw = CurseSim.Bearing(sim.Free.At - sim.Cursed.At);
                var pad = new Pad { Fire = (int)(t * 10f) % 2 == 0 };
                sim.Step(holder == 0 ? pad : default, holder == 0 ? default : pad, Dt);
                if (sim.Passes > 1) Assert.Greater(t, Rules.SafeTime - 0.1f);
            }
            Assert.AreEqual(2, sim.Passes, "but it can be, after that");
        }

        [Test]
        public void APulseShowsBothOfThemOnceItGetsThere()
        {
            var sim = FaceToFace(5f);
            var g = sim.Free;
            Run(sim, 0.05f, free: new Pad { Pulse = true });
            Assert.Greater(g.Pulse, 0f);
            Assert.AreEqual(0f, CurseSim.Shows(g.Pulse, g.PulseFrom, sim.Cursed.At), "not yet");
            float far = (sim.It - g.At).magnitude;
            Run(sim, far / Rules.PulseSpeed + 0.3f);
            Assert.Greater(CurseSim.Shows(g.Pulse, g.PulseFrom, sim.Cursed.At), 0.9f);
            Assert.Greater(CurseSim.Shows(g.Pulse, g.PulseFrom, sim.It), 0.4f, "it, all the way across the house");
            Run(sim, Rules.PulseTime, free: new Pad { Pulse = true });
            Assert.AreEqual(0f, g.Pulse, "it can't be sent out again straight away");
        }

        [Test]
        public void FreezingStopsItForAMomentAndOnlyUpClose()
        {
            var sim = FaceToFace(5f);
            while (sim.Pause > 0f) sim.Step(default, default, Dt);
            sim.It = sim.Cursed.At + CurseSim.Heading(sim.Cursed.Yaw) * 3f;
            Run(sim, 0.05f, new Pad { Trick = true });
            Assert.Greater(sim.Frozen, 0f);
            var at = sim.It;
            Run(sim, Rules.FreezeTime - 0.1f);
            Assert.AreEqual(0f, (sim.It - at).magnitude, 1e-3f);
            Run(sim, 1f);
            Assert.Greater((sim.It - at).magnitude, 0.1f, "then it walks on");

            sim = FaceToFace(5f);
            while (sim.Pause > 0f) sim.Step(default, default, Dt);
            Assert.Greater((sim.It - sim.Cursed.At).magnitude, Rules.FreezeReach);
            Run(sim, 0.05f, new Pad { Trick = true });
            Assert.AreEqual(0f, sim.Frozen, "too far off");
            Assert.AreEqual(0f, sim.Cursed.TrickWait, "and it isn't used up");
        }

        [Test]
        public void ASprintIsFasterThanTheCursedOneForAMoment()
        {
            var sim = FaceToFace(5f);
            sim.Free.Yaw = CurseSim.Bearing(sim.Cursed.At - sim.Free.At);
            Run(sim, 0.3f, free: new Pad { Move = Vector2.up, Trick = true });
            Assert.Greater(sim.Free.Going.magnitude, Rules.CursedSpeed);
            Assert.AreEqual(0f, sim.Frozen, "only the cursed one can freeze it");
            Run(sim, Rules.SprintTime);
            Assert.AreEqual(0f, sim.Free.Sprint);
            Assert.Greater(sim.Free.TrickWait, 0f);
        }

        [Test]
        public void ADoorHoldsAPlayerUpButNotIt()
        {
            for (int d = 0; d < House.Doors.Length; d++)
            {
                var sim = new CurseSim(3);
                var door = House.Doors[d];
                Vector2 through = door.Across ? Vector2.right : Vector2.up, near = door.At - through * 1.2f, far = door.At + through * 1.2f;
                if (!Paths.Straight(near, far)) continue; // one of them has furniture by it
                sim.Cursed.At = near; sim.Cursed.Yaw = CurseSim.Bearing(through);
                sim.Free.At = far;
                sim.It = Paths.Floor.Select(Paths.Point).OrderByDescending(p => (p - near).sqrMagnitude).First();
                Assert.AreEqual(d, sim.DoorInReach(far), "door " + d);
                Run(sim, 0.2f, free: new Pad { Jump = true });
                Assert.Greater(sim.Shut[d], 0.9f, "door " + d);
                Assert.IsFalse(House.Sees(near, far, sim.Shut));
                Run(sim, 0.3f, new Pad { Move = Vector2.up });
                Assert.Greater(sim.Shut[d], 0.9f, "it holds at first, door " + d);
                Run(sim, 1.5f, new Pad { Move = Vector2.up });
                Assert.Greater(Vector2.Dot(sim.Cursed.At - door.At, through), 0f, "they get through, door " + d);
            }
        }

        [Test]
        public void WhoeverHasItAtMidnightLoses()
        {
            var sim = new CurseSim(5);
            // Kept away from it for two minutes.
            while (sim.Outcome == 0) { sim.Pause = 1f; sim.Step(default, default, Dt); }
            Assert.AreEqual(2, sim.Outcome);
            Assert.AreEqual(Rules.Seconds, sim.Time, 0.1f);
            Assert.Less((sim.It - sim.Cursed.At).magnitude, 1.3f, "it stands before them");
            Assert.IsTrue(House.Sees(sim.It, sim.Cursed.At, sim.Shut));
        }

        [Test]
        public void ABotMatchIsTheSameEveryTimeAndStaysInsideTheHouse()
        {
            float[] ends = new float[2];
            for (int seed = 1; seed <= 6; seed++)
            {
                for (int go = 0; go < 2; go++)
                {
                    var sim = new CurseSim(seed);
                    var brains = new[] { new Brain(sim, 0, 0.5f, seed), new Brain(sim, 1, 0.5f, seed + 9) };
                    while (sim.Outcome == 0)
                    {
                        sim.Step(brains[0].Think(Dt), brains[1].Think(Dt), Dt);
                        foreach (var g in sim.Guests) Assert.GreaterOrEqual(House.RoomAt(g.At), 0, $"seed {seed}, {sim.Time:0.0} s, {g.At}");
                        Assert.IsFalse(float.IsNaN(sim.It.x + sim.It.y));
                    }
                    ends[go] = sim.Time + sim.Passes * 1000f + sim.Holder * 1e6f;
                }
                Assert.AreEqual(ends[0], ends[1], "seed " + seed);
            }
        }
    }
}
