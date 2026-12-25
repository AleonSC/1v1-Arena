using System.Linq;
using NUnit.Framework;
using Train.Sim;

namespace Train.Tests
{
    /// <summary>Compiled only once the Test Framework package is installed (Window → Package Manager).</summary>
    public class TrainTests
    {
        const float Dt = 1f / 60f;
        const Move S = Move.Shoot, D = Move.Duck, K = Move.Kick, X = Move.Switch, N = Move.None;

        static Board Close(int gap = 2) { var b = Board.Fresh; b.At0 = 1; b.At1 = 1 + gap; return b; }

        /// <summary>One move of each, close up. Returns who got hurt how.</summary>
        static (Hurt, Hurt) Clash(Move a, Move b, bool tunnel = false) { var board = Close(); var beat = board.Play(a, b, tunnel); return (beat.Hurt0, beat.Hurt1); }

        static void Run(TrainSim sim, float seconds) { for (float t = 0f; t < seconds - 0.001f; t += Dt) sim.Step(N, N, Dt); }

        /// <summary>Has both pick, and plays the turn out.</summary>
        static void Turn(TrainSim sim, Move[] a, Move[] b)
        {
            int turn = sim.Turn;
            for (int i = 0; i < 3; i++) sim.Step(a[i], b[i], Dt);
            for (int i = 0; i < 60 * 20 && sim.Turn == turn && sim.Outcome == 0; i++) sim.Step(N, N, Dt);
        }

        static int Count(TrainSim sim, Happening kind) => sim.Moments.Take(sim.MomentCount).Count(m => m.Kind == kind);

        [Test]
        public void EveryMoveBeatsOneAndLosesToAnother()
        {
            Assert.AreEqual((Hurt.None, Hurt.Shot), Clash(S, K), "a shot stops a kick");
            Assert.AreEqual((Hurt.None, Hurt.Kicked), Clash(K, D), "a kick gets who ducks");
            Assert.AreEqual((Hurt.None, Hurt.None), Clash(S, D), "a shot goes over who ducks");
            Assert.AreEqual((Hurt.None, Hurt.None), Clash(S, X));
            Assert.AreEqual((Hurt.None, Hurt.None), Clash(K, X));
            Assert.AreEqual((Hurt.None, Hurt.Shot), Clash(S, N), "standing there gets you shot");
            Assert.AreEqual((Hurt.None, Hurt.Kicked), Clash(K, N));
        }

        [Test]
        public void ItIsTheSameForBothPlayers([Values(S, D, K, X, N)] Move a, [Values(S, D, K, X, N)] Move b, [Values(false, true)] bool tunnel, [Values(2, 4, 6)] int gap)
        {
            Board one = Close(gap), two = Close(gap);
            // Seen from the other end of the carriage.
            two.At0 = two.Room * 2 - one.At1; two.At1 = two.Room * 2 - one.At0;
            Beat x = one.Play(a, b, tunnel), y = two.Play(b, a, tunnel);
            Assert.AreEqual((x.Hurt0, x.Hurt1), (y.Hurt1, y.Hurt0));
            Assert.AreEqual((one.Hearts0, one.Hearts1, one.Loaded0, one.Loaded1), (two.Hearts1, two.Hearts0, two.Loaded1, two.Loaded0));
            Assert.AreEqual(one.Gap, two.Gap);
        }

        [Test]
        public void NobodyIsHurtByTheSameMoveAsTheirOwn([Values(S, D, K, X)] Move m) => Assert.AreEqual((Hurt.None, Hurt.None), Clash(m, m));

        [Test]
        public void ATunnelGetsWhoeverStands()
        {
            Assert.AreEqual((Hurt.Struck, Hurt.None), Clash(S, D, true));
            Assert.AreEqual((Hurt.Struck, Hurt.None), Clash(X, D, true));
            Assert.AreEqual((Hurt.None, Hurt.Kicked), Clash(K, D, true), "a slide fits under it");
            Assert.AreEqual((Hurt.Struck, Hurt.Struck), Clash(K, K, true), "two who crash are on their feet");
            Assert.AreEqual((Hurt.Struck, Hurt.Shot), Clash(S, K, true));
        }

