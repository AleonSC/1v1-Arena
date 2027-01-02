using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Wheels.Sim;

namespace Wheels.Tests
{
    /// <summary>The rules of Small Wheels, and bots against each other. How to run these: README, "Tests".</summary>
    public class WheelsTests
    {
        static int Spot(string name) => Array.IndexOf(Park.Spots, name);
        static int Bed => Array.FindIndex(Park.Tops, t => t.Id == "bed");
        static readonly Stick Idle = new Stick { Pop = 1f };
        static Stick Do(float x = 0f, float y = 0f, int kick = 0, int shove = 0, int turn = 0, bool jump = false, bool grab = false) => new Stick { Move = new Vector2(x, y), Kick = kick, Shove = shove, Turn = turn, Jump = jump, Grab = grab, Pop = 1f };
        static List<Kind> Kinds(Game g) => g.Events.Where(e => e.What == What.Trick).Select(e => e.Kind).ToList();

        /// <summary>Puts the first one on the bed.</summary>
        static Game OnBed(float speed)
        {
            var g = new Game();
            ref var r = ref g.R[0];
            r.Pos = new Vector3(14f, 8f, 20f); r.Yaw = 90f; r.Speed = speed; r.Back = Bed; r.Far = 100f;
            return g;
        }

        /// <summary>Throws them up over it, and sees what comes of that.</summary>
        static Game Fly(Func<Game, int, Stick> hold, int steps)
        {
            var g = OnBed(0f);
            g.R[0].Pos.y = 8.1f; g.R[0].Held = hold(g, 0);
            g.Leave(0, new Vector3(6f, 0f, 0f), new Vector3(6f, 7f, 0f), -1);
            for (int i = 0; i < steps; i++) g.Step(hold(g, i), Idle);
            return g;
        }

        [Test]
        public void AFlipOnePaysAndBothAtOnceIsATreFlip()
        {
            CollectionAssert.AreEqual(new[] { Kind.Kickflip, Kind.Air }, Kinds(Fly((_, i) => Do(kick: i == 5 ? 1 : 0), 180)));
            Assert.Contains(Kind.Heelflip, Kinds(Fly((_, i) => Do(kick: i == 5 ? -1 : 0), 180)));
            var both = Kinds(Fly((_, i) => Do(kick: i == 5 ? 1 : 0, shove: i == 9 ? 1 : 0), 180));
            Assert.Contains(Kind.Tre, both);
            Assert.IsFalse(both.Contains(Kind.Kickflip));
        }

        [Test]
        public void SteeringInTheAirShiftsTheLandingALittle()
        {
            Rider Land(float x) { var r = Fly((_, i) => Do(x), 70).R[0]; Assert.AreEqual(0, r.Falls); return r; }
            Assert.AreEqual(20f, Land(0f).Pos.z, 0.01f);
            Assert.That(Land(1f).Pos.z, Is.InRange(14f, 18.5f));
        }

        [Test]
        public void ATapIsAHalfTurnAndHoldingAFullOneButNeverMore()
        {
            float most = 0f;
            Game Turned(Func<int, int> hold) { most = 0f; return Fly((g, i) => { most = Mathf.Max(most, Mathf.Abs(g.R[0].Spin)); return Do(turn: hold(i)); }, 180); }
            var half = Turned(i => i > 4 && i < 8 ? 1 : 0);
            Assert.Contains(Kind.Half, Kinds(half)); Assert.IsTrue(half.R[0].Fakie); Assert.AreEqual(180f, most, 0.01f);
            var full = Turned(i => -1);
            Assert.Contains(Kind.Full, Kinds(full)); Assert.IsFalse(full.R[0].Fakie); Assert.AreEqual(360f, most, 0.01f); Assert.AreEqual(0, full.R[0].Falls);
        }

