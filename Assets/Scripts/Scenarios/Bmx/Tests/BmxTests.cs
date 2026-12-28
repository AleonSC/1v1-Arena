using System.Collections.Generic;
using Bmx.Sim;
using NUnit.Framework;
using UnityEngine;
using Tape = Hockey.Sim.Tape;

namespace Bmx.Tests
{
    public class BmxTests
    {
        static readonly Stick None = default;

        static Stick Do(float x = 0f, float y = 0f, int buttons = 0) => new Stick { Move = new Vector2(x, y), Buttons = buttons };

        /// <summary>One rider somewhere, on the way somewhere; the other one far out of the way, and never touched.</summary>
        static Game At(float x, float z, float yaw, float speed = 10f)
        {
            var g = new Game(1);
            g.R[0].Pos = new Vector3(x, Park.Height(x, z), z); g.R[0].Yaw = yaw; g.R[0].Speed = speed;
            g.R[0].Vel = Game.Along(yaw, Park.Normal(x, z)) * speed;
            g.R[0].Safe = 1e6f;
            return g;
        }

        static bool Until(Game g, System.Func<bool> done, Stick held = default, float seconds = 6f)
        {
            for (int i = 0; i < seconds * 60f; i++) { if (done()) return true; g.Step(held, None); }
            return done();
        }

        static Moment? Find(Game g, Happening what, int who = 0) { foreach (var e in g.Events) if (e.What == what && e.Who == who) return e; return null; }

        /// <summary>Just off the wall.</summary>
        static void OnWall(out Game g, Stick up = default)
        {
            var it = g = At(0f, 10f, 0f, 12f);
            Assert.IsTrue(Until(it, () => it.R[0].State == State.Air, up), "never left the wall");
        }

        [Test]
        public void TheParkHasNoCliffsInsideTheRim()
        {
            for (float x = -30.8f; x < 30.8f; x += 0.1f)
                for (float z = -20.8f; z < 20.8f; z += 0.1f)
                    if (Park.Inside(x, z) > 0.1f && Park.Inside(x + 0.1f, z) > 0.1f)
                        Assert.Less(Mathf.Abs(Park.Height(x + 0.1f, z) - Park.Height(x, z)), 0.36f, $"{x} {z}");
        }

        [Test]
        public void TheRimSaysWhichWayIsIn()
        {
            Assert.AreEqual(0f, Park.Inside(Park.HalfX, 0f), 0.001f);
            Assert.AreEqual(0f, Park.Inside(0f, -Park.HalfZ), 0.001f);
            Assert.Greater(Park.In(28f, 0f).x * -1f, 0.99f);
            Assert.Greater(Park.In(0f, -19f).z, 0.99f);
            Assert.AreEqual(Park.Rim, Park.Height(Park.HalfX, 0f), 0.001f);
            Assert.AreEqual(0f, Park.Height(-10f, 8f), 0.001f);
        }

        [Test]
        public void EveryRailIsAboveWhatItStandsOn()
        {
            foreach (var rail in Park.Rails)
                for (float s = 0f; s <= rail.Long; s += 0.2f)
                {
                    var p = rail.At(s, out var way);
                    float over = p.y - Park.Height(p);
                    Assert.Greater(over, 0.2f, $"{rail.Spot} at {p}");
                    Assert.AreEqual(1f, way.magnitude, 0.001f);
                    Assert.AreEqual(s, rail.Closest(p, out float apart), 0.05f);
                    Assert.AreEqual(0f, apart, 0.02f);
                }
        }

        [Test]
        public void EverySpotIsFoundWhereItsMiddleIs()
        {
            foreach (var s in new[] { Spot.Box, Spot.Spine, Spot.Volcano, Spot.Rolls }) Assert.AreEqual(s, Park.At(Park.Middle(s)));
            Assert.AreEqual(Spot.North, Park.At(new Vector3(0f, 2f, 20f)));
            Assert.AreEqual(Spot.South, Park.At(new Vector3(0f, 2f, -20f)));
            Assert.AreEqual(Spot.East, Park.At(new Vector3(30f, 2f, 0f)));
            Assert.AreEqual(Spot.West, Park.At(new Vector3(-30f, 2f, 0f)));
        }

