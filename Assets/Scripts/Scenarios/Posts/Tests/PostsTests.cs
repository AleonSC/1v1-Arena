using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Posts.Sim;
using UnityEngine;

namespace Posts.Tests
{
    public class PostsTests
    {
        const float Dt = Rules.Frame;
        static readonly Stick Still = default;
        static Stick Go(float x, float y, bool dodge = false, bool block = false) => new Stick { Move = new Vector2(x, y), Dodge = dodge, Block = block };
        static int Steps(float seconds) => Mathf.RoundToInt(seconds / Dt);

        static List<Sim.Event> Run(Game g, float seconds, System.Func<int, Stick> a = null, System.Func<int, Stick> b = null)
        {
            var all = new List<Sim.Event>();
            for (int n = 0; n < Steps(seconds); n++)
            {
                g.Step(a != null ? a(n) : Still, b != null ? b(n) : Still);
                all.AddRange(g.Events);
                g.Events.Clear();
            }
            return all;
        }

        /// <summary>Buttons for one blow: Y or A first, if it takes one, and X or B three steps later.</summary>
        static Stick Press(int n, Blow kind, int hand, int start = 0)
        {
            n -= start;
            var s = new Stick();
            if (kind != Blow.Jab && n >= 0 && n < 3) { s.High = kind == Blow.Hook; s.Low = kind == Blow.Kick; }
            int at = kind == Blow.Jab ? 0 : 3;
            if (n >= at && n < at + 3) { s.Left = hand == 0; s.Right = hand == 1; }
            return s;
        }

        static int Count(List<Sim.Event> all, Ev kind, int who = -1) => all.Count(e => e.Kind == kind && (who < 0 || e.Who == who));

        /// <summary>One blow at somebody who does the same all the time.</summary>
        static List<Sim.Event> One(Blow kind, int hand, Stick other, out Game g, float seconds = 1.2f)
        {
            g = new Game();
            return Run(g, seconds, n => Press(n, kind, hand), _ => other);
        }

        // ---------------------------------------------------------------- blows

        [Test]
        public void TheRightButtonsMakeTheRightBlow([Values] Blow kind, [Values(0, 1)] int hand)
        {
            var all = One(kind, hand, Still, out var g);
            var thrown = all.Single(e => e.Kind == Ev.Throw);
            Assert.AreEqual(kind, Game.Kind(thrown.N));
            Assert.AreEqual(hand, Game.Hand(thrown.N));
            Assert.AreEqual(1, Count(all, Ev.Hit, 1));
            Assert.AreEqual(Rules.Health - Rules.Hurts[(int)kind], g.F[1].Health, 1e-3f);
            Assert.AreEqual(Rules.Health, g.F[0].Health, 1e-3f);
        }

        [Test]
        public void ItLandsWhenItShould([Values] Blow kind)
        {
            var g = new Game();
            int first = -1, landed = -1;
            for (int n = 0; n < 90 && landed < 0; n++)
            {
                g.Step(Press(n, kind, 1), Still);
                if (first < 0 && g.Events.Any(e => e.Kind == Ev.Throw)) first = n;
                if (g.Events.Any(e => e.Kind == Ev.Hit)) landed = n;
                g.Events.Clear();
            }
            Assert.AreEqual(Rules.Lands[(int)kind], (landed - first) * Dt, 0.02f);
        }

        [Test]
        public void ThePrefixIsForgottenAfterAWhile()
        {
            var g = new Game();
            var all = Run(g, 2f, n => new Stick { High = n < 3, Left = n > Steps(Rules.Combo) + 6 && n < Steps(Rules.Combo) + 10 });
            Assert.AreEqual(Blow.Jab, Game.Kind(all.Single(e => e.Kind == Ev.Throw).N));
        }

        [Test]
        public void ThePrefixCanBeHeldAndIsUsedUpByOneBlow()
        {
            var g = new Game();
            var all = Run(g, 3.2f, n => new Stick { Low = n < 150, Left = n > 80 && n < 84, Right = n > 140 && n < 144 });
            var thrown = all.Where(e => e.Kind == Ev.Throw).Select(e => Game.Kind(e.N)).ToArray();
            Assert.AreEqual(new[] { Blow.Kick, Blow.Jab }, thrown);
        }

