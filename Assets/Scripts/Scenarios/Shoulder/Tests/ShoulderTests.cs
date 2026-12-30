using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shoulder.Sim;
using UnityEngine;

namespace Shoulder.Tests
{
    public class ShoulderTests
    {
        static readonly Stick none = new Stick();
        static Match New(int seed = 5) => new Match(seed, 0);
        /// <summary>Steps until this is so. How many seconds it took.</summary>
        static float Until(Match g, Func<bool> done, Func<Stick> a = null, Func<Stick> b = null, float most = 60f)
        {
            int n = 0;
            for (; !done(); n++) { Assert.Less(n * Rules.Frame, most, "it never happens"); g.Step(a?.Invoke() ?? Stick.Idle(g.P[0]), b?.Invoke() ?? Stick.Idle(g.P[1])); }
            return n * Rules.Frame;
        }
        static void For(Match g, float seconds, Func<Stick> a = null, Func<Stick> b = null) { for (int i = 0; i < seconds / Rules.Frame; i++) g.Step(a?.Invoke() ?? Stick.Idle(g.P[0]), b?.Invoke() ?? Stick.Idle(g.P[1])); }
        static bool Said(Match g, Ev kind) => g.Events.Any(e => e.Kind == kind);
        /// <summary>A stretch of road with nothing on it.</summary>
        static void Clear(Match g) { g.Dist = -100000f; }
        static void Put(Match g, float z, float s) { g.Killer.Z = z; g.Killer.S = s; }
        static Stick Look(Fighter p, Vector3 at) { Stick k = Stick.Idle(p); for (int i = 0; i < 6; i++) { p.Yaw = k.Yaw; p.Pitch = k.Pitch; var d = at - p.Camera(out _); k.Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; k.Pitch = Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg; } return k; }

        [Test]
        public void BothFilmsComeAsOften()
        {
            int rain = Enumerable.Range(1, 2000).Count(seed => New(seed).Rain);
            Assert.That(rain, Is.InRange(900, 1100));
        }

        [Test]
        public void EveryRowLeavesAWayThrough()
        {
            for (int seed = 1; seed < 200; seed++)
            {
                var road = new Road(seed);
                for (int r = 0; r < Road.Rows; r++)
                {
                    foreach (var b in road.In(r)) if (b.Kind != Thing.Sign) Assert.Greater(Mathf.Abs(b.X - Road.At(road.Free(r))), 1.25f + b.Wide, "the free lane isn't free");
                    if (r > 0) Assert.LessOrEqual(Mathf.Abs(road.Free(r) - road.Free(r - 1)), 1);
                }
            }
        }

        [Test]
        public void AHitSlowsTheTruckAndHurtsNobodyInside()
        {
            var g = New(); var row = Enumerable.Range(0, 40).First(r => g.Road.In(r).Any(b => b.Kind == Thing.Car));
            var car = g.Road.In(row).First(b => b.Kind == Thing.Car);
            g.Dist = g.Road.Row(row) - 40f; g.X = car.X; g.Speed = Rules.Top; g.Killer.S = 0f;
            Until(g, () => Said(g, Ev.Crash));
            Assert.Less(g.Speed, Rules.Top - 9f); Assert.AreEqual(Rules.Health, g.Hero.Hp);
            float slow = g.Speed; Clear(g); For(g, 4f);
            Assert.That(g.Speed, Is.InRange(slow + 4f, slow + 6f), "it gets its speed back slowly");
        }

        [Test]
        public void TheWindMakesClimbingSlower()
        {
            float Time(float speed) { var g = New(); return Until(g, () => g.Killer.Z > -6f, () => { g.Speed = speed; g.Dist = -100000f; return none; }, () => new Stick { Move = Vector2.up }); }
            float slow = Time(15f), fast = Time(Rules.Top);
            Assert.Greater(fast, slow * 2f); Assert.That(fast, Is.InRange(8f, 16f));
        }

        [Test]
        public void TooSlowForTooLongSetsItOff()
        {
            var g = New(); Clear(g);
            Until(g, () => g.Phase == Phase.Over, () => { g.Speed = 8f; return none; });
            Assert.AreEqual(End.Emp, g.Why); Assert.AreEqual(1, g.Winner);
        }

