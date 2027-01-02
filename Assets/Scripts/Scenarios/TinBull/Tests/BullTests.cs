using System;
using System.Collections.Generic;
using System.Linq;
using Bull.Sim;
using Foresight;
using NUnit.Framework;
using UnityEngine;

namespace Bull.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class BullTests
    {
        /// <summary>Plays one call from its start with these hands: what comes of it, and after how long.</summary>
        static (int how, float after, int slips) Play(Call c, Func<Call, float, Stick> hands)
        {
            Stick was = default; int slips = 0;
            for (float t = 0f; t < 9f; t += Rules.Frame)
            {
                var now = Stick.Unpack(hands(c, t).Pack());
                int how = c.Play(now, was, out bool slipped);
                if (slipped) slips++;
                was = now;
                if (how != Call.Going) return (how, t, slips);
            }
            Assert.Fail("it never ends");
            return default;
        }
        static Call New(Kind kind, bool two = false, float hard = 0f, int seed = 3) => Call.New(kind, two, hard, new Dice(seed));
        static Stick Key(int k, bool on = true) => new Stick { Held = on ? 1 << k : 0 };

        [Test]
        public void ATapCountsAsTheRingCloses([Values(0f, 1f)] float hard)
        {
            var c = New(Kind.Tap, false, hard);
            int At(float off) => Play(c, (_, t) => Key(c.Key, t >= c.Lasts + off - 0.01f)).how;
            Assert.AreEqual(Call.Perfect, At(0f));
            Assert.AreEqual(Call.Good, At(-c.Wide * 0.8f)); Assert.AreEqual(Call.Good, At(c.Wide * 0.8f));
            Assert.AreEqual(Call.Missed, At(-c.Wide * 1.4f)); Assert.AreEqual(Call.Missed, At(c.Wide * 1.4f));
            Assert.AreEqual(Call.Missed, Play(c, (_, t) => default).how, "nobody presses anything");
            Assert.AreEqual(Call.Missed, Play(c, (_, t) => Key(Stick.Shift, t >= c.Lasts - 0.01f)).how, "another key");
            Assert.AreEqual(Call.Perfect, Play(c, (_, t) => Key(c.Key, t < 0.2f || t >= c.Lasts - 0.01f)).how, "what was still pressed doesn't count");
        }

        [Test]
        public void AHoldIsLetGoOnTheRed([Values(0f, 1f)] float hard)
        {
            var c = New(Kind.Hold, false, hard);
            int Until(float done) => Play(c, (now, t) => Key(c.Key, t > 0.4f && now.Done < done)).how;
            Assert.AreEqual(Call.Perfect, Until(c.Mark + c.Wide * 0.45f));
            Assert.AreEqual(Call.Good, Until(c.Mark + 0.005f));
            Assert.AreEqual(Call.Missed, Until(c.Mark - 0.05f)); Assert.AreEqual(Call.Missed, Until(2f));
            Assert.AreEqual(Call.Missed, Play(c, (_, t) => default).how);
            Assert.LessOrEqual(c.Mark + c.Wide, 1f);
        }

        [Test]
        public void AMashNeedsManyPresses()
        {
            Stick Mash(Call c, float t, float often) => Key(c.Key, Mathf.Repeat(t * often, 1f) < 0.5f);
            Assert.Greater(Play(New(Kind.Mash), (c, t) => Mash(c, t, 5f)).how, 0);
            Assert.AreEqual(Call.Missed, Play(New(Kind.Mash), (c, t) => Mash(c, t, 2.5f)).how);
            Assert.AreEqual(Call.Missed, Play(New(Kind.Mash), (c, t) => Key(c.Key)).how, "holding it is no use");
            Assert.AreEqual(Call.Missed, Play(New(Kind.Mash, false, 1f), (c, t) => Mash(c, t, 5f)).how, "in the end it takes more");
            Assert.Greater(Play(New(Kind.Mash, false, 1f), (c, t) => Mash(c, t, 7.5f)).how, 0, "but it can be done");
        }

        [Test]
        public void LeanAgainstIt([Values(0f, 1f)] float hard, [Values(1, 2, 3, 4)] int seed)
        {
            var c = New(Kind.Lean, false, hard, seed);
            // With keys: all the way, or not at all
            Assert.Greater(Play(c, (n, t) => t < 0.35f ? default : new Stick { Lean = n.Gold - n.Needle > 0.04f ? 1f : n.Gold - n.Needle < -0.04f ? -1f : 0f }).how, 0);
            Assert.AreEqual(Call.Missed, Play(c, (n, t) => new Stick { Lean = -Mathf.Sign(n.Gold) }).how);
        }

        [Test]
        public void ARowOfArrows()
        {
            var c = New(Kind.Row, false, 0.5f);
            Stick Row(Call n, float t, int wrong) { int beat = (int)(t / 0.22f); return t % 0.22f < 0.11f || t < 0.35f ? default : new Stick { Arrows = 1 << (beat == wrong ? (n.Arrow(n.Step) + 1) % 4 : n.Arrow(n.Step)) }; }
            // Held down between two steps it would be the next arrow at once, so it is let go
            Stick held = default; int step = -1;
            Stick Clean(Call n, float t, int wrong) { var s = Row(n, t, wrong); if (s.Arrows == 0) { step = n.Step; return s; } if (n.Step != step) return held; return held = s; }
            var ok = Play(c, (n, t) => Clean(n, t, -1));
            Assert.Greater(ok.how, 0); Assert.AreEqual(0, ok.slips);
            step = -1;
            var slip = Play(c, (n, t) => Clean(n, t, 4));
            Assert.Greater(slip.how, 0, "a wrong arrow costs grip, not the row"); Assert.AreEqual(1, slip.slips);
            Assert.AreEqual(Call.Missed, Play(c, (_, t) => default).how);
        }

        [Test]
        public void RoundAndRoundTheRightWay()
        {
            var c = New(Kind.Spin);
            Stick Go(float t, float turns) => new Stick { Goes = true, Round = Mathf.Repeat(t * turns * 360f, 360f) };
            Assert.Greater(Play(c, (_, t) => Go(t, 1.6f * c.Way)).how, 0);
            Assert.AreEqual(Call.Missed, Play(c, (_, t) => Go(t, -1.6f * c.Way)).how, "the other way");
            Assert.AreEqual(Call.Missed, Play(c, (_, t) => Go(t, 0.5f * c.Way)).how, "too slow");
            Assert.Greater(Play(New(Kind.Spin, false, 1f), (n, t) => Go(t, 2.6f * n.Way)).how, 0, "it can be done to the end");
        }

        [Test]
        public void HandsOff()
        {
            var c = New(Kind.Dont);
            Assert.AreEqual(Call.Good, Play(c, (_, t) => default).how);
            Assert.AreEqual(Call.Missed, Play(c, (_, t) => Key(c.Key, t > 0.6f)).how);
            Assert.AreEqual(Call.Good, Play(c, (_, t) => Key((c.Key + 1) % 4, t > 0.6f)).how, "any other key is fine");
            Assert.AreEqual(Call.Good, Play(c, (_, t) => Key(c.Key)).how, "so is one that was down before");
        }

        [Test]
        public void TwoAtOnce()
        {
            var c = New(Kind.Mash, true);
            Stick Both(float t, bool also) => new Stick { Held = (Mathf.Repeat(t * 6f, 1f) < 0.5f ? 1 << c.Key : 0) | (also ? 1 << c.Also : 0) };
            Assert.AreNotEqual(c.Key, c.Also);
            Assert.Greater(Play(c, (_, t) => Both(t, t > 0.5f)).how, 0);
            var forgot = Play(c, (_, t) => new Stick { Held = Mathf.Repeat(t * 3f, 1f) < 0.5f ? 1 << c.Key : 0 });
            Assert.AreEqual(Call.Missed, forgot.how); Assert.AreEqual(Rules.AlsoStart, forgot.after, 0.05f);
            Assert.AreEqual(Call.Missed, Play(c, (_, t) => new Stick { Held = t < 0.6f ? 1 << c.Also : 0 }).how, "let go of too soon");
        }

        // ---------------------------------------------------------------- the match

        static Match Run(int seed, float a, float b, List<Sim.Event> all = null)
        {
            var g = new Match(seed); Brain one = new Brain(a, seed + 1), two = new Brain(b, seed + 2);
            for (int i = 0; i < 420 * 60 && !g.Over; i++) { g.Step(Stick.Unpack(one.Think(g, 0).Pack()), Stick.Unpack(two.Think(g, 1).Pack())); all?.AddRange(g.Events); g.Events.Clear(); }
            Assert.IsTrue(g.Over, "it never ends");
            return g;
        }

        [Test]
        public void ThreeTriesEachInTurnsAndTheMostSecondsWin([Values(1, 2, 3, 4, 5)] int seed)
        {
            var all = new List<Sim.Event>();
            var g = Run(seed, 0.5f, 0.5f, all);
            var off = all.Where(e => e.Kind == Ev.Thrown || e.Kind == Ev.Tamed).ToList();
            Assert.AreEqual(6, off.Count);
            for (int i = 0; i < 6; i++) { Assert.AreEqual((i + g.First) % 2, off[i].Who); Assert.AreEqual(i / 2, off[i].N); Assert.AreEqual(off[i].At, g.Seconds(off[i].Who, off[i].N), 1e-4f); }
            for (int p = 0; p < 2; p++) Assert.AreEqual(off.Where(e => e.Who == p).Sum(e => e.At), g.Total(p), 0.01f);
            Assert.AreEqual(g.Total(0) == g.Total(1) ? -1 : g.Total(0) > g.Total(1) ? 0 : 1, g.Winner);
            Assert.AreEqual(1, all.Count(e => e.Kind == Ev.Home));
        }

        [Test]
        public void ItGetsHarderAndEveryKindOfCallComes()
        {
            var kinds = new Dictionary<int, HashSet<int>>();
            for (int seed = 1; seed < 30; seed++)
            {
                var all = new List<Sim.Event>(); int pace = 0;
                Run(seed, 1f, 1f, all);
                foreach (var e in all)
                {
                    if (e.Kind == Ev.Mount) pace = 0; else if (e.Kind == Ev.Pace) { Assert.AreEqual(pace + 1, e.N); pace = e.N; }
                    else if (e.Kind == Ev.Call) { if (!kinds.ContainsKey(pace)) kinds[pace] = new HashSet<int>(); kinds[pace].Add(e.N); }
                }
            }
            CollectionAssert.AreEquivalent(new[] { (int)Kind.Tap, (int)Kind.Hold }, kinds[0]);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 }, kinds[1]);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4, 5 }, kinds[2]);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4, 5, (int)Kind.Dont, 8 + (int)Kind.Row, 8 + (int)Kind.Mash, 8 + (int)Kind.Lean, 8 + (int)Kind.Spin }, kinds[3]);
        }

        [Test]
        public void BothGetTheSameKindsInTheSameTry()
        {
            var g = new Match(4); var got = new Dictionary<int, List<int>>[2] { new Dictionary<int, List<int>>(), new Dictionary<int, List<int>>() };
            while (g.Try == 0) { var s = Best(g); g.Step(s, s); foreach (var e in g.Events) if (e.Kind == Ev.Call) { if (!got[e.Who].ContainsKey(g.Pace)) got[e.Who][g.Pace] = new List<int>(); got[e.Who][g.Pace].Add(e.N); } g.Events.Clear(); }
            for (int pace = 0; pace < 4; pace++)
            {
                int n = Mathf.Min(got[0][pace].Count, got[1][pace].Count);
                Assert.Greater(n, 1);
                Assert.AreEqual(got[0][pace].Take(n), got[1][pace].Take(n));
            }
        }

        [Test]
        public void WhoeverDoesNothingIsThrownSoon()
        {
            var g = new Match(4);
            for (int i = 0; i < 60 * 60 && g.Phase != Phase.Down; i++) g.Step(default, default);
            Assert.That(g.Seconds(g.Rider, 0), Is.InRange(3f, 12f));
        }

        [Test]
        public void ABetterBotStaysOnLonger()
        {
            float[] mean = new float[3]; float most = 0f, least = 99f, game = 0f; int n = 0;
            for (int k = 0; k < 3; k++)
            {
                float sum = 0f;
                for (int seed = 1; seed <= 24; seed++) { var g = Run(seed, k * 0.5f, k * 0.5f); sum += g.Total(0) + g.Total(1); game += g.Tick * Rules.Frame; n++; for (int i = 0; i < 6; i++) { float s = g.Seconds(i / 3, i % 3); most = Mathf.Max(most, s); least = Mathf.Min(least, s); } }
                mean[k] = sum / 24f / 6f;
            }
            TestContext.WriteLine($"a ride lasts {mean[0]:0.0}, {mean[1]:0.0} and {mean[2]:0.0} seconds; from {least:0.0} to {most:0.0}; a game {game / n:0}");
            Assert.Greater(mean[1], mean[0] * 1.15f); Assert.Greater(mean[2], mean[1] * 1.15f);
            Assert.That(mean[0], Is.InRange(5f, 13f)); Assert.That(mean[2], Is.InRange(15f, 40f));
        }

        [Test]
        public void NobodyStaysOnForEver()
        {
            var g = new Match(2);
            while (g.Phase != Phase.Ride) g.Step(default, default);
            // Whatever is asked, as well as it can be done
            for (int i = 0; i < 70 * 60 && g.Phase == Phase.Ride; i++) { var s = Best(g); g.Step(s, s); }
            Assert.IsTrue(g.Tamed, "thrown after " + g.Seconds(g.Rider, 0));
            Assert.AreEqual(Rules.Longest, g.Seconds(g.Rider, 0), 0.01f);
        }

        /// <summary>Hands that make no mistakes, and are as fast as a fast person's.</summary>
        static Stick Best(Match g)
        {
            var c = g.Call; var s = new Stick();
            if (!c.On) return s;
            if (c.Also >= 0 && c.T > 0.3f) s.Held = 1 << c.Also;
            float t = c.Kind == Kind.Hold ? c.Loose : c.T;
            switch (c.Kind)
            {
                case Kind.Tap: if (c.T >= c.Lasts - 0.01f) s.Held |= 1 << c.Key; break;
                case Kind.Hold: if (c.Down ? c.Done < c.Mark + c.Wide * 0.45f : t > 0.35f) s.Held |= 1 << c.Key; break;
                case Kind.Mash: if (t > 0.3f && Mathf.Repeat(t * 8f, 1f) < 0.5f) s.Held |= 1 << c.Key; break;
                case Kind.Lean: if (t > 0.3f) s.Lean = Mathf.Clamp((c.Gold - c.Needle) * 8f, -1f, 1f); break;
                case Kind.Row: if (t > 0.35f && Mathf.Repeat(t * 5f, 1f) < 0.5f && g.Held.Arrows == 0 || g.Held.Arrows != 0 && Mathf.Repeat(t * 5f, 1f) < 0.4f) s.Arrows = g.Held.Arrows != 0 ? g.Held.Arrows : 1 << c.Arrow(c.Step); break;
                case Kind.Spin: s.Goes = t > 0.3f; s.Round = Mathf.Repeat(t * 2.7f * 360f * c.Way, 360f); break;
            }
            return s;
        }
    }
}