        [Test]
        public void ThePrefixAndThePunchTogetherAreOneToo()
        {
            var all = Run(new Game(), 1f, n => new Stick { High = n == 0, Right = n == 0 });
            Assert.AreEqual(Blow.Hook, Game.Kind(all.Single(e => e.Kind == Ev.Throw).N));
        }

        [Test]
        public void AButtonPressedTooEarlyWaits()
        {
            var g = new Game();
            var all = Run(g, 1.4f, n => new Stick { Left = n < 3, Right = n > 14 && n < 18 });
            Assert.AreEqual(2, Count(all, Ev.Throw, 0));
            Assert.AreEqual(2, Count(all, Ev.Hit, 1));
        }

        [Test]
        public void ThereIsNoWayOutOfAPunchButThereIsAlwaysOneAfterIt([Values] Blow first, [Values] Blow then)
        {
            // Whatever hits, and however fast the next one comes: there is time to get the arms up before it lands
            var g = new Game();
            bool hit = false;
            var all = Run(g, 2.4f, n =>
            {
                var s = Press(n, first, 0);
                int at = Steps(Rules.Lands[(int)first]) + 4;
                var t = Press(n, then, 1, at);
                return n < at ? s : t;
            }, _ => { hit |= g.F[1].SinceHurt < 1f; return hit ? Go(0f, 0f, false, true) : Still; });
            Assert.AreEqual(2, Count(all, Ev.Throw, 0));
            Assert.AreEqual(1, Count(all, Ev.Hit, 1));
            Assert.AreEqual(1, Count(all, Ev.Block, 1));
        }

        [Test]
        public void WhoeverIsHitDoesntFinishTheirOwn()
        {
            var g = new Game();
            var all = Run(g, 1.5f, n => Press(n, Blow.Jab, 0), n => Press(n, Blow.Hook, 0));
            Assert.AreEqual(1, Count(all, Ev.Throw, 1));
            Assert.AreEqual(0, Count(all, Ev.Hit, 0));
            Assert.AreEqual(1, Count(all, Ev.Hit, 1));
        }

        [Test]
        public void BothAtOnceIsATrade()
        {
            var g = new Game();
            var all = Run(g, 1f, n => Press(n, Blow.Jab, 0), n => Press(n, Blow.Jab, 1));
            Assert.AreEqual(1, Count(all, Ev.Hit, 0));
            Assert.AreEqual(1, Count(all, Ev.Hit, 1));
            Assert.AreEqual(g.F[0].Health, g.F[1].Health);
        }

        // ---------------------------------------------------------------- getting out of the way

        static readonly Stick Weave = Go(1f, 0f, true), WeaveL = Go(-1f, 0f, true), Duck = Go(0f, -1f, true);

        [Test]
        public void AJabGoesPastAWeaveAndOverADuck([Values(0, 1)] int hand)
        {
            foreach (var s in new[] { Weave, WeaveL, Duck })
            {
                var all = One(Blow.Jab, hand, s, out var g);
                Assert.AreEqual(1, Count(all, Ev.Miss, 1));
                Assert.AreEqual(Rules.Health, g.F[1].Health);
            }
        }

        [Test]
        public void AHookGetsAWeaveAndOnlyADuckGetsUnderIt([Values(0, 1)] int hand)
        {
            Assert.AreEqual(1, Count(One(Blow.Hook, hand, Weave, out _), Ev.Hit, 1));
            Assert.AreEqual(1, Count(One(Blow.Hook, hand, WeaveL, out _), Ev.Hit, 1));
            Assert.AreEqual(1, Count(One(Blow.Hook, hand, Duck, out _), Ev.Miss, 1));
        }

        [Test]
        public void AKickGetsEverythingThatStandsAndADuckWorstOfAll([Values(0, 1)] int hand)
        {
            One(Blow.Kick, hand, Weave, out var g);
            Assert.AreEqual(Rules.Hurts[2], Rules.Health - g.F[1].Health, 1e-3f);
            One(Blow.Kick, hand, Duck, out g);
            Assert.AreEqual(Rules.Hurts[2] * Rules.Crouched, Rules.Health - g.F[1].Health, 1e-3f);
        }

