using System;
using Foresight;
using Foresight.Tests;
using UnityEngine;
using Wheels.Sim;

namespace Wheels.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineWheelsTests : OnlineTests<Game, Moment>
    {
        protected override float Dt => Rules.Dt;
        protected override long Taps => Stick.Taps;
        protected override bool Wide => false;
        protected override Game New(int seed) => new Game();
        protected override Follower<Game, Moment> Follower(bool watching) => new WheelsFollower(watching);
        protected override Func<Game, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Game g, long a, long b) => g.Step(Stick.Unpack(a), Stick.Unpack(b));
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Game g, int who) => g.R[who].Pos;
        protected override Vector3 Looks(Game g, int who) => new Vector3(Mathf.Sin(g.R[who].Yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(g.R[who].Yaw * Mathf.Deg2Rad));
        protected override bool Over(Game g) => g.Over;
        protected override (string kind, int who) What(in Moment e) => (e.What.ToString(), e.Who);
        protected override string[] Counted => new[] { "Hop", "Launch", "Land", "Kick", "Trick", "Bank", "Finish" };
        protected override string Ends => null;
        protected override float RivalSpeed => 13f;
    }
}
