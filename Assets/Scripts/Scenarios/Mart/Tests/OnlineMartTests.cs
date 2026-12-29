using System;
using System.Collections.Generic;
using System.Linq;
using Foresight;
using Foresight.Tests;
using Mart.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Mart.Tests
{
    /// <summary>The host's shop and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineMartTests
    {
        const float Dt = 1f / 60f;

        /// <summary>Two machines. The host's own cart is pushed by a bot; the joiner's too, unless Press says something else.</summary>
        sealed class Two
        {
            public readonly MartSim Host;
            public readonly Hands Hands;
            public readonly MartFollower Joiner = new MartFollower();
            public readonly Line<Moment> Line;
            public Func<MartSim, Pad> Press;
            public Func<Pad> Rival;
            Brain brain;

            public Two(int seed, double latency, double jitter, double hostFps = 60, double joinerFps = 60)
            {
                Host = new MartSim(seed);
                Hands = new Hands(seed, Pad.Taps);
                var bot = new Brain(Host, 0, 0.7f, 3);
                Line = new Line<Moment>(Host, Hands, Joiner, Dt, latency, jitter, hostFps, joinerFps)
                {
                    Step = bits => Host.Step(Rival != null ? Rival() : Host.Outcome == 0 ? bot.Think(Dt) : default, Pad.Unpack((int)bits), Dt),
                    Press = () =>
                    {
                        if (!Joiner.Ready) return 0;
                        if (Press != null) return Press(Joiner.Sim).Pack();
                        brain = brain ?? new Brain(Joiner.Sim, 1, 0.7f, 4);
                        return brain.Think((float)(1 / joinerFps)).Pack();
                    },
                };
            }
        }

        [Test]
        public void The_whole_game_goes_over_the_line([Values(3, 8)] int seed)
        {
            var host = new MartSim(seed);
            var copy = new MartSim(seed);
            var one = new Brain(host, 0, 0.6f, 1);
            var two = new Brain(host, 1, 0.6f, 2);
            var tape = new Tape();
            var told = new HashSet<Happening>();
            for (int i = 0; host.Outcome == 0; i++)
            {
                host.Step(one.Think(Dt), two.Think(Dt), Dt);
                if (i % 41 != 0 && host.Outcome == 0) continue;
                foreach (var m in host.Moments) told.Add(m.Kind);
                host.Sync(tape.Start(true));
                copy.Sync(tape.Start(false));
                Assert.IsEmpty(Copies.Compare(host, copy, f => false), "not sent, at step " + i);
            }
            Assert.Greater(told.Count, 6, "nothing much happened");
        }

        [Test]
        public void What_is_pressed_goes_in_one_number()
        {
            foreach (float steer in new[] { -1f, -0.3f, 0f, 0.01f, 1f })
                for (int keys = 0; keys < 4; keys++)
                {
                    var p = new Pad { Steer = steer, Gas = 1f, Brake = 0.5f, Ride = (keys & 1) != 0, Grab = (keys & 2) != 0 };
                    int bits = p.Pack();
                    Assert.AreEqual(bits, (int)(float)bits, "more than a float holds");
                    var there = Pad.Unpack(bits);
                    Assert.AreEqual(steer, there.Steer, 0.005f);
                    Assert.AreEqual(1f, there.Gas);
                    Assert.AreEqual(0.5f, there.Brake, 0.02f);
                    Assert.AreEqual((p.Ride, p.Grab), (there.Ride, there.Grab));
                    Assert.AreEqual(p.Grab, (bits & Pad.Taps) != 0);
                    Assert.AreEqual(bits, there.Pack(), "twice is something else than once");
                }
        }

        /// <summary>The point of it all: what the joiner sees their cart do is what it does on the host's machine, however far away that is.</summary>
        [TestCase(0.002, 0.002, 60, 60)]
        [TestCase(0.030, 0.010, 60, 144)]
        [TestCase(0.060, 0.015, 144, 60)]
        [TestCase(0.120, 0.030, 60, 60)]
        public void The_joiners_cart_goes_where_they_see_it_go(double latency, double jitter, double hostFps, double joinerFps)
        {
            var off = new List<float>(); var rival = new List<float>(); var jumps = new List<float>();
            int late = 0, steps = 0, events = 0, theirEvents = 0, longest = 0, lead = 0;
            foreach (int seed in new[] { 11, 12, 13 })
            {
                var two = new Two(seed, latency, jitter, hostFps, joinerFps);
                var seen = new Dictionary<int, Vector2>(); var other = new Dictionary<int, Vector2>();
                Vector2 last = default;
                bool any = false;
                two.Line.Seen = () =>
                {
                    if (!two.Joiner.Ready || two.Joiner.Sim.Tick == 0) return;
                    var sim = two.Joiner.Sim;
                    seen[sim.Tick] = sim.Shoppers[1].At; other[sim.Tick] = sim.Shoppers[0].At;
                    two.Joiner.Where(1, out Vector2 at, out _);
                    if (any) jumps.Add((at - last).magnitude * (float)joinerFps / 60f);
                    last = at; any = true;
                };
                two.Line.Stepped = () =>
                {
                    if (two.Host.Outcome != 0) return;
                    if (seen.TryGetValue(two.Host.Tick, out var a)) off.Add((a - two.Host.Shoppers[1].At).magnitude);
                    if (other.TryGetValue(two.Host.Tick, out var b)) rival.Add((b - two.Host.Shoppers[0].At).magnitude);
                };
                two.Line.Run(1.5);
                int before = two.Hands.Late, from = two.Host.Tick;
                for (int i = 0; i < 90 && two.Host.Outcome == 0; i++) two.Line.Run(1);
                late += two.Hands.Late - before; steps += two.Host.Tick - from;
                events += two.Joiner.EventCount; theirEvents += two.Host.MomentCount;
                longest = Math.Max(longest, two.Line.Longest); lead = two.Joiner.Lead;
            }
            off.Sort(); rival.Sort(); jumps.Sort();
            float At(List<float> l, float part) => l[Mathf.Min(l.Count - 1, (int)(l.Count * part))];
            TestContext.WriteLine($"off by {At(off, 0.5f):0.000} m, 97% within {At(off, 0.97f):0.000} m; the other {At(rival, 0.5f):0.00} m, 97% within {At(rival, 0.97f):0.00} m; {late} of {steps} steps without what was pressed; ahead by {lead}; "
                + $"in a sixtieth of a second 99.5% move under {At(jumps, 0.995f):0.00} m, most {jumps[jumps.Count - 1]:0.00} m; {events} events, {theirEvents} on the host's; a word is up to {longest} numbers");
            Assert.Greater(steps, 1500);
            Assert.Less(At(off, 0.5f), 0.005f);
            Assert.Less(At(off, 0.97f), 0.15f);
            Assert.Less(At(rival, 0.5f), 0.1f);
            Assert.Less(jumps[jumps.Count - 1], 0.4f, "their cart jumps");
            Assert.Less(late, steps / 50);
            Assert.That(events, Is.InRange(theirEvents * 0.85f, theirEvents * 1.2f));
        }

        [Test]
        public void The_cart_answers_at_once()
        {
            float steer = 0f;
            var two = new Two(5, 0.08, 0.01) { Press = _ => new Pad { Gas = 0.4f, Steer = steer } };
            two.Line.Run(2);
            float before = two.Joiner.Sim.Shoppers[1].Yaw;
            steer = 1f;
            two.Line.Run(0.05);
            Assert.Greater(Mathf.DeltaAngle(before, two.Joiner.Sim.Shoppers[1].Yaw), 0.5f, "within three frames, on a line that takes ten for there and back");
        }

        /// <summary>A tap that is over before the host hears of it is still a tap, and only one.</summary>
        [Test]
        public void Taps_count_once_however_far_away([Values(0.002, 0.06, 0.15)] double latency, [Values(60, 144)] double joinerFps)
        {
            bool tap = false;
            var two = new Two(5, latency, 0.02, 60, joinerFps) { Press = _ => new Pad { Grab = tap }, Rival = () => default };
            var me = two.Host.Shoppers[1];
            var bay = two.Host.Shop.BayOf(me.List[4]);
            me.At = bay.At + bay.Out * 1.2f; me.Yaw = bay.Yaw + 90f;
            two.Line.Run(2.5);
            tap = true;
            two.Line.Run(1 / joinerFps);
            tap = false;
            two.Line.Run(1.2);
            Assert.AreEqual(1, me.Count, "it was lost");
            Assert.AreEqual(1, two.Joiner.Events.Count(m => m.Kind == Happening.Take));
            Assert.AreEqual(1, two.Joiner.Events.Count(m => m.Kind == Happening.In));
            Assert.IsTrue(two.Joiner.Sim.Shoppers[1].Full == me.Full && two.Joiner.Sim.Shoppers[1].Count == 1);
        }

        /// <summary>Only the host says who has won.</summary>
        [Test]
        public void Nobody_wins_ahead_of_the_host()
        {
            var two = new Two(5, 0.12, 0.01) { Press = _ => default, Rival = () => default };
            var me = two.Host.Shoppers[1];
            me.At = new Vector2(0f, 3.6f); me.Yaw = 180f;
            for (int i = 0; i < me.Has.Length; i++) me.Has[i] = true;
            bool early = false;
            two.Line.Seen = () => { if (two.Joiner.Ready && two.Joiner.Sim.Outcome != 0 && two.Host.Outcome == 0) early = true; };
            two.Line.Run(5);
            Assert.AreEqual(2, two.Host.Outcome);
            Assert.AreEqual(2, two.Joiner.Sim.Outcome);
            Assert.IsFalse(early);
            Assert.AreEqual(1, two.Joiner.Events.Count(m => m.Kind == Happening.Paid));
            Assert.AreEqual(Rules.Items, two.Joiner.Events.Count(m => m.Kind == Happening.Beep));
        }

        [Test]
        public void Another_round_starts_afresh()
        {
            var two = new Two(5, 0.04, 0.005);
            two.Line.Run(6);
            var next = new MartSim(9);
            two.Joiner.Receive(new Hands(9, Pad.Taps).Write(next, 0f, 0f, 1));
            two.Joiner.Run(Dt, 0);
            Assert.AreEqual(0, two.Joiner.Sim.Tick);
            Assert.AreEqual(next.Shop.Seed, two.Joiner.Sim.Shop.Seed);
            CollectionAssert.AreEqual(next.Shoppers[1].List, two.Joiner.Sim.Shoppers[1].List);
            for (int p = 0; p < 2; p++) { two.Joiner.Where(p, out Vector2 at, out _); Assert.AreEqual(next.Shoppers[p].At, at); }
            Assert.AreEqual(9, two.Joiner.Send()[0]);
        }

        /// <summary>The host's machine hangs for a while: the joiner waits, and finds their way back.</summary>
        [Test]
        public void It_settles_again_after_a_hitch()
        {
            var two = new Two(5, 0.04, 0.005);
            two.Line.Run(8);
            for (int i = 0; i < 60; i++) two.Joiner.Run(Dt, new Pad { Gas = 1f }.Pack()); // nothing arrives any more
            Assert.LessOrEqual(two.Joiner.Lead, 30);
            two.Line.Run(6);
            Assert.That(two.Joiner.Lead, Is.InRange(3, 20));
        }
    }
}
