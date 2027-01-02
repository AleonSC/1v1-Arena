using System;
using System.Linq;
using Aces.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Aces.Tests
{
    public class AcesTests
    {
        static readonly Vector3 Open = new Vector3(120f, 230f, 60f); // nothing near

        static void Put(Aces.Sim.Plane p, Vector3 at, Vector3 way)
        {
            p.Pos = at; p.Fwd = way.normalized;
            p.Up = (Vector3.up - p.Fwd * p.Fwd.y).normalized;
            p.Safe = 0f;
        }

        /// <summary>Player 1 right behind Player 2, both flying the same way.</summary>
        static Battle Tail(float gap, float aside = 0f)
        {
            var b = new Battle();
            for (int k = 0; k < Battle.Balloons; k++) b.Floats[k].Back = 1000f;
            Put(b.P[0], Open + new Vector3(aside, 0f, 0f), Vector3.forward);
            Put(b.P[1], Open + new Vector3(0f, 0f, gap), Vector3.forward);
            return b;
        }

        static void Run(Battle b, int steps, Stick a = default, Stick c = default) { for (int n = 0; n < steps; n++) b.Step(a, c); }

        /// <summary>Steps until it has happened, and says after how many; or fails.</summary>
        static int Until(Battle b, Ev kind, Stick a = default, Stick c = default, int most = 600)
        {
            for (int n = 1; n <= most; n++)
            {
                b.Events.Clear();
                b.Step(a, c);
                if (b.Events.Any(e => e.Kind == kind)) return n;
            }
            Assert.Fail(kind + " never happened");
            return 0;
        }

        static Stick Fly(float x, float y) => new Stick { Fly = new Vector2(x, y) };
        static readonly Stick Guns = new Stick { Guns = true }, Launch = new Stick { Rocket = true }, Roll = new Stick { Roll = true }, Flares = new Stick { Flares = true };

        // ------------------------------------------------------------------ flying

        [Test]
        public void RightIsRightAndUpIsUp()
        {
            var b = Tail(300f);
            Run(b, 30, Fly(1f, 0f), Fly(0f, 1f));
            Assert.Greater(b.P[0].Fwd.x, 0.2f);
            Assert.Greater(b.P[0].Lean, 20f);
            Assert.Greater(b.P[1].Fwd.y, 0.2f);
        }

        [Test]
        public void LettingGoLevelsOut()
        {
            var b = Tail(300f);
            Run(b, 100, Fly(0.4f, 1f)); // past straight up, so upside down
            Assert.Less(b.P[0].Up.y, 0f);
            Run(b, 300);
            Assert.Greater(b.P[0].Up.y, 0.7f);
            Assert.Less(Mathf.Abs(b.P[0].Right.y), 0.05f);
        }

        [Test]
        public void HoldingTheNoseUpGoesAllTheWayRound()
        {
            var b = Tail(300f);
            float lowest = 1f, turned = 0f;
            var before = b.P[0].Fwd;
            for (int n = 0; n < 330; n++) { b.Step(Fly(0f, 1f), default); turned += Battle.Angle(before, b.P[0].Fwd); before = b.P[0].Fwd; lowest = Mathf.Min(lowest, b.P[0].Fwd.z); }
            Assert.Less(lowest, -0.9f);
            Assert.Greater(turned, 360f);
        }

        [Test]
        public void ItStaysInTheArena([Values(0f, 1f, -1f)] float y)
        {
            var b = Tail(300f);
            for (int n = 0; n < 60 * 60; n++)
            {
                b.P[0].Hp = b.P[1].Hp = Rules.Health;
                b.Step(Fly(0f, y * 0.12f), Fly(0.05f, 0f));
                foreach (var p in b.P)
                {
                    Assert.Less(new Vector2(p.Pos.x, p.Pos.z).magnitude, Rules.Edge + 160f);
                    Assert.Less(p.Pos.y, Rules.Ceiling + 110f);
                    Assert.GreaterOrEqual(p.Pos.y, 1f);
                    Assert.AreEqual(1f, p.Fwd.magnitude, 0.01f);
                    Assert.AreEqual(0f, Vector3.Dot(p.Fwd, p.Up), 0.01f);
                }
                if (b.Over) return;
            }
        }

        [Test]
        public void TheSeaForgivesAShallowDiveAndNotASteepOne()
        {
            var b = Tail(300f);
            Put(b.P[0], new Vector3(120f, 60f, 60f), new Vector3(0f, -0.5f, 1f));
            Put(b.P[1], new Vector3(180f, 110f, 60f), new Vector3(0f, -1f, 0.1f));
            for (int n = 0; n < 200 && b.P[1].Flying; n++) b.Step(default, Fly(0f, 0f));
            Assert.IsTrue(b.P[0].Flying);
            Assert.IsFalse(b.P[1].Flying);
            Assert.AreEqual(1, b.P[0].Kills); // a crash is the other one's point
        }

        [Test]
        public void RockHurtsAndHeadOnItIsTheEnd()
        {
            var rock = World.Rocks[0];
            var b = Tail(300f);
            Put(b.P[0], new Vector3(rock.A.x - 200f, 30f, 0f), Vector3.right);
            Until(b, Ev.Down, default, default, 300);
            Assert.IsFalse(b.P[0].Flying);

            b = Tail(300f);
            Put(b.P[0], new Vector3(20f, 60f, 390f), Vector3.back); // The Pillar, brushed past
            b.P[0].Pos.x = 14f + 27.5f;
            Until(b, Ev.Scrape, default, default, 300);
            Assert.IsTrue(b.P[0].Flying);
            Assert.Less(b.P[0].Hp, Rules.Health);
        }

        // ------------------------------------------------------------------ shooting

        [Test]
        public void GunsBringDownAPlaneThatFliesStraightOn()
        {
            var b = Tail(150f, 3f);
            int n = Until(b, Ev.Down, Guns, default, 900);
            Assert.Greater(n, 120, "too quick");
            Assert.AreEqual(1, b.P[0].Kills);
            Until(b, Ev.Boom);
            Until(b, Ev.Back);
            Assert.AreEqual(Rules.Health, b.P[1].Hp);
            Assert.Greater(b.P[1].Safe, 0f);
        }

        [Test]
        public void GunsJamWhenHeldAndComeBack()
        {
            var b = Tail(400f, 200f);
            Until(b, Ev.Jam, Guns);
            Assert.IsTrue(b.P[0].Jammed);
            Run(b, 5, Guns);
            b.Events.Clear();
            Run(b, 30, Guns);
            Assert.IsFalse(b.Events.Any(e => e.Kind == Ev.Shot));
            Until(b, Ev.Shot, Guns, default, 200);
        }

        [Test]
        public void ARocketNeedsALockToFindItsWay()
        {
            var b = Tail(250f);
            b.Step(Launch, default);
            Assert.IsFalse(b.Shots[0].Homing);
            b = Tail(250f);
            Until(b, Ev.Locked);
            b.Step(Launch, Fly(1f, 0f));
            Assert.IsTrue(b.Shots[0].Homing);
            Until(b, Ev.RocketHit, default, Fly(1f, 0f), 400);
            Assert.AreEqual(Rules.Health - Rules.RocketDamage, b.P[1].Hp, 0.01f);
            Assert.AreEqual(Rules.Rockets - 1, b.P[0].Rockets);
        }

        [Test]
        public void ABarrelRollInTimeShakesARocket()
        {
            var b = Tail(300f);
            Until(b, Ev.Locked);
            b.Step(Launch, default);
            for (int n = 0; n < 400 && b.Coming(1, out float far) >= 0 && far > 90f; n++) b.Step(default, default);
            Until(b, Ev.Shaken, default, Roll, 5);
            Run(b, 400);
            Assert.AreEqual(Rules.Health, b.P[1].Hp);
        }

        [Test]
        public void FlaresBlowUpEveryRocketLockedOnToYou()
        {
            var b = Tail(300f);
            for (int n = 0; n < 2; n++) { Until(b, Ev.Locked); b.Step(Launch, default); Run(b, 1); }
            Assert.AreEqual(2, b.Shots.Count(r => r.Left > 0f && r.Homing));
            b.Events.Clear();
            b.Step(default, Flares);
            Assert.AreEqual(2, b.Events.Count(e => e.Kind == Ev.Lured && e.Who == 1));
            Assert.IsFalse(b.Shots.Any(r => r.Left > 0f));
            Run(b, 400);
            Assert.AreEqual(Rules.Health, b.P[1].Hp);
        }

        [Test]
        public void FlaresDontStopARocketWithoutALock()
        {
            var b = Tail(100f);
            b.Step(Launch, Flares);
            Assert.IsFalse(b.Shots[0].Homing);
            Until(b, Ev.RocketHit);
        }

        [Test]
        public void FlaresTakeLongToComeBack()
        {
            var b = Tail(300f);
            b.Step(default, Flares);
            Assert.IsTrue(b.P[1].Flaring);
            b.Step(default, default);
            b.Events.Clear();
            b.Step(default, Flares); // too soon
            Assert.IsFalse(b.Events.Any(e => e.Kind == Ev.Flares));
            Run(b, (int)(Rules.FlareFor * 60f));
            Assert.IsFalse(b.P[1].Flaring);
            Assert.Greater(b.P[1].FlareIn, Rules.RocketEvery);
            Put(b.P[0], Open + Vector3.left * 300f, Vector3.forward);
            Assert.AreEqual((Rules.FlareEvery - Rules.FlareFor) * 60f, Until(b, Ev.FlaresBack, Fly(1f, 0f), Fly(1f, 0f), 60 * 30), 5f);
            Until(b, Ev.Flares, default, Flares, 1);
        }

        [Test]
        public void RollingTurnsBulletsAway()
        {
            var b = Tail(80f);
            Run(b, 6, Guns);
            b.Step(Guns, Roll);
            Run(b, 3, Guns);
            float hp = b.P[1].Hp;
            Run(b, 25, Guns);
            Assert.AreEqual(hp, b.P[1].Hp);
            Assert.IsTrue(b.Events.Any(e => e.Kind == Ev.Deflect));
        }

        [Test]
        public void ACloudBreaksALock()
        {
            var cloud = World.Clouds[0];
            var core = new Vector3(cloud.Puffs[0].x, cloud.Puffs[0].y, cloud.Puffs[0].z);
            Assert.AreEqual(1f, World.Mist(core), 0.01f);
            var b = Tail(200f);
            Put(b.P[1], core, Vector3.forward);
            Put(b.P[0], core + Vector3.back * 200f, Vector3.forward);
            Assert.IsFalse(b.Sees(0));
        }

        [Test]
        public void BalloonsHelpWhoeverPopsThem()
        {
            var b = Tail(300f);
            b.Floats[0] = new Balloon { Gift = Gift.Repair, Spot = 5 };
            b.P[0].Hp = 30f;
            Put(b.P[0], b.Float(0) + Vector3.back * 100f, Vector3.forward);
            Until(b, Ev.Pop, Guns);
            Assert.AreEqual(30f + Rules.Repair, b.P[0].Hp);
            Assert.Greater(b.Floats[0].Back, 0f);
        }

        // ------------------------------------------------------------------ the world

        [Test]
        public void EverythingFloatsClearOfTheRocks()
        {
            foreach (var m in World.Moorings) Assert.Greater(World.Near(m, out _), Rules.SupplySize + 8f, m.ToString());
            foreach (var c in World.Clouds) Assert.Greater(World.Near(c.Middle, out _), 30f);
            for (int t = 0; t < 60 * 300; t += 30) { World.Ship(t, out var at, out _); Assert.Greater(World.Near(at, out _), World.ShipHalf + 8f); }
            Assert.Greater(World.Clouds.Length, 15);
        }

        // ------------------------------------------------------------------ whole games

        [Test]
        public void TheSameSticksLeadToTheSameFight()
        {
            // The joiner only gets a copy now and then, and plays on from there: it has to end up in the same place.
            var a = new Battle(5);
            var one = new Brain(0.7f, 1); var two = new Brain(0.7f, 2);
            var copy = new Battle(9);
            var tape = new Foresight.Tape();
            for (int n = 0; n < 60 * 60 && !a.Over; n++)
            {
                if (n % 90 == 0) { a.Sync(tape.Start(true)); copy.Sync(tape.Start(false)); }
                Stick x = one.Think(a, 0), y = two.Think(a, 1);
                a.Step(x, y); copy.Step(x, y);
                for (int i = 0; i < 2; i++)
                {
                    Assert.AreEqual(a.P[i].Pos, copy.P[i].Pos);
                    Assert.AreEqual(a.P[i].Hp, copy.P[i].Hp);
                    Assert.AreEqual(a.P[i].Lock, copy.P[i].Lock);
                }
            }
        }

        /// <summary>On the joiner's machine: see Battle.Led.</summary>
        [Test]
        public void WhatOnlyTheHostCanSayIsWaitedFor()
        {
            // Everything this one shoots gets to the other, and nothing is said about it
            var b = Tail(150f);
            b.Led = 0;
            Until(b, Ev.Locked);
            b.Step(Launch, default);
            Run(b, 200, Guns);
            Assert.IsFalse(b.Events.Any(e => e.Kind == Ev.Hit || e.Kind == Ev.RocketHit || e.Kind == Ev.Down));
            Assert.AreEqual(Rules.Health, b.P[1].Hp);
            var rocket = b.Shots.Single(r => r.Left > 0f);
            Assert.IsTrue(rocket.Waits);
            Assert.Less((rocket.Pos - b.P[1].Pos).magnitude, Rules.RocketNear + 1f, "it isn't with them any more");

            // What comes to them they see at once, but not that it was the end of them
            b = Tail(150f);
            Run(b, 12, Guns);
            b.Led = 1;
            b.P[1].Hp = 3f;
            Until(b, Ev.Hit);
            Assert.Less(b.P[1].Hp, 3f);
            Run(b, 30);
            Assert.IsTrue(b.P[1].Flying);

            // What the other one may not have fired at all does nothing to them
            b.Events.Clear();
            Run(b, 120, Guns);
            Assert.IsFalse(b.Events.Any(e => e.Kind == Ev.Hit));

            // Into the sea on their own, though: that can only be so
            Put(b.P[1], new Vector3(180f, 60f, 60f), new Vector3(0f, -1f, 0.1f));
            b.P[0].Kills = Rules.Goal - 1;
            Until(b, Ev.Down);
            Assert.IsFalse(b.P[1].Flying);
            Assert.IsFalse(b.Over);
            Run(b, 300);
            Assert.IsFalse(b.P[1].Flying, "nobody has said where they come back");
        }

        [Test]
        public void ABetterPilotWins()
        {
            int good = 0, bad = 0;
            for (int g = 0; g < 6; g++)
            {
                var b = new Battle(g);
                int which = g & 1;
                Brain ace = new Brain(1f, g + 1), rookie = new Brain(0f, g + 50);
                for (int n = 0; n < Rules.Seconds * 60 && !b.Over; n++) b.Step(which == 0 ? ace.Think(b, 0) : rookie.Think(b, 0), which == 0 ? rookie.Think(b, 1) : ace.Think(b, 1));
                good += b.P[which].Kills; bad += b.P[1 - which].Kills;
            }
            Assert.Greater(good, bad * 2);
        }
    }
}