        [Test]
        public void AHopGetsOverAKickButNotOverAPunch([Values] Blow kind)
        {
            var g = new Game();
            int lands = Steps(Rules.Lands[(int)kind]) + (kind == Blow.Jab ? 0 : 3);
            var all = Run(g, 1.2f, n => Press(n, kind, 0), n => n > lands - 15 ? Go(0f, n > lands - 13 ? 1f : 0f, true) : Still);
            Assert.AreEqual(1, Count(all, Ev.Hop, 1));
            Assert.AreEqual(kind == Blow.Kick ? 1 : 0, Count(all, Ev.Miss, 1));
            Assert.AreEqual(kind == Blow.Kick ? 0 : 1, Count(all, Ev.Hit, 1));
        }

        [Test]
        public void TheStickHasToComeBackBetweenTwoHops()
        {
            var all = Run(new Game(), 3f, _ => Go(0f, 1f, true));
            Assert.AreEqual(1, Count(all, Ev.Hop, 0));
        }

        [Test]
        public void TheFeetStayWhereTheyAre([Values(-1f, 0f, 1f)] float x, [Values(-1f, 0f)] float y)
        {
            var g = new Game();
            Vector3 left = g.Poses[0].At[Stance.FootL], right = g.Poses[0].At[Stance.FootR];
            Run(g, 0.5f, _ => Go(x, y, true));
            Assert.Less((g.Poses[0].At[Stance.FootL] - left).magnitude, 0.07f);
            Assert.Less((g.Poses[0].At[Stance.FootR] - right).magnitude, 0.07f);
        }

        // ---------------------------------------------------------------- arms up

        [Test]
        public void ABlockLetsALittleThroughAndAnAimedOneAlmostNothing([Values] Blow kind, [Values(0, 1)] int hand)
        {
            float Lost(Stick s) { One(kind, hand, s, out var g); return (Rules.Health - g.F[1].Health) / Rules.Hurts[(int)kind]; }
            // Their left comes from my right
            float side = hand == 0 ? 1f : -1f;
            Vector2 fits = kind == Blow.Kick ? Vector2.down : new Vector2(side, 0f);
            Assert.AreEqual(Rules.Block, Lost(Go(0f, 0f, false, true)), 1e-3f);
            Assert.AreEqual(Rules.Aimed, Lost(Go(fits.x, fits.y, false, true)), 1e-3f);
            Assert.AreEqual(Rules.Wrong, Lost(Go(-side, 0f, false, true)), 1e-3f);
            Assert.AreEqual(Rules.Wrong, Lost(kind == Blow.Kick ? Go(side, 0f, false, true) : Go(0f, -1f, false, true)), 1e-3f);
            Assert.AreEqual(1f, Lost(Still), 1e-3f);
        }

        [Test]
        public void NobodyHitsWhileTheyBlock()
        {
            var g = new Game();
            var all = Run(g, 3f, n => new Stick { Block = true, Left = n < 150 && n % 20 < 3, Right = n < 150 && n % 20 > 10 && n % 20 < 13, High = n % 60 == 0 });
            Assert.AreEqual(0, Count(all, Ev.Throw));
            // ...and what was pressed long ago doesn't come out afterwards
            Assert.AreEqual(0, Count(Run(g, 1f), Ev.Throw));
        }

        [Test]
        public void DodgingWinsOverBlocking()
        {
            var g = new Game();
            Run(g, 0.4f, _ => Go(1f, 0f, true, true));
            Assert.AreEqual(Act.Dodge, g.F[0].Act);
            Assert.AreEqual(0f, g.F[0].Guard);
        }

        [Test]
        public void AfterADodgeOrAnAimedBlockTheNextOneIsACounter([Values(false, true)] bool block)
        {
            var g = new Game();
            int after = Steps(Rules.Lands[0]) + 2;
            var all = Run(g, 1.6f, n => Press(n, Blow.Jab, 0), n => n < after ? Go(1f, 0f, !block, block) : Press(n, Blow.Jab, 1, after + 4));
            Assert.AreEqual(1, all.Single(e => e.Kind == Ev.Hit && e.Who == 0).M);
            Assert.AreEqual(Rules.Hurts[0] * Rules.Counter, Rules.Health - g.F[0].Health, 1e-3f);
        }

        // ---------------------------------------------------------------- balance

        [Test]
        public void NobodyBendsForEver([Values(-1f, 0f)] float y)
        {
            var g = new Game();
            var all = Run(g, 6f, _ => Go(y == 0f ? 1f : 0f, y, true));
            Assert.GreaterOrEqual(Count(all, Ev.Wobble, 0), 1);
            Run(g, 4f);
            Assert.AreEqual(0f, g.F[0].Strain, 1e-3f);
        }

