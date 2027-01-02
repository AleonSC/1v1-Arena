using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Push.Sim;
using UnityEngine;

namespace Push.Tests
{
    public class PushTests
    {
        static readonly Stick Still = default;
        static Stick Do(Act a, float x = 0f) => new Stick { X = x, Held = 1 << (int)a };

        static List<Sim.Event> Run(Game g, float seconds, System.Func<int, Stick> a = null, System.Func<int, Stick> b = null)
        {
            var all = new List<Sim.Event>();
            for (int n = 0; n < Mathf.RoundToInt(seconds / Rules.Frame) && !g.Over; n++)
            {
                g.Step(a != null ? a(n) : Still, b != null ? b(n) : Still);
                all.AddRange(g.Events);
                g.Events.Clear();
            }
            return all;
        }

        static int Count(List<Sim.Event> all, Ev kind, int who = -1) => all.Count(e => e.Kind == kind && (who < 0 || e.Who == who));

        /// <summary>A table with nothing but the statue on it, and everything ready.</summary>
        static Game Bare()
        {
            var g = new Game(1, true);
            foreach (var e in g.Ends) for (int k = 0; k < e.Wait.Length; k++) e.Wait[k] = 0f;
            return g;
        }

        static int Lay(Game g, float x, float y, float z, float tip = 0f) => g.Pile.Add(new Vector3(x, y, z), Quaternion.Euler(tip, 0f, 0f), Rules.CoinR, Rules.CoinH, Rules.CoinMass);
        static void Statue(Game g, float x, float z) => g.Pile.D[Pile.Statue].At = new Vector3(x, Rules.StatueH, z);

        // ---------------------------------------------------------------- coins

        [Test]
        public void ACoinFallsFlatAndSleeps()
        {
            var g = Bare();
            int k = Lay(g, 2.5f, 1.2f, -5f, 50f);
            Run(g, 4f);
            ref var d = ref g.Pile.D[k];
            Assert.IsFalse(d.Awake);
            Assert.AreEqual(Rules.CoinH, d.At.y, 0.01f);
            Assert.AreEqual(1f, Mathf.Abs(d.Axis.y), 0.001f);
        }

        [Test]
        public void CoinsStack()
        {
            var g = Bare();
            var all = new int[8];
            for (int n = 0; n < all.Length; n++) all[n] = Lay(g, 2.5f + 0.03f * (n % 2), 0.08f + n * (2f * Rules.CoinH + 0.02f), -5f);
            Run(g, 4f);
            for (int n = 0; n < all.Length; n++) Assert.AreEqual(Rules.CoinH * (1 + 2 * n), g.Pile.D[all[n]].At.y, 0.015f * (n + 1));
        }

        [Test]
        public void ThePileComesToRestAndNothingSinksIn()
        {
            var g = new Game(5);
            Run(g, 3f);
            Assert.Greater(g.CoinsOnTable, Rules.OnTable * 0.9f);
            Assert.Less(g.Pile.AwakeCount, g.CoinsOnTable * 0.15f);
            for (int i = 1; i < g.Pile.Count; i++) if (g.Pile.D[i].On) Assert.Greater(g.Pile.D[i].At.y, Rules.CoinH - 0.03f);
            Assert.Less(Mathf.Abs(g.Statue.z), 0.05f);
        }

        [Test]
        public void BothSidesBeginWithTheSame()
        {
            var g = new Game(9);
            int near = 0, far = 0;
            for (int i = 1; i < g.Pile.Count; i++) if (g.Pile.D[i].On) { if (g.Pile.D[i].At.z < 0f) near++; else far++; }
            Assert.Less(Mathf.Abs(near - far), 12);
            Assert.AreEqual(g.Ends[0].Tray, g.Ends[1].Tray);
        }

