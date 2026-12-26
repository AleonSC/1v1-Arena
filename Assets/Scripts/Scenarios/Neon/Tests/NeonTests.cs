using System.Collections.Generic;
using System.Linq;
using Neon.Sim;
using NUnit.Framework;
using UnityEngine;
using Is = Neon.Sim.Is;

namespace Neon.Tests
{
    public class NeonTests
    {
        const float Dt = Rules.Frame;
        static readonly Stick Still = default, Hold = new Stick { Dodge = true };
        static Stick Go(float x, float y, bool dodge = false) => new Stick { Move = new Vector2(x, y), Dodge = dodge };

        /// <summary>A game in which no ball lies about, both in the middle of their halves.</summary>
        static Game Bare(int seed = 3)
        {
            var g = new Game(seed);
            for (int k = 0; k < g.Balls.Length; k++) { g.Balls[k].State = Is.Away; g.Balls[k].Stay = 1e6f; }
            return g;
        }

        /// <summary>Something thrown by player 2 that gets to a spot in so many seconds, straight up the court.</summary>
        static void Incoming(Game g, Vector3 to, float after, float speed = 20f, int left = 0) =>
            g.Balls[0] = new Ball { State = Is.Live, Who = 1, Left = left, Vel = Vector3.back * speed, Pos = to + Vector3.forward * speed * after };

        static void Give(Game g, int who, int k)
        {
            g.Balls[k] = new Ball { State = Is.Held, Who = who, Side = who };
            g.R[who].Ball = k;
        }

        static List<Sim.Event> Run(Game g, float seconds, System.Func<int, Stick> a = null, System.Func<int, Stick> b = null)
        {
            var all = new List<Sim.Event>();
            for (int n = 0; n < Mathf.RoundToInt(seconds / Dt); n++)
            {
                g.Step(a != null ? a(n) : Still, b != null ? b(n) : Still);
                all.AddRange(g.Events);
                g.Events.Clear();
            }
            return all;
        }

        static int Count(List<Sim.Event> all, Ev kind, int who = -1) => all.Count(e => e.Kind == kind && (who < 0 || e.Who == who));
        static Vector3 Chest(Game g, int who) => g.Poses[who].Heart;

        // ---------------------------------------------------------------- walls

        [Test]
        public void BallsComeOffTheWallsAtTheAngleTheyMetThem()
        {
            Vector3 pos = new Vector3(3f, 2f, 0f), vel = new Vector3(12f, 0f, 9f);
            int met = 0;
            for (int n = 0; n < 10 && met == 0; n++) met = Court.Fly(ref pos, ref vel, Dt, out _, out var normal);
            Assert.AreEqual(1, met);
            Assert.AreEqual(-12f, vel.x, 1e-3f);
            Assert.AreEqual(9f, vel.z, 1e-3f);
        }

        [Test]
        public void NoBallGetsOut()
        {
            var dice = new System.Random(4);
            float Any(float a) => (float)(dice.NextDouble() * 2 - 1) * a;
            for (int n = 0; n < 200; n++)
            {
                Vector3 pos = Court.Inside(new Vector3(Any(5f), Any(5f), Any(9f))), vel = new Vector3(Any(33f), Any(33f), Any(33f));
                for (int k = 0; k < 60; k++)
                {
                    Court.Fly(ref pos, ref vel, Dt, out _, out _);
                    Assert.IsTrue(Mathf.Abs(pos.x) < Rules.HalfWide && pos.y > 0f && pos.y < Rules.High && Mathf.Abs(pos.z) < Rules.HalfLong);
                }
            }
        }

        [Test]
        public void AimingAtSomebodyInAWallHitsThemOffThatWall([Values(0, 1, 2, 3)] int wall)
        {
            Vector3 from = new Vector3(0.5f, 1.5f, -5f), spot = new Vector3(-0.8f, 1.2f, 5f);
            float off = Court.Near(from, (Court.Mirrored(spot, wall) - from).normalized, 1, spot, out int walls, out _);
            Assert.Less(off, 0.01f);
            Assert.AreEqual(1, walls);
        }

