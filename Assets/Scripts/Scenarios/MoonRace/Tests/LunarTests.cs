using System;
using System.Linq;
using Lunar.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Lunar.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class LunarTests
    {
        static readonly Stick still = default;
        static void Run(Game g, float seconds, Func<Stick> a = null, Func<Stick> b = null) { for (int i = 0; i < Mathf.RoundToInt(seconds / Rules.Frame); i++) g.Step(a?.Invoke() ?? still, b?.Invoke() ?? still); }
        static int Many(Game g, Ev kind, int who = 0) => g.Events.Count(e => e.Kind == kind && e.Who == who);
        static Vector3 On(Vector2 p, float high = 0f) => new Vector3(p.x, Luna.At(p) + high, p.y);
        /// <summary>Lets this one touch down at that speed, that far off the middle.</summary>
        static Racer Touch(Game g, float fall, float slide = 0f, float off = 0f, float fuel = 60f, int p = 0)
        {
            var me = g.P[p];
            me.Pos = On(Luna.Pads[p] + new Vector2(off, 0f), 0.001f); me.Vel = new Vector3(slide, -fall, 0f); me.Fuel = fuel;
            Run(g, Rules.Frame * 1.5f);
            return me;
        }
        /// <summary>Out on the moon, there.</summary>
        static Racer Out(Game g, int p, Vector2 at)
        {
            Touch(g, 0.5f, 0f, 0f, 60f, p);
            Run(g, Rules.Out + 0.1f);
            g.P[p].Pos = On(at);
            return g.P[p];
        }
        static void Give(Game g, int p, params int[] samples) { int n = 0; foreach (int i in samples) { g.Samples[i].By = p; g.Samples[i].Nth = ++n; } }
        static Stick use = new Stick { Use = true };
        /// <summary>At the ladder: what's in the bag goes into the lander, and then they climb in.</summary>
        static void Leave(Game g) { if (g.Many(0) > 0) { Run(g, Rules.Stow + 0.1f, () => use); Run(g, 0.05f); } Run(g, Rules.In + 0.1f, () => use); }
        static int First(Game g, Kind kind) => Array.FindIndex(g.Samples, s => s.Kind == kind && s.By < 0);

        [Test]
        public void SoftIsBetterThanHard()
        {
            int Soft(float fall, float slide) => Touch(new Game(3), fall, slide).Smooth;
            Assert.AreEqual(Rules.Soft, Soft(0.5f, 0f));
            Assert.That(Soft(2f, 0f), Is.InRange(50, 80));
            Assert.Less(Soft(2f, 1.5f), Soft(2f, 0f));
            Assert.Less(Soft(4f, 0f), 10);
        }

        [Test]
        public void WhatIsLeftInTheTankCounts()
        {
            var me = Touch(new Game(3), 0.5f, 0f, 0f, 57f);
            Assert.AreEqual(57, me.Gas);
            Assert.AreEqual(50, me.Ring);
            Assert.AreEqual(30, Touch(new Game(3), 0.5f, 0f, 4f).Ring);
            Assert.AreEqual(0, Touch(new Game(3), 0.5f, 0f, 10f).Ring);
        }

        [Test]
        public void AWreckIsTapedUpAgain()
        {
            var g = new Game(3);
            var me = Touch(g, 7f);
            Assert.IsTrue(me.Wreck);
            Assert.AreEqual(0, me.Smooth);
            Assert.AreEqual(60f - Rules.Leak, me.Fuel, 0.5f);
            Assert.AreEqual(1, Many(g, Ev.Crash));
            Assert.AreEqual(Stage.Tape, me.Stage);
            Run(g, Rules.TapeUp + Rules.Out + 0.1f);
            Assert.AreEqual(Stage.Foot, me.Stage, "and on it goes");
        }

        [Test]
        public void DiggingTakesTimeAndTheBagHoldsOnlySoMuch()
        {
            var g = new Game(3);
            int soil = First(g, Kind.Soil);
            var me = Out(g, 0, g.Samples[soil].Pos);
            Run(g, 0.5f, () => new Stick { Use = true });
            Assert.AreEqual(Stage.Dig, me.Stage);
            Run(g, 0.05f);
            Assert.AreEqual(Stage.Foot, me.Stage, "let go: it's still in the ground");
            Assert.AreEqual(0, g.Many(0));
            Run(g, g.Takes(0) + 2f, () => new Stick { Use = true });
            Assert.AreEqual(35, g.Worth(0));
            Assert.AreEqual(4, g.Kilos(0));
            Run(g, 0.05f);
            // Three crystals are 18 kilos more: too much
            var crystals = Enumerable.Range(0, Luna.Samples).Where(i => g.Samples[i].Kind == Kind.Crystal).ToArray();
            Give(g, 0, soil, crystals[0], crystals[1]);
            me.Pos = On(g.Samples[crystals[2]].Pos);
            Run(g, 0.1f, () => new Stick { Use = true });
            Assert.AreEqual(1, Many(g, Ev.Full));
            // Q: the last one
            Run(g, 0.1f, () => new Stick { Drop = true });
            Assert.AreEqual(10, g.Kilos(0));
        }

        [Test]
        public void SamplesCountOnlyOnceTheyAreHome()
        {
            var g = new Game(3);
            var me = Out(g, 0, Luna.Pads[0] + new Vector2(3.5f, 0f));
            Give(g, 0, First(g, Kind.Crystal));
            int before = g.Points(0);
            Leave(g);
            Assert.AreEqual(Stage.Lift, me.Stage);
            Assert.AreEqual(before, g.Points(0));
            var hoop = g.Hoops[0];
            me.Pos = hoop - new Vector3(0f, 3f, 0f); me.Vel = new Vector3(0f, 5f, 0f);
            Run(g, 1f);
            Assert.AreEqual(Stage.Home, me.Stage);
            Assert.AreEqual(before + 45 + Rules.First, g.Points(0));
            Assert.LessOrEqual(g.Left, Rules.LastCall, "the other one has to hurry");
            Run(g, 0.5f);
            Assert.IsFalse(g.Over);
            Run(g, Rules.LastCall);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(0, g.Winner);
        }

        [Test]
        public void WhatIsStoredMakesRoomForMore()
        {
            var g = new Game(3);
            var me = Out(g, 0, Luna.Pads[0] + new Vector2(3.5f, 0f));
            var crystals = Enumerable.Range(0, Luna.Samples).Where(i => g.Samples[i].Kind == Kind.Crystal).ToArray();
            Give(g, 0, crystals[0], crystals[1], crystals[2]);
            Assert.IsFalse(g.Fits(0, crystals[3]));
            Run(g, Rules.Stow + 1f, () => use);
            Assert.AreEqual(Stage.Foot, me.Stage, "nobody takes off by holding on for too long");
            Assert.AreEqual((0, 18, 18, 135), (g.Kilos(0), g.Stored(0), g.Cargo(0), g.Worth(0)));
            Assert.AreEqual(1, Many(g, Ev.Stowed));
            Assert.IsTrue(g.Fits(0, crystals[3]));
            // Nobody can take it away any more, by Q or by bumping
            Run(g, 0.05f, () => new Stick { Drop = true });
            Assert.AreEqual(18, g.Stored(0));
            Assert.AreEqual(-1, g.Last(0));
            Give(g, 0, crystals[3]);
            Leave(g);
            Assert.AreEqual(Stage.Lift, me.Stage);
            Assert.AreEqual(24, g.Cargo(0));
            // Up there it can still go overboard
            Run(g, 0.05f, () => new Stick { Drop = true });
            Assert.AreEqual(18, g.Cargo(0));
        }

        [Test]
        public void EachFuelCanAddsAQuarterOfATank()
        {
            var g = new Game(3);
            var cans = Enumerable.Range(0, Luna.Samples).Where(i => g.Samples[i].Kind == Kind.Fuel).ToArray();
            Assert.AreEqual(2, cans.Length);
            var me = Out(g, 0, Luna.Pads[0] + new Vector2(3.5f, 0f));
            int points = g.Points(0), lifts = Game.Lifts(me.Fuel);
            Give(g, 0, cans[0]);
            Assert.AreEqual(60f, me.Fuel, 0.01f, "not before it's at the lander");
            Run(g, Rules.Stow + 0.1f, () => use); Run(g, 0.05f);
            Assert.AreEqual(85f, me.Fuel, 0.01f);
            Assert.Greater(Game.Lifts(me.Fuel), lifts + 8);
            Give(g, 0, cans[1]);
            Leave(g);
            Assert.AreEqual(Stage.Lift, me.Stage);
            Assert.AreEqual(110f, me.Fuel, 0.01f);
            Assert.AreEqual((0, 0, points), (g.Cargo(0), g.Worth(0), g.Points(0)), "it weighs nothing any more, and isn't worth any points");
            Assert.AreEqual(-1, g.Last(0));
            // An empty tank has the reserve, and this comes on top
            g = new Game(3); me = Out(g, 0, Luna.Pads[0] + new Vector2(3.5f, 0f)); me.Fuel = 0f;
            Give(g, 0, cans[0]);
            Run(g, Rules.Stow + 0.1f, () => use);
            Assert.AreEqual(Rules.Reserve + 25f, me.Fuel, 0.01f);
        }

        [Test]
        public void WhatIsStoredGoesOverTheLine()
        {
            Game a = new Game(3), b = new Game(3);
            for (int i = 0; i < Luna.Samples; i++) { ref var it = ref a.Samples[i]; it.By = i % 3 - 1; if (it.By >= 0) { it.Nth = i; it.Stowed = i % 4 == 0; } it.Moved = i % 5 == 0; }
            var t = new Foresight.Tape();
            a.Sync(t.Start(true)); b.Sync(t.Start(false));
            for (int i = 0; i < Luna.Samples; i++) Assert.AreEqual((a.Samples[i].By, a.Samples[i].Nth, a.Samples[i].Stowed, a.Samples[i].Moved), (b.Samples[i].By, b.Samples[i].Nth, b.Samples[i].Stowed, b.Samples[i].Moved));
        }

        /// <summary>However badly it went, everybody can get home.</summary>
        [Test]
        public void ThereIsAlwaysEnoughForTheWayHome()
        {
            var g = new Game(3);
            var me = Touch(g, 7f, 0f, 0f, 0f);
            Run(g, Rules.TapeUp + Rules.Out + 0.2f);
            Leave(g);
            Assert.AreEqual(Stage.Lift, me.Stage);
            Assert.AreEqual(Rules.Reserve, me.Fuel, 0.01f);
            Assert.GreaterOrEqual(Game.Lifts(Rules.Reserve), 1);
            Assert.Less(Game.Lifts(Rules.Reserve), 6);
            Assert.That(Game.Lifts(60f), Is.InRange(14, 19));
        }

        /// <summary>What the dial says is true, for somebody who flies well.</summary>
        [Test]
        public void TheTankLiftsWhatItSays([Values(0, 6, 13, 20, 30, 40)] int kilos)
        {
            for (int seed = 1; seed < 6; seed++)
            {
                var g = new Game(seed); var me = Out(g, 0, Luna.Pads[0] + new Vector2(3.5f, 0f));
                int left = kilos;
                for (int i = Luna.Samples - 1; i >= 0; i--) { if (g.Samples[i].Kind == Kind.Fuel) continue; int k = Luna.Stuffs[(int)g.Samples[i].Kind].Kilos; if (k <= left) { g.Samples[i].By = 0; left -= k; } }
                Leave(g);
                me.Fuel = Game.Needs(kilos);
                var bot = new Brain(1f, 1);
                Run(g, 25f, () => bot.Think(g, 0));
                Assert.AreEqual(Stage.Home, me.Stage, $"with {kilos} kilos, {me.Fuel} left");
                Assert.AreEqual(kilos, g.Cargo(0));
            }
        }

        [Test]
        public void WhoeverFallsDownLosesTheHeaviestAndTriesAgain()
        {
            var g = new Game(3);
            var me = Out(g, 0, Luna.Pads[0] + new Vector2(3.5f, 0f));
            Give(g, 0, First(g, Kind.Crystal), First(g, Kind.Dust));
            Leave(g);
            Run(g, 1.5f, () => new Stick { Burn = true });
            me.Fuel = 0f;
            Run(g, 12f);
            Assert.AreEqual(1, Many(g, Ev.Fell));
            Assert.AreEqual(10, g.Worth(0));
            Assert.AreEqual(Stage.Lift, me.Stage);
            Assert.AreEqual(Rules.Reserve, me.Fuel, 0.01f);
        }

        /// <summary>Burnt it all on the ground, too heavy to get off: they can go on.</summary>
        [Test]
        public void NobodyIsStuckOnTheGround()
        {
            var g = new Game(3);
            Out(g, 0, Luna.Pads[0] + new Vector2(3.5f, 0f));
            Give(g, 0, Enumerable.Range(0, Luna.Samples).Where(i => g.Samples[i].Kind == Kind.Crystal).Take(3).ToArray());
            Leave(g);
            Run(g, 25f, () => new Stick { Use = true, Gentle = true });
            Assert.GreaterOrEqual(Many(g, Ev.Fell), 1);
            Assert.Less(g.Cargo(0), 18);
        }

        [Test]
        public void TheFirstFlagOnTheHillCounts()
        {
            var g = new Game(3);
            Out(g, 0, Luna.Hill + new Vector2(0.5f, 0f));
            Run(g, Rules.PlantFor + 0.1f, () => new Stick { Use = true });
            Assert.AreEqual(Rules.Flag, g.P[0].Flag);
            Out(g, 1, Luna.Hill - new Vector2(0.9f, 0f));
            Run(g, Rules.PlantFor + 0.1f, null, () => new Stick { Use = true });
            Assert.AreEqual(0, g.P[1].Flag);
        }

        [Test]
        public void HopIntoTheOtherOneAndTheyLoseSomething()
        {
            var g = new Game(3);
            var spot = new Vector2(-2f, 6f);
            for (int i = 0; i < g.Samples.Length; i++) if ((g.Samples[i].Pos - spot).magnitude < 6f) g.Samples[i].Pos = new Vector2(30f, 20f);
            Out(g, 1, spot + new Vector2(3f, 0f));
            Out(g, 0, spot); g.P[1].Pos = On(spot + new Vector2(3f, 0f));
            int rock = First(g, Kind.Rock);
            Give(g, 1, rock);
            Run(g, 0.8f, () => new Stick { Move = Vector2.right, Burn = true });
            Assert.AreEqual(1, Many(g, Ev.Bump));
            Assert.AreEqual(-1, g.Samples[rock].By);
            Assert.Less((g.Samples[rock].Pos - g.P[1].Flat).magnitude, 4f);
            Assert.Greater(g.P[1].Safe, 0f);
        }

        [Test]
        public void EitherSideHasTheSame()
        {
            for (int seed = 1; seed < 30; seed++)
            {
                var g = new Game(seed);
                for (int i = 0; i < Luna.Samples; i += 2) { Assert.AreEqual(g.Samples[i].Kind, g.Samples[i + 1].Kind); Assert.Less((g.Samples[i].Pos + g.Samples[i + 1].Pos).magnitude, 1e-3f); Assert.Less(g.Samples[i].Pos.magnitude, Luna.Edge); }
                foreach (var pad in Luna.Pads) foreach (var s in g.Samples) Assert.Greater((s.Pos - pad).magnitude, Rules.Wide + 1f);
                Assert.Less((g.Hoops[0] + g.Hoops[1] - new Vector3(0f, 2f * Rules.HoopHigh, 0f)).magnitude, 1e-3f);
                Assert.Less((g.P[0].Flat + g.P[1].Flat).magnitude, 1e-3f);
            }
            for (int i = 0; i < 200; i++) { var p = new Vector2(Mathf.Sin(i) * 37f, Mathf.Cos(i * 1.7f) * 37f); Assert.AreEqual(Luna.At(p), Luna.At(-p), 0.01f); }
        }

        static Game Whole(float a, float b, int seed)
        {
            var g = new Game(seed); var x = new Brain(a, seed * 2 + 1); var y = new Brain(b, seed * 2 + 2);
            for (int i = 0; !g.Over && i < 60 * 200; i++) g.Step(Stick.Unpack(x.Think(g, 0).Pack()), Stick.Unpack(y.Think(g, 1).Pack()));
            Assert.IsTrue(g.Over);
            return g;
        }

        [TestCase(0f)] [TestCase(0.5f)] [TestCase(1f)]
        public void BotsGetThereAndBack(float skill)
        {
            const int games = 24;
            int home = 0, wrecks = 0, fell = 0, bumps = 0, flags = 0, trips = 0, cans = 0; float gas = 0f, soft = 0f, ring = 0f, worth = 0f, all = 0f, time = 0f;
            for (int seed = 1; seed <= games; seed++)
            {
                var g = Whole(skill, skill, seed);
                time += g.Time;
                for (int p = 0; p < 2; p++)
                {
                    var me = g.P[p];
                    if (me.Stage == Stage.Home) { home++; worth += g.Worth(p); }
                    if (me.Wreck) wrecks++;
                    gas += me.Gas; soft += me.Smooth; ring += me.Ring; all += g.Points(p);
                    fell += Many(g, Ev.Fell, p); bumps += Many(g, Ev.Bump, p); flags += Many(g, Ev.Flag, p); trips += Many(g, Ev.Stowed, p); cans += Many(g, Ev.Fuel, p);
                }
            }
            const float n = games * 2f;
            TestContext.WriteLine($"skill {skill}: home {home / n:P0}, wrecks {wrecks}, fell {fell}, bumps {bumps}, flags {flags}, stored {trips}, cans {cans}; soft {soft / n:0}, gas {gas / n:0}, ring {ring / n:0}, samples {worth / n:0}, all {all / n:0}; {time / games:0} s");
            Assert.Greater(home / n, skill < 0.3f ? 0.7f : 0.9f);
            Assert.Less(wrecks / n, skill < 0.3f ? 0.35f : 0.1f);
        }

        [Test]
        public void TheBetterBotWinsMostly()
        {
            int won = 0;
            for (int seed = 1; seed <= 30; seed++) { bool turn = seed % 2 == 0; var g = Whole(turn ? 0.2f : 0.8f, turn ? 0.8f : 0.2f, seed); if (g.Winner == (turn ? 1 : 0)) won++; }
            TestContext.WriteLine($"{won} of 30");
            Assert.GreaterOrEqual(won, 24);
        }

        [Test]
        public void ItEndsInTime()
        {
            var g = new Game(5);
            Run(g, Rules.Seconds + 0.1f);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(1, g.Events.Count(e => e.Kind == Ev.Hurry));
        }

        [Test]
        public void WhatIsPressedFitsIntoANumber()
        {
            var s = new Stick { Burn = true, Drop = true, Move = new Vector2(-1f, 0f) };
            var t = Stick.Unpack(s.Pack());
            Assert.AreEqual((s.Burn, s.Gentle, s.Use, s.Drop), (t.Burn, t.Gentle, t.Use, t.Drop));
            Assert.Less((s.Move - t.Move).magnitude, 1e-5f);
            Assert.AreEqual(0, default(Stick).Pack());
        }
    }
}
