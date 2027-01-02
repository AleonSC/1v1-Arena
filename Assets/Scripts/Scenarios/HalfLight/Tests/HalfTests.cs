using System;
using System.Linq;
using HalfPipe.Sim;
using NUnit.Framework;
using UnityEngine;

namespace HalfPipe.Tests
{
    /// <summary>What has to be true of Half Light. How to run these: README, "Tests".</summary>
    public class HalfTests
    {
        static readonly Stick hands = new Stick();

        static (Race race, float[] top) Play(float one, float two, int seed)
        {
            var g = new Race();
            Brain a = new Brain(one, seed), b = new Brain(two, seed + 50);
            var top = new float[2];
            while (!g.Over)
            {
                Assert.Less(g.Time, Rules.Seconds, "nobody got there");
                g.Step(a.Think(g, 0), b.Think(g, 1));
                for (int p = 0; p < 2; p++) top[p] = Mathf.Max(top[p], g.Riders[p].V);
            }
            return (g, top);
        }

        static Race Alone(float s, float a, float v, float rival = 0f)
        {
            var g = new Race();
            g.Riders[0].Put(s, a, v); g.Riders[1].Put(rival, 180f, 0f);
            g.Riders[0].Safe = 0f;
            return g;
        }

        [Test]
        public void TheTrackIsTheOneOfTheMockUp()
        {
            // These were read from the page itself
            Assert.AreEqual(36, Track.Gates.Length);
            Assert.AreEqual(29, Track.Pads.Length);
            Assert.AreEqual(1189.8270f, Track.Gates[3].S, 0.01f);
            Assert.AreEqual(15145.0341f, Track.Gates[35].S, 0.01f);
            Assert.AreEqual(1708.9468f, Track.Pads[5].S, 0.01f);
            Assert.AreEqual(97.4102f, Track.Pads[5].A, 0.01f);
            Track.At(11300f, out var p, out var t, out var u, out var n);
            Assert.Less((p - new Vector3(-1462.3487f, -94.5433f, 9151.6847f)).magnitude, 0.05f);
            Assert.Less((t - new Vector3(-0.068659f, -0.105642f, 0.992031f)).magnitude, 1e-4f);
            Assert.Less((u - new Vector3(-0.007294f, 0.994404f, 0.105390f)).magnitude, 1e-4f);
            Assert.Less((n - new Vector3(0.997613f, 0f, 0.069046f)).magnitude, 1e-4f);
            Assert.AreEqual(0.00152311f, Track.Bend(8000f), 1e-5f);
        }

        [Test]
        public void AGoodRiderReachesAThousand([Values(1, 2, 3)] int seed)
        {
            var (g, top) = Play(1f, 1f, seed);
            Assert.AreEqual(Rules.Top, top.Max(), 0.01f);
            Assert.That(g.Time, Is.InRange(50f, 85f));
        }

        [Test]
        public void GoodOnesWinMoreOften()
        {
            int won = 0;
            for (int seed = 0; seed < 24; seed++) { bool first = seed % 2 == 0; int w = Play(first ? 0.95f : 0.1f, first ? 0.1f : 0.95f, seed).race.Winner; if (w == (first ? 0 : 1)) won++; }
            Assert.Greater(won, 18);
        }

        [Test]
        public void NobodyHasTheBetterSide()
        {
            int won = 0;
            for (int seed = 0; seed < 60; seed++) if (Play(0.6f, 0.6f, seed).race.Winner == 0) won++;
            Assert.That(won, Is.InRange(18, 42));
        }

        [Test]
        public void HandsOffStillGetsThere()
        {
            var g = new Race();
            while (!g.Over) { Assert.Less(g.Time, Rules.Seconds); g.Step(hands, hands); }
        }

        [Test]
        public void TheyRideOverTheRoof()
        {
            var g = Alone(9500f, 0f, 700f);
            float far = 0f;
            for (int i = 0; i < 150; i++) { g.Step(new Stick { Steer = 1f }, hands); far = Mathf.Max(far, Mathf.Abs(g.Riders[0].A)); }
            Assert.Greater(far, 175f);
            // and out in the open the wall ends
            g = Alone(8000f, 0f, 700f);
            for (int i = 0; i < 100; i++) { g.Step(new Stick { Steer = 1f }, hands); Assert.LessOrEqual(Mathf.Abs(g.Riders[0].A), Track.Half - Rules.Lip + 0.01f); }
        }

