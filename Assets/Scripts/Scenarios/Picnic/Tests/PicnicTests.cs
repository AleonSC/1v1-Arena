using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Picnic.Sim;
using UnityEngine;

namespace Picnic.Tests
{
    public class PicnicTests
    {
        /// <summary>A lawn nobody comes to by themselves.</summary>
        static Game Quiet(int seed = 1) => new Game(seed) { NextWave = 1e9f };
        static void Run(Game g, float seconds) { for (int i = 0; i < seconds / Rules.Step; i++) g.Step(); }
        static int Long(Game g, int side) { var p = new List<Vector2>(); g.Path(side, p); return p.Count; }

        public static Game Play(int seed, float red = 0.8f, float blue = 0.8f, float redSends = -1f, float blueSends = -1f, System.Action<Game> each = null)
        {
            var g = new Game(seed);
            var a = new Brain(g, 0, red, seed, redSends); var b = new Brain(g, 1, blue, seed + 500, blueSends);
            for (int i = 0; i < 10000 && !g.Over; i++) { g.Step(); a.Think(Rules.Step); b.Think(Rules.Step); each?.Invoke(g); g.Events.Clear(); }
            return g;
        }

        // ---------------------------------------------------------------- the maze

        [Test]
        public void ThereIsAlwaysAWayThrough()
        {
            var g = Quiet();
            int open = Long(g, 0);
            Assert.AreEqual(Answer.Taken, g.Do(0, Order.Build(Tool.Juice, 0, Rules.Gate)), "the gate stays open");
            g.Sides[0].Sugar = 999;
            for (int r = 0; r < Rules.Rows - 1; r++) Assert.AreEqual(Answer.Done, g.Do(0, Order.Build(Tool.Juice, 3, r)));
            Assert.AreEqual(Answer.NoWay, g.Do(0, Order.Build(Tool.Juice, 3, Rules.Rows - 1)));
            Assert.Greater(Long(g, 0), open, "they walk round it");
            int sugar = g.Sides[0].Sugar, far = Long(g, 0);
            var t = g.Sides[0].On(3, 4);
            Assert.AreEqual(Answer.Done, g.Do(0, Order.Remove(t.Id)));
            Assert.AreEqual(sugar + 3, g.Sides[0].Sugar);
            Assert.Less(Long(g, 0), far);
        }

        [Test]
        public void NobodyIsWalledInOrBuiltOn()
        {
            var g = Quiet();
            g.Sides[0].Sugar = 999;
            g.Hatch(0, Pest.Ant, 1);
            while (g.Sides[0].Bugs[0].At.x < 2.5f) g.Step();
            var at = g.Sides[0].Bugs[0].At;
            Assert.AreEqual(Answer.Bug, g.Do(0, Order.Build(Tool.Juice, (int)at.x, (int)at.y)));
            int c = (int)at.x, r = (int)at.y;
            for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) if (x != 0 || y != 0) g.Do(0, Order.Build(Tool.Juice, c + x, r + y));
            Assert.Less(g.Sides[0].Towers.Count, 8, "one side of it has to stay open");
        }

        [Test]
        public void NothingIsBuiltOnCreditOrOutside()
        {
            var g = Quiet();
            g.Sides[0].Sugar = 64;
            Assert.AreEqual(Answer.NoSugar, g.Do(0, Order.Build(Tool.Glass, 3, 3)));
            Assert.AreEqual(Answer.Taken, g.Do(0, Order.Build(Tool.Juice, 8, 3)));
            Assert.AreEqual(Answer.No, g.Do(0, new Order { What = Verb.Build, Id = 9 }));
            Assert.AreEqual(Answer.No, g.Do(0, new Order { What = Verb.Send, Id = -1 }));
            Assert.AreEqual(64, g.Sides[0].Sugar);
        }

        // ---------------------------------------------------------------- sugar

