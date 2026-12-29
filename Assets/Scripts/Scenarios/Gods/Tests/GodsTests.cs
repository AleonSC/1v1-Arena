using System.Collections.Generic;
using System.Linq;
using Gods.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Gods.Tests
{
    public class GodsTests
    {
        static readonly Gesture Nothing = default;

        /// <summary>Looks at something without doing anything, or with these buttons held.</summary>
        static Gesture At(int who, Vector3 at, int buttons = 0, Vector2 spin = default)
        {
            Table.Look(who, at, out float yaw, out float pitch);
            return Gesture.From(spin, yaw, pitch, buttons);
        }

        /// <summary>The lot that this god sees best, of those that will do.</summary>
        static int Seen(Creation c, int who, int planet, System.Func<int, bool> will = null)
        {
            Vector3 to = (Table.Eye(who) - Table.Planet(planet)).normalized;
            return Enumerable.Range(0, Globe.Lots).Where(i => will == null || will(i)).OrderByDescending(i => Vector3.Dot(c.Way(planet, i), to)).First();
        }

        static int Count(Creation c, Ev kind) => c.Events.Count(e => e.Kind == kind);

        static void Settle(Creation c, int planet, float folk = 3f, float work = 0f)
        {
            for (int i = 0; i < Globe.Lots; i++) c.G[planet].Lots[i] = new Lot { Folk = folk };
            c.G[planet].Work = work;
        }

        // ---------------------------------------------------------------- the planet

        [Test]
        public void ThePlanetIsAFootball()
        {
            for (int i = 0; i < Globe.All; i++)
            {
                Assert.AreEqual(1f, Globe.At[i].magnitude, 1e-4f);
                Assert.AreEqual(i < Globe.Lots ? 6 : 5, Globe.Corners[i].Length);
                Assert.AreEqual(i < Globe.Lots ? 3 : 5, Globe.Near[i].Length);
                Assert.AreEqual(i, Globe.Find(Globe.At[i]));
                // Clockwise from outside, as Unity wants it
                var c = Globe.Corners[i];
                for (int k = 0; k < c.Length; k++) Assert.Greater(Vector3.Dot(Vector3.Cross(c[k] - Globe.At[i], c[(k + 1) % c.Length] - Globe.At[i]), Globe.At[i]), 0f);
            }
            for (int i = 0; i < Globe.Lots; i++) foreach (int n in Globe.Near[i]) Assert.Contains(i, Globe.Near[n]);
        }

        [Test]
        public void EveryLotCanBeReachedOnFoot()
        {
            var been = new HashSet<int> { 0 };
            var next = new Queue<int>(been);
            while (next.Count > 0) foreach (int n in Globe.Near[next.Dequeue()]) if (been.Add(n)) next.Enqueue(n);
            Assert.AreEqual(Globe.Lots, been.Count);
        }

        [Test]
        public void LookingAtSomethingIsTheOtherWayRoundOfFacing([Values(0, 1)] int who)
        {
            foreach (var at in new[] { Table.Planet(0), Table.Planet(1), Table.Eye(1 - who), Table.Planet(who) + Vector3.right * 0.1f })
            {
                Table.Look(who, at, out float yaw, out float pitch);
                Assert.Less(Vector3.Angle(Table.Facing(who, yaw, pitch) * Vector3.forward, at - Table.Eye(who)), 0.05f);
            }
        }

        [Test]
        public void BothGodsSeeTheSame([Values(3, 8, 21)] int seed)
        {
            var c = new Creation(seed);
            int home = Enumerable.Range(0, Globe.Lots).First(i => c.G[0].Lots[i].Folk > 0f);
            Assert.Greater(c.G[1].Lots[home].Folk, 0f);
            for (int p = 0; p < 2; p++)
            {
                c.Step(At(0, c.Place(0, home)), At(1, c.Place(1, home)));
                Assert.AreEqual(p, c.G[p].On.Planet);
                Assert.AreEqual(home, c.G[p].On.Lot);
            }
        }

        [Test]
        public void YourOwnPlanetIsInFrontOfTheirs()
        {
            var c = new Creation(4);
            for (int p = 0; p < 2; p++)
            {
                Table.Look(p, Table.Planet(1 - p), out float yaw, out float pitch);
                Assert.AreEqual(1 - p, c.Sight(p, yaw, pitch).Planet);
                Table.Look(p, Table.Planet(p), out yaw, out pitch);
                Assert.AreEqual(p, c.Sight(p, yaw, pitch).Planet);
            }
            Assert.AreEqual(-1, c.Sight(0, 0f, 20f).Planet);
        }

        [Test]
        public void SpinningMovesWhatYouSeeTheWayYouPush([Values(0, 1)] int who)
        {
            foreach (var push in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
            {
                var c = new Creation(5);
                Vector3 to = (Table.Eye(who) - Table.Planet(who)).normalized, point = Quaternion.Inverse(c.G[who].Turn) * to;
                var hold = Gesture.From(push, 0f, -30f, 0);
                for (int i = 0; i < 20; i++) c.Step(who == 0 ? hold : Nothing, who == 1 ? hold : Nothing);
                Vector3 moved = c.G[who].Turn * point - to;
                Vector2 seen = new Vector2(Vector3.Dot(moved, Table.Right(who)), Vector3.Dot(moved, Vector3.up));
                Assert.Greater(Vector2.Dot(seen, push), 0.12f);
            }
        }

        // ---------------------------------------------------------------- the weather and the people

        [Test]
        public void SunDriesAndRainWets([Values(0, 1)] int who)
        {
            foreach (bool sun in new[] { true, false })
            {
                var c = new Creation(6);
                int lot = Seen(c, who, who);
                c.G[who].Lots[lot].Wet = sun ? 0.8f : -0.8f;
                for (int i = 0; i < 45; i++) { var g = At(who, c.Place(who, lot), sun ? 1 : 2); c.Step(who == 0 ? g : Nothing, who == 1 ? g : Nothing); }
                Assert.IsTrue(c.G[who].Lots[lot].Green, "after three quarters of a second it's green");
                Assert.AreEqual(sun ? Act.Sun : Act.Rain, c.G[who].Act);
            }
        }

        [Test]
        public void SunMeltsIce()
        {
            var c = new Creation(6);
            int lot = Seen(c, 0, 0);
            c.G[0].Lots[lot].Ice = 1f;
            for (int i = 0; i < 80; i++) c.Step(At(0, c.Place(0, lot), 1), Nothing);
            Assert.IsFalse(c.G[0].Lots[lot].Frozen);
            Assert.AreEqual(1, Count(c, Ev.Shards));
        }

        [Test]
        public void LeftAloneItAllGoesWrong()
        {
            var c = new Creation(7);
            float most = 0f;
            for (int i = 0; i < 90 * 60; i++) { c.Step(Nothing, Nothing); most = Mathf.Max(most, c.G[0].Folk); }
            Assert.Greater(most, 3f, "they grow at first");
            Assert.Less(c.G[0].Lots.Count(l => l.Green), 4, "but the weather sees to that");
            Assert.Less(c.G[0].Work, 25f);
        }

        [Test]
        public void SomebodyAlwaysClimbsOutOfTheSea()
        {
            var c = new Creation(7);
            for (int i = 0; i < Globe.Lots; i++) c.G[1].Lots[i].Folk = 0f;
            for (int i = 0; i < 5 * 60; i++) c.Step(Nothing, Nothing);
            Assert.Greater(c.G[1].Folk, 0.5f);
            Assert.AreEqual(1, Count(c, Ev.Again));
        }

        [Test]
        public void PeopleSpreadOnlyToGreenLots()
        {
            var c = new Creation(8);
            var b = new Brain(0.6f, 3);
            for (int i = 0; i < 60 * 60; i++)
            {
                c.Step(b.Think(c, 0), Nothing);
                foreach (var e in c.Events) if (e.Kind == Ev.Settle) Assert.Less(Mathf.Abs(c.G[e.Who].Lots[e.N].Wet), Rules.Green + 0.05f);
                c.Events.Clear();
            }
            Assert.Greater(c.G[0].Lots.Count(l => l.Folk > 0f), 5);
        }

        // ---------------------------------------------------------------- meteors

        static Creation Thrown(int from, out int lot)
        {
            var c = new Creation(9);
            Settle(c, 1 - from);
            c.G[from].Faith = 50f;
            int to = lot = Seen(c, from, 1 - from);
            var look = At(from, c.Place(1 - from, to));
            c.Step(from == 0 ? look : Nothing, from == 1 ? look : Nothing);
            look = At(from, c.Place(1 - from, to), 1);
            c.Step(from == 0 ? look : Nothing, from == 1 ? look : Nothing);
            Assert.AreEqual(1, Count(c, Ev.Throw));
            Assert.AreEqual(50f - Rules.MeteorCosts, c.G[from].Faith, 0.2f);
            return c;
        }

        [Test]
        public void AMeteorComesDownWhereItWasAimed([Values(0, 1)] int from)
        {
            var c = Thrown(from, out int lot);
            Vector3 end = c.R[0].End;
            for (int i = 0; i < 200 && Count(c, Ev.Hit) == 0; i++) c.Step(Nothing, Nothing);
            var hit = c.Events.Single(e => e.Kind == Ev.Hit);
            Assert.AreEqual(from, hit.Who);
            Assert.Less((hit.At - end).magnitude, 1e-3f);
            Assert.AreEqual(lot, hit.N, "it only turned a little meanwhile");
            Assert.Less(c.G[1 - from].Lots[lot].Folk, 0.7f);
            Assert.Greater(c.G[1 - from].Lots[lot].Scar, 0.9f);
        }

        [Test]
        public void SpinningAwaySavesALot()
        {
            var c = Thrown(0, out int lot);
            for (int i = 0; i < 200 && c.R[0].Age >= 0f; i++) c.Step(Nothing, Gesture.From(Vector2.right, 0f, -20f, 0));
            var hit = c.Events.Single(e => e.Kind == Ev.Hit || e.Kind == Ev.Splash);
            Assert.AreNotEqual(lot, hit.N);
        }

        [Test]
        public void AMeteorCanBeCaughtAndThrownBackFasterForNothing()
        {
            var c = Thrown(0, out _);
            float first = c.R[0].Flight;
            for (int i = 0; i < 90; i++) c.Step(Nothing, At(1, c.R[0].At));
            c.Step(Nothing, At(1, c.R[0].At, 1));
            Assert.AreEqual(1, Count(c, Ev.Caught));
            Assert.AreEqual(1, c.G[1].Ember);
            Assert.AreEqual(0f, c.MeteorCost(1));
            float faith = c.G[1].Faith;
            int lot = Seen(c, 1, 0);
            for (int i = 0; i < 40; i++) c.Step(Nothing, At(1, c.Place(0, lot)));
            c.Step(Nothing, At(1, c.Place(0, lot), 1));
            Assert.AreEqual(2, Count(c, Ev.Throw));
            Assert.GreaterOrEqual(c.G[1].Faith, faith);
            Assert.Less(c.R.Single(r => !r.Free).Flight, first);
            Assert.AreEqual(0, c.G[1].Ember);
        }

        [Test]
        public void NobodyCatchesTheirOwn()
        {
            var c = Thrown(0, out _);
            for (int i = 0; i < 100; i++) c.Step(At(0, c.R[0].At, i % 2), Nothing);
            Assert.AreEqual(0, Count(c, Ev.Caught));
        }

        [Test]
        public void WithoutFaithNothingHappens()
        {
            var c = new Creation(9);
            Settle(c, 1);
            int lot = Seen(c, 0, 1);
            for (int button = 1; button <= 4; button *= 2)
            {
                c.G[0].Faith = 2f;
                for (int i = 0; i < 90; i++) c.Step(At(0, c.Place(1, lot), i > 20 ? button : 0), Nothing);
                Assert.AreEqual(1, Count(c, Ev.Deny));
                c.Events.Clear();
            }
            Assert.IsTrue(c.R.All(r => r.Free));
            Assert.IsFalse(c.G[1].Lots.Any(l => l.Frozen || l.Silly));
        }

        // ---------------------------------------------------------------- the other miracles

        [Test]
        public void IceStopsEverythingRoundThere()
        {
            var c = new Creation(10);
            Settle(c, 1);
            c.G[0].Faith = 60f;
            int lot = Seen(c, 0, 1);
            for (int i = 0; i < 75; i++) c.Step(At(0, c.Place(1, lot), i > 2 ? 2 : 0), Nothing);
            Assert.AreEqual(1, Count(c, Ev.Ice));
            Assert.IsTrue(c.G[1].Lots[lot].Frozen);
            foreach (int n in Globe.Near[lot]) Assert.IsTrue(c.G[1].Lots[n].Frozen);
            Assert.AreEqual(0f, c.G[1].Lots[lot].Busy);
        }

        [Test]
        public void ABadIdeaSpreadsAndAGoodOneEndsIt()
        {
            var c = new Creation(11);
            Settle(c, 1);
            c.G[0].Faith = 60f;
            int lot = Seen(c, 0, 1);
            for (int i = 0; i < 90; i++) c.Step(At(0, c.Place(1, lot), i > 2 ? 4 : 0), Nothing);
            Assert.AreEqual(1, Count(c, Ev.Bad));
            for (int i = 0; i < 8 * 60; i++) { c.Step(Nothing, Nothing); foreach (var l in c.G[1].Lots) Assert.Less(l.Which, Words.Ideas.Length); }
            Assert.Greater(Count(c, Ev.Spread), 0);
            int silly = Seen(c, 1, 1, i => c.G[1].Lots[i].Silly);
            c.G[1].Faith = 60f;
            // It may be round the back: a good idea works on whatever is seen, so turn it to the front
            c.G[1].Turn = God.Unit(Creation.Between(c.Way(1, silly), (Table.Eye(1) - Table.Planet(1)).normalized) * c.G[1].Turn);
            for (int i = 0; i < 90; i++) c.Step(Nothing, At(1, c.Place(1, silly), i > 2 ? 4 : 0));
            Assert.AreEqual(1, Count(c, Ev.Good));
            Assert.IsFalse(c.G[1].Lots[silly].Silly);
            Assert.Less(c.G[1].Lots[silly].Idea, 0f, "and they won't fall for another one yet");
        }

        [Test]
        public void SlowMiraclesNeedAClickOfTheirOwn()
        {
            var c = new Creation(12);
            Settle(c, 1);
            c.G[0].Faith = 100f;
            int own = Seen(c, 0, 0), theirs = Seen(c, 0, 1);
            for (int i = 0; i < 30; i++) c.Step(At(0, c.Place(0, own), 2), Nothing);
            for (int i = 0; i < 120; i++) c.Step(At(0, c.Place(1, theirs), 2), Nothing); // still raining, as far as they know
            Assert.AreEqual(0, Count(c, Ev.Ice));
        }

        // ---------------------------------------------------------------- the rocket

        static Creation Ready(int who)
        {
            var c = new Creation(13);
            Settle(c, who, 4f, 99.9f);
            for (int i = 0; i < 240 && c.G[who].Count <= 0f; i++) c.Step(Nothing, Nothing);
            Assert.AreEqual(3, c.G[who].Age);
            Assert.GreaterOrEqual(c.G[who].Pad, 0);
            Assert.AreEqual(1, Count(c, Ev.Ready));
            return c;
        }

        [Test]
        public void WhoeverLeavesFirstWins([Values(0, 1)] int who)
        {
            var c = Ready(who);
            for (int i = 0; i < 60 * 9; i++) c.Step(Nothing, Nothing);
            Assert.IsTrue(c.Over);
            Assert.IsTrue(c.Launched);
            Assert.AreEqual(who, c.Winner);
            Assert.AreEqual(1, Count(c, Ev.Launch));
            for (int i = 0; i < 60 * 9; i++) c.Step(Nothing, Nothing);
            Assert.IsTrue(c.Done);
        }

        [Test]
        public void TheOtherGodCanSeeTheRocketAndHitIt([Values(0, 1)] int who)
        {
            var c = Ready(who);
            c.G[1 - who].Faith = 50f;
            for (int i = 0; i < 150; i++) c.Step(Nothing, Nothing);
            int pad = c.G[who].Pad;
            var look = At(1 - who, c.Place(who, pad));
            c.Step(who == 1 ? look : Nothing, who == 0 ? look : Nothing);
            Assert.AreEqual(pad, c.G[1 - who].On.Lot);
            look.Use = true;
            c.Step(who == 1 ? look : Nothing, who == 0 ? look : Nothing);
            for (int i = 0; i < 200; i++) c.Step(Nothing, Nothing);
            Assert.AreEqual(1, Count(c, Ev.Abort));
            Assert.AreEqual(0f, c.G[who].Count);
            Assert.Less(c.G[who].Work, 99f);
            Assert.IsFalse(c.Over);
        }

        [Test]
        public void IceHoldsTheCountdown()
        {
            var c = Ready(0);
            c.G[0].Lots[c.G[0].Pad].Ice = 1f;
            float left = c.G[0].Count;
            for (int i = 0; i < 120; i++) c.Step(Nothing, Nothing);
            Assert.AreEqual(left, c.G[0].Count, 0.03f);
        }

        [Test]
        public void WhenTimeIsUpWhoeverGotFurtherWins()
        {
            var c = new Creation(14);
            for (int i = 0; i < Mathf.RoundToInt(Rules.Seconds * 60f); i++)
            {
                c.G[1].Work = 50f; c.G[0].Work = 20f;
                c.Step(Nothing, Nothing);
                c.Events.RemoveAll(e => e.Kind != Ev.TimeUp);
            }
            Assert.IsTrue(c.Over);
            Assert.IsFalse(c.Launched);
            Assert.AreEqual(1, c.Winner);
            Assert.AreEqual(1, Count(c, Ev.TimeUp));
        }

        // ---------------------------------------------------------------- two machines

        [Test]
        public void TheSameInputGivesTheSameGame([Values(1, 2, 3)] int seed)
        {
            var a = new Creation(seed);
            var b = new Creation(seed);
            var p = new Brain(0.7f, 1); var q = new Brain(0.4f, 2);
            Foresight.Tape x = new Foresight.Tape(), y = new Foresight.Tape();
            for (int i = 0; i < 60 * 60; i++)
            {
                Gesture s = p.Think(a, 0), t = q.Think(a, 1);
                a.Step(s, t);
                if (i % 40 == 0) { a.Sync(x.Start(true)); b.Sync(x.Start(false)); } // from here on b goes by what it was told
                else b.Step(s, t);
                if (i % 40 != 39) continue;
                a.Sync(x.Start(true)); b.Sync(y.Start(true));
                Assert.AreEqual(x.At, y.At);
                for (int k = 0; k < x.At; k++) Assert.AreEqual(x.Data[k], y.Data[k], "number " + k + " at step " + i);
            }
        }

        /// <summary>Numbers that make no sense don't make it fall over. Most of what can be wrong with a word, Foresight sees to.</summary>
        [Test]
        public void NonsenseDoesNoHarm()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var luck = new System.Random(seed);
                var tape = new Foresight.Tape();
                float much = seed % 2 == 0 ? 400f : 3e7f;
                for (int i = 0; i < tape.Data.Length; i++) tape.Data[i] = (float)(luck.NextDouble() - 0.5) * much;
                var it = new Creation(2) { Led = seed % 4 - 1 };
                it.Sync(tape.Start(false));
                for (int i = 0; i < 60; i++) it.Step(Gesture.From(Vector2.one, 20f, -20f, i), Nothing); // whatever comes of it, it goes on
            }
        }

        /// <summary>A meteor on its way to the other god: maybe they catch it. And a rocket: maybe it's hit in the last moment.</summary>
        [Test]
        public void WhatBecomesOfTheOtherOneOnlyTheHostSays([Values(0, 1)] int me)
        {
            void Go(Creation c, int steps, Gesture mine = default) { for (int i = 0; i < steps; i++) c.Step(me == 0 ? mine : Nothing, me == 1 ? mine : Nothing); }
            var c = new Creation(4) { Led = me };
            c.G[me].Faith = c.G[1 - me].Faith = 50f;
            Gesture over = At(me, Table.Planet(1 - me)), back = At(1 - me, Table.Planet(me));
            Go(c, 1, over); over.Use = true; back.Use = true;
            c.Step(me == 0 ? over : back, me == 1 ? over : back);
            Assert.AreEqual(2, Count(c, Ev.Throw));
            Go(c, 60 * 4);
            Assert.AreEqual(1, Count(c, Ev.Hit) + Count(c, Ev.Splash));
            Assert.AreEqual(1 - me, c.Events.First(e => e.Kind == Ev.Hit || e.Kind == Ev.Splash).Who, "what comes down on their own planet they see at once");
            Assert.AreEqual(1, c.R.Count(r => !r.Free && r.From == me), "the other one is still up there");

            // The other one holds a miracle to the end
            back = At(1 - me, Table.Planet(me), 2);
            c.G[1 - me].Faith = 50f;
            for (int i = 0; i < 200; i++) c.Step(me == 0 ? Nothing : back, me == 1 ? Nothing : back);
            Assert.AreEqual(0, Count(c, Ev.Ice));
            Assert.AreEqual(50f, c.G[1 - me].Faith, 9f);

            for (int who = 0; who < 2; who++)
            {
                c = Ready(who);
                c.Led = me;
                Go(c, 60 * 20);
                Assert.IsFalse(c.Over);
                Assert.AreEqual(0, Count(c, Ev.Launch));
                Assert.AreEqual(1, Count(c, Ev.Ready), "the countdown starts once");
                Assert.That(c.G[who].Count, Is.InRange(0f, 0.01f));
            }

            c = new Creation(14) { Led = me };
            Go(c, Mathf.RoundToInt(Rules.Seconds * 60f));
            Assert.AreEqual(0f, c.Left, 1e-3f);
            c.Events.Clear();
            Go(c, 60);
            Assert.IsFalse(c.Over);
            Assert.IsEmpty(c.Events, "nothing more happens once time is up");
        }

        [Test]
        public void NumbersStaySane([Values(0f, 0.5f, 1f)] float skill)
        {
            var c = new Creation(21);
            var a = new Brain(skill, 5); var b = new Brain(skill, 6);
            while (!c.Over)
            {
                c.Step(a.Think(c, 0), b.Think(c, 1));
                c.Events.Clear();
                foreach (var g in c.G)
                {
                    Assert.IsTrue(g.Work >= 0f && g.Work <= 100f && g.Faith >= 0f && g.Faith <= 100f);
                    foreach (var l in g.Lots) Assert.IsTrue(l.Wet >= -1f && l.Wet <= 1f && l.Folk >= 0f && l.Folk <= Rules.Room[3] && l.Ice >= 0f && l.Ice <= 1f);
                }
            }
        }

        // ---------------------------------------------------------------- the bot

        [Test]
        public void ABetterBotWins()
        {
            int won = 0;
            for (int seed = 0; seed < 12; seed++)
            {
                var c = new Creation(seed);
                int good = seed & 1;
                var a = new Brain(good == 0 ? 0.8f : 0.2f, seed); var b = new Brain(good == 1 ? 0.8f : 0.2f, seed + 50);
                while (!c.Over) { c.Step(a.Think(c, 0), b.Think(c, 1)); c.Events.Clear(); }
                if (c.Winner == good) won++;
            }
            Assert.GreaterOrEqual(won, 10);
        }

        [Test]
        public void AMatchIsNeitherShortNorEndless()
        {
            float all = 0f; int launched = 0;
            for (int seed = 0; seed < 16; seed++)
            {
                var c = new Creation(seed + 100);
                var a = new Brain(0.6f, seed); var b = new Brain(0.6f, seed + 50);
                while (!c.Over) { c.Step(a.Think(c, 0), b.Think(c, 1)); c.Events.Clear(); }
                Assert.Greater(c.Time, 80f);
                all += c.Time; if (c.Launched) launched++;
            }
            Assert.Greater(launched, 11);
            Assert.That(all / 16f, Is.InRange(110f, 215f));
        }

        [Test]
        public void EveryPlanetHasANameOfItsOwn()
        {
            for (int seed = 0; seed < 200; seed++) Assert.AreNotEqual(Words.Planet(seed, 0), Words.Planet(seed, 1));
            Assert.AreEqual(Words.Ideas.Length, Words.Ideas.Distinct().Count());
        }
    }
}
