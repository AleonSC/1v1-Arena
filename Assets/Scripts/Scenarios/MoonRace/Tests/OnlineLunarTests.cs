using System;
using Foresight;
using Foresight.Tests;
using Lunar.Sim;
using NUnit.Framework;
using UnityEngine;
using Event = Lunar.Sim.Event;

namespace Lunar.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineLunarTests : OnlineTests<Game, Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override bool Wide => false;
        protected override Game New(int seed) => new Game(seed);
        protected override Follower<Game, Event> Follower(bool watching) => new LunarFollower(watching);
        protected override Func<Game, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Game g, long a, long b) { g.Step(Stick.Unpack(a), Stick.Unpack(b)); g.Events.Clear(); }
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Game g, int who) => g.P[who].Pos;
        protected override Vector3 Looks(Game g, int who) => new Vector3(Mathf.Cos(g.P[who].Yaw * Mathf.Deg2Rad), Mathf.Sin(g.P[who].Yaw * Mathf.Deg2Rad), (float)g.P[who].Stage);
        protected override bool Over(Game g) => g.Over;
        protected override (string kind, int who) What(in Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Down", "Dug", "Hop", "Lift", "Home" };
        protected override string Ends => "End";
        protected override float Longest => Rules.Seconds + 5f;
        protected override float RivalSpeed => 6f;
        protected override float RivalOff => 0.2f;
        // They knock each other over: nobody can foresee that
        protected override float OwnOff => 0.35f;
        protected override float Jump => 0.3f;

        /// <summary>What the joiner presses in the air makes no difference to where the host sees them.</summary>
        [Test]
        public void TheJoinerFliesTheirOwnLander([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = Pair(3, latency, 0.01);
            two.Red = _ => 0;
            two.Blue = _ => new Stick { Burn = _.Tick / 40 % 2 == 0, Move = new Vector2(0.4f, -0.7f) }.Pack();
            two.Line.Run(6);
            Assert.Greater(two.Joiner.Sim.P[1].Fuel, 60f);
            var seen = two.Joiner.Sim; int tick = seen.Tick; var at = seen.P[1].Pos;
            two.Line.Stepped = () => { if (two.Host.Tick == tick) Assert.Less((two.Host.P[1].Pos - at).magnitude, 0.01f); };
            two.Line.Run(1);
            Assert.Greater(two.Host.Tick, tick);
        }
    }
}