        [Test]
        public void SendingPaysForGood()
        {
            var g = Quiet();
            Assert.AreEqual(Answer.Done, g.Do(0, Order.Send(Pest.Ant)));
            Assert.AreEqual(Rules.StartSugar - 12, g.Sides[0].Sugar);
            Assert.AreEqual(Rules.StartIncome + 1, g.Sides[0].Income);
            Run(g, Rules.PayEvery + 0.1f);
            Assert.AreEqual(Rules.StartSugar - 12 + Rules.StartIncome + 1, g.Sides[0].Sugar);
            Assert.AreEqual(6, g.Sides[1].Bugs.Count, "all six are on the other lawn");
            g.Sides[0].Sugar = 999;
            Assert.AreEqual(Answer.Later, g.Do(0, Order.Send(Pest.Raccoon)));
        }

        [Test]
        public void TwiceStrongerAndNoMore()
        {
            var g = Quiet();
            g.Sides[0].Sugar = 500;
            g.Do(0, Order.Build(Tool.Soda, 2, 2)); g.Do(0, Order.Build(Tool.Juice, 2, 3));
            var t = g.Sides[0].Towers[0];
            Assert.AreEqual(45, Game.Price(t));
            g.Do(0, Order.Stronger(t.Id));
            Assert.AreEqual(75, Game.Price(t), "76.5, in steps of 5");
            g.Do(0, Order.Stronger(t.Id));
            Assert.AreEqual(-1, Game.Price(t));
            Assert.AreEqual(Answer.No, g.Do(0, Order.Stronger(t.Id)));
            Assert.AreEqual(Answer.No, g.Do(0, Order.Stronger(g.Sides[0].Towers[1].Id)), "a juice box is only a wall");
            Assert.AreEqual(500 - 45 - 45 - 75 - 5, g.Sides[0].Sugar);
            Assert.AreEqual(Answer.No, g.Do(1, Order.Remove(t.Id)), "and it's not the other one's");
        }

        // ---------------------------------------------------------------- lunch

        [Test]
        public void WhatTheyStealLandsOnTheOtherBlanket()
        {
            var g = Quiet(2);
            g.Do(1, Order.Send(Pest.Ant));
            Run(g, 40f);
            Assert.AreEqual(6, g.Sides[0].Left);
            Assert.AreEqual(18, g.Sides[1].Left);
            Assert.AreEqual(6, g.Sides[1].Stolen);
            Assert.AreEqual(18, g.Sides[1].Food.Select(f => f.Spot).Distinct().Count(), "each has a place of its own");
        }

        [Test]
        public void ASquashedBugDropsWhatItHad()
        {
            var g = Quiet(3);
            g.Hatch(0, Pest.Ant, 1);
            var s = g.Sides[0];
            while (s.Bugs[0].Has.Count == 0) g.Step();
            while (s.Bugs.Count > 0) { g.Do(0, Order.Slap(s.Bugs[0].At)); g.Step(); }
            var f = s.Food.Single(x => x.At == Lies.Ground);
            Assert.AreEqual(Rules.Lunch, s.Left, "it's still theirs");
            Assert.AreEqual(Answer.Done, g.Do(0, Order.PutBack(f.Id)));
            Assert.AreEqual(Lies.Home, f.At);
            Assert.AreEqual(Answer.No, g.Do(0, Order.PutBack(f.Id)));
        }

        [Test]
        public void SomebodyElseTakesWhatLiesAbout()
        {
            var g = Quiet(4);
            var s = g.Sides[0];
            s.Food[0].At = Lies.Ground; s.Food[0].Where = new Vector2(3.5f, Rules.Gate + 0.5f);
            g.Hatch(0, Pest.Ant, 1);
            Run(g, 5f);
            Assert.AreEqual(Lies.Carried, s.Food[0].At);
            Assert.AreEqual(s.Bugs[0].Id, s.Food[0].By);
        }

        [Test]
        public void TheRaccoonTakesThreeAndKnocksThingsOver()
        {
            var g = Quiet(5);
            g.Sides[0].Sugar = 99;
            g.Do(0, Order.Build(Tool.Ketchup, 3, 5));
            g.Hatch(0, Pest.Raccoon, 1);
            bool down = false;
            for (int i = 0; i < 30 * 45; i++) { g.Step(); down |= g.Sides[0].Towers[0].Down > 0f; }
            Assert.IsTrue(down);
            Assert.AreEqual(Rules.Lunch - 3, g.Sides[0].Left);
        }