        [Test]
        public void OneBulletAndDuckingLoadsIt()
        {
            var b = Close();
            b.Play(S, D, false);
            Assert.IsFalse(b.Loaded0);
            var beat = b.Play(S, N, false);
            Assert.IsFalse(beat.Fired0);
            Assert.AreEqual(Hurt.None, beat.Hurt1, "it only clicks");
            b.Play(D, X, false);
            Assert.IsTrue(b.Loaded0);
        }

        [Test]
        public void NobodyPassesAnybodyOrLeavesTheCarriage()
        {
            var dice = new System.Random(5);
            var b = Board.Fresh;
            for (int i = 0; i < 20000; i++)
            {
                if (i % 50 == 0) b = b.On(i / 50 % Rules.Carriages);
                b.Hearts0 = b.Hearts1 = 3;
                b.Play((Move)dice.Next(5), (Move)dice.Next(5), dice.Next(4) == 0);
                Assert.GreaterOrEqual(b.Gap, 2);
                Assert.GreaterOrEqual(b.At0, 0);
                Assert.LessOrEqual(b.At1, b.Room * 2);
            }
        }

        [Test]
        public void AKickNeedsToGetThere()
        {
            var b = Board.Fresh;
            var beat = b.Play(K, D, false);
            Assert.AreEqual(Hurt.None, beat.Hurt1);
            Assert.AreEqual(4, b.Gap);
            beat = b.Play(K, D, false);
            Assert.AreEqual(Hurt.Kicked, beat.Hurt1);
            Assert.AreEqual(6, b.Gap, "sent flying");
        }

        [Test]
        public void NobodyDrawsTheLastBreathTogether()
        {
            var b = Close();
            b.Hearts0 = b.Hearts1 = 1;
            var beat = b.Play(K, K, true);
            Assert.IsTrue(beat.Spared);
            Assert.AreEqual((1, 1), (b.Hearts0, b.Hearts1));
        }

        [Test]
        public void PicksThatCannotWorkAreRefused()
        {
            var sim = new TrainSim(1);
            sim.Step(S, X, Dt); sim.Step(S, X, Dt);
            Assert.AreEqual((1, 1), (sim.Picked[0], sim.Picked[1]), "no bullet left, and one switch a turn");
            Assert.AreEqual(2, Count(sim, Happening.Refused));
            sim.Step(D, K, Dt); sim.Step(S, K, Dt);
            Assert.AreEqual((3, 3), (sim.Picked[0], sim.Picked[1]));
            sim.Step(K, K, Dt);
            Assert.AreEqual(D, sim.Plans[0][1], "it stays as it was picked");
            Assert.AreEqual(3, sim.Picked[0]);
        }

        [Test]
        public void ItPlaysOutOnceBothHavePicked()
        {
            var sim = new TrainSim(1);
            for (int i = 0; i < 3; i++) sim.Step(D, N, Dt);
            Run(sim, 2f);
            Assert.AreEqual(Stage.Plan, sim.Stage);
            for (int i = 0; i < 3; i++) sim.Step(N, D, Dt);
            Run(sim, Rules.LockTime + 0.05f);
            Assert.AreEqual(Stage.Show, sim.Stage);
            Run(sim, Rules.ShowTime);
            Assert.AreEqual(1, sim.Turn);
        }

        [Test]
        public void WhoeverPicksNothingStandsThere()
        {
            var sim = new TrainSim(1);
            for (int i = 0; i < 3; i++) sim.Step(i == 0 ? S : i == 1 ? D : S, N, Dt);
            Run(sim, Rules.FirstPlanTime + Rules.ShowTime - 0.1f);
            Assert.AreEqual(1, sim.Board.Hearts1);
        }

        [Test]
        public void ThreeHitsAndItsOver()
        {
            var sim = new TrainSim(1);
            Turn(sim, new[] { S, D, S }, new[] { K, D, K });
            Assert.AreEqual((3, 1), (sim.Board.Hearts0, sim.Board.Hearts1));
            sim.Board.Hearts1 = 1; sim.Board.Loaded0 = true; sim.Board.At0 = 0; sim.Board.At1 = 6;
            Turn(sim, new[] { S, S, S }, new[] { K, K, K });
            Assert.AreEqual(1, sim.Outcome);
        }

