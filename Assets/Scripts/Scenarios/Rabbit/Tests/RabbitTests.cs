using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rabbit.Sim;
using UnityEngine;

namespace Rabbit.Tests
{
    /// <summary>The rules of Rabbit Hole. How to run these: README, "Tests".</summary>
    public class RabbitTests
    {
        static readonly Kind[] Kinds = (Kind[])Enum.GetValues(typeof(Kind));

        static void Run(Tumble f, float seconds, Func<Tumble, int, Stick> a, Func<Tumble, int, Stick> b)
        {
            for (int i = 0; i < seconds * Rules.StepsPerSecond && !f.Over; i++) f.Step(a(f, 0), b(f, 1));
        }

        static Func<Tumble, int, Stick> Bot(float skill, int seed) { var b = new Brain(skill, seed); return b.Think; }
        static Func<Tumble, int, Stick> Still => (f, p) => default;

        [Test]
        public void ItOnlyEverGetsFasterAndHarder()
        {
            float speed = 0f, gap = 99f;
            for (float d = 0f; d < 30000f; d += 100f)
            {
                float gap2 = Rules.Next(d) / Rules.Falling(d);
                Assert.Greater(Rules.Falling(d), speed);
                Assert.LessOrEqual(gap2, gap + 1e-4f);
                speed = Rules.Falling(d); gap = gap2;
            }
            Assert.AreEqual(Rules.StartSpeed, Rules.Falling(0f));
        }

        [Test]
        public void TheFirstFewShowEveryKind()
        {
            var f = new Tumble(3);
            var seen = new List<Kind>();
            for (int last = -1; seen.Count < Kinds.Length;)
            {
                for (int i = 0; i < f.Count; i++) if (f.Walls[i].Number > last) { last = f.Walls[i].Number; seen.Add(f.Walls[i].Kind); }
                for (int p = 0; p < 2; p++) f.P[p].Safe = 9f;
                f.Step(default, default);
            }
            CollectionAssert.AreEqual(Kinds, seen.Take(Kinds.Length));
        }

        /// <summary>There is always room for both of them somewhere, whatever the time.</summary>
        [Test]
        public void EveryWallHasAWayThrough([ValueSource(nameof(Kinds))] Kind kind)
        {
            float least = 99f;
            for (int seed = 0; seed < 40; seed++)
            {
                var dice = new Foresight.Dice(seed);
                Wall w;
                do w = Wall.Of(dice, 99, 200f * seed, Kind.Hand + (int)(kind == Kind.Hand ? 1 : 0)); while (w.Kind != kind);
                for (float t = 0f; t < 12f; t += 0.37f)
                {
                    float most = -99f;
                    for (float x = -Rules.Reach; x <= Rules.Reach; x += 0.3f) for (float y = -Rules.Reach; y <= Rules.Reach; y += 0.3f)
                    {
                        var p = new Vector2(x, y);
                        if (p.magnitude <= Rules.Reach) most = Mathf.Max(most, w.Room(p, t));
                    }
                    least = Mathf.Min(least, most);
                }
            }
            TestContext.WriteLine($"{kind}: at worst {least:0.00} m of room");
            Assert.Greater(least, Rules.Body + 0.8f);
        }

        /// <summary>The picture's edge of a wall is where it hurts: the number has to grow about as quickly as the distance does.</summary>
        [Test]
        public void RoomIsADistance([ValueSource(nameof(Kinds))] Kind kind)
        {
            var random = new System.Random(5);
            float A() => (float)random.NextDouble();
            for (int i = 0; i < 4000; i++)
            {
                Wall w = default;
                w.Kind = kind; w.A = kind == Kind.Hand ? 8.6f : kind == Kind.Keyhole ? 0.6f : kind == Kind.Fan ? 3f : kind == Kind.Heart ? 5.6f : 5f; w.B = 1f; w.C = A() * 6f;
                Vector2 p = new Vector2(A() - 0.5f, A() - 0.5f) * 18f, q = p + new Vector2(A() - 0.5f, A() - 0.5f) * 0.02f;
                float t = A() * 9f;
                Assert.LessOrEqual(Mathf.Abs(w.Room(p, t) - w.Room(q, t)), (p - q).magnitude * 1.12f + 1e-4f);
            }
        }

        [Test]
        public void GoodHandsFallForMinutesWithoutAScratch([Values(1, 2, 3)] int seed)
        {
            var f = new Tumble(seed);
            Run(f, 90f, Bot(2f, seed), Bot(2f, seed + 50));
            TestContext.WriteLine($"{f.Depth:0} m down, hearts {f.P[0].Hearts} and {f.P[1].Hearts}");
            Assert.IsFalse(f.Over);
            Assert.GreaterOrEqual(f.P[0].Hearts + f.P[1].Hearts, 5);
        }

