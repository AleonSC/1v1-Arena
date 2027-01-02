using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Split.Sim;

namespace Split.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class SplitTests
    {
        static readonly Kind[][] trios = (from a in Enumerable.Range(0, 5) from b in Enumerable.Range(a + 1, 4 - a) from c in Enumerable.Range(b + 1, 4 - b) select new[] { (Kind)a, (Kind)b, (Kind)c }).ToArray();
        static Game New(int m) => new Game((uint)(m * 7919 + 5), trios[m % 10], trios[(m * 7 + 3) % 10]);
        static Game With(params Kind[] first) => new Game(5, first, new[] { Kind.Fighter, Kind.Cleric, Kind.Ranger });

        /// <summary>Ends turns until it is this hero's.</summary>
        static Unit Until(Game g, Func<Unit, bool> who)
        {
            for (int i = 0; i < 60; i++) { if (who(g.Now)) return g.Now; g.End(); }
            Assert.Fail("never their turn");
            return null;
        }
        static void Play(Game g, Brain b, Action after)
        {
            int n = 0;
            while (!g.Over)
            {
                Assert.Less(n++, 4000, "a match that never ends");
                var u = g.Now;
                bool did = b.Think(g);
                after?.Invoke();
                if (!did && !g.Over && g.Now == u) g.End();
            }
        }

        [Test]
        public void EveryRoomIsDrawnInFull()
        {
            Assert.AreEqual(4, Room.All.Length);
            foreach (var r in Room.All)
            {
                Assert.AreEqual(Rules.H, r.Ground.Length, r.Name); Assert.AreEqual(Rules.H, r.Things.Length, r.Name);
                foreach (var row in r.Ground.Concat(r.Things)) Assert.AreEqual(Rules.W / 2, row.Length, r.Name + ": " + row);
                Assert.AreEqual(3, r.Things.Sum(t => t.Count(c => c >= '1' && c <= '3')), r.Name + " has three places for a party");
                foreach (char c in string.Concat(r.Ground)) Assert.Contains(c, ".# ~^/PSF".ToCharArray());
                foreach (char c in string.Concat(r.Things)) Assert.Contains(c, ".123cvghCMbGKA".ToCharArray());
            }
        }

        [Test]
        public void EverythingThatCanBeDoneIsSomething()
        {
            foreach (Kind k in Enum.GetValues(typeof(Kind)))
            {
                var b = Breed.Of(k);
                Assert.AreEqual((int)k < Rules.Heroes, b.Hero, b.Name);
                if (b.Hero) Assert.AreEqual(3, b.Kit.Length); else Assert.Greater(b.Purse, 0, b.Name);
                foreach (var a in b.Kit) Assert.IsNotEmpty(Deed.Of(a).Name, a.ToString());
                if (!b.Hero) Assert.AreNotEqual("Something shiny", Names.Of(Names.Purse(k)));
                if (!b.Hero && b.Brawn < 30) foreach (var n in new[] { Names.Purse(k), Names.Edge(k) }) Assert.AreNotEqual("Something shiny", Names.Of(n));
            }
            foreach (var a in Deed.Extra) Assert.IsNotEmpty(Deed.Of(a).Text);
        }

        /// <summary>Bots play whole matches. Nobody may end up where nobody can be, and no gold may come from nowhere.</summary>
        [Test]
        public void AMatchBetweenBots([Range(0, 23)] int m)
        {
            var g = New(m);
            int value = 0, room = -1;
            Play(g, new Brain(), () =>
            {
                if (g.Over) return;
                foreach (var t in g.Units)
                {
                    Assert.That(t.Hp, Is.InRange(0, t.Max));
                    Assert.AreEqual(t.Bag.Sum(b => b.Value), t.Carry, t.Name);
                    Assert.GreaterOrEqual(t.Left, -0.01);
                    if (!t.Up) continue;
                    Assert.IsFalse(g.Solid(t.X, t.Y), t.Name + " is in a wall");
                    Assert.IsFalse(g.Hole(t.X, t.Y), t.Name + " floats");
                    foreach (var o in g.Units) if (o.Up && o.Side != t.Side) Assert.Greater(Spot.Far(o.At, t.At), 0.35, t.Name + " is inside " + o.Name);
                }
                foreach (var l in g.Loot) Assert.IsFalse(g.Solid(l.X, l.Y) || g.Hole(l.X, l.Y), "loot that nobody can reach");
                int now = g.Loot.Sum(l => l.Value) + g.Units.Sum(u => u.Carry) + g.Chests.Where(c => !c.Open && !c.Gone).Sum(c => c.Value) + g.Units.Where(u => !u.Hero && u.Up).Sum(u => u.Is.Purse);
                if (room != g.N) { room = g.N; value = int.MaxValue; }
                if (g.Chests.Exists(c => c.Mimic && !c.Gone)) return; // it is worth one thing as a chest and another as what it is
                Assert.LessOrEqual(now, value, "gold from nowhere");
                value = now;
            });
            Assert.AreEqual(Room.All.Length, g.Log.Count(e => e.What == Ev.Leave));
            for (int s = 0; s < 2; s++) Assert.AreEqual(g.Bank[s], g.Out[s].Sum(i => i.Value));
            Assert.Greater(g.Bank[0] + g.Bank[1], 300);
            Assert.AreEqual(Ev.Done, g.Log[g.Log.Count - 1].What);
        }

        [Test]
        public void BothSidesAreTheSame()
        {
            foreach (int m in new[] { 1, 2, 3 })
            {
                var g = New(m);
                foreach (var c in g.Chests) Assert.IsTrue(g.Chests.Exists(o => Math.Abs(o.X + c.X - Rules.W) < 0.01 && Math.Abs(o.Y - c.Y) < 0.01 && o.Value == c.Value));
                for (int i = 0; i < 3; i++) Assert.AreEqual(Rules.W, g.Heroes[i].X + g.Heroes[i + 3].X, 0.01);
                Assert.AreEqual(1, Math.Abs(g.Order.Select(g.Find).Where(u => u.Hero).Select((u, i) => u.Side == i % 2 ? 1 : 0).Sum() - 3) / 3, "they take turns");
            }
        }

        [Test]
        public void APairOfMimicsAndNoMore()
        {
            for (int m = 0; m < 6; m++)
            {
                var g = New(m);
                while (g.N < 2) g.End();
                var bad = g.Chests.FindAll(c => c.Mimic);
                Assert.AreEqual(2, bad.Count);
                Assert.AreEqual(bad[0].Y, bad[1].Y);
                Assert.AreEqual(6, g.Chests.Count);
            }
        }

        [Test]
        public void HeightAndCompanyChangeTheOdds()
        {
            var g = With(Kind.Ranger, Kind.Rogue, Kind.Fighter);
            var fenn = g.Heroes.Find(h => h.Side == 0 && h.Kind == Kind.Ranger); var foe = g.Heroes.Find(h => h.Side == 1);
            foe.At = new Spot(12, 7.5);
            var flat = g.Odds(fenn, Act.Bow, foe, new Spot(1, 1.5));
            var high = g.Odds(fenn, Act.Bow, foe, new Spot(5.5, 2.5));
            Assert.AreEqual(flat.Percent + 10, high.Percent);
            var near = g.Odds(fenn, Act.Bow, foe, new Spot(12, 6.5));
            Assert.Less(near.Percent, flat.Percent);
            foe.Prone = true;
            Assert.Greater(g.Odds(fenn, Act.Bow, foe, new Spot(1, 1.5)).Percent, flat.Percent);
            Assert.Greater(g.Lock(g.Heroes.Find(h => h.Kind == Kind.Rogue)).Percent, 90);
        }

        [Test]
        public void WalkingOverItIsEnough()
        {
            var g = With(Kind.Rogue, Kind.Fighter, Kind.Wizard);
            var u = Until(g, t => t.Hero);
            var l = new Loot { Id = 999, At = new Spot(u.X, u.Y + 2), Is = new Item { Value = 7 } };
            g.Loot.Clear(); g.Loot.Add(l);
            var way = g.Walk(g.Field(u), l.X, l.Y);
            Assert.IsNotNull(way); Assert.IsFalse(way.Far);
            double left = u.Left;
            Assert.IsTrue(g.Go(way.Spots));
            Assert.AreEqual(7, u.Carry);
            Assert.AreEqual(left - way.Cost, u.Left, 0.01);
        }

        [Test]
        public void ARoomWithNothingLeftIsOver()
        {
            var g = With(Kind.Rogue, Kind.Fighter, Kind.Wizard);
            var u = Until(g, t => t.Hero);
            g.Loot.Clear(); g.Barrels.Clear();
            foreach (var c in g.Chests) c.Open = true;
            foreach (var t in g.Units) if (!t.Hero) t.Hp = 0;
            g.Loot.Add(new Loot { Id = 999, At = new Spot(u.X, u.Y + 1), Is = new Item { Value = 7 } });
            int side = u.Side;
            g.Go(g.Walk(g.Field(u), u.X, u.Y + 1).Spots);
            Assert.AreEqual(1, g.N, "on to the next one");
            Assert.AreEqual(7, g.Bank[side]);
        }

        [Test]
        public void ShovedDownAHoleAndOffALedge()
        {
            var g = With(Kind.Fighter, Kind.Rogue, Kind.Wizard);
            while (g.N < 1) g.End();
            var hilda = g.Heroes[0]; var rival = g.Heroes[3];
            hilda.At = new Spot(5.5, 2.5); rival.At = new Spot(6.5, 2.5);
            Assert.IsTrue(g.Slides(hilda, hilda.At, rival).Pit);
            hilda.At = new Spot(2, 3.5); rival.At = new Spot(3.3, 3.5);
            var s = g.Slides(g.Heroes[1], hilda.At, rival); // she alone would send them on into the hole
            Assert.IsTrue(s.Ledge); Assert.IsFalse(s.Pit);
        }

        [Test]
        public void TheDragonSleepsUntilItHearsTooMuch()
        {
            int woke = 0;
            for (int m = 0; m < 8; m++)
            {
                var g = New(m);
                while (g.N < 3) g.End();
                Assert.IsTrue(g.Units.Exists(u => u.Kind == Kind.Dragon && u.Asleep));
                Assert.IsFalse(g.Order.Contains(g.Units.Find(u => u.Kind == Kind.Dragon).Id));
                Play(g, new Brain(), null);
                if (g.Log.Exists(e => e.What == Ev.Wake)) woke++;
            }
            Assert.Greater(woke, 4);
        }

        [Test]
        public void OnlyWhoseTurnItIsCanDoAnything()
        {
            var m = new Match(3, false);
            Assert.IsFalse(m.Do(0, new Order { What = Verb.Pick, To = 0b11111, Act = Act.Help }), "five are too many");
            Assert.IsTrue(m.Do(0, new Order { What = Verb.Pick, To = 0b00111 }));
            Assert.IsFalse(m.Ready[0]);
            Assert.IsTrue(m.Do(0, new Order { What = Verb.Pick, To = 0b00111, Act = Act.Help }));
            Assert.IsFalse(m.Do(0, new Order { What = Verb.Pick, To = 0b01110 }), "that was it");
            m.Step(0.1f, true, true);
            Assert.AreEqual(Phase.Pick, m.Phase);
            m.Fill(1);
            Assert.AreEqual(3, Match.Count(m.Picks[1]));
            m.Step(0.1f, true, true);
            Assert.AreEqual(Phase.Play, m.Phase);
            var g = m.Game;
            Until(g, u => u.Hero);
            int side = g.Now.Side, turn = g.Turns;
            Assert.IsFalse(m.Do(1 - side, new Order { What = Verb.End, Turn = turn }));
            Assert.IsFalse(m.Do(side, new Order { What = Verb.End, Turn = turn - 1 }), "too late");
            Assert.IsFalse(m.Do(side, new Order { What = Verb.Use, Act = Act.Maw, To = 1, Turn = turn }));
            Assert.IsTrue(m.Do(side, new Order { What = Verb.Go, At = new Spot(g.Now.X, g.Now.Y + 30), Turn = turn }) || g.Turns == turn);
            Assert.IsTrue(m.Do(side, new Order { What = Verb.End, Turn = g.Turns }));
            Assert.AreNotEqual(turn, g.Turns);
        }

        [Test]
        public void NobodyIsWaitedForForEver()
        {
            var m = new Match(3, true);
            float t = 0f;
            for (; m.Phase != Phase.Over && t < 9000f; t += 0.5f) m.Step(0.5f, true, true);
            Assert.AreEqual(Phase.Over, m.Phase);
        }

        [Test]
        public void AClickWalksThereAndThenHits()
        {
            for (int seed = 1; seed < 40; seed++)
            {
                var m = new Match(seed, false);
                m.Fill(0); m.Fill(1); m.Step(0f, true, true);
                var g = m.Game;
                var u = Until(g, t => t.Hero);
                var f = g.Field(u);
                var d = Deed.Of(u.Kit[0]);
                var foe = g.Units.Find(t => t.Side != u.Side && t.Up && g.Stand(f, d, t) is Way w && !w.Far && w.Cost > 1);
                if (foe == null) continue;
                int was = g.Log.Count;
                Assert.IsTrue(m.Do(u.Side, new Order { What = Verb.Use, Act = u.Kit[0], To = foe.Id, Turn = g.Turns }));
                var news = g.Log.Skip(was).ToList();
                Assert.AreEqual(Ev.Walk, news[0].What);
                Assert.IsTrue(news.Exists(e => e.What == Ev.Strike && e.Id == u.Id) || !u.Up || news.Exists(e => e.What == Ev.Turn));
                return;
            }
            Assert.Fail("nobody was ever near enough");
        }

        // ---------------------------------------------------------------- online

        static string Say(Event e) => $"{e.What} {e.Id} {e.To} {e.A} {e.B} {e.C} {e.D} {e.E} {e.F} {(e.More == null ? "" : string.Join(",", e.More))}";

        /// <summary>lost: every so many snapshots, one gets through.</summary>
        [Test]
        public void TheJoinerSeesTheSame([Values(1, 7)] int lost)
        {
            var host = new Match(11, false);
            host.Fill(0); host.Fill(1);
            var brain = new Brain();
            var teller = new Teller(); var listener = new Listener(); var mine = new Match();
            double now = 0;
            int n = 0;
            for (; host.Phase != Phase.Over || n % lost != 0; n++, now += 1 / 30.0)
            {
                host.Step(1 / 30f, true, false);
                // about as fast as somebody can watch
                if (n % 20 == 0 && host.Phase == Phase.Play) { var u = host.Game.Now; if (!brain.Think(host.Game) && !host.Game.Over && host.Game.Now == u) host.Game.End(); }
                var d = (float[])teller.Write(host, now).Clone();
                if (n % lost != 0) continue;
                listener.Read(d, mine);
                if (host.Game == null) continue;
                Assert.AreEqual(host.Game.N, mine.Game.N); Assert.AreEqual(host.Game.Turns, mine.Game.Turns);
                Assert.AreEqual(host.Game.Now?.Id, mine.Game.Now?.Id);
            }
            listener.Read(teller.Write(host, now), mine);
            Assert.AreEqual(0, mine.Gaps);
            CollectionAssert.AreEqual(host.Game.Log.Select(Say).ToList(), mine.Game.Log.Select(Say).ToList());
            CollectionAssert.AreEqual(host.Game.Bank, mine.Game.Bank);
            for (int s = 0; s < 2; s++) Assert.AreEqual(host.Game.Out[s].Sum(i => i.Value), mine.Game.Out[s].Sum(i => i.Value));
        }

        [Test]
        public void TheJoinerKnowsHowFarTheyGet()
        {
            var host = new Match(4, false);
            host.Fill(0); host.Fill(1); host.Step(0f, true, true);
            var g = host.Game; var brain = new Brain();
            var mine = new Match(); var listener = new Listener(); var teller = new Teller();
            double now = 0;
            for (int i = 0; i < 120 && !g.Over; i++, now += 0.4)
            {
                var u = g.Now;
                if (!brain.Think(g) && g.Now == u) g.End();
                if (g.Over) break;
                listener.Read(teller.Write(host, now), mine);
                Unit a = g.Now, b = mine.Game.Now;
                Field fa = g.Field(a), fb = mine.Game.Field(b);
                CollectionAssert.AreEqual(fa.Grid, fb.Grid);
                for (int k = 0; k < fa.Cost.Length; k += 7) Assert.AreEqual(fa.Cost[k], fb.Cost[k], 0.01f);
                foreach (var t in a.Hero ? g.Targets(a, a.Kit[0]) : new List<Thing>()) Assert.AreEqual(g.Odds(a, a.Kit[0], t).Percent, mine.Game.Odds(b, a.Kit[0], mine.Game.Any(t.Id)).Percent);
                foreach (var k in a.Kit) { Assert.AreEqual(g.Can(a, k), mine.Game.Can(b, k)); Assert.AreEqual(g.Uses(a, k), mine.Game.Uses(b, k)); }
            }
        }

        [Test]
        public void WhoComesLateStartsFromWhatIsThere()
        {
            var host = new Match(4, false);
            host.Fill(0); host.Fill(1); host.Step(0f, true, true);
            var teller = new Teller();
            teller.Write(host, 0);
            for (int i = 0; i < 9; i++) host.Game.End();
            teller.Write(host, 1);
            var mine = new Match();
            new Listener().Read(teller.Write(host, 9), mine);
            Assert.AreEqual(1, mine.Gaps); Assert.AreEqual(0, mine.Game.Log.Count);
            Assert.AreEqual(host.Game.Turns, mine.Game.Turns); Assert.AreEqual(host.Game.Units.Count, mine.Game.Units.Count);
        }

        /// <summary>Against the bot too, and not before everybody has seen how it ended.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void TheListAtTheEndGoesAway(bool timed)
        {
            var m = new Match(3, timed);
            m.Fill(0); m.Fill(1);
            m.Step(0.1f, true, true);
            while (!m.Game.Over) m.Game.End();
            m.Step(0.1f, true, true);
            Assert.AreEqual(Phase.Over, m.Phase); Assert.AreEqual(Rules.Sheet, m.Clock);
            m.Step(30f, false, true);
            Assert.AreEqual(Rules.Sheet, m.Clock);
            m.Step(Rules.Sheet + 1f, true, true);
            Assert.Less(m.Clock, 0f);
        }

        [Test]
        public void ABotOnEasySlips()
        {
            int well = 0, badly = 0;
            for (int m = 0; m < 24; m++)
            {
                var g = New(m / 2); // each of them once for either side
                Brain good = new Brain(), bad = new Brain(1, m);
                int mine = m % 2;
                while (!g.Over)
                {
                    var u = g.Now;
                    if (!(u.Side == mine ? bad : good).Think(g) && !g.Over && g.Now == u) g.End();
                }
                well += g.Bank[1 - mine]; badly += g.Bank[mine];
            }
            Assert.Greater(well, badly);
        }
    }
}
