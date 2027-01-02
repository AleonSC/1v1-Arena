using System;
using System.Collections.Generic;
using System.Linq;
using Den.Sim;
using Foam.Sim;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using UnityEngine;
using Event = Foam.Sim.Event;
using Hands = Foresight.Hands;

namespace Foam.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineFoamTests
    {
        const float Dt = Rules.Frame;

        /// <summary>Two machines. Both players are bots, unless Press or Rival says something else.</summary>
        sealed class Two
        {
            public readonly Game Host;
            public readonly Hands Hands;
            public readonly FoamFollower Joiner;
            public readonly Line<Event> Line;
            public Func<Game, Stick> Press, Rival;

            public Two(int seed, double latency, double jitter, double hostFps = 60, double joinerFps = 60)
            {
                Host = new Game(seed);
                Hands = new Hands(seed, Stick.Taps);
                Brain red = new Brain(0.7f, 3), blue = new Brain(0.7f, 4);
                Joiner = new FoamFollower(() => Press != null ? Press(Joiner.Sim) : blue.Think(Joiner.Sim, 1));
                Line = new Line<Event>(Host, Hands, Joiner, Dt, latency, jitter, hostFps, joinerFps)
                {
                    Step = bits => { Host.Step(Rival != null ? Rival(Host) : red.Think(Host, 0), Stick.Unpack((int)bits)); Host.Events.Clear(); },
                };
            }

            /// <summary>Until so and so has the blaster loaded, on both machines.</summary>
            public void Until(int shooter)
            {
                for (int i = 0; i < 1000 && !(Host.Shooter == shooter && Host.Phase == Phase.Fire && Host.T > 0.6f); i++) Line.Run(0.05);
                Assert.AreEqual((shooter, Phase.Fire), (Host.Shooter, Host.Phase));
            }
        }

        static int Seed(int first) { for (int s = 1; ; s++) if (new Game(s).First == first) return s; }

        [Test]
        public void TheWholeGameGoesOverTheLine([Values(3, 8)] int seed)
        {
            var host = new Game(seed);
            var copy = new Game(seed);
            Brain one = new Brain(0.6f, 1), two = new Brain(0.6f, 2);
            var tape = new Tape();
            var told = new HashSet<Ev>();
            for (int i = 0; !host.Over; i++)
            {
                host.Step(one.Think(host, 0), two.Think(host, 1));
                foreach (var e in host.Events) told.Add(e.Kind);
                host.Events.Clear();
                if (i % 41 != 0 && !host.Over) continue;
                host.Sync(tape.Start(true));
                copy.Sync(tape.Start(false));
                // How they stand follows from the rest, to a hair; which toys there are comes from the seed.
                Assert.IsEmpty(Copies.Compare(host, copy, f => f.Name == "Poses" || f.Name == "bag" || f.Name == "places" || f.Name == "dealt"), "not sent, at step " + i);
                for (int p = 0; p < 2; p++) for (int k = 0; k < Frame.Limbs; k++) Assert.Less((host.Poses[p].At[k] - copy.Poses[p].At[k]).magnitude, 0.01f);
            }
            Assert.Greater(told.Count, 15, "nothing much happened");
        }

        /// <summary>From there on both are the same: not a dart goes elsewhere, and the same toys come up.</summary>
        [Test]
        public void ACopyGoesOnTheSame([Values(300, 700, 1100)] int after)
        {
            Game host = new Game(6), copy = new Game(6);
            Brain one = new Brain(0.6f, 1), two = new Brain(0.6f, 2);
            for (int i = 0; i < after; i++) { host.Step(one.Think(host, 0), two.Think(host, 1)); host.Events.Clear(); }
            var tape = new Tape();
            host.Sync(tape.Start(true)); copy.Sync(tape.Start(false));
            for (int i = 0; i < 1500; i++) { Stick a = one.Think(host, 0), b = two.Think(host, 1); host.Step(a, b); copy.Step(a, b); }
            Assert.AreEqual(host.MomentCount, copy.MomentCount);
            Assert.AreEqual((host.Hits[0], host.Hits[1], host.Toy, host.ToySpot), (copy.Hits[0], copy.Hits[1], copy.Toy, copy.ToySpot));
            for (int p = 0; p < 2; p++) Assert.Less((host.R[p].Pos - copy.R[p].Pos).magnitude, 1e-4f);
        }

        [Test]
        public void WhatIsPressedGoesInOneNumber()
        {
            foreach (float a in new[] { -1f, -0.31f, 0f, 0.02f, 1f })
                foreach (float b in new[] { -1f, -0.5f, 0f, 0.7f, 0.93f })
                    for (int keys = 0; keys < 16; keys++)
                        foreach (bool aims in new[] { false, true })
                        {
                            var s = Stick.From(new Vector2(a, b), a * Rules.WidestYaw, b * Rules.Highest, keys);
                            int bits = s.Pack(aims);
                            Assert.AreEqual(bits, (int)(float)bits, "more than a float holds");
                            var there = Stick.Unpack(bits);
                            Assert.AreEqual(keys, there.Buttons);
                            Assert.AreEqual(aims ? 0f : a, there.Move.x, 0.005f);
                            Assert.AreEqual(aims ? 0f : b, there.Move.y, 0.005f);
                            Assert.AreEqual(aims ? s.Yaw : 0f, there.Yaw, 0.03f);
                            Assert.AreEqual(aims ? s.Pitch : 0f, there.Pitch, 0.031f);
                            Assert.AreEqual(bits, there.Pack(aims), "twice is something else than once");
                        }
        }

        /// <summary>The point of it all: what the joiner sees themselves do is what they do on the host's machine, however far away that is.</summary>
        [TestCase(0.002, 0.002, 60, 60)]
        [TestCase(0.030, 0.010, 60, 144)]
        [TestCase(0.060, 0.015, 144, 60)]
        [TestCase(0.120, 0.030, 60, 60)]
        public void TheJoinerIsWhereTheySeeThemselves(double latency, double jitter, double hostFps, double joinerFps)
        {
            var off = new List<float>(); var rival = new List<float>(); var aim = new List<float>(); var jumps = new List<float>();
            int late = 0, steps = 0, longest = 0, lead = 0;
            var events = new List<Event>(); var theirs = new List<Event>();
            foreach (int seed in new[] { 11, 12, 13 })
            {
                var two = new Two(seed, latency, jitter, hostFps, joinerFps);
                var seen = new Dictionary<int, (Vector2 at, float yaw, Vector2 other)>();
                int heard = 0, told = 0;
                two.Line.Seen = () =>
                {
                    if (!two.Joiner.Ready || two.Joiner.Sim.Tick == 0) return;
                    var g = two.Joiner.Sim;
                    seen[g.Tick] = (g.R[1].Pos, g.R[1].Yaw + g.R[1].Shake.x, g.R[0].Pos);
                    jumps.Add(two.Joiner.Slips[1].Root.magnitude);
                    for (; heard < two.Joiner.EventCount; heard++) events.Add(two.Joiner.Events[heard % Game.Kept]);
                };
                two.Line.Stepped = () =>
                {
                    var g = two.Host;
                    for (; told < g.MomentCount; told++) theirs.Add(g.Moments[told % Game.Kept]);
                    if (g.Over || !seen.TryGetValue(g.Tick, out var s)) return;
                    off.Add((s.at - g.R[1].Pos).magnitude); aim.Add(Mathf.Abs(s.yaw - g.R[1].Yaw - g.R[1].Shake.x)); rival.Add((s.other - g.R[0].Pos).magnitude);
                };
                two.Line.Run(1.5);
                int before = two.Hands.Late, from = two.Host.Tick;
                for (int i = 0; i < 60 && !two.Host.Over; i++) two.Line.Run(1);
                late += two.Hands.Late - before; steps += two.Host.Tick - from;
                longest = Math.Max(longest, two.Line.Longest); lead = two.Joiner.Lead;
                two.Line.Run(0.5);
            }
            off.Sort(); rival.Sort(); aim.Sort(); jumps.Sort();
            float At(List<float> l, float part) => l[Mathf.Min(l.Count - 1, (int)(l.Count * part))];
            int Many(List<Event> l, Ev kind, int who) => l.Count(e => e.Kind == kind && e.Who == who);
            TestContext.WriteLine($"off by {At(off, 0.5f):0.000} m, 99% within {At(off, 0.99f):0.000} m; aim 99% within {At(aim, 0.99f):0.00} degrees; the other {At(rival, 0.5f):0.00} m, 97% within {At(rival, 0.97f):0.00} m; {late} of {steps} steps without what was pressed; ahead by {lead}; "
                + $"put right by {jumps[jumps.Count - 1]:0.00} m at most; {events.Count} events, {theirs.Count} on the host's; a word is up to {longest} numbers");
            Assert.Greater(steps, 5000);
            Assert.Less(At(off, 0.99f), 0.005f);
            Assert.Less(At(aim, 0.99f), 0.05f);
            Assert.Less(At(rival, 0.5f), 0.05f);
            Assert.Less(At(jumps, 0.995f), 0.02f, "they jump");
            Assert.Less(late, steps / 100);
            foreach (Ev kind in new[] { Ev.Shot, Ev.Hit, Ev.Dodge, Ev.Prize })
                for (int who = 0; who < 2; who++) Assert.That(Many(events, kind, who), Is.InRange(Many(theirs, kind, who) - 2, Many(theirs, kind, who) + 2), $"{kind} of player {who + 1}");
        }

        /// <summary>Close calls slow time down, as often as they may. The joiner hears of it a moment late, and that hardly shows.</summary>
        [Test]
        public void SlowMotionIsNoTrouble([Values(0.03, 0.08)] double latency)
        {
            var two = new Two(11, latency, 0.01);
            two.Line.Pace = () => two.Line.Clock % Rules.SlowEvery < 0.45 ? 0.28f : 1f;
            two.Line.Run(2);
            int before = two.Hands.Late, from = two.Host.Tick;
            var seen = new Dictionary<int, Vector2>();
            float worst = 0f;
            two.Line.Seen = () => seen[two.Joiner.Sim.Tick] = two.Joiner.Sim.R[1].Pos;
            two.Line.Stepped = () => { if (seen.TryGetValue(two.Host.Tick, out var at)) worst = Mathf.Max(worst, (at - two.Host.R[1].Pos).magnitude); };
            two.Line.Run(40);
            int late = two.Hands.Late - before, steps = two.Host.Tick - from;
            TestContext.WriteLine($"{late} of {steps} steps without what was pressed; off by {worst:0.000} m at most");
            Assert.Less(late, steps / 50);
            Assert.Less(worst, 0.1f);
        }

        /// <summary>One dive is one dive: it doesn't begin again whenever the host says something.</summary>
        [Test]
        public void ADodgeBeginsAtOnceAndOnlyOnce([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = new Two(Seed(0), latency, 0.01) { Rival = _ => default };
            float push = 0f; bool dodge = false;
            two.Press = _ => new Stick { Move = new Vector2(push, 0f), Dodge = dodge };
            two.Until(0);
            int begins = 0; float was = -1f, x = two.Joiner.Sim.R[1].Pos.x, back = 0f;
            two.Line.Seen = () =>
            {
                var r = two.Joiner.Sim.R[1];
                float t = r.Now == Dodge.Dive ? r.T : -1f;
                if (t >= 0f && (was < 0f || t < was)) begins++;
                was = t;
                back = Mathf.Max(back, r.Pos.x - x); // their right is the yard's left
                x = r.Pos.x;
            };
            push = 1f; dodge = true;
            two.Line.Run(0.05);
            Assert.AreEqual(1, begins, "within three frames");
            dodge = false;
            two.Line.Run(1);
            Assert.AreEqual(1, begins);
            Assert.Less(back, 0.001f, "they went back");
            Assert.AreEqual(1, two.Joiner.Events.Count(e => e.Kind == Ev.Dodge && e.Who == 1));
            Assert.AreEqual(two.Host.R[1].Pos.x, two.Joiner.Sim.R[1].Pos.x, 0.01f);
        }

        /// <summary>From the click until the dart it takes as long as on the host's machine, and it goes where they aimed then.</summary>
        [Test]
        public void ADartLeavesWhenTheyClick([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = new Two(Seed(1), latency, 0.01) { Rival = _ => default };
            bool fire = false; float yaw = 0f;
            two.Press = _ => new Stick { Fire = fire, Yaw = yaw, Pitch = 2f };
            two.Until(1);
            int before = two.Joiner.EventCount;
            double clicked = two.Line.Clock, left = 0;
            two.Line.Seen = () => { if (left == 0 && two.Joiner.Sim.Darts.Any(d => d.On)) left = two.Line.Clock - clicked; yaw += 0.5f; };
            fire = true;
            two.Line.Run(0.05);
            fire = false;
            two.Line.Run(1);
            Assert.That(left, Is.InRange(0.1, 0.18));
            var there = two.Host.Moments.Take(two.Host.MomentCount).Where(e => e.Kind == Ev.Shot).ToArray();
            var here = Enumerable.Range(before, two.Joiner.EventCount - before).Select(n => two.Joiner.Events[n % Game.Kept]).Where(e => e.Kind == Ev.Shot).ToArray();
            Assert.AreEqual(1, there.Length);
            Assert.AreEqual(1, here.Length);
            Assert.Less(Vector3.Angle(there[0].Way, here[0].Way), 0.05f, "it goes elsewhere");
        }

        /// <summary>Clicks as fast as the blaster goes: every one of them is a dart, and none is two.</summary>
        [Test]
        public void EveryClickCountsHoweverFarAway([Values(0.002, 0.06, 0.15)] double latency, [Values(60, 144)] double joinerFps)
        {
            var two = new Two(Seed(1), latency, 0.02, 60, joinerFps) { Rival = _ => default };
            int n = -1;
            two.Press = _ => new Stick { Fire = n >= 0 && n < 60 && n++ % 10 < 3 };
            two.Until(1);
            int drum = two.Host.Drum;
            n = 0;
            two.Line.Run(2);
            Assert.AreEqual(drum - 6, two.Host.Drum);
            Assert.AreEqual(drum - 6, two.Joiner.Sim.Drum);
            Assert.AreEqual(6, two.Joiner.Events.Count(e => e.Kind == Ev.Shot && e.Who == 1));
        }

        /// <summary>Whether the other one is hit is for the host to say, and it's said once.</summary>
        [Test]
        public void OnlyTheHostSaysThatTheOtherOneIsHit()
        {
            var two = new Two(Seed(1), 0.1, 0.01) { Rival = _ => default };
            bool fire = false;
            two.Press = g => { var at = g.Toward(1, g.Heart(0)); return new Stick { Fire = fire, Yaw = at.x, Pitch = at.y }; };
            two.Until(1);
            bool early = false; float beyond = 0f;
            two.Line.Seen = () =>
            {
                var g = two.Joiner.Sim;
                if (g.Hits[1] > two.Host.Hits[1]) early = true;
                foreach (var d in g.Darts) if (d.On) beyond = Mathf.Max(beyond, g.In(0, d.Pos).z * -1f);
            };
            fire = true;
            two.Line.Run(0.05);
            fire = false;
            two.Line.Run(1.2);
            Assert.AreEqual((1, 1), (two.Host.Hits[1], two.Joiner.Sim.Hits[1]));
            Assert.IsFalse(early);
            Assert.Less(beyond, 0.2f, "it went right through them");
            Assert.AreEqual(1, two.Joiner.Events.Count(e => e.Kind == Ev.Hit));
        }

        /// <summary>Whoever has won, the host has said so.</summary>
        [Test]
        public void ItIsOverWhenTheHostSaysSo()
        {
            var two = new Two(4, 0.1, 0.01);
            bool early = false; int won = 0, heard = 0;
            two.Line.Seen = () =>
            {
                if (!two.Joiner.Ready) return;
                if (two.Joiner.Sim.Over && !two.Host.Over) early = true;
                for (; heard < two.Joiner.EventCount; heard++) if (two.Joiner.Events[heard % Game.Kept].Kind == Ev.Won) won++;
            };
            for (int i = 0; i < 400 && !two.Host.Over; i++) two.Line.Run(1);
            two.Line.Run(1);
            Assert.IsTrue(two.Joiner.Sim.Over);
            Assert.IsFalse(early);
            Assert.AreEqual(1, won);
            Assert.AreEqual(two.Host.Winner, two.Joiner.Sim.Winner);
        }

        [Test]
        public void AnotherRoundStartsAfresh()
        {
            var two = new Two(5, 0.04, 0.005);
            two.Line.Run(6);
            var next = new Game(9);
            two.Joiner.Receive(new Hands(9, Stick.Taps).Write(next, 0f, 0f, 1));
            two.Joiner.Run(Dt, 0);
            Assert.AreEqual((0, next.First), (two.Joiner.Sim.Tick, two.Joiner.Sim.First));
            Assert.AreEqual(9, two.Joiner.Send()[0]);
        }

        [Test]
        public void NonsenseFromTheLineIsRefused()
        {
            var two = new Two(5, 0.04, 0.005);
            two.Line.Run(3);
            var word = (float[])new Hands(5, Stick.Taps).Write(two.Host, 1f, 0f, 1).Clone();
            word[30] = float.NaN;
            two.Joiner.Receive(word);
            two.Joiner.Receive(new float[4]);
            two.Joiner.Run(Dt, 0);
            foreach (var r in two.Joiner.Sim.R) Assert.IsFalse(float.IsNaN(r.Pos.x + r.Pos.y + r.Yaw + r.SinceShot));
        }

        /// <summary>The host's machine hangs for a while: the joiner waits, and finds their way back.</summary>
        [Test]
        public void ItSettlesAgainAfterAHitch()
        {
            var two = new Two(5, 0.04, 0.005);
            two.Line.Run(8);
            for (int i = 0; i < 60; i++) two.Joiner.Run(Dt, 0); // nothing arrives any more
            Assert.LessOrEqual(two.Joiner.Lead, 30);
            two.Line.Run(6);
            Assert.That(two.Joiner.Lead, Is.InRange(3, 20));
        }
    }
}