        [Test]
        public void ItGoesOutAfterItsWalls()
        {
            var g = Bare();
            g.Balls[0] = new Ball { State = Is.Live, Who = 0, Left = 3, Pos = new Vector3(0f, 4f, 6f), Vel = new Vector3(20f, 0f, 0f) };
            var all = Run(g, 3f);
            Assert.AreEqual(3, Count(all, Ev.Bounce));
            Assert.AreEqual(1, Count(all, Ev.Fizz));
            Assert.AreNotEqual(Is.Live, g.Balls[0].State);
        }

        [Test]
        public void EveryWallMakesItFaster()
        {
            var g = Bare();
            g.Balls[0] = new Ball { State = Is.Live, Who = 0, Left = 2, Pos = new Vector3(0f, 4f, 6f), Vel = new Vector3(20f, 0f, 0f) };
            Run(g, 0.3f);
            Assert.AreEqual(20f * Rules.Livelier, g.Balls[0].Vel.magnitude, 0.01f);
        }

        // ---------------------------------------------------------------- hits

        [Test]
        public void ItHitsWhoeverStandsThere()
        {
            var g = Bare();
            Incoming(g, Chest(g, 0), 0.4f);
            var all = Run(g, 0.6f);
            Assert.AreEqual(1, Count(all, Ev.Hit, 0));
            Assert.AreEqual(Rules.Lights - 1, g.R[0].Lights);
            Assert.AreEqual(Act.Down, g.R[0].Act);
        }

        [Test]
        public void TheirOwnBallNeverHurtsThem()
        {
            var g = Bare();
            Give(g, 0, 1);
            Incoming(g, Chest(g, 0), 0.3f);
            g.Balls[0].Who = 0;
            var all = Run(g, 0.4f);
            Assert.AreEqual(0, Count(all, Ev.Hit));
        }

        [Test]
        public void TheyTakeTheirOwnBallBackOffTheWall()
        {
            var g = Bare();
            g.R[1].Pos = new Vector2(3f, 5f); // out of its way
            g.Balls[0] = new Ball { State = Is.Live, Who = 0, Left = 3, Pos = Chest(g, 0) + Vector3.forward * 5f, Vel = Vector3.forward * 20f, Age = 1f };
            var all = Run(g, 1.2f);
            Assert.AreEqual(1, Count(all, Ev.Back, 0));
            Assert.AreEqual(0, g.R[0].Ball);
            Assert.AreEqual(Rules.Lights, g.R[0].Lights);
        }

        [Test]
        public void OnesThatHaveGoneOutHurtNobody()
        {
            var g = Bare();
            g.Balls[0] = new Ball { State = Is.Loose, Who = 1, Pos = Chest(g, 0) + Vector3.forward * 2f, Vel = Vector3.back * 12f };
            var all = Run(g, 1f);
            Assert.AreEqual(0, Count(all, Ev.Hit));
            Assert.AreEqual(1, Count(all, Ev.Pick, 0));
        }

        [Test]
        public void NobodyIsHitTwiceInARow()
        {
            var g = Bare();
            Incoming(g, Chest(g, 0), 0.2f);
            Run(g, 0.5f);
            Incoming(g, Chest(g, 0), 0.2f);
            Run(g, 0.5f);
            Assert.AreEqual(Rules.Lights - 1, g.R[0].Lights);
        }

        // ---------------------------------------------------------------- dodging

        [Test]
        public void HoldingTheButtonNailsTheirFeetToTheFloor()
        {
            var g = Bare();
            Run(g, 0.2f, n => Hold);
            Vector3 left = g.Poses[0].At[Stance.FootL], right = g.Poses[0].At[Stance.FootR], head = g.Poses[0].Top;
            var was = g.R[0].Pos;
            Run(g, 0.4f, n => Go(1f, 0f, true));
            Assert.AreEqual(Act.Plant, g.R[0].Act);
            Assert.AreEqual(was, g.R[0].Pos);
            Assert.Less((g.Poses[0].At[Stance.FootL] - left).magnitude, 0.05f);
            Assert.Less((g.Poses[0].At[Stance.FootR] - right).magnitude, 0.05f);
            Assert.Greater(g.Poses[0].Top.x - head.x, 0.6f);
        }

        [Test]
        public void TheBodyFollowsTheStick()
        {
            foreach (float side in new[] { -1f, 1f })
            {
                var g = Bare();
                Run(g, 0.5f, n => n < 6 ? Hold : Go(side, 0f, true));
                Assert.Greater(g.Poses[0].Top.x * side, 0.6f);
                Run(g, 0.4f, n => Go(-side, 0f, true));
                Assert.Greater(g.Poses[0].Top.x * -side, 0.6f);
            }
        }