        [Test]
        public void ItRollsByItselfAndFasterWithAPush()
        {
            Game g = At(-11f, 7f, 90f, 2f), f = At(-11f, 7f, 90f, 2f);
            for (int i = 0; i < 100; i++) { g.Step(None, None); f.Step(Do(0f, 1f), None); }
            Assert.Greater(g.R[0].Speed, 7f);
            Assert.Less(g.R[0].Speed, Rules.Cruise + 0.1f);
            Assert.AreEqual(State.Ride, g.R[0].State);
            Assert.Greater(f.R[0].Pos.x, g.R[0].Pos.x + 1f);
        }

        [Test]
        public void PedallingHarderBeatsASprint()
        {
            Game f = At(-24f, 9.3f, 90f, 5f), h = At(-24f, 9.3f, 90f, 5f);
            for (int i = 0; i < 120; i++) { f.Step(Do(0f, 1f), None); h.Step(Do(buttons: Stick.Pedal), None); }
            Assert.AreEqual(State.Ride, h.R[0].State);
            Assert.Greater(h.R[0].Speed, f.R[0].Speed + 1f);
            Assert.Less(h.R[0].Speed, Rules.Hard + 0.1f);
            Assert.Greater(h.R[0].Pos.x, f.R[0].Pos.x + 1.5f);
            // The brake is still a brake
            for (int i = 0; i < 60; i++) h.Step(Do(0f, -1f, Stick.Pedal), None);
            Assert.Less(h.R[0].Speed, Rules.Slow + 0.5f);
        }

        [Test]
        public void PedallingHarderGoesHigherOffTheWallAndNoFlipComesOfIt()
        {
            float Top(Stick held)
            {
                var g = At(-11f, 3f, 0f, 9f);
                float top = 0f;
                Assert.IsTrue(Until(g, () => g.R[0].State == State.Air, held));
                Assert.IsTrue(Until(g, () => { top = Mathf.Max(top, g.R[0].Pos.y); return g.R[0].State != State.Air; }, held));
                Assert.AreEqual(State.Ride, g.R[0].State);
                Assert.IsFalse(Find(g, Happening.Trick).HasValue);
                return top;
            }
            Assert.Greater(Top(Do(buttons: Stick.Pedal)), Top(None) + 1f);
        }

        [Test]
        public void ABunnyHopIsOnePressAndNoCrouch()
        {
            var g = At(-24f, 9.3f, 90f);
            g.Step(Do(buttons: Stick.Hop), None);
            Assert.AreEqual(State.Air, g.R[0].State);
            Assert.IsTrue(g.R[0].Bunny);
            Assert.AreEqual(0f, g.R[0].Crouch);
            float top = 0f;
            Assert.IsTrue(Until(g, () => { top = Mathf.Max(top, g.R[0].Pos.y); return g.R[0].State != State.Air; }, Do(buttons: Stick.Hop), 2f));
            Assert.AreEqual(State.Ride, g.R[0].State);
            Assert.Greater(top, 0.7f);
            Assert.Less(top, 1.2f);
            // Held on, it stays one
            for (int i = 0; i < 40; i++) { g.Step(Do(buttons: Stick.Hop), None); Assert.AreEqual(State.Ride, g.R[0].State); }
        }

        [Test]
        public void ABunnyHopLeavesTimeForABarspin()
        {
            var g = At(-24f, 9.3f, 90f);
            g.Step(Do(buttons: Stick.Hop), None);
            for (int i = 0; i < 8; i++) g.Step(None, None);
            g.Step(Do(buttons: Stick.Bars), None);
            Until(g, () => g.R[0].State != State.Air);
            Assert.AreEqual(State.Ride, g.R[0].State);
            Assert.AreEqual(Kind.Bars, Find(g, Happening.Trick).Value.Kind);
        }