        [Test]
        public void NoCoinIsEverLost()
        {
            var g = new Game(3);
            int All() { int n = g.Ends[0].Tray + g.Ends[1].Tray; for (int i = 1; i < g.Pile.Count; i++) if (g.Pile.D[i].On) n += g.Pile.D[i].R > 1f ? Rules.BigCost : 1; return n; }
            int before = All();
            // Nobody gets as poor as to be given any
            Run(g, 8f, n => n % 60 < 10 && g.Ends[0].Tray > Rules.Poor + Rules.BigCost ? Do(Act.Shoot) : n == 200 ? Do(Act.Ram) : n == 300 ? Do(Act.Big) : Still, n => n == 100 ? Do(Act.Ram) : Still);
            Assert.AreEqual(before, All());
        }

        [Test]
        public void WhatGoesOverYourEdgeIsYours()
        {
            var g = Bare();
            int k = Lay(g, 0f, 0.1f, -Rules.HalfLong + 0.6f);
            g.Pile.D[k].Going = new Vector3(0f, 0f, -6f);
            int tray = g.Ends[0].Tray;
            Run(g, 2f);
            Assert.AreEqual(tray + 1, g.Ends[0].Tray);
            Assert.IsFalse(g.Pile.D[k].On);
        }

        // ---------------------------------------------------------------- what you can do

        [Test]
        public void ShootingTakesCoinsFromTheTray()
        {
            var g = Bare();
            int tray = g.Ends[0].Tray;
            var all = Run(g, 1f, n => Do(Act.Shoot));
            Assert.AreEqual(tray - Count(all, Ev.Shot, 0), g.Ends[0].Tray);
            Assert.AreEqual(1f / Rules.ShotEvery, Count(all, Ev.Shot, 0), 2f);
        }

        [Test]
        public void AnEmptyTraySaysSoAndIsHelpedOut()
        {
            var g = Bare();
            g.Ends[0].Tray = 0;
            Assert.AreEqual(1, Count(Run(g, 0.2f, n => Do(Act.Shoot)), Ev.Empty, 0));
            Run(g, Rules.Alms * 3.2f);
            Assert.AreEqual(3, g.Ends[0].Tray);
        }

        [Test]
        public void AFullTableStillTakesCoins()
        {
            var g = new Game(7);
            for (int n = 0; g.CoinsOnTable < Rules.Full + 20; n++)
            {
                float side = n % 2 == 0 ? 1f : -1f;
                Lay(g, (n / 2 % 7 - 3) * 1f, 1.5f + n / 14 * 0.2f, side * (2f + n / 14 % 5 * 1.1f));
            }
            Run(g, 1.5f);
            g.Ends[0].Tray = 200;
            int before = g.Ends[0].Caught, there = g.Ends[1].Caught;
            var all = Run(g, 6f, n => Do(Act.Shoot, Mathf.Sin(n * 0.03f)));
            Assert.AreEqual(6f / Rules.ShotEvery, Count(all, Ev.Shot, 0), 8f);
            Assert.Less(g.CoinsOnTable, Rules.MostBodies - 5);
            Assert.Greater(g.Ends[0].Caught - before, 20);
            Assert.Greater(g.Ends[0].Caught - before, g.Ends[1].Caught - there);
        }

        [Test]
        public void TheRamShovesTheStatueAway([Values(0, 1)] int who)
        {
            var g = new Game(2);
            Run(g, 2f, n => who == 0 && n == 0 ? Do(Act.Ram) : Still, n => who == 1 && n == 0 ? Do(Act.Ram) : Still);
            Assert.Greater(g.Statue.z * Game.Way(who), 0.4f);
        }

        [Test]
        public void AGateStopsTheStatue()
        {
            float Shoved(bool gate)
            {
                var g = new Game(2);
                Run(g, 2f, n => n == 0 ? Do(Act.Ram) : Still, n => gate && n == 12 ? Do(Act.Gate) : Still);
                return g.Statue.z;
            }
            float open = Shoved(false);
            Assert.Greater(open, 0.5f);
            Assert.Less(Shoved(true), open * 0.5f);
        }

        [Test]
        public void TheBigCoinBreaksAGate()
        {
            var g = Bare();
            Statue(g, -2.8f, 0f);
            var all = Run(g, 2f, n => n == 0 ? Do(Act.Big, 0.6f) : new Stick { X = 0.6f }, n => n == 20 ? Do(Act.Gate) : Still);
            Assert.AreEqual(1, Count(all, Ev.Smash, 0));
            Assert.Less(g.Ends[1].GateUp, 0.01f);
        }

