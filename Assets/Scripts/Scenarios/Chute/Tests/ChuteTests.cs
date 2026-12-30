using System.Linq;
using Chute.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Chute.Tests
{
    /// <summary>The rules of Golden Parachute, without a scene. See README "Tests".</summary>
    public class ChuteTests
    {
        const float Dt = 1f / 60f;
        static readonly Pad Grab = new Pad { Grab = true };

        /// <summary>In the middle of the fall, both level, nothing around, and nothing turning up.</summary>
        static ChuteSim Air(float apart = 10f, int holder = -1, int buckles = 0, int seed = 3)
        {
            var sim = new ChuteSim(seed) { Quiet = true };
            sim.Jump();
            sim.Time = 10f;
            for (int p = 0; p < 2; p++)
            {
                var d = sim.Divers[p];
                d.At = new Vector3(p == 0 ? -apart / 2f : apart / 2f, 2000f, 0f);
                d.Going = new Vector3(0f, -46f, 0f);
                d.Yaw = p == 0 ? 90f : -90f;
                d.LungeWait = 0f;
            }
            sim.Holder = holder; sim.Buckles = buckles;
            sim.Pack = holder >= 0 ? sim.Divers[holder].At : new Vector3(0f, 1900f, 0f);
            sim.PackGoing = new Vector3(0f, -54f, 0f);
            return sim;
        }

        static void Run(ChuteSim sim, float seconds, Pad a = default, Pad b = default) { for (int n = Mathf.RoundToInt(seconds * 60f); n > 0; n--) sim.Step(a, b, Dt); }
        static bool Told(ChuteSim sim, Happening what) => Enumerable.Range(0, Mathf.Min(sim.Moments.Count, ChuteSim.Kept)).Any(n => sim.Moments[n].Kind == what);

        [Test]
        public void TheParachuteGoesFirstAndCanBeCaughtBySomebodyWhoDives()
        {
            var sim = new ChuteSim(1) { Quiet = true };
            sim.Jump();
            Assert.Less(sim.Pack.y, sim.Divers[0].At.y - 40f);
            float t = 0f;
            for (; t < 30f && sim.Holder < 0; t += Dt)
            {
                var d = sim.Divers[0];
                Vector3 to = sim.Pack - d.At, ahead = ChuteSim.Way(d.Yaw), right = new Vector3(ahead.z, 0f, -ahead.x);
                sim.Step(new Pad { Dive = to.y < -4f, Move = Vector2.ClampMagnitude(new Vector2(Vector3.Dot(to, right), Vector3.Dot(to, ahead)) * 0.3f, 1f) }, default, Dt);
            }
            Assert.AreEqual(0, sim.Holder);
            Assert.That(t, Is.InRange(3f, 14f));
            Assert.IsTrue(Told(sim, Happening.Caught));
        }

        [Test]
        public void NobodyIsShovedStraightOutOfThePlane()
        {
            var sim = new ChuteSim(1) { Quiet = true };
            for (float t = 0f; t < Rules.FirstLunge - 0.1f; t += Dt) sim.Step(Grab, default, Dt);
            Assert.IsFalse(Told(sim, Happening.Lunged));
            for (float t = 0f; t < 0.2f; t += Dt) sim.Step(Grab, default, Dt);
            Assert.IsTrue(Told(sim, Happening.Lunged));
        }

        [Test]
        public void DivingFallsFasterThanSpreadingOut()
        {
            var sim = Air();
            Run(sim, 2f, new Pad { Dive = true });
            Assert.Less(sim.Divers[0].At.y, sim.Divers[1].At.y - 30f);
        }

        [Test]
        public void MovesGoByTheCamera()
        {
            var sim = Air(40f);
            sim.Holder = 1; // 0 looks at 1, along +x
            float x = sim.Divers[0].At.x, z = sim.Divers[0].At.z;
            Run(sim, 1f, new Pad { Move = new Vector2(1f, 0f) });
            Assert.Less(sim.Divers[0].At.z, z - 5f, "right, seen along +x, is -z");
            Assert.AreEqual(x, sim.Divers[0].At.x, 3f);
        }

        [Test]
        public void NobodyIsBlownFurtherThanTheWindAllows()
        {
            var sim = Air();
            sim.Holder = 1;
            Run(sim, 15f, new Pad { Move = new Vector2(0f, -1f) }, new Pad { Move = new Vector2(0f, -1f) });
            foreach (var d in sim.Divers) Assert.Less(ChuteSim.Flat(d.At).magnitude, Rules.Wide + 15f);
        }

        // ---------------------------------------------------------------- having it

        [Test]
        public void FourBucklesOpenItEarly()
        {
            var sim = Air(300f, 0);
            Run(sim, Rules.Fasten + 0.1f);
            Assert.AreEqual(1, sim.Buckles);
            Run(sim, Rules.Fasten * 3f + 0.2f);
            Assert.AreEqual(0, sim.Winner);
            Assert.IsTrue(sim.Phase >= Phase.Open);
            Assert.Greater(sim.Divers[0].At.y, Rules.Line);
        }

        [Test]
        public void WhoeverHasItAtTheLineWins()
        {
            var sim = Air(100f, 1);
            foreach (var d in sim.Divers) d.At.y = Rules.Line + 60f;
            Run(sim, 2f);
            Assert.AreEqual(1, sim.Winner);
            Assert.IsTrue(Told(sim, Happening.Opened));
            Run(sim, Rules.OpenTime + Rules.LandTime + 0.5f);
            Assert.AreEqual(Phase.Done, sim.Phase);
        }

        [Test]
        public void WithoutItBothHitTheGround()
        {
            var sim = Air();
            foreach (var d in sim.Divers) d.At.y = Rules.TooLow + 20f;
            sim.Pack.y = Rules.TooLow + 250f;
            Run(sim, 2f);
            Assert.AreEqual(-1, sim.Winner);
            Assert.AreEqual(Phase.Land, sim.Phase);
        }

        // ---------------------------------------------------------------- taking it

        [Test]
        public void ALungeGrabsWhoeverHasIt()
        {
            var sim = Air(8f, 1);
            sim.Step(Grab, default, Dt);
            Assert.AreEqual(Doing.Lunge, sim.Divers[0].Now);
            Run(sim, 0.5f);
            Assert.AreEqual(0, sim.Grabber);
            Assert.AreEqual(Doing.Tug, sim.Divers[1].Now);
        }

        [Test]
        public void ARollInTimeGetsOutOfIt()
        {
            var sim = Air(9f, 1);
            sim.Step(Grab, default, Dt);
            Run(sim, 0.05f);
            sim.Step(default, Grab, Dt);
            Run(sim, 0.4f);
            Assert.AreEqual(-1, sim.Grabber);
            Assert.AreEqual(1, sim.Holder);
        }

        /// <summary>Both tug so many times a second.</summary>
        static void Tug(ChuteSim sim, float a, float b)
        {
            float x = 0f, y = 0f;
            for (int n = 0; n < 300 && sim.Grabber >= 0; n++)
            {
                x += a * Dt; y += b * Dt;
                bool p = x >= 1f, q = y >= 1f;
                if (p) x -= 1f;
                if (q) y -= 1f;
                sim.Step(new Pad { Grab = p }, new Pad { Grab = q }, Dt);
            }
        }

        static ChuteSim Struggling(int buckles)
        {
            var sim = Air(4f, 1, buckles);
            sim.Step(Grab, default, Dt);
            Run(sim, 0.4f);
            Assert.AreEqual(0, sim.Grabber);
            return sim;
        }

        [Test]
        public void ARollThatWasInTimeOnTheJoinersScreenStillCounts()
        {
            // They are told of the lunge a tenth of a second after it, and so their roll is late as well.
            var sim = Struggling(2);
            sim.Step(default, new Pad { Grab = true, InTime = true }, Dt);
            Assert.AreEqual(-1, sim.Grabber);
            Assert.AreEqual((1, 2), (sim.Holder, sim.Buckles));
            Assert.AreEqual((Doing.Tumble, Doing.Roll), (sim.Divers[0].Now, sim.Divers[1].Now));
            Assert.IsTrue(Told(sim, Happening.Whiffed));
            // But not forever.
            sim = Struggling(2);
            Run(sim, Rules.RollLate);
            sim.Step(default, new Pad { Grab = true, InTime = true }, Dt);
            Assert.AreEqual(0, sim.Grabber);
        }

        [Test]
        public void WhoTugsFasterGetsIt()
        {
            var sim = Struggling(0);
            Tug(sim, 7f, 4f);
            Assert.AreEqual(0, sim.Holder);
            Assert.AreEqual(Doing.Tumble, sim.Divers[1].Now);
            sim = Struggling(0);
            Tug(sim, 3f, 7f);
            Assert.AreEqual(1, sim.Holder);
            Assert.AreEqual(Doing.Tumble, sim.Divers[0].Now);
        }

        [Test]
        public void WhoeverWinsCanGoOnHammeringForAMomentAndStillHasTheirRoll()
        {
            var sim = Struggling(2);
            Tug(sim, 0f, 9f);
            Assert.AreEqual((-1, 1), (sim.Grabber, sim.Holder));
            for (int n = 0; n < 20; n++) sim.Step(default, new Pad { Grab = n % 6 == 0 }, Dt);
            Assert.IsFalse(Told(sim, Happening.Rolled));
            Run(sim, Rules.RollSoon);
            sim.Step(default, Grab, Dt);
            Assert.IsTrue(Told(sim, Happening.Rolled));
        }

        [Test]
        public void WithEqualThumbsItTakesABuckleToHoldOnToIt()
        {
            var sim = Struggling(0);
            Tug(sim, 5f, 5f);
            Assert.AreEqual(0, sim.Holder);
            sim = Struggling(2);
            Tug(sim, 5f, 5f);
            Assert.AreEqual(1, sim.Holder);
            Assert.AreEqual(1, sim.Buckles, "holding on costs one");
        }

        [Test]
        public void TakingItUndoesEveryBuckle()
        {
            var sim = Struggling(1);
            Tug(sim, 12f, 0f);
            Assert.AreEqual(0, sim.Holder);
            Assert.AreEqual(0, sim.Buckles);
        }

        [Test]
        public void HoldingTheButtonDownIsWorthNoMoreThanAFastThumb()
        {
            var sim = Struggling(0);
            float before = sim.Tug;
            Run(sim, Rules.TugReady - 0.1f - (Rules.TugTime - sim.TugLeft), Grab);
            Assert.AreEqual(before, sim.Tug, "both get a moment to see what's going on");
            Run(sim, 0.1f);
            Run(sim, 0.35f, Grab);
            Assert.Greater(sim.Tug, before);
            Assert.LessOrEqual(sim.Tug - before, Rules.Pull * 6.01f);
        }

        [Test]
        public void BothCatchingItAtOnceIsAFairFight()
        {
            var sim = Air(2f);
            sim.Pack = new Vector3(0f, 2000f, 0f); sim.PackGoing = new Vector3(0f, -46f, 0f);
            sim.Step(default, default, Dt);
            Assert.IsTrue(sim.Even);
            Assert.AreEqual(0f, sim.Tug, 0.001f);
            Tug(sim, 3f, 6f);
            Assert.AreEqual(1, sim.Holder);
        }

        [Test]
        public void ALungeWithoutTheParachuteShovesTheOther()
        {
            var sim = Air(6f);
            sim.Step(default, Grab, Dt);
            Run(sim, 0.4f);
            Assert.IsTrue(Told(sim, Happening.Shoved));
            Assert.AreEqual(Doing.Tumble, sim.Divers[0].Now);
        }

        // ---------------------------------------------------------------- things in the way

        static void Under(ChuteSim sim, int who, Kind kind) => sim.Add(kind, sim.Divers[who].At + Vector3.down * 20f, Vector3.zero, 0f);

        [Test]
        public void AHitCostsABuckleOrTheParachute()
        {
            var sim = Air(100f, 0, 1);
            Under(sim, 0, Kind.Piano);
            Run(sim, 0.6f);
            Assert.AreEqual(0, sim.Holder);
            Assert.AreEqual(0, sim.Buckles);
            Assert.AreEqual(Doing.Tumble, sim.Divers[0].Now);
            Run(sim, 1.5f);
            Under(sim, 0, Kind.Cow);
            Run(sim, 0.45f);
            Assert.AreEqual(-1, sim.Holder);
            Assert.IsTrue(Told(sim, Happening.Lost));
        }

        [Test]
        public void AHitEndsTheStruggleForTheOther()
        {
            var sim = Struggling(0);
            sim.Add(Kind.Couch, sim.Divers[1].At + Vector3.down * 0.5f + (sim.Divers[1].At - sim.Divers[0].At).normalized * 2.4f, sim.Divers[1].Going, 0f);
            sim.Step(default, default, Dt);
            Assert.AreEqual(-1, sim.Grabber);
            Assert.AreEqual(0, sim.Holder);
            Assert.AreEqual(Doing.Tumble, sim.Divers[1].Now);
        }

        [Test]
        public void BalloonsBounceAndCostNothing()
        {
            var sim = Air(100f, 0, 2);
            sim.Add(Kind.Balloon, sim.Divers[0].At + Vector3.down * 25f, Vector3.zero, 0f);
            Run(sim, 0.8f);
            Assert.IsTrue(Told(sim, Happening.Bounced));
            Assert.AreEqual(2, sim.Buckles);
            Assert.AreEqual(0, sim.Holder);
        }

        [Test]
        public void TheOneThatComesAtYouCanStillBeDodged()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var sim = Air(80f, 0, 1);
                var t = sim.Add(Kind.Piano, sim.Divers[0].At + Vector3.down * Rules.Ahead + new Vector3(9f, 0f, 9f), new Vector3(0f, -10f, 0f), 0f);
                t.For = 1;
                for (int n = 0; n < 600 && t.For > 0; n++) sim.Step(default, default, Dt);
                Assert.Less(ChuteSim.Flat(t.At - sim.Divers[0].At).magnitude, 3f, "it's on its way to them");
                Run(sim, 2f, new Pad { Move = new Vector2(side, 0f) });
                Assert.IsFalse(Told(sim, Happening.Hit));
            }
        }

        // ---------------------------------------------------------------- whole games

        static ChuteSim Play(int seed, float a, float b, float most = 120f)
        {
            var sim = new ChuteSim(seed);
            Brain x = new Brain(sim, 0, a, seed * 2 + 1), y = new Brain(sim, 1, b, seed * 2 + 2);
            for (float t = 0f; t < most && sim.Phase != Phase.Done; t += Dt)
            {
                sim.Step(x.Think(Dt), y.Think(Dt), Dt);
                Assert.IsFalse(float.IsNaN(sim.Pack.x + sim.Divers[0].At.x + sim.Divers[1].At.y));
                Assert.LessOrEqual(sim.Things.Count, Rules.Most);
            }
            return sim;
        }

        [Test]
        public void EveryGameComesToAnEnd()
        {
            for (int seed = 0; seed < 40; seed++) Assert.AreEqual(Phase.Done, Play(seed, 0.5f, seed % 3 / 2f).Phase, "seed " + seed);
        }

        [Test]
        public void NeitherSideIsBetter()
        {
            int first = 0, games = 240;
            for (int seed = 0; seed < games; seed++) if (Play(seed + 500, 0.5f, 0.5f).Winner == 0) first++;
            Assert.That(first, Is.InRange(games * 0.38f, games * 0.62f));
        }

        [Test]
        public void AGoodBotBeatsAPoorOne()
        {
            int won = 0;
            for (int seed = 0; seed < 40; seed++) if (Play(seed, seed % 2 == 0 ? 1f : 0f, seed % 2 == 0 ? 0f : 1f).Winner == seed % 2) won++;
            Assert.GreaterOrEqual(won, 32);
        }

        [Test]
        public void TheSameSeedIsTheSameGame()
        {
            ChuteSim a = Play(11, 1f, 0.5f), b = Play(11, 1f, 0.5f);
            Assert.AreEqual(a.Time, b.Time);
            Assert.AreEqual(a.Winner, b.Winner);
            Assert.AreEqual(a.Moments.Count, b.Moments.Count);
        }
    }
}
