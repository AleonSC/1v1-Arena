using System;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using Sunder.Sim;
using UnityEngine;

namespace Sunder.Tests
{
    /// <summary>The host's fight and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    [TestFixture(1), TestFixture(4), TestFixture(5)] // much to break, much to bounce off, and somebody who is elsewhere all of a sudden
    public class OnlineSunderTests : OnlineTests<Duel, Sunder.Sim.Event>
    {
        readonly int stage;
        public OnlineSunderTests(int stage) { this.stage = stage; }

        protected override float Dt => Rules.Frame;
        protected override long Taps => Hold.Taps;
        protected override Duel New(int seed) => new Duel(stage);
        protected override int About => stage;
        protected override Follower<Duel, Sunder.Sim.Event> Follower(bool watching) => new SunderFollower(watching);
        protected override Func<Duel, long> Bot(int who, int seed) { var b = new Brain(0.5f, seed); return d => new Hold(b.Think(d, who)).Pack(); }
        protected override void Step(Duel d, long a, long b) { d.Step(Hold.Unpack(a), Hold.Unpack(b)); d.Events.Clear(); }
        protected override long Again(long pressed) => Hold.Unpack(pressed).Pack();
        protected override Vector3 At(Duel d, int who) => d.P[who].Pos;
        /// <summary>What they press. Which way they face hangs on where the other one is.</summary>
        protected override Vector3 Looks(Duel d, int who) => new Vector3(d.P[who].Held, d.P[who].Stick.x, d.P[who].Stick.y);
        protected override bool Over(Duel d) => d.Over;
        protected override (string kind, int who) What(in Sunder.Sim.Event e) => (e.Kind.ToString(), e.Who);
        // Not what somebody can be knocked out of, or slip away from: then it was shown for nothing.
        protected override string[] Counted => new[] { "Ascended" };
        protected override string Ends => "Ko";
        protected override float Longest => 240f;
        // A blow that nobody could foresee sends them flying for as long as it takes to hear of it.
        protected override float OwnOff => 0.3f;
        protected override float Jump => 0.15f;
        protected override float OwnSpeed => 30f;
        protected override float RivalSpeed => Rules.FlySpeed;

        [Test]
        public void WhatTheJoinerPressesShowsAtOnce([Values(0.02, 0.06, 0.12)] double latency)
        {
            var two = Pair(3, latency, 0.01);
            long held = new Hold(0).Pack(), none = held;
            two.Red = d => none; two.Blue = d => held;
            two.Line.Run(3);
            var from = two.Joiner.Sim.P[1].Pos;
            Assert.Less(two.Joiner.Sim.P[1].Vel.magnitude, 0.001f);
            held = new Hold(Btn.R).Pack();
            two.Line.Run(2.5 / 60);
            Assert.Greater((two.Joiner.Sim.P[1].Pos - from).magnitude, 0.03f, "it waits for the host");
            Assert.Less(two.Host.P[1].Vel.magnitude, 0.001f, "and the host has yet to hear of it");
            two.Line.Run(1);
            held = none;
            two.Line.Run(1.5);
            Assert.Less((two.Joiner.Sim.P[1].Pos - two.Host.P[1].Pos).magnitude, 0.01f);
            Assert.Greater((two.Host.P[1].Pos - from).magnitude, 5f);
        }
    }
}