        [Test]
        public void AGateGoesToPiecesOnce()
        {
            var gate = Track.Gates[0];
            var g = Alone(gate.S - 5f, gate.Middle, 500f);
            for (int i = 0; i < 10; i++) g.Step(hands, hands);
            Assert.IsTrue(g.Broken[0]);
            Assert.AreEqual(500f * Rules.Crash, g.Riders[0].V, 12f);
            Assert.AreEqual(1, g.Events.Count(e => e.Kind == Ev.Smash));
        }

        [Test]
        public void TheLightCostsToTouchAndPullsBeside()
        {
            Race Behind(float side)
            {
                var g = Alone(2700f, 0f, 700f, 2760f);
                g.Riders[1].Put(2760f, 0f, 700f); g.Riders[0].Put(2700f, side, 700f); g.Riders[0].Safe = 0f;
                return g;
            }
            var hit = Behind(0f); hit.Step(hands, hands);
            Assert.AreEqual(1, hit.Events.Count(e => e.Kind == Ev.Touch));
            Assert.Less(hit.Riders[0].V, 640f);
            var beside = Behind(10f);
            for (int i = 0; i < 20; i++) beside.Step(hands, hands);
            Assert.IsTrue(beside.Riders[0].Draft);
            Assert.Greater(beside.Riders[0].V, beside.Riders[1].V + 5f);
            var away = Behind(40f); away.Step(hands, hands);
            Assert.IsFalse(away.Riders[0].Draft);
        }

        [Test]
        public void TheLightStandsWhereItWent()
        {
            var g = Alone(9400f, 0f, 900f);
            var was = new System.Collections.Generic.List<Vector2>();
            for (int i = 0; i < 60; i++) { g.Step(new Stick { Steer = i < 30 ? 1f : -0.6f }, hands); was.Add(new Vector2(g.Riders[0].S, g.Riders[0].A)); }
            foreach (var v in was)
            {
                if (!g.Riders[0].Wall(v.x, out float a)) { Assert.Greater(v.x, g.Riders[0].S - 3.1f); continue; }
                Assert.Less(Mathf.Abs(Track.Wrap(a - v.y)), 3f);
            }
        }

        [Test]
        public void ThePipeNeverRunsThroughItself()
        {
            // Two pipes, the arches over them, and some air between
            const float apart = 2f * (Track.R + 3.1f) + 8f;
            for (int i = 0; i < Track.P.Length; i += 2)
                for (int j = i + 80; j < Track.P.Length; j += 2)
                    if ((Track.P[i] - Track.P[j]).magnitude < apart) Assert.Fail($"at {i * Track.Step} and {j * Track.Step}");
        }

        [Test]
        public void LightThatGoesOutDoesNotCount()
        {
            bool Hit(float part)
            {
                var g = Alone(2700f, 0f, 700f);
                g.Riders[1].Put(2700f + Rules.Trail(700f) * part, 0f, 700f);
                g.Step(hands, hands);
                return g.Events.Any(e => e.Kind == Ev.Touch);
            }
            Assert.IsTrue(Hit(0.5f));
            Assert.IsTrue(Hit(Rules.Solid - 0.03f));
            Assert.IsFalse(Hit(Rules.Solid + 0.03f));
        }