        [Test]
        public void TheBigCoinHasItsPrice()
        {
            var g = Bare();
            g.Ends[0].Tray = Rules.BigCost - 1;
            Assert.AreEqual(1, Count(Run(g, 0.1f, n => Do(Act.Big)), Ev.NotYet, 0));
            g.Ends[0].Tray = Rules.BigCost;
            Assert.AreEqual(1, Count(Run(g, 0.1f, n => n > 1 ? Do(Act.Big) : Still), Ev.Big, 0));
            Assert.AreEqual(0, g.Ends[0].Tray);
        }

        [Test]
        public void TiltingSendsThingsOverAndAMagnetHoldsThem()
        {
            float Slid(bool magnet, bool both)
            {
                var g = new Game(4);
                foreach (var e in g.Ends) e.Wait[(int)Act.Tilt] = 0f;
                float before = 0f, after = 0f;
                for (int i = 1; i < g.Pile.Count; i++) if (g.Pile.D[i].On) before += g.Pile.D[i].At.z;
                Run(g, Rules.TiltStay, n => n == 0 ? Do(Act.Tilt) : Still, n => n == 0 && (magnet || both) ? Do(magnet ? Act.Magnet : Act.Tilt) : Still);
                for (int i = 1; i < g.Pile.Count; i++) if (g.Pile.D[i].On) after += g.Pile.D[i].At.z;
                return (after - before) / g.CoinsOnTable;
            }
            float open = Slid(false, false);
            Assert.Greater(open, 0.1f);
            Assert.Less(Slid(true, false), open * 0.75f);
            Assert.Less(Mathf.Abs(Slid(false, true)), open * 0.4f);
        }

        [Test]
        public void AMagnetTopplesTheBigCoin()
        {
            var g = Bare();
            Statue(g, -2.8f, 0f);
            var all = Run(g, 2.5f, n => n == 0 ? Do(Act.Big, 0.6f) : new Stick { X = 0.6f }, n => n == 40 ? Do(Act.Magnet) : Still);
            Assert.AreEqual(1, Count(all, Ev.Flat));
        }

        [Test]
        public void NothingCanBeUsedTwiceAtOnce([Values(Act.Ram, Act.Gate, Act.Magnet, Act.Tilt, Act.Big)] Act what)
        {
            var g = Bare();
            g.Ends[0].Tray = 60;
            var all = Run(g, 0.5f, n => n % 10 < 5 ? Do(what) : Still);
            Assert.AreEqual(1, Count(all, what == Act.Ram ? Ev.Ram : what == Act.Gate ? Ev.Gate : what == Act.Magnet ? Ev.Magnet : what == Act.Tilt ? Ev.Tilt : Ev.Big, 0));
            Assert.AreEqual(2, Count(all, Ev.NotYet, 0));
        }

        // ---------------------------------------------------------------- the end

        [Test]
        public void WhoeversEdgeItGoesOverLoses([Values(0, 1)] int who)
        {
            var g = Bare();
            Statue(g, 0f, -Game.Way(who) * (Rules.HalfLong - 1f));
            g.Pile.D[Pile.Statue].Going = new Vector3(0f, 0f, -Game.Way(who) * 8f);
            var all = Run(g, 4f);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(1 - who, g.Winner);
            Assert.AreEqual(1, Count(all, Ev.Won));
        }

        [Test]
        public void WhenTimeIsUpItIsWhoeversHalfItIsOn()
        {
            var g = Bare();
            Statue(g, 0f, 1.5f);
            var all = Run(g, Rules.Seconds + 1f);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(0, g.Winner);
            Assert.AreEqual(1, Count(all, Ev.Rush));
        }

        [Test]
        public void TheSameHandsMakeTheSameGame()
        {
            Vector3 Play()
            {
                var g = new Game(8); var a = new Brain(0.7f, 1); var b = new Brain(0.3f, 2);
                for (int n = 0; n < 600; n++) { g.Step(a.Think(g, 0), b.Think(g, 1)); g.Events.Clear(); }
                return g.Statue;
            }
            Assert.AreEqual(Play(), Play());
        }

