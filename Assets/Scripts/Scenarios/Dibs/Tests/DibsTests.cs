using System;
using System.Collections.Generic;
using System.Linq;
using Dibs.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Dibs.Tests
{
    /// <summary>The rules of Shotgun. How to run these: README, "Tests".</summary>
    public class DibsTests
    {
        static readonly Stick still = default;
        static int ShopSteps => Mathf.RoundToInt(Rules.Shop / Rules.Frame);

        static Game Outside(int seed = 3, float at = 2f)
        {
            var g = new Game(seed);
            g.P[0].Pos = new Vector2(-1f, -1f); g.P[1].Pos = new Vector2(1f, -1f);
            for (int i = 0; i < ShopSteps; i++) g.Step(still, still);
            Assert.IsTrue(g.Open);
            g.P[0].Pos = new Vector2(-1f, at); g.P[1].Pos = new Vector2(1f, at);
            g.Events.Clear();
            return g;
        }

        static void Run(Game g, float seconds, Stick a = default, Stick b = default) { for (int i = 0; i < seconds / Rules.Frame; i++) g.Step(a, b); }
        static bool Had(Game g, Ev kind, int who = -1, int n = -1) => g.Events.Any(e => e.Kind == kind && (who < 0 || e.Who == who) && (n < 0 || e.N == n));

        [Test]
        public void TheDoorsStayShutUntilMomHasPaid()
        {
            var g = new Game(1);
            var up = new Stick { Move = Vector2.up };
            g.P[0].Pos = new Vector2(-0.5f, -2f); g.P[1].Pos = new Vector2(0.8f, -2f);
            Run(g, Rules.Shop - 0.5f, up, up);
            Assert.Less(g.P[0].Pos.y, 0f); Assert.IsFalse(Had(g, Ev.Paid));
            Run(g, 1.6f, up, up);
            Assert.IsTrue(Had(g, Ev.Paid)); Assert.Greater(g.P[0].Pos.y, 1f); Assert.Greater(g.P[1].Pos.y, 1f);
        }

        [Test]
        public void BothFindTheSameThings([Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            var g = new Game(seed);
            for (int i = 0; i < 16; i += 2)
            {
                Assert.AreEqual(g.Items[i].Kind, g.Items[i + 1].Kind);
            }
            for (int i = 0; i < 18; i += 2)
            {
                // Equally far for both: across from each other, or both in the middle
                Assert.AreEqual(-g.Items[i].Pos.x, g.Items[i + 1].Pos.x, 1e-4f);
                if (g.Items[i].Pos.x != 0f) Assert.AreEqual(g.Items[i].Pos.y, g.Items[i + 1].Pos.y, 1e-4f);
            }
            Assert.AreEqual(18, g.Items.Select(i => i.Pos).Distinct().Count());
            Assert.AreEqual(1, g.Items.Count(i => i.Kind == Good.Key)); Assert.AreEqual(1, g.Items.Count(i => i.Kind == Good.Aerial));
        }

        /// <summary>Everything turns up everywhere, the key and the aerial too.</summary>
        [Test]
        public void ThingsLieSomewhereElseEveryTime()
        {
            var seen = new HashSet<(Good, Vector2)>(); var places = new HashSet<Vector2>();
            for (int seed = 1; seed <= 2000; seed++) foreach (var it in new Game(seed).Items) { seen.Add((it.Kind, it.Pos)); places.Add(it.Pos); }
            Assert.AreEqual(26, places.Count); Assert.AreEqual(places.Count * Goods.Kinds, seen.Count);
        }

        /// <summary>Somebody can get to everything, and reach it.</summary>
        [Test]
        public void EverythingIsWithinReach()
        {
            foreach (var it in Enumerable.Range(1, 60).SelectMany(seed => new Game(seed).Items))
            {
                bool any = false;
                for (int k = 0; k < 16; k++)
                {
                    float a = k * Mathf.PI / 8f; var p = it.Pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (Rules.Reach - 0.1f);
                    any |= (Place.Clear(p, Rules.Body, 0f, false) - p).magnitude < 0.01f;
                }
                Assert.IsTrue(any, it.Kind + " at " + it.Pos.x + ", " + it.Pos.y);
            }
        }

        [Test]
        public void FourThingsFitInTheBag()
        {
            var g = new Game(4);
            for (int i = 0; i < 5; i++)
            {
                g.P[0].Pos = new Vector2(-1f, -4.6f);
                g.Items[i].Pos = new Vector2(-1f, -4f); g.Items[i].By = -1;
                g.Step(new Stick { Do = true }, still); g.Step(still, still);
            }
            Assert.IsTrue(g.P[0].Bag.All(b => b >= 0)); Assert.AreEqual(4, g.Items.Count(i => i.By == 0)); Assert.IsTrue(Had(g, Ev.No, 0));
            int first = g.P[0].Bag[0];
            g.Step(new Stick { One = true }, still);
            Assert.AreEqual(-1, g.P[0].Bag[0]); Assert.AreEqual(1, g.Items.Count(i => i.Floor && (int)i.Kind == first && i.By < 0));
        }

        [Test]
        public void AShoveInTheShopCostsSomething()
        {
            var g = new Game(4);
            g.P[0].Pos = new Vector2(-0.6f, -5f); g.P[1].Pos = new Vector2(0.4f, -5f);
            g.P[1].Bag[0] = (int)g.Items[16].Kind; g.Items[16].By = 1;
            g.Step(new Stick { Shove = true }, still);
            Assert.AreEqual(-1, g.P[1].Bag[0]); Assert.AreEqual(-1, g.Items[16].By); Assert.IsTrue(g.Items[16].Floor); Assert.AreEqual(Act.Trip, g.P[1].Act);
        }

        static void Give(Game g, int who, Good what) => g.P[who].Bag[0] = (int)what;
        static readonly Stick use = new Stick { One = true };

        [Test]
        public void AMelonKnocksThemOver()
        {
            var g = Outside(); g.P[1].Pos = new Vector2(1f, 5.6f);
            Give(g, 0, Good.Melon);
            g.Step(use, still); Run(g, 1f);
            Assert.IsTrue(Had(g, Ev.Hurt, 1, (int)Hit.Melon)); Assert.AreEqual(-1, g.P[0].Bag[0]);
        }

        [Test]
        public void WhoeverSwervesIsNotHit()
        {
            var g = Outside(3, 1.5f); g.P[1].Pos = new Vector2(-2.5f, 9.5f); g.P[0].Pos = new Vector2(-2.5f, 1.5f);
            Give(g, 0, Good.Melon);
            g.Step(use, still); Run(g, 0.7f, still, new Stick { Move = Vector2.right });
            Assert.IsTrue(Had(g, Ev.Splat, 0)); Assert.IsFalse(Had(g, Ev.Hurt, 1, (int)Hit.Melon));
        }

        [Test]
        public void AnUmbrellaTakesOneHit()
        {
            var g = Outside(); g.P[1].Pos = new Vector2(1f, 5.6f);
            Give(g, 0, Good.Melon); Give(g, 1, Good.Umbrella);
            g.Step(use, use); Run(g, 1f);
            Assert.IsTrue(Had(g, Ev.Block, 1)); Assert.IsFalse(Had(g, Ev.Hurt, 1)); Assert.AreEqual(0f, g.P[1].Shield);
        }

        [Test]
        public void MilkIsSlippery()
        {
            var g = Outside(3, 5f); g.P[1].Pos = new Vector2(-1f, 1.2f);
            Give(g, 0, Good.Milk);
            g.Step(use, still); Run(g, 0.9f, new Stick { Move = Vector2.up }, new Stick { Move = Vector2.up });
            Assert.IsTrue(Had(g, Ev.Hurt, 1, (int)Hit.Milk)); Assert.IsFalse(Had(g, Ev.Hurt, 0, (int)Hit.Milk));
        }

        [Test]
        public void ADrinkIsFasterAndGeeseAreSlower()
        {
            float Far(Good? what, bool other)
            {
                var g = Outside(5, 1.2f); g.P[0].Pos = new Vector2(-0.6f, 1.2f); g.P[1].Pos = new Vector2(8f, 1.2f);
                if (what != null) Give(g, other ? 1 : 0, what.Value);
                g.Step(other ? still : use, other ? use : still); Run(g, 1.6f, new Stick { Move = Vector2.up });
                return g.P[0].Pos.y;
            }
            float plain = Far(null, false);
            Assert.Greater(Far(Good.Drink, false), plain + 1.5f); Assert.Less(Far(Good.Bread, true), plain - 0.7f);
        }

        [Test]
        public void TheKeyLocksOnlyTheOther()
        {
            var g = Outside(); g.P[0].Pos = Place.Seat; g.P[1].Pos = new Vector2(-6f, 70f);
            Give(g, 1, Good.Key);
            g.Step(still, use); Run(g, 2f);
            Assert.IsFalse(g.Over); Assert.IsTrue(Had(g, Ev.Rattle, 0));
            Run(g, Rules.LockFor);
            Assert.IsTrue(g.Over); Assert.AreEqual(0, g.Winner);
        }

        [Test]
        public void TheAerialGetsItsLightning()
        {
            var g = Outside(); g.P[1].Pos = new Vector2(1f, 6f);
            Give(g, 0, Good.Aerial);
            g.Step(use, still); Run(g, 2.4f);
            Assert.IsTrue(Had(g, Ev.Hurt, 1, (int)Hit.Bolt));
        }

        [Test]
        public void BalloonsGoOverEverything()
        {
            var g = Outside(3, 7f); g.P[0].Pos = new Vector2(1.7f, 7f); g.P[1].Pos = new Vector2(-8f, 1.5f);
            Give(g, 0, Good.Balloons);
            g.Step(use, still); Run(g, 1f, new Stick { Move = Vector2.up });
            Assert.Greater(g.P[0].High, 1.5f); Assert.IsFalse(Had(g, Ev.Hurt, 0));
            Run(g, 3f); Assert.AreEqual(0f, g.P[0].High);
        }

        [Test]
        public void OneFallsOverWhatOneDoesntJump()
        {
            for (int jumps = 0; jumps < 2; jumps++)
            {
                var g = Outside(3, 1.5f); g.P[0].Pos = new Vector2(1.7f, 6f); g.P[1].Pos = new Vector2(-8f, 1.5f);
                for (int i = 0; i < 70; i++) g.Step(new Stick { Move = Vector2.up, Do = jumps == 1 && g.P[0].Pos.y > 7.1f && g.P[0].Pos.y < 8f }, still);
                Assert.AreEqual(jumps == 0, Had(g, Ev.Hurt, 0, (int)Hit.Hurdle));
            }
        }

        static readonly Stick press = new Stick { Do = true };

        [Test]
        public void AJumpPressedJustBeforeLandingCounts()
        {
            for (int early = 0; early < 2; early++)
            {
                var g = Outside(); g.Step(press, still);
                Assert.IsTrue(Had(g, Ev.Jump, 0));
                float air = 2f * Rules.Jump / Rules.Fall;
                Run(g, air - Rules.Early * (early == 1 ? 2f : 0.5f)); Assert.Greater(g.P[0].High, 0f);
                g.Events.Clear(); g.Step(press, still); Run(g, Rules.Early * 2f + 0.1f);
                Assert.AreEqual(early == 0 ? 1 : 0, g.Events.Count(e => e.Kind == Ev.Jump));
            }
        }

        [Test]
        public void WhatIsPressedWhileGettingUpCounts()
        {
            var g = Outside(); g.P[1].Pos = g.P[0].Pos + new Vector2(0.9f, 0f); Give(g, 1, Good.Drink);
            g.Step(new Stick { Shove = true }, still); Assert.AreEqual(Act.Trip, g.P[1].Act);
            Run(g, Rules.Trip - Rules.Early * 0.5f); Assert.AreEqual(Act.Trip, g.P[1].Act);
            g.Step(still, new Stick { One = true, Do = true }); Run(g, Rules.Early);
            Assert.IsTrue(Had(g, Ev.Use, 1, (int)Good.Drink)); Assert.IsTrue(Had(g, Ev.Jump, 1));
        }

        [Test]
        public void ATakePressedJustBeforeTheShelfCounts()
        {
            var g = new Game(4); foreach (int i in Enumerable.Range(0, g.Items.Length)) g.Items[i].Pos = new Vector2(8f, -2f);
            g.P[0].Pos = new Vector2(0f, -6.8f); g.P[0].Vel = Vector2.up * Rules.InShop; g.Items[0].Pos = new Vector2(0f, -6.8f + Rules.Reach + 0.5f);
            var up = new Stick { Move = Vector2.up }; var both = up; both.Do = true;
            Assert.AreEqual(-1, g.Nearest(0));
            g.Step(both, still); Run(g, Rules.Early * 0.9f, up);
            Assert.IsTrue(Had(g, Ev.Take, 0)); Assert.IsFalse(Had(g, Ev.No, 0));
            // With nothing there, they hear so, once
            g.Events.Clear(); g.P[0].Pos = new Vector2(0f, -6.8f); g.Step(press, still); Run(g, 0.5f);
            Assert.AreEqual(1, g.Events.Count(e => e.Kind == Ev.No));
        }

        /// <summary>The joiner's machine takes over a game with a press still waiting.</summary>
        [Test]
        public void AWaitingPressGoesOverTheLine()
        {
            var g = Outside(); g.Step(press, still); Run(g, 0.62f); g.Step(new Stick { Do = true, Three = true, Shove = true }, still);
            Assert.Greater(g.P[0].DoIn, 0f);
            var tape = new Foresight.Tape(); g.Sync(tape.Start(true));
            var other = new Game(3); other.Sync(tape.Start(false));
            Assert.AreEqual(g.P[0].DoIn, other.P[0].DoIn, 1e-4f); Assert.AreEqual(g.P[0].ShoveIn, other.P[0].ShoveIn, 1e-4f); Assert.AreEqual(g.P[0].UseIn, other.P[0].UseIn, 1e-4f); Assert.AreEqual(g.P[0].UseWhat, other.P[0].UseWhat);
        }

        /// <summary>From both sides, straight at it: nobody gets stuck on the car or its open door.</summary>
        [Test]
        public void TheSeatCanBeReached([Values(-4f, -1f, 0.4f, 2f, 4f)] float x)
        {
            var g = Outside(); g.P[0].Pos = new Vector2(x, Place.Goal - 6f); g.P[1].Pos = new Vector2(-8f, 1.5f);
            for (int i = 0; i < 60 * 4 && !g.Over; i++) g.Step(new Stick { Move = Vector2.ClampMagnitude(Place.Seat - g.P[0].Pos, 1f) }, still);
            Assert.IsTrue(g.Over); Assert.AreEqual(0, g.Winner);
        }

        [Test]
        public void AShoveStartsTheClimbAgain()
        {
            var g = Outside(); g.P[0].Pos = Place.Seat + new Vector2(0.3f, -0.4f); g.P[1].Pos = Place.Seat + new Vector2(-0.7f, -0.6f); g.P[1].Locked = 9f; g.P[1].Yaw = 0f;
            Run(g, Rules.Board * 0.6f); Assert.Greater(g.P[0].Seat, 0.3f);
            g.Step(still, new Stick { Shove = true });
            Assert.AreEqual(0f, g.P[0].Seat, 0.06f); Assert.AreEqual(Act.Trip, g.P[0].Act);
        }

        [Test]
        public void NobodyIsEverInsideSomething([Values(1, 2, 3, 4)] int seed)
        {
            var g = new Game(seed); var dice = new System.Random(seed);
            Stick a = default, b = default;
            for (int i = 0; i < 60 * 70; i++)
            {
                if (i % 25 == 0) { a = Any(); b = Any(); }
                g.Step(a, b);
                foreach (var p in g.P)
                {
                    if (p.Act == Act.In) continue;
                    Assert.LessOrEqual(Mathf.Abs(p.Pos.x), 10f); Assert.That(p.Pos.y, Is.InRange(-Place.ShopDeep, Place.Goal + 3f));
                    Assert.Less((Place.Clear(p.Pos, Rules.Body - 0.12f, p.High, g.Open) - p.Pos).magnitude, 0.12f, $"at {p.Pos.x}, {p.Pos.y}, step {i}");
                }
            }
            Stick Any() => new Stick { Move = new Vector2((float)dice.NextDouble() * 2f - 1f, (float)dice.NextDouble() * 2f - 0.7f), Do = dice.Next(3) == 0, Shove = dice.Next(4) == 0, One = dice.Next(5) == 0, Two = dice.Next(5) == 0 };
        }

        /// <summary>What the bots make of it: every game ends in the seat, everything in the shop is used, and neither side has it easier.</summary>
        [Test]
        public void BotsGetThere()
        {
            var kinds = new Dictionary<string, int>(); var used = new int[Goods.Kinds]; int[] won = new int[3]; float all = 0f, longest = 0f; int games = 60, items = 0, late = 0;
            for (int seed = 1; seed <= games; seed++)
            {
                var g = new Game(seed); var a = new Brain(0.6f, seed * 2); var b = new Brain(0.6f, seed * 2 + 1);
                while (!g.Over) { g.Step(Stick.Unpack(a.Think(g, 0).Pack()), Stick.Unpack(b.Think(g, 1).Pack())); if (g.Tick == ShopSteps) items += g.P.Sum(p => p.Bag.Count(k => k >= 0)); }
                won[g.Winner + 1]++; all += g.Since; longest = Mathf.Max(longest, g.Since); if (g.Left <= 0f) late++;
                foreach (var e in g.Events) { string k = e.Kind == Ev.Hurt ? "Hurt " + (Hit)e.N : e.Kind.ToString(); kinds[k] = kinds.TryGetValue(k, out int n) ? n + 1 : 1; if (e.Kind == Ev.Use) used[e.N]++; }
            }
            TestContext.WriteLine($"red {won[1]}, blue {won[2]}, nobody {won[0]}; {all / games:0.0} s on average, {longest:0.0} at most, {late} out of time; {items / (games * 2f):0.0} things each");
            TestContext.WriteLine(string.Join(", ", kinds.OrderByDescending(p => p.Value).Select(p => $"{p.Key} {p.Value / (float)games:0.0}")));
            TestContext.WriteLine(string.Join(", ", used.Select((n, i) => $"{(Good)i} {n}")));
            Assert.Less(late, games / 10); Assert.That(won[1], Is.InRange(games * 0.3f, games * 0.7f)); Assert.IsTrue(used.All(n => n > 0)); Assert.Greater(items, games * 2 * 3);
        }

        /// <summary>A good one fills its bag better. Out in the storm luck counts for a lot: it wins about 55 of 100, so 40 games only show that it does no worse.</summary>
        [Test]
        public void AGoodBotBeatsABadOne()
        {
            int good = 0, more = 0, less = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                var g = new Game(seed); int who = seed & 1; var a = new Brain(who == 0 ? 0.95f : 0.1f, seed * 2); var b = new Brain(who == 1 ? 0.95f : 0.1f, seed * 2 + 1);
                while (!g.Over)
                {
                    g.Step(a.Think(g, 0), b.Think(g, 1));
                    if (g.Tick == ShopSteps) { more += g.P[who].Bag.Count(k => k >= 0); less += g.P[1 - who].Bag.Count(k => k >= 0); }
                }
                if (g.Winner == who) good++;
            }
            TestContext.WriteLine($"{good} of 40; {more} things against {less}");
            Assert.GreaterOrEqual(good, 20); Assert.Greater(more, less + 10);
        }
    }
}
