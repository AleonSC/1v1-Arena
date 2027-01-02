using System;
using Beach.Sim;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using UnityEngine;
using Event = Beach.Sim.Event;

namespace Beach.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineBeachTests : OnlineTests<Game, Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override bool Wide => false;
        protected override Game New(int seed) => new Game(seed);
        protected override Follower<Game, Event> Follower(bool watching) => new BeachFollower(watching);
        protected override Func<Game, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Game g, long a, long b) { g.Step(Stick.Unpack(a), Stick.Unpack(b)); g.Events.Clear(); }
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Game g, int who) => g.P[who].Pos;
        protected override Vector3 Looks(Game g, int who) => new Vector3(Mathf.Cos(g.P[who].Yaw * Mathf.Deg2Rad), Mathf.Sin(g.P[who].Yaw * Mathf.Deg2Rad), (float)g.P[who].Act);
        protected override bool Over(Game g) => g.Over;
        protected override (string kind, int who) What(in Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Take", "Full", "Pour", "Hit", "Seen", "Pop" };
        protected override string Ends => "Home";
        protected override float Longest => Rules.Seconds + 5f;
        protected override float RivalSpeed => Rules.Run;
        protected override float RivalOff => 0.15f;
        // They run into each other and are hit: nobody can foresee that
        protected override float OwnOff => 0.35f;
        protected override float Jump => 0.3f;
        /// <summary>Settled before the game begins, on both machines from the same number.</summary>
        protected override bool Skip(System.Reflection.FieldInfo f) => base.Skip(f) || f.Name == "Pelican";

        /// <summary>Something is picked up once, and at once.</summary>
        [Test]
        public void WhatIsTakenIsTakenOnce([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = Pair(3, latency, 0.01);
            two.Red = _ => 0;
            var press = new Stick();
            two.Blue = _ => press.Pack();
            two.Line.Run(1);
            two.Host.P[1].Pos = two.Host.Items[(int)Kind.Pail].Pos + new Vector2(0f, -0.7f);
            two.Line.Run(1);
            int before = two.Joiner.EventCount;
            press = new Stick { Use = true };
            two.Line.Run(1.5);
            int takes = 0;
            for (int n = before; n < two.Joiner.EventCount; n++) if (two.Joiner.Events[n % two.Joiner.Events.Length].Kind == Ev.Take) takes++;
            Assert.AreEqual(1, takes);
            Assert.AreEqual((int)Kind.Pail, two.Host.P[1].Holds);
            Assert.AreEqual((int)Kind.Pail, two.Joiner.Sim.P[1].Holds);
        }
    }
}