        [Test]
        public void AnEmptyBlanketEndsIt()
        {
            var g = Quiet(6);
            g.Sides[0].Food.RemoveRange(1, Rules.Lunch - 1);
            g.Hatch(0, Pest.Wasp, 1);
            Run(g, 30f);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(1, g.Winner);
            Assert.Less(g.Time, 30f);
            Assert.AreEqual(Answer.No, g.Do(0, Order.Send(Pest.Ant)));
        }

        [Test]
        public void WithAsMuchLeftItGoesOnABit()
        {
            var g = Quiet(7);
            Run(g, Rules.Seconds + 1f);
            Assert.IsFalse(g.Over);
            Run(g, Rules.Extra);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(-1, g.Winner);
        }

        // ---------------------------------------------------------------- what stands on the lawn

        static float Lost(Tool what, Pest whom, float seconds, int c = 3, int r = 5)
        {
            var g = Quiet(8);
            g.Sides[0].Sugar = 99;
            g.Do(0, Order.Build(what, c, r));
            var b = g.Hatch(0, whom, 1);
            b.Most = b.Health = 1e5f;
            Run(g, seconds);
            return 1e5f - b.Health;
        }

        [Test]
        public void EachToolIsGoodForSomething()
        {
            Assert.AreEqual(0f, Lost(Tool.Juice, Pest.Ant, 8f));
            Assert.AreEqual(0f, Lost(Tool.Soda, Pest.Wasp, 8f), "not at fliers");
            Assert.Greater(Lost(Tool.Swatter, Pest.Wasp, 1f, 0, 5), 1.5f * Lost(Tool.Swatter, Pest.Ant, 1f, 0, 5), "made for wasps");
            Assert.Greater(Lost(Tool.Ketchup, Pest.Ant, 8f), 1.3f * Lost(Tool.Ketchup, Pest.Beetle, 5f), "the beetle shrugs it off");
            Assert.Greater(Lost(Tool.Salt, Pest.Snail, 12f), 5f * Lost(Tool.Salt, Pest.Beetle, 12f));
        }

        [Test]
        public void SaltSlowsThemDown()
        {
            float Far(bool salt)
            {
                var g = Quiet(9);
                g.Sides[0].Sugar = 99;
                if (salt) g.Do(0, Order.Build(Tool.Salt, 3, 5));
                var b = g.Hatch(0, Pest.Beetle, 1);
                b.Health = 1e5f;
                Run(g, 7f);
                return b.At.x;
            }
            Assert.Less(Far(true), Far(false) - 0.5f);
        }

        [Test]
        public void TheGlassNeedsSun()
        {
            var t = new Tower { What = Tool.Glass, C = 3, R = 4 };
            bool sun = false, shade = false;
            for (float s = 0f; s < 60f; s++) if (Game.Shaded(0, t, s)) shade = true; else sun = true;
            Assert.IsTrue(sun && shade);
            Assert.Less(Mathf.Abs(Rules.Cloud(57f).x), 31f);
        }

        // ---------------------------------------------------------------- whole games