        [Test]
        public void ABunnyHopOnTheWayUpWaitsForTheLip()
        {
            OnWall(out var low);
            var g = At(0f, 10f, 0f, 12f);
            Until(g, () => g.R[0].Pos.y > 0.8f);
            g.Step(Do(buttons: Stick.Hop), None);
            Assert.AreEqual(State.Ride, g.R[0].State);
            Until(g, () => g.R[0].State == State.Air);
            Assert.IsTrue(g.R[0].Wall);
            Assert.Greater(g.R[0].AirLong, low.R[0].AirLong + 0.1f);
        }

        [Test]
        public void ABunnyHopGetsOntoTheRailAndOffAgain()
        {
            var g = At(-19f, 11.5f, 90f, 9.5f);
            Until(g, () => g.R[0].Pos.x > -17f);
            g.Step(Do(buttons: Stick.Hop), None);
            Assert.IsTrue(Until(g, () => g.R[0].State == State.Grind, None, 2f), $"{g.R[0].State} {g.R[0].Pos}");
            for (int i = 0; i < 20; i++) g.Step(None, None);
            g.Step(Do(buttons: Stick.Hop), None);
            Assert.AreEqual(State.Air, g.R[0].State);
            Assert.IsTrue(Until(g, () => g.R[0].State == State.Ride, None, 2f));
        }

        [Test]
        public void TheWallSendsYouUpAndBackDownFacingIn()
        {
            OnWall(out var g);
            ref var r = ref g.R[0];
            Assert.IsTrue(r.Wall);
            Assert.AreEqual(Spot.North, r.From);
            Assert.Greater(r.AirLong, 1.2f);
            Assert.Less(r.AirLong, 2.8f);
            float top = 0f;
            Assert.IsTrue(Until(g, () => { top = Mathf.Max(top, g.R[0].Pos.y); return g.R[0].State != State.Air; }));
            Assert.AreEqual(State.Ride, g.R[0].State, "a plain jump always lands");
            Assert.Greater(top, Park.Rim + 1.5f);
            Assert.Greater(g.R[0].Pos.z, 14f);
            Assert.Greater(-Mathf.Cos(g.R[0].Yaw * Mathf.Deg2Rad), 0.8f, "rides back in");
            Assert.Greater(g.R[0].Speed, 5f);
        }

        [Test]
        public void ItLandsWhenItSaidItWould()
        {
            OnWall(out var g);
            float said = g.R[0].AirLong;
            Until(g, () => g.R[0].State != State.Air);
            Assert.AreEqual(said, g.R[0].AirTime, 0.03f);
        }

        [Test]
        public void LettingGoAtTheLipGoesHigher()
        {
            OnWall(out var low);
            var g = At(0f, 10f, 0f, 12f);
            for (int i = 0; i < 400 && g.R[0].State == State.Ride; i++) g.Step(Do(buttons: Park.Inside(g.R[0].Pos.x, g.R[0].Pos.z) > 0.9f ? Stick.Jump : 0), None);
            Assert.Greater(g.R[0].AirLong, low.R[0].AirLong + 0.2f);
        }

        [Test]
        public void TooSlowForTheWallTurnsRound()
        {
            var g = At(0f, 16f, 0f, 4f);
            for (int i = 0; i < 240; i++) g.Step(Do(0f, -1f), None);
            Assert.AreEqual(State.Ride, g.R[0].State);
            Assert.AreEqual(0, g.R[0].Falls);
            Assert.Greater(Park.Inside(g.R[0].Pos.x, g.R[0].Pos.z), 0.1f);
        }

        [Test]
        public void SpinsComeToRestWhereTheyCanLand()
        {
            OnWall(out var g);
            for (int i = 0; i < 40; i++) g.Step(Do(1f), None); // about a turn, let go somewhere in between
            Until(g, () => g.R[0].State != State.Air);
            Assert.AreEqual(State.Ride, g.R[0].State);
            var t = Find(g, Happening.Trick);
            Assert.IsTrue(t.HasValue);
            Assert.IsTrue(t.Value.Kind >= Kind.Spin180 && t.Value.Kind <= Kind.Spin540);
        }