        [Test]
        public void WhenTheBatteryIsFlatTheTruckStopsAndNothingGoesOff()
        {
            var g = New(); 
            Until(g, () => g.Phase == Phase.Stand, () => { g.Dist = -100000f; return none; }, null, 100f);
            Assert.AreEqual(0f, g.Speed); Assert.AreEqual(Match.StopX, g.X, 0.01f);
            Until(g, () => g.Hero.Place == Place.Foot, () => new Stick { Move = Vector2.right }); Assert.Greater(g.Hero.At.x, 1f, "out on the passenger's side");
            Until(g, () => g.Killer.Place == Place.Foot, null, () => new Stick { Low = true });
            Until(g, () => g.Phase == Phase.Over, null, null, 80f); Assert.AreEqual(End.Time, g.Why); Assert.AreEqual(-1, g.Winner);
        }

        [Test]
        public void EachWindowLetsAShotIn([Values(0, 1, 2, 3)] int window)
        {
            var g = New(); Clear(g); g.Open[window] = true;
            Put(g, window == 2 ? 1.33f : window == 3 ? 0.28f : 0.5f, window == 0 ? -1.85f : window == 1 ? 1.85f : window == 2 ? -0.5f : 0f);
            Until(g, () => g.Hero.Hp < Rules.Health, null, () => { var s = Look(g.Killer, g.Hero.Eye); s.Fire = true; s.Guard = true; return s; }, 3f);
        }

        [Test]
        public void MetalStopsShots()
        {
            var g = New(); Clear(g); Put(g, -4f, -1.9f);
            For(g, 3f, null, () => { var s = Look(g.Killer, g.Hero.Eye); s.Fire = true; return s; });
            Assert.IsTrue(Said(g, Ev.Shot)); Assert.AreEqual(Rules.Health, g.Hero.Hp);
        }

        [Test]
        public void LeaningOutTheDriverCanShootBackAlongTheSide()
        {
            var g = New(); Clear(g); Put(g, -5f, -1.9f); g.Hero.Slot = 1;
            For(g, 0.3f, () => new Stick { Dodge = true, Move = Vector2.left });
            Until(g, () => g.Killer.Hp < Rules.Health, () => { var s = Look(g.Hero, g.Killer.Chest); s.Dodge = true; s.Move = Vector2.left; s.Fire = true; return s; }, null, 4f);
            Assert.IsTrue(g.Open[Truck.Left]);
        }

        [Test]
        public void AKnifeThroughTheWindowCanBeDodgedAndCountered()
        {
            Match At() { var g = New(); Clear(g); g.Open[0] = true; Put(g, 0.4f, -1.85f); g.Killer.Slot = 1; return g; }
            Stick Stab(Match g) => new Stick { Fire = true, Yaw = 90f };
            var hit = At(); Until(hit, () => Said(hit, Ev.Hurt), null, () => Stab(hit), 2f); Assert.Less(hit.Hero.Hp, Rules.Health);
            var dodged = At(); For(dodged, 0.8f, () => new Stick { Dodge = true, Move = Vector2.right }, () => Stab(dodged)); Assert.AreEqual(Rules.Health, dodged.Hero.Hp);
            var counter = At(); int n = 0;
            For(counter, 0.6f, () => new Stick { Yaw = -90f, Guard = n++ > 15 }, () => Stab(counter));
            Assert.IsTrue(Said(counter, Ev.Counter)); Assert.AreEqual(Rules.Health, counter.Hero.Hp); Assert.Less(counter.Killer.Hp, Rules.Health);
        }

        [Test]
        public void TheClipboardStopsBulletsUntilItBreaks()
        {
            var g = New(); Clear(g); g.Open[0] = true; Put(g, 0.5f, -1.85f);
            Until(g, () => Said(g, Ev.Broke), () => new Stick { Yaw = -90f, Guard = true }, () => { g.Killer.Mag[0] = 8; var s = Look(g.Killer, g.Hero.Eye); s.Fire = true; s.Guard = true; return s; }, 9f);
            Assert.AreEqual(Rules.Health, g.Hero.Hp);
        }