        [Test]
        public void BotsPlayItToTheEnd([Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            int n = 0;
            var into = new Dictionary<int, int>();
            var g = Play(seed, each: m =>
            {
                if (++n % 15 != 0) return;
                var food = m.Sides.SelectMany(s => s.Food).ToList();
                Assert.AreEqual(Rules.Lunch * 2, food.Select(f => f.Id).Distinct().Count());
                Assert.AreEqual(Rules.Lunch * 2, food.Count);
                foreach (var s in m.Sides)
                    foreach (var b in s.Bugs)
                    {
                        Assert.IsFalse(float.IsNaN(b.At.x + b.At.y));
                        int c = Mathf.FloorToInt(b.At.x), r = Mathf.FloorToInt(b.At.y);
                        if (Rules.Of(b.What).Over || !Rules.Inside(c, r) || !s.Full[Rules.Cell(c, r)]) continue;
                        into[b.Id] = into.TryGetValue(b.Id, out int k) ? k + 1 : 1;
                        Assert.LessOrEqual(into[b.Id], 3, "somebody walks through a wall");
                    }
            });
            Assert.IsTrue(g.Over);
            Assert.LessOrEqual(g.Time, Rules.Seconds + Rules.Extra + 0.1f);
            Assert.Greater(g.Sides[0].Squashed, 30);
        }

        [Test]
        public void AGoodBotBeatsAClumsyOne()
        {
            int won = 0;
            for (int i = 0; i < 10; i++) if (Play(900 + i, 1f, 0.1f).Winner == 0) won++;
            Assert.GreaterOrEqual(won, 9);
        }

        // ---------------------------------------------------------------- online

        [Test]
        public void TheJoinerSeesTheSame()
        {
            var g = new Game(21);
            var far = new Game(0);
            var a = new Brain(g, 0, 0.8f, 1); var b = new Brain(g, 1, 0.8f, 2);
            int told = 0, heard = 0;
            for (int i = 0; i < 30 * 200 && !g.Over; i++)
            {
                g.Step(); a.Think(Rules.Step); b.Think(Rules.Step);
                foreach (var e in g.Events) { g.Log(e); told++; }
                g.Events.Clear();
                if (i % 2 == 1) continue; // one gets lost now and then
                Assert.IsTrue(far.Read(g.Write()));
                heard += far.Events.Count; far.Events.Clear();
                for (int s = 0; s < 2; s++)
                {
                    Side x = g.Sides[s], y = far.Sides[s];
                    Assert.AreEqual(x.Sugar, y.Sugar); Assert.AreEqual(x.Left, y.Left); Assert.AreEqual(x.Income, y.Income);
                    CollectionAssert.AreEqual(x.Full, y.Full); CollectionAssert.AreEqual(x.ToFood, y.ToFood);
                    CollectionAssert.AreEqual(x.Towers.Select(t => (t.Id, t.What, t.Level, t.C, t.R, t.Aim, t.Paid)), y.Towers.Select(t => (t.Id, t.What, t.Level, t.C, t.R, t.Aim, t.Paid)));
                    CollectionAssert.AreEqual(x.Bugs.Select(t => (t.Id, t.What, t.From, t.GoesHome, t.Has.Count)), y.Bugs.Select(t => (t.Id, t.What, t.From, t.GoesHome, t.Has.Count)));
                    CollectionAssert.AreEqual(x.Food.Select(f => (f.Id, f.What, f.At, f.Spot)), y.Food.Select(f => (f.Id, f.What, f.At, f.Spot)));
                    for (int k = 0; k < x.Bugs.Count; k++)
                    {
                        Assert.Less((x.Bugs[k].At - y.Bugs[k].At).magnitude, 0.01f);
                        Assert.Less(Mathf.Abs(x.Bugs[k].Health / x.Bugs[k].Most - y.Bugs[k].Health), 0.01f);
                    }
                }
            }
            Assert.Greater(told, 300);
            Assert.GreaterOrEqual(heard, told - 5);
            Assert.LessOrEqual(heard, told);
        }

        [Test]
        public void TheJoinerGlidesFromOneToTheNext()
        {
            var g = new Game(3); var far = new Game(0); var line = new Stream();
            int taken = 0;
            line.Before = () => taken++;
            Assert.IsFalse(line.Run(far, 0.01f));
            var luck = new Luck(4);
            float last = 0f;
            for (int i = 0; i < 300; i++)
            {
                g.Step(); g.Events.Clear();
                line.Add(g.Write());
                for (int k = 0; k < 2; k++) Assert.IsTrue(line.Run(far, Rules.Step * 0.5f * (0.7f + 0.6f * luck.Next())));
                Assert.GreaterOrEqual(far.Time, last);
                last = far.Time;
                Assert.Less(g.Time - far.Time, 0.2f);
            }
            Assert.Greater(taken, 280);
        }
    }
}