        [Test]
        public void SomebodyWhoSwaysIsHitHarder()
        {
            var g = new Game();
            g.F[1].Strain = 0.9999f;
            Run(g, 0.05f, null, _ => Go(1f, 0f, true)); // tips over at once
            g.F[1].Strain = 1f;
            var all = Run(g, 0.7f, n => Press(n, Blow.Jab, 0), _ => Duck);
            if (Count(all, Ev.Wobble, 1) == 0) Assert.AreEqual(Act.Wobble, g.F[1].Act);
            Assert.AreEqual(Rules.Hurts[0] * Rules.Exposed, Rules.Health - g.F[1].Health, 1e-3f);
        }

        // ---------------------------------------------------------------- the end

        static Game Nearly(int who, float left = 1f) { var g = new Game(); g.F[who].Health = left; return g; }

        [Test]
        public void WhoeverHasNothingLeftFallsIntoTheLake([Values] Blow kind, [Values(0, 1)] int hand)
        {
            var g = Nearly(1);
            var all = Run(g, 3f, n => Press(n, kind, hand));
            Assert.IsTrue(g.Over);
            Assert.AreEqual(0, g.Winner);
            Assert.AreEqual(1, Count(all, Ev.Out, 1));
            Assert.AreEqual(1, Count(all, Ev.Splash, 1));
            Assert.AreEqual(1, Count(all, Ev.Won, 0));
            Assert.Less(g.Poses[1].At[Stance.Head].y, Rules.Water);
        }

        [Test]
        public void ABlockCanBeTheLastStraw()
        {
            var g = Nearly(1, 0.5f);
            Run(g, 1f, n => Press(n, Blow.Hook, 0), _ => Go(0f, 0f, false, true));
            Assert.AreEqual(0, g.Winner);
        }

        [Test]
        public void BothInTheLakeIsADraw()
        {
            var g = Nearly(1);
            g.F[0].Health = 1f;
            var all = Run(g, 3f, n => Press(n, Blow.Jab, 0), n => Press(n, Blow.Jab, 0));
            Assert.IsTrue(g.Over);
            Assert.AreEqual(-1, g.Winner);
            Assert.AreEqual(2, Count(all, Ev.Splash));
        }

        [Test]
        public void WhenTheTimeIsUpWhoeverHasLessFalls()
        {
            var g = new Game();
            g.F[0].Health = 40f;
            var all = Run(g, Rules.Seconds + 3f);
            Assert.AreEqual(1, g.Winner);
            Assert.AreEqual(1, Count(all, Ev.Splash, 0));
        }

        [Test]
        public void LevelMeansOneMoreBlow()
        {
            var g = new Game();
            var all = Run(g, Rules.Seconds + 0.1f);
            Assert.IsTrue(g.Sudden);
            Assert.IsFalse(g.Over);
            Run(g, 0.6f, null, n => Press(n, Blow.Jab, 1));
            Assert.AreEqual(1, g.Winner);

            g = new Game();
            Run(g, Rules.Seconds + Rules.Overtime + 0.2f);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(-1, g.Winner);
        }

        // ---------------------------------------------------------------- how it looks

        [Test]
        public void AFistOrAFootReallyGetsThere([Values] Blow kind, [Values(0, 1)] int hand)
        {
            var g = new Game();
            Vector3 at = default, aim = default;
            Run(g, 1f, n =>
            {
                if (g.F[1].SinceHurt < 0.001f || g.F[1].Health == Rules.Health) { at = g.Poses[0].At[Stance.Fist(kind, hand)]; aim = kind == Blow.Kick ? (g.Poses[1].At[Stance.FootL] + g.Poses[1].At[Stance.CalfL]) * 0.5f : g.Poses[1].Skull; }
                return Press(n, kind, hand);
            });
            if (kind == Blow.Kick) aim = hand == 0 ? (g.Poses[1].At[Stance.FootR] + g.Poses[1].At[Stance.CalfR]) * 0.5f : aim;
            Assert.Less((at - aim).magnitude, kind == Blow.Kick ? 0.24f : 0.25f, "{0} against {1}", at, aim);
        }

