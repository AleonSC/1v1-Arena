using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Dump.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Dump.Tests
{
    /// <summary>The rules of Dumpster Dive, without a scene. See README "Tests".</summary>
    public class DumpTests
    {
        const float Dt = 1f / 60f;
        static readonly string Home = Path.GetFullPath(Path.Combine(Here(), "../../../../Resources/DumpsterDive"));
        static string Here([CallerFilePath] string file = "") => Path.GetDirectoryName(file);

        static Pit pit;
        static Piles piles;
        static Pit ThePit => pit ??= new Pit(File.ReadAllBytes(Path.Combine(Home, "Ground.bytes")));
        static Piles ThePiles => piles ??= new Piles(File.ReadAllBytes(Path.Combine(Home, "Piles.bytes")));

        /// <summary>
        /// Drops every loose heap and writes down how it settles, which takes half a minute. Run it by hand after changing the
        /// pit (Art/DumpsterDive/pit.py), the heaps (Pit.Drifts) or the shapes of the rubbish (Junk).
        /// </summary>
        [Test, Explicit]
        public void BakeThePiles() => File.WriteAllBytes(Path.Combine(Home, "Piles.bytes"), Baker.Bake(ThePit, 1).Save());

        static DumpSim Round(int seed = 5) => new DumpSim(ThePit, ThePiles, seed);

        /// <summary>Both on the clear floor in front of the incinerator, `gap` apart, the first looking at the second.</summary>
        static DumpSim Duel(float gap)
        {
            var sim = Round();
            for (int i = 0; i < sim.Heap.Count; i++) if (Geo.FlatGap(sim.Heap.Things[i].At, new Vector3(0f, 0f, 12f)) < 5f && i >= Rules.Bananas) sim.Heap.Remove(i);
            for (int i = 0; i < 2; i++)
            {
                var d = sim.Divers[i];
                d.Tossed = false; d.Grounded = true; d.Going = Vector3.zero; d.Pitch = 0f;
                d.At = new Vector3((i == 0 ? -0.5f : 0.5f) * gap, 0f, 11.9f);
                d.At.y = sim.Pit.Ground(d.At);
                d.Yaw = i == 0 ? 90f : -90f;
            }
            return sim;
        }

        static void Run(DumpSim sim, float seconds, Pad a = default, Pad b = default) { for (int n = Mathf.RoundToInt(seconds * 60f); n > 0; n--) sim.Step(a, b, Dt); }
        static void Look(Diver d, Vector3 at) { d.Yaw = Geo.YawOf(at - d.Eye); d.Pitch = Geo.PitchOf(at - d.Eye); }
        static void LookLimb(DumpSim sim, int who, Limb limb, float along = 0.6f)
        {
            sim.Divers[1 - who].Stick(limb, sim.Divers[who].At, out var a, out var b);
            Look(sim.Divers[who], Vector3.Lerp(a, b, along));
        }
        static bool Told(DumpSim sim, Happening what) => sim.Moments.Take(Mathf.Min(sim.MomentCount, DumpSim.Kept)).Any(m => m.Kind == what);
        static readonly Pad Grab = new Pad { Grab = true }, Hit = new Pad { Hit = true }, Both = new Pad { Grab = true, Hit = true };

        /// <summary>Puts something into a hand, the way a grab does.</summary>
        static void Give(DumpSim sim, int who, int thing)
        {
            var d = sim.Divers[who];
            var t = sim.Heap.Things[thing];
            t.Hand = who; t.At = d.HoldSpot(Junk.Of(t.Kind)); t.Awake = true;
            sim.Heap.Things[thing] = t;
            sim.Heap.Settle(thing);
            d.Item = thing; d.ItemGrip = 1f;
        }
        static int Find(DumpSim sim, Kind kind) { for (int i = 0; i < sim.Heap.Count; i++) if (sim.Heap.Things[i].Kind == kind && !sim.Heap.Things[i].Gone && sim.Heap.Things[i].Hand < 0) return i; return -1; }

        // ---------------------------------------------------------------- the pit

        [Test]
        public void FiveBananasAreBuriedAndEverybodyGetsTheSamePit()
        {
            for (int seed = 1; seed < 40; seed++)
            {
                var a = ThePiles.Deal(seed);
                Assert.AreEqual(Rules.Bananas, a.Count(t => t.Kind == Kind.Banana));
                for (int i = 0; i < Rules.Bananas; i++) Assert.AreEqual(Kind.Banana, a[i].Kind);
                var b = ThePiles.Deal(seed);
                for (int i = 0; i < a.Count; i += 7) Assert.AreEqual(a[i].At, b[i].At);
                // Two on either side of the middle, and one in between.
                Assert.AreEqual(2, a.Take(Rules.Bananas).Count(t => t.At.x < -2.6f));
                Assert.AreEqual(2, a.Take(Rules.Bananas).Count(t => t.At.x > 2.6f));
            }
        }

        [Test]
        public void MostBananasCannotBeSeenFromAbove()
        {
            int covered = 0, all = 0;
            for (int seed = 1; seed < 30; seed++)
            {
                var sim = Round(seed);
                for (int i = 0; i < Rules.Bananas; i++) { all++; if (sim.Heap.Top(sim.Heap.Things[i].At, 0.03f, 99f) > sim.Heap.Things[i].At.y + 0.15f) covered++; }
            }
            Assert.Greater(covered, all * 0.9f);
        }

        [Test]
        public void TheRubbishLiesStillUntilItIsTouched()
        {
            var sim = Round();
            for (int i = 0; i < 240; i++) sim.Heap.Step(Dt);
            Assert.AreEqual(0, sim.Heap.AwakeCount);
            for (int i = 0; i < sim.Heap.Count; i++) sim.Heap.Wake(i);
            var was = sim.Heap.Things.Select(t => t.At).ToArray();
            for (int i = 0; i < 240; i++) sim.Heap.Step(Dt);
            Assert.Less(sim.Heap.AwakeCount, sim.Heap.Count / 10);
            Assert.Less(Enumerable.Range(0, was.Length).Average(i => (sim.Heap.Things[i].At - was[i]).magnitude), 0.06f);
        }

        [Test]
        public void BothAreThrownInAndLandInTheRubbish()
        {
            var sim = Round();
            Assert.IsTrue(sim.Divers[0].Tossed && sim.Divers[1].Tossed);
            Run(sim, 2.5f);
            for (int i = 0; i < 2; i++)
            {
                Assert.IsFalse(sim.Divers[i].Tossed);
                Assert.Less(Geo.FlatGap(sim.Divers[i].At, Pit.Landing(i)), 1.5f);
                Assert.Greater(Pit.Inside(sim.Divers[i].At.x, sim.Divers[i].At.z, out _), 0f);
            }
        }

        [Test]
        public void WadingPushesRubbishAsideAndSlowsDown()
        {
            var sim = Duel(4f);
            var d = sim.Divers[0];
            var heap = Pit.Drifts[1];
            float Speed(Vector3 from, float yaw)
            {
                d.At = from; d.At.y = sim.Pit.Ground(from); d.Yaw = yaw; d.Going = Vector3.zero;
                Run(sim, 0.9f, new Pad { Move = Vector2.up });
                return Geo.FlatGap(from, d.At);
            }
            float free = Speed(new Vector3(-2.5f, 0f, 12f), 90f), deep = Speed(new Vector3(heap.X - 1.7f, 0f, heap.Z), 90f);
            Assert.Less(deep, free * 0.85f);
            Assert.Greater(sim.Heap.Things.Count(t => t.Moved), 8);
        }

        // ---------------------------------------------------------------- picking up and throwing

        [Test]
        public void HoldingTheButtonHoldsAndLettingGoDrops()
        {
            var sim = Duel(6f);
            var d = sim.Divers[0];
            int can = Find(sim, Kind.Can);
            sim.Heap.Things[can].At = d.At + new Vector3(0.9f, 0.1f, 0f);
            sim.Heap.Settle(can);
            Look(d, sim.Heap.Things[can].At);
            Assert.AreEqual(can, sim.Pick(0, out _));
            Run(sim, 0.5f, Grab);
            Assert.AreEqual(can, d.Item);
            Run(sim, 2f, Grab);
            Assert.AreEqual(can, d.Item);
            Run(sim, 0.1f);
            Assert.AreEqual(-1, d.Item);
        }

        [Test]
        public void AThrowGoesWhereTheLineShowsAndFartherTheLongerItIsHeld()
        {
            float Far(float hold, out float missed)
            {
                var sim = Duel(6f);
                var d = sim.Divers[0];
                d.Yaw = 180f; d.Pitch = 8f;
                int i = Find(sim, Kind.Can);
                Give(sim, 0, i);
                Run(sim, 0.3f, Grab);
                Run(sim, hold, Both);
                var line = new Vector3[90];
                int n = DumpSim.Arc(sim.Pit, d.ThrowFrom(Junk.Of(Kind.Can)), d.ThrowSpeed(Junk.Of(Kind.Can)), 0.05f, null, d.At, line, out _);
                sim.Step(Grab, default, Dt);
                Assert.AreEqual(-1, d.Item);
                missed = 9f;
                for (int k = 0; k < 60; k++) { sim.Step(default, default, Dt); missed = Mathf.Min(missed, (sim.Heap.Things[i].At - line[Mathf.Min(8, n - 1)]).magnitude); }
                return Geo.FlatGap(line[0], line[n - 1]);
            }
            float tap = Far(0.05f, out float off), full = Far(0.7f, out float offToo);
            Assert.Greater(full, tap * 1.45f);
            Assert.Less(off, 0.35f);
            Assert.Less(offToo, 0.35f);
        }

        [Test]
        public void ATellyInTheFaceKnocksThemOver()
        {
            var sim = Duel(1.9f);
            Give(sim, 0, Find(sim, Kind.Tv));
            Look(sim.Divers[0], sim.Divers[1].At + Vector3.up * 1.85f);
            Run(sim, 0.8f, Both);
            Run(sim, 0.8f);
            Assert.IsTrue(Told(sim, Happening.Struck));
            Assert.IsTrue(Told(sim, Happening.Floored));
        }

        [Test]
        public void ACanOnlyCostsALittleBalance()
        {
            var sim = Duel(3f);
            Give(sim, 0, Find(sim, Kind.Can));
            Look(sim.Divers[0], sim.Divers[1].At + Vector3.up * 1.15f);
            Run(sim, 0.8f, Both);
            Run(sim, 0.6f);
            Assert.IsTrue(Told(sim, Happening.Struck));
            Assert.Less(sim.Divers[1].Balance, 1f);
            Assert.Greater(sim.Divers[1].Balance, 0.6f);
        }

        // ---------------------------------------------------------------- hands on each other

        [Test]
        public void GrabbingSomebodySlowsThemDown()
        {
            float Gone(bool held)
            {
                var sim = Duel(1.2f);
                Run(sim, 0.1f, held ? Grab : default);
                Assert.AreEqual(held, sim.Divers[0].Holding);
                var from = sim.Divers[1].At;
                Run(sim, 0.8f, held ? Grab : default, new Pad { Move = Vector2.down });
                return Geo.FlatGap(from, sim.Divers[1].At);
            }
            Assert.Less(Gone(true), Gone(false) * 0.6f);
        }

        [Test]
        public void PunchingTheArmMakesThemDropIt()
        {
            var sim = Duel(1.1f);
            int banana = 0;
            Give(sim, 1, banana);
            for (int n = 0; n < 2; n++)
            {
                Assert.AreEqual(banana, sim.Divers[1].Item);
                LookLimb(sim, 0, Limb.RightArm);
                sim.Step(Hit, Grab, Dt);
                Run(sim, 0.45f, default, Grab);
            }
            Assert.AreEqual(-1, sim.Divers[1].Item);
            Assert.IsTrue(Told(sim, Happening.KnockedLoose));
        }

        [Test]
        public void PunchingALegMakesThemStumble()
        {
            var sim = Duel(1.1f);
            LookLimb(sim, 0, Limb.LeftLeg);
            Assert.AreEqual(Limb.LeftLeg, sim.Aim(0, Rules.PunchReach, out _));
            sim.Step(Hit, default, Dt);
            Assert.Greater(sim.Divers[1].Stumble, 0.5f);
        }

        [Test]
        public void AFewPunchesAtTheArmBreakAHoldWithoutDroppingTheBanana()
        {
            var sim = Duel(1.2f);
            Give(sim, 1, 0);
            Run(sim, 0.1f, Grab, Grab);
            Assert.IsTrue(sim.Divers[0].Holding);
            int punches = 0;
            while (sim.Divers[0].Holding && punches < 6)
            {
                LookLimb(sim, 1, Limb.RightArm, 0.5f);
                sim.Step(Grab, Both, Dt);
                punches++;
                Run(sim, 0.4f, Grab, Grab);
            }
            Assert.That(punches, Is.InRange(2, 4));
            Assert.AreEqual(0, sim.Divers[1].Item);
        }

        [Test]
        public void TheOneWhoIsHeldCanGrabAndPunchBack()
        {
            var sim = Duel(1.2f);
            Run(sim, 0.1f, Grab);
            Run(sim, 0.1f, Grab, Grab);
            Assert.IsTrue(sim.Divers[0].Holding && sim.Divers[1].Holding);
            LookLimb(sim, 1, Limb.Head);
            sim.Step(Grab, Both, Dt);
            Assert.Less(sim.Divers[0].Balance, 1f);
        }

        [Test]
        public void StrugglingWearsAHoldDown()
        {
            float Lasts(Pad b)
            {
                var sim = Duel(1.2f);
                float t = 0f;
                Run(sim, 0.1f, Grab);
                while (sim.Divers[0].Holding && t < 20f) { sim.Step(Grab, b, Dt); t += Dt; }
                return t;
            }
            Assert.Less(Lasts(new Pad { Move = Vector2.right }), Lasts(default) * 0.85f);
        }

        // ---------------------------------------------------------------- the incinerator

        static void ToButton(DumpSim sim, int who)
        {
            var d = sim.Divers[who];
            d.At = Pit.AtButton; d.At.y = sim.Pit.Ground(d.At); d.Going = Vector3.zero;
            Look(d, Pit.Button);
        }

        [Test]
        public void ABananaCountsOnceTheButtonIsPressed()
        {
            var sim = Duel(4f);
            ToButton(sim, 0);
            sim.Step(Hit, default, Dt);
            Run(sim, 2f);
            Assert.AreEqual(0, sim.Divers[0].Score);
            // Having it there isn't enough.
            Give(sim, 0, 0);
            sim.Divers[0].Yaw = 180f;
            Run(sim, 1f, Grab);
            ToButton(sim, 0);
            Run(sim, 1f, Grab);
            Assert.AreEqual(0, sim.Divers[0].Score);
            sim.Step(Both, default, Dt);
            Run(sim, 2f, Grab);
            Assert.AreEqual(1, sim.Divers[0].Score);
            Assert.AreEqual(0, sim.BurntBy[0]);
            Assert.AreEqual(Kind.Peel, sim.Heap.Things[0].Kind);
        }

        [Test]
        public void WhoeverPressesGetsWhatLiesInTheTray()
        {
            var sim = Duel(4f);
            sim.Heap.Things[1].At = Pit.Tray + Vector3.up * 0.15f;
            sim.Heap.Settle(1); sim.Heap.Wake(1);
            Run(sim, 1f);
            Assert.IsTrue(Pit.InTray(sim.Heap.Things[1].At));
            ToButton(sim, 1);
            sim.Step(default, Hit, Dt);
            Run(sim, 2f);
            Assert.AreEqual(1, sim.Divers[1].Score);
        }

        [Test]
        public void ThreeBananasWin()
        {
            var sim = Duel(4f);
            for (int n = 0; n < 3; n++)
            {
                Assert.AreEqual(0, sim.Outcome);
                ToButton(sim, 0);
                Give(sim, 0, n);
                sim.Step(Both, default, Dt);
                Run(sim, 2f, Grab);
            }
            Assert.AreEqual(1, sim.Outcome);
        }

        [Test]
        public void WhenTimeIsUpMostBananasWin()
        {
            var sim = Duel(4f);
            sim.Divers[1].Score = 1; sim.Clock = 0.01f;
            Run(sim, 0.1f);
            Assert.AreEqual(2, sim.Outcome);
            sim = Duel(4f);
            sim.Clock = 0.01f;
            Run(sim, 0.1f);
            Assert.AreEqual(3, sim.Outcome);
        }

        [Test]
        public void RunningOverAPeelIsAMistake()
        {
            var sim = Duel(6f);
            sim.Heap.Things[0].Kind = Kind.Peel;
            sim.Heap.Things[0].At = sim.Divers[0].At + new Vector3(2f, 0.05f, 0f);
            sim.Heap.Settle(0);
            Run(sim, 0.8f, new Pad { Move = Vector2.up, Run = true });
            Assert.IsTrue(Told(sim, Happening.Slipped));
        }

        // ---------------------------------------------------------------- whole rounds

        [Test]
        public void BotsPlayARoundToTheEnd([Values(0f, 0.5f, 1f)] float skill)
        {
            for (int seed = 1; seed < 4; seed++)
            {
                var sim = Round(seed * 31);
                Brain a = new Brain(sim, 0, skill, seed), b = new Brain(sim, 1, skill, seed + 50);
                for (int n = 0; n < 60 * (Rules.Seconds + 1f) && sim.Outcome == 0; n++)
                {
                    sim.Step(a.Think(Dt), b.Think(Dt), Dt);
                    foreach (var d in sim.Divers) Assert.IsTrue(d.Tossed || Pit.Inside(d.At.x, d.At.z, out _) > 0f);
                }
                Assert.AreNotEqual(0, sim.Outcome);
                Assert.Greater(sim.Divers[0].Score + sim.Divers[1].Score, 0);
            }
        }
    }
}
