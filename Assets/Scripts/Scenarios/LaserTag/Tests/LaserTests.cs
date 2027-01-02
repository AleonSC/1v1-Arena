using System;
using System.Collections.Generic;
using System.Linq;
using Laser.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Laser.Tests
{
    /// <summary>The rules of Laser Tag. How to run these: README, "Tests".</summary>
    public class LaserTests
    {
        static Stick At(Player p, Vector3 spot, bool fire)
        {
            var d = spot - p.Eye;
            return new Stick { Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Pitch = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, Fire = fire };
        }

        static void Put(Player p, float x, float z, float y = 0f) { p.At = new Vector3(x, y, z); p.Speed = default; p.Ground = true; }

        /// <summary>Red shoots at that spot, once.</summary>
        static void Shoot(Match g, Vector3 spot, Stick blue = default)
        {
            while (g.P[0].Cool > 0f) g.Step(Stick.Idle(g.P[0]), blue);
            g.Step(At(g.P[0], spot, false), blue);
            g.Step(At(g.P[0], spot, true), blue);
        }

        static int Count(Match g, Ev kind, int who) => g.Events.Count(e => e.Kind == kind && e.Who == who);

        [Test]
        public void TheFieldIsFairAndNobodyStartsInsideSomething()
        {
            foreach (var o in Field.Solids)
                Assert.IsTrue(Field.Solids.Any(q => (q.Middle + o.Middle).magnitude < 0.01f && Mathf.Abs(q.High - o.High) < 0.01f && Mathf.Abs(q.Low - o.Low) < 0.01f && q.Ink == o.Ink), "nothing opposite of " + o.Middle);
            foreach (var o in Field.Solids) foreach (var f in o.Faces) foreach (var v in f) foreach (var p in o.Planes)
                Assert.Less(v.x * p.x + v.y * p.y + v.z * p.z, p.w + 0.02f, "it isn't convex");
            var g = new Match();
            foreach (var p in g.P) Assert.IsFalse(Field.Solids.Any(o => o.Inside(p.Flat)));
            Assert.IsFalse(Field.Open(g.P[0].Eye, g.P[1].Chest), "they see each other from the start");
        }

        [Test]
        public void EverywhereCanBeReached()
        {
            var brain = new Brain(1f, 1);
            int free = 0;
            for (int n = 0; n < Brain.Floor.Length; n += 3)
            {
                if (Brain.Floor[n] < 0f) continue;
                var spot = new Vector2(n % 30 + 0.5f - Rules.HalfWide, n / 30 + 0.5f - Rules.HalfLong);
                Assert.IsTrue(brain.Route(new Vector2(-Rules.StartX, -Rules.StartZ), spot), "no way to " + spot);
                free++;
            }
            Assert.Greater(free, 250);
        }

        [Test]
        public void ATagPutsThemOutAndThenTheyAreSafe()
        {
            var g = new Match();
            Put(g.P[0], -13f, -20f); Put(g.P[1], -13f, -12f);
            Shoot(g, g.P[1].Chest);
            Assert.AreEqual(1, g.P[0].Score);
            Assert.Greater(g.P[1].Out, 2.9f);
            Shoot(g, g.P[1].Chest);
            Assert.AreEqual(1, g.P[0].Score, "they are out already");
            Assert.AreEqual(1, Count(g, Ev.Blocked, 0));
            // Out: they can walk, but not shoot
            for (int i = 0; i < 30; i++) g.Step(Stick.Idle(g.P[0]), At(g.P[1], g.P[0].Chest, i % 2 == 0));
            Assert.AreEqual(0, Count(g, Ev.Shot, 1));
            while (g.P[1].Out > 0f) g.Step(Stick.Idle(g.P[0]), Stick.Idle(g.P[1]));
            Assert.AreEqual(1, Count(g, Ev.Back, 1));
            Shoot(g, g.P[1].Chest);
            Assert.AreEqual(1, g.P[0].Score, "they have only just come back");
            while (g.P[1].Safe > 0f) g.Step(Stick.Idle(g.P[0]), Stick.Idle(g.P[1]));
            Shoot(g, g.P[1].Chest);
            Assert.AreEqual(2, g.P[0].Score);
        }

        [Test]
        public void BothAtOnceIsAPointForBoth()
        {
            var g = new Match();
            Put(g.P[0], -13f, -20f); Put(g.P[1], -13f, -12f);
            g.Step(At(g.P[0], g.P[1].Chest, false), At(g.P[1], g.P[0].Chest, false));
            g.Step(At(g.P[0], g.P[1].Chest, true), At(g.P[1], g.P[0].Chest, true));
            Assert.AreEqual(1, g.P[0].Score); Assert.AreEqual(1, g.P[1].Score);
        }

        [Test]
        public void WallsStopABeamAndSoDoesDucking()
        {
            var g = new Match();
            // The low wall at (4.2, -12.3)
            Put(g.P[0], 4.2f, -18f); Put(g.P[1], 4.2f, -11.4f);
            var duck = new Stick { Yaw = 180f, Duck = true };
            for (int i = 0; i < 40; i++) g.Step(Stick.Idle(g.P[0]), duck);
            Put(g.P[1], 4.2f, -11.4f);
            Assert.AreEqual(Rules.Low, g.P[1].Tall, 0.01f);
            Shoot(g, g.P[1].At + Vector3.up * 0.6f, duck);
            Assert.AreEqual(0, g.P[0].Score);
            for (int i = 0; i < 40; i++) g.Step(Stick.Idle(g.P[0]), new Stick { Yaw = 180f });
            Shoot(g, g.P[1].At + Vector3.up * 1.4f, new Stick { Yaw = 180f });
            Assert.AreEqual(1, g.P[0].Score);
        }

        [Test]
        public void ATowerTakesFiveHitsFromNearBy()
        {
            var g = new Match();
            Put(g.P[1], -14f, -20f);
            var up = new Vector3(0f, 2.2f, Rules.TowerAt);
            Put(g.P[0], 0f, 7f);
            Assert.AreEqual(12f, Rules.TowerAt - 7f);
            for (int i = 0; i < Rules.Hits; i++) { Assert.AreEqual(0, g.P[0].Score); Shoot(g, up); }
            Assert.AreEqual(Rules.Prize, g.P[0].Score);
            Assert.AreEqual(1, Count(g, Ev.Tower, 0));
            Assert.AreEqual(Rules.Hits - 1, Count(g, Ev.Chip, 0));
            Shoot(g, up);
            Assert.AreEqual(1, Count(g, Ev.Wasted, 0));
            for (int i = 0; i < 60 * Rules.Down; i++) g.Step(Stick.Idle(g.P[0]), Stick.Idle(g.P[1]));
            Assert.AreEqual(1, Count(g, Ev.Up, 1));
            Assert.AreEqual(Rules.Hits, g.Hits[1]);
            // From too far away it does nothing, and nor does shooting your own
            Put(g.P[0], 0f, 2.6f, Field.Deck);
            Shoot(g, up);
            Assert.AreEqual(Rules.Hits, g.Hits[1]);
            Put(g.P[0], 0f, -10f);
            Shoot(g, new Vector3(0f, 2.2f, -Rules.TowerAt));
            Assert.AreEqual(Rules.Hits, g.Hits[0]);
            Assert.AreEqual(Rules.Prize, g.P[0].Score);
        }

        [Test]
        public void PowerRunsOutAndComesBackFasterAtHome()
        {
            var g = new Match();
            Put(g.P[0], -13f, 0f); Put(g.P[1], 13f, 14f);
            for (int i = 0; i < 60 * 6; i++) g.Step(new Stick { Pitch = 60f, Fire = i % 2 == 0 }, Stick.Idle(g.P[1]));
            Assert.AreEqual(Rules.Shots, g.P[0].Fired, 1);
            Assert.Greater(Count(g, Ev.Empty, 0), 2);
            int Gain(float seconds) { int had = g.P[0].Power; for (int i = 0; i < 60 * seconds; i++) g.Step(Stick.Idle(g.P[0]), Stick.Idle(g.P[1])); return g.P[0].Power - had; }
            Assert.AreEqual(2, Gain(4.1f), 1);
            g.P[0].Power = 0;
            Put(g.P[0], 0f, -16f);
            Assert.GreaterOrEqual(Gain(1.7f), 9);
        }

        [Test]
        public void AClickThatComesALittleEarlyStillCounts()
        {
            var g = new Match();
            Put(g.P[0], -13f, -20f);
            void Go(int steps, bool fire) { for (int i = 0; i < steps; i++) g.Step(new Stick { Pitch = 50f, Fire = fire }, Stick.Idle(g.P[1])); }
            Go(2, true); Go(9, false); Go(2, true); Go(20, false);
            Assert.AreEqual(2, g.P[0].Fired);
            Go(90, true);
            Assert.AreEqual(3, g.P[0].Fired, "it isn't a machine gun");
        }

        [Test]
        public void ItTakesTheRampOrAJumpToGetOnTheDeck()
        {
            var g = new Match();
            Put(g.P[1], 13f, 20f);
            Put(g.P[0], 1.7f, 8f);
            for (int i = 0; i < 90; i++) g.Step(new Stick { Yaw = 180f, Move = Vector2.up }, Stick.Idle(g.P[1]));
            Assert.AreEqual(Field.Deck, g.P[0].At.y, 0.02f);
            foreach (bool jump in new[] { false, true })
            {
                Put(g.P[0], 8f, 0f);
                for (int i = 0; i < 120; i++) g.Step(new Stick { Yaw = -90f, Move = Vector2.up, Jump = jump && i % 30 == 0 }, Stick.Idle(g.P[1]));
                Assert.AreEqual(jump, g.P[0].At.y > 1.2f);
            }
        }

        /// <summary>Whatever anybody presses: never inside something, never through the fence, never stuck for good.</summary>
        [Test]
        public void NobodyGetsStuckOrOut()
        {
            var dice = new System.Random(5);
            var g = new Match { Led = true };
            var s = new Stick[2];
            Vector3 was = g.P[0].At;
            var far = new HashSet<int>();
            for (int i = 0; i < 60 * 600; i++)
            {
                if (i % 40 == 0) for (int k = 0; k < 2; k++) s[k] = new Stick { Move = new Vector2((float)dice.NextDouble() - 0.5f, 1f), Yaw = (float)dice.NextDouble() * 360f, Jump = dice.Next(3) == 0, Duck = dice.Next(4) == 0, Fire = dice.Next(2) == 0 };
                g.Step(s[0], s[1]);
                foreach (var p in g.P)
                {
                    Assert.Less(Mathf.Abs(p.At.x), Rules.HalfWide); Assert.Less(Mathf.Abs(p.At.z), Rules.HalfLong);
                    foreach (var o in Field.Solids) if (o.Low < p.At.y + 1f && o.Inside(p.Flat)) Assert.Less(o.Top(p.Flat), p.At.y + Rules.Step + 0.05f, $"inside something at {p.At}, step {i}");
                }
                far.Add(Mathf.FloorToInt(g.P[0].At.x / 5f) * 100 + Mathf.FloorToInt(g.P[0].At.z / 5f));
            }
            Assert.Greater(far.Count, 25);
        }

        static Match Play(float red, float blue, int seed)
        {
            var g = new Match();
            Brain a = new Brain(red, seed * 2 + 1), b = new Brain(blue, seed * 2 + 2);
            int still = 0;
            var was = new Vector3[2];
            for (int i = 0; !g.Over; i++)
            {
                Assert.Less(i, 60 * 190, "it never ends");
                g.Step(a.Think(g, 0), b.Think(g, 1));
                if (i % 600 != 0) continue;
                for (int k = 0; k < 2; k++) { if ((g.P[k].At - was[k]).magnitude < 0.3f) still++; was[k] = g.P[k].At; }
            }
            Assert.LessOrEqual(still, 1, "a bot stands about");
            return g;
        }

        [Test]
        public void ItIsFairAndWorthPlaying()
        {
            const int Games = 40;
            int red = 0, draws = 0, better = 0, points = 0, towers = 0; float longest = 0f;
            for (int n = 0; n < Games; n++)
            {
                var g = Play(0.5f, 0.5f, n);
                if (g.Winner == 0) red++; else if (g.Winner < 0) draws++;
                points += g.P[0].Score + g.P[1].Score; towers += g.P[0].Towers + g.P[1].Towers;
                longest = Mathf.Max(longest, Rules.Seconds - g.Left);
            }
            for (int n = 0; n < 16; n++) if (Play(n % 2, 1 - n % 2, n).Winner == (n % 2 == 1 ? 0 : 1)) better++;
            TestContext.WriteLine($"red wins {red} of {Games}, {draws} draws; {points / (float)Games:0.0} points a game, {towers / (float)Games:0.0} towers; longest {longest:0} s; hard beats easy {better} of 16");
            Assert.That(red + draws * 0.5f, Is.InRange(Games * 0.28f, Games * 0.72f));
            Assert.LessOrEqual(draws, 2);
            Assert.That(points / (float)Games, Is.InRange(15f, 60f));
            Assert.GreaterOrEqual(better, 13);
        }
    }
}
