using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Foresight.Tests
{
    /// <summary>
    /// What has to be true of every game that is played over a line with a Follower&lt;G, T&gt;. A game's own tests are derived from
    /// this, and say how that game goes. The host is the first player, the joiner the second, and bots play for both.
    /// </summary>
    public abstract class OnlineTests<G, T> where G : class, ITold<T> where T : struct, IMoment
    {
        // ---- What each game says about itself.

        protected abstract float Dt { get; }
        protected abstract long Taps { get; }
        protected virtual bool Wide => true;
        protected virtual int About => 0;
        protected abstract G New(int seed);
        protected abstract Follower<G, T> Follower(bool watching);
        /// <summary>Somebody who plays for this player: what they press in the next step.</summary>
        protected abstract Func<G, long> Bot(int who, int seed);
        /// <summary>One step of the host's game, as the scenario does it.</summary>
        protected abstract void Step(G g, long a, long b);
        /// <summary>What is pressed, unpacked and packed again.</summary>
        protected abstract long Again(long pressed);
        /// <summary>Where a player is, and which way they look or lean: any three numbers that have to be right.</summary>
        protected abstract Vector3 At(G g, int who);
        protected abstract Vector3 Looks(G g, int who);
        protected abstract bool Over(G g);
        /// <summary>Which kind of thing this is, and who did it.</summary>
        protected abstract (string kind, int who) What(in T e);
        /// <summary>These should come out as often on the joiner's machine as on the host's.</summary>
        protected abstract string[] Counted { get; }
        /// <summary>The one that says who has won, or null.</summary>
        protected abstract string Ends { get; }
        /// <summary>The end goes by the clock alone, so both know when it is.</summary>
        protected virtual bool ByClock => false;
        /// <summary>Fields that aren't sent, because they follow from the others or don't matter.</summary>
        protected virtual bool Skip(FieldInfo f) => f.Name == "Events" || f.Name == "Led";
        /// <summary>Longest that a game may take, in seconds.</summary>
        protected virtual float Longest => 200f;
        /// <summary>How far off somebody may seem who is pushed about by the other one, or by what the other one does.</summary>
        protected virtual float OwnOff => 0.005f;
        protected virtual float RivalOff => 0.1f;
        /// <summary>And how much more for each second that something takes over the line: about as fast as they are.</summary>
        protected virtual float RivalSpeed => 4f;
        /// <summary>How far, at most times, the host's word may put the joiner's own player elsewhere.</summary>
        protected virtual float Jump => 0.02f;
        /// <summary>And how much more both may be for each second that something takes over the line, in games where one throws the other about.</summary>
        protected virtual float OwnSpeed => 0f;

        // ----

        protected sealed class Two
        {
            public G Host;
            public Hands Hands;
            public Follower<G, T> Joiner;
            public Line<T> Line;
            /// <summary>What they press, in place of the bots.</summary>
            public Func<G, long> Red, Blue;
        }

        protected Two Pair(int seed, double latency, double jitter, double hostFps = 60, double joinerFps = 60)
        {
            var two = new Two { Host = New(seed), Hands = new Hands(seed, Taps, About, Wide), Joiner = Follower(false), Red = Bot(0, 3), Blue = Bot(1, 4) };
            two.Line = new Line<T>(two.Host, two.Hands, two.Joiner, Dt, latency, jitter, hostFps, joinerFps, Wide)
            {
                Step = b => Step(two.Host, Again(two.Red(two.Host)), b),
                Press = () => two.Joiner.Ready ? two.Blue(two.Joiner.Sim) : 0,
            };
            return two;
        }

        [Test]
        public void TheWholeGameGoesOverTheLine([Values(3, 8)] int seed)
        {
            G host = New(seed), copy = New(seed);
            Func<G, long> red = Bot(0, 1), blue = Bot(1, 2);
            var tape = new Tape();
            for (int i = 0; !Over(host); i++)
            {
                Assert.Less(i * Dt, Longest, "it never ends");
                Step(host, Again(red(host)), Again(blue(host)));
                if (i % 41 != 0 && !Over(host)) continue;
                host.Sync(tape.Start(true));
                int length = tape.At;
                copy.Sync(tape.Start(false));
                Assert.AreEqual(length, tape.At, "it isn't read as it was written");
                Assert.IsEmpty(Copies.Compare(host, copy, Skip), "not sent, at step " + i);
            }
        }

        /// <summary>From there on both are the same.</summary>
        [Test]
        public void ACopyGoesOnTheSame([Values(300, 1200, 2400)] int after)
        {
            G host = New(6), copy = New(6);
            Func<G, long> red = Bot(0, 1), blue = Bot(1, 2);
            for (int i = 0; i < after; i++) Step(host, Again(red(host)), Again(blue(host)));
            var tape = new Tape();
            host.Sync(tape.Start(true)); copy.Sync(tape.Start(false));
            for (int i = 0; i < 1500; i++)
            {
                long a = Again(red(host)), b = Again(blue(host));
                Step(host, a, b); Step(copy, a, b);
            }
            Assert.AreEqual(host.Moments.Count, copy.Moments.Count);
            for (int p = 0; p < 2; p++) Assert.Less((At(host, p) - At(copy, p)).magnitude, 1e-3f);
        }

        [Test]
        public void PackedTwiceIsTheSameAsOnce()
        {
            var random = new System.Random(4);
            for (int i = 0; i < 2000; i++)
            {
                long any = Again((long)(random.NextDouble() * (1L << (Wide ? 48 : 24))));
                Assert.AreEqual(any, Again(any));
                var d = new float[Hands.Long(Wide)];
                Hands.Write(d, 3, Wide, any);
                Assert.AreEqual(any, Hands.Read(d, 3, Wide));
            }
        }

        /// <summary>The point of it all: what the joiner sees themselves do is what they do on the host's machine, however far away that is.</summary>
        [TestCase(0.002, 0.002, 60, 60)]
        [TestCase(0.030, 0.010, 60, 144)]
        [TestCase(0.060, 0.015, 144, 60)]
        [TestCase(0.120, 0.030, 60, 60)]
        public void TheJoinerIsWhereTheySeeThemselves(double latency, double jitter, double hostFps, double joinerFps)
        {
            List<float> off = new List<float>(), aim = new List<float>(), rival = new List<float>(), jumps = new List<float>();
            var shown = new List<T>(); var real = new List<T>();
            int late = 0, steps = 0, longest = 0, lead = 0;
            for (int seed = 11; seed < 21 && steps < 75 / Dt; seed++) // short games: more of them
            {
                var two = Pair(seed, latency, jitter, hostFps, joinerFps);
                var seen = new Dictionary<int, (Vector3 at, Vector3 looks, Vector3 rival)>();
                int heard = 0, told = 0, tick = -1;
                Vector3 was = default;
                two.Line.Seen = () =>
                {
                    var g = two.Joiner.Sim;
                    if (!two.Joiner.Ready || g.Tick == 0) return;
                    // The step that was the latest a frame ago, once more
                    if (seen.TryGetValue(tick, out var then) && two.Joiner.Before.Tick == tick) jumps.Add((At(two.Joiner.Before, 1) - then.at).magnitude);
                    tick = g.Tick;
                    seen[g.Tick] = (At(g, 1), Looks(g, 1), At(g, 0));
                    for (; heard < two.Joiner.EventCount; heard++) shown.Add(two.Joiner.Events[heard % two.Joiner.Events.Length]);
                };
                two.Line.Stepped = () =>
                {
                    var g = two.Host;
                    for (; told < g.Moments.Count; told++) real.Add(g.Moments[told]);
                    if (Over(g) || g.Tick * Dt < 1f || !seen.TryGetValue(g.Tick, out var s)) return; // the first moment is spent finding out how far away the host is
                    off.Add((s.at - At(g, 1)).magnitude); aim.Add((s.looks - Looks(g, 1)).magnitude); rival.Add((s.rival - At(g, 0)).magnitude);
                };
                two.Line.Run(1.5);
                int before = two.Hands.Late, from = two.Host.Tick;
                for (int i = 0; i < 70 && !Over(two.Host); i++) two.Line.Run(1);
                late += two.Hands.Late - before; steps += two.Host.Tick - from;
                longest = Math.Max(longest, two.Line.Longest); lead = two.Joiner.Lead;
                two.Line.Run(0.5);
            }
            foreach (var l in new[] { off, aim, rival, jumps }) l.Sort();
            float Part(List<float> l, float part) => l[Mathf.Min(l.Count - 1, (int)(l.Count * part))];
            int Many(List<T> l, string kind, int who) => l.Count(e => What(e) == (kind, who));
            TestContext.WriteLine($"off by {Part(off, 0.5f):0.000}, 99% within {Part(off, 0.99f):0.000}, at most {Part(off, 1f):0.000}; looks 99% within {Part(aim, 0.99f):0.000}; the other {Part(rival, 0.5f):0.00}, 97% within {Part(rival, 0.97f):0.00}; "
                + $"{late} of {steps} steps without what was pressed; ahead by {lead}; put right by 99.5% within {Part(jumps, 0.995f):0.000}, at most {Part(jumps, 1f):0.00}; {shown.Count} events, {real.Count} on the host's; a word is up to {longest} numbers");
            foreach (string kind in real.Concat(shown).Select(e => What(e).kind).Distinct()) TestContext.WriteLine($"  {kind}: {Many(real, kind, 0)}/{Many(real, kind, 1)}, shown {Many(shown, kind, 0)}/{Many(shown, kind, 1)}");
            Assert.Greater(steps, 40 / Dt);
            Assert.Less(Part(off, 0.99f), OwnOff + OwnSpeed * (float)latency);
            Assert.Less(Part(aim, 0.99f), 0.05f);
            Assert.Less(Part(rival, 0.5f), RivalOff + RivalSpeed * latency);
            Assert.Less(Part(jumps, 0.995f), Jump + OwnSpeed * (float)latency, "they jump");
            Assert.Less(late, steps / 100);
            foreach (string kind in Counted)
                for (int who = 0; who < 2; who++)
                {
                    int there = Many(real, kind, who), slack = Math.Max(2, there / 12);
                    Assert.That(Many(shown, kind, who), Is.InRange(there - slack, there + slack), $"{kind} of player {who + 1}");
                }
        }

        /// <summary>Whoever has won, the host has said so.</summary>
        [Test]
        public void ItIsOverWhenTheHostSaysSo()
        {
            var two = Pair(4, 0.1, 0.01);
            bool early = false; int won = 0, heard = 0;
            two.Line.Seen = () =>
            {
                if (!two.Joiner.Ready) return;
                if (Over(two.Joiner.Sim) && !Over(two.Host)) early = true;
                for (; heard < two.Joiner.EventCount; heard++) if (What(two.Joiner.Events[heard % two.Joiner.Events.Length]).kind == Ends) won++;
            };
            for (int i = 0; i < Longest * 1.2f && !Over(two.Host); i++) two.Line.Run(1);
            two.Line.Run(1);
            Assert.IsTrue(Over(two.Host), "it never ends");
            Assert.IsTrue(Over(two.Joiner.Sim));
            if (!ByClock) Assert.IsFalse(early);
            if (Ends != null) Assert.AreEqual(1, won);
        }

        [Test]
        public void AnotherRoundStartsAfresh()
        {
            var two = Pair(5, 0.04, 0.005);
            two.Line.Run(6);
            two.Joiner.Receive(new Hands(9, Taps, About, Wide).Write(New(9), 0f, 0f, 1));
            two.Joiner.Run(Dt, 0);
            Assert.AreEqual(0, two.Joiner.Sim.Tick);
            Assert.AreEqual(9, two.Joiner.Send()[0]);
        }

        [Test]
        public void NonsenseFromTheLineIsRefused()
        {
            var two = Pair(5, 0.04, 0.005);
            two.Line.Run(3);
            var word = (float[])new Hands(5, Taps, About, Wide).Write(two.Host, 1f, 0f, 1).Clone();
            word[30] = float.NaN;
            two.Joiner.Receive(word);
            two.Joiner.Receive(new float[4]);
            two.Joiner.Run(Dt, 0);
            for (int p = 0; p < 2; p++) Assert.IsFalse(float.IsNaN(At(two.Joiner.Sim, p).x + Looks(two.Joiner.Sim, p).x));
        }

        /// <summary>The host's machine hangs for a while: the joiner waits, and finds their way back.</summary>
        [Test]
        public void ItSettlesAgainAfterAHitch()
        {
            var two = Pair(5, 0.04, 0.005);
            two.Line.Run(8);
            for (int i = 0; i < 60; i++) two.Joiner.Run(1f / 60f, 0); // nothing arrives any more
            Assert.LessOrEqual(two.Joiner.Lead * Dt, 0.51f);
            two.Line.Run(6);
            Assert.That(two.Joiner.Lead * Dt, Is.InRange(0.04f, 0.34f));
        }

        /// <summary>Somebody who only watches sees the host's game: it never runs far ahead, tells nothing by itself, and sends nothing.</summary>
        [Test]
        public void WhoeverWatchesSeesTheHostsGame()
        {
            var two = Pair(7, 0.05, 0.01);
            var watcher = Follower(true);
            var way = new Queue<(double at, float[] data)>();
            int most = 0, next = 0;
            var there = new Dictionary<int, Vector3[]>();
            var off = new List<float>();
            two.Line.Stepped = () =>
            {
                there[two.Host.Tick] = new[] { At(two.Host, 0), At(two.Host, 1) };
                if (two.Host.Tick >= next) { next = two.Host.Tick + Mathf.CeilToInt(1f / 30f / Dt); way.Enqueue((two.Line.Clock + 0.05, (float[])two.Hands.Write(two.Host, 1f, 0f, 1).Clone())); }
            };
            two.Line.Seen = () =>
            {
                while (way.Count > 0 && way.Peek().at <= two.Line.Clock) watcher.Receive(way.Dequeue().data);
                watcher.Run(1f / 60f, 0);
                if (!watcher.Ready) return;
                most = Math.Max(most, watcher.Lead);
                if (there.TryGetValue(watcher.Sim.Tick, out var at)) for (int p = 0; p < 2; p++) off.Add((at[p] - At(watcher.Sim, p)).magnitude);
            };
            two.Line.Run(40);
            off.Sort();
            TestContext.WriteLine($"ahead by up to {most}; half of the time within {off[off.Count / 2]:0.000}, 95% within {off[off.Count * 95 / 100]:0.000}; {watcher.EventCount} events, {two.Host.Moments.Count} on the host's");
            Assert.LessOrEqual(most * Dt, 0.1f);
            Assert.Less(off[off.Count / 2], RivalOff);
            Assert.IsNull(watcher.Send());
            Assert.That(watcher.EventCount, Is.InRange(two.Host.Moments.Count - 12, two.Host.Moments.Count));
        }
    }
}