        [Test]
        public void BendingAsideGetsThemOutOfTheWay([Values(-1f, 1f)] float side)
        {
            var g = Bare();
            Incoming(g, Chest(g, 0), 0.6f);
            var all = Run(g, 0.8f, n => n < 12 ? Hold : Go(side, 0f, true));
            Assert.AreEqual(0, Count(all, Ev.Hit));
            Assert.AreEqual(1, Count(all, Ev.Coming, 0));
        }

        [Test]
        public void BendingBackGetsThemUnderIt()
        {
            var g = Bare();
            Incoming(g, Chest(g, 0) + Vector3.up * 0.15f, 0.6f);
            var all = Run(g, 0.7f, n => n < 12 ? Hold : Go(0f, -1f, true));
            Assert.AreEqual(0, Count(all, Ev.Hit));
        }

        [Test]
        public void HoppingGetsThemOverALowOne()
        {
            var g = Bare();
            Incoming(g, new Vector3(g.R[0].Pos.x, 0.4f, g.R[0].Pos.y), 0.6f);
            var all = Run(g, 0.8f, n => n < 18 ? Hold : Go(0f, 1f, true));
            Assert.AreEqual(0, Count(all, Ev.Hit));
            Assert.IsTrue(all.Any(e => e.Kind == Ev.Dodge && e.N == (int)Act.Hop));
        }

        [Test]
        public void TheBalanceRunsOut()
        {
            var g = Bare();
            Run(g, 1.2f, n => n < 6 ? Hold : Go(1f, 0f, true));
            Assert.Greater(g.R[0].Lean.x, 0.8f);
            Run(g, 1f, n => Go(1f, 0f, true));
            Assert.Less(g.R[0].Lean.x, 0.4f);
        }

        [TestCase(1f, 0f, Act.Dive)]
        [TestCase(-1f, 0f, Act.Dive)]
        [TestCase(0f, 1f, Act.Slide)]
        [TestCase(0f, -1f, Act.Flip)]
        public void OnTheMoveItIsAMovingDodge(float x, float y, Act how)
        {
            var g = Bare();
            Run(g, 0.15f, n => Go(x, y));
            var was = g.R[0].Pos;
            g.Step(Go(x, y, true), Still);
            Assert.AreEqual(how, g.R[0].Act);
            Run(g, Runner.Lasts(how) + Dt * 2f, n => Go(x, y));
            float went = Vector2.Dot(g.R[0].Pos - was, new Vector2(x, y));
            Assert.Greater(went, 1.5f);
            Assert.AreEqual(Act.Stand, g.R[0].Act);
        }

        [Test]
        public void DivingGetsThemOutOfTheWay()
        {
            var g = Bare();
            g.R[0].Pos = new Vector2(-1.5f, -5.4f);
            Run(g, 0.2f, n => Go(1f, 0f));
            Incoming(g, Chest(g, 0) + Vector3.right * 0.3f, 0.32f);
            var all = Run(g, 0.5f, n => Go(1f, 0f, true));
            Assert.AreEqual(0, Count(all, Ev.Hit));
        }

        [Test]
        public void PlayerTwoDodgesTheirOwnWayRound()
        {
            var g = Bare();
            Run(g, 0.4f, null, n => n < 6 ? Hold : Go(1f, 0f, true));
            Assert.Less(g.Poses[1].Top.x, -0.6f); // their right is the other way
        }

        [Test]
        public void EverybodyStaysOnTheirSide()
        {
            var g = Bare();
            Run(g, 4f, n => Go(0.3f, 1f, n % 40 == 5), n => Go(-0.3f, 1f, n % 40 == 5));
            Assert.LessOrEqual(g.R[0].Pos.y, -Rules.Line + 1e-3f);
            Assert.GreaterOrEqual(g.R[1].Pos.y, Rules.Line - 1e-3f);
        }

        [Test]
        public void NobodySinksIntoTheFloor()
        {
            foreach (var way in new[] { new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f) })
                foreach (bool moving in new[] { false, true })
                {
                    var g = Bare();
                    for (int n = 0; n < 70; n++)
                    {
                        g.Step(new Stick { Move = moving || n > 8 ? way : Vector2.zero, Dodge = n > 6 }, Still);
                        foreach (int k in new[] { Stance.Hips, Stance.Chest, Stance.Neck, Stance.CalfL, Stance.CalfR }) Assert.Greater(g.Poses[0].At[k].y, 0.04f, way + " " + n + " bone " + k);
                        Assert.Greater(g.Poses[0].Top.y, 0.1f, way + " " + n);
                    }
                }
        }

