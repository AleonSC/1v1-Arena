using System;
using Foresight;
using Foresight.Tests;
using Giants.Sim;
using NUnit.Framework;
using UnityEngine;
using Event = Giants.Sim.Event;

namespace Giants.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineGiantsTests : OnlineTests<Game, Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override bool Wide => false;
        protected override Game New(int seed) => new Game(seed);
        protected override Follower<Game, Event> Follower(bool watching) => new GiantsFollower(watching);
        protected override Func<Game, long> Bot(int who, int seed) { var b = new Brain(0.5f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Game g, long a, long b) { g.Step(Stick.Unpack(a), Stick.Unpack(b)); g.Events.Clear(); }
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        // There is only one ball: it is whoever's turn it is
        protected override Vector3 At(Game g, int who) => g.Who == who ? new Vector3(g.Pos.x, 0f, g.Pos.y) : Vector3.zero;
        protected override Vector3 Looks(Game g, int who) => g.Who == who ? new Vector3(g.Kicks[who], g.Stun, g.Dash) : Vector3.zero;
        protected override bool Over(Game g) => g.Over;
        protected override (string kind, int who) What(in Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Turn", "Go", "Kick", "Miss", "Dash", "Time" };
        protected override string Ends => "End";
        protected override float Longest => Rules.Whole + 5f;
        // A kick sends them off at 62 units a second: what the rival does is seen that much later
        protected override float RivalSpeed => 25f;
    }
}