        [Test]
        public void CarriagesAreLetGoAndTheRoomShrinks()
        {
            var sim = new TrainSim(1);
            var quiet = new[] { D, D, D };
            for (int i = 0; i < Rules.TurnsEach; i++) Turn(sim, quiet, quiet);
            Assert.AreEqual(1, sim.Carriage);
            Assert.AreEqual(Stage.Plan, sim.Stage);
            Assert.AreEqual(1, sim.Moments.Count(m => m.Kind == Happening.Uncouple));
            for (int i = 0; i < Rules.TurnsEach; i++) Turn(sim, quiet, quiet);
            Assert.AreEqual(2, sim.Carriage);
            Assert.AreEqual(4, sim.Board.Gap, "always in reach on the last one");
            for (int i = 0; i < 4; i++) { Assert.GreaterOrEqual(sim.Tunnel, 0, "a tunnel every turn"); Turn(sim, quiet, quiet); }
            Assert.AreEqual(2, sim.Carriage);
        }

        [Test]
        public void TimeIsUpAtTheEndOfATurn()
        {
            var sim = new TrainSim(1) { Clock = 0.5f };
            sim.Board.Hearts1 = 2;
            Turn(sim, new[] { D, D, D }, new[] { D, D, D });
            Assert.AreEqual(1, sim.Outcome, "the healthier one");
            sim = new TrainSim(1) { Clock = 0.5f };
            Turn(sim, new[] { D, D, D }, new[] { D, D, D });
            Assert.AreEqual(0, sim.Outcome);
            Assert.IsTrue(sim.NextHit);
            Assert.AreEqual((1, 1), (sim.Board.Hearts0, sim.Board.Hearts1));
            Turn(sim, new[] { S, X, D }, new[] { S, X, K });
            Assert.IsTrue(sim.Outcome != 0 || sim.Board.Loaded0 && sim.Board.Loaded1, "and every turn starts with a bullet");
        }

        /// <summary>Plays bots against each other. Returns how many the first won, and tells how it went.</summary>
        static int Match(float one, float two, int rounds, out float seconds, out int[] used)
        {
            int won = 0;
            seconds = 0f; used = new int[5];
            for (int r = 0; r < rounds; r++)
            {
                var sim = new TrainSim(r + 1);
                Brain a = new Brain(sim, 0, one, r * 2 + 1), b = new Brain(sim, 1, two, r * 2 + 2);
                int seen = -1;
                for (int i = 0; i < 60 * 600 && sim.Outcome == 0; i++)
                {
                    sim.Step(a.Think(Dt), b.Think(Dt), Dt);
                    if (sim.Stage != Stage.Show || seen == sim.Turn) continue;
                    seen = sim.Turn;
                    for (int k = 0; k < sim.BeatCount; k++) for (int p = 0; p < 2; p++) used[(int)sim.Beats[k].Move(p)]++;
                }
                Assert.AreNotEqual(0, sim.Outcome, "it ends");
                seconds += sim.Time / rounds;
                if (sim.Outcome == 1) won++;
            }
            return won;
        }

        [Test]
        public void EveryMoveIsWorthUsing()
        {
            int won = Match(1f, 1f, 60, out float seconds, out int[] used);
            float all = used.Sum();
            TestContext.WriteLine($"{won} of 60, {seconds:0} seconds, shoot {used[1] / all:P0} duck {used[2] / all:P0} kick {used[3] / all:P0} switch {used[4] / all:P0}");
            Assert.AreEqual(0, used[0], "bots pick in time");
            for (int m = 1; m < 5; m++) Assert.Greater(used[m] / all, 0.1f, ((Move)m).ToString());
            Assert.That(won, Is.InRange(16, 44), "no side is better");
            Assert.Less(seconds, 180f);
        }

        [Test]
        public void ABetterBotWinsMoreOften()
        {
            int won = Match(1f, 0f, 60, out float seconds, out _);
            TestContext.WriteLine($"hard beats easy {won} of 60, {seconds:0} seconds");
            Assert.Greater(won, 40);
        }
    }
}