        [Test]
        public void ABandageTakesHandsOffTheWheelAndNeedsTheRoof()
        {
            var g = New(); Clear(g); g.Hero.Hp = g.Killer.Hp = 40f; Put(g, -8f, -2f);
            float x = g.X;
            For(g, Rules.PatchFor + 0.1f, () => new Stick { Heal = true, Move = Vector2.right }, () => new Stick { Heal = true });
            Assert.AreEqual(80f, g.Hero.Hp); Assert.AreEqual(x, g.X, 0.01f, "nobody steers meanwhile"); Assert.AreEqual(40f, g.Killer.Hp, "not on the side");
            Put(g, -8f, 0f); For(g, Rules.PatchFor + 0.1f, null, () => new Stick { Heal = true, Move = Vector2.up });
            Assert.AreEqual(80f, g.Killer.Hp); Assert.AreEqual(-8f, g.Killer.Z, 0.02f);
        }

        [Test]
        public void LowSignsSweepWhoeverStands()
        {
            foreach (bool flat in new[] { false, true })
            {
                var g = New(); g.Dist = g.Road.Sign(0f) - 60f; Put(g, -6f, 0f); g.X = Road.At(g.Road.Free(3));
                For(g, 3f, null, () => new Stick { Dodge = flat });
                Assert.AreEqual(!flat, Said(g, Ev.Swept));
            }
        }

        [Test]
        public void TheChargeOpensTheHatch()
        {
            var g = New(); Clear(g); Put(g, 0.28f, 0f);
            For(g, 0.1f, null, () => new Stick { Charge = true }); Assert.Greater(g.Fuse, 0f);
            For(g, 1.6f, null, () => new Stick { Move = Vector2.down });
            Until(g, () => g.Open[Truck.Hatch], () => new Stick { Dodge = true, Move = Vector2.down }, null, 2f);
            Assert.AreEqual(Rules.Health, g.Hero.Hp, "they ducked"); Assert.AreEqual(Rules.Health, g.Killer.Hp, "they were far enough away");
        }

        [Test]
        public void GasIsWorseInsideThanWithYourHeadOut()
        {
            float Lost(bool out_) { var g = New(); Clear(g); g.Gas = Rules.GasFor; For(g, 5f, () => out_ ? new Stick { Dodge = true, Move = Vector2.left } : none); return Rules.Health - g.Hero.Hp; }
            Assert.Greater(Lost(false), 12f); Assert.Less(Lost(true), 2f);
        }

        /// <summary>Neither seat should be the better one, and games should get as far as they are meant to.</summary>
        [Test]
        public void BotsPlayItFairly([Values(0.3f, 0.6f, 0.9f)] float skill)
        {
            const int games = 160;
            int drove = 0, drawn = 0; float long_ = 0f, speed = 0f, there = 0f; int reached = 0, steps = 0;
            var why = new Dictionary<string, int>();
            for (int n = 0; n < games; n++)
            {
                var g = new Match(n + 1, n % 2); var a = new Brain(skill, n * 2 + 1); var b = new Brain(skill, n * 2 + 2);
                float at = -1f;
                while (g.Phase != Phase.Over)
                {
                    g.Step(a.Think(g, 0), b.Think(g, 1)); g.Events.Clear();
                    if (g.Phase == Phase.Drive) { speed += g.Speed; steps++; }
                    if (at < 0f && g.Killer.Z > -0.6f) at = g.Tick * Rules.Frame;
                    Assert.Less(g.Tick * Rules.Frame, 170f);
                    foreach (var p in g.P) Assert.IsFalse(float.IsNaN(p.Chest.x + p.Chest.y + p.Chest.z));
                }
                if (at >= 0f) { there += at; reached++; }
                if (g.Winner < 0) drawn++; else if (g.Winner == g.Driver) drove++;
                string how = g.Why + (g.Battery > 0f ? " on the way" : " at the end"); why[how] = why.TryGetValue(how, out int c) ? c + 1 : 1;
                long_ += g.Tick * Rules.Frame;
            }
            TestContext.WriteLine($"skill {skill}: the driver won {drove} of {games}, {drawn} drawn; {long_ / games:0} s long; {speed / steps * Rules.Mph:0} mph; {reached} reached the cab after {there / Mathf.Max(1, reached):0} s; " + string.Join(", ", why.Select(w => w.Key + " " + w.Value)));
            Assert.That(drove / (float)(games - drawn), Is.InRange(0.35f, 0.65f));
        }
    }
}