        [Test]
        public void OneButtonOnFlatGroundIsAnOllieAndATrick()
        {
            Game Flat(Func<int, Stick> hold) { var g = OnBed(8f); for (int i = 0; i < 90; i++) { g.Step(hold(i), Idle); if (i == 11) Assert.AreEqual(State.Air, g.R[0].State); } Assert.AreEqual(0, g.R[0].Falls); return g; }
            Assert.Contains(Kind.Kickflip, Kinds(Flat(i => Do(kick: i == 10 ? 1 : 0))));
            Assert.Contains(Kind.Half, Kinds(Flat(i => Do(turn: i == 10 ? 1 : 0))));
            Flat(i => Do(jump: i >= 10));
        }

        [Test]
        public void ItRollsOnItsPushes()
        {
            var g = new Game();
            for (int i = 0; i < 60; i++) g.Step(Idle, Idle);
            Assert.AreEqual(0f, g.R[0].Speed);
            for (int i = 0; i < 90; i++) g.Step(Do(y: 1f), Idle);
            Assert.Greater(g.R[0].Speed, 8f);
        }

        [Test]
        public void AnOllieJustAfterTheEdgeStillCounts()
        {
            var g = new Game();
            g.R[0].Pos = new Vector3(-47f, 18.8f, 15.4f); g.R[0].Yaw = 0f; g.R[0].Speed = 9f;
            bool up = false;
            for (int i = 0; i < 40; i++) { g.Step(Do(jump: g.R[0].State == State.Air), Idle); up |= g.R[0].Hopped; }
            Assert.IsTrue(up);
        }

        [Test]
        public void StillHoldingOnAtTheGroundIsAFall()
        {
            var g = Fly((s, i) => Do(grab: s.R[0].State == State.Air), 120);
            Assert.AreEqual(1, g.R[0].Falls);
            Assert.AreEqual(0, g.R[0].Score);
        }

        [Test]
        public void TheRivalsThingsCountDouble()
        {
            var g = new Game();
            g.Paint(Spot("pillow"), 1);
            g.Add(0, Kind.Kickflip, 200f, Spot("pillow"));
            Assert.AreEqual(400, g.R[0].Pot);
        }

        [Test]
        public void TheSameThingPaysTwiceAndNoMore()
        {
            var r = new Game().R[0];
            foreach (int spot in new[] { -1, 0, Park.Spots.Length - 1 }) for (int i = 1; i < 6; i++) Assert.AreEqual(Mathf.Min(i, 3), r.Use(spot));
        }

        [Test]
        public void TheFloorSendsYouBackToWhereYouWere()
        {
            var g = new Game();
            g.R[0].Pos = new Vector3(-49f, 24f, -20f); g.R[0].Yaw = 270f; g.R[0].Speed = 8f;
            bool off = false;
            for (int i = 0; i < 400; i++) { g.Step(Idle, Idle); if (g.R[0].State == State.Off) off = true; else if (off) break; }
            Assert.IsTrue(off);
            Assert.AreEqual(State.Ride, g.R[0].State);
            Assert.AreEqual("case", Park.Under(g.R[0].Pos.x, g.R[0].Pos.z).Id);
        }

        [Test]
        public void OnlySomebodyWhoGetsThereCanWin()
        {
            var g = new Game();
            g.R[1].Score = 99999;
            g.Finish(0);
            Assert.AreEqual(Rules.After, g.Left);
            g.Left = Rules.Dt / 2f;
            g.Step(Idle, Idle);
            Assert.AreEqual(0, g.Winner);
        }

        [Test]
        public void TheWayKnowsHowFarItIs()
        {
            for (float s = 0f; s < Park.Long; s += 3f) Assert.AreEqual(s, Park.Along(Park.On(s), s), 0.5f);
            Assert.LessOrEqual(Park.Spots.Length, 30, "they have to fit into 2 bits each");
        }

        // ---------------------------------------------------------------- the stick