        [TestCase(-1f, Kind.Backflip)]
        [TestCase(1f, Kind.Frontflip)]
        public void PullingBackFlipsBackwards(float y, Kind kind)
        {
            OnWall(out var g);
            for (int i = 0; i < 46; i++) g.Step(Do(0f, y), None);
            Until(g, () => g.R[0].State != State.Air);
            Assert.AreEqual(State.Ride, g.R[0].State);
            Assert.AreEqual(kind, Find(g, Happening.Trick).Value.Kind);
        }

        [Test]
        public void SprintingUpTheRampIsNoFrontflip()
        {
            OnWall(out var g, Do(0f, 1f));
            Until(g, () => g.R[0].State != State.Air, Do(0f, 1f));
            Assert.AreEqual(State.Ride, g.R[0].State);
            Assert.IsFalse(Find(g, Happening.Trick).HasValue);
        }

        [Test]
        public void HoldingOnTooLongHurts()
        {
            var falls = 0;
            for (int n = 0; n < 12; n++)
            {
                var g = At(0f, 10f, 0f, 9f + n * 0.25f);
                Until(g, () => g.R[0].State == State.Air);
                Until(g, () => g.R[0].State != State.Air, Do(0f, -1f));
                if (g.R[0].State == State.Down) falls++;
            }
            Assert.Greater(falls, 4);
        }

        [Test]
        public void SupermanAtTheGroundIsAFallAndCostsTheCombo()
        {
            OnWall(out var g);
            g.R[0].Pot = 700; g.R[0].Times = 2; g.R[0].Kinds = 6;
            Until(g, () => g.R[0].State != State.Air, Do(buttons: Stick.Super));
            Assert.AreEqual(State.Down, g.R[0].State);
            Assert.AreEqual(1400, Find(g, Happening.Crash).Value.Much);
            Assert.AreEqual(0, g.R[0].Worth);
            Until(g, () => g.R[0].State == State.Ride);
            Assert.AreEqual(0, g.R[0].Score);
        }

        [Test]
        public void SupermanLetGoInTimeCounts()
        {
            OnWall(out var g);
            Until(g, () => g.R[0].AirTime > g.R[0].AirLong - 0.4f, Do(buttons: Stick.Super));
            Until(g, () => g.R[0].State != State.Air);
            Assert.AreEqual(State.Ride, g.R[0].State);
            Assert.AreEqual(Kind.Super, Find(g, Happening.Trick).Value.Kind);
        }

        [TestCase(Stick.Bars, Kind.Bars)]
        [TestCase(Stick.Whip, Kind.Whip)]
        public void OnePressIsOneTrick(int button, Kind kind)
        {
            OnWall(out var g);
            g.Step(None, None);
            g.Step(Do(buttons: button), None);
            Until(g, () => g.R[0].State != State.Air);
            Assert.AreEqual(kind, Find(g, Happening.Trick).Value.Kind);
            Assert.AreEqual(1, kind == Kind.Bars ? g.R[0].Barspins : g.R[0].Whips);
        }

        [TestCase(Stick.Bars)]
        [TestCase(Stick.Whip)]
        public void HoldingTheButtonIsStillOneTrick(int button)
        {
            OnWall(out var g);
            Until(g, () => g.R[0].State != State.Air, Do(buttons: button));
            Assert.AreEqual(State.Ride, g.R[0].State);
            Assert.AreEqual(1, g.R[0].Barspins + g.R[0].Whips);
        }

        [Test]
        public void APressDuringATrickStartsTheNextOne()
        {
            OnWall(out var g);
            g.Step(Do(buttons: Stick.Whip), None);
            Until(g, () => g.R[0].TrickAt > Rules.Tailwhip - 0.2f);
            g.Step(Do(buttons: Stick.Bars), None);
            Until(g, () => g.R[0].State != State.Air);
            Assert.AreEqual(1, g.R[0].Whips);
            Assert.AreEqual(1, g.R[0].Barspins);
        }

        [Test]
        public void ASupermanHeldFromTheRampOnBeginsInTheAir()
        {
            var g = At(0f, 10f, 0f, 11f);
            Until(g, () => g.R[0].Pos.y > 1.6f);
            Until(g, () => g.R[0].State == State.Air && g.R[0].Stretch > 0.9f, Do(buttons: Stick.Super));
            Assert.AreEqual(Trick.Super, g.R[0].Trick);
        }