        [Test]
        public void NothingBlowsUp()
        {
            var g = new Game(12); var a = new Brain(1f, 5); var b = new Brain(1f, 6);
            for (int n = 0; n < 60 * 25 && !g.Over; n++)
            {
                g.Step(a.Think(g, 0), b.Think(g, 1)); g.Events.Clear();
                for (int i = 0; i < g.Pile.Count; i++)
                {
                    ref var d = ref g.Pile.D[i];
                    if (!d.On) continue;
                    Assert.IsFalse(float.IsNaN(d.At.x + d.At.y + d.At.z + d.Turn.w));
                    Assert.Less(d.Going.magnitude, 45f);
                    if (d.At.y < 0.5f) Assert.Less(Mathf.Abs(d.At.x), Rules.HalfWide + 0.3f);
                }
            }
        }

        // ---------------------------------------------------------------- over the line

        [Test]
        public void TheJoinerSeesWhatTheHostSees()
        {
            var g = new Game(6); var a = new Brain(0.6f, 1); var b = new Brain(0.6f, 2);
            var here = new Scene(); var there = new Scene();
            var post = new Scene.Post(); var stream = new Scene.Stream();
            var past = new List<Vector3[]>();
            var dice = new System.Random(1);
            int most = 0;
            for (int n = 0; n < 900; n++)
            {
                g.Step(a.Think(g, 0), b.Think(g, 1)); g.Events.Clear();
                here.Take(g);
                past.Add(here.At.Select((p, i) => here.What[i] == Scene.Is.Nothing ? new Vector3(0f, 99f, 0f) : p).ToArray());
                if (n % 2 == 0)
                {
                    var d = post.Write(here, 5);
                    most = Mathf.Max(most, d.Length);
                    if (dice.Next(12) > 0) Assert.IsTrue(stream.Add(d, 5)); // one in twelve gets lost
                }
                stream.Sample(there, Rules.Frame, 1f);
            }
            Assert.Less(most, 800);
            // Compared with the moment it shows, nearly every coin is where it was
            int then = Mathf.Clamp(Mathf.RoundToInt(there.Time / Rules.Frame) - 1, 0, past.Count - 1), wrong = 0, seen = 0;
            Assert.Greater(then, 885);
            for (int i = 0; i < Scene.Most; i++)
            {
                bool on = past[then][i].y < 90f;
                if (on) seen++;
                if (on != (there.What[i] != Scene.Is.Nothing) || on && (there.At[i] - past[then][i]).magnitude > 0.25f) wrong++;
            }
            Assert.Greater(seen, 200);
            Assert.Less(wrong, 12);
        }

        [Test]
        public void NonsenseFromTheLineIsLeftOut()
        {
            var stream = new Scene.Stream(); var into = new Scene();
            Assert.IsFalse(stream.Add(new float[3], 0));
            var bad = new float[Scene.Header + 9];
            bad[Scene.Header] = float.NaN;
            Assert.IsFalse(stream.Add(bad, 0));
            for (int i = Scene.Header; i < bad.Length; i++) bad[i] = -5e9f;
            stream.Add(bad, 0);
            stream.Sample(into, 0.1f, 1f);
        }

        // ---------------------------------------------------------------- the bot

        [Test, Timeout(120000)]
        public void SkillCounts()
        {
            int won = 0;
            System.Threading.Tasks.Parallel.For(0, 6, n =>
            {
                var g = new Game(n + 1); int good = n % 2;
                var a = new Brain(1f, n * 7 + 1); var b = new Brain(0f, n * 5 + 2);
                while (!g.Over) { var x = a.Think(g, good); var y = b.Think(g, 1 - good); g.Step(good == 0 ? x : y, good == 0 ? y : x); g.Events.Clear(); }
                if (g.Winner == good) System.Threading.Interlocked.Increment(ref won);
            });
            Assert.GreaterOrEqual(won, 4);
        }
    }
}