        // ---------------------------------------------------------------- catching

        [Test]
        public void PressingAtTheRightMomentCatchesIt()
        {
            var g = Bare();
            Incoming(g, Chest(g, 0), 0.5f);
            var all = Run(g, 0.8f, n => n >= 21 && n < 24 ? Hold : Still);
            Assert.AreEqual(1, Count(all, Ev.Catch, 0));
            Assert.AreEqual(0, g.R[0].Ball);
            Assert.AreEqual(Rules.Lights, g.R[0].Lights);
            Assert.AreEqual(Rules.Lights - 1, g.R[1].Lights);
        }

        [Test]
        public void PressingTooEarlyDoesNot()
        {
            var g = Bare();
            Incoming(g, Chest(g, 0), 0.5f);
            var all = Run(g, 0.8f, n => n >= 4 && n < 7 ? Hold : Still);
            Assert.AreEqual(0, Count(all, Ev.Catch));
            Assert.AreEqual(1, Count(all, Ev.Hit, 0));
        }

        [Test]
        public void MashingTheButtonDoesNotHelp()
        {
            int caught = 0;
            for (int s = 0; s < 40; s++)
            {
                var g = Bare();
                Incoming(g, Chest(g, 0), 0.8f + s * 0.02f);
                caught += Count(Run(g, 1.8f, n => n % 6 < 3 ? Hold : Still), Ev.Catch);
            }
            Assert.Less(caught, 20);
        }

        [Test]
        public void WithABallInTheHandItIsKnockedBack()
        {
            var g = Bare();
            Give(g, 0, 1);
            Incoming(g, Chest(g, 0), 0.5f);
            var all = Run(g, 1.6f, n => n >= 21 && n < 24 ? Hold : Still);
            Assert.AreEqual(1, Count(all, Ev.Bat, 0));
            Assert.AreEqual(1, Count(all, Ev.Hit, 1));
        }

        [Test]
        public void WhatIsCaughtGoesBackAtFullPower()
        {
            var g = Bare();
            Incoming(g, Chest(g, 0), 0.5f);
            Run(g, 0.7f, n => n >= 21 && n < 24 ? Hold : Still);
            var all = Run(g, 0.4f, n => new Stick { Throw = n < 3 });
            Assert.AreEqual(1, Count(all, Ev.Throw, 0));
            Assert.AreEqual(1f, g.Balls[0].Power);
        }

        // ---------------------------------------------------------------- throwing

        [Test]
        public void TheLongerItIsHeldTheHarderItIsThrown()
        {
            float Thrown(int frames)
            {
                var g = Bare();
                Give(g, 0, 0);
                var all = Run(g, 1.5f, n => new Stick { Throw = n < frames, Pitch = 30f, Yaw = 40f });
                return all.First(e => e.Kind == Ev.Throw).Way.magnitude;
            }
            Assert.AreEqual(Rules.Fast, Thrown(60), 0.01f);
            Assert.Less(Thrown(2), Rules.Slow + 1.5f);
        }

        [Test]
        public void ANearMissIsHelpedAndAWildOneIsNot()
        {
            var g = Bare();
            var from = g.Muzzle(0);
            Vector3 to = Vector3.Lerp(g.Poses[1].At[Stance.Hips], g.Poses[1].Heart, 0.6f), way = (to - from).normalized, near = Quaternion.Euler(0f, 2f, 0f) * way, wild = Quaternion.Euler(0f, 12f, 0f) * way;
            Assert.Less(Court.Near(from, g.Helped(0, from, near), 0, to, out _, out _), 0.2f);
            Assert.AreEqual(wild, g.Helped(0, from, wild));
        }

        [Test]
        public void KeepingABallTooLongLosesIt()
        {
            var g = Bare();
            Give(g, 0, 0);
            var all = Run(g, Rules.Keep + Rules.Away + 0.2f);
            Assert.AreEqual(1, Count(all, Ev.Lost, 0));
            Assert.AreEqual(1, Count(all, Ev.Drop, 1));
            Assert.AreEqual(-1, g.R[0].Ball);
            Assert.Greater(g.Balls[0].Pos.z, 0f);
        }