        [Test]
        public void KnockedOutOfTheAirTheyComeDown()
        {
            OnWall(out var g);
            Until(g, () => g.R[0].Vel.y < 1f);
            g.R[0].Safe = 0f; g.R[1] = g.R[0];
            g.R[1].Pos += Vector3.right * 0.3f; g.R[1].Vel = Vector3.right * 14f;
            g.Step(None, None);
            Assert.AreEqual(State.Down, g.R[0].State);
            Assert.Greater(g.R[0].Pos.y, Park.Height(g.R[0].Pos) + 1f);
            Until(g, () => g.R[0].DownFor < 0.5f);
            Assert.AreEqual(Park.Height(g.R[0].Pos), g.R[0].Pos.y, 0.09f);
        }

        [Test]
        public void AfterTheEndTheyRollOnButNothingCounts()
        {
            var g = At(0f, -5f, 0f, 9f);
            g.R[0].Score = 100; g.Left = 0.01f;
            Until(g, () => g.Over);
            var at = g.R[0].Pos;
            for (int i = 0; i < 90; i++) g.Step(Do(0f, 1f, Stick.All), None);
            Assert.Greater((g.R[0].Pos - at).magnitude, 1f);
            Assert.Less(g.R[0].Speed, 4f);
            Assert.AreEqual(100, g.R[0].Score);
            Assert.AreEqual(0, g.Winner);
        }

        [Test]
        public void ItCountsOnceYouHaveRiddenOn()
        {
            OnWall(out var g);
            g.Step(None, None);
            g.Step(Do(buttons: Stick.Bars), None);
            Until(g, () => g.R[0].State != State.Air);
            Assert.AreEqual(0, g.R[0].Score);
            int worth = g.R[0].Worth;
            Assert.Greater(worth, 100);
            Until(g, () => g.R[0].Score > 0, Do(0f, -1f), 2f);
            Assert.AreEqual(worth, g.R[0].Score);
            Assert.AreEqual(0, g.R[0].Worth);
        }

        [Test]
        public void DifferentTricksMultiplyAndTheSameOneWearsOff()
        {
            var r = new Rider();
            Assert.AreEqual(1f, Game.Fresh(r, Kind.Bars), 0.001f);
            r.OldA = (int)Kind.Bars | (int)Kind.Whip << 5 | (int)Kind.Bars << 10;
            Assert.AreEqual(1f / (1f + 2f * Rules.Stale), Game.Fresh(r, Kind.Bars), 0.001f);
            OnWall(out var g);
            for (int i = 0; i < 30; i++) g.Step(Do(1f, 0f, Stick.Bars), None);
            Until(g, () => g.R[0].State != State.Air);
            Assert.Greater(g.R[0].Times, 1);
        }

        [Test]
        public void AHopOntoTheRailGrindsAndGoesOn()
        {
            var g = At(-19f, 11.5f, 90f, 9.5f);
            while (g.R[0].Pos.x < -17f) g.Step(Do(buttons: Stick.Jump), None);
            Assert.IsTrue(Until(g, () => g.R[0].State == State.Grind, None, 2f), $"{g.R[0].State} {g.R[0].Pos}");
            Assert.IsTrue(Until(g, () => g.R[0].State == State.Ride, None, 4f));
            Assert.AreEqual(Kind.Grind, Find(g, Happening.Trick).Value.Kind);
            Assert.AreEqual(0, g.R[0].Falls);
        }

        [Test]
        public void TheBoxLeadsOntoTheRainbow()
        {
            var g = At(-11f, 3.3f, 90f, 9.5f);
            Assert.IsTrue(Until(g, () => g.R[0].State == State.Grind, None, 3f), $"{g.R[0].State} {g.R[0].Pos}");
            Assert.AreEqual(Spot.Rainbow, Park.Rails[g.R[0].Rail].Spot);
        }