        [Test]
        public void NobodyFallsForEver([Values(1, 2, 3, 4)] int seed)
        {
            var f = new Tumble(seed);
            Run(f, 900f, Bot(2f, seed), Bot(2f, seed + 50));
            TestContext.WriteLine($"{f.Time:0} s, {f.Depth:0} m, {Rules.Falling(f.Depth):0} m/s");
            Assert.IsTrue(f.Over);
        }

        [Test]
        public void HowLongARoundTakes([Values(0f, 0.5f, 1f)] float skill)
        {
            var times = new List<float>(); int red = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                var f = new Tumble(seed);
                Run(f, 900f, Bot(skill, seed * 2), Bot(skill, seed * 2 + 1));
                times.Add(f.Time);
                if (f.Winner == 0) red++;
            }
            times.Sort();
            TestContext.WriteLine($"skill {skill}: {times[2]:0} to {times[37]:0} s, half of them under {times[20]:0}; red won {red} of 40");
            Assert.That(times[20], Is.InRange(25f, 240f));
            Assert.That(red, Is.InRange(9, 31));
        }

        [Test]
        public void MoreSkillWins()
        {
            int won = 0;
            for (int seed = 0; seed < 30; seed++) { var f = new Tumble(seed); Run(f, 900f, Bot(1f, seed), Bot(0f, seed + 99)); if (f.Winner == 0) won++; }
            Assert.Greater(won, 20);
        }

        /// <summary>A heart, a moment of peace, and a hole to follow them through.</summary>
        [Test]
        public void HittingSomethingCostsAHeartAndLeavesAHole()
        {
            var f = new Tumble(1);
            f.P[0].At = Vector2.zero; f.P[1].At = new Vector2(0f, 8f); // the first is the hand of a clock: its middle is always there
            f.P[1].Safe = 99f;
            while (f.Events.Count == 0) f.Step(default, default);
            Assert.AreEqual(Happening.Hit, f.Events[0].Kind);
            Assert.AreEqual(0, f.Events[0].Who);
            Assert.AreEqual(Rules.Hearts - 1, f.P[0].Hearts);
            Assert.AreEqual(Rules.Safe, f.P[0].Safe, 0.01f);
            Assert.IsTrue(f.Walls[0].Red);
            Assert.Greater(f.Walls[0].Room(f.P[0].At, f.Time), 1.9f);
            for (int i = 0; i < 60; i++) f.Step(default, default);
            Assert.AreEqual(1, f.Events.Count, "only once");
        }

        [Test]
        public void TheOneWithHeartsLeftWins()
        {
            var f = new Tumble(1);
            f.P[1].At = new Vector2(0f, 8f);
            while (!f.Over) { f.P[0].At = Vector2.zero; f.P[1].Safe = 9f; f.Step(default, default); Assert.Less(f.Time, 300f); }
            Assert.AreEqual(1, f.Winner);
            Assert.IsTrue(f.P[0].Out);
            Assert.AreEqual(1, f.Events.Count(e => e.Kind == Happening.Out));
        }

        /// <summary>Both hit the same thing in the same moment with their last heart: neither has won, so on it goes.</summary>
        [Test]
        public void BothAtOnceIsNoEnd()
        {
            var f = new Tumble(1);
            f.P[0].Hearts = f.P[1].Hearts = 1;
            while (!f.Events.Any(e => e.Kind == Happening.Hit)) { f.P[0].At = new Vector2(-1f, 0f); f.P[1].At = new Vector2(1f, 0f); f.P[0].Speed = f.P[1].Speed = Vector2.zero; f.Step(default, default); }
            Assert.IsFalse(f.Over);
            Assert.AreEqual(1, f.P[0].Hearts);
            Assert.AreEqual(1, f.P[1].Hearts);
        }

        [Test]
        public void TheyKnockEachOtherAway()
        {
            var f = new Tumble(1);
            f.P[0].At = new Vector2(-4f, 0f); f.P[1].At = Vector2.zero;
            for (int i = 0; i < 130; i++) f.Step(new Stick { Move = Vector2.right }, default);
            Assert.IsTrue(f.Events.Any(e => e.Kind == Happening.Bump && e.Who == 0));
            Assert.Greater(f.P[1].At.x, 2f);
            Assert.GreaterOrEqual((f.P[1].At - f.P[0].At).magnitude, Rules.Apart - 0.01f);
        }

        [Test]
        public void NobodyLeavesTheHole()
        {
            var f = new Tumble(1);
            f.P[0].Safe = f.P[1].Safe = 99f;
            for (int i = 0; i < 400; i++) f.Step(new Stick { Move = new Vector2(-3f, 1f) }, new Stick { Move = Vector2.one });
            for (int p = 0; p < 2; p++) Assert.LessOrEqual(f.P[p].At.magnitude, Rules.Reach + 0.01f);
        }
    }
}