        static string Flicked(params (int n, float x, float y)[] way)
        {
            var f = new Flick(); var got = new List<string>();
            foreach (var (n, x, y) in way.Append((9, 0f, 0f)))
                for (int i = 0; i < n; i++)
                {
                    var s = new Stick();
                    f.Step(new Vector2(x, y), 1f / 60f, ref s);
                    if (s.Jump) got.Add("ollie");
                    if (s.Kick != 0) got.Add(s.Kick > 0 ? "kick" : "heel");
                    if (s.Shove != 0) got.Add("shove");
                    if (s.Manual) got.Add("manual");
                }
            return string.Join(",", got);
        }

        [Test]
        public void TricksAreFlicked()
        {
            Assert.AreEqual("ollie", Flicked((12, 0f, -1f), (1, 0f, -0.2f), (1, 0f, 0.6f), (2, 0f, 1f)));
            Assert.AreEqual("kick", Flicked((12, 0f, -1f), (1, -0.3f, -0.2f), (1, -0.6f, 0.6f), (1, -0.7f, 0.7f)));
            Assert.AreEqual("heel", Flicked((12, 0f, -1f), (1, 0.6f, 0.6f), (1, 0.7f, 0.7f)));
            Assert.AreEqual("shove", Flicked((12, 0f, -1f), (1, 0.6f, -0.7f), (1, 0.95f, -0.2f), (1, 1f, 0f)));
            Assert.AreEqual("shove,kick", Flicked((12, 0f, -1f), (1, -0.7f, -0.7f), (1, -1f, 0f), (1, -0.8f, 0.6f), (1, -0.2f, 1f)));
            Assert.AreEqual("", Flicked((12, 0f, -1f)), "letting go is no trick");
            Assert.AreEqual("ollie", Flicked((1, 0f, 0.5f), (2, 0f, 1f)));
            Assert.That(Flicked((12, 0f, -0.35f)), Does.StartWith("manual"));
        }

        [Test]
        public void AnEmptyHandIsAnEmptyNumber()
        {
            Assert.AreEqual(0, Idle.Pack());
            var s = Stick.Unpack(new Stick { Move = new Vector2(-1f, 1f), Kick = -1, Shove = 1, Turn = -1, Pop = 1.12f, Jump = true, Reset = true }.Pack());
            Assert.AreEqual((-1f, 1f, -1, 1, -1, true, false, true), (s.Move.x, s.Move.y, s.Kick, s.Shove, s.Turn, s.Jump, s.Grab, s.Reset));
            Assert.AreEqual(1.1f, s.Pop, 0.03f);
        }

        // ---------------------------------------------------------------- bots

        [TestCase(0.5f, 0.5f, 35, 65)]
        [TestCase(0.9f, 0.9f, 35, 65)]
        [TestCase(0.9f, 0.4f, 70, 100)]
        public void BotsGetHomeAndTheBetterOneWins(float a, float b, int low, int high)
        {
            const int n = 120;
            int won = 0, home = 0; float took = 0f, falls = 0f, score = 0f;
            var seen = new int[13];
            for (int i = 0; i < n; i++)
            {
                var g = new Game(); Brain red = new Brain(a, i + 1), blue = new Brain(b, i + 500001);
                for (int k = 0; k < 9000 && !g.Over; k++) g.Step(red.Think(g, 0), blue.Think(g, 1));
                Assert.IsTrue(g.Over);
                if (g.Winner == 0) won++;
                if (g.R[0].Done) { home++; took += g.R[0].Took; }
                falls += g.R[0].Falls; score += g.R[0].Score;
                foreach (var k in Kinds(g)) seen[(int)k]++;
            }
            TestContext.WriteLine($"{a} v {b}: first wins {100 * won / n}%, home {100 * home / n}% in {took / home:F0} s, {score / n:F0} points, {falls / n:F1} falls; " + string.Join(", ", seen.Select((v, i) => (Kind)i + " " + (v / 2f / n).ToString("F1"))));
            Assert.Greater(home, n * 9 / 10);
            Assert.That(100 * won / n, Is.InRange(low, high));
        }
    }
}