        [Test]
        public void NobodyIsHitWithoutTouchingTheLight([Values(1, 2, 3, 4)] int seed)
        {
            var g = new Race();
            Brain a = new Brain(0.9f, seed), b = new Brain(0.5f, seed + 50);
            var dice = new System.Random(seed);
            float one = 0f, two = 0f;
            while (!g.Over)
            {
                if (g.Tick % 30 == 0) { one = (float)dice.NextDouble() * 2f - 1f; two = (float)dice.NextDouble() * 2f - 1f; }
                Stick p = a.Think(g, 0), q = b.Think(g, 1);
                p.Steer = Mathf.Clamp(p.Steer + one, -1f, 1f); q.Steer = Mathf.Clamp(q.Steer + two, -1f, 1f);
                g.Step(p, q);
                foreach (var e in g.Events.Where(e => e.Kind == Ev.Touch))
                {
                    var me = g.Riders[e.Who];
                    Assert.IsTrue(g.Riders[1 - e.Who].Wall(me.S, out float wall));
                    // Touching, or just through it in this very step
                    Assert.Less(Mathf.Abs(Track.Wrap(me.A - wall)), 8f);
                }
                g.Events.Clear();
            }
        }

        static readonly Stick dash = new Stick { Dash = true };

        [Test]
        public void ADashIsFasterAndHasToFillUpAgain()
        {
            Race g = Alone(2700f, 0f, 700f), plain = Alone(2700f, 0f, 700f);
            g.Riders[0].Wait = 0f;
            for (int i = 0; i < 60; i++) { g.Step(i % 2 == 0 ? dash : hands, hands); plain.Step(hands, hands); }
            Assert.AreEqual(1, g.Events.Count(e => e.Kind == Ev.Dash));
            Assert.Greater(g.Riders[0].S, plain.Riders[0].S + 20f);
            Assert.Greater(g.Riders[0].V, plain.Riders[0].V + 15f);
            for (int i = 60; i < Rules.DashWait / Rules.Dt + 4; i++) g.Step(i % 2 == 0 ? dash : hands, hands);
            Assert.AreEqual(2, g.Events.Count(e => e.Kind == Ev.Dash));
        }

        [Test]
        public void ADashKnocksTheOtherOneAside([Values(-1, 1)] int way, [Values(0, 1)] int who)
        {
            var g = Alone(2700f, 0f, 700f);
            Rider me = g.Riders[who], them = g.Riders[1 - who];
            me.Put(2700f, 0f, 700f); them.Put(2703f, way * 14f, 700f);
            me.Wait = 0f;
            for (int i = 0; i < 40; i++) { var s = new Stick { Dash = i == 0, Steer = i < 12 ? way : 0f }; g.Step(who == 0 ? s : hands, who == 0 ? hands : s); }
            Assert.AreEqual(1, g.Events.Count(e => e.Kind == Ev.Knock && e.Who == 1 - who));
            Assert.AreEqual(0, g.Events.Count(e => e.Kind == Ev.Knock && e.Who == who));
            Assert.Greater(way * them.A, 30f);
            Assert.Less(them.V, me.V - 60f);
        }

        [Test]
        public void ADashGoesThroughTheLight()
        {
            var g = Alone(2700f, -8f, 700f);
            g.Riders[1].Put(2800f, 0f, 700f); g.Riders[0].Put(2700f, -8f, 700f);
            g.Riders[0].Safe = g.Riders[0].Wait = 0f;
            for (int i = 0; i < 12; i++) g.Step(new Stick { Dash = true, Steer = 1f }, hands);
            Assert.Greater(g.Riders[0].A, 2f);
            Assert.AreEqual(0, g.Events.Count(e => e.Kind == Ev.Touch));
        }

        [Test]
        public void AnArrowPushes()
        {
            var p = Track.Pads[0];
            var g = Alone(p.S - 10f, p.A, 300f);
            for (int i = 0; i < 20; i++) g.Step(hands, hands);
            Assert.AreEqual(1, g.Events.Count(e => e.Kind == Ev.Pad && e.Who == 0));
            Assert.Greater(g.Riders[0].V, 330f);
        }

        [Test]
        public void WhatHandsDoFitsIntoOneNumber()
        {
            Assert.AreEqual(0, new Stick().Pack());
            var s = Stick.Unpack(new Stick { Steer = -1f, Brake = 1f, Dash = true }.Pack());
            Assert.AreEqual((-1f, 1f, true), (s.Steer, s.Brake, s.Dash));
            Assert.AreEqual(Stick.Taps, new Stick { Dash = true }.Pack());
            Assert.AreEqual(0f, Stick.Unpack(0).Steer);
        }
    }
}