        /// <summary>The least that is between a fist and the middle of a head, over a whole blow.</summary>
        static float Nearest(Blow kind, int hand, Stick other)
        {
            var g = new Game();
            float least = 9f;
            Run(g, 1.2f, n => { least = Mathf.Min(least, (g.Poses[0].At[Stance.Fist(kind, hand)] - g.Poses[1].Skull).magnitude); return Press(n, kind, hand); }, _ => other);
            return least;
        }

        [Test]
        public void WhatMissesCanBeSeenToMiss([Values(0, 1)] int hand)
        {
            TestContext.WriteLine("jab {0} {1} {2}, hook {3} {4} {5}", Nearest(Blow.Jab, hand, Weave), Nearest(Blow.Jab, hand, WeaveL), Nearest(Blow.Jab, hand, Duck), Nearest(Blow.Hook, hand, Duck), Nearest(Blow.Hook, hand, Weave), Nearest(Blow.Hook, hand, WeaveL));
            Assert.Greater(Nearest(Blow.Jab, hand, Weave), 0.20f);
            Assert.Greater(Nearest(Blow.Jab, hand, WeaveL), 0.20f);
            Assert.Greater(Nearest(Blow.Jab, hand, Duck), 0.20f);
            Assert.Greater(Nearest(Blow.Hook, hand, Duck), 0.20f);
            Assert.Less(Nearest(Blow.Hook, hand, Weave), 0.26f);
            Assert.Less(Nearest(Blow.Hook, hand, WeaveL), 0.26f);
        }

        [Test]
        public void NothingJumps()
        {
            // Two of them at it for a while: no joint goes further in a step than a fist can
            var g = new Game();
            var brains = new[] { new Brain(0.9f, 5), new Brain(0.5f, 6) };
            var was = new Vector3[2, Stance.Bones];
            float most = 0f;
            string where = "";
            for (int n = 0; n < Steps(60f); n++)
            {
                g.Step(brains[0].Think(g, 0), brains[1].Think(g, 1));
                g.Events.Clear();
                for (int i = 0; i < 2; i++)
                    for (int k = 0; k < Stance.Bones; k++)
                    {
                        var p = g.Poses[i].At[k];
                        Assert.IsFalse(float.IsNaN(p.x + p.y + p.z));
                        float far = (p - was[i, k]).magnitude;
                        if (n > 0 && far > most) { most = far; where = "bone " + k + " of " + i + " at step " + n + ": " + g.F[i].Act + " " + g.F[i].T + ", " + string.Join(", ", g.F[i].Limbs.Select(l => l.Kind + " " + l.T + " " + l.Went + " " + l.Broken)); }
                        was[i, k] = p;
                    }
            }
            Assert.Less(most, 0.30f, where);
        }

        [Test]
        public void ArmsAndLegsKeepTheirLength()
        {
            var g = new Game();
            var brains = new[] { new Brain(1f, 8), new Brain(1f, 9) };
            for (int n = 0; n < Steps(40f); n++)
            {
                g.Step(brains[0].Think(g, 0), brains[1].Think(g, 1));
                foreach (var p in g.Poses)
                    foreach (int k in new[] { Stance.ForeL, Stance.HandL, Stance.ForeR, Stance.HandR, Stance.CalfL, Stance.FootL, Stance.CalfR, Stance.FootR })
                        Assert.AreEqual((Stance.Rest[k] - Stance.Rest[Stance.Parent[k]]).magnitude, (p.At[k] - p.At[Stance.Parent[k]]).magnitude, 0.004f);
            }
        }

        // ---------------------------------------------------------------- bots

        static int Match(float a, float b, int seed, out Game g, out float took, List<Sim.Event> all = null)
        {
            g = new Game();
            var brains = new[] { new Brain(a, seed * 2 + 1), new Brain(b, seed * 2 + 2) };
            while (!g.Over && g.Time < Rules.Seconds + Rules.Overtime + 5f) { g.Step(brains[0].Think(g, 0), brains[1].Think(g, 1)); all?.AddRange(g.Events); g.Events.Clear(); }
            took = g.Time;
            return g.Winner;
        }

        [Test]
        public void TheBetterBotUsuallyWins()
        {
            int better = 0;
            for (int n = 0; n < 24; n++) if (Match(n % 2 == 0 ? 0.95f : 0.2f, n % 2 == 0 ? 0.2f : 0.95f, n, out _, out _) == n % 2) better++;
            Assert.GreaterOrEqual(better, 20);
        }

