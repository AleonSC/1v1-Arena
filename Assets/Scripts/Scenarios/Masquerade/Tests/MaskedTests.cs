using System.Linq;
using Masked.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Masked.Tests
{
    /// <summary>Compiled only once the Test Framework package is installed (Window → Package Manager).</summary>
    public class MaskedTests
    {
        const float Dt = 1f / 60f;
        static readonly Pad Press = new Pad { Action = true };

        static void Run(BallSim sim, float seconds, Pad a = default, Pad b = default)
        {
            for (float t = 0f; t < seconds && sim.End == Ending.None; t += Dt) sim.Step(a, b, Dt);
        }

        /// <summary>Only the two players, out of reach of everything.</summary>
        static BallSim Alone(int seed = 1)
        {
            var sim = new BallSim(seed);
            for (int i = 0; i < sim.Guests.Length; i++) sim.Guests[i].Gone = i != sim.Seats[0].Guest && i != sim.Seats[1].Guest;
            sim.Of(0).At = new Vector2(-2f, 1f);
            sim.Of(1).At = new Vector2(10.5f, -5.5f);
            sim.Step(default, default, Dt); // hands off the button first
            return sim;
        }

        static Guest Put(BallSim sim, Vector2 at)
        {
            var g = sim.Guests.First(o => o.Gone);
            g.Gone = false; g.At = at;
            return g;
        }

        static void Tap(BallSim sim) { Run(sim, 0.1f, Press); Run(sim, Rules.ActTime + 0.1f); }

        static Vector2 Beside(int station) => Ballroom.Settle(Ballroom.Stations[station].At + Vector2.down * (Ballroom.Stations[station].Solid + 0.6f));

        /// <summary>Two metres apart, player 1 looking at player 2.</summary>
        static BallSim FaceToFace()
        {
            var sim = Alone();
            sim.Of(1).At = sim.Of(0).At + Vector2.right * 2f;
            sim.Of(0).Yaw = 90f; sim.Of(1).Yaw = -90f;
            return sim;
        }

        [Test]
        public void ThePlayersStartApartAndAwayFromTheErrands()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var sim = new BallSim(seed);
                Assert.Greater((sim.Of(0).At - sim.Of(1).At).magnitude, 6f, "seed " + seed);
                for (int p = 0; p < 2; p++) Assert.Less(sim.Listed(Ballroom.StationAt(sim.Of(p).At)), 0, "seed " + seed);
                Assert.AreEqual(Rules.Errands, sim.List.Distinct().Count());
            }
        }

        [Test]
        public void EverybodyStaysOnTheFloorAndIsJustAsFast()
        {
            var sim = new BallSim(3);
            float guests = 0f, player = 0f;
            for (int i = 0; i < 60 * 40; i++)
            {
                sim.Step(new Pad { Move = i / 90 % 2 == 0 ? Vector2.right : Vector2.left }, default, Dt);
                foreach (var g in sim.Guests)
                {
                    if (g.Gone) continue;
                    Assert.IsTrue(Ballroom.Open(g.At, Rules.Body - 0.01f), "at " + g.At);
                    if (g == sim.Of(0)) player = Mathf.Max(player, g.Vel.magnitude); else guests = Mathf.Max(guests, g.Vel.magnitude);
                }
            }
            Assert.AreEqual(player, guests, 0.02f);
        }

        [Test]
        public void AnErrandChimesALittleLater()
        {
            var sim = Alone();
            sim.Of(0).At = Beside(sim.List[0]);
            Tap(sim);
            Assert.AreEqual(0, sim.Seats[0].Count, "not yet");
            Run(sim, Rules.ChimeLate + 0.1f);
            Assert.AreEqual(1, sim.Seats[0].Count);
            Assert.IsTrue(sim.Seats[0].Done[0]);
            Assert.AreEqual(sim.List[0], sim.LastChime);
        }

        [Test]
        public void TheNextErrandHasToWait()
        {
            var sim = Alone();
            sim.Of(0).At = Beside(sim.List[0]);
            Tap(sim); Run(sim, Rules.ChimeLate + 0.1f);
            sim.Of(0).At = Beside(sim.List[1]);
            Tap(sim); Run(sim, Rules.ChimeLate + 0.1f);
            Assert.AreEqual(1, sim.Seats[0].Count, "too soon");
            Run(sim, Rules.LieLow);
            Tap(sim); Run(sim, Rules.ChimeLate + 0.1f);
            Assert.AreEqual(2, sim.Seats[0].Count);
        }

        [Test]
        public void ThreeErrandsWin()
        {
            var sim = Alone();
            for (int i = 0; i < Rules.Errands; i++)
            {
                sim.Of(1).At = Beside(sim.List[i]);
                Run(sim, 0.1f, default, Press); Run(sim, Rules.ActTime + Rules.ChimeLate + Rules.LieLow + 0.3f);
            }
            Assert.AreEqual(Ending.Errands, sim.End);
            Assert.AreEqual(1, sim.Winner);
        }

        [Test]
        public void ABowElsewhereDoesNothing()
        {
            var sim = Alone();
            int other = Enumerable.Range(0, Ballroom.Stations.Length).First(i => sim.Listed(i) < 0);
            sim.Of(0).At = Beside(other);
            Tap(sim); Run(sim, Rules.ChimeLate + 0.1f);
            Assert.AreEqual(0, sim.Chimes);
        }

        [Test]
        public void ShootingYourRivalWins()
        {
            var sim = FaceToFace();
            Run(sim, Rules.HoldTime + Rules.DrawTime + 0.1f, Press);
            Assert.AreEqual(sim.Seats[1].Guest, sim.Of(0).Mark);
            Run(sim, 0.1f);
            Assert.AreEqual(Ending.Caught, sim.End);
            Assert.AreEqual(0, sim.Winner);
        }

        [Test]
        public void ShootingAnybodyElseLoses()
        {
            var sim = FaceToFace();
            sim.Of(1).At = new Vector2(10f, -5f);
            Put(sim, sim.Of(0).At + Vector2.right * 1.5f);
            Run(sim, Rules.HoldTime + Rules.DrawTime + 0.05f, Press); Run(sim, 0.1f);
            Assert.AreEqual(Ending.WrongGuest, sim.End);
            Assert.AreEqual(1, sim.Winner);
        }

        [Test]
        public void BothAtOnceIsADraw()
        {
            var sim = FaceToFace();
            Run(sim, Rules.HoldTime + Rules.DrawTime + 0.1f, Press, Press); Run(sim, 0.1f);
            Assert.AreEqual(Ending.Caught, sim.End);
            Assert.AreEqual(-1, sim.Winner);
        }

        [Test]
        public void LettingGoEarlyPutsItAway()
        {
            var sim = FaceToFace();
            Run(sim, Rules.HoldTime + 0.5f, Press);
            Assert.Greater(sim.Of(0).Gun, 0f);
            Run(sim, 0.1f);
            Assert.AreEqual(0f, sim.Of(0).Gun);
            Run(sim, Rules.HoldTime + 0.5f, Press);
            Assert.AreEqual(0f, sim.Of(0).Gun, "not again straight away");
            Assert.AreEqual(Ending.None, sim.End);
        }

        [Test]
        public void WhoeverStandsInTheWayIsCircled()
        {
            var sim = FaceToFace();
            sim.Of(1).At = sim.Of(0).At + Vector2.right * 4f;
            Run(sim, Rules.HoldTime + 0.5f, Press);
            Assert.AreEqual(sim.Seats[1].Guest, sim.Of(0).Mark);
            // The pistol follows the rival, whoever steps in between.
            var g = Put(sim, sim.Of(0).At + Vector2.right * 2f);
            sim.Step(Press, default, Dt);
            Assert.AreEqual(g, sim.Guests[sim.Of(0).Mark]);
            Assert.AreEqual(sim.Seats[1].Guest, sim.Of(0).Aim);
        }

        [Test]
        public void HoldingTheButtonFromBeforeTheStartDoesNothing()
        {
            var sim = new BallSim(4);
            Run(sim, 2f, Press);
            Assert.AreEqual(0f, sim.Of(0).Gun);
        }

        [Test]
        public void GuestsGoHomeButPlayersDont()
        {
            for (int seed = 0; seed < 5; seed++)
            {
                var sim = new BallSim(seed);
                Run(sim, Rules.Seconds - 0.5f);
                Assert.IsFalse(sim.Of(0).Leaving || sim.Of(1).Leaving);
                Assert.That(sim.Guests.Count(g => !g.Gone), Is.InRange(Rules.StayToTheEnd, Rules.StayToTheEnd + 3), "seed " + seed);
            }
        }

        [Test]
        public void MoreErrandsWinAtMidnight()
        {
            var sim = Alone();
            Run(sim, Rules.Seconds + 1f);
            Assert.AreEqual(Ending.Midnight, sim.End);
            Assert.AreEqual(-1, sim.Winner);
            sim = Alone();
            sim.Of(1).At = Beside(sim.List[2]);
            Run(sim, 0.1f, default, Press); Run(sim, Rules.Seconds + 1f);
            Assert.AreEqual(1, sim.Winner);
        }

        [Test]
        public void TheBotHasNoIdeaUntilSomethingHappens()
        {
            for (int seed = 0; seed < 10; seed++)
            {
                var sim = new BallSim(seed);
                var bot = new Brain(sim, 1, 1f, seed);
                for (float t = 0f; t < 8f && sim.Chimes == 0; t += Dt) sim.Step(default, bot.Think(Dt), Dt);
                Assert.Less(bot.Sure(out _), 0.05f, "one in twenty-nine, seed " + seed);
            }
        }

        [Test]
        public void BotsFinishTheirGames([Values(0f, 0.5f, 1f)] float skill)
        {
            int decided = 0;
            for (int seed = 0; seed < 12; seed++)
            {
                var sim = new BallSim(seed);
                Brain a = new Brain(sim, 0, skill, seed + 50), b = new Brain(sim, 1, skill, seed + 90);
                for (float t = 0f; t < Rules.Seconds + 1f && sim.End == Ending.None; t += Dt) sim.Step(a.Think(Dt), b.Think(Dt), Dt);
                if (sim.Winner >= 0) decided++;
            }
            Assert.Greater(decided, 8);
        }
    }
}
