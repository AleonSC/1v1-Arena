using System;
using System.Collections.Generic;
using System.Linq;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using Pursuit.Sim;
using UnityEngine;

namespace Pursuit.Tests
{
    /// <summary>The host's chase and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineChaseTests
    {
        const float Dt = 1f / 60f;
        const int Cop = Rules.Cop, Robber = Rules.Robber;

        /// <summary>Two machines. The host's own car is driven by a bot; the joiner's too, unless Press says something else.</summary>
        sealed class Two
        {
            public readonly ChaseSim Host;
            public readonly Hands Hands;
            public readonly ChaseFollower Joiner = new ChaseFollower();
            public readonly Line<Moment> Line;
            /// <summary>The car the joiner drives.</summary>
            public readonly int Mine;
            public Func<ChaseSim, Pedals> Press;
            Brain brain;

            public Two(int seed, int cop, double latency, double jitter, double hostFps = 60, double joinerFps = 60, Func<Pedals> rival = null)
            {
                Host = new ChaseSim(seed);
                Hands = new Hands(seed, Pedals.Taps, cop);
                Mine = cop == 1 ? Cop : Robber;
                var bot = Bot(Host, 1 - Mine);
                Line = new Line<Moment>(Host, Hands, Joiner, Dt, latency, jitter, hostFps, joinerFps)
                {
                    Step = bits =>
                    {
                        Pedals other = rival != null ? rival() : bot.Think(Dt), theirs = Pedals.Unpack((int)bits);
                        Host.Step(Mine == Cop ? theirs : other, Mine == Cop ? other : theirs, Dt);
                    },
                    Press = () =>
                    {
                        if (!Joiner.Ready) return 0;
                        if (Press != null) return Press(Joiner.Sim).Pack();
                        brain = brain ?? Bot(Joiner.Sim, Mine);
                        return brain.Think((float)(1 / joinerFps)).Pack();
                    },
                };
            }

            static Brain Bot(ChaseSim sim, int car) => car == Cop ? (Brain)new CopBrain(sim, 0.7f, 3) : new RobberBrain(sim, 0.7f, 4);
        }

        [Test]
        public void TheWholeChaseGoesOverTheLine([Values(3, 8)] int seed)
        {
            var host = new ChaseSim(seed);
            var copy = new ChaseSim(1);
            var cop = new CopBrain(host, 0.6f, 1);
            var robber = new RobberBrain(host, 0.6f, 2);
            var tape = new Tape();
            var used = new HashSet<Happening>();
            for (int i = 0; host.Outcome == Ending.None; i++)
            {
                host.Step(cop.Think(Dt), robber.Think(Dt), Dt);
                if (i % 97 != 0 && host.Outcome == Ending.None) continue;
                foreach (var m in host.Moments) used.Add(m.Kind);
                host.Sync(tape.Start(true));
                copy.Sync(tape.Start(false));
                // Where to put somebody back after a swim is only kept for the two.
                Assert.IsEmpty(Copies.Compare(host, copy, f => f.Name == "Landed" || f.Name == "All" || f.DeclaringType == typeof(Driver) && f.Name == "Car"), "not sent, at step " + i);
                for (int d = 0; d < Rules.Traffic; d++) Assert.IsEmpty(Copies.Compare(host.Drivers[d].Car, copy.Drivers[d].Car, f => f.Name == "Landed" || f.Name.StartsWith("Dry")), $"car {d}, at step {i}");
            }
            Assert.Greater(used.Count, 14, "nothing much happened");
        }

        /// <summary>From there on both are the same: not a die falls differently.</summary>
        [Test]
        public void ACopyGoesOnTheSame()
        {
            var host = new ChaseSim(6);
            var copy = new ChaseSim(2);
            var cop = new CopBrain(host, 0.6f, 1);
            var robber = new RobberBrain(host, 0.6f, 2);
            for (int i = 0; i < 1200; i++) host.Step(cop.Think(Dt), robber.Think(Dt), Dt);
            var tape = new Tape();
            host.Sync(tape.Start(true)); copy.Sync(tape.Start(false));
            for (int i = 0; i < 900; i++) { Pedals a = cop.Think(Dt), b = robber.Think(Dt); host.Step(a, b, Dt); copy.Step(a, b, Dt); }
            for (int i = 0; i < host.All.Length; i++) Assert.AreEqual(host.All[i].At, copy.All[i].At);
            Assert.AreEqual(host.MomentCount, copy.MomentCount);
        }

        [Test]
        public void WhatIsPressedGoesInOneNumber()
        {
            foreach (float steer in new[] { -1f, -0.3f, 0f, 0.01f, 1f })
                for (int keys = 0; keys < 32; keys++)
                {
                    var p = new Pedals { Steer = steer, Gas = 1f, Brake = 0.5f, Drift = (keys & 1) != 0, Nitro = (keys & 2) != 0, Use = keys >> 2 };
                    int bits = p.Pack();
                    Assert.AreEqual(bits, (int)(float)bits, "more than a float holds");
                    var there = Pedals.Unpack(bits);
                    Assert.AreEqual(steer, there.Steer, 0.005f);
                    Assert.AreEqual(1f, there.Gas);
                    Assert.AreEqual(0.5f, there.Brake, 0.02f);
                    Assert.AreEqual((p.Drift, p.Nitro, p.Use), (there.Drift, there.Nitro, there.Use));
                    Assert.AreEqual(p.Use != 0, (bits & Pedals.Taps) != 0);
                    Assert.AreEqual(bits, there.Pack(), "twice is something else than once");
                }
        }

        /// <summary>The point of it all: what the joiner sees their car do is what it does on the host's machine, however far away that is.</summary>
        [Test]
        public void TheJoinersCarGoesWhereTheySeeItGo([Values(0, 1)] int cop, [Values(0, 1, 2, 3)] int which)
        {
            var (latency, jitter, hostFps, joinerFps) = new[] { (0.002, 0.002, 60.0, 60.0), (0.03, 0.01, 60.0, 144.0), (0.06, 0.015, 144.0, 60.0), (0.12, 0.03, 60.0, 60.0) }[which];
            var off = new List<float>(); var rival = new List<float>(); var jumps = new List<float>();
            int late = 0, steps = 0, events = 0, theirEvents = 0, longest = 0, lead = 0;
            foreach (int seed in new[] { 11, 12, 13 })
            {
                var two = new Two(seed, cop, latency, jitter, hostFps, joinerFps);
                var seen = new Dictionary<int, Vector2>(); var other = new Dictionary<int, Vector2>();
                Vector2 last = default;
                bool any = false;
                two.Line.Seen = () =>
                {
                    if (!two.Joiner.Ready || two.Joiner.Sim.Tick == 0) return;
                    var sim = two.Joiner.Sim;
                    seen[sim.Tick] = sim.Cars[two.Mine].At; other[sim.Tick] = sim.Cars[1 - two.Mine].At;
                    two.Joiner.Where(two.Mine, out Vector2 at, out _, out _);
                    // How far it moves in a frame, beyond what it does at its speed.
                    if (any && sim.Outcome == Ending.None && sim.Cars[two.Mine].Wet <= 0f) jumps.Add(Mathf.Max(0f, (at - last).magnitude - sim.Cars[two.Mine].Speed * 1.15f / (float)joinerFps));
                    last = at; any = true;
                };
                two.Line.Stepped = () =>
                {
                    if (two.Host.Time < Rules.HeadStart || two.Host.Outcome != Ending.None) return;
                    if (seen.TryGetValue(two.Host.Tick, out var a)) off.Add((a - two.Host.Cars[two.Mine].At).magnitude);
                    if (other.TryGetValue(two.Host.Tick, out var b)) rival.Add((b - two.Host.Cars[1 - two.Mine].At).magnitude);
                };
                two.Line.Run(1.5);
                int before = two.Hands.Late, from = two.Host.Tick;
                for (int i = 0; i < 50 && two.Host.Outcome == Ending.None; i++) two.Line.Run(1);
                late += two.Hands.Late - before; steps += two.Host.Tick - from;
                events += two.Joiner.EventCount; theirEvents += two.Host.MomentCount;
                longest = Math.Max(longest, two.Line.Longest); lead = two.Joiner.Lead;
            }
            off.Sort(); rival.Sort(); jumps.Sort();
            float At(List<float> l, float part) => l[Mathf.Min(l.Count - 1, (int)(l.Count * part))];
            TestContext.WriteLine($"off by {At(off, 0.5f):0.000} m, 97% within {At(off, 0.97f):0.000} m; the other {At(rival, 0.5f):0.00} m, 97% within {At(rival, 0.97f):0.00} m; {late} of {steps} steps without what was pressed; ahead by {lead}; "
                + $"jumps: 99.5% under {At(jumps, 0.995f):0.00} m, most {jumps[jumps.Count - 1]:0.00} m; {events} events, {theirEvents} on the host's; a word is up to {longest} numbers");
            Assert.Greater(steps, 1500);
            Assert.Less(At(off, 0.5f), 0.02f);
            Assert.Less(At(off, 0.97f), 1f);
            Assert.Less(At(rival, 0.5f), 1f);
            Assert.Less(At(jumps, 0.995f), 0.35f, "their car jumps");
            Assert.Less(late, steps / 50);
            Assert.That(events, Is.InRange(theirEvents * 0.85f, theirEvents * 1.3f));
        }

        [Test]
        public void TheWheelAnswersAtOnce([Values(0, 1)] int cop)
        {
            float steer = 0f;
            var two = new Two(5, cop, 0.08, 0.01) { Press = _ => new Pedals { Gas = 1f, Steer = steer } };
            two.Line.Run(4.5);
            float before = two.Joiner.Sim.Cars[two.Mine].Wheel;
            steer = 1f;
            two.Line.Run(0.05);
            Assert.Greater(two.Joiner.Sim.Cars[two.Mine].Wheel, before + 0.1f, "within three frames, on a line that takes ten for there and back");
        }

        /// <summary>A tap that is over before the host hears of it is still a tap, and only one.</summary>
        [Test]
        public void TapsCountOnceHoweverFarAway([Values(0.002, 0.06, 0.15)] double latency, [Values(60, 144)] double joinerFps)
        {
            bool tap = false;
            var two = new Two(5, 0, latency, 0.02, 60, joinerFps) { Press = _ => new Pedals { Gas = 0.3f, Use = tap ? 1 : 0 } };
            two.Line.Run(4);
            tap = true;
            two.Line.Run(1 / joinerFps);
            tap = false;
            two.Line.Run(1);
            Assert.Greater(two.Host.Rest[Robber, 0], Rules.RobberRest[0] - 1.5f, "it was lost");
            Assert.AreEqual(1, two.Host.Moments.Count(m => m.Kind == Happening.OilOut));
            Assert.AreEqual(1, two.Joiner.Events.Count(m => m.Kind == Happening.OilOut));
            Assert.AreEqual(0, two.Joiner.Events.Count(m => m.Kind == Happening.NotReady));
        }

        /// <summary>Only the host says how it ends.</summary>
        [Test]
        public void NobodyWinsAheadOfTheHost()
        {
            var two = new Two(5, 1, 0.1, 0.01, rival: () => default) { Press = _ => new Pedals { Gas = 1f } }; // straight into the back of whoever stands there
            bool early = false;
            two.Line.Seen = () => { if (two.Joiner.Ready && two.Joiner.Sim.Outcome != Ending.None && two.Host.Outcome == Ending.None) early = true; };
            two.Line.Run(5);
            two.Host.Cars[Robber].Health = 1f;
            for (int i = 0; i < 40 && two.Host.Outcome == Ending.None; i++)
            {
                two.Host.Cars[Cop].Put(two.Host.Cars[Robber].At - two.Host.Cars[Robber].Ahead * 12f, two.Host.Cars[Robber].Yaw);
                two.Host.Cars[Cop].Going = two.Host.Cars[Robber].Ahead * 20f;
                two.Line.Run(1);
            }
            Assert.AreEqual(Ending.Wrecked, two.Host.Outcome);
            two.Line.Run(1);
            Assert.IsFalse(early);
            Assert.AreEqual(Ending.Wrecked, two.Joiner.Sim.Outcome);
            Assert.AreEqual(1, two.Joiner.Events.Count(m => m.Kind == Happening.Wrecked));
            for (int i = 0; i < 2; i++) { two.Joiner.Where(i, out Vector2 at, out _, out _); Assert.Less((at - two.Host.Cars[i].At).magnitude, 0.1f); }
        }

        [Test]
        public void AnotherRoundStartsAfresh()
        {
            var two = new Two(5, 1, 0.04, 0.005);
            two.Line.Run(6);
            Assert.AreEqual(Cop, two.Joiner.Mine);
            var next = new ChaseSim(9);
            two.Joiner.Receive(new Hands(9, Pedals.Taps, 0).Write(next, 0f, 0f, 1));
            two.Joiner.Run(Dt, 0);
            Assert.AreEqual(0, two.Joiner.Sim.Tick);
            Assert.AreEqual(Robber, two.Joiner.Mine);
            for (int i = 0; i < next.All.Length; i++) { two.Joiner.Where(i, out Vector2 at, out _, out _); Assert.AreEqual(next.All[i].At, at); }
            Assert.AreEqual(9, two.Joiner.Send()[0]);
        }

        /// <summary>The host's machine hangs for a while: the joiner waits, and finds their way back.</summary>
        [Test]
        public void ItSettlesAgainAfterAHitch()
        {
            var two = new Two(5, 0, 0.04, 0.005);
            two.Line.Run(8);
            for (int i = 0; i < 60; i++) two.Joiner.Run(Dt, new Pedals { Gas = 1f }.Pack()); // nothing arrives any more
            Assert.LessOrEqual(two.Joiner.Lead, 30);
            two.Line.Run(6);
            Assert.That(two.Joiner.Lead, Is.InRange(3, 20));
        }
    }
}