        [Test]
        public void GoldIsWorthTwice()
        {
            int Points(Spot hot)
            {
                OnWall(out var g);
                g.Hot = hot; g.HotLeft = 50f;
                g.Step(None, None);
                g.Step(Do(buttons: Stick.Whip), None);
                Until(g, () => g.R[0].State != State.Air);
                return Find(g, Happening.Trick).Value.Much;
            }
            Assert.AreEqual(2 * Points(Spot.South), Points(Spot.North));
        }

        [Test]
        public void TheGoldSpotMovesAndNeverStays()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                var g = new Game(seed);
                var last = Spot.None;
                for (int i = 0; i < 60 * 118; i++)
                {
                    g.Step(None, None);
                    foreach (var e in g.Events) if (e.What == Happening.Hot) { Assert.AreNotEqual(last, g.Hot); last = g.Hot; Assert.IsTrue(g.Hot > Spot.None && g.Hot < Spot.Count); }
                    g.Events.Clear();
                }
                Assert.Greater(g.Hots, 4);
            }
        }

        static Game Meeting(float a, float b)
        {
            var g = new Game(1);
            g.R[0] = At(-10f, 8.3f, 90f, a).R[0];
            g.R[1] = At(-8.9f, 8.3f, 270f, b).R[0];
            g.R[0].Safe = g.R[1].Safe = 0f;
            g.R[1].Pot = 500; g.R[1].Times = 2; g.R[1].Kinds = 6;
            for (int i = 0; i < 10; i++) g.Step(None, None);
            return g;
        }

        [Test]
        public void TheFasterOneTakesHalfOfWhatTheOtherHadNotGotHome()
        {
            var g = Meeting(11f, 5f);
            Assert.AreEqual(State.Down, g.R[1].State);
            Assert.AreEqual(500, g.R[0].Score);
            Assert.AreEqual(0, g.R[1].Worth);
            Assert.AreEqual(State.Ride, g.R[0].State);
        }

        [Test]
        public void EquallyFastIsOnlyShoulders()
        {
            var g = Meeting(9f, 9f);
            Assert.AreEqual(State.Ride, g.R[0].State);
            Assert.AreEqual(State.Ride, g.R[1].State);
            Assert.AreEqual(0, g.R[0].Score);
            Assert.IsTrue(Find(g, Happening.Bounce).HasValue);
        }

        [Test]
        public void WhatIsStillInTheAirAtTheEndCounts()
        {
            OnWall(out var g);
            g.Left = 0.1f;
            for (int i = 0; i < 30; i++) g.Step(Do(1f), None);
            Assert.IsFalse(g.Over);
            Until(g, () => g.Over);
            Assert.AreEqual(0, g.Winner);
            Assert.Greater(g.R[0].Score, 0);
        }

        [Test]
        public void LevelAtTheEndTheNextPointsWin()
        {
            var g = At(-24f, 8.3f, 90f);
            g.Left = 0.05f;
            Until(g, () => g.Sudden, None, 9f);
            Assert.IsTrue(g.Sudden);
            Assert.IsFalse(g.Over);
            g.R[0].Score = 10;
            g.Step(None, None);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(0, g.Winner);
        }

        [Test]
        public void AllOfItFitsOnTheTapeAndComesBackTheSame()
        {
            var g = new Game(5);
            Brain a = new Brain(0.7f, 1), b = new Brain(0.7f, 2);
            for (int i = 0; i < 900; i++) g.Step(a.Think(g, 0), b.Think(g, 1));
            var data = new float[Game.Size];
            var t = new Tape(data).Start(true);
            g.Sync(t);
            Assert.AreEqual(Game.Size, t.At);
            var copy = new Game(0);
            copy.Sync(new Tape(data).Start(false));
            // And from there on it's the same game
            var hold = Do(0.6f, -1f, Stick.Bars);
            for (int i = 0; i < 300; i++) { g.Step(hold, None); copy.Step(hold, None); }
            float[] x = new float[Game.Size], y = new float[Game.Size];
            g.Sync(new Tape(x).Start(true)); copy.Sync(new Tape(y).Start(true));
            for (int i = 0; i < x.Length; i++) Assert.AreEqual(x[i], y[i], 0f, "number " + i);
        }

        [TestCase(0f)]
        [TestCase(0.5f)]
        [TestCase(1f)]
        public void BotsPlayWholeRounds(float skill)
        {
            for (int k = 0; k < 6; k++)
            {
                var g = new Game(k * 13);
                Brain a = new Brain(skill, k), b = new Brain(skill, k + 50);
                int steps = 0;
                while (!g.Over && steps++ < 60 * 160)
                {
                    g.Step(a.Think(g, 0), b.Think(g, 1));
                    g.Events.Clear();
                    foreach (var r in g.R)
                    {
                        Assert.IsFalse(float.IsNaN(r.Pos.x + r.Pos.y + r.Pos.z + r.Yaw + r.Speed));
                        Assert.Greater(Park.Inside(r.Pos.x, r.Pos.z), -0.05f);
                        Assert.Greater(r.Pos.y, Park.Height(r.Pos) - 0.15f);
                        Assert.Less(r.Pos.y, 16f);
                    }
                }
                Assert.IsTrue(g.Over);
                Assert.Greater(g.R[0].Score + g.R[1].Score, 1000);
            }
        }

        [Test]
        public void TheBetterBotWins()
        {
            int won = 0;
            for (int k = 0; k < 10; k++)
            {
                var g = new Game(k);
                Brain a = new Brain(0.15f, k), b = new Brain(0.9f, k + 50);
                while (!g.Over) { g.Step(a.Think(g, 0), b.Think(g, 1)); g.Events.Clear(); }
                if (g.Winner == 1) won++;
            }
            Assert.Greater(won, 7);
        }

        /// <summary>Whatever anybody does with their sticks, nobody leaves the park.</summary>
        [Test]
        public void NothingYouCanPressBreaksIt()
        {
            var dice = new System.Random(3);
            for (int k = 0; k < 12; k++)
            {
                var g = new Game(k);
                Stick a = default, b = default;
                for (int i = 0; i < 60 * 60; i++)
                {
                    if (dice.Next(14) == 0) a = Do(dice.Next(3) - 1, dice.Next(3) - 1, dice.Next(Stick.All + 1));
                    if (dice.Next(14) == 0) b = Do(dice.Next(3) - 1, dice.Next(3) - 1, dice.Next(Stick.All + 1));
                    g.Step(a, b);
                    g.Events.Clear();
                    foreach (var r in g.R)
                    {
                        Assert.Greater(Park.Inside(r.Pos.x, r.Pos.z), -0.05f);
                        Assert.Greater(r.Pos.y, Park.Height(r.Pos) - 0.15f);
                        r.Stand(out var ahead, out var up);
                        Assert.AreEqual(1f, ahead.magnitude, 0.01f);
                        Assert.AreEqual(0f, Vector3.Dot(ahead, up), 0.01f);
                    }
                }
            }
        }

        [Test]
        public void APressBetweenTwoStepsIsNotLost()
        {
            var h = new Hands();
            h.Read(Vector2.zero, Stick.Bars); h.Read(Vector2.zero, 0);
            Assert.IsTrue(h.Take().Has(Stick.Bars));
            Assert.IsFalse(h.Take().Has(Stick.Bars));
            // And over the wire
            var host = new Hands(); var d = new float[Hands.Size];
            h.Write(d, 1); host.Hear(d); host.Take(); host.Take();
            h.Read(Vector2.zero, Stick.Whip); h.Read(Vector2.zero, 0);
            h.Write(d, 1); host.Hear(d);
            Assert.IsTrue(host.Take().Has(Stick.Whip));
            Assert.IsFalse(host.Take().Has(Stick.Whip));
            h.Read(Vector2.zero, Stick.Hop | Stick.Pedal); h.Read(Vector2.zero, Stick.Pedal);
            h.Write(d, 1); host.Hear(d);
            Assert.AreEqual(Stick.Hop | Stick.Pedal, host.Take().Buttons);
            Assert.AreEqual(Stick.Pedal, host.Take().Buttons);
        }
    }
}