        [Test]
        public void NeitherSideIsTheBetterOne()
        {
            int first = 0, played = 0;
            for (int n = 0; n < 60; n++) { int w = Match(0.6f, 0.6f, 100 + n, out _, out _); if (w >= 0) played++; if (w == 0) first++; }
            Assert.That(first / (float)played, Is.InRange(0.3f, 0.7f));
        }

        [Test]
        public void BotsUseEverythingAndGetDone()
        {
            var all = new List<Sim.Event>();
            float sum = 0f;
            for (int n = 0; n < 30; n++) { Match(0.7f, 0.7f, 40 + n, out var g, out float took, all); Assert.IsTrue(g.Over); sum += took; }
            TestContext.WriteLine("took {0:0.0} s on average", sum / 30f);
            foreach (var group in all.GroupBy(e => e.Kind + " " + (e.Kind == Ev.Hit || e.Kind == Ev.Miss || e.Kind == Ev.Throw ? Game.Kind(e.N).ToString() : e.Kind == Ev.Block ? ((Went)e.M).ToString() : "")).OrderBy(x => x.Key)) TestContext.WriteLine("{0}: {1:0.0} a match", group.Key, group.Count() / 30f);
            foreach (Blow kind in System.Enum.GetValues(typeof(Blow))) for (int hand = 0; hand < 2; hand++) Assert.Greater(all.Count(e => e.Kind == Ev.Hit && Game.Kind(e.N) == kind && Game.Hand(e.N) == hand), 4, kind + " " + hand);
            foreach (var went in new[] { Went.Blocked, Went.Aimed }) Assert.Greater(all.Count(e => e.Kind == Ev.Block && e.M == (int)went), 10, went.ToString());
            foreach (Blow kind in System.Enum.GetValues(typeof(Blow))) Assert.Greater(all.Count(e => e.Kind == Ev.Miss && Game.Kind(e.N) == kind), 5, "missed " + kind);
            Assert.That(sum / 30f, Is.InRange(20f, 80f));
        }

        // ---------------------------------------------------------------- over the network

        [Test]
        public void SavingAndLoadingIsTheSameGame()
        {
            Assert.AreEqual(Fighter.Size, new Fighter(0).Counted());
            var a = new Game();
            var b = new Game();
            var brains = new[] { new Brain(0.8f, 1), new Brain(0.8f, 2) };
            var d = new float[Game.Size + 3];
            for (int n = 0; n < Steps(50f); n++)
            {
                Stick one = brains[0].Think(a, 0), two = brains[1].Think(a, 1);
                a.Save(d, 3);
                Assert.IsTrue(b.Load(d, 3));
                a.Step(one, two); b.Step(one, two);
                Assert.AreEqual(a.Events.Count, b.Events.Count);
                a.Events.Clear(); b.Events.Clear();
                for (int i = 0; i < 2; i++)
                {
                    Assert.AreEqual(a.F[i].Health, b.F[i].Health);
                    Assert.AreEqual(a.F[i].Act, b.F[i].Act);
                    for (int k = 0; k < Stance.Bones; k++) Assert.Less((a.Poses[i].At[k] - b.Poses[i].At[k]).magnitude, 1e-5f);
                }
            }
        }

        [Test]
        public void NonsenseIsNotLoaded()
        {
            var g = new Game();
            var d = new float[Game.Size];
            g.Save(d, 0);
            d[20] = float.NaN;
            Assert.IsFalse(g.Load(d, 0));
            Assert.IsFalse(g.Load(new float[4], 0));
        }

        [Test]
        public void WhoeverOnlyPlaysAlongHurtsNobody()
        {
            var g = new Game { Judge = false };
            var all = Run(g, 1f, n => Press(n, Blow.Hook, 0));
            Assert.AreEqual(1, Count(all, Ev.Throw, 0));
            Assert.AreEqual(0, Count(all, Ev.Hit));
            Assert.AreEqual(Rules.Health, g.F[1].Health);
        }

        // ---------------------------------------------------------------- hands, and the way to the host

