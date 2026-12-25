using System;
using System.Linq;
using Fall.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Fall.Tests
{
    /// <summary>The rules of Blockfall, without a scene. See README "Tests".</summary>
    public class FallTests
    {
        const float Dt = 1f / 60f;

        /// <summary>An empty pit with nothing in the air. New pieces turn up so high that they take ten seconds to get down.</summary>
        static FallSim Empty(int seed = 5)
        {
            var sim = new FallSim(seed);
            Array.Clear(sim.Pit.Cells, 0, sim.Pit.Cells.Length);
            sim.Pit.Count();
            sim.Bodies.Clear();
            Place(sim, 0, 1, 4, 90f);
            Place(sim, 1, 6, 4, -90f);
            return sim;
        }

        /// <summary>Puts somebody on top of a column of blocks.</summary>
        static void Place(FallSim sim, int who, int x, int z, float yaw = 0f)
        {
            var r = sim.Runners[who];
            r.At = new Vector3(Pit.Middle(x), sim.Pit.Top[z * Pit.Wide + x] * Rules.Cell, Pit.Middle(z));
            r.Going = Vector3.zero; r.Yaw = yaw; r.Pitch = 0f; r.Grounded = true;
        }

        static void Stack(FallSim sim, int x, int z, int high, int from = 0) { for (int y = from; y < from + high; y++) sim.Pit.Put(x, y, z, Pit.Rubble); }
        static void Run(FallSim sim, float seconds, Pad a = default, Pad b = default) { for (int n = Mathf.RoundToInt(seconds * 60f); n > 0; n--) sim.Step(a, b, Dt); }
        static bool Told(FallSim sim, Happening what) => sim.Moments.Take(Mathf.Min(sim.MomentCount, FallSim.Kept)).Any(m => m.Kind == what);
        static readonly Pad Ahead = new Pad { Move = new Vector2(0f, 1f) };
        static Pad Leap => new Pad { Move = new Vector2(0f, 1f), Jump = true, JumpHeld = true };
        static Pad Held => new Pad { Move = new Vector2(0f, 1f), JumpHeld = true };

        /// <summary>A square piece, four blocks lying flat, its corner over x, z.</summary>
        static Body Slab(FallSim sim, int x, int z, float y, bool slam = false, int owner = -1)
        {
            var m = new Body { Id = 900 + sim.Bodies.Count, Shape = 1, X = x, Z = z, Y = y, Set = true, Slam = slam, Owner = owner };
            m.Way = Array.FindIndex(Shapes.All[1], p => p.Flat);
            sim.Bodies.Add(m);
            return m;
        }

        /// <summary>Is any of somebody inside a block that lies there?</summary>
        static bool Stuck(Pit pit, Runner r, float slack = 0.02f)
        {
            float s = Rules.Slim - slack;
            for (float y = r.At.y + slack; y < r.At.y + r.Height - slack; y += 0.2f)
                for (int i = 0; i < 4; i++)
                    if (pit.Solid(Pit.Column(r.At.x + (i % 2 == 0 ? s : -s)), Mathf.FloorToInt(y / Rules.Cell), Pit.Column(r.At.z + (i < 2 ? s : -s)))) return true;
            return false;
        }

        // ---------------------------------------------------------------- pieces and pace

        [Test]
        public void EverySevenPiecesInEveryWay()
        {
            Assert.That(Shapes.All.Length, Is.EqualTo(7));
            Assert.That(Shapes.All[0].Length, Is.EqualTo(3), "the long one: along x, y and z");
            Assert.That(Shapes.All[1].Length, Is.EqualTo(3), "the square: a plate in three ways");
            foreach (var ways in Shapes.All)
            {
                Assert.That(ways.Length, Is.LessThanOrEqualTo(32), "FallState sends five bits for it");
                foreach (var p in ways)
                {
                    int touching = 0;
                    for (int i = 0; i < 4; i++)
                        for (int k = i + 1; k < 4; k++)
                            if (Math.Abs(p.X[i] - p.X[k]) + Math.Abs(p.Y[i] - p.Y[k]) + Math.Abs(p.Z[i] - p.Z[k]) == 1) touching++;
                    Assert.That(touching, Is.GreaterThanOrEqualTo(3), "in one piece");
                }
            }
        }

        [Test]
        public void ItSpeedsUpLikeTheClassic()
        {
            Assert.That(Rules.Beat(1), Is.EqualTo(1f).Within(0.001f));
            Assert.That(Rules.Beat(5), Is.EqualTo(0.355f).Within(0.002f));
            Assert.That(Rules.Beat(10), Is.EqualTo(0.064f).Within(0.002f));
            for (int i = 1; i < 30; i++) Assert.That(Rules.Beat(i + 1), Is.LessThanOrEqualTo(Rules.Beat(i)));
            Assert.That(Rules.LevelAt(Rules.LevelTime * 3.5f), Is.EqualTo(4));
        }

        [Test]
        public void EverythingFallsInStep()
        {
            var sim = new FallSim(3);
            Run(sim, 5.3f);
            var high = sim.Bodies.Where(m => !m.Loose && !m.Slam).Select(m => Mathf.Repeat(m.Y + 0.5f, 1f)).ToArray();
            Assert.That(high.Length, Is.GreaterThan(3));
            Assert.That(high.Max() - high.Min(), Is.LessThan(0.01f));
        }

        [Test]
        public void TheClockKnowsWhenThingsLand()
        {
            var sim = Empty();
            var slab = Slab(sim, 3, 0, 5f);
            Run(sim, 0.5f);
            float said = FallSim.Until(slab, 0, 0, 0f, Rules.Beat(sim.Level), sim.Beat), before = sim.Time;
            while (sim.Bodies.Contains(slab) && sim.Time < 9f) sim.Step(default, default, Dt);
            Assert.That(sim.Time - before, Is.EqualTo(said).Within(0.05f));
        }

        [Test]
        public void BothSidesStartAlike()
        {
            for (int seed = 1; seed < 20; seed++)
            {
                var sim = new FallSim(seed);
                for (int c = 0; c < sim.Pit.Top.Length; c++) Assert.That(sim.Pit.Top[c], Is.EqualTo(sim.Pit.Top[sim.Pit.Top.Length - 1 - c]));
                Assert.That(sim.Pit.Top.Sum(), Is.GreaterThan(8), "something to climb on");
                foreach (var r in sim.Runners) Assert.That(Stuck(sim.Pit, r), Is.False);
            }
        }

        // ---------------------------------------------------------------- being under it

        [Test]
        public void WhoeverIsUnderneathIsOut()
        {
            var sim = Empty();
            Slab(sim, 1, 4, 3f);
            Run(sim, 5f);
            Assert.That(sim.Runners[0].Dead, Is.True);
            Assert.That(sim.Outcome, Is.EqualTo(2));
        }

        [Test]
        public void BesideItNothingHappens()
        {
            var sim = Empty();
            Slab(sim, 2, 4, 3f);
            Run(sim, 5f);
            Assert.That(sim.Runners[0].Dead, Is.False);
            Assert.That(sim.Outcome, Is.EqualTo(0));
            Assert.That(sim.Pit.Top[4 * Pit.Wide + 2], Is.EqualTo(1));
        }

        [Test]
        public void BothAtOnceIsADraw()
        {
            var sim = Empty();
            Slab(sim, 1, 4, 3f);
            Slab(sim, 6, 4, 3f);
            Run(sim, 5f);
            Assert.That(sim.Outcome, Is.EqualTo(3));
        }

        [Test]
        public void AnEdgeOnlyPushesYouAside()
        {
            var sim = Empty();
            Slab(sim, 2, 4, 3f);
            sim.Runners[0].At.x = Pit.Side(2) - Rules.Slim + 0.2f;
            Run(sim, 5f);
            Assert.That(sim.Runners[0].Dead, Is.False);
            Assert.That(Told(sim, Happening.Close), Is.True);
            Assert.That(Stuck(sim.Pit, sim.Runners[0]), Is.False);
        }

        [Test]
        public void YouCanRideAPieceDown()
        {
            var sim = Empty();
            Slab(sim, 1, 4, 4f);
            sim.Runners[0].At = new Vector3(Pit.Middle(1), 5f * Rules.Cell, Pit.Middle(4));
            Run(sim, 6f);
            Assert.That(sim.Runners[0].Dead, Is.False);
            Assert.That(sim.Runners[0].At.y, Is.EqualTo(Rules.Cell).Within(0.02f));
        }

        // ---------------------------------------------------------------- rows

        [Test]
        public void AFullRowGoesAndTheRestComesDown()
        {
            var sim = Empty();
            for (int x = 0; x < Pit.Wide; x++) if (x != 3 && x != 4) Stack(sim, x, 0, 1);
            Stack(sim, 0, 0, 2, 1);
            Slab(sim, 3, 0, 1f);
            Run(sim, 0.9f);
            Assert.That(Told(sim, Happening.Filled), Is.True);
            Assert.That(sim.Lines, Is.EqualTo(0), "it flashes first");
            Run(sim, 2f);
            Assert.That(sim.Lines, Is.EqualTo(1));
            Assert.That(sim.Pit.Top[0], Is.EqualTo(2), "what was on it is one lower");
            Assert.That(sim.Pit.Top[1], Is.EqualTo(0));
            Assert.That(sim.Pit.Top[Pit.Wide + 3], Is.EqualTo(1), "the rest of the piece stays");
        }

        [Test]
        public void RowsCountInBothDirections()
        {
            var sim = Empty();
            for (int z = 0; z < Pit.Wide; z++) if (z != 3 && z != 4) Stack(sim, 0, z, 1);
            Place(sim, 0, 5, 4);
            Slab(sim, 0, 3, 1f);
            Run(sim, 3f);
            Assert.That(sim.Lines, Is.EqualTo(1));
        }

        [Test]
        public void SomethingLandingOverABlockDoesNotStopIt()
        {
            var sim = Empty();
            Stack(sim, 3, 0, 8);
            sim.Bodies.Add(new Body { Id = 800, X = 4, Z = 0, Y = 7f, Value = Pit.Rubble, Set = true });
            Slab(sim, 3, 0, 8.4f, true);
            Run(sim, 0.12f);
            Assert.That(sim.Pit.Top[4], Is.EqualTo(9), "the piece lies on its neighbour");
            Assert.That(sim.Bodies.Any(m => m.Id == 800), Is.True);
            Run(sim, 1.5f);
            Assert.That(sim.Pit.Solid(4, 0, 0), Is.True, "and the block got to the floor");
        }

        // ---------------------------------------------------------------- parkour

        [Test]
        public void OneBlockIsClimbedAndTwoAreNot()
        {
            for (int high = 1; high <= 2; high++)
            {
                var sim = Empty();
                Stack(sim, 3, 4, high);
                Place(sim, 0, 2, 4, 90f);
                Run(sim, 0.1f, Ahead);
                sim.Step(Leap, default, Dt);
                bool up = false;
                for (int i = 0; i < 90; i++) { sim.Step(Held, default, Dt); up |= sim.Runners[0].Grounded && sim.Runners[0].At.y > high * Rules.Cell - 0.1f; }
                Assert.That(up, Is.EqualTo(high == 1));
            }
        }

        [Test]
        public void KickingOffAWallGetsYouHigher()
        {
            var sim = Empty();
            Stack(sim, 2, 4, 4);
            Place(sim, 0, 1, 4, 90f);
            Run(sim, 0.1f, Ahead);
            float most = 0f;
            for (int i = 0; i < 90; i++) { sim.Step(i % 15 == 0 ? Leap : Held, default, Dt); most = Mathf.Max(most, sim.Runners[0].At.y); }
            Assert.That(Told(sim, Happening.Kicked), Is.True);
            Assert.That(most, Is.GreaterThan(2.4f), "a jump alone gets 1.8 m up");
        }

        [Test]
        public void ADashIsQuickAndTakesTimeToComeBack()
        {
            var sim = Empty();
            float from = sim.Runners[0].At.x;
            sim.Step(new Pad { Move = new Vector2(0f, 1f), Dash = true }, default, Dt);
            Run(sim, Rules.DashTime, Ahead);
            Assert.That(sim.Runners[0].At.x - from, Is.GreaterThan(2.2f));
            Assert.That(sim.Runners[0].DashWait, Is.GreaterThan(1f));
            sim.Step(new Pad { Dash = true }, default, Dt);
            Assert.That(sim.Runners[0].DashLeft, Is.LessThanOrEqualTo(0f));
        }

        // ---------------------------------------------------------------- shoving

        static FallSim FaceToFace(float gap)
        {
            var sim = Empty();
            Place(sim, 0, 3, 4, 90f);
            Place(sim, 1, 4, 4, -90f);
            sim.Runners[1].At.x = sim.Runners[0].At.x + gap;
            return sim;
        }

        [Test]
        public void AShoveSendsThemFlying()
        {
            var sim = FaceToFace(1.4f);
            float from = sim.Runners[1].At.x;
            sim.Step(new Pad { Shove = true }, default, Dt);
            Assert.That(Told(sim, Happening.Shoved), Is.True);
            Run(sim, 0.6f);
            Assert.That(sim.Runners[1].At.x - from, Is.GreaterThan(2f));
        }

        [Test]
        public void AShoveNeedsReachAndNoBlockInBetween()
        {
            var sim = FaceToFace(4f);
            sim.Step(new Pad { Shove = true }, default, Dt);
            Assert.That(Told(sim, Happening.Whiffed), Is.True);
            Assert.That(Told(sim, Happening.Shoved), Is.False);

            sim = Empty();
            Stack(sim, 3, 4, 2);
            Place(sim, 0, 2, 4, 90f);
            Place(sim, 1, 4, 4, -90f);
            sim.Runners[0].At.x = Pit.Side(3) - 0.35f;
            sim.Runners[1].At.x = Pit.Side(4) + 0.35f;
            sim.Step(new Pad { Shove = true }, default, Dt);
            Assert.That(Told(sim, Happening.Shoved), Is.False);
        }

        [Test]
        public void ThreeKicksBreakABlock()
        {
            var sim = Empty();
            Stack(sim, 2, 4, 1);
            sim.Runners[0].At.x = Pit.Side(2) - 0.4f;
            sim.Runners[0].Pitch = -10f;
            for (int i = 1; i <= Rules.Kicks; i++)
            {
                Assert.That(sim.Pit.Solid(2, 0, 4), Is.True);
                sim.Step(new Pad { Shove = true }, default, Dt);
                Run(sim, Rules.ShoveEvery + 0.05f);
            }
            Assert.That(sim.Pit.Solid(2, 0, 4), Is.False);
            Assert.That(Told(sim, Happening.Broke), Is.True);
        }

        // ---------------------------------------------------------------- hiding, and the gold block

        [Test]
        public void ARoofDoesNotLast()
        {
            var sim = Empty();
            sim.Pit.Put(1, 3, 4, Pit.Rubble);
            Run(sim, Rules.Hide - 0.3f);
            Assert.That(sim.Pit.Solid(1, 3, 4), Is.True);
            Run(sim, 0.5f);
            Assert.That(Told(sim, Happening.Roof), Is.True);
            Assert.That(sim.Pit.Solid(1, 3, 4), Is.False);
        }

        [Test]
        public void TheGoldBlockIsGoodForOnePiece()
        {
            var sim = Empty();
            sim.HasGold = true;
            sim.Gold = sim.Runners[0].At;
            Run(sim, 0.1f);
            Assert.That(sim.Runners[0].Holds, Is.InRange(0, 6));
            Assert.That(sim.HasGold, Is.False);
            // Onto the floor at the other one's feet.
            var to = sim.Runners[1].At - sim.Runners[0].Eye;
            var aim = new Pad { Aim = true, Look = new Vector2(0f, Mathf.Atan2(to.y, to.x) / Geo.Rad) };
            sim.Step(aim, default, Dt);
            aim.Look = Vector2.zero;
            Run(sim, 0.2f, aim);
            Assert.That(sim.Runners[0].Aiming, Is.True);
            Run(sim, 2f);
            Assert.That(sim.Runners[0].Holds, Is.EqualTo(-1));
            Assert.That(Told(sim, Happening.Called), Is.True);
            Assert.That(sim.Runners[1].Dead, Is.True, "they stood still");
            Assert.That(sim.Outcome, Is.EqualTo(1));
        }

        // ---------------------------------------------------------------- whole rounds

        static FallSim Match(int seed, float a, float b, Action<FallSim> each = null)
        {
            var sim = new FallSim(seed);
            Brain one = new Brain(sim, 0, a, seed * 2 + 1), two = new Brain(sim, 1, b, seed * 2 + 2);
            while (sim.Outcome == 0 && sim.Time < 400f) { sim.Step(one.Think(Dt), two.Think(Dt), Dt); each?.Invoke(sim); }
            return sim;
        }

        [Test]
        public void NobodyEverGetsStuckInABlock()
        {
            for (int seed = 1; seed <= 16; seed++)
                Match(seed, 0.8f, 0.8f, sim =>
                {
                    foreach (var r in sim.Runners)
                    {
                        if (r.Dead) continue;
                        Assert.That(Stuck(sim.Pit, r, 0.05f), Is.False, $"round {seed}, {sim.Time:0.00} s, at {r.At}");
                        Assert.That(Mathf.Max(Mathf.Abs(r.At.x), Mathf.Abs(r.At.z)), Is.LessThan(Rules.Half));
                        Assert.That(r.At.y, Is.GreaterThan(-0.01f));
                    }
                });
        }

        [Test]
        public void NothingFallsThroughWhatLiesThere()
        {
            for (int seed = 21; seed <= 32; seed++)
                Match(seed, 0.8f, 0.8f, sim =>
                {
                    foreach (var m in sim.Bodies)
                        for (int i = 0; i < m.Count; i++)
                            Assert.That(m.Y + m.Ys[i], Is.GreaterThan(sim.Pit.Under((m.Z + m.Zs[i]) * Pit.Wide + m.X + m.Xs[i], m.Y + m.Ys[i]) - 0.01f), $"round {seed}, {sim.Time:0.00} s");
                });
        }

        [Test]
        public void EveryRoundEnds()
        {
            float all = 0f;
            for (int seed = 41; seed <= 64; seed++)
            {
                var sim = Match(seed, 0.9f, 0.9f);
                Assert.That(sim.Outcome, Is.Not.EqualTo(0));
                all += sim.Time;
            }
            Assert.That(all / 24f, Is.InRange(20f, 120f));
        }

        [Test]
        public void ABetterBotWinsMore()
        {
            int won = 0, lost = 0;
            for (int seed = 71; seed <= 100; seed++)
            {
                bool first = seed % 2 == 0;
                int outcome = Match(seed, first ? 0.95f : 0.1f, first ? 0.1f : 0.95f).Outcome;
                if (outcome == (first ? 1 : 2)) won++; else if (outcome != 3) lost++;
            }
            Assert.That(won, Is.GreaterThan(lost * 2));
        }

        [Test]
        public void TheSameNumberGivesTheSameRound()
        {
            FallSim a = Match(9, 0.7f, 0.7f), b = Match(9, 0.7f, 0.7f);
            Assert.That(a.Time, Is.EqualTo(b.Time));
            Assert.That(a.Runners[0].At, Is.EqualTo(b.Runners[0].At));
            Assert.That(a.Pit.Cells, Is.EqualTo(b.Pit.Cells));
        }
    }
}
