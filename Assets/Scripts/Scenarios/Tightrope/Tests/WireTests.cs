using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Wire.Sim;

namespace Wire.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class WireTests
    {
        const float Dt = 1f / 60f;
        static readonly Pad Left = new Pad { Left = true }, Right = new Pad { Right = true };
        static readonly Pad BlockLeft = new Pad { BlockLeft = true }, BlockRight = new Pad { BlockRight = true };

        static void Run(WireSim sim, float seconds, Pad a = default, Pad b = default)
        {
            for (float t = 0f; t < seconds - 0.001f; t += Dt) sim.Step(a, b, Dt);
        }

        /// <summary>The two of them within reach, standing still.</summary>
        static WireSim FaceToFace(float gap = 1.7f, int seed = 1)
        {
            var sim = new WireSim(seed);
            foreach (var w in sim.Walkers) w.Along = (Rules.Length - gap) * 0.5f;
            return sim;
        }

        static int Count(WireSim sim, Happening kind) => sim.Moments.Take(sim.MomentCount).Count(m => m.Kind == kind);

        [Test]
        public void StandingStillIsSafe()
        {
            var sim = new WireSim(3);
            Run(sim, 20f);
            foreach (var w in sim.Walkers) Assert.Less(Mathf.Abs(w.Lean), Rules.Steady, "lean");
        }

        [Test]
        public void EverybodyWalksUpToTheOtherAndNoFurther([Values(0, 1)] int who)
        {
            var sim = new WireSim(3);
            var go = new Pad { Move = Vector2.up };
            for (int i = 0; i < 60 * 14; i++)
            {
                var w = sim.Walkers[who];
                var pad = go;
                pad.Move.x = w.Lean + w.Tilt * 0.2f > 5f ? -1f : w.Lean + w.Tilt * 0.2f < -5f ? 1f : 0f;
                sim.Step(who == 0 ? pad : default, who == 1 ? pad : default, Dt);
                Assert.GreaterOrEqual(sim.Gap, Rules.Near - 0.001f);
            }
            Assert.Less(sim.Gap, Rules.Near + Rules.Pace, "got there");
            Assert.Less(Mathf.Abs(sim.Walkers[who].Speed), 0.3f, "stands still again");
        }

        [Test]
        public void NobodyBacksOffTheRope()
        {
            var sim = new WireSim(3);
            Run(sim, 3f, new Pad { Move = Vector2.down });
            Assert.GreaterOrEqual(sim.Walkers[0].Along, Rules.End);
        }

        /// <summary>A left click strikes the side on the clicker's left, which is the rival's right, and tips them to their left.</summary>
        [Test]
        public void AHitTipsTheRivalAwayFromIt([Values(0, 1)] int who, [Values(false, true)] bool right)
        {
            var sim = FaceToFace();
            var pad = right ? Right : Left;
            sim.Step(who == 0 ? pad : default, who == 1 ? pad : default, Dt);
            Run(sim, Rules.Contact + 0.2f);
            Assert.AreEqual(1, Count(sim, Happening.Hit));
            var rival = sim.Walkers[1 - who];
            Assert.AreEqual(right ? 1 : -1, (int)Mathf.Sign(rival.Lean), "which way the rival tips");
            Assert.Greater(Mathf.Abs(rival.Lean), 6f, "how far");
            Assert.AreEqual(right ? -1 : 1, rival.HurtSide);
            Assert.Less(Mathf.Abs(sim.Walkers[who].Lean), 3f, "it hardly bothers the one who swung");
        }

        [Test]
        public void TheOppositeKeySavesYouAndDoingNothingDoesNot([Values(-1, 0, 1)] int key)
        {
            var sim = FaceToFace();
            sim.Step(Left, default, Dt);
            Run(sim, Rules.Contact + 0.25f); // time to notice
            var rival = sim.Walkers[1]; // tips to their left now
            for (int i = 0; i < 180 && rival.Up; i++)
                sim.Step(default, new Pad { Move = new Vector2(rival.Lean < -5f ? key : 0f, 0f) }, Dt);
            Assert.AreEqual(key == 1, rival.Up);
            Run(sim, Rules.Together + 0.1f);
            Assert.AreEqual(key == 1 ? 0 : 1, sim.Outcome);
        }

        [Test]
        public void SticksOnTheSameSideOfTheRopeClash([Values(0f, 0.1f, 0.22f)] float late)
        {
            var sim = FaceToFace();
            sim.Step(Left, default, Dt);
            Run(sim, late);
            sim.Step(default, Right, Dt); // they face each other: my left is their right
            Run(sim, 1f);
            Assert.AreEqual(1, Count(sim, Happening.Clash));
            Assert.AreEqual(0, Count(sim, Happening.Hit));
            foreach (var w in sim.Walkers) Assert.Less(Mathf.Abs(w.Lean), 2f, "nobody is pushed");
        }

        [Test]
        public void SticksOnOppositeSidesBothHit()
        {
            var sim = FaceToFace();
            sim.Step(Left, Left, Dt);
            Run(sim, 0.5f);
            Assert.AreEqual(2, Count(sim, Happening.Hit));
        }

        [Test]
        public void TooLateToClashIsAHit()
        {
            var sim = FaceToFace();
            sim.Step(Left, default, Dt);
            Run(sim, Rules.Contact - 0.03f);
            sim.Step(default, Right, Dt);
            Run(sim, 0.2f);
            Assert.AreEqual(1, Count(sim, Happening.Hit));
            Assert.AreEqual(0, Count(sim, Happening.Clash));
        }

        [Test]
        public void OutOfReachItOnlyThrowsTheSwingerOff()
        {
            var sim = FaceToFace(2.4f);
            sim.Step(Left, default, Dt);
            Run(sim, 0.6f);
            Assert.AreEqual(1, Count(sim, Happening.Whiff));
            Assert.Greater(Mathf.Abs(sim.Walkers[0].Lean), Mathf.Abs(sim.Walkers[1].Lean));
        }

        /// <summary>They face each other: a swing to the left comes at the rival's right.</summary>
        [Test]
        public void ABlockStopsWhatComesFromThatSideOnly([Values(0, 1)] int who, [Values(false, true)] bool swingRight, [Values(false, true)] bool blockRight)
        {
            var sim = FaceToFace();
            Pad swing = swingRight ? Right : Left, block = blockRight ? BlockRight : BlockLeft;
            sim.Step(who == 0 ? swing : block, who == 1 ? swing : block, Dt);
            Run(sim, 0.5f, who == 1 ? block : default, who == 0 ? block : default);
            bool stopped = swingRight != blockRight;
            Assert.AreEqual(stopped ? 1 : 0, Count(sim, Happening.Block));
            Assert.AreEqual(stopped ? 0 : 1, Count(sim, Happening.Hit));
            float lean = Mathf.Abs(sim.Walkers[1 - who].Lean);
            if (stopped) Assert.Less(lean, 5f, "hardly bothers them");
            else Assert.Greater(lean, 6f, "tips them");
        }

        [Test]
        public void ABlockHasToBeUpInTime([Values(0.1f, 0.2f, 0.34f)] float late)
        {
            var sim = FaceToFace();
            sim.Step(Left, default, Dt);
            Run(sim, late);
            Run(sim, 0.4f, default, BlockRight);
            Assert.AreEqual(late < 0.3f ? 1 : 0, Count(sim, Happening.Block));
            Assert.AreEqual(late < 0.3f ? 0 : 1, Count(sim, Happening.Hit));
        }

        [Test]
        public void ChangingSidesTakesTimeAndTheLastOnePressedCounts()
        {
            var sim = FaceToFace();
            var w = sim.Walkers[0];
            Run(sim, 0.2f, BlockLeft);
            Assert.IsTrue(w.Blocks);
            Assert.AreEqual(-1, w.Guard);
            var both = new Pad { BlockLeft = true, BlockRight = true };
            Run(sim, Rules.GuardUp * 1.5f, both);
            Assert.IsFalse(w.Blocks, "on its way over");
            Run(sim, Rules.GuardUp, both);
            Assert.IsTrue(w.Blocks);
            Assert.AreEqual(1, w.Guard);
            Run(sim, 0.3f, BlockLeft);
            Assert.AreEqual(-1, w.Guard, "let go of the right one");
            Run(sim, 0.2f);
            Assert.AreEqual(0, w.Guard);
        }

        [Test]
        public void ASwingOpensTheBlock()
        {
            var sim = FaceToFace(4f);
            Run(sim, 0.2f, BlockLeft);
            sim.Step(new Pad { BlockLeft = true, Right = true }, default, Dt);
            Assert.IsFalse(sim.Walkers[0].Blocks);
            Run(sim, Rules.SwingTime - 0.05f, BlockLeft);
            Assert.IsFalse(sim.Walkers[0].Blocks, "still swinging");
            Run(sim, 0.25f, BlockLeft);
            Assert.IsTrue(sim.Walkers[0].Blocks, "back up by itself");
        }

        [Test]
        public void NobodyCanHideBehindABlock([Values(false, true)] bool right)
        {
            var sim = FaceToFace(4f);
            Run(sim, 1f, right ? BlockRight : BlockLeft);
            Assert.Less(Mathf.Abs(sim.Walkers[0].Lean), Rules.Steady + 3f, "a moment is fine");
            Run(sim, 5f, right ? BlockRight : BlockLeft);
            Assert.AreEqual(2, sim.Outcome);
            Assert.AreEqual(right ? 1 : -1, (int)Mathf.Sign(sim.Walkers[0].Lean), "it tips them to the side they hold it on");
        }

        [Test]
        public void SwingingAloneNeverTopplesYou()
        {
            var sim = FaceToFace(6f);
            for (int i = 0; i < 60 * 15; i++) sim.Step(Left, default, Dt); // as fast as it goes, always the same side
            Assert.IsTrue(sim.Walkers[0].Up);
        }

        [Test]
        public void AClickJustBeforeASwingIsOverStillCounts()
        {
            var sim = FaceToFace(4f);
            sim.Step(Left, default, Dt);
            Run(sim, Rules.SwingTime - 0.1f);
            sim.Step(Right, default, Dt);
            Run(sim, 0.2f);
            Assert.AreEqual(2, Count(sim, Happening.Swing));
        }

        [Test]
        public void WhenTimeRunsOutTheOneFurtherAlongWins()
        {
            var sim = FaceToFace();
            sim.Walkers[1].Along += 0.3f;
            sim.Clock = 0.05f;
            Run(sim, 0.2f);
            Assert.AreEqual(2, sim.Outcome);
        }

        [Test]
        public void FallingTogetherIsADraw()
        {
            var sim = FaceToFace();
            sim.Walkers[0].Lean = Rules.FallAt; sim.Walkers[1].Lean = Rules.FallAt - 1f; sim.Walkers[1].Tilt = 40f;
            Run(sim, 0.5f);
            Assert.AreEqual(3, sim.Outcome);
        }

        [Test]
        public void TheOneStillStandingStaysUp()
        {
            var sim = FaceToFace();
            sim.Walkers[0].Lean = Rules.FallAt; sim.Walkers[1].Lean = 30f; sim.Walkers[1].Tilt = -20f;
            Run(sim, 4f);
            Assert.AreEqual(2, sim.Outcome);
            Assert.IsTrue(sim.Walkers[1].Up);
            Assert.Less(Mathf.Abs(sim.Walkers[1].Lean), 2f);
        }

        [Test]
        public void ABetterBotWinsMoreAndRoundsEnd()
        {
            int better = 0, over = 0;
            const int rounds = 120;
            for (int n = 0; n < rounds; n++)
            {
                var sim = new WireSim(n);
                Brain easy = new Brain(sim, n % 2, 0.1f, n + 1), hard = new Brain(sim, 1 - n % 2, 0.9f, n + 2);
                for (int i = 0; i < 60 * 95 && sim.Outcome == 0; i++)
                {
                    Pad e = easy.Think(Dt), h = hard.Think(Dt);
                    sim.Step(n % 2 == 0 ? e : h, n % 2 == 0 ? h : e, Dt);
                }
                if (sim.Outcome != 0) over++;
                if (sim.Outcome == 2 - n % 2) better++;
            }
            Assert.AreEqual(rounds, over);
            Assert.Greater(better, rounds * 0.7f);
        }
    }
}
