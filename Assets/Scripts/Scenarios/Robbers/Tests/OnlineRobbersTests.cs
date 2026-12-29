using System;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using Robbers.Sim;
using UnityEngine;
using Event = Robbers.Sim.Event;

namespace Robbers.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineRobbersTests : OnlineTests<Game, Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override Game New(int seed) => new Game(seed);
        protected override Follower<Game, Event> Follower(bool watching) => new RobbersFollower(watching);
        protected override Func<Game, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Game g, long a, long b) { g.Step(Stick.Unpack(a), Stick.Unpack(b)); g.Events.Clear(); }
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Game g, int who) => g.P[who].Pos;
        protected override Vector3 Looks(Game g, int who) => new Vector3(Mathf.Cos(g.P[who].Yaw * Mathf.Deg2Rad), Mathf.Sin(g.P[who].Yaw * Mathf.Deg2Rad), (float)g.P[who].Act);
        protected override bool Over(Game g) => g.Over;
        protected override (string kind, int who) What(in Event e) => (e.Kind.ToString(), e.Kind == Ev.Ring || e.Kind == Ev.Hm ? 0 : e.Who);
        protected override string[] Counted => new[] { "Take", "Bank", "Throw", "Crash", "Caught", "Spot", "Ring", "Click" };
        protected override string Ends => "Home";
        protected override float Longest => Rules.Seconds + 5f;
        protected override float RivalSpeed => 5f;
        protected override float RivalOff => 0.15f;
        // They run into each other, get shoved, and are carried out: nobody can foresee that
        protected override float OwnOff => 0.5f;
        protected override float Jump => 0.35f;

        /// <summary>A piece is taken once, and at once.</summary>
        [Test]
        public void WhatIsTakenIsTakenOnce([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = Pair(3, latency, 0.01);
            two.Red = _ => 0;
            var press = new Stick();
            two.Blue = _ => press.Pack();
            two.Line.Run(1);
            var host = two.Host.P[1];
            host.Pos = House.Pieces[Array.FindIndex(House.Pieces, p => p.Kind == Kind.Egg)].At + new Vector2(0f, -0.8f);
            two.Line.Run(1);
            int before = two.Joiner.EventCount;
            press = new Stick { Take = true, Aim = two.Joiner.Sim.P[1].Pos };
            two.Line.Run(1.5);
            int takes = 0;
            for (int n = before; n < two.Joiner.EventCount; n++) if (two.Joiner.Events[n % two.Joiner.Events.Length].Kind == Ev.Take) takes++;
            Assert.AreEqual(1, takes);
            Assert.AreEqual(two.Host.Carried(1), two.Joiner.Sim.Carried(1));
        }
    }
}
