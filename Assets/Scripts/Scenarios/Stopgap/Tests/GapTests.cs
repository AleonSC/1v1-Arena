using System.Linq;
using Gap.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Gap.Tests
{
    /// <summary>The rules of Stopgap, without a scene. See README "Tests".</summary>
    public class GapTests
    {
        const float Dt = 1f / 60f;

        // ---------------------------------------------------------------- the solid things

        static World Ground()
        {
            var w = new World(Rules.Gravity);
            w.Rock(Hull.Box(new Vector3(0f, -1f, 0f), new Vector3(20f, 1f, 20f)));
            return w;
        }
        static Body Drop(World w, Kind k, Vector3 at, float yaw = 0f) => w.Add(Junk.Of(k).Make(k, at, Geo.Turn(Vector3.up, yaw)));
        static void Run(World w, float seconds) { for (int n = Mathf.RoundToInt(seconds * 60f); n > 0; n--) w.Step(Dt); }

        [Test]
        public void EveryKindComesToRestOnTheGround()
        {
            for (int k = 0; k < Junk.Kinds; k++)
            {
                var w = Ground();
                var j = Junk.Of(k);
                var b = w.Add(j.Make((Kind)k, new Vector3(0f, 1.5f, 0f), Geo.Turn(new Vector3(0.6f, 0f, 0.8f), 25f)));
                Run(w, 9f);
                Assert.That(b.Low.y, Is.InRange(-0.02f, 0.02f), $"{j.Name} lies on the ground");
                Assert.That(b.Asleep, $"{j.Name} lies still: going {b.Going}, turning {b.Spin}");
                Assert.That(b.At.magnitude, Is.LessThan(9f), $"{j.Name} stays about where it fell");
            }
        }

        [Test]
        public void AStackOfCratesStands()
        {
            var w = Ground();
            var all = Enumerable.Range(0, 5).Select(i => Drop(w, Kind.Crate, new Vector3(0f, 0.43f + i * 0.86f, 0f), i * 7f)).ToArray();
            Run(w, 6f);
            for (int i = 0; i < 5; i++) Assert.That(all[i].At.y, Is.EqualTo(0.42f + i * 0.84f).Within(0.03f), $"crate {i}");
            Assert.That(all.All(b => b.Asleep));
        }

        [Test]
        public void ADeadWeightOnTheEndTipsAPlank()
        {
            var w = new World(Rules.Gravity);
            w.Rock(Hull.Box(new Vector3(0f, -1f, -5f), new Vector3(5f, 1f, 5f)));
            var plank = Drop(w, Kind.Plank, new Vector3(0f, 0.03f, -0.4f)); // sticks out 1.8 m
            Run(w, 1.5f);
            Assert.That(plank.At.y, Is.EqualTo(0.03f).Within(0.02f), "by itself it stays");
            var fridge = Drop(w, Kind.Fridge, new Vector3(0f, 0.45f, -1.7f));
            var crate = Drop(w, Kind.Crate, new Vector3(0f, 0.5f, 1.2f));
            Run(w, 3f);
            Assert.That(crate.At.y, Is.GreaterThan(0.3f), "with a fridge on the other end it carries a crate");
            w.Remove(fridge);
            Run(w, 3f);
            Assert.That(crate.At.y, Is.LessThan(-3f), "without it, it does not");
        }

        [Test]
        public void TapeHoldsUntilItIsAskedForTooMuch()
        {
            // As it is put there, or out of the sky.
            foreach (var (load, high, holds) in new[] { (Kind.Crate, 0.75f, true), (Kind.Vending, 0.75f, true), (Kind.Vending, 9f, false) })
            {
                var w = new World(Rules.Gravity);
                w.Rock(Hull.Box(new Vector3(0f, -1f, -4f), new Vector3(5f, 1f, 3f)), Hull.Box(new Vector3(0f, -1f, 4f), new Vector3(5f, 1f, 3f)));
                // Two doors, one lying on the end of the other, over a gap of two metres.
                var a = Drop(w, Kind.Door, new Vector3(0f, 0.035f, -0.75f));
                var b = Drop(w, Kind.Door, new Vector3(0f, 0.105f, 0.75f));
                w.Joints.Add(new Weld(a, b, new Vector3(0f, 0.07f, 0f)));
                Run(w, 2f);
                Assert.That(Mathf.Min(a.At.y, b.At.y), Is.GreaterThan(-0.2f), "the doors hold themselves");
                Drop(w, load, new Vector3(0f, high, 0f), 90f);
                Run(w, 3f);
                Assert.That(a.At.y > -0.6f, Is.EqualTo(holds), $"with a {load} from {high} m");
                Assert.That(w.Joints.Count, Is.EqualTo(holds ? 1 : 0));
            }
        }

        [Test]
        public void NothingFallsThroughWhatItIsThrownAt()
        {
            for (int k = 0; k < Junk.Kinds; k++)
            {
                var w = Ground();
                w.Rock(Hull.Box(new Vector3(0f, 2f, 5f), new Vector3(6f, 2f, 0.06f)));
                var b = Drop(w, (Kind)k, new Vector3(0f, 1.2f + Junk.Of(k).Half.z * 0.3f, 0f), 90f);
                b.Going = new Vector3(0f, 1f, 16f);
                Run(w, 2f);
                Assert.That(b.At.z, Is.LessThan(5f), $"{(Kind)k} stops at the wall");
                Assert.That(b.At.y, Is.GreaterThan(-0.05f), $"{(Kind)k} stops at the ground");
            }
        }

        // ---------------------------------------------------------------- the game

        static readonly Pad Hands = new Pad { Grab = true };
        static void Run(GapSim sim, float seconds, Pad a = default, Pad b = default) { for (int n = Mathf.RoundToInt(seconds * 60f); n > 0; n--) sim.Step(a, b, Dt); }
        static bool Told(GapSim sim, Happening what) => sim.Moments.Take(Mathf.Min(sim.MomentCount, GapSim.Kept)).Any(m => m.Kind == what);
        static void Look(Hauler h, Vector3 at) { h.Yaw = Geo.YawOf(at - h.Eye); h.Pitch = Geo.PitchOf(at - h.Eye); }
        static void Put(Hauler h, Vector3 feet) { h.Body.At = feet + new Vector3(0f, Hauler.Middle, 0f); h.Body.Going = Vector3.zero; h.Body.Place(); h.Grounded = true; }

        /// <summary>A canyon with nothing on it, and the right-hand player at the edge in front of the first rock.</summary>
        static GapSim Bare(int seed = 5)
        {
            var sim = new GapSim(seed);
            foreach (var t in sim.Things) if (t != null) { t.Body.At += new Vector3(0f, -60f, 0f); t.Body.Place(); t.Body.Wake(); }
            Run(sim, 0.1f);
            Assert.That(sim.Things.All(t => t == null));
            Put(sim.Haulers[1], new Vector3(sim.Canyon.Right[0].Top.x, 0f, -0.1f));
            return sim;
        }
        /// <summary>Lies over the first gap on the right.</summary>
        static GapSim.Thing Span(GapSim sim, Kind k)
        {
            var p = sim.Canyon.Right[0];
            float half = Junk.Of(k).Half.z, y = Junk.Of(k).Half.y;
            Vector3 a = new Vector3(p.Top.x, y, -0.25f), b = new Vector3(p.Top.x, p.Top.y + y, p.Near + 0.2f), way = (b - a).normalized;
            var t = sim.Add(k, a + way * half + Vector3.up * 0.02f, Geo.Facing(Geo.YawOf(way), Geo.PitchOf(way)));
            Run(sim, 0.7f);
            return t;
        }
        /// <summary>Walks the right-hand player along a line until they are `z` across, have fallen, or `seconds` are over.</summary>
        static bool WalkTo(GapSim sim, float z, float seconds, bool run = false)
        {
            var h = sim.Haulers[1];
            float x = h.At.x;
            for (int n = Mathf.RoundToInt(seconds * 60f); n > 0 && h.At.z < z && !h.Fallen; n--)
            {
                h.Yaw = Mathf.Clamp((x - h.At.x) * 60f, -20f, 20f);
                sim.Step(default, new Pad { Move = Vector2.up, Run = run }, Dt);
            }
            return h.At.z >= z && h.Grounded;
        }

        [Test]
        public void TheSidesAreMirrored()
        {
            for (int seed = 1; seed < 20; seed++)
            {
                var sim = new GapSim(seed);
                var things = sim.Things.Where(t => t != null).ToArray();
                Assert.That(things.Length, Is.GreaterThanOrEqualTo(18));
                foreach (var t in things.Where(t => Mathf.Abs(t.Body.At.x) > 0.8f))
                    Assert.That(things.Any(o => o.Kind == t.Kind && Mathf.Abs(o.Body.At.x + t.Body.At.x) < 0.35f && Mathf.Abs(o.Body.At.z - t.Body.At.z) < 0.35f), $"seed {seed}: {t.Kind} at {t.Body.At} has a twin");
                Assert.That(things.Count(t => (int)t.Kind < Junk.Long && t.Body.At.x > 0.8f), Is.EqualTo(1), "one long thing to each side");
                Assert.That(things.Count(t => (int)t.Kind >= Junk.Long && Junk.Of(t.Kind).Decent && t.Body.At.x > 0.8f), Is.GreaterThanOrEqualTo(6), "and plenty to make another of");
                Assert.That(things.Any(t => (int)t.Kind < Junk.Long && Mathf.Abs(t.Body.At.x) < 0.8f), "and one to fight over");
                Assert.That(things.All(t => t.Body.At.y > -0.1f), "nothing starts in the ground or in the canyon");
                for (int i = 0; i < Canyon.Pillars; i++) Assert.That(sim.Canyon.Of(-1, i).Top.x, Is.EqualTo(-sim.Canyon.Of(1, i).Top.x));
                Assert.That(sim.Canyon.Right[0].Near, Is.LessThan(Canyon.Gaps.Max() - 0.5f), "the widest gap is never the first");
            }
        }

        [Test]
        public void NobodyJumpsAGapWithoutHelp()
        {
            for (int seed = 1; seed < 40; seed++)
            {
                if (Mathf.Abs(new Canyon(seed).Right[0].Near - Canyon.Gaps[0]) > 0.01f) continue;
                for (float take = -0.3f; take <= 0.14f; take += 0.04f)
                {
                    var sim = Bare(seed);
                    var h = sim.Haulers[1];
                    Put(h, h.At + Vector3.back * 4f);
                    for (int n = 0; n < 240 && !h.Fallen; n++) sim.Step(default, new Pad { Move = Vector2.up, Run = true, Jump = h.At.z > take }, Dt);
                    Assert.That(h.Fallen, $"seed {seed}: jumped from {take:F2}");
                }
            }
        }

        [Test]
        public void EverythingLongMakesABridge()
        {
            foreach (var k in new[] { Kind.Plank, Kind.Ladder, Kind.Log, Kind.Pole, Kind.Lamp })
            {
                var sim = Bare();
                Span(sim, k);
                Assert.That(WalkTo(sim, sim.Canyon.Right[0].Near + 0.6f, 6f), $"across a {k}");
                Assert.That(sim.Haulers[1].Rock, Is.EqualTo(0));
                Assert.That(sim.Haulers[1].Best, Is.GreaterThan(3f));
            }
        }

        [Test]
        public void PlanksWearOutAndSnapUnderWhoeverIsOnThem()
        {
            var sim = Bare(Enumerable.Range(1, 40).First(i => Mathf.Abs(new Canyon(i).Right[0].Near - Canyon.Gaps[1]) < 0.01f));
            var plank = Span(sim, Kind.Plank);
            var h = sim.Haulers[1];
            var start = h.At;
            int over = 0;
            while (over < 30 && WalkTo(sim, sim.Canyon.Right[0].Near + 0.6f, 6f)) { over++; Put(h, start); }
            Assert.That(over, Is.InRange(6, 16), "crossings before it snaps");
            Assert.That(Told(sim, Happening.Snapped));
            Assert.That(sim.Things.Contains(plank), Is.False);
            Run(sim, 4f);
            Assert.That(Told(sim, Happening.Back), "whoever was on it is back on the rim");
            Run(sim, 0.5f);
            Assert.That(h.Grounded && Mathf.Abs(h.At.y) < 0.05f, "and stands on their feet");
        }

        [Test]
        public void ALogNeverSnaps()
        {
            var sim = Bare();
            var log = Span(sim, Kind.Log);
            Put(sim.Haulers[1], new Vector3(log.Body.At.x, 0.4f, 1.6f));
            Run(sim, 20f);
            Assert.That(log.Wear, Is.Zero);
            Assert.That(sim.Things.Contains(log));
        }

        [Test]
        public void APlankIsLiftedCarriedAndLaid()
        {
            var sim = Bare();
            var h = sim.Haulers[1];
            var p = sim.Canyon.Right[0];
            var plank = sim.Add(Kind.Plank, h.At + new Vector3(0.3f, 0.05f, -5f), Geo.Turn(Vector3.up, 60f));
            Put(h, h.At + Vector3.back * 3.4f);
            Run(sim, 0.5f);
            Look(h, plank.Body.At + plank.Body.Face * new Vector3(0f, 0f, 1f));
            Assert.That(sim.InReach(1), Is.EqualTo(plank.Body));
            Run(sim, Dt, default, Hands);
            Assert.That(h.Held, Is.EqualTo(plank.Body));
            Look(h, h.Eye + new Vector3(0f, 0.15f, 1f));
            Run(sim, 1.5f);
            Assert.That(h.Hands.Lag, Is.LessThan(0.15f), "it is in their hands");
            Assert.That(plank.Body.Low.y, Is.GreaterThan(0.3f), "and off the ground");
            for (int n = 0; n < 400 && h.At.z < -0.12f; n++) sim.Step(default, new Pad { Move = new Vector2(0f, Mathf.Min(1f, -h.At.z + 0.1f)) }, Dt);
            for (int n = 0; n < 90; n++) { Look(h, new Vector3(p.Top.x, p.Top.y, p.Near + 0.5f)); sim.Step(default, default, Dt); }
            Run(sim, Dt, default, Hands);
            Assert.That(h.Held, Is.Null);
            Run(sim, 0.8f);
            Assert.That(plank.Body.Low.z, Is.LessThan(0f));
            Assert.That(plank.Body.High.z, Is.GreaterThan(p.Near));
            Assert.That(plank.Body.At.y, Is.InRange(-0.3f, 0.4f), "it lies from the rim to the rock");
            Assert.That(WalkTo(sim, p.Near + 0.6f, 6f), "and can be walked on");
        }

        [Test]
        public void ThrowsGoAsFarAsTheThingIsLight()
        {
            float Far(Kind k)
            {
                var sim = Bare();
                var h = sim.Haulers[1];
                Put(h, new Vector3(4f, 0f, -11f));
                var t = sim.Add(k, h.At + new Vector3(0f, Junk.Of(k).Half.z + 0.05f, 1.1f), Junk.Of(k).Stands);
                Run(sim, 0.3f);
                Look(h, t.Body.At);
                Run(sim, Dt, default, Hands);
                Assert.That(h.Held, Is.EqualTo(t.Body), $"has the {k}");
                h.Pitch = 15f;
                Run(sim, 1f);
                Run(sim, 1f, default, new Pad { Throw = true });
                Assert.That(h.Wind, Is.EqualTo(1f));
                Vector3 from = h.At;
                Run(sim, Dt);
                float far = 0f;
                for (int n = 0; n < 90; n++) { sim.Step(default, default, Dt); far = Mathf.Max(far, t.Body.At.z - from.z); }
                return far;
            }
            float cone = Far(Kind.Cone), crate = Far(Kind.Crate), fridge = Far(Kind.Fridge);
            Assert.That(cone, Is.GreaterThan(7f));
            Assert.That(crate, Is.InRange(2f, cone));
            Assert.That(fridge, Is.LessThan(crate));
        }

        [Test]
        public void AShoveSendsSomebodyOverTheEdgeAndTheyComeBack()
        {
            var sim = Bare();
            Hauler h = sim.Haulers[1], foe = sim.Haulers[0];
            Put(foe, h.At + Vector3.forward * 0.1f);
            Put(h, foe.At + Vector3.back * 1.1f);
            Look(h, foe.Eye);
            Run(sim, Dt, default, new Pad { Throw = true });
            Run(sim, 1f);
            Assert.That(Told(sim, Happening.Shoved) && Told(sim, Happening.Struck));
            Assert.That(foe.At.y, Is.LessThan(-1f));
            Run(sim, 3f);
            Assert.That(foe.Fallen, Is.False);
            Assert.That(Told(sim, Happening.Back));
            Assert.That(foe.At.z, Is.LessThan(-1f));
        }

        [Test]
        public void TapeMakesALongThingOutOfTwoShortOnes()
        {
            var sim = Bare();
            var h = sim.Haulers[1];
            Put(h, new Vector3(4f, 0f, -7f));
            var a = sim.Add(Kind.Door, new Vector3(4f, 0.04f, -5.4f), Quaternion.identity);
            var b = sim.Add(Kind.Door, new Vector3(4f, 0.12f, -3.7f), Quaternion.identity);
            Run(sim, 0.6f);
            Look(h, a.Body.At);
            Assert.That(sim.CanTape(1));
            Run(sim, Dt, default, new Pad { Tape = true });
            Assert.That(h.Tape, Is.EqualTo(Rules.Tape - 1));
            Assert.That(sim.World.Joined(a.Body, b.Body));
            Look(h, a.Body.At);
            Run(sim, Dt, default, Hands);
            h.Yaw = 0f; h.Pitch = 0f;
            Run(sim, 2f);
            Assert.That(a.Body.Low.y, Is.GreaterThan(0.3f));
            Assert.That(b.Body.Low.y, Is.GreaterThan(0.2f), "the one lifts the other");
        }

        /// <summary>In the hands of the right-hand player, six metres from the edge, with the others taped to the far end one by one.</summary>
        static GapSim Holding(int gap, params Kind[] kinds)
        {
            var sim = Bare(Seed(gap));
            var h = sim.Haulers[1];
            float x = sim.Canyon.Right[0].Top.x;
            Put(h, new Vector3(x, 0f, -6f));
            for (int i = 0; i < kinds.Length; i++)
            {
                var j = Junk.Of(kinds[i]);
                bool lies = j.Stands.w == 1f;
                float high = lies ? j.Half.y : j.Half.z;
                var at = i == 0 ? new Vector3(x, high + 0.03f, -5f + (lies ? j.Half.z : j.Half.y)) : new Vector3(x + 1.7f, high + 0.03f, -5f);
                var t = sim.Add(kinds[i], at, i == 0 ? j.Stands : Geo.Turn(Vector3.up, 40f) * j.Stands);
                Run(sim, 0.8f);
                Look(h, t.Body.At);
                if (i > 0) Assert.That(sim.TapeTo(1), Is.EqualTo(t.Body), $"looks at the {kinds[i]}");
                Run(sim, Dt, default, i == 0 ? Hands : new Pad { Tape = true });
                Assert.That(h.Crew.Count, Is.EqualTo(i + 1), $"{string.Join(" and ", kinds.Take(i + 1))} in hand");
                h.Yaw = 0f; h.Pitch = -10f;
                Run(sim, 1f);
            }
            return sim;
        }
        static int Seed(int gap) => Enumerable.Range(1, 200).First(i => Mathf.Abs(new Canyon(i).Right[0].Near - Canyon.Gaps[gap]) < 0.01f);
        /// <summary>Goes to so many metres from the edge, looks that way, and lets go.</summary>
        static Laid Lay(GapSim sim, float edge, float yaw)
        {
            var h = sim.Haulers[1];
            float x = sim.Canyon.Right[0].Top.x;
            for (int n = 0; n < 900 && Mathf.Abs(h.At.z + edge) > 0.03f; n++)
            {
                h.Yaw = 0f;
                sim.Step(default, new Pad { Move = new Vector2(Mathf.Clamp((x - h.At.x) * 4f, -1f, 1f), Mathf.Clamp((-edge - h.At.z) * 4f, -1f, 1f)) }, Dt);
            }
            h.Yaw = yaw; h.Pitch = -20f;
            Run(sim, 0.5f);
            Assert.That(h.Held, Is.Not.Null, "still in their hands");
            var how = h.Plan.How;
            Run(sim, Dt, default, Hands);
            Run(sim, 1.6f);
            return how;
        }
        /// <summary>Runs over what lies over the first gap, up onto it where it is thick.</summary>
        static bool Over(GapSim sim, Body bridge)
        {
            var h = sim.Haulers[1];
            float near = sim.Canyon.Right[0].Near;
            for (int n = 0; n < 600 && h.At.z < near + 0.6f && !h.Fallen; n++)
            {
                sim.Ends(bridge, out var a, out var b);
                if (a.z > b.z) (a, b) = (b, a);
                float x = Mathf.Lerp(a.x, b.x, (h.At.z + 0.5f - a.z) / (b.z - a.z));
                h.Yaw = Mathf.Clamp((x - h.At.x) * 90f, -35f, 35f) + Geo.YawOf(Geo.Flat(b - a));
                sim.Step(default, new Pad { Move = Vector2.up, Run = true, Jump = n > 20 && h.Going.z < 0.4f && n % 12 < 6 }, Dt);
            }
            return h.At.z >= near + 0.6f && h.At.y > -0.6f;
        }

        [Test]
        public void WhenItIsGreenTheBridgeHolds()
        {
            var ways = new[] { (0f, 0f), (0.5f, 0f), (1f, 0f), (2f, 0f), (0.5f, 10f), (0.5f, -20f), (1.5f, 12f) };
            var all = from k in new[] { Kind.Plank, Kind.Ladder, Kind.Log, Kind.Pole, Kind.Lamp } from gap in new[] { 0, 2 } from w in ways select (k, gap, w);
            var wrong = all.AsParallel().Select(t =>
            {
                var sim = Holding(t.gap, t.k);
                var b = sim.Haulers[1].Held;
                var how = Lay(sim, t.w.Item1, t.w.Item2);
                Put(sim.Haulers[1], new Vector3(b.At.x + (b.At.x - sim.Canyon.Right[0].Top.x) * 0.5f, 0f, -1.2f));
                return how == Laid.Safe && b.Low.y > -0.8f && Over(sim, b) ? "" : $"{t.k} over {Canyon.Gaps[t.gap]} m from {t.w.Item1} m, turned {t.w.Item2}: {how}, at {b.At}";
            }).Where(s => s != "").ToArray();
            Assert.That(wrong, Is.Empty);
        }

        [Test]
        public void WhatIsTooShortIsRed()
        {
            foreach (var (gap, k) in new[] { (0, Kind.Door), (1, Kind.Boat), (2, Kind.Surfboard) }) Assert.That(Lay(Holding(gap, k), 0.5f, 0f), Is.EqualTo(Laid.Short), $"a {k}");
        }

        [Test]
        public void TapedJunkCarriesARunnerOverTheGap()
        {
            foreach (var (one, two) in new[] { (Kind.Door, Kind.Door), (Kind.Surfboard, Kind.Fence), (Kind.Bookshelf, Kind.Mattress), (Kind.Whiteboard, Kind.Sign), (Kind.Sofa, Kind.Fridge), (Kind.Bathtub, Kind.Boat) })
            {
                // Over the widest of the three narrow gaps that the two of them reach.
                float both = Junk.Of(one).Length + Junk.Of(two).Length - Rules.Lap * 2f - 0.05f;
                var sim = Holding(Enumerable.Range(0, 3).Last(g => Canyon.Gaps[g] < both), one, two);
                var b = sim.Haulers[1].Held;
                Assert.That(Lay(sim, 0.5f, 0f), Is.EqualTo(Laid.Safe), $"{one} and {two} reach");
                for (int i = 0; i < 4; i++)
                {
                    Put(sim.Haulers[1], new Vector3(b.At.x, 0f, -1.4f));
                    Assert.That(Over(sim, b), $"run {i + 1} over {one} and {two}");
                }
                Assert.That(sim.World.Taped(b), "the tape is still on");
                Assert.That(Told(sim, Happening.Ripped), Is.False);
            }
        }

        [Test]
        public void TapeKeepsAPlankFromWearingOut()
        {
            var sim = Holding(1, Kind.Plank, Kind.Door);
            var b = sim.Haulers[1].Held;
            Assert.That(Lay(sim, 0.5f, 0f), Is.EqualTo(Laid.Safe));
            for (int i = 0; i < 20; i++)
            {
                Put(sim.Haulers[1], new Vector3(b.At.x, 0f, -1.4f));
                Assert.That(Over(sim, b), $"crossing {i + 1}");
            }
            Assert.That(sim.Things.First(t => t?.Body == b).Wear, Is.Zero);
        }

        [Test]
        public void ABridgeStaysWhereItWasLaid()
        {
            var sim = Holding(1, Kind.Log);
            var h = sim.Haulers[1];
            var b = h.Held;
            Lay(sim, 0.5f, 0f);
            Vector3 was = b.At;
            // Into its end and into its side, at a run.
            foreach (var from in new[] { new Vector3(b.At.x, 0f, -3.5f), new Vector3(b.At.x + 2f, 0f, -0.3f), new Vector3(b.At.x - 2f, 0f, -0.3f) })
            {
                Put(h, from);
                h.Yaw = Geo.YawOf(Geo.Flat(new Vector3(b.At.x, 0f, -0.3f) - from)); h.Pitch = 0f;
                Run(sim, 0.8f, default, new Pad { Move = Vector2.up, Run = true });
                Assert.That(h.Reel, Is.Zero, "nobody staggers from that");
            }
            Assert.That((b.At - was).magnitude, Is.LessThan(0.12f));
        }

        [Test]
        public void SomethingHeavyDoesNotPullAnybodyOffTheirRock()
        {
            foreach (var k in new[] { Kind.Log, Kind.Lamp, Kind.Fridge })
            {
                var sim = Holding(0, k, Kind.Bathtub);
                var h = sim.Haulers[1];
                var p = sim.Canyon.Right[0];
                // Onto the first rock with all of it.
                var off = p.Top - h.At;
                foreach (var b in h.Crew.Append(h.Body)) { b.At += off + Vector3.up * 0.02f; b.Place(); }
                Run(sim, 0.4f);
                for (int i = 1; i <= 6; i++) { h.Yaw = i * 120f; Run(sim, 0.7f); }
                Assert.That(h.Rock, Is.EqualTo(0));
                Assert.That(h.Fallen, Is.False, $"swinging a {k} round");
                Assert.That(Geo.FlatGap(h.At, p.Top), Is.LessThan(0.6f));
            }
        }

        [Test]
        public void AMattressBouncesSomebodyOverAGap()
        {
            foreach (var k in new[] { Kind.Mattress, Kind.Tyre })
            {
                var sim = Bare(Seed(1));
                var h = sim.Haulers[1];
                var j = Junk.Of(k);
                float x = sim.Canyon.Right[0].Top.x, near = sim.Canyon.Right[0].Near;
                sim.Add(k, new Vector3(x, j.Half.y + 0.01f, -j.Half.z - 0.02f), Quaternion.identity);
                Run(sim, 0.5f);
                Put(h, new Vector3(x, 0f, -4f));
                for (int n = 0; n < 300 && !h.Fallen && h.At.z < near + 0.4f; n++) sim.Step(default, new Pad { Move = Vector2.up, Run = true, Jump = h.At.z > -0.2f }, Dt);
                Assert.That(h.At.z >= near + 0.4f && h.At.y > -0.6f, $"off a {k}");
            }
        }

        [Test]
        public void ThePlaneBringsTheSameToBoth()
        {
            var sim = Bare();
            Run(sim, Rules.FirstDrop + 1f);
            var dropped = sim.Things.Where(t => t != null).ToArray();
            Assert.That(dropped.Length, Is.EqualTo(2));
            Assert.That(dropped[0].Kind, Is.EqualTo(dropped[1].Kind));
            Assert.That(dropped.All(t => t.Chute));
            Assert.That(sim.Haulers.All(h => h.Tape == Rules.Tape + 1));
            Run(sim, 7f);
            Assert.That(dropped.All(t => !t.Chute && t.Body.At.y < 1.5f), "both are down");
        }

        [Test]
        public void TheDoorShutsBehindWhoeverIsFirst()
        {
            var sim = Bare();
            Put(sim.Haulers[1], sim.Canyon.Door + Vector3.back * 1.5f);
            Run(sim, 1.5f, default, new Pad { Move = Vector2.up });
            Assert.That(sim.Outcome, Is.EqualTo(2));
            Assert.That(sim.Haulers[1].Relieved && Told(sim, Happening.Relieved));
        }

        [Test]
        public void WhenTimeIsUpTheFarthestWins()
        {
            var sim = Bare();
            Span(sim, Kind.Log);
            Assert.That(WalkTo(sim, sim.Canyon.Right[0].Near + 0.6f, 6f));
            sim.Clock = 0.05f;
            Run(sim, 0.2f);
            Assert.That(sim.Outcome, Is.EqualTo(2));
            sim = Bare();
            sim.Clock = 0.05f;
            Run(sim, 0.2f);
            Assert.That(sim.Outcome, Is.EqualTo(3), "nobody got anywhere");
        }

        // ---------------------------------------------------------------- the bots

        static (int won, float at) Match(int seed, float left, float right)
        {
            var sim = new GapSim(seed);
            Brain a = new Brain(sim, 0, left, seed * 7), b = new Brain(sim, 1, right, seed * 13 + 5);
            while (sim.Outcome == 0)
            {
                sim.Step(a.Think(Dt), b.Think(Dt), Dt);
                foreach (var h in sim.Haulers) if (float.IsNaN(h.At.x + h.At.y + h.At.z)) throw new System.Exception("lost somebody");
            }
            return (sim.Outcome, sim.Time);
        }

        [Test]
        public void GoodBotsGetAcross()
        {
            var all = Enumerable.Range(1, 16).AsParallel().Select(i => Match(i, 0.9f, 0.9f)).ToArray();
            Assert.That(all.Count(m => m.at < 175f), Is.GreaterThanOrEqualTo(13), "most matches end at the outhouse");
            Assert.That(all.Average(m => m.at), Is.InRange(35f, 120f));
            Assert.That(all.Select(m => m.won).Distinct().Count(), Is.GreaterThan(1), "either side can win");
        }

        [Test]
        public void ABetterBotWinsMoreOften()
        {
            var all = Enumerable.Range(1, 48).AsParallel().Select(i => i % 2 == 0 ? Match(i, 0.1f, 1f).won == 2 : Match(i, 1f, 0.1f).won == 1).ToArray();
            Assert.That(all.Count(won => won), Is.GreaterThanOrEqualTo(34));
        }

        [Test]
        public void TheSameNumberGivesTheSameMatch() => Assert.That(Match(3, 0.6f, 0.6f), Is.EqualTo(Match(3, 0.6f, 0.6f)));
    }
}