        // ---------------------------------------------------------------- the end

        [Test]
        public void TheLastLightLosesIt()
        {
            var g = Bare();
            g.R[0].Lights = 1;
            Incoming(g, Chest(g, 0), 0.2f);
            var all = Run(g, 0.5f);
            Assert.AreEqual(1, Count(all, Ev.Out, 0));
            Assert.IsTrue(g.Over);
            Assert.AreEqual(1, g.Winner);
        }

        [Test]
        public void BothAtOnceIsADraw()
        {
            var g = Bare();
            g.R[0].Lights = g.R[1].Lights = 1;
            Incoming(g, Chest(g, 0), 0.3f);
            var to = Chest(g, 1);
            g.Balls[1] = new Ball { State = Is.Live, Who = 0, Vel = Vector3.forward * 20f, Pos = to + Vector3.back * 6f };
            Run(g, 0.6f);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(-1, g.Winner);
        }

        [Test]
        public void MoreBallsComeForTheEndAndThenTheNextHitWins()
        {
            var g = new Game(9);
            var all = Run(g, Rules.Seconds - Rules.RushLeft + 2f);
            Assert.AreEqual(1, Count(all, Ev.Rush));
            Assert.AreEqual(Rules.MostBalls, g.Balls.Count(b => b.State != Is.Away));
            all = Run(g, Rules.RushLeft);
            Assert.IsTrue(g.Sudden);
            Assert.AreEqual(1, g.R[0].Lights);
            Assert.IsFalse(g.Over);
            Run(g, Rules.Overtime);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(-1, g.Winner);
        }

        [Test]
        public void MoreLightsWinWhenTheTimeIsUp()
        {
            var g = Bare();
            g.R[1].Lights = 2;
            Run(g, Rules.Seconds + 0.1f);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(0, g.Winner);
        }

        // ---------------------------------------------------------------- the rest

        [Test]
        public void BotsPlayItToTheEnd()
        {
            int hard = 0;
            const int games = 24;
            for (int s = 0; s < games; s++)
            {
                var g = new Game(s);
                Brain a = new Brain(0f, s * 7 + 1), b = new Brain(1f, s * 11 + 3);
                for (int n = 0; n < 60 * 130 && !g.Over; n++) { g.Step(a.Think(g, 0), b.Think(g, 1)); g.Events.Clear(); }
                Assert.IsTrue(g.Over);
                if (g.Winner == 1) hard++;
            }
            Assert.Greater(hard, games * 0.6f);
        }

        [Test]
        public void SentAcrossItIsTheSameGame()
        {
            Game a = new Game(5), b = new Game(5);
            Brain x = new Brain(0.7f, 1), y = new Brain(0.7f, 2);
            for (int n = 0; n < 900; n++) a.Step(x.Think(a, 0), y.Think(a, 1));
            var d = new float[Game.Size + 3];
            a.Save(d, 3);
            Assert.IsTrue(b.Load(d, 3));
            Assert.AreEqual(a.Tick, b.Tick);
            for (int n = 0; n < 30; n++) { Stick p = x.Think(a, 0), q = y.Think(a, 1); a.Step(p, q); b.Step(p, q); }
            for (int i = 0; i < 2; i++) { Assert.AreEqual(a.R[i].Pos, b.R[i].Pos); Assert.AreEqual(a.R[i].Act, b.R[i].Act); Assert.AreEqual(a.R[i].Lights, b.R[i].Lights); }
            for (int k = 0; k < a.Balls.Length; k++) { Assert.AreEqual(a.Balls[k].Pos, b.Balls[k].Pos); Assert.AreEqual(a.Balls[k].State, b.Balls[k].State); }
            d[40] = float.NaN;
            Assert.IsFalse(b.Load(d, 3));
        }

        [Test]
        public void WhoeverPlaysAheadDecidesNothing()
        {
            var g = Bare();
            g.Judge = false;
            Incoming(g, Chest(g, 0), 0.2f);
            var all = Run(g, 0.4f);
            Assert.AreEqual(0, Count(all, Ev.Hit));
            Assert.AreEqual(Rules.Lights, g.R[0].Lights);
            Assert.AreEqual(Rules.Seconds, g.Left);
        }
    }
}