        [Test]
        public void AQuickPressIsOneBlow()
        {
            var h = new Hands();
            h.Read(new Stick { Left = true }); h.Read(Still); // down and up again before the game asks
            Assert.IsTrue(h.Take().Left);
            Assert.IsFalse(h.Take().Left);
            h.Read(new Stick { Left = true });
            for (int n = 0; n < 5; n++) Assert.IsTrue(h.Take().Left); // held
            h.Read(Still); h.Read(new Stick { Left = true }); // again, with no step between
            Assert.IsFalse(h.Take().Left);
            Assert.IsTrue(h.Take().Left);
        }

        [Test]
        public void APressThatOnlyShowsInTheCountIsHeard()
        {
            Hands there = new Hands(), here = new Hands();
            var d = new float[Hands.Size];
            there.Write(d, 1); here.Hear(d); here.Take();
            there.Read(new Stick { Right = true }); there.Read(Still); // the message with it in got lost
            there.Write(d, 1); here.Hear(d);
            Assert.IsTrue(here.Take().Right);
            Assert.IsFalse(here.Take().Right);
            d[2] = float.NaN;
            here.Hear(d);
            Assert.AreEqual(0f, here.Take().Move.x);
        }

        /// <summary>A host and a joiner, so many steps apart. Every other message gets lost on the way back.</summary>
        static void Online(int late, float seconds, System.Func<int, Game, Stick> one, System.Func<int, Game, Stick> two, System.Action<int, Game, Game> look)
        {
            Game host = new Game(), said = new Game { Judge = false };
            Hands far = new Hands { Own = true }, heard = new Hands();
            Queue<float[]> up = new Queue<float[]>(), down = new Queue<float[]>();
            float[] last = null;
            var own = new Stick[Hands.Kept];
            int waited = 0, reached = 0;
            for (int n = 0; n < Steps(seconds); n++)
            {
                // The host
                if (up.Count > late) heard.Hear(up.Dequeue());
                host.Step(one(n, host), heard.Take());
                host.Events.Clear();
                var d = new float[Game.Size + 1];
                d[0] = heard.Reached;
                host.Save(d, 1);
                down.Enqueue(d);
                // The joiner
                far.Read(two(n, said));
                far.Take();
                waited++;
                if (down.Count > late) { d = down.Dequeue(); if (n % 2 == 0) { last = d; waited = 0; reached = (int)d[0]; } }
                d = new float[Hands.Size]; far.Write(d, 1); up.Enqueue(d);
                if (last == null) continue;
                Assert.IsTrue(said.Load(last, 1));
                said.Guess(Mathf.Min(waited, 5), own, far.Since(reached, own));
                look(n, host, said);
            }
        }

        [TestCase(0), TestCase(3), TestCase(6)]
        public void TheJoinersOwnBlowStartsAtOnceAndNeverGoesBack(int late)
        {
            foreach (var kind in new[] { Blow.Jab, Blow.Hook, Blow.Kick })
            {
                int start = 40, first = -1; float was = -1f;
                Online(late, 2f, (n, g) => Still, (n, g) => Press(n, kind, 1, start), (n, host, g) =>
                {
                    var f = g.F[1];
                    if (first < 0 && f.Act == Act.Blow) first = n;
                    if (first < 0 || n - first > Steps(Rules.Lands[(int)kind])) return;
                    Assert.AreEqual(Act.Blow, f.Act, kind + " at " + n);
                    Assert.GreaterOrEqual(f.T, was - 1e-4f);
                    was = f.T;
                });
                Assert.LessOrEqual(first, start + (kind == Blow.Jab ? 0 : 3));
            }
        }

        [Test]
        public void AFastOnlineFightHardlyJumps()
        {
            var bots = new[] { new Brain(0.9f, 11), new Brain(0.9f, 12) };
            var was = new Vector3[2, Stance.Bones];
            float most = 0f; bool met = false; int hits = 0;
            Online(4, 30f, (n, g) => bots[0].Think(g, 0), (n, g) => bots[1].Think(g, 1), (n, host, g) =>
            {
                for (int i = 0; i < 2; i++)
                    for (int k = 0; k < Stance.Bones; k++)
                    {
                        if (met) { float far = (g.Poses[i].At[k] - was[i, k]).magnitude; most = Mathf.Max(most, far); if (far > 0.3f) hits++; }
                        was[i, k] = g.Poses[i].At[k];
                    }
                met = true;
            });
            TestContext.WriteLine("most " + most + ", over 30 cm " + hits);
            Assert.Less(hits, 60); // of 60000: whenever a blow of theirs turns out to have been stopped. The view slides over those
        }
    }
}
