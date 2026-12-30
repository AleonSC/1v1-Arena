using System;
using System.Linq;
using NUnit.Framework;
using Rc.Sim;
using UnityEngine;

namespace Rc.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class RcTests
    {
        static readonly Stick still = default;
        static readonly int[] places = { 0, 1, 2 };
        static void Run(Game g, float seconds, Func<Stick> a = null, Func<Stick> b = null) { for (int i = 0; i < Mathf.RoundToInt(seconds / Rules.Frame); i++) g.Step(a?.Invoke() ?? still, b?.Invoke() ?? still); }
        static int Many(Game g, Ev kind, int who = 0) => g.Events.Count(e => e.Kind == kind && e.Who == who);
        static readonly Stick gas = new Stick { Gas = 1f };

        /// <summary>Just after green, with these cars.</summary>
        static Game Green(int place, Model a = Model.Buggy, Model b = Model.Rally, int seed = 3)
        {
            var g = new Game(seed, place);
            g.Cars[0].Model = a; g.Cars[1].Model = b;
            g.Step(new Stick { Ok = true }, new Stick { Ok = true });
            while (g.Phase != Phase.Race) g.Step(still, still);
            g.Events.Clear();
            return g;
        }
        /// <summary>Somewhere along the track, facing its way.</summary>
        static void Put(Game g, int p, float along, float left, float pace = 0f)
        {
            var c = g.Cars[p];
            g.Track.At(along, left, out c.Pos, out var way);
            c.At = g.Track.Index(along); c.Far = along; c.Laps = 0;
            c.Yaw = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg; c.Vel = way * pace; c.Spin = 0f; c.High = c.Up = 0f; c.Flies = false;
        }
        static (Game Game, float Took) Race(int place, float skill, int seed, float most = 200f)
        {
            var g = new Game(seed, place);
            Brain a = new Brain(skill, seed * 7), b = new Brain(skill, seed * 13);
            for (int i = 0; i < most * 60 && !g.Over; i++) { g.Step(Stick.Unpack(a.Think(g, 0).Pack()), Stick.Unpack(b.Think(g, 1).Pack())); if (g.Events.Count > 2000) g.Events.Clear(); }
            return (g, g.Time);
        }

        // ---------------------------------------------------------------- picking a car

        [Test]
        public void TheyPickACarFirst()
        {
            var g = new Game(3, 0);
            Assert.AreEqual(Phase.Pick, g.Phase);
            Assert.AreNotEqual(g.Cars[0].Model, g.Cars[1].Model);
            for (int i = 0; i < 3; i++) { g.Step(new Stick { Right = true }, still); g.Step(new Stick { Right = true }, still); g.Step(still, still); Assert.AreEqual((Model)((i + 1) % 3), g.Cars[0].Model, "once for each press, and round again"); }
            g.Step(new Stick { Left = true }, still);
            Assert.AreEqual(Model.Rally, g.Cars[0].Model, "both may have the same");
            Assert.AreEqual(Model.Rally, g.Cars[1].Model);
            g.Step(new Stick { Ok = true }, still); g.Step(new Stick { Right = true }, still);
            Assert.AreEqual(Model.Rally, g.Cars[0].Model, "settled");
            Assert.AreEqual(Phase.Pick, g.Phase, "waits for the other one");
            g.Step(still, new Stick { Ok = true });
            Assert.AreEqual(Phase.Count, g.Phase);
        }

        [Test]
        public void NobodyWaitsForEver()
        {
            var g = new Game(3, 0);
            Run(g, Rules.PickFor + 0.1f);
            Assert.AreEqual(Phase.Count, g.Phase);
            var at = g.Cars[0].Pos;
            Run(g, Rules.CountFor - 0.3f, () => gas, () => gas);
            Assert.AreEqual(at, g.Cars[0].Pos, "nobody goes before green");
            Run(g, 0.8f, () => gas, () => gas);
            Assert.AreEqual(Phase.Race, g.Phase);
            CollectionAssert.AreEqual(new[] { 3, 2, 1, 0 }, g.Events.Where(e => e.Kind == Ev.Light).Select(e => e.N));
            Assert.Greater((g.Cars[0].Pos - at).magnitude, 0.1f);
        }

        [Test]
        public void NoCarIsTheBestAtEverything()
        {
            foreach (var one in Rules.Kits)
                foreach (var other in Rules.Kits)
                    if (one.Name != other.Name) Assert.IsTrue(one.Speed > other.Speed || one.Grip > other.Grip || one.Weight > other.Weight, one.Name + " has nothing on the " + other.Name);
            Assert.AreEqual(Rules.Kits.Max(k => k.Top), Rules.Kits[(int)Model.Rally].Top);
            Assert.AreEqual(Rules.Kits.Max(k => k.Mass), Rules.Kits[(int)Model.Truck].Mass);
            Assert.AreEqual(1f, Rules.Kits[(int)Model.Buggy].Lands);
        }

        // ---------------------------------------------------------------- driving

        [Test]
        public void BoostIsFasterAndRunsOut([ValueSource(nameof(places))] int place)
        {
            float Far(bool boost) { var g = Green(place); Put(g, 0, 7f, 0f); Put(g, 1, 20f, 0f); g.Cars[0].Boost = 1f; Run(g, 0.9f, () => new Stick { Gas = 1f, Boost = boost }); return g.Cars[0].Far; }
            Assert.Greater(Far(true), Far(false) + 0.3f);
            var h = Green(place); h.Cars[0].Boost = 0.2f; Put(h, 1, 20f, 0f);
            Run(h, 1.5f, () => new Stick { Boost = true });
            Assert.AreEqual(0f, h.Cars[0].Boost, 0.01f);
            Assert.IsFalse(h.Cars[0].Fast);
        }

        [Test]
        public void ABatteryFillsItOnceAndComesBack([ValueSource(nameof(places))] int place)
        {
            var g = Green(place); var b = g.Track.Batteries[0];
            g.Cars[0].Boost = 0f;
            Put(g, 1, b.x + g.Track.Long * 0.5f, 0f);
            Put(g, 0, b.x, b.y);
            Run(g, 0.1f);
            Assert.AreEqual(Rules.BoostBattery, g.Cars[0].Boost, 0.01f);
            Assert.AreEqual(1, Many(g, Ev.Battery));
            Run(g, 1f);
            Assert.AreEqual(1, Many(g, Ev.Battery));
            Put(g, 0, b.x + 3f, 0f);
            Run(g, Rules.BatteryBack);
            Assert.AreEqual(0f, g.Gone[0]);
        }

        [Test]
        public void ItIsSlowerOffTheTrack()
        {
            foreach (var k in Rules.Kits) Assert.Less(k.Rough, 1f);
            float Pace(float left) { var g = Green(2, Model.Rally); Put(g, 1, 30f, 0f); Put(g, 0, 26f, left, 4f); Run(g, 0.4f, () => gas); return g.Cars[0].Pace; }
            Assert.Greater(Pace(0f), Pace(1.3f) + 0.4f);
        }

        [Test]
        public void ARampMakesItFly([ValueSource(nameof(places))] int place)
        {
            var g = Green(place); var r = g.Track.Ramps[0];
            Put(g, 1, 25f, 0f);
            var c = g.Cars[0];
            int at = g.Track.Near(r.At, 0, Track.Points / 2);
            Put(g, 0, at * g.Track.Step - 1.3f, g.Track.Aside(r.At, at), 4.6f);
            float high = 0f;
            for (int i = 0; i < 70; i++) { g.Step(gas, still); high = Mathf.Max(high, c.High); }
            Assert.AreEqual(1, Many(g, Ev.Jump));
            Assert.Greater(high, r.High);
            Assert.IsFalse(c.Flies);
            Assert.AreEqual(1, Many(g, Ev.Land));
        }

        [Test]
        public void FarOffItIsPutBack([ValueSource(nameof(places))] int place)
        {
            var g = Green(place); Put(g, 0, 7f, 0f); Put(g, 1, 25f, 0f);
            var c = g.Cars[0]; float before = c.Far;
            c.Yaw += -90f; c.Vel = c.Ahead * 4f;
            for (int i = 0; i < 600 && c.Act != Act.Fetched; i++) g.Step(gas, still);
            Assert.AreEqual(Act.Fetched, c.Act);
            Assert.AreEqual(1, Many(g, Ev.Lost));
            Assert.Less(Mathf.Abs(g.Track.Aside(c.Pos, c.At)), 0.05f);
            Assert.AreEqual(before, c.Far, 3f, "it gains nothing by it");
            Run(g, Rules.FetchFor + 0.05f);
            Assert.AreEqual(Act.Drive, c.Act);
        }

        [Test]
        public void TheHeavierOneShoves()
        {
            float Moved(Model hit)
            {
                var g = Green(2, Model.Truck, hit);
                Put(g, 0, 26f, 0f, 4f); Put(g, 1, 27.1f, 0f);
                Run(g, 0.35f, () => gas);
                Assert.Greater(Many(g, Ev.Bump), 0);
                return g.Cars[1].Far;
            }
            Assert.Greater(Moved(Model.Buggy), Moved(Model.Truck) + 0.1f);
        }

        [Test]
        public void NobodyDrivesThroughAnybody([ValueSource(nameof(places))] int place)
        {
            var g = Green(place, Model.Truck, Model.Buggy);
            for (int i = 0; i < 60 * 40; i++)
            {
                g.Step(gas, gas);
                Car a = g.Cars[0], b = g.Cars[1];
                Assert.IsFalse(float.IsNaN(a.Pos.x + b.Pos.x + a.Yaw + b.Yaw));
                if (a.Act != Act.Fetched && b.Act != Act.Fetched && Mathf.Abs(a.High - b.High) < 0.2f) Assert.Greater((a.Pos - b.Pos).magnitude, Rules.Body, "step " + i);
            }
        }

        [Test]
        public void TheCatMakesItDizzyOnlyOnce()
        {
            var g = Green(0); Put(g, 1, 10f, 0f);
            var c = g.Cars[0]; Vector2 at, way;
            float Aside() { g.Cat.At(g.Time, out at, out way, out _); int i = g.Track.Near(at, 0, Track.Points / 2); return Mathf.Abs(g.Track.Aside(at, i)); }
            while (Aside() > 0.3f) { Put(g, 0, 20f, 0f); g.Step(still, still); } // until it is in the middle of the road
            g.Events.Clear();
            var from = Track.Left(way);
            c.Pos = at + from * 0.9f; c.At = g.Track.Near(c.Pos, 0, Track.Points / 2); c.Yaw = Mathf.Atan2(-from.y, -from.x) * Mathf.Rad2Deg; c.Vel = -from * 3f;
            for (int i = 0; i < 60 && c.Act != Act.Dizzy; i++) g.Step(gas, still);
            Assert.AreEqual(Act.Dizzy, c.Act);
            Run(g, Rules.DizzyFor + 0.3f, () => gas);
            Assert.AreEqual(1, Many(g, Ev.Cat));
            Assert.AreEqual(Act.Drive, c.Act);
        }

        // ---------------------------------------------------------------- the race

        [Test]
        public void GoingRoundBackwardsIsNoLap([ValueSource(nameof(places))] int place)
        {
            var g = Green(place);
            Put(g, 0, 0.5f, 0f); Put(g, 1, 20f, 0f);
            Run(g, 1.6f, () => new Stick { Brake = 1f }); Run(g, 3f, () => gas);
            Assert.AreEqual(0, g.Cars[0].Laps);
        }

        [Test]
        public void WhoIsFirstThroughTheLastLapWins([ValueSource(nameof(places))] int place)
        {
            for (int p = 0; p < 2; p++)
            {
                var g = Green(place);
                Put(g, p, g.Track.Long - 1f, 0f, 3f); g.Cars[p].Far = Rules.Laps * g.Track.Long - 1f; g.Cars[p].Laps = Rules.Laps - 1;
                Put(g, 1 - p, 20f, 0f);
                Run(g, 1.5f, () => gas, () => gas);
                Assert.IsTrue(g.Over);
                Assert.AreEqual(p, g.Winner);
                Assert.AreEqual(1, g.Events.Count(e => e.Kind == Ev.Finish));
                Run(g, 4f, () => gas, () => gas);
                Assert.AreEqual(p, g.Winner, "and that's that");
            }
        }

        [Test]
        public void WhenTimeIsUpWhoeverIsAheadWins()
        {
            var g = Green(1); Put(g, 0, 12f, 0f); Put(g, 1, 20f, 0f);
            Run(g, Rules.RaceFor + 1f);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(1, g.Winner);
        }

        [Test]
        public void BotsFinishARace([ValueSource(nameof(places))] int place, [Values(0f, 0.5f, 1f)] float skill)
        {
            for (int seed = 1; seed <= 4; seed++)
            {
                var (g, took) = Race(place, skill, seed);
                Assert.IsTrue(g.Over);
                Assert.AreEqual(Rules.Laps, g.Cars[g.Winner].Laps, "nobody needs the clock");
                Assert.That(took, Is.InRange(35f, 110f));
            }
        }

        [Test]
        public void TheBetterBotWins([ValueSource(nameof(places))] int place)
        {
            int won = 0;
            for (int seed = 1; seed <= 10; seed++)
            {
                var g = new Game(seed, place);
                int good = seed % 2;
                Brain a = new Brain(good == 0 ? 1f : 0.2f, seed * 7), b = new Brain(good == 1 ? 1f : 0.2f, seed * 13);
                while (!g.Over) { g.Step(Stick.Unpack(a.Think(g, 0).Pack()), Stick.Unpack(b.Think(g, 1).Pack())); g.Events.Clear(); }
                if (g.Winner == good) won++;
            }
            Assert.GreaterOrEqual(won, 8);
        }

        [Test]
        public void TheSameRemotesGiveTheSameRace()
        {
            Game a = Race(1, 0.6f, 5, 40f).Game, b = Race(1, 0.6f, 5, 40f).Game;
            for (int p = 0; p < 2; p++) { Assert.AreEqual(a.Cars[p].Pos, b.Cars[p].Pos); Assert.AreEqual(a.Cars[p].Yaw, b.Cars[p].Yaw); }
        }

        [Test]
        public void NothingStandsOnTheTrack([ValueSource(nameof(places))] int place)
        {
            var t = Track.Of(place);
            foreach (var b in t.Blocks) Assert.Greater(t.P.Min(p => (p - new Vector2(b.x, b.y)).magnitude) - b.z, t.Wide * 0.5f - 0.15f);
            foreach (var b in t.Batteries) Assert.Less(Mathf.Abs(b.y), t.Wide * 0.5f);
        }

        [Test]
        public void CuttingACornerNeverLosesTheCarsPlace([ValueSource(nameof(places))] int place, [Values(-1.6f, -1.3f, -1f, 0.5f, 1f, 1.3f, 1.6f)] float side)
        {
            // The tightest corners fold over at their inner edge, where many points of the track are equally near
            var t = Track.Of(place);
            Vector2 was = t.At(0f, side * t.Wide * 0.5f);
            int at = t.Near(was, 0), all = 0;
            for (int i = 1; i <= Track.Points; i++)
            {
                Vector2 to = t.At(i * t.Step, side * t.Wide * 0.5f);
                for (int k = 1; k <= 4; k++)
                {
                    int now = t.Near(Vector2.Lerp(was, to, k / 4f), at), by = (now - at + Track.Points * 3 / 2) % Track.Points - Track.Points / 2;
                    at = now; all += by;
                }
                Assert.Less(Mathf.Abs(all - i), 75, "it is lost at " + i);
                was = to;
            }
            Assert.AreEqual(Track.Points, all, 1);
        }
    }
}
